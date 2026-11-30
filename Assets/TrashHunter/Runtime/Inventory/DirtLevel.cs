using UnityEngine;

namespace TrashHunter
{
    internal enum DirtLevel { Clean = 0, Light = 1, Heavy = 2 }

    internal static class DirtAppearance
    {
        private static readonly Color DustTint = new(0.41f, 0.32f, 0.22f);

        internal static Color Tint(Color paint, DirtLevel dirt) => dirt switch
        {
            DirtLevel.Light => Color.Lerp(paint, DustTint, 0.32f),
            DirtLevel.Heavy => Color.Lerp(paint, DustTint, 0.72f),
            _ => paint
        };
    }
}
