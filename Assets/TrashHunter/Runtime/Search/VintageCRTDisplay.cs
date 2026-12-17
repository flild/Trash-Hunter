using UnityEngine;
using UnityEngine.Video;

namespace TrashHunter
{
    public sealed class VintageCRTDisplay : MonoBehaviour
    {
        [SerializeField] private Renderer screen;
        [SerializeField] private Material screenMaterial;
        [SerializeField] private VideoClip film;

        private Material runtimeMaterial;
        private RenderTexture texture;
        private VideoPlayer player;
        private bool playing;

        public bool IsPlaying => playing;

        internal void Toggle()
        {
            if (IsPlaying)
            {
                player.Stop();
                playing = false;
                screen.sharedMaterial = screenMaterial;
                player.targetTexture = null;
                player.clip = null;
                DestroyRuntime(runtimeMaterial);
                runtimeMaterial = null;
                texture.Release();
                DestroyRuntime(texture);
                texture = null;
                return;
            }

            if (film == null || screen == null)
                return;

            player ??= gameObject.AddComponent<VideoPlayer>();
            texture ??= new RenderTexture(320, 180, 0, RenderTextureFormat.ARGB32)
            {
                name = "Vintage CRT film buffer",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            runtimeMaterial ??= new Material(screenMaterial) { name = "Vintage CRT playing screen" };
            runtimeMaterial.mainTexture = texture;
            screen.sharedMaterial = runtimeMaterial;
            player.playOnAwake = false;
            player.isLooping = true;
            player.source = VideoSource.VideoClip;
            player.clip = film;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = texture;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.Play();
            playing = true;
        }

        private void OnDestroy()
        {
            if (player != null)
                player.Stop();
            playing = false;
            if (texture != null)
                texture.Release();
            DestroyRuntime(runtimeMaterial);
        }

        private static void DestroyRuntime(Object value)
        {
            if (value == null)
                return;
            if (Application.isPlaying)
                Destroy(value);
            else
                DestroyImmediate(value);
        }
    }
}
