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
        internal const int TapeFrames = 144;
        private GameState home;
        private HomeItem recorder;
        internal bool RunningTape { get; private set; }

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

        internal void ShowHome(bool on, HomeItem? partner)
        {
            if (!on)
            {
                Stop();
                return;
            }
            if (home != null && (partner is not { } deck || !deck.Equals(recorder) ||
                deck.tapeExpedition != recorder.tapeExpedition)) Stop();
            if (runtimeMaterial == null)
            {
                LightScreen();
                runtimeMaterial.SetFloat("_TestCard", 1f);
            }
        }

        internal bool ToggleTape(GameState state, HomeItem deck)
        {
            if (!state.TryGetHomeItem(deck, out deck) || deck.tapeExpedition == 0) return false;
            if (RunningTape)
            {
                PauseTape();
                return state.Save();
            }
            if (home != null)
            {
                RunningTape = true;
                if (player.isPrepared) player.Play();
                return true;
            }

            var loaded = new HomeItem { key = HomeAppliance.Tape, expedition = deck.tapeExpedition };
            if (!state.TryGetHomeItem(loaded, out var tape)) return false;
            var clip = Resources.Load<VideoClip>(tape.recording == TapeRecording.RainYard ? "RainYard" : "Birthday");
            if (clip == null) return false;
            Stop();
            home = state;
            recorder = deck;
            RunningTape = true;
            SetUpPlayer(clip, false);
            player.prepareCompleted += BeginTape;
            player.loopPointReached += FinishTape;
            player.errorReceived += TapeError;
            player.Prepare();
            return true;
        }

        private void BeginTape(VideoPlayer source)
        {
            if (recorder.tapeFrame > 0) source.frame = recorder.tapeFrame;
            if (RunningTape) source.Play();
        }

        private void Update()
        {
            if (RunningTape && player.frame >= 0)
                home.RecordTapeFrame(recorder, Mathf.Min((int)player.frame, TapeFrames - 1));
        }

        internal void PauseTape()
        {
            if (!RunningTape) return;
            if (player.isPrepared) player.Pause();
            RunningTape = false;
        }

        private void FinishTape(VideoPlayer source)
        {
            home.RecordTapeFrame(recorder, 0);
            home.Save();
            Stop();
            ShowHome(true, null);
        }

        private void TapeError(VideoPlayer source, string message)
        {
            Debug.LogWarning(message, this);
            Stop();
            ShowHome(true, null);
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

            SetUpPlayer(film, true);
            seconds = 0;
            scheduled = stoneIdolSeen && Random.Range(0, 4) == 0;
            if (scheduled)
            {
                runtimeMaterial.SetTexture("_Room", Resources.Load<Texture2D>("CrtShelter"));
                runtimeMaterial.SetTexture("_Visitor", Resources.Load<Texture2D>("CrtVisitor"));
            }
            player.Play();
        }

        private void SetUpPlayer(VideoClip clip, bool loop)
        {
            player ??= gameObject.AddComponent<VideoPlayer>();
            texture = new RenderTexture((int)clip.width, (int)clip.height, 0, RenderTextureFormat.ARGB32)
            {
                name = "Vintage CRT film buffer",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            LightScreen();
            runtimeMaterial.mainTexture = texture;
            player.playOnAwake = false;
            player.isLooping = loop;
            player.source = VideoSource.VideoClip;
            player.clip = clip;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = texture;
            player.audioOutputMode = VideoAudioOutputMode.None;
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
                RunningTape = false;
                home = null;
                player.prepareCompleted -= BeginTape;
                player.loopPointReached -= FinishTape;
                player.errorReceived -= TapeError;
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
