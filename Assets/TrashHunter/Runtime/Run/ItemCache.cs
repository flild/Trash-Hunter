using System;
using UnityEngine;

namespace TrashHunter
{
    [Serializable]
    internal struct ItemCache
    {
        public bool closed;
        public string contents;

        internal static bool TryFindDrop(Transform view, Vector3 halfSize, Func<Collider, bool> allowsSurface,
            out Vector3 floorPoint)
        {
            var forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            if (forward == Vector3.zero)
                forward = Vector3.Cross(view.right, Vector3.up);
            var right = Vector3.Cross(Vector3.up, forward);
            for (var step = 0; step < 3; step++)
            {
                var origin = view.position + forward * (.8f + step * .45f) + right * (.45f * (step % 2 == 0 ? 1f : -1f));
                if (!Physics.Raycast(origin, Vector3.down, out var hit, 2.5f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    hit.normal.y < .95f || !allowsSurface(hit.collider))
                    continue;

                var center = hit.point + Vector3.up * (halfSize.y + .015f);
                if (Physics.CheckBox(center, halfSize, Quaternion.identity,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    continue;

                floorPoint = hit.point;
                return true;
            }

            floorPoint = default;
            return false;
        }
    }
}
