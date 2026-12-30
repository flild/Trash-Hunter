using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace TrashHunter
{
    public sealed class SearchHud : MonoBehaviour
    {
        [SerializeField] private Text prompt;
        [SerializeField] private RectTransform promptBacking;
        [SerializeField] private Text nearbyAction;
        [SerializeField] private Text controls;
        [SerializeField] private Graphic reticle;
        [SerializeField] private GameObject packageReticle;
        [SerializeField] private BagView bag;
        [SerializeField] private ItemInspectionView inspection;
        [SerializeField] private ExpeditionView expedition;
        [SerializeField] private TraderDialogueView traderDialogue;
        [SerializeField] private SaleTableView saleTable;
        [SerializeField] private JournalView journal;
        [SerializeField] private Text feedback;
        [SerializeField] private GameObject storyGoalBacking;
        [SerializeField] private Text storyGoal;
        [SerializeField] private Text requestGoal;

        private static readonly Color IdleTint = new Color32(255, 246, 222, 255);
        private static readonly Color TargetTint = new Color32(240, 199, 118, 255);
        private bool? previousHasTarget;
        private Color? feedbackErrorTint;
        private RunSnapshot goalSnapshot;
        private Text needs;
        private RunSnapshot needsSnapshot;
        private (bool exhausted, bool poisoned, bool vomiting, bool hallucinating, bool boosted) previousEffects;
        private Image exhaustionShade;
        private Text hallucination;
        private AudioSource poisonSound;
        private AudioSource hallucinationSound;
        private AudioClip poisonClip;
        private AudioClip hallucinationClip;
        private const string ExhaustionDimKey = "TrashHunter.ExhaustionDim";
        internal bool ExhaustionDimEnabled => PlayerPrefs.GetInt(ExhaustionDimKey, 1) != 0;
        internal bool SwayEnabled => ComfortEnabled("Sway");
        internal bool VomitSceneEnabled => ComfortEnabled("VomitScene");
        internal bool HallucinationImageEnabled => ComfortEnabled("HallucinationImage");
        internal bool HallucinationSoundEnabled => ComfortEnabled("HallucinationSound");

        private static bool ComfortEnabled(string key) => PlayerPrefs.GetInt("TrashHunter." + key, 1) != 0;

        private static void ToggleComfort(string key)
        {
            PlayerPrefs.SetInt("TrashHunter." + key, ComfortEnabled(key) ? 0 : 1);
            PlayerPrefs.Save();
        }

        internal bool HandleComfort(Keyboard keyboard)
        {
            if (keyboard.dKey.wasPressedThisFrame) ToggleExhaustionDim();
            else if (keyboard.sKey.wasPressedThisFrame) ToggleComfort("Sway");
            else if (keyboard.vKey.wasPressedThisFrame) ToggleComfort("HallucinationImage");
            else if (keyboard.aKey.wasPressedThisFrame) ToggleComfort("HallucinationSound");
            else if (keyboard.rKey.wasPressedThisFrame) ToggleComfort("VomitScene");
            else return false;
            return true;
        }

        internal string ComfortActions(UiStrings strings)
        {
            string Option(string key, bool enabled) => string.Format(strings.Get(key), strings.Get(enabled ? "survival.on" : "survival.off"));
            return strings.Get(ExhaustionDimEnabled ? "survival.dimOn" : "survival.dimOff") + "    " +
                Option("survival.swayOption", SwayEnabled) + "    " + Option("survival.vomitOption", VomitSceneEnabled) + "\n" +
                Option("survival.imageOption", HallucinationImageEnabled) + "    " + Option("survival.soundOption", HallucinationSoundEnabled);
        }

        private static string NeedsAndEffects(GameState state, UiStrings strings)
        {
            var text = string.Format(strings.Get("calendar.day"), state.Day) + "\n" +
                string.Format(strings.Get("survival.needs"), state.Food, state.Water, Survival.Maximum);
            var run = state.Snapshot;
            if (run.exhaustedStart) text += "\n" + strings.Get("survival.exhausted");
            if (run.debtBeaten) text += "\n" + strings.Get("debt.beaten");
            if (run.poisonSeconds > 0) text += "\n" + strings.Get("survival.poison") + (run.vomitSeconds > 0 ? " · " + strings.Get("survival.vomit") : "");
            if (run.hallucinationSeconds > 0) text += "\n" + strings.Get("survival.hallucination");
            if (run.boostSeconds > 0) text += "\n" + strings.Get("survival.boost");
            return text;
        }

        internal void ToggleExhaustionDim()
        {
            PlayerPrefs.SetInt(ExhaustionDimKey, ExhaustionDimEnabled ? 0 : 1);
            PlayerPrefs.Save();
        }

        internal void PresentDebtImpact(float impact, float fall)
        {
            if (ExhaustionDimEnabled)
                exhaustionShade.color = new Color(0, 0, 0, Mathf.Clamp01(.16f + .38f * impact + .48f * fall));
        }

        public BagView Bag => bag;
        internal ItemInspectionView Inspection => inspection;
        public ExpeditionView Expedition => expedition;
        internal TraderDialogueView TraderDialogue => traderDialogue;
        internal SaleTableView SaleTable => saleTable;
        internal JournalView Journal => journal;
        public void ShowError(string error) => ShowFeedback(error, true);

        internal void ShowFeedback(string message, bool error)
        {
            feedbackErrorTint ??= feedback.color;
            feedback.color = error ? feedbackErrorTint.Value : IdleTint;
            feedback.text = message ?? string.Empty;
        }

        internal void ToggleControls() => controls.enabled = !controls.enabled;

        internal void UpdateGoals(GameState state, UiStrings strings, bool visible, bool showPanels = true)
        {
            if (needs == null)
            {
                var shade = new GameObject("Exhaustion shade", typeof(RectTransform), typeof(Image));
                shade.transform.SetParent(storyGoalBacking.transform.parent, false);
                shade.transform.SetAsFirstSibling();
                var shadeRect = (RectTransform)shade.transform;
                shadeRect.anchorMin = Vector2.zero;
                shadeRect.anchorMax = Vector2.one;
                shadeRect.offsetMin = shadeRect.offsetMax = Vector2.zero;
                exhaustionShade = shade.GetComponent<Image>();
                exhaustionShade.color = new Color(0, 0, 0, .16f);
                exhaustionShade.raycastTarget = false;
                var background = new GameObject("Needs", typeof(RectTransform), typeof(Image));
                background.transform.SetParent(storyGoalBacking.transform.parent, false);
                var rect = (RectTransform)background.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
                rect.anchoredPosition = new Vector2(18, -24);
                rect.sizeDelta = new Vector2(320, 58);
                var image = background.GetComponent<Image>();
                image.color = storyGoalBacking.GetComponent<Image>().color;
                image.raycastTarget = false;
                needs = Instantiate(storyGoal, background.transform, false);
                needs.gameObject.SetActive(true);
                needs.alignment = TextAnchor.MiddleLeft;
                needs.rectTransform.anchorMin = Vector2.zero;
                needs.rectTransform.anchorMax = Vector2.one;
                needs.rectTransform.offsetMin = new Vector2(12, 4);
                needs.rectTransform.offsetMax = new Vector2(-12, -4);
                hallucination = Instantiate(storyGoal, background.transform.parent, false);
                hallucination.name = "Food hallucination";
                hallucination.raycastTarget = false;
                hallucination.alignment = TextAnchor.MiddleCenter;
                var apparition = hallucination.rectTransform;
                apparition.anchorMin = apparition.anchorMax = apparition.pivot = new Vector2(.5f, .5f);
                apparition.anchoredPosition = new Vector2(125, 160);
                apparition.sizeDelta = new Vector2(310, 64);
                hallucination.gameObject.SetActive(false);
            }
            if (state.HasRun)
            {
                var snapshot = state.Snapshot;
                var effects = (snapshot.exhaustedStart, snapshot.poisonSeconds > 0, snapshot.vomitSeconds > 0,
                    snapshot.hallucinationSeconds > 0, snapshot.boostSeconds > 0);
                if (needsSnapshot != snapshot || previousEffects != effects)
                {
                    needsSnapshot = snapshot;
                    previousEffects = effects;
                    needs.text = NeedsAndEffects(state, strings);
                    ((RectTransform)needs.transform.parent).sizeDelta = new Vector2(320, Mathf.Max(58, needs.preferredHeight + 12));
                }
            }
            needs.transform.parent.gameObject.SetActive(visible && showPanels && state.HasRun);
            var run = state.Snapshot;
            var poisoned = state.HasRun && run.poisonSeconds > 0;
            var hallucinates = state.HasRun && run.hallucinationSeconds > 0;
            exhaustionShade.gameObject.SetActive(state.HasRun && ExhaustionDimEnabled && (run.exhaustedStart || poisoned || run.debtBeaten));
            exhaustionShade.color = poisoned ? new Color(.14f, .09f, .02f, .22f) : new Color(0, 0, 0, .16f);
            if (state.HasRun && run.debtBeaten)
                exhaustionShade.color = new Color(0, 0, 0, .15f + .025f * Mathf.Sin(Time.time * 1.6f));
            hallucination.gameObject.SetActive(visible && hallucinates && HallucinationImageEnabled);
            if (hallucination.gameObject.activeSelf)
            {
                hallucination.text = strings.Get("survival.hallucinationImage");
                hallucination.color = new Color(.8f, .88f, .74f, .35f + .2f * Mathf.Sin(run.hallucinationSeconds * 3f));
            }
            UpdateSound(ref poisonSound, ref poisonClip, visible && poisoned && run.vomitSeconds > 0 && VomitSceneEnabled, false);
            UpdateSound(ref hallucinationSound, ref hallucinationClip, visible && hallucinates && HallucinationSoundEnabled, true);
            if (visible && goalSnapshot != state.Snapshot)
            {
                goalSnapshot = state.Snapshot;
                var journalState = state.ReadJournal();
                SetGoal(storyGoal, strings, "journal.story",
                    state.AtHome && state.DebtNoticePending ? "home.readLetterGoal" : journalState.StoryGoalKey);
                SetGoal(requestGoal, strings, "journal.request", journalState.Request?.GoalKey);
            }

            var show = visible && showPanels && (storyGoal.text.Length > 0 || requestGoal.text.Length > 0);
            if (storyGoalBacking.activeSelf != show)
                storyGoalBacking.SetActive(show);
        }

        private void UpdateSound(ref AudioSource source, ref AudioClip clip, bool active, bool signal)
        {
            if (active && source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0;
                source.volume = .18f;
                const int rate = 24000;
                var samples = new float[rate];
                var random = new System.Random(834);
                for (var i = 0; i < samples.Length; i++)
                {
                    var t = (float)i / rate;
                    var envelope = Mathf.Sin(Mathf.PI * t);
                    var noise = (float)(random.NextDouble() * 2 - 1);
                    samples[i] = envelope * (signal ? Mathf.Sin(t * 2 * Mathf.PI * 390) * .2f + noise * .12f :
                        Mathf.Sin(t * 2 * Mathf.PI * 63) * .36f + noise * .08f);
                }
                clip = AudioClip.Create(signal ? "Food signal" : "Nausea", rate, 1, rate, false);
                clip.SetData(samples, 0);
                source.clip = clip;
            }
            if (source == null) return;
            if (active && !source.isPlaying) source.Play();
            else if (!active && source.isPlaying) source.Stop();
        }

        private void OnDestroy()
        {
            if (poisonClip != null) Destroy(poisonClip);
            if (hallucinationClip != null) Destroy(hallucinationClip);
        }

        private static void SetGoal(Text text, UiStrings strings, string labelKey, string goalKey)
        {
            var hasGoal = !string.IsNullOrEmpty(goalKey);
            text.text = hasGoal ? $"{strings.Get(labelKey)} · {strings.Get(goalKey)}" : string.Empty;
            text.gameObject.SetActive(hasGoal);
        }

        private void Awake()
        {
            var corner = controls.rectTransform;
            corner.anchorMin = corner.anchorMax = corner.pivot = Vector2.zero;
            corner.anchoredPosition = new Vector2(18f, 14f);
            corner.sizeDelta = new Vector2(420f, 72f);
            controls.alignment = TextAnchor.LowerLeft;
        }

        public void Show(string action, string bindings, bool showReticle, SearchItem target = null, string nearby = "",
            bool worldTarget = false)
        {
            var hasTarget = target != null || worldTarget;
            var targetChanged = previousHasTarget != hasTarget;
            previousHasTarget = hasTarget;
            var isPackage = target != null && target.IsPackage;
            if (targetChanged)
            {
                var position = hasTarget ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f);
                var offset = new Vector2(0f, hasTarget ? -62f : 83f);
                prompt.fontSize = hasTarget ? 17 : 21;
                promptBacking.anchoredPosition = new Vector2(0f, -62f);
                prompt.rectTransform.anchorMin = position;
                prompt.rectTransform.anchorMax = position;
                prompt.rectTransform.anchoredPosition = offset;
                nearbyAction.rectTransform.anchoredPosition = new Vector2(0f, hasTarget ? 83f : 126f);
                reticle.rectTransform.sizeDelta = Vector2.one * (hasTarget ? 8f : 5f);
                reticle.rectTransform.localRotation = Quaternion.Euler(0f, 0f, hasTarget ? 45f : 0f);
                reticle.color = hasTarget ? TargetTint : IdleTint;
            }

            if (targetChanged || prompt.text != action)
            {
                prompt.text = action;
                if (hasTarget)
                    promptBacking.sizeDelta = new Vector2(
                        Mathf.Min(prompt.preferredWidth + 16f, prompt.rectTransform.rect.width), 26f);
            }

            prompt.enabled = action.Length != 0;
            promptBacking.gameObject.SetActive(hasTarget);
            nearbyAction.text = nearby;
            nearbyAction.enabled = nearby.Length != 0;
            controls.text = bindings;
            reticle.enabled = showReticle && !isPackage;
            packageReticle.SetActive(showReticle && isPackage);
        }
    }
}
