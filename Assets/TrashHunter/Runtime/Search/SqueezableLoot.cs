using UnityEngine;
using UnityEngine.Serialization;

namespace TrashHunter
{
    [DisallowMultipleComponent]
    public sealed class SqueezableLoot : MonoBehaviour
    {
        [FormerlySerializedAs("ribbon")]
        [SerializeField] private SkinnedMeshRenderer mesh;
        [SerializeField] private string controlsKey = "search.springControls";
        private float compression;

        internal string ControlsKey => controlsKey;

        internal void Hold(bool pressed)
        {
            var target = pressed ? 100f : 0f;
            compression = Mathf.MoveTowards(compression, target, 380f * Time.unscaledDeltaTime);
            mesh.SetBlendShapeWeight(0, compression);
        }

        internal void ResetCompression()
        {
            compression = 0f;
            mesh.SetBlendShapeWeight(0, compression);
        }
    }
}
