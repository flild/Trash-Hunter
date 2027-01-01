using System.Linq;
using UnityEngine;

namespace TrashHunter
{
    internal sealed class WorkbenchInspection
    {
        private const float RotationSpeed = 0.55f;
        private readonly Transform model;
        private readonly Camera camera;
        private readonly Vector3 restPosition;
        private readonly Quaternion restRotation;
        private readonly InspectionFraming framing;
        private readonly StoneIdol idol;

        internal WorkbenchInspection(Transform model, Camera camera)
        {
            this.model = model;
            this.camera = camera;
            restPosition = model.localPosition;
            restRotation = model.localRotation;
            idol = model.GetComponent<StoneIdol>();
            framing = new InspectionFraming(model, camera, .78f, idol != null ? StoneIdol.InspectionFit : .45f);
            if (idol != null)
                model.rotation = camera.transform.rotation * idol.InspectionFront;
            else if (model.GetComponent<SearchItem>() is { Id: LotteryTicket.Id or SearchItem.ShiftSheet or SearchItem.ChildhoodPhoto })
                model.rotation = camera.transform.rotation * LotteryTicket.InspectionFront;
            else if (model.TryGetComponent<MechanicalFind>(out _))
                model.rotation = camera.transform.rotation * MechanicalFind.InspectionFront;
            framing.Frame();
        }

        internal void Move(Vector2 delta, bool roll, float scroll)
        {
            if (delta != Vector2.zero)
            {
                var view = camera.transform.rotation;
                var turn = roll ? Quaternion.AngleAxis(-delta.x * RotationSpeed, Vector3.forward)
                    : Quaternion.Euler(delta.y * RotationSpeed, -delta.x * RotationSpeed, 0f);
                model.rotation = view * turn * Quaternion.Inverse(view) * model.rotation;
            }
            framing.Zoom(scroll);
            framing.Frame();
        }

        internal void SetRotation(Quaternion rotation)
        {
            model.rotation = camera.transform.rotation * (idol != null ? idol.InspectionFront : rotation);
            framing.Frame();
        }

        internal void Restore()
        {
            model.SetLocalPositionAndRotation(restPosition, restRotation);
            framing.RestoreScale();
            Physics.SyncTransforms();
        }
    }

    // Only the inspection presentation is scaled. The original size is restored
    // before returning to the table or enabling the physical grip.
    internal sealed class InspectionFraming
    {
        private readonly Transform model;
        private readonly Camera camera;
        private readonly float depth;
        private readonly float fit;
        private readonly Vector3 restScale;
        private readonly Vector3 center;
        private readonly float radius;
        private float zoom = 1f;

        internal InspectionFraming(Transform model, Camera camera, float depth, float fit = .45f)
        {
            this.model = model;
            this.camera = camera;
            this.depth = depth;
            this.fit = fit;
            restScale = model.localScale;
            if (model.TryGetComponent<MechanicalFind>(out var mechanical) && mechanical.IsTape)
            {
                center = MechanicalFind.TapeInspectionBounds.center;
                radius = MechanicalFind.TapeInspectionBounds.extents.magnitude;
                return;
            }
            var renderers = model.GetComponentsInChildren<Renderer>()
                .Where(renderer => renderer.enabled && renderer is MeshRenderer or SkinnedMeshRenderer).ToArray();
            var bounds = renderers.Length == 0 ? new Bounds(model.position, Vector3.one * .1f) : renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            center = model.InverseTransformPoint(bounds.center);
            radius = Mathf.Max(.001f, bounds.extents.magnitude);
        }

        internal void Zoom(float scroll)
        {
            if (scroll != 0f)
                zoom = Mathf.Clamp(zoom * (scroll > 0f ? 1.16f : 1f / 1.16f), .65f, 4f);
        }

        internal void Frame()
        {
            var halfView = depth * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f) * Mathf.Min(1f, camera.aspect);
            var framingRadius = fit * halfView;
            var safeRadius = Mathf.Max(.001f, depth - camera.nearClipPlane - .025f);
            model.localScale = restScale * (Mathf.Min(zoom * framingRadius, safeRadius) / radius);
            var target = camera.ViewportToWorldPoint(new Vector3(.5f, .5f, depth));
            model.position += target - model.TransformPoint(center);
        }

        internal void RestoreScale() => model.localScale = restScale;
    }
}
