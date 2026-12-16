using UnityEngine;

namespace TrashHunter
{
    [DisallowMultipleComponent]
    public sealed class RetroMobileAntenna : MonoBehaviour
    {
        internal const string ItemId = "retro-mobile-a";
        private const float FoldedLength = 0.12f;
        private const float TravelTime = 0.22f;

        [SerializeField] private Transform antenna;
        [SerializeField] private Vector3 extendedScale;
        private float extension = 1f;

        internal bool IsFolded { get; private set; }

        internal void SetFolded(bool folded, bool immediately = false)
        {
            IsFolded = folded;
            if (immediately)
                SetExtension(folded ? 0f : 1f);
        }

        private void Update()
        {
            var target = IsFolded ? 0f : 1f;
            if (extension != target)
                SetExtension(Mathf.MoveTowards(extension, target, Time.unscaledDeltaTime / TravelTime));
        }

        private void SetExtension(float value)
        {
            extension = value;
            var scale = extendedScale;
            scale.z *= Mathf.Lerp(FoldedLength, 1f, Mathf.SmoothStep(0f, 1f, value));
            antenna.localScale = scale;
        }
    }
}
