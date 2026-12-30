using UnityEngine;
using UnityEngine.UI;

namespace TrashHunter
{
    public sealed class ExpeditionView : MonoBehaviour
    {
        [SerializeField] private Text heading;
        [SerializeField] private Text subtitle;
        [SerializeField] private Text body;
        [SerializeField] private Text feedback;
        [SerializeField] private Text actions;
        [SerializeField] private GameObject packageListBacking;
        [SerializeField] private RectTransform panel;

        private Vector2 defaultBodyPosition;
        private Vector2 defaultBodySize;
        private Vector2 defaultPanelSize;
        private Vector2 defaultPanelAnchor;
        private Vector2 defaultPanelPosition;
        private Vector2 defaultActionsSize;
        private Vector2 defaultActionsPosition;
        private Vector2 defaultFeedbackPosition;
        private RectTransform actionDivider;
        private Vector2 defaultDividerPosition;

        private void Awake()
        {
            defaultPanelSize = panel.sizeDelta;
            defaultPanelAnchor = panel.anchorMin;
            defaultPanelPosition = panel.anchoredPosition;
            defaultActionsSize = actions.rectTransform.sizeDelta;
            defaultActionsPosition = actions.rectTransform.anchoredPosition;
            defaultBodyPosition = body.rectTransform.anchoredPosition;
            defaultBodySize = body.rectTransform.sizeDelta;
            defaultFeedbackPosition = feedback.rectTransform.anchoredPosition;
            actionDivider = panel.Find("Action Divider") as RectTransform;
            if (actionDivider != null) defaultDividerPosition = actionDivider.anchoredPosition;
        }

        private static readonly Color Neutral = new Color32(232, 225, 208, 255);
        private static readonly Color Warning = new Color32(255, 170, 149, 255);

        public void Hide() => gameObject.SetActive(false);

        internal void ShowDebtCall(GameState state, UiStrings strings)
        {
            var answered = state.Snapshot.debtCall == DebtCall.Answered;
            var first = state.Day == Debt.CollectorsReturn;
            var late = state.Snapshot.debtArrears.Length > 0;
            var threat = first
                ? late ? "debt.firstCallLate" : "debt.firstCall"
                : late ? "debt.reminderLate" : "debt.reminder";
            Show(strings.Get("debt.caller"), string.Empty, strings.Get(answered ? threat : "debt.incoming"),
                strings.Get(answered ? "debt.hangUp" : "debt.answer"), state.Error, state.Error != null);
        }

        public void Show(string title, string summary, string details, string keys,
            string message = null, bool isWarning = false, bool package = false, bool homeStock = false,
            bool leftPanel = false)
        {
            gameObject.SetActive(true);
            packageListBacking.SetActive(package);
            panel.anchorMin = panel.anchorMax = homeStock ? new Vector2(0.5f, 0f) : defaultPanelAnchor;
            panel.anchoredPosition = homeStock ? new Vector2(0f, defaultPanelSize.y / 2f + 16f) : defaultPanelPosition;
            panel.sizeDelta = package ? new Vector2(defaultPanelSize.x, 314f) : defaultPanelSize;
            panel.localScale = Vector3.one;
            if (leftPanel)
            {
                var width = ((RectTransform)panel.parent).rect.width;
                panel.anchorMin = panel.anchorMax = new Vector2(.25f, .5f);
                panel.anchoredPosition = Vector2.zero;
                panel.localScale = Vector3.one * Mathf.Min(1f, width * .46f / defaultPanelSize.x);
            }
            body.rectTransform.anchoredPosition = package ? new Vector2(0f, -150f) : defaultBodyPosition;
            body.rectTransform.sizeDelta = package ? new Vector2(580f, 78f) : defaultBodySize;
            heading.text = title;
            subtitle.text = summary;
            body.text = details;
            var bodyExtra = package ? 0f : Mathf.Max(0f, Mathf.Ceil(body.preferredHeight) - defaultBodySize.y);
            body.rectTransform.sizeDelta += Vector2.up * bodyExtra;
            body.rectTransform.anchoredPosition -= Vector2.up * (bodyExtra / 2f);
            panel.sizeDelta += Vector2.up * bodyExtra;
            if (homeStock) panel.anchoredPosition += Vector2.up * (bodyExtra / 2f);
            var firstBreak = keys.IndexOf('\n');
            var thirdRow = firstBreak >= 0 && firstBreak != keys.LastIndexOf('\n');
            actions.rectTransform.sizeDelta = firstBreak < 0 ? defaultActionsSize
                : new Vector2(defaultActionsSize.x, thirdRow ? 66f : 52f);
            actions.rectTransform.anchoredPosition = defaultActionsPosition - (thirdRow ? Vector2.up * 9f : Vector2.zero);
            actions.text = keys;
            // More home controls can wrap as equipment and locations unlock.
            // Grow the bottom-anchored panel together with its action area.
            var extra = homeStock ? Mathf.Max(0, Mathf.Ceil(actions.preferredHeight + 4f) - actions.rectTransform.sizeDelta.y) : 0f;
            panel.sizeDelta += Vector2.up * extra;
            panel.anchoredPosition += Vector2.up * (extra / 2f);
            actions.rectTransform.sizeDelta += Vector2.up * extra;
            actions.rectTransform.anchoredPosition += Vector2.up * (extra / 2f);
            feedback.rectTransform.anchoredPosition = defaultFeedbackPosition + Vector2.up * extra;
            if (actionDivider != null) actionDivider.anchoredPosition = defaultDividerPosition + Vector2.up * extra;
            feedback.text = message ?? string.Empty;
            feedback.color = isWarning ? Warning : Neutral;
        }
    }
}
