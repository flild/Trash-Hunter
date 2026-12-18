using System.Collections.Generic;
using UnityEngine;

namespace TrashHunter
{
    /// <summary>The selected cart remains in the yard while the player searches on foot.</summary>
    internal sealed class SearchCart : MonoBehaviour
    {
        private const float DeckWidth = 1.60f;
        private const float DeckLength = 1.28f;
        private const float DeckTop = .36f;
        private readonly List<Transform> wheels = new();
        private BoxCollider body;
        private Transform cargo;
        private Material steel;
        private Material timber;
        private Material rubber;
        private BagInventory displayed;
        private Vector3 gripOffset;
        private float gripYaw;

        internal bool Pushing { get; private set; }
        internal CartPose Pose => new() { position = transform.position, yaw = transform.eulerAngles.y, placed = true };
        internal Vector3 Handle => transform.TransformPoint(new Vector3(0, .91f, -.85f));

        internal static SearchCart Create(Transform parent, CartPose pose, SearchPlayer player)
        {
            var root = new GameObject("Expedition cart");
            root.transform.SetParent(parent, false);
            var cart = root.AddComponent<SearchCart>();
            cart.Build();
            root.transform.SetPositionAndRotation(pose.position, Quaternion.Euler(0, pose.yaw, 0));
            Physics.SyncTransforms();
            if (!pose.placed)
                cart.FindStart(player, pose);
            return cart;
        }

        private void Build()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            steel = new Material(shader) { color = new Color(.26f, .34f, .31f) };
            timber = new Material(shader) { color = new Color(.38f, .28f, .18f) };
            rubber = new Material(shader) { color = new Color(.12f, .12f, .11f) };
            body = gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0, .54f, -.09f);
            body.size = new Vector3(DeckWidth + .08f, .98f, DeckLength + .26f);
            Part("Steel chassis", PrimitiveType.Cube, new Vector3(0, .26f, 0), new Vector3(DeckWidth, .10f, DeckLength), steel);
            for (var i = 0; i < 8; i++)
                Part("Deck plank", PrimitiveType.Cube, new Vector3((i - 3.5f) * .2f, .335f, 0),
                    new Vector3(.195f, .05f, DeckLength), timber);
            foreach (var side in new[] { -1f, 1f })
            {
                Part("Handle upright", PrimitiveType.Cube, new Vector3(side * .56f, .61f, -.73f),
                    new Vector3(.055f, .70f, .055f), steel);
                foreach (var end in new[] { -1f, 1f })
                {
                    var wheel = Part("Wheel", PrimitiveType.Cylinder, new Vector3(side * .77f, .17f, end * .46f),
                        new Vector3(.34f, .075f, .34f), rubber);
                    wheel.localRotation = Quaternion.Euler(0, 0, 90);
                    wheels.Add(wheel);
                }
            }
            Part("Grip", PrimitiveType.Cube, new Vector3(0, .94f, -.73f), new Vector3(1.19f, .065f, .065f), steel);
            cargo = new GameObject("Packed cargo").transform;
            cargo.SetParent(transform, false);
        }

        private Transform Part(string name, PrimitiveType type, Vector3 position, Vector3 size, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(transform, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            var collider = part.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part.transform;
        }

        private void FindStart(SearchPlayer player, CartPose pose)
        {
            var rotation = Quaternion.Euler(0, pose.yaw, 0);
            var origin = player.transform.position;
            var offsets = new[] { new Vector3(0, 0, 1.8f), new Vector3(1.8f, 0, 0),
                new Vector3(-1.8f, 0, 0), new Vector3(0, 0, -1.8f), new Vector3(0, 0, 2.8f),
                new Vector3(2.8f, 0, 0), new Vector3(-2.8f, 0, 0), new Vector3(0, 0, -2.8f) };
            foreach (var offset in offsets)
            {
                var position = origin + rotation * offset;
                if (TryStartPose(position, pose.yaw))
                    return;
            }
            // Wider candidate ring for yard entrances with close gate posts.
            for (var index = 0; index < 16; index++)
            {
                var heading = Quaternion.Euler(0, pose.yaw + index * 22.5f, 0);
                var position = origin + heading * Vector3.forward * 3.6f;
                if (Physics.Linecast(origin + Vector3.up * .5f, position + Vector3.up * .5f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    continue;
                if (TryStartPose(position, pose.yaw))
                    return;
            }
        }

        private bool TryStartPose(Vector3 position, float yaw)
        {
            if (!Ground(ref position))
                return false;
            foreach (var turn in new[] { 0f, 180f, 90f, -90f })
            {
                var rotation = Quaternion.Euler(0, yaw + turn, 0);
                var feet = position + rotation * new Vector3(0, 0, -1.35f);
                if (!Clear(position, rotation) || !Supported(feet) || !StandingSpace(feet))
                    continue;
                transform.SetPositionAndRotation(position, rotation);
                Physics.SyncTransforms();
                return true;
            }
            return false;
        }

        private bool Supported(Vector3 feet)
        {
            var ground = feet;
            return Ground(ref ground) && Mathf.Abs(ground.y - feet.y) < .24f;
        }

        private bool StandingSpace(Vector3 feet)
        {
            foreach (var collider in Physics.OverlapCapsule(feet + Vector3.up * .32f, feet + Vector3.up * 1.35f, .28f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (collider != body)
                    return false;
            return true;
        }

        internal bool WithinReach(Vector3 position) =>
            Vector3.ProjectOnPlane(position - transform.position, Vector3.up).sqrMagnitude <= 2.1f * 2.1f &&
            Mathf.Abs(position.y - transform.position.y) < .8f;

        internal bool CanGrip(Vector3 position) =>
            Vector3.ProjectOnPlane(position - Handle, Vector3.up).sqrMagnitude < 1.05f * 1.05f &&
            Mathf.Abs(position.y - transform.position.y) < .4f && Supported(position);

        internal void Grip(SearchPlayer player)
        {
            gripOffset = player.transform.InverseTransformPoint(transform.position);
            gripYaw = Mathf.DeltaAngle(player.transform.eulerAngles.y, transform.eulerAngles.y);
            Pushing = true;
        }

        internal void Release() => Pushing = false;

        internal bool FollowGrip(SearchPlayer player)
        {
            if (!Supported(player.transform.position))
                return false;
            var target = player.transform.TransformPoint(gripOffset);
            var rotation = Quaternion.Euler(0, player.transform.eulerAngles.y + gripYaw, 0);
            if (!Ground(ref target) || Mathf.Abs(target.y - transform.position.y) > .25f || !Clear(target, rotation))
                return false;

            var shift = target - transform.position;
            var distance = shift.magnitude;
            if (distance > .001f)
            {
                foreach (var hit in Physics.BoxCastAll(transform.TransformPoint(body.center), body.size * .5f - Vector3.one * .025f,
                    shift / distance, transform.rotation, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (hit.collider != body)
                        return false;
            }
            var roll = Vector3.Dot(shift, transform.forward) / .17f * Mathf.Rad2Deg;
            foreach (var wheel in wheels)
                wheel.Rotate(Vector3.up, roll, Space.Self);
            transform.SetPositionAndRotation(target, rotation);
            Physics.SyncTransforms();
            return true;
        }

        private bool Clear(Vector3 position, Quaternion rotation)
        {
            foreach (var collider in Physics.OverlapBox(position + rotation * body.center,
                body.size * .5f - Vector3.one * .025f, rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (collider != body)
                    return false;
            return true;
        }

        private bool Ground(ref Vector3 position)
        {
            var nearest = float.PositiveInfinity;
            foreach (var hit in Physics.RaycastAll(position + Vector3.up * .55f, Vector3.down, 1.2f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider == body || hit.normal.y < .8f || hit.distance >= nearest)
                    continue;
                nearest = hit.distance;
            }
            if (!float.IsFinite(nearest))
                return false;
            position.y += .55f - nearest;
            return true;
        }

        internal void ShowCargo(BagInventory bag, SearchItem[] items)
        {
            if (displayed == bag)
                return;
            displayed = bag;
            foreach (Transform child in cargo)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            foreach (var item in items)
                if (bag.TryGetPlacement(item.Id, out var placement))
                    AddCargo(item, placement);
        }

        private void AddCargo(SearchItem item, BagPlacement placement)
        {
            // Copies only render geometry; the original item and its physics remain stored.
            var visual = new GameObject(item.Id).transform;
            visual.SetParent(cargo, false);
            foreach (var renderer in item.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!IsVisiblePart(renderer.transform, item.transform) || !renderer.enabled ||
                    !renderer.TryGetComponent<MeshFilter>(out var source) || source.sharedMesh == null)
                    continue;
                var copy = new GameObject(renderer.name, typeof(MeshFilter), typeof(MeshRenderer));
                copy.transform.SetParent(visual, false);
                copy.transform.localPosition = Vector3.Scale(item.transform.InverseTransformPoint(renderer.transform.position), item.transform.lossyScale);
                copy.transform.localRotation = Quaternion.Inverse(item.transform.rotation) * renderer.transform.rotation;
                copy.transform.localScale = renderer.transform.lossyScale;
                copy.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                var mesh = copy.GetComponent<MeshRenderer>();
                mesh.sharedMaterials = renderer.sharedMaterials;
                var properties = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(properties);
                mesh.SetPropertyBlock(properties);
            }

            if (visual.childCount == 0)
                return;
            visual.localRotation = Quaternion.Euler(0, placement.QuarterTurns * 90f, 0) *
                (item.Id == "cabinet-a" ? Quaternion.Euler(90f, 0, 0) : Quaternion.identity);
            var bounds = CargoBounds(visual);
            var width = placement.Width * DeckWidth / BagInventory.CartColumns;
            var depth = placement.Height * DeckLength / BagInventory.CartRows;
            var scale = Mathf.Min(1f, width / Mathf.Max(.001f, bounds.size.x), depth / Mathf.Max(.001f, bounds.size.z));
            visual.localScale = Vector3.one * scale;
            var center = new Vector3(-DeckWidth / 2f + (placement.Column + placement.Width / 2f) * DeckWidth / BagInventory.CartColumns,
                DeckTop, DeckLength / 2f - (placement.Row + placement.Height / 2f) * DeckLength / BagInventory.CartRows);
            visual.localPosition = center - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * scale;
        }

        private Bounds CargoBounds(Transform visual)
        {
            var bounds = new Bounds();
            var first = true;
            foreach (var mesh in visual.GetComponentsInChildren<MeshFilter>())
            {
                var local = mesh.sharedMesh.bounds;
                for (var i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? local.min.x : local.max.x,
                        (i & 2) == 0 ? local.min.y : local.max.y, (i & 4) == 0 ? local.min.z : local.max.z);
                    var point = transform.InverseTransformPoint(mesh.transform.TransformPoint(corner));
                    if (first) { bounds = new Bounds(point, Vector3.zero); first = false; }
                    else bounds.Encapsulate(point);
                }
            }
            return bounds;
        }

        private static bool IsVisiblePart(Transform part, Transform root)
        {
            while (part != root)
            {
                if (!part.gameObject.activeSelf)
                    return false;
                part = part.parent;
            }
            return true;
        }

        private void OnDestroy()
        {
            Destroy(steel);
            Destroy(timber);
            Destroy(rubber);
        }
    }
}
