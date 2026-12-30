using UnityEngine;

namespace TrashHunter
{
    [RequireComponent(typeof(Animator))]
    public sealed class ElectricianReaction : MonoBehaviour
    {
        [SerializeField] private SettlementSession session;

        private static readonly int Attention = Animator.StringToHash("Attention");
        private Animator animator;
        private float attention;

        private void Awake() => animator = GetComponent<Animator>();

        private void Update()
        {
            // Keep both loops in phase so an interruption can reverse mid-gesture.
            var engaged = session.DealerVisitor != null;
            var duration = engaged ? .48f : .68f;
            attention = Mathf.MoveTowards(attention, engaged ? 1f : 0f, Time.deltaTime / duration);
            animator.SetFloat(Attention, Mathf.SmoothStep(0f, 1f, attention));
        }
    }
}
