using UnityEngine;

namespace TrashHunter
{
    public sealed class ItemInspectionView : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Text title;
        [SerializeField] private UnityEngine.UI.Text detail;

        internal void ShowItem(GameState state, UiStrings strings, LootCatalog.Entry entry, string brandId, string condition)
        {
            var name = strings.Get($"item.{entry.id}.inspectionName", strings.ItemName(entry.id, entry.name));
            var description = string.IsNullOrEmpty(entry.ModelCode) ? condition :
                string.IsNullOrEmpty(condition) ? entry.ModelCode : $"{entry.ModelCode}\n{condition}";
            var brand = entry.BrandFor(brandId);
            if (brand != null)
            {
                var marking = entry.brandMarkingUnreadable
                    ? strings.Get("inspection.unreadableMarking")
                    : BrandLabel(strings, brand, state.HasAutoWasher);
                description = string.IsNullOrEmpty(description) ? marking : $"{marking}\n{description}";
            }
            var history = strings.Get($"item.{entry.id}.inspectionHistory", string.Empty);
            if (!string.IsNullOrEmpty(history))
                description = string.IsNullOrEmpty(description) ? history : $"{description}\n{history}";
            Show(name, description);
        }

        private static string BrandLabel(UiStrings strings, LootCatalog.Brand brand, bool showTierColor)
        {
            var name = strings.BrandName(brand);
            if (!showTierColor)
                return name;

            var color = brand.tier switch
            {
                2 => "#9DD8FF",
                3 => "#AADF9A",
                4 => "#CAB0FB",
                5 => "#F6C071",
                _ => null
            };
            return color == null ? name : $"<color={color}>{name}</color>";
        }

        private void Show(string itemName, string description)
        {
            title.text = itemName;
            detail.text = description;
            detail.enabled = !string.IsNullOrEmpty(description);

            var panel = (RectTransform)transform;
            var body = detail.rectTransform;
            var height = detail.enabled ? Mathf.Ceil(detail.preferredHeight) : 0f;
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 54f + height);
            body.anchoredPosition = new Vector2(body.anchoredPosition.x, -40f - height / 2f);
            body.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);

            gameObject.SetActive(true);
        }

        internal static string VisibleCondition(UiStrings strings, LootCatalog.Entry entry) =>
            strings.Get($"item.{entry.id}.condition", strings.Get($"item.{entry.id}.saleCondition", entry.condition));

        internal static string ExpeditionCondition(GameState state, UiStrings strings, LootCatalog.Entry entry)
        {
            var visible = VisibleCondition(strings, entry);
            if (entry.modelId != "sv04" || entry.benchCheck != BenchCheck.LampPower ||
                !state.HasLearnedSkill(SkillDefinition.LampDiagnosis.Id))
                return visible;

            return $"{visible}\n{strings.Get("bench.powerBroken")}";
        }

        internal void ShowEvidence(GameState state, UiStrings strings, LootCatalog.Entry entry, string brandId,
            StoryFact face, string condition)
        {
            if (face != null)
            {
                var evidence = strings.Get(state.Knows(face) ? face.textKey : "story.factSaveFailed");
                condition = string.IsNullOrEmpty(condition) ? evidence : $"{evidence}\n{condition}";
            }
            ShowItem(state, strings, entry, brandId, condition);
        }

        internal static Quaternion EvidenceRotation(StoryEvidence evidence, Quaternion rotation) =>
            evidence == null ? rotation : rotation * Quaternion.Euler(evidence.inspectionPitch, 0f, 0f);

        public void Hide() => gameObject.SetActive(false);
    }
}
