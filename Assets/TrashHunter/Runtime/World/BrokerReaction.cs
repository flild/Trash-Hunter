using UnityEngine;

namespace TrashHunter
{
    [RequireComponent(typeof(Animator))]
    public sealed class BrokerReaction : MonoBehaviour
    {
        [SerializeField] private SettlementSession session;

        private static readonly int Attention = Animator.StringToHash("Attention");
        private Animator animator;
        private float focus;

        private void Awake() => animator = GetComponent<Animator>();

        private void Update()
        {
            // Moving through the visitor pose takes the lens away from the face between appraisals.
            var target = !session.DealerVisitor ? 0f : session.ShowingPawnshopItem ? 2f : 1f;
            focus = Mathf.MoveTowards(focus, target, Time.deltaTime / .45f);
            var from = Mathf.Floor(focus);
            animator.SetFloat(Attention, from + Mathf.SmoothStep(0f, 1f, focus - from));
        }
    }
}
