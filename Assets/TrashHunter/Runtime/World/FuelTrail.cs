using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TrashHunter
{
    // Lives on the scene session, so changing tools never resets the fuel on the ground.
    internal sealed class FuelTrail : MonoBehaviour
    {
        internal const string Can = "gas-can";
        internal const string Lighter = "lighter";
        internal static bool Supports(string model) => model is Can or Lighter;
        internal static string ModelName(string model) => model == Can ? "GasCanModel" : "LighterModel";
        private const float Spacing = .077f;
        private const float WetSeconds = 60f;

        private sealed class Spot
        {
            public Collider Ground;
            public Vector3 Point;
            public float Radius = .095f;
            public float Until;
            public float IgniteAt = float.PositiveInfinity;
            public bool Burning;
        }

        private readonly List<Spot> spots = new();
        private Spot last;
        private Transform outlet;
        private Transform cap;
        private LineRenderer stream;
        private ParticleSystem flames;
        private ParticleSystem film;
        private ParticleSystem.Particle[] drops = new ParticleSystem.Particle[128];
        private float nextFlame;

        internal string Tool { get; private set; }
        internal Vector3 Offset => Tool == Can ? new(.385f, -.095f, .59f) : new(.20f, -.14f, .42f);
        internal Quaternion Rotation => Tool == Can ? Quaternion.Euler(0, -12, 98) : Quaternion.Euler(8, 25, -6);

        private void Awake()
        {
            film = Particles("Wet fuel", Resources.Load<Material>("FuelFilm"), drops.Length);
            film.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            var soft = Resources.Load<Material>("ExtinguisherFoam");
            flames = Particles("Fuel flames", Resources.Load<Material>("FuelFlame"), 4096);
            var renderer = flames.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.VerticalBillboard;
            renderer.pivot = new Vector3(0f, .42f, 0f);
            var size = flames.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
            var tint = flames.colorOverLifetime;
            tint.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] {
                new GradientColorKey(new Color(1f, .9f, .33f), 0),
                new GradientColorKey(new Color(1f, .38f, .04f), .43f),
                new GradientColorKey(new Color(.93f, .09f, .01f), 1)
            }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.9f, .5f), new GradientAlphaKey(0, 1) });
            tint.color = gradient;
            var jet = new GameObject("Fuel stream");
            jet.transform.SetParent(transform, false);
            stream = jet.AddComponent<LineRenderer>();
            stream.enabled = false;
            stream.sharedMaterial = soft;
            stream.startColor = stream.endColor = new Color(1, .96f, .79f, .61f);
            stream.startWidth = .023f;
            stream.endWidth = .014f;
            stream.positionCount = 12;
        }

        private ParticleSystem Particles(string label, Material material, int capacity)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var particles = child.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = capacity;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            particles.Play();
            return particles;
        }

        internal void Equip(Transform model, string tool)
        {
            Tool = tool;
            if (tool != Can) return;
            outlet = model.Find("Outlet");
            cap = model.Find("Cap");
            cap.gameObject.SetActive(false);
        }

        internal void Unequip()
        {
            StopPour();
            if (cap != null) cap.gameObject.SetActive(true);
            cap = outlet = null;
            Tool = null;
        }

        internal void StopPour()
        {
            stream.enabled = false;
            last = null;
        }

        internal void Use(Transform view, Mouse mouse)
        {
            var active = Tool == Can ? mouse?.leftButton.isPressed : mouse?.leftButton.wasPressedThisFrame;
            if (active != true || !Physics.Raycast(view.position, view.forward, out var hit, 3f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                hit.collider.gameObject.scene != gameObject.scene || hit.normal.y < .99f ||
                hit.collider.name is not ("Floor" or "Asphalt"))
            {
                StopPour();
                return;
            }

            if (Tool == Lighter)
            {
                foreach (var spot in spots)
                    if (spot.Ground == hit.collider && !spot.Burning && spot.Until > Time.time &&
                        Vector3.Distance(spot.Point, hit.point) <= spot.Radius)
                        spot.IgniteAt = Time.time;
                return;
            }

            stream.enabled = true;
            for (var i = 0; i < stream.positionCount; i++)
            {
                var t = (float)i / (stream.positionCount - 1);
                var point = Vector3.Lerp(outlet.position, hit.point, t);
                point.y = Mathf.Lerp(outlet.position.y, hit.point.y, t * t);
                stream.SetPosition(i, point);
            }

            if (last != null && last.Ground == hit.collider && !last.Burning)
            {
                var delta = hit.point - last.Point;
                var length = delta.magnitude;
                if (length < Spacing)
                {
                    last.Radius = Mathf.Min(.36f, last.Radius + .18f * Time.deltaTime);
                    last.Until = Time.time + WetSeconds;
                    return;
                }
                // Interpolate footsteps, never bridge a jump in aim or an occluder.
                if (length <= .65f)
                {
                    var start = last.Point;
                    for (float d = Spacing; d < length - .04f; d += Spacing)
                    {
                        var point = start + delta * (d / length);
                        if (Physics.Raycast(point + Vector3.up * .15f, Vector3.down, out var sample, .2f,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && sample.collider == hit.collider)
                            Deposit(sample.collider, sample.point);
                    }
                }
            }
            Deposit(hit.collider, hit.point);
        }

        private void Deposit(Collider ground, Vector3 point)
        {
            last = new Spot { Ground = ground, Point = point, Until = Time.time + WetSeconds };
            spots.Add(last);
        }

        internal void Extinguish(Vector3 point)
        {
            for (var i = spots.Count - 1; i >= 0; i--)
            {
                var spot = spots[i];
                if ((spot.Burning || !float.IsInfinity(spot.IgniteAt)) &&
                    Vector3.Distance(spot.Point, point) <= .22f + spot.Radius)
                    spots.RemoveAt(i);
            }
        }

        private void Update()
        {
            var now = Time.time;
            var emit = now >= nextFlame;
            if (emit) nextFlame = now + .04f;
            for (var i = spots.Count - 1; i >= 0; i--)
            {
                var spot = spots[i];
                if (spot.Until <= now)
                {
                    spots.RemoveAt(i);
                    continue;
                }
                if (!spot.Burning && spot.IgniteAt <= now)
                {
                    spot.Burning = true;
                    spot.Until = now + (spot.Radius >= .2f ? 13f : 10f);
                    foreach (var other in spots)
                    {
                        if (other.Burning || other.Ground != spot.Ground) continue;
                        var distance = Vector3.Distance(other.Point, spot.Point);
                        if (distance <= other.Radius + spot.Radius)
                            other.IgniteAt = Mathf.Min(other.IgniteAt, now + distance / 1.6f);
                    }
                }
                if (spot.Burning && emit)
                {
                    for (var f = 0; f < Mathf.CeilToInt(spot.Radius * 19); f++)
                    {
                        var offset = Random.insideUnitCircle * spot.Radius * .83f;
                        flames.Emit(new ParticleSystem.EmitParams {
                            position = spot.Point + new Vector3(offset.x, .036f, offset.y),
                            velocity = new Vector3(Random.Range(-.1f, .1f), Random.Range(.34f, .77f), 0),
                            startSize = Random.Range(.19f, .39f), startLifetime = Random.Range(.24f, .55f),
                            startColor = Color.white
                        }, 1);
                    }
                }
            }

            if (spots.Count == 0 && film.particleCount == 0) return;
            if (spots.Count > drops.Length)
            {
                System.Array.Resize(ref drops, drops.Length * 2);
                var main = film.main;
                main.maxParticles = drops.Length;
            }
            for (var i = 0; i < spots.Count; i++)
            {
                var spot = spots[i];
                drops[i] = new ParticleSystem.Particle {
                    position = spot.Point + Vector3.up * .004f, startSize = spot.Radius * 2,
                    startColor = new Color(1, 1, 1, Mathf.Clamp01((spot.Until - now) / (spot.Burning ? 1 : WetSeconds))),
                    startLifetime = 1, remainingLifetime = 1
                };
            }
            film.SetParticles(drops, spots.Count);
        }
    }
}
