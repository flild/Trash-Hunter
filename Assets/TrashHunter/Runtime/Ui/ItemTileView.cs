using UnityEngine;

namespace TrashHunter
{
    [RequireComponent(typeof(UnityEngine.UI.Image))]
    public sealed class ItemTileView : MonoBehaviour
    {
        private UnityEngine.UI.Image background;
        private UnityEngine.UI.Text label;
        private UnityEngine.UI.Image icon;
        private Vector2 labelAnchorMax;
        private Vector2 labelInset;
        private Color normal;
        private int defaultFontSize;
        private float labelWidth = -1f;

        public RectTransform Rect => (RectTransform)transform;

        public void Show(string name, bool highlighted = false, bool source = false, string itemId = null)
        {
            if (background == null)
            {
                background = GetComponent<UnityEngine.UI.Image>();
                label = GetComponentInChildren<UnityEngine.UI.Text>(true);
                normal = background.color;
                defaultFontSize = label.fontSize;
                labelAnchorMax = label.rectTransform.anchorMax;
                labelInset = label.rectTransform.offsetMin;

                var image = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                image.transform.SetParent(transform, false);
                image.transform.SetAsFirstSibling();
                icon = image.GetComponent<UnityEngine.UI.Image>();
                icon.raycastTarget = false;
                icon.preserveAspect = true;

            }

            var sprite = LootIcon.Get(itemId);
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            icon.color = new Color(1f, 1f, 1f, source ? 0.45f : 1f);
            var compact = Rect.rect.height < 50f;
            var imageRect = icon.rectTransform;
            imageRect.anchorMin = compact ? Vector2.zero : new Vector2(0f, 0.34f);
            imageRect.anchorMax = compact ? Vector2.up : Vector2.one;
            imageRect.offsetMin = new Vector2(4f, 3f);
            imageRect.offsetMax = compact ? new Vector2(35f, -3f) : new Vector2(-4f, -3f);
            var caption = label.rectTransform;
            var captionEnd = caption.offsetMax;
            caption.anchorMax = sprite == null || compact ? labelAnchorMax : new Vector2(labelAnchorMax.x, 0.34f);
            caption.offsetMin = sprite != null && compact ? new Vector2(39f, labelInset.y) : labelInset;
            caption.offsetMax = captionEnd;

            var width = label.rectTransform.rect.width;
            if (label.text != name || !Mathf.Approximately(labelWidth, width))
            {
                labelWidth = width;
                label.text = name;
                label.fontSize = defaultFontSize;
                var preferredWidth = label.preferredWidth;
                if (width > 0f && preferredWidth > width)
                    label.fontSize = Mathf.Max(12, Mathf.FloorToInt(defaultFontSize * width / preferredWidth));
            }
            var tint = highlighted ? Color.Lerp(normal, new Color32(240, 199, 118, 255), 0.25f) : normal;
            tint.a *= source ? 0.45f : 1f;
            background.color = tint;
        }
    }
}
