using System.Linq;
using UnityEngine;

namespace TrashHunter
{
    internal sealed class WorkbenchInspection
    {
        private const float Depth = 0.78f;
        private const float RotationSpeed = 0.55f;
        private readonly Transform model;
        private readonly Camera camera;
        private readonly Vector3 restPosition;
        private readonly Quaternion restRotation;
        private readonly Vector3 restScale;
        private readonly Vector3 center;
        private readonly float radius;
        private float zoom = 1f;
        private float aspect;

        internal WorkbenchInspection(Transform model, Camera camera)
        {
            this.model = model;
            this.camera = camera;
            restPosition = model.localPosition;
            restRotation = model.localRotation;
            restScale = model.localScale;

            var renderers = model.GetComponentsInChildren<Renderer>()
                .Where(renderer => renderer is MeshRenderer or SkinnedMeshRenderer).ToArray();
            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            center = model.InverseTransformPoint(bounds.center);
            radius = bounds.extents.magnitude;
            Frame();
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
            if (scroll != 0f)
                zoom = Mathf.Clamp(zoom * (scroll > 0f ? 1.16f : 1f / 1.16f), 0.65f, 1.6f);

            if (delta != Vector2.zero || scroll != 0f || aspect != camera.aspect)
                Frame();
        }

        private void Frame()
        {
            aspect = camera.aspect;
            var halfView = Depth * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * 0.5f);
            var fit = 0.37f * halfView * Mathf.Min(1f, aspect);
            model.localScale = restScale * (zoom * fit / radius);
            var target = camera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, Depth));
            model.position += target - model.TransformPoint(center);
        }

        internal void Restore()
        {
            model.SetLocalPositionAndRotation(restPosition, restRotation);
            model.localScale = restScale;
            Physics.SyncTransforms();
        }
    }
}
