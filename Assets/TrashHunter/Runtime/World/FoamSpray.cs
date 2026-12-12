using UnityEngine;

namespace TrashHunter
{
    internal sealed class FoamSpray : MonoBehaviour
    {
        internal const string ModelId = "fire-extinguisher";
        internal const string ModelName = "FireExtinguisherModel";
        internal static readonly Vector3 HandOffset = new(.21f, -.29f, .49f);
        internal static readonly Quaternion HandRotation = Quaternion.Euler(0f, -110f, 8f);

        private const float Reach = 3f;
        private const float Lifetime = 8f;
        private ParticleSystem jet;
        private ParticleSystem foam;
        private float nextDeposit;

        private void Awake()
        {
            jet = Create("Foam jet", 128);
            foam = Create("Surface foam", 768);
            var size = foam.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, .45f), new Keyframe(.04f, 1f),
                new Keyframe(.6f, .95f), new Keyframe(1f, 0f)));
        }

        private ParticleSystem Create(string label, int capacity)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var particles = child.AddComponent<ParticleSystem>();
            particles.Stop();
            var main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = capacity;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("ExtinguisherFoam");
            particles.Play();
            return particles;
        }

        internal void Spray(Transform view, Transform outlet)
        {
            var contact = Physics.Raycast(view.position, view.forward, out var hit, Reach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                hit.collider.gameObject.scene == gameObject.scene && hit.collider is not CharacterController;
            var end = contact ? hit.point : view.position + view.forward * Reach;
            var stream = end - outlet.position;
            var flight = Mathf.Max(.01f, stream.magnitude / 11f);
            var count = Mathf.Clamp(Mathf.CeilToInt(Time.deltaTime * 240f), 1, 32);
            for (var i = 0; i < count; i++)
            {
                var age = Mathf.Min(Time.deltaTime, flight) * i / count;
                var velocity = stream / flight + Random.insideUnitSphere * .46f;
                jet.Emit(new ParticleSystem.EmitParams
                {
                    position = outlet.position + velocity * age,
                    velocity = velocity,
                    startSize = Random.Range(.025f, .066f),
                    startLifetime = flight - age,
                    startColor = new Color32(240, 249, 255, 205)
                }, 1);
            }

            if (!contact || Time.time < nextDeposit)
                return;

            nextDeposit = Time.time + .05f;
            if (TryGetComponent<FuelTrail>(out var trail))
                trail.Extinguish(hit.point);
            for (var i = 0; i < 4; i++)
            {
                var offset = Vector3.ProjectOnPlane(Random.insideUnitSphere, hit.normal) * .15f;
                // Check the same surface again so foam stops at ledges and narrow targets.
                var probe = new Ray(hit.point + offset + hit.normal * .05f, -hit.normal);
                if (!hit.collider.Raycast(probe, out var surface, .1f))
                    continue;
                foam.Emit(new ParticleSystem.EmitParams
                {
                    position = surface.point + surface.normal * Random.Range(.008f, .035f),
                    velocity = Vector3.zero,
                    startSize = Random.Range(.07f, .16f),
                    startLifetime = Lifetime,
                    startColor = Color.white
                }, 1);
            }
        }
    }
}
