using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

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

        private readonly List<Image> shapeCells = new();
        private readonly List<Image> shapeIcons = new();

        public RectTransform Rect => (RectTransform)transform;

        private void Initialize()
        {
            if (background != null)
                return;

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

        public void Show(string name, bool highlighted = false, bool source = false, string itemId = null, int quarterTurns = 0)
        {
            Initialize();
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
            imageRect.localRotation = Quaternion.Euler(0, 0, -90 * quarterTurns);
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

        // Every occupied cell is drawn individually. Clip the oriented icon to the
        // same silhouette so another tile can remain visible inside a notch.
        internal void ShowPacked(string name, string itemId, BagPlacement placement, bool source)
        {
            Initialize();
            background.color = Color.clear;
            background.raycastTarget = false;
            icon.enabled = false;
            label.gameObject.SetActive(false);
            var sprite = LootIcon.Get(itemId);
            var used = 0;
            var size = Rect.rect.size;
            var odd = placement.QuarterTurns % 2 != 0;
            var iconSize = odd ? new Vector2(size.y, size.x) : size;
            // Icons are rendered on square transparent textures. Fit shaped tools to
            // their longer side so padding does not shift a head into an empty cell.
            if (!placement.IsRectangle)
                iconSize = Vector2.one * Mathf.Max(size.x, size.y);
            iconSize -= Vector2.one * 6;
            var tint = normal;
            tint.a *= source ? 0.45f : 1f;
            for (var row = 0; row < placement.Height; row++)
            for (var column = 0; column < placement.Width; column++)
            {
                if (!placement.Contains(placement.Column + column, placement.Row + row))
                    continue;
                if (used == shapeCells.Count)
                {
                    var cell = BagView.CreateCell(transform, "OccupiedCell");
                    cell.gameObject.AddComponent<RectMask2D>();
                    var part = BagView.CreateCell(cell.transform, "IconPart");
                    part.preserveAspect = true;
                    part.rectTransform.anchorMin = part.rectTransform.anchorMax = new Vector2(0, 1);
                    part.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    shapeCells.Add(cell);
                    shapeIcons.Add(part);
                }
                var fill = shapeCells[used];
                BagView.PositionCell(fill.rectTransform, column, row, 1);
                fill.color = tint;
                fill.gameObject.SetActive(true);
                var partIcon = shapeIcons[used++];
                partIcon.sprite = sprite;
                partIcon.enabled = sprite != null;
                partIcon.color = new Color(1, 1, 1, source ? 0.45f : 1f);
                var partRect = partIcon.rectTransform;
                partRect.anchoredPosition = new Vector2(size.x / 2 - column * BagView.CellSize - 1,
                    -size.y / 2 + row * BagView.CellSize + 1);
                partRect.sizeDelta = iconSize;
                partRect.localRotation = Quaternion.Euler(0, 0, -90 * placement.QuarterTurns);
            }
            for (var i = used; i < shapeCells.Count; i++)
                shapeCells[i].gameObject.SetActive(false);
            if (sprite == null && used > 0)
            {
                // Use the first occupied cell as a fallback for items without icons.
                label.gameObject.SetActive(true);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = new Vector2(0, 1);
                label.rectTransform.anchoredPosition = shapeCells[0].rectTransform.anchoredPosition + new Vector2(2, -2);
                label.rectTransform.sizeDelta = Vector2.one * (BagView.CellSize - 6);
                label.fontSize = 12;
                label.text = name;
            }
        }
    }
}
