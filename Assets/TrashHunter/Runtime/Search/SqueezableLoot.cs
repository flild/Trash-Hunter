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
        private bool pressed;

        internal string ControlsKey => controlsKey;

        internal void Hold(bool pressed) => this.pressed = pressed;

        private void Awake() => ResetCompression();

        private void Update()
        {
            var target = pressed ? 100f : 0f;
            if (compression == target) return;
            compression = Mathf.MoveTowards(compression, target, 380f * Time.unscaledDeltaTime);
            mesh.SetBlendShapeWeight(0, compression);
        }

        private void OnDisable() => ResetCompression();

        internal void ResetCompression()
        {
            pressed = false;
            compression = 0f;
            if (mesh != null) mesh.SetBlendShapeWeight(0, compression);
        }
    }
}
