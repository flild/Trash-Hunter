using System;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace TrashHunter
{
    internal sealed class HomeHoseJet : IDisposable
    {
        private readonly GameObject root;
        private readonly LineRenderer stream;
        private readonly ParticleSystem splash;
        private readonly AudioSource flow;
        private readonly AudioSource impact;
        private float nextSplash;

        internal HomeHoseJet(Transform parent)
        {
            root = new GameObject("Hose water");
            root.transform.SetParent(parent, false);
            var material = Resources.Load<Material>("ExtinguisherFoam");
            stream = root.AddComponent<LineRenderer>();
            stream.sharedMaterial = material;
            stream.startWidth = .006f;
            stream.endWidth = .012f;
            stream.startColor = new Color(.83f, .94f, 1f, .78f);
            stream.endColor = new Color(.83f, .94f, 1f, .34f);
            stream.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            stream.receiveShadows = false;
            stream.enabled = false;

            var drops = new GameObject("Water impact");
            drops.transform.SetParent(root.transform, false);
            splash = drops.AddComponent<ParticleSystem>();
            splash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = splash.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.gravityModifier = .9f;
            main.maxParticles = 96;
            var emission = splash.emission;
            emission.enabled = false;
            var shape = splash.shape;
            shape.enabled = false;
            splash.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;

            flow = CreateSound(root, "Hose flow", .34f, false);
            impact = CreateSound(drops, "Water hitting surface", .29f, true);
            splash.Play();
        }

        internal void Spray(Vector3 outlet, Vector3 end, Vector3? normal)
        {
            stream.enabled = true;
            stream.SetPosition(0, outlet);
            stream.SetPosition(1, end);
            flow.transform.position = outlet;
            if (!flow.isPlaying)
                flow.Play();

            if (!normal.HasValue)
            {
                if (impact.isPlaying)
                    impact.Stop();
                return;
            }

            impact.transform.position = end;
            if (!impact.isPlaying)
                impact.Play();

            if (Time.time < nextSplash)
                return;
            nextSplash = Time.time + .04f;
            for (var i = 0; i < 6; i++)
            {
                var scatter = Random.insideUnitSphere;
                splash.Emit(new ParticleSystem.EmitParams
                {
                    position = end + normal.Value * .008f,
                    velocity = (normal.Value * .65f + Vector3.up * .32f + scatter * .60f) * Random.Range(.7f, 1.65f),
                    startSize = Random.Range(.008f, .018f),
                    startLifetime = Random.Range(.12f, .26f),
                    startColor = new Color32(204, 232, 247, 185)
                }, 1);
            }
        }

        internal void Stop()
        {
            if (!stream.enabled)
                return;
            stream.enabled = false;
            flow.Stop();
            impact.Stop();
            nextSplash = 0;
        }

        private static AudioSource CreateSound(GameObject target, string name, float volume, bool splash)
        {
            const int rate = 24000;
            var samples = new float[rate];
            var random = new System.Random(splash ? 481 : 462);
            var smooth = 0f;
            var slow = 0f;
            var burst = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                var white = (float)(random.NextDouble() * 2 - 1);
                smooth = Mathf.Lerp(smooth, white, splash ? .24f : .52f);
                slow = Mathf.Lerp(slow, smooth, .022f);
                if (splash)
                {
                    burst *= .987f;
                    if (random.NextDouble() < .008)
                        burst = Mathf.Max(burst, (float)random.NextDouble());
                }
                samples[i] = (smooth - slow) * (splash ? .16f + .82f * burst : .35f);
            }

            const int seam = 80;
            for (var i = 0; i < seam; i++)
                samples[i] = Mathf.Lerp(samples[^1], samples[i], (float)i / seam);

            var source = target.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.minDistance = .45f;
            source.maxDistance = 4f;
            source.volume = volume;
            source.clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            source.clip.SetData(samples, 0);
            return source;
        }

        public void Dispose()
        {
            Stop();
            Object.Destroy(flow.clip);
            Object.Destroy(impact.clip);
            Object.Destroy(root);
        }
    }
}
