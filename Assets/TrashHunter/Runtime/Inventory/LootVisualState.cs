using UnityEngine;

namespace TrashHunter
{
    public sealed class LootVisualState : MonoBehaviour
    {
        [SerializeField] private GameObject damagedParts;
        [SerializeField] private GameObject repairedParts;
        [SerializeField] private GameObject lightDirt;
        [SerializeField] private GameObject heavyDirt;

        internal static void Show(GameObject model, DirtLevel dirt, bool repaired)
        {
            var visual = model.GetComponentInChildren<LootVisualState>(true);
            if (visual == null)
                return;

            visual.damagedParts.SetActive(!repaired);
            visual.repairedParts.SetActive(repaired);
            visual.lightDirt.SetActive(dirt != DirtLevel.Clean);
            visual.heavyDirt.SetActive(dirt == DirtLevel.Heavy);
        }
    }
}
