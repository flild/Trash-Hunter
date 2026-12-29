using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TrashHunter
{
    public sealed class TraderDialogueView : MonoBehaviour
    {
        [SerializeField] private RectTransform panel;
        [SerializeField] private Text speaker;
        [SerializeField] private Text navigationHint;
        [SerializeField] private RectTransform topics;
        [SerializeField] private UnityEngine.UI.Button topicTemplate;
        [SerializeField] private ScrollRect replyScroll;
        [SerializeField] private Text replyTitle;
        [SerializeField] private Text replyBody;
        [SerializeField] private UnityEngine.UI.Button footer;
        [SerializeField] private Text footerLabel;

        private readonly List<UnityEngine.UI.Button> topicButtons = new();
        private ScrollRect topicScroll;
        private GameObject revealedSelection;
        private UnityEngine.UI.Button returnFocus;
        private UnityEngine.UI.Button confirmButton;
        private Text confirmLabel;
        private Vector2 footerAnchorMax;
        private Vector2 footerOffsetMax;
        private Action confirm;
        private string closeLabel;
        private Action close;
        private Action showTopics;
        private Action returnFromReply;

        private void Awake()
        {
            var footerRect = (RectTransform)footer.transform;
            // Keep the dealer, the ledger and the item above both the topics and the reply.
            panel.anchorMin = new Vector2(panel.anchorMin.x, .025f);
            panel.anchorMax = new Vector2(panel.anchorMax.x, .55f);
            footerAnchorMax = footerRect.anchorMax;
            footerOffsetMax = footerRect.offsetMax;
            confirmButton = Instantiate(footer, panel);
            confirmButton.name = "Confirm";
            confirmLabel = confirmButton.GetComponentInChildren<Text>();
            var confirmRect = (RectTransform)confirmButton.transform;
            confirmRect.anchorMin = new Vector2(0.5f, footerRect.anchorMin.y);
            confirmRect.anchorMax = new Vector2(1f, footerAnchorMax.y);
            confirmRect.offsetMin = new Vector2(6f, footerRect.offsetMin.y);
            confirmRect.offsetMax = new Vector2(-footerRect.offsetMin.x, footerOffsetMax.y);
            confirmButton.gameObject.SetActive(false);
            confirmButton.onClick.AddListener(() => confirm?.Invoke());
            footer.onClick.AddListener(Back);
        }

        internal void Open(string speakerName, string endLabel, string hint, Action onClose,
            IReadOnlyList<(string Label, Action Choose)> choices, Action onShowTopics)
        {
            topicScroll = topics.GetComponent<ScrollRect>();
            speaker.text = speakerName;
            navigationHint.text = hint;
            closeLabel = endLabel;
            close = onClose;
            showTopics = onShowTopics;
            foreach (var button in topicButtons)
            {
                button.gameObject.SetActive(false);
                Destroy(button.gameObject);
            }
            topicButtons.Clear();

            foreach (var choice in choices)
            {
                var button = Instantiate(topicTemplate, topicScroll.content);
                button.GetComponentInChildren<Text>(true).text = choice.Label;
                button.onClick.AddListener(() =>
                {
                    returnFocus = button;
                    choice.Choose();
                });
                topicButtons.Add(button);
                button.gameObject.SetActive(true);
            }

            gameObject.SetActive(true);
            topicScroll.StopMovement();
            topicScroll.content.anchoredPosition = Vector2.zero;
            returnFocus = topicButtons.Count > 0 ? topicButtons[0] : footer;
            ShowTopics();
        }

        internal void ShowReply(string question, string message, string backLabel,
            (string Label, Action Choose)? action = null, Action onBack = null)
        {
            returnFromReply = onBack;
            topics.gameObject.SetActive(false);
            navigationHint.enabled = false;
            replyTitle.text = question;
            replyBody.text = message;
            replyScroll.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(replyScroll.content);
            replyScroll.StopMovement();
            replyScroll.verticalNormalizedPosition = 1f;
            footerLabel.text = backLabel;
            SetConfirmation(action);
            Link(footer, null, null, right: action.HasValue ? confirmButton : null);
            Link(confirmButton, null, null, left: footer);
            Select(action.HasValue ? confirmButton : footer);
        }

        internal void Back()
        {
            if (replyScroll.gameObject.activeSelf)
                (returnFromReply ?? ShowTopics).Invoke();
            else
                close?.Invoke();
        }

        internal void ScrollReply(int direction)
        {
            var overflow = replyScroll.content.rect.height - replyScroll.viewport.rect.height;
            if (replyScroll.gameObject.activeSelf && overflow > 0f)
            {
                replyScroll.StopMovement();
                replyScroll.verticalNormalizedPosition = Mathf.Clamp01(replyScroll.verticalNormalizedPosition +
                    direction * replyScroll.viewport.rect.height / overflow);
            }
        }

        internal void Hide()
        {
            var events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null &&
                events.currentSelectedGameObject.transform.IsChildOf(transform))
                events.SetSelectedGameObject(null);
            gameObject.SetActive(false);
            close = null;
            showTopics = null;
            returnFromReply = null;
            SetConfirmation(null);
        }

        private void ShowTopics()
        {
            returnFromReply = null;
            showTopics?.Invoke();
            replyScroll.gameObject.SetActive(false);
            topics.gameObject.SetActive(true);
            navigationHint.enabled = true;
            footerLabel.text = closeLabel;
            SetConfirmation(null);
            for (var i = 0; i < topicButtons.Count; i++)
                Link(topicButtons[i], i > 0 ? topicButtons[i - 1] : null,
                    i + 1 < topicButtons.Count ? topicButtons[i + 1] : footer);
            Link(footer, topicButtons.Count > 0 ? topicButtons[^1] : null, null);
            Select(returnFocus);
            revealedSelection = null;
        }

        private void LateUpdate()
        {
            if (topicScroll == null || !topics.gameObject.activeInHierarchy)
                return;

            var selection = EventSystem.current?.currentSelectedGameObject;
            if (selection == revealedSelection)
                return;

            revealedSelection = selection;
            if (selection == null || !selection.transform.IsChildOf(topicScroll.content))
                return;

            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(topics, selection.transform);
            var viewport = topics.rect;
            var offset = Mathf.Max(0, viewport.yMin - bounds.min.y) -
                Mathf.Max(0, bounds.max.y - viewport.yMax);
            if (Mathf.Approximately(offset, 0))
                return;

            topicScroll.StopMovement();
            topicScroll.content.anchoredPosition += Vector2.up * offset;
        }

        private void SetConfirmation((string Label, Action Choose)? action)
        {
            confirm = action?.Choose;
            var footerRect = (RectTransform)footer.transform;
            footerRect.anchorMax = action.HasValue ? new Vector2(0.5f, footerAnchorMax.y) : footerAnchorMax;
            footerRect.offsetMax = action.HasValue ? new Vector2(-6f, footerOffsetMax.y) : footerOffsetMax;
            confirmButton.gameObject.SetActive(action.HasValue);
            if (action.HasValue)
                confirmLabel.text = action.Value.Label;
        }

        private static void Link(Selectable button, Selectable up, Selectable down,
            Selectable left = null, Selectable right = null)
        {
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = up,
                selectOnDown = down,
                selectOnLeft = left,
                selectOnRight = right
            };
        }

        private static void Select(Selectable button) => EventSystem.current?.SetSelectedGameObject(button.gameObject);
    }
}
