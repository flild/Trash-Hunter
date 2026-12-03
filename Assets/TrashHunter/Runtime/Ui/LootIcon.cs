using System.Collections.Generic;
using UnityEngine;

namespace TrashHunter
{
    internal static class LootIcon
    {
        private static readonly Dictionary<string, Sprite> Icons = new();

        internal static Sprite Get(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
                return null;

            if (!Icons.TryGetValue(itemId, out var sprite))
            {
                sprite = Resources.Load<Sprite>($"LootIcons/{itemId}");
                Icons.Add(itemId, sprite);
            }

            return sprite;
        }
    }
}
