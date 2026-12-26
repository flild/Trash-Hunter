using UnityEngine;

namespace TrashHunter
{
    internal sealed class CacheInspection
    {
        private float rotation;
        private float lastKnock = float.NegativeInfinity;
        private bool feltResistance;
        private static AudioClip knock;

        internal string Clue { get; private set; }

        internal string OpenAction(string id, ItemCache cache) => id switch
        {
            ItemCache.Tin when !cache.opened => "cache.openLid",
            ItemCache.Bear when cache.closed && feltResistance => "cache.openSeam",
            _ => null
        };

        internal void TurnTin(Vector2 movement, Vector3 position)
        {
            rotation += movement.magnitude * .55f;
            if (rotation < 27f || Time.unscaledTime - lastKnock < .55f) return;
            rotation = 0f;
            lastKnock = Time.unscaledTime;
            Clue = "cache.knock";
            if (knock == null)
                knock = SearchFeedback.MakeImpact("Muffled tin knock", .14f, 175f, 418f, 34f, .22f);
            AudioSource.PlayClipAtPoint(knock, position, .4f);
        }

        internal void Squeeze(SqueezableLoot bear, bool pressed, bool closed)
        {
            bear.Hold(pressed, closed);
            if (!bear.ReachedResistance) return;
            feltResistance = true;
            Clue = "cache.resistance";
        }
    }
}
