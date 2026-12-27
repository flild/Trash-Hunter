using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TrashHunter
{
    internal sealed class JournalView : MonoBehaviour
    {
        [SerializeField] private Text heading;
        [SerializeField] private GameObject requestSection;
        [SerializeField] private Text requestHeading;
        [SerializeField] private Text requestTitle;
        [SerializeField] private Text requestBody;
        [SerializeField] private GameObject storySection;
        [SerializeField] private Text storyHeading;
        [SerializeField] private Text goal;
        [SerializeField] private Text cluesHeading;
        [SerializeField] private Text clues;
        [SerializeField] private Text empty;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private UnityEngine.UI.Button closeButton;
        [SerializeField] private Text closeLabel;
        [SerializeField] private Text scrollHint;

        private Action close;

        private void Awake()
        {
            closeButton.onClick.AddListener(Close);
            scroll.onValueChanged.AddListener(_ => UpdateScrollHint());
        }

        internal void Open(JournalState journal, UiStrings strings, Action onClose)
        {
            close = onClose;
            heading.text = strings.Get("journal.title");
            closeLabel.text = strings.Get("journal.close");
            scrollHint.text = strings.Get("journal.scroll");
            empty.text = strings.Get("journal.empty");

            requestSection.SetActive(journal.Request.HasValue);
            if (journal.Request is JournalRequest request)
            {
                requestHeading.text = strings.Get("journal.request");
                requestTitle.text = strings.Get(request.TitleKey);
                requestBody.text = strings.Get(request.TextKey);
                foreach (var order in journal.Orders)
                    requestBody.text += $"\n\n{order.Terms(strings)}\n{order.Progress(strings)}";
            }

            var hasGoal = !string.IsNullOrEmpty(journal.StoryGoalKey);
            var hasClues = journal.Clues.Count > 0;
            storySection.SetActive(hasGoal || hasClues);
            storyHeading.text = strings.Get("journal.story");
            goal.gameObject.SetActive(hasGoal);
            goal.text = hasGoal ? strings.Get(journal.StoryGoalKey) : string.Empty;
            cluesHeading.gameObject.SetActive(hasClues);
            clues.gameObject.SetActive(hasClues);
            cluesHeading.text = strings.Get("journal.clues");
            clues.text = string.Join("\n\n", journal.Clues.Select(clue => strings.Get(clue.TextKey)));
            empty.gameObject.SetActive(!journal.Request.HasValue && !hasGoal && !hasClues);

            gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
            UpdateScrollHint();
        }

        internal void HandleKeys(Keyboard keyboard)
        {
            if (keyboard.escapeKey.wasPressedThisFrame || keyboard.jKey.wasPressedThisFrame)
                Close();
            else if (keyboard.pageUpKey.wasPressedThisFrame)
                ScrollPage(1);
            else if (keyboard.pageDownKey.wasPressedThisFrame)
                ScrollPage(-1);
        }

        private void Close() => close?.Invoke();

        internal void Hide()
        {
            close = null;
            gameObject.SetActive(false);
        }

        private float ScrollOverflow => scroll.content.rect.height - scroll.viewport.rect.height;

        private void UpdateScrollHint() => scrollHint.enabled = ScrollOverflow > 0.5f;

        private void ScrollPage(int direction)
        {
            var overflow = ScrollOverflow;
            if (overflow <= 0)
                return;

            scroll.StopMovement();
            scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition +
                direction * scroll.viewport.rect.height / overflow);
        }
    }
}
