using System;
using UnityEngine;

namespace TrashHunter
{
    internal sealed class LampWash : IDisposable
    {
        private readonly ItemGrime grime;
        private readonly WorkbenchSurfaces surfaces;
        private readonly ItemGrime.Patch[] patches;
        private readonly ulong[] lastPass;
        private Vector2? previousPointer;

        internal LampWash(GameObject model, ItemGrime grime)
        {
            this.grime = grime;
            surfaces = new WorkbenchSurfaces(model);
            Physics.SyncTransforms();
            patches = grime.BeginContacts(surfaces);
            lastPass = new ulong[patches.Length];
        }

        internal void EndStroke() => previousPointer = null;

        internal bool Stroke(Camera camera, Vector2 pointer, bool freshPress)
        {
            if (freshPress)
                EndStroke();
            if (!camera.pixelRect.Contains(pointer))
            {
                EndStroke();
                return false;
            }

            var start = previousPointer ?? pointer;
            if (previousPointer.HasValue && start == pointer)
                return false;

            previousPointer = pointer;
            Physics.SyncTransforms();
            var step = Mathf.Max(2f, camera.pixelHeight * 0.006f);
            var samples = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(start, pointer) / step));
            var complete = false;
            for (var i = 1; i <= samples && !complete; i++)
            {
                var position = Vector2.Lerp(start, pointer, (float)i / samples);
                complete = WipeAt(camera.ScreenPointToRay(position), camera.farClipPlane);
            }

            Flush();
            return complete;
        }

        internal Transform HitVisible(Ray ray, float distance, out RaycastHit hit)
        {
            var blocked = Physics.Raycast(ray, out var obstacle, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (blocked)
                distance = obstacle.distance;
            var surface = surfaces.HitContact(ray, distance, out hit);
            if (surface == null && blocked)
                hit = obstacle;
            return surface;
        }

        internal bool Rinse(Transform surface, RaycastHit contact, Vector3 eye, Vector3 outlet)
        {
            var complete = Wipe(surface, contact, point => Reaches(eye, point) && Reaches(outlet, point));
            Flush();
            return complete;

            bool Reaches(Vector3 origin, Vector3 point)
            {
                const float tolerance = .002f;
                var direction = point - origin;
                var hitSurface = HitVisible(new Ray(origin, direction.normalized), direction.magnitude + tolerance, out var hit);
                return hitSurface == surface && (hit.point - point).sqrMagnitude <= tolerance * tolerance;
            }
        }

        private bool WipeAt(Ray ray, float distance)
        {
            var surface = surfaces.HitContact(ray, distance, out var hit);
            return surface != null && Wipe(surface, hit);
        }

        private void Flush()
        {
            foreach (var patch in patches)
                patch.Flush();
        }

        private bool Wipe(Transform surface, RaycastHit hit, Func<Vector3, bool> visible = null)
        {
            var changed = false;
            var clean = true;
            for (var index = 0; index < patches.Length; index++)
            {
                var patch = patches[index];
                lastPass[index] = patch.Surface == surface ? patch.WipeVisible(hit.point, hit.normal, visible) : 0;
                changed |= lastPass[index] != 0;
                clean &= patch.IsClean;
            }
            return changed && clean;
        }

        internal void RestoreFinalContact()
        {
            for (var index = 0; index < patches.Length; index++)
                patches[index].Restore(lastPass[index]);
            Array.Clear(lastPass, 0, lastPass.Length);
        }

        public void Dispose()
        {
            if (grime != null)
                grime.ResetContacts();
            surfaces.Dispose();
        }
    }
}
