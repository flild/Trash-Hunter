using UnityEngine;

namespace TrashHunter
{
    public sealed class LootVisualState : MonoBehaviour
    {
        [SerializeField] private GameObject damagedParts;
        [SerializeField] private GameObject repairedParts;
        [SerializeField] private GameObject lightDirt;
        [SerializeField] private GameObject heavyDirt;

        internal static ItemGrime Show(GameObject model, string key, DirtLevel dirt, bool repaired) =>
            Apply(model, key, dirt, repaired, includeModelPatches: false);

        internal static ItemGrime ShowForRinse(GameObject model, string key, DirtLevel dirt, bool repaired) =>
            Apply(model, key, dirt, repaired, includeModelPatches: true);

        private static ItemGrime Apply(GameObject model, string key, DirtLevel dirt, bool repaired, bool includeModelPatches)
        {
            var visual = model.GetComponentInChildren<LootVisualState>(true);
            if (visual == null)
                return ItemGrime.Show(model, key, dirt, includeModelPatches);

            visual.damagedParts.SetActive(!repaired);
            visual.repairedParts.SetActive(repaired);
            // Legacy decal meshes must not participate in surface selection.
            if (includeModelPatches)
            {
                visual.lightDirt.SetActive(false);
                visual.heavyDirt.SetActive(false);
            }
            var grime = ItemGrime.Show(model, key, dirt, includeModelPatches);
            visual.lightDirt.SetActive(grime == null && dirt != DirtLevel.Clean);
            visual.heavyDirt.SetActive(grime == null && dirt == DirtLevel.Heavy);
            return grime;
        }
    }
}
