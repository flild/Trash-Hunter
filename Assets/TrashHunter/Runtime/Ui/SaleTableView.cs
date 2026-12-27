using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TrashHunter
{
    public sealed class SaleTableView : MonoBehaviour
    {
        internal readonly struct Item
        {
            internal readonly SaleOffer Offer;
            internal readonly string Name;
            internal readonly string Detail;
            internal readonly bool CanSell;

            internal Item(SaleOffer offer, string name, string detail, bool canSell)
            {
                Offer = offer;
                Name = name;
                Detail = detail;
                CanSell = canSell;
            }
        }

        [SerializeField] private Text inventoryTitle;
        [SerializeField] private Text tableTitle;
        [SerializeField] private Text balance;
        [SerializeField] private Text total;
        [SerializeField] private Text feedback;
        [SerializeField] private Text emptyTable;
        [SerializeField] private ScrollRect inventory;
        [SerializeField] private ScrollRect table;
        [SerializeField] private UnityEngine.UI.Button rowTemplate;
        [SerializeField] private UnityEngine.UI.Button confirm;
        [SerializeField] private UnityEngine.UI.Button cancel;

        private readonly List<UnityEngine.UI.Button> rows = new();
        private UiStrings strings;
        private long totalPrice;
        private int tableCount;
        private GameObject revealedSelection;
        private Action<SaleOffer, bool> move;
        private UnityEngine.UI.Button orderButton;
        private Vector2 originalTableTop;

        internal void ShowOrder(string text, Action onClick, long? confirmation = null)
        {
            if (orderButton == null)
            {
                var area = table.GetComponent<RectTransform>();
                originalTableTop = area.offsetMax;
                orderButton = Instantiate(confirm, area.parent);
                orderButton.name = "PawnshopOrder";
                var rect = (RectTransform)orderButton.transform;
                rect.anchorMin = new Vector2(area.anchorMin.x, area.anchorMax.y);
                rect.anchorMax = area.anchorMax;
                rect.offsetMin = new Vector2(area.offsetMin.x, originalTableTop.y - 86);
                rect.offsetMax = originalTableTop;
                area.offsetMax = originalTableTop - Vector2.up * 92;
                orderButton.GetComponentInChildren<Text>().fontSize = 17;
            }

            if (feedback.text == strings.Get("trade.saveFailed")) feedback.text = string.Empty;
            orderButton.GetComponentInChildren<Text>().text = text;
            orderButton.onClick.RemoveAllListeners();
            orderButton.interactable = onClick != null;
            if (onClick != null) orderButton.onClick.AddListener(() => onClick());
            confirm.interactable = tableCount > 0 && !confirmation.HasValue;
            total.text = string.Format(strings.Get("sale.table.total"), confirmation ?? totalPrice);
            cancel.GetComponentInChildren<Text>().text = strings.Get(confirmation.HasValue ? "order.cancel" : "pawnshop.close");
        }

        internal void Open(UiStrings uiStrings, IReadOnlyList<Item> items, string balanceLabel,
            Action<SaleOffer, bool> onMove, Action<long> onConfirm, Action onCancel, bool pawnshop)
        {
            strings = uiStrings;
            move = onMove;
            totalPrice = 0;
            tableCount = 0;
            gameObject.SetActive(true);
            inventoryTitle.text = strings.Get(pawnshop ? "pawnshop.inventory" : "sale.table.inventory");
            tableTitle.text = strings.Get("sale.table.title");
            balance.text = balanceLabel;
            emptyTable.text = strings.Get(pawnshop ? "pawnshop.requirements" : "sale.table.empty");
            confirm.GetComponentInChildren<Text>().text = strings.Get("sale.table.confirm");
            cancel.GetComponentInChildren<Text>().text = strings.Get(pawnshop ? "pawnshop.close" : "sale.table.cancel");
            confirm.onClick.RemoveAllListeners();
            cancel.onClick.RemoveAllListeners();
            confirm.onClick.AddListener(() => onConfirm(totalPrice));
            cancel.onClick.AddListener(() => onCancel());
            feedback.text = string.Empty;
            RefreshTotal();

            UnityEngine.UI.Button first = null;
            foreach (var item in items)
            {
                var row = AddRow(item);
                if (item.CanSell && first == null)
                    first = row;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(inventory.content);
            inventory.verticalNormalizedPosition = 1f;
            table.verticalNormalizedPosition = 1f;
            EventSystem.current?.SetSelectedGameObject((first ?? cancel).gameObject);
        }

        private UnityEngine.UI.Button AddRow(Item item)
        {
            var row = Instantiate(rowTemplate, inventory.content);
            var icon = row.transform.Find("Icon").GetComponent<UnityEngine.UI.Image>();
            icon.sprite = LootIcon.Get(item.Offer.Item.key);
            icon.enabled = icon.sprite != null;
            row.transform.Find("Name").GetComponent<Text>().text = item.Name;
            row.transform.Find("Detail").GetComponent<Text>().text = item.Detail;
            var action = row.transform.Find("Action").GetComponent<Text>();
            var bonusLabel = item.Offer.HasTeaBonus
                ? string.Format(strings.Get("sale.teaBonus"), SaleOffer.TeaBonusPercent) + "\n"
                : string.Empty;
            action.text = item.CanSell ? $"{bonusLabel}{item.Offer.Price} ₽   →" : string.Empty;
            row.interactable = item.CanSell;
            row.onClick.AddListener(() =>
            {
                var toTable = row.transform.parent == inventory.content;
                var destination = toTable ? table : inventory;
                row.transform.SetParent(destination.content, false);
                action.text = bonusLabel + (toTable ? $"←   {item.Offer.Price} ₽" : $"{item.Offer.Price} ₽   →");
                totalPrice += toTable ? item.Offer.Price : -item.Offer.Price;
                tableCount += toTable ? 1 : -1;
                feedback.text = string.Empty;
                RefreshTotal();
                move(item.Offer, toTable);
                revealedSelection = null;
            });
            rows.Add(row);
            row.gameObject.SetActive(true);
            return row;
        }

        private void RefreshTotal()
        {
            emptyTable.gameObject.SetActive(tableCount == 0);
            total.text = string.Format(strings.Get("sale.table.total"), totalPrice);
            confirm.interactable = tableCount > 0;
        }

        internal void ShowReferral() => feedback.text = strings.Get("appraiser.referral");

        internal void ShowFailure() => feedback.text = strings.Get("trade.saveFailed");

        internal void Hide()
        {
            var events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null &&
                events.currentSelectedGameObject.transform.IsChildOf(transform))
                events.SetSelectedGameObject(null);

            foreach (var row in rows)
            {
                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
            }
            rows.Clear();
            if (orderButton != null)
            {
                table.GetComponent<RectTransform>().offsetMax = originalTableTop;
                orderButton.onClick.RemoveAllListeners();
                orderButton.gameObject.SetActive(false);
                Destroy(orderButton.gameObject);
                orderButton = null;
            }
            move = null;
            confirm.onClick.RemoveAllListeners();
            cancel.onClick.RemoveAllListeners();
            revealedSelection = null;
            gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            var selected = EventSystem.current?.currentSelectedGameObject;
            if (selected == revealedSelection)
                return;
            revealedSelection = selected;
            if (selected == null)
                return;

            var parent = selected.transform.parent;
            if (parent == inventory.content)
                Reveal(inventory, selected.transform);
            else if (parent == table.content)
                Reveal(table, selected.transform);
        }

        private static void Reveal(ScrollRect scroll, Transform row)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, row);
            var viewport = scroll.viewport.rect;
            var offset = Mathf.Max(0, viewport.yMin - bounds.min.y) - Mathf.Max(0, bounds.max.y - viewport.yMax);
            scroll.content.anchoredPosition += Vector2.up * offset;
        }
    }
}
