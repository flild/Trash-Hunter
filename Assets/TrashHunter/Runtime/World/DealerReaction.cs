using UnityEngine;

namespace TrashHunter
{
    [RequireComponent(typeof(Animator))]
    public sealed class DealerReaction : MonoBehaviour
    {
        [SerializeField] private SettlementSession session;
        [SerializeField] private Transform head;

        private Animator ledger;
        private float attention;
        private float elapsed;
        private Vector3 eyeTarget;

        private void Awake() => ledger = GetComponent<Animator>();

        private void LateUpdate()
        {
            var visitor = session.DealerVisitor;
            if (!visitor && attention == 0f) return;

            // Slow the tracing finger first. Resume the same line as the eyes drop.
            attention = Mathf.MoveTowards(attention, visitor ? 1f : 0f, Time.deltaTime / (visitor ? .46f : .62f));
            ledger.speed = 1f - Mathf.SmoothStep(0f, 1f, attention * 2f);
            if (attention == 0f)
            {
                elapsed = 0f;
                return;
            }

            elapsed += Time.deltaTime;
            if (visitor) eyeTarget = visitor.position;

            // Ledger keys both bones every frame. Share the lift with the neck, leaving the shoulders planted.
            var reading = head.rotation;
            var toward = Quaternion.LookRotation(eyeTarget - (head.position + Vector3.up * .10f));
            var nod = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.46f, .94f, elapsed));
            var listening = toward * Quaternion.Euler(1.7f + 4f * nod * nod, 0f, .9f * Mathf.Sin(elapsed * 1.8f));
            var weight = Mathf.SmoothStep(0f, 1f, attention);
            var neck = head.parent;
            neck.rotation = Quaternion.Slerp(Quaternion.identity, listening * Quaternion.Inverse(reading),
                .4f * weight) * neck.rotation;
            head.rotation = Quaternion.Slerp(reading, listening, weight);
        }
    }
}
