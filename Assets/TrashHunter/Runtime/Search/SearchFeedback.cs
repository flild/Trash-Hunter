using UnityEngine;

namespace TrashHunter
{
    internal sealed class SearchFeedback : MonoBehaviour
    {
        private enum Surface { Plastic, Wood, Metal, Paper, Cloth }

        private readonly AudioSource[] voices = new AudioSource[4];
        private AudioClip[] impacts;
        private AudioSource exertion;
        private float effortSeconds;
        private float nextExertion;
        private ParticleSystem dust;
        private Transform listener;
        private float nextImpact;
        private float nextDust;

        internal void Initialize(Transform view)
        {
            listener = view;
            nextImpact = nextDust = Time.time + 0.65f;
            impacts = new[]
            {
                MakeImpact("Plastic knock", 0.14f, 215f, 370f, 42f, 0.48f),
                MakeImpact("Hollow wood", 0.19f, 132f, 245f, 25f, 0.32f),
                MakeImpact("Sheet metal", 0.34f, 445f, 785f, 13f, 0.28f),
                MakeImpact("Cardboard rustle", 0.21f, 91f, 158f, 32f, 0.9f),
                MakeImpact("Cloth thud", 0.12f, 62f, 108f, 54f, 0.16f)
            };
            for (var i = 0; i < voices.Length; i++)
            {
                var emitter = new GameObject("Search impact " + (i + 1));
                emitter.transform.SetParent(transform, false);
                var source = emitter.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.dopplerLevel = 0f;
                source.minDistance = 1.2f;
                source.maxDistance = 8f;
                source.rolloffMode = AudioRolloffMode.Linear;
                voices[i] = source;
            }

            exertion = gameObject.AddComponent<AudioSource>();
            exertion.playOnAwake = false;
            exertion.spatialBlend = 0f;
            exertion.volume = 0.3f;
            exertion.clip = Resources.Load<AudioClip>("Exertion");

            var particles = new GameObject("Search dust");
            particles.SetActive(false);
            particles.transform.SetParent(transform, false);
            dust = particles.AddComponent<ParticleSystem>();
            var main = dust.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 72;
            main.gravityModifier = 0.12f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI);
            var emission = dust.emission;
            emission.enabled = false;
            var shape = dust.shape;
            shape.enabled = false;
            var color = dust.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.72f, 0.35f),
                    new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            var renderer = dust.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("SearchDust");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            particles.SetActive(true);
            dust.Play();
        }

        internal void PresentExertion(bool active, bool working)
        {
            if (!active)
            {
                effortSeconds = 0f;
                nextExertion = 0f;
                if (exertion.isPlaying) exertion.Stop();
                return;
            }

            effortSeconds = working ? effortSeconds + Time.deltaTime : 0f;
            if (effortSeconds < 0.35f || Time.time < nextExertion || exertion.clip == null) return;
            exertion.Play();
            nextExertion = Time.time + 3.2f;
        }

        internal void Impact(SearchItem item, Vector3 point, Vector3 normal, float speed)
        {
            if (Time.time < nextImpact || (listener.position - point).sqrMagnitude > 64f)
                return;

            var strength = Mathf.InverseLerp(0.7f, 5f, speed);
            var surface = item.Entry.modelId switch
            {
                "wooden-crate" or "wooden-hammer" => Surface.Wood,
                "desk-lamp" or "generator" or "washer" or "oven" or "fridge" or "gas-can" or "lighter" or "fire-extinguisher" or "metal-cabinet" or "wrench" or "tire-wrench" or "bearing" => Surface.Metal,
                "cardboard-box" => Surface.Paper,
                "search-sack" or "teddy-bear" => Surface.Cloth,
                _ => Surface.Plastic
            };
            foreach (var voice in voices)
            {
                if (voice.isPlaying)
                    continue;
                voice.transform.position = point;
                voice.clip = impacts[(int)surface];
                voice.volume = Mathf.Lerp(0.18f, 0.56f, strength);
                voice.pitch = Random.Range(0.92f, 1.08f);
                voice.Play();
                break;
            }
            nextImpact = Time.time + 0.075f;
            if (speed > 1.2f)
                Dust(point, normal, strength);
        }

        internal void Dust(Vector3 point, Vector3 normal, float strength)
        {
            if (Time.time < nextDust || (listener.position - point).sqrMagnitude > 36f)
                return;
            nextDust = Time.time + 0.11f;
            var count = 4 + Mathf.RoundToInt(5 * strength);
            for (var i = 0; i < count; i++)
            {
                var chip = i < 2;
                var spread = Random.insideUnitSphere;
                dust.Emit(new ParticleSystem.EmitParams
                {
                    position = point + normal * 0.023f + Vector3.ProjectOnPlane(spread, normal) * 0.035f,
                    velocity = normal * 0.32f + Vector3.up * 0.27f + spread * (chip ? 0.7f : 0.25f),
                    startColor = chip ? new Color32(170, 138, 97, 190) : new Color32(160, 143, 118, 82),
                    startSize = chip ? Random.Range(0.013f, 0.03f) : Random.Range(0.075f, 0.14f),
                    startLifetime = chip ? 0.29f : Random.Range(0.38f, 0.64f)
                }, 1);
            }
        }

        internal static AudioClip MakeImpact(string name, float duration, float fundamental, float overtone,
            float decay, float grit)
        {
            const int rate = 24000;
            var samples = new float[Mathf.RoundToInt(rate * duration)];
            var noise = new System.Random(275);
            var filteredNoise = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                var t = (float)i / rate;
                var white = (float)(2 * noise.NextDouble() - 1);
                filteredNoise = Mathf.Lerp(filteredNoise, white, 0.28f);
                var body = Mathf.Sin(2 * Mathf.PI * t * fundamental) * 0.58f +
                    Mathf.Sin(2 * Mathf.PI * t * overtone) * Mathf.Exp(-t * 9f) * 0.32f;
                var transient = (filteredNoise + white * 0.31f) * grit * Mathf.Exp(-t * 26f);
                var edge = Mathf.Min(1f, Mathf.Min(t * 2400f, (duration - t) * 140f));
                samples[i] = (body * (1f - grit * 0.68f) + transient) * Mathf.Exp(-t * decay) * edge;
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (impacts != null)
                foreach (var clip in impacts)
                    Destroy(clip);
        }
    }
}
