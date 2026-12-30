using UnityEngine;

namespace TrashHunter
{
    [RequireComponent(typeof(Animator))]
    public sealed class DealerReaction : MonoBehaviour
    {
        [SerializeField] private SettlementSession session;
        [SerializeField] private Transform head;

        private Animator work;
        private float attention;
        private float elapsed;
        private float inspection;
        private Vector3 eyeTarget;

        private void Awake() => work = GetComponent<Animator>();

        private void LateUpdate()
        {
            var visitor = session.DealerVisitor;
            if (!visitor && attention == 0f) return;

            // Pause the working hands, then resume at the same point as the eyes drop.
            attention = Mathf.MoveTowards(attention, visitor ? 1f : 0f, Time.deltaTime / (visitor ? .46f : .62f));
            work.speed = 1f - Mathf.SmoothStep(0f, 1f, attention * 2f);
            if (attention == 0f)
            {
                elapsed = 0f;
                inspection = 0f;
                return;
            }

            elapsed += Time.deltaTime;
            if (visitor) eyeTarget = visitor.position;

            // The work clip keys both bones every frame. Share the lift with the neck, leaving the shoulders planted.
            var working = head.rotation;
            var toward = Quaternion.LookRotation(eyeTarget - (head.position + Vector3.up * .10f));
            var nod = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.46f, .94f, elapsed));
            inspection = Mathf.MoveTowards(inspection, session.ShowingPawnshopItem ? 1f : 0f, Time.deltaTime / .42f);
            var dip = Mathf.SmoothStep(0f, 19f, inspection);
            var listening = toward * Quaternion.Euler(1.7f + dip + 4f * nod * nod, 0f, .9f * Mathf.Sin(elapsed * 1.8f));
            var weight = Mathf.SmoothStep(0f, 1f, attention);
            var neck = head.parent;
            neck.rotation = Quaternion.Slerp(Quaternion.identity, listening * Quaternion.Inverse(working),
                .4f * weight) * neck.rotation;
            head.rotation = Quaternion.Slerp(working, listening, weight);
        }
    }
}
