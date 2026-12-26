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
        private bool restrained;

        internal string ControlsKey => controlsKey;
        internal bool ReachedResistance => restrained && pressed && compression == 35f;

        internal void Hold(bool pressed, bool restrained = false)
        {
            this.pressed = pressed;
            this.restrained = restrained;
        }

        private void Awake() => ResetCompression();

        private void Update()
        {
            var target = pressed ? (restrained ? 35f : 100f) : 0f;
            if (compression == target) return;
            compression = Mathf.MoveTowards(compression, target, 380f * Time.unscaledDeltaTime);
            mesh.SetBlendShapeWeight(0, compression);
        }

        private void OnDisable() => ResetCompression();

        internal void ResetCompression()
        {
            pressed = false;
            restrained = false;
            compression = 0f;
            if (mesh != null) mesh.SetBlendShapeWeight(0, compression);
        }
    }
}
