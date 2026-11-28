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
        private UnityEngine.UI.Button returnFocus;
        private string closeLabel;
        private Action close;

        private void Awake() => footer.onClick.AddListener(Back);

        internal void Open(string speakerName, string endLabel, string hint, Action onClose,
            IReadOnlyList<(string Label, Action Choose)> choices)
        {
            speaker.text = speakerName;
            navigationHint.text = hint;
            closeLabel = endLabel;
            close = onClose;
            foreach (var button in topicButtons)
            {
                button.gameObject.SetActive(false);
                Destroy(button.gameObject);
            }
            topicButtons.Clear();

            foreach (var choice in choices)
            {
                var button = Instantiate(topicTemplate, topics);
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
            returnFocus = topicButtons.Count > 0 ? topicButtons[0] : footer;
            ShowTopics();
        }

        internal void ShowReply(string question, string message, string backLabel)
        {
            topics.gameObject.SetActive(false);
            navigationHint.enabled = false;
            panel.anchorMin = new Vector2(panel.anchorMin.x, 0.18f);
            replyTitle.text = question;
            replyBody.text = message;
            replyScroll.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(replyScroll.content);
            replyScroll.StopMovement();
            replyScroll.verticalNormalizedPosition = 1f;
            footerLabel.text = backLabel;
            Link(footer, null, null);
            Select(footer);
        }

        internal void Back()
        {
            if (replyScroll.gameObject.activeSelf)
                ShowTopics();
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
        }

        private void ShowTopics()
        {
            replyScroll.gameObject.SetActive(false);
            topics.gameObject.SetActive(true);
            navigationHint.enabled = true;
            panel.anchorMin = new Vector2(panel.anchorMin.x, 0.35f);
            footerLabel.text = closeLabel;
            for (var i = 0; i < topicButtons.Count; i++)
                Link(topicButtons[i], i > 0 ? topicButtons[i - 1] : null,
                    i + 1 < topicButtons.Count ? topicButtons[i + 1] : footer);
            Link(footer, topicButtons.Count > 0 ? topicButtons[^1] : null, null);
            Select(returnFocus);
        }

        private static void Link(Selectable button, Selectable up, Selectable down)
        {
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = up,
                selectOnDown = down
            };
        }

        private static void Select(Selectable button) => EventSystem.current?.SetSelectedGameObject(button.gameObject);
    }
}
