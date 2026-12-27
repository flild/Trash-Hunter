using UnityEngine;

namespace TrashHunter
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class YardLeaves : MonoBehaviour
    {
        // Each folded blade and stem occupies one contiguous range in the authored mesh.
        public const int VerticesPerLeaf = 40;

        private struct Leaf
        {
            public Vector3 center, drift;
            public float remaining, spin;
        }

        private Mesh mesh;
        private Leaf[] leaves;
        private Vector3[] rest, vertices;
        private SearchPlayer player;
        private Vector3 previous;

        private void Awake()
        {
            mesh = GetComponent<MeshFilter>().mesh;
            mesh.MarkDynamic();
            rest = mesh.vertices;
            vertices = mesh.vertices;
            leaves = new Leaf[rest.Length / VerticesPerLeaf];
            for (var i = 0; i < leaves.Length; i++)
                leaves[i].center = rest[i * VerticesPerLeaf];
        }

        private void LateUpdate()
        {
            if (!player)
            {
                // During a transition the outgoing scene can still have its own player.
                foreach (var root in gameObject.scene.GetRootGameObjects())
                {
                    player = root.GetComponentInChildren<SearchPlayer>();
                    if (player) break;
                }
                if (!player) return;
                previous = player.transform.position;
            }

            var foot = player.transform.position;
            var step = foot - previous;
            previous = foot;
            var dt = Time.deltaTime;
            if (dt <= 0) return;
            step.y = 0;
            var walking = foot.y < .16f && step.sqrMagnitude > .0001f * dt * dt && step.sqrMagnitude < .36f;
            var changed = false;
            for (var i = 0; i < leaves.Length; i++)
            {
                ref var leaf = ref leaves[i];
                var away = leaf.center - foot;
                away.y = 0;
                if (walking && leaf.remaining <= 0 && away.sqrMagnitude < .32f)
                {
                    var kick = (away.normalized + step.normalized * .6f).normalized;
                    leaf.drift = kick * Mathf.Min(.41f, .14f + step.magnitude / dt * .06f);
                    if (Physics.Raycast(leaf.center + Vector3.up * .06f, kick, out var hit,
                            leaf.drift.magnitude + .1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        leaf.drift = kick * Mathf.Max(0, hit.distance - .1f);
                    leaf.spin = i % 2 == 0 ? 107 : -83;
                    leaf.remaining = 1;
                }
                if (leaf.remaining <= 0) continue;
                changed = true;
                leaf.remaining = Mathf.Max(0, leaf.remaining - dt * 2.3f);
                var t = 1 - leaf.remaining;
                var arc = 4 * t * leaf.remaining;
                var offset = leaf.drift * (1 - leaf.remaining * leaf.remaining) + Vector3.up * (.095f * arc);
                var turn = Quaternion.Euler(arc * 39, leaf.spin * t, 0);
                for (var j = i * VerticesPerLeaf; j < (i + 1) * VerticesPerLeaf; j++)
                {
                    vertices[j] = leaf.center + offset + turn * (rest[j] - leaf.center);
                    if (leaf.remaining == 0) rest[j] = vertices[j];
                }
                if (leaf.remaining == 0) leaf.center += offset;
            }
            if (!changed) return;
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
        }

        private void OnDestroy()
        {
            if (mesh) Destroy(mesh);
        }
    }
}
