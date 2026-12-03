using UnityEngine;

namespace TrashHunter
{
    public sealed class ItemInspectionView : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Text title;
        [SerializeField] private UnityEngine.UI.Text detail;

        public void Show(string itemName, string visibleCondition, bool twoLines = false)
        {
            if (twoLines)
            {
                var panel = (RectTransform)transform;
                panel.sizeDelta = new Vector2(panel.sizeDelta.x, 108f);
                var description = detail.rectTransform;
                description.anchoredPosition = new Vector2(description.anchoredPosition.x, -67f);
                description.sizeDelta = new Vector2(description.sizeDelta.x, 54f);
            }

            title.text = itemName;
            detail.text = visibleCondition;
            detail.enabled = !string.IsNullOrEmpty(visibleCondition);
            gameObject.SetActive(true);
        }

        internal void ShowEvidence(GameState state, UiStrings strings, string label, string key, StoryFact face,
            string condition = null)
        {
            var text = face == null ? $"item.{key}.condition" :
                state.Knows(face) ? face.textKey : "story.factSaveFailed";
            var evidence = strings.Get(text);
            if (!string.IsNullOrEmpty(condition) && face != null && state.Knows(face))
                evidence = $"{evidence}\n{condition}";
            Show(label, evidence, twoLines: true);
        }

        internal static Quaternion EvidenceRotation(StoryEvidence evidence, Quaternion rotation) =>
            evidence == null ? rotation : rotation * Quaternion.Euler(evidence.inspectionPitch, 0f, 0f);

        public void Hide() => gameObject.SetActive(false);
    }
}
