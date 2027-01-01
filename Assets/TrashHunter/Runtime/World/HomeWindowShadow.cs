using UnityEngine;

namespace TrashHunter
{
    // The mask slides across the existing glass, behind the wooden mullions.
    internal sealed class HomeWindowShadow
    {
        private readonly Renderer glass;
        private readonly Light spill;
        private readonly float intensity;
        private readonly Color tint;
        private readonly MaterialPropertyBlock block = new();
        private readonly Texture2D mask;
        private float time;

        internal HomeWindowShadow(Transform window)
        {
            glass = window.Find("Frosted panes").GetComponent<Renderer>();
            spill = window.Find("Cool window fill").GetComponent<Light>();
            intensity = spill.intensity;
            tint = glass.sharedMaterial.GetColor("_BaseColor");
            mask = FrostedProfile();
            block.SetTexture("_BaseMap", mask);
        }

        internal bool Advance(float seconds)
        {
            time += seconds;
            if (time >= 5.6f) return false;

            // Two slow steps in, a still beat, then retreat without turning.
            float travel = Mathf.Clamp01(Mathf.Min(time / 2.45f, (5.6f - time) / 2.05f));
            float stride = Mathf.Sin(travel * 2f * Mathf.PI);
            float offset = Mathf.SmoothStep(-.38f, .71f, travel);
            float lift = .026f * stride * stride;
            float shade = Mathf.SmoothStep(0f, 1f, travel * 1.65f);
            spill.intensity = intensity * (1f - .84f * shade);
            block.SetColor("_BaseColor", tint * (1f - .32f * shade));
            block.SetVector("_BaseMap_ST", new Vector4(1.6f, .7f, .5f - offset * 1.6f, .15f - lift));
            glass.SetPropertyBlock(block);
            return true;
        }

        // A metre square of diffuse transmission, with white margins for clamped UVs.
        private static Texture2D FrostedProfile()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
                { name = "Window shadow", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size - .5f, v = (y + .5f) / size;
                // Bent neck, raised back of the collar and a sloping shoulder.
                float head = new Vector2(u - .07f, (v - .575f) * .82f).magnitude - .132f;
                float chin = new Vector2(u - .14f, v - .49f).magnitude - .072f;
                float neck = Mathf.Max(Mathf.Abs(u - (v - .42f) * .42f) - .092f, v - .575f);
                float coat = Mathf.Max(Mathf.Abs(u + .034f) - .257f,
                    v - .441f + .44f * Mathf.Abs(u + .085f) + .11f * u);
                float distance = Mathf.Min(Mathf.Min(head, chin), Mathf.Min(neck, coat));
                byte light = (byte)Mathf.SmoothStep(18f, 255f, (distance + .047f) / .113f);
                pixels[y * size + x] = new Color32(light, light, light, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        internal void Stop()
        {
            if (glass != null) glass.SetPropertyBlock(null);
            if (spill != null) spill.intensity = intensity;
            Object.Destroy(mask);
        }
    }
}
