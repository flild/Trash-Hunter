#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;

namespace TrashHunter
{
    public sealed class ItemTestWashStation : MonoBehaviour
    {
        [SerializeField] private bool rinse;

        internal string Hint(SearchItem item, Vector3 contact, Keyboard keyboard, UiStrings strings)
        {
            if (item == null || !item.HeldInWorld)
                return strings.Get(rinse ? "itemTest.washBring" : "itemTest.soilBring");
            if (item.Shape.bounds.SqrDistance(contact) > 1.1f * 1.1f)
                return strings.Get("itemTest.moveCloser");

            if (!rinse)
            {
                if (keyboard?.eKey.wasPressedThisFrame == true)
                    ItemGrime.SoilPreview(item);
                return strings.Get(keyboard?.eKey.isPressed == true && item.GetComponent<ItemGrime>() != null
                    ? "itemTest.soiled" : "itemTest.soil");
            }

            var grime = item.GetComponent<ItemGrime>();
            if (grime?.HasPreviewDirt != true)
                return strings.Get("itemTest.clean");
            if (keyboard?.eKey.isPressed != true)
                return strings.Get("itemTest.wash");

            grime.RinsePreview(Time.deltaTime);
            return grime.HasPreviewDirt
                ? string.Format(strings.Get("itemTest.washing"), Mathf.FloorToInt(grime.PreviewRinseProgress * 100f))
                : strings.Get("itemTest.clean");
        }
    }
}
#endif
