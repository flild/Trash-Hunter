using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TrashHunter
{
    public sealed class BagView : MonoBehaviour
    {
        public const int CellSize = 25;

        [SerializeField] private RectTransform grid;
        [SerializeField] private RectTransform itemTile;
        [SerializeField] private GameObject[] backpackRow;
        [SerializeField] private Image preview;
        [SerializeField] private Image[] previewEdges;
        [SerializeField] private Text title;
        [SerializeField] private Text selection;
        [SerializeField] private Text feedback;
        [SerializeField] private Text controls;
        [SerializeField] private Text handTitle;
        [SerializeField] private ItemTileView handSlot;
        [SerializeField] private ItemTileView pointerTile;

        private static readonly Color Accent = new Color32(240, 199, 118, 255);
        private static readonly Color Error = new Color32(255, 170, 149, 255);
        private static readonly Color Neutral = new Color32(232, 225, 208, 255);
        private readonly List<ItemTileView> tiles = new();
        private readonly List<Image> cells = new();
        private readonly List<Image> previewCells = new();
        private int columns = BagInventory.Columns;
        private UiStrings strings;
        private int rows = BagInventory.Rows;

        private void Awake()
        {
            // The existing HUD supplies the panel, tile template and preview layer.
            // Its coarse background cells are replaced by the active inventory grid.
            foreach (Transform child in grid)
                if (child.name.StartsWith("Cell") || child.name.StartsWith("ColumnGuide") || child.name.StartsWith("RowGuide"))
                    child.gameObject.SetActive(false);
            foreach (var edge in previewEdges)
                edge.gameObject.SetActive(false);
            preview.color = Color.clear;
            preview.transform.SetAsLastSibling();
            ResizeGrid(columns, rows);
            OnRectTransformDimensionsChange();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (title == null)
                return;

            // The needs HUD remains visible above the large cart panel.
            var topClearance = columns == BagInventory.CartColumns ? 86f : 0f;
            var bounds = ((RectTransform)transform).rect.size - Vector2.one * 32f - Vector2.up * topClearance;
            var panel = (RectTransform)title.transform.parent;
            var size = panel.rect.size;
            var scale = Mathf.Clamp(Mathf.Min(bounds.x / size.x, bounds.y / size.y), 0.01f, 1f);
            panel.localScale = Vector3.one * scale;
            panel.anchoredPosition = new Vector2(panel.anchoredPosition.x, -topClearance / 2f);
        }

        internal void SetStrings(UiStrings uiStrings)
        {
            strings = uiStrings;
            title.text = strings.Get("bag.title");
            handTitle.text = strings.Get("bag.handSlot");
            controls.text = strings.Get("bag.dragControls");
        }

        private void SetGrid(BagInventory bag)
        {
            if (bag.Width == columns && bag.Height == rows)
                return;

            ResizeGrid(bag.Width, bag.Height);
            title.text = strings.Get(columns == BagInventory.CartColumns ? "bag.cart" :
                rows == BagInventory.BackpackRows ? "bag.backpack" : "bag.title");
        }

        private void ResizeGrid(int width, int height)
        {
            var delta = new Vector2(width * CellSize, height * CellSize) - grid.rect.size;
            columns = width;
            rows = height;
            grid.sizeDelta += delta;
            // Preserve the grid's left margin and the hand slot's right margin.
            grid.anchoredPosition -= Vector2.right * (delta.x * grid.anchorMin.x);
            handSlot.Rect.anchoredPosition += Vector2.right * (delta.x * (1f - handSlot.Rect.anchorMin.x));
            handTitle.rectTransform.anchoredPosition += Vector2.right * (delta.x * (1f - handTitle.rectTransform.anchorMin.x));
            ((RectTransform)title.transform.parent).sizeDelta += delta;
            selection.rectTransform.anchoredPosition -= Vector2.up * delta.y;
            feedback.rectTransform.anchoredPosition -= Vector2.up * delta.y;
            controls.rectTransform.anchoredPosition -= Vector2.up * delta.y;
            BuildCells();
            OnRectTransformDimensionsChange();
        }

        private void BuildCells()
        {
            var count = columns * rows;
            while (cells.Count < count)
            {
                var cell = CreateCell(grid, "FineCell");
                cell.transform.SetAsFirstSibling();
                cell.color = new Color32(62, 71, 62, 255);
                cells.Add(cell);
                previewCells.Add(CreateCell(preview.rectTransform, "PreviewCell"));
            }
            for (var i = 0; i < cells.Count; i++)
            {
                cells[i].gameObject.SetActive(i < count);
                if (i < count)
                    PositionCell(cells[i].rectTransform, i % columns, i / columns, 1);
            }
        }

        internal static Image CreateCell(Transform parent, string name)
        {
            var cell = new GameObject(name, typeof(RectTransform), typeof(Image));
            cell.transform.SetParent(parent, false);
            var image = cell.GetComponent<Image>();
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            return image;
        }

        internal static void PositionCell(RectTransform rect, int column, int row, float inset)
        {
            rect.anchoredPosition = new Vector2(column * CellSize + inset, -row * CellSize - inset);
            rect.sizeDelta = Vector2.one * (CellSize - 2 * inset);
        }

        internal bool IsOverHand(Vector2 screenPosition) =>
            RectTransformUtility.RectangleContainsScreenPoint(handSlot.Rect, screenPosition);

        internal bool IsOverPanel(Vector2 screenPosition) =>
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)title.transform.parent, screenPosition);

        public Vector2Int CellAt(Vector2 screenPosition)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(grid, screenPosition, null, out var local))
                return new Vector2Int(-1, -1);

            var column = Mathf.FloorToInt((local.x - grid.rect.xMin) / CellSize);
            var row = Mathf.FloorToInt((grid.rect.yMax - local.y) / CellSize);
            return column >= 0 && column < columns && row >= 0 && row < rows
                ? new Vector2Int(column, row)
                : new Vector2Int(-1, -1);
        }

        public void ShowContents(BagInventory bag, SearchItem[] items, SearchItem moving = null)
        {
            SetGrid(bag);
            var used = 0;
            foreach (var item in items)
            {
                if (!bag.TryGetPlacement(item.Id, out var placement))
                    continue;

                if (used == tiles.Count)
                    tiles.Add(Instantiate(itemTile.GetComponent<ItemTileView>(), itemTile.parent));
                var tile = tiles[used++];
                Position(tile.Rect, placement, 0);
                tile.ShowPacked(BagLabel(item), item.Id, placement, item == moving);
                tile.gameObject.SetActive(true);
            }

            for (var i = used; i < tiles.Count; i++)
                tiles[i].gameObject.SetActive(false);
        }

        internal void ShowSelection(BagInventory bag, int heldQuarterTurns, SearchItem held, SearchItem hovered, SearchItem moving, BagPlacement placement,
            BagFit fit, bool overGrid, bool overHand, bool outsidePanel, Vector2 pointer, bool dragging, string rejectedDrop)
        {
            var item = moving != null ? moving : held;
            var overHandDrop = dragging && overHand && moving != held;
            var handTarget = overHandDrop && held == null;
            handSlot.Show(held == null ? strings.Get("bag.emptyHand") : BagLabel(held),
                handTarget || (overHand && held != null && !overHandDrop), dragging && moving == held, held?.Id, heldQuarterTurns);

            pointerTile.gameObject.SetActive(dragging);
            if (dragging)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, pointer, null, out var point);
                var limits = ((RectTransform)transform).rect;
                var half = pointerTile.Rect.rect.size * 0.5f;
                pointerTile.Rect.anchoredPosition = new Vector2(
                    Mathf.Clamp(point.x, limits.xMin + half.x, limits.xMax - half.x),
                    Mathf.Clamp(point.y + 24f, limits.yMin + half.y, limits.yMax - half.y));
                pointerTile.Show(BagLabel(moving), itemId: moving.Id, quarterTurns: placement.QuarterTurns);
            }

            var showPreview = overGrid && item != null;
            preview.gameObject.SetActive(showPreview);
            if (showPreview)
            {
                // Keep the preview at grid origin so out-of-bounds cells are clipped by RectMask2D.
                preview.rectTransform.anchoredPosition = Vector2.zero;
                preview.rectTransform.sizeDelta = grid.rect.size;
                var used = 0;
                for (var row = 0; row < rows; row++)
                for (var column = 0; column < columns; column++)
                {
                    if (!placement.Contains(column, row))
                        continue;
                    var cell = previewCells[used++];
                    PositionCell(cell.rectTransform, column, row, 2);
                    var tint = bag.Check(new BagPlacement(column, row, new BagFootprint(1, 1), 0),
                        item == held ? null : item.Id) == BagFit.Occupied || fit == BagFit.Outside ? Error : Accent;
                    cell.color = new Color(tint.r, tint.g, tint.b, 0.55f);
                    cell.gameObject.SetActive(true);
                }
                for (var i = used; i < previewCells.Count; i++)
                    previewCells[i].gameObject.SetActive(false);
            }

            selection.text = item != null
                ? string.Format(strings.Get(moving != null ? "bag.moving" : "bag.held"),
                    BagLabel(item), placement.Width, placement.Height)
                : hovered != null ? strings.ItemName(hovered.Id, hovered.DisplayName) : string.Empty;

            var message = rejectedDrop;
            if (message == null && handTarget)
                message = "bag.dropInHand";
            if (message == null && overHandDrop)
                message = "bag.handOccupied";
            if (message == null && item != null && overGrid)
                message = fit != BagFit.Fits ? FitMessage(fit) : dragging ? "bag.dropHere" : moving != null ? "bag.move" : "bag.pack";
            if (message == null && dragging && !overGrid && !overHand)
                message = outsidePanel ? "bag.dropOutside" : "bag.invalidDropTarget";
            if (message == null && item == null && hovered != null)
                message = "bag.take";

            feedback.text = message == null ? string.Empty : strings.Get(message);
            feedback.color = rejectedDrop != null || message is "bag.handOccupied" or "bag.invalidDropTarget" || (overGrid && fit != BagFit.Fits)
                ? Error : message == null ? Neutral : Accent;
            controls.text = strings.Get(moving == null ? "bag.dragControls" : "bag.moveControls");
            var selected = moving != null ? moving : overHand ? held : hovered;
            var supply = selected ?? held;
            if (moving == null && supply != null && Survival.IsSupply(supply.Id))
            {
                controls.text = strings.Get("survival.bagControls");
                selection.text += " · " + strings.Get(Survival.SignsKey(supply.SupplyRisk));
            }
            else if (selected != null)
                controls.text = strings.Get("bag.placeOutside") + (moving == null ? "    " : "\n") + controls.text;
        }

        internal static string FitMessage(BagFit fit) => fit == BagFit.Occupied ? "bag.occupied" : "bag.outside";

        private string BagLabel(SearchItem item) => strings.Get($"item.{item.Id}", strings.ItemName(item.Id, item.BagLabel));

        private static void Position(RectTransform rect, BagPlacement placement, float inset)
        {
            rect.anchoredPosition = new Vector2(placement.Column * CellSize + inset, -placement.Row * CellSize - inset);
            rect.sizeDelta = new Vector2(placement.Width * CellSize - 2 * inset, placement.Height * CellSize - 2 * inset);
        }
    }
}
