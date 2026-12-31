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
        private const float LeadIn = 2f;
        private const float Duration = 6f;
        private static readonly int Elapsed = Shader.PropertyToID("_Elapsed");
        private float seconds;
        private bool scheduled;

        public bool IsPlaying => texture != null;

        private void LightScreen()
        {
            runtimeMaterial = new Material(Resources.Load<Shader>("CrtBroadcast")) { name = "Vintage CRT playing screen" };
            // The cabinet uses an atlas. Project the whole picture across the curved glass instead.
            var bounds = screen.localBounds;
            runtimeMaterial.SetVector("_Glass", new Vector4(-1 / bounds.size.x, 1 / bounds.size.z,
                bounds.max.x / bounds.size.x, -bounds.min.z / bounds.size.z));
            screen.sharedMaterial = runtimeMaterial;
        }

        internal void ShowTestCard(bool on)
        {
            if (!on) Stop();
            else if (runtimeMaterial == null)
            {
                LightScreen();
                runtimeMaterial.SetFloat("_TestCard", 1f);
            }
        }

        internal void Toggle(bool stoneIdolSeen)
        {
            if (IsPlaying)
            {
                Stop();
                return;
            }

            if (film == null || screen == null)
                return;

            player ??= gameObject.AddComponent<VideoPlayer>();
            texture ??= new RenderTexture((int)film.width, (int)film.height, 0, RenderTextureFormat.ARGB32)
            {
                name = "Vintage CRT film buffer",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            LightScreen();
            runtimeMaterial.mainTexture = texture;
            seconds = 0;
            scheduled = stoneIdolSeen && Random.Range(0, 4) == 0;
            if (scheduled)
            {
                runtimeMaterial.SetTexture("_Room", Resources.Load<Texture2D>("CrtShelter"));
                runtimeMaterial.SetTexture("_Visitor", Resources.Load<Texture2D>("CrtVisitor"));
            }
            player.playOnAwake = false;
            player.isLooping = true;
            player.source = VideoSource.VideoClip;
            player.clip = film;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = texture;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.Play();
        }

        internal void AdvanceBroadcast(float deltaTime)
        {
            if (!scheduled || !player.isPlaying || player.frame < 0)
                return;
            seconds += deltaTime;
            if (seconds < LeadIn) return;
            // The silent film keeps running behind the signal, including when it loops.
            scheduled = seconds < LeadIn + Duration;
            runtimeMaterial.SetFloat(Elapsed, scheduled ? seconds - LeadIn : -1f);
        }

        private void OnDisable() => Stop();

        private void Stop()
        {
            if (runtimeMaterial == null) return;
            scheduled = false;
            if (player != null)
            {
                player.Stop();
                player.targetTexture = null;
                player.clip = null;
            }
            if (screen != null) screen.sharedMaterial = screenMaterial;
            DestroyRuntime(runtimeMaterial);
            runtimeMaterial = null;
            if (texture == null) return;
            texture.Release();
            DestroyRuntime(texture);
            texture = null;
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
