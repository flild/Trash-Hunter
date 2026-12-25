using UnityEngine;

namespace TrashHunter
{
    internal sealed class StoneIdol : MonoBehaviour
    {
        internal const string Id = "stone-idol";
        internal const int FirstDay = 5;
        internal const float InspectionFit = .63f;
        private const float WakeDistance = 2.8f;
        private const float OpenSeconds = .46f;
        private const float GazeResponse = .13f;
        private const float GazeSideLimit = 54f;
        private const float GazeUpLimit = 45f;
        private const float GazeDownLimit = 38f;
        private const float BlinkClose = .095f;
        private const float BlinkHold = .04f;
        private const float BlinkOpen = .185f;

        [SerializeField] private Transform socket;
        [SerializeField] private Transform gaze;
        [SerializeField] private Transform upperLid;
        [SerializeField] private Transform lowerLid;

        private Transform displayViewer;
        private Vector2 gazeAngles;
        private float openness;
        private float untilBlink = 1.15f;
        private int blinkIndex;
        private bool awakened;

        internal Quaternion InspectionFront =>
            Quaternion.Euler(0f, 180f, 0f) * Quaternion.Inverse(Quaternion.Inverse(transform.rotation) * socket.rotation);

        internal static bool MayAppear(RunSnapshot run) =>
            run.Yard == SearchYard.Service && run.hasSold &&
            run.expedition >= FirstDay && !run.stoneIdolSeen;

        internal void Restore(bool seen)
        {
            awakened = seen;
            openness = seen ? 1f : 0f;
            untilBlink = 1.15f;
            blinkIndex = 0;
            PoseLids(openness);
            gazeAngles = Vector2.zero;
            gaze.localRotation = Quaternion.identity;
        }

        internal void SetDisplayViewer(Camera camera) => displayViewer = camera.transform;

        private void LateUpdate()
        {
            if (displayViewer != null)
                Follow(displayViewer, null, Time.deltaTime, inHand: true);
        }

        internal bool Follow(Transform viewer, Collider shape, float seconds, bool inHand)
        {
            var offset = viewer.position - socket.position;
            if (offset.sqrMagnitude < .000001f)
                return false;

            var direction = offset.normalized;
            var local = socket.InverseTransformDirection(direction);
            // Fold rear directions onto the forward hemisphere so crossing directly behind stays smooth.
            var yaw = Mathf.Atan2(local.x, Mathf.Abs(local.z)) * Mathf.Rad2Deg;
            var pitch = -Mathf.Asin(Mathf.Clamp(local.y, -1f, 1f)) * Mathf.Rad2Deg;
            var target = new Vector2(Mathf.Clamp(pitch, -GazeUpLimit, GazeDownLimit),
                Mathf.Clamp(yaw, -GazeSideLimit, GazeSideLimit));
            var step = Vector2.Lerp(gazeAngles, target, 1f - Mathf.Exp(-seconds / GazeResponse));
            gazeAngles = Vector2.MoveTowards(gazeAngles, step, 320f * seconds);
            gaze.localRotation = Quaternion.Euler(gazeAngles.x, gazeAngles.y, 0f);

            var watching = inHand || (offset.sqrMagnitude <= WakeDistance * WakeDistance &&
                Vector3.Dot(direction, socket.forward) > .27f && Vector3.Dot(-direction, viewer.forward) > .96f &&
                Physics.Raycast(viewer.position, -direction, out var hit, WakeDistance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == shape);

            if (!awakened)
            {
                openness = Mathf.MoveTowards(openness, watching ? 1f : 0f, seconds / OpenSeconds);
                PoseLids(openness);
                awakened = openness >= 1f;
                return awakened;
            }

            Blink(seconds);
            return watching;
        }

        private void Blink(float seconds)
        {
            untilBlink -= seconds;
            var age = -untilBlink;
            if (age <= 0f)
            {
                PoseLids(1f);
                return;
            }

            if (age < BlinkClose)
                PoseLids(1f - Mathf.SmoothStep(0f, 1f, age / BlinkClose));
            else
                PoseLids(Mathf.SmoothStep(0f, 1f, (age - BlinkClose - BlinkHold) / BlinkOpen));

            if (age >= BlinkClose + BlinkHold + BlinkOpen)
            {
                blinkIndex++;
                untilBlink = blinkIndex % 4 == 2 ? .29f : 3.2f + 1.5f * Mathf.Abs(Mathf.Sin(blinkIndex * 1.71f));
            }
        }

        private void PoseLids(float value)
        {
            var eased = Mathf.SmoothStep(0f, 1f, value);
            upperLid.localRotation = Quaternion.Euler(-61f * eased, 0f, 0f);
            lowerLid.localRotation = Quaternion.Euler(42f * eased, 0f, 0f);
        }
    }
}
