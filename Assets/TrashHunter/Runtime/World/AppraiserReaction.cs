using UnityEngine;

namespace TrashHunter
{
    [RequireComponent(typeof(Animator))]
    public sealed class AppraiserReaction : MonoBehaviour
    {
        [SerializeField] private SettlementSession session;

        private static readonly int Attention = Animator.StringToHash("Attention");
        private Animator animator;
        private float focus;

        private void Awake() => animator = GetComponent<Animator>();

        private void Update()
        {
            // Lower the cards before raising the reference beside the radio.
            var target = !session.DealerVisitor ? 0f : session.InspectingRadio ? 2f : 1f;
            var duration = target == 0f ? .7f : target == 1f ? .42f : .54f;
            focus = Mathf.MoveTowards(focus, target, Time.deltaTime / duration);
            var from = Mathf.Floor(focus);
            animator.SetFloat(Attention, from + Mathf.SmoothStep(0f, 1f, focus - from));
        }
    }
}
