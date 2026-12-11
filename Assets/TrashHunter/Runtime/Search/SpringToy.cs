using UnityEngine;

namespace TrashHunter
{
    [DisallowMultipleComponent]
    public sealed class SpringToy : MonoBehaviour
    {
        [SerializeField] private SkinnedMeshRenderer ribbon;
        private float compression;

        internal void Hold(bool pressed)
        {
            var target = pressed ? 100f : 0f;
            compression = Mathf.MoveTowards(compression, target, 380f * Time.unscaledDeltaTime);
            ribbon.SetBlendShapeWeight(0, compression);
        }

        internal void ResetCompression()
        {
            compression = 0f;
            ribbon.SetBlendShapeWeight(0, compression);
        }
    }
}
