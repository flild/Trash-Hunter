using UnityEngine;

namespace TrashHunter
{
    internal sealed class StoneIdol : MonoBehaviour
    {
        internal const string Id = "stone-idol";
        internal const int FirstDay = 5;
        private const float WakeDistance = 2.8f;
        private const float OpenSeconds = .46f;
        private const float GazeDegreesPerSecond = 170f;

        [SerializeField] private Transform socket;
        [SerializeField] private Transform gaze;
        [SerializeField] private Transform upperLid;
        [SerializeField] private Transform lowerLid;

        private float openness;
        private bool awakened;

        internal static bool MayAppear(RunSnapshot run) =>
            run.Yard == SearchYard.Service && run.hasSold &&
            run.expedition >= FirstDay && !run.stoneIdolSeen;

        internal void Restore(bool seen)
        {
            awakened = seen;
            SetLids(seen ? 1f : 0f);
            gaze.localRotation = Quaternion.identity;
        }

        internal bool Follow(Transform viewer, Collider shape, float seconds)
        {
            var offset = viewer.position - socket.position;
            var direction = offset.normalized;
            var inFront = Vector3.Dot(direction, socket.forward) > .27f;
            var watching = inFront && offset.sqrMagnitude <= WakeDistance * WakeDistance &&
                Vector3.Dot(-direction, viewer.forward) > .96f &&
                Physics.Raycast(viewer.position, -direction, out var hit, WakeDistance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == shape;

            if (!awakened && !watching)
            {
                SetLids(Mathf.MoveTowards(openness, 0f, seconds / OpenSeconds));
                return false;
            }

            SetLids(Mathf.MoveTowards(openness, 1f, seconds / OpenSeconds));
            if (inFront)
            {
                var gazeTarget = Quaternion.FromToRotation(Vector3.forward, socket.InverseTransformDirection(direction));
                gaze.localRotation = Quaternion.RotateTowards(gaze.localRotation,
                    Quaternion.RotateTowards(Quaternion.identity, gazeTarget, 37f), seconds * GazeDegreesPerSecond);
            }

            awakened |= watching && openness >= 1f;
            return awakened && watching;
        }

        private void SetLids(float value)
        {
            openness = value;
            var eased = Mathf.SmoothStep(0f, 1f, openness);
            upperLid.localRotation = Quaternion.Euler(-54f * eased, 0f, 0f);
            lowerLid.localRotation = Quaternion.Euler(38f * eased, 0f, 0f);
        }
    }
}
