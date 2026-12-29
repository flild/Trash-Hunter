using UnityEngine;

namespace TrashHunter
{
    public sealed class StairwellLights : MonoBehaviour
    {
        [SerializeField] private MeshRenderer[] panes;
        [SerializeField] private Material litGlass;

        private SearchSession session;
        private int floor;
        private float delay;

        internal static bool Roll(int seed, int expedition, SearchYard yard) =>
            yard == SearchYard.Residential && PileRules.AllowsEvent(expedition, yard) &&
            new System.Random(seed ^ 0x26B58A41).Next(10) == 0;

        internal void Begin(SearchSession owner)
        {
            session = owner;
            // Cover the baked windows only for this visit. The middle one is normally lit.
            foreach (var pane in panes)
                pane.enabled = true;
            delay = .7f;
            enabled = true;
        }

        private void Update()
        {
            if (!session || !session.ActivePlayer) return;
            delay -= Time.deltaTime;
            if (delay > 0f) return;

            panes[floor++].sharedMaterial = litGlass;
            delay = 1.15f;
            if (floor == panes.Length) enabled = false;
        }
    }
}
