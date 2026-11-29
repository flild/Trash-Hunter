using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace TrashHunter.Authoring
{
    internal sealed class StoryEpisodeWindow : EditorWindow
    {
        private const string Title = "Сюжетный эпизод";
        private const string NoSelection = "—";

        [SerializeField] private string original;
        [SerializeField] private string draft;
        [SerializeField] private int topicIndex;
        private JObject document;
        private JArray Topics => (JArray)document["topics"];
        private string[] factIds;
        private string[] questIds;
        private ScrollView form;
        private VisualElement editor;
        private PopupField<int> topicPicker;
        private Button save;
        private HelpBox status;

        [MenuItem("Tools/Trash Hunter/Story Episode")]
        private static void Open() => GetWindow<StoryEpisodeWindow>(Title);

        private void OnEnable()
        {
            minSize = new Vector2(470, 360);
            saveChangesMessage = "Сохранить изменения сюжетного эпизода?";
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable() => EditorApplication.playModeStateChanged -= OnPlayModeChanged;

        private void OnPlayModeChanged(PlayModeStateChange _) => UpdateControls();

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            root.style.paddingLeft = root.style.paddingRight = 12;
            root.style.paddingTop = root.style.paddingBottom = 8;

            status = new HelpBox { name = "status" };
            status.style.display = DisplayStyle.None;
            root.Add(status);
            editor = new VisualElement();
            editor.style.flexGrow = 1;
            root.Add(editor);

            try
            {
                if (string.IsNullOrEmpty(draft))
                    original = File.ReadAllText(StoryEpisodeDocument.DialoguePath);
                document = StoryEpisodeDocument.ReadDialogue(string.IsNullOrEmpty(draft) ? original : draft);
                factIds = StoryEpisodeDocument.FactIds();
                questIds = StoryEpisodeDocument.QuestIds();
                hasUnsavedChanges = !string.IsNullOrEmpty(draft);
            }
            catch (Exception error) when (IsDataError(error))
            {
                ShowStatus(error.Message, HelpBoxMessageType.Error);
                return;
            }

            var toolbar = new VisualElement();
            toolbar.style.flexDirection = FlexDirection.Row;
            toolbar.style.marginBottom = 8;
            editor.Add(toolbar);
            var indices = Enumerable.Range(0, Topics.Count).ToList();
            topicIndex = Mathf.Clamp(topicIndex, 0, indices.Count - 1);
            topicPicker = new PopupField<int>(indices, topicIndex, TopicLabel, TopicLabel)
                { name = "topic", label = "Тема" };
            topicPicker.style.flexGrow = 1;
            topicPicker.style.flexShrink = 1;
            topicPicker.style.minWidth = 0;
            topicPicker.labelElement.style.minWidth = 44;
            topicPicker.labelElement.style.width = 44;
            topicPicker.RegisterValueChangedCallback(change =>
            {
                topicIndex = change.newValue;
                ShowTopic();
            });
            toolbar.Add(topicPicker);
            var add = new Button(AddTopic) { name = "new-topic", text = "Добавить тему" };
            add.style.flexShrink = 0;
            toolbar.Add(add);
            save = new Button(SaveChanges) { name = "save", text = "Сохранить" };
            save.style.flexShrink = 0;
            toolbar.Add(save);

            form = new ScrollView();
            form.style.flexGrow = 1;
            editor.Add(form);
            ShowTopic();
            UpdateControls();
        }

        public override void SaveChanges()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !hasUnsavedChanges)
                return;

            try
            {
                original = StoryEpisodeDocument.Save(document, original);
                draft = null;
                base.SaveChanges();
                UpdateControls();
                ShowStatus("Эпизод сохранён.", HelpBoxMessageType.Info);
            }
            catch (Exception error) when (IsDataError(error))
            {
                ShowStatus(error.Message, HelpBoxMessageType.Error);
            }
        }

        public override void DiscardChanges()
        {
            draft = null;
            base.DiscardChanges();
        }

        private void AddTopic()
        {
            var id = "story-topic";
            for (var suffix = 2; Topics.Any(topic => topic.Value<string>("id") == id); suffix++)
                id = $"story-topic-{suffix}";
            var topic = new JObject
            {
                ["id"] = id,
                ["action"] = (int)DialogueAction.RecordStoryFact
            };
            Topics.Add(topic);
            topicIndex = Topics.Count - 1;
            topicPicker.choices = Enumerable.Range(0, Topics.Count).ToList();
            topicPicker.SetValueWithoutNotify(topicIndex);
            MarkDirty();
            ShowTopic();
            form.Q<TextField>("id").Focus();
        }

        private void ShowTopic()
        {
            form.Clear();
            form.scrollOffset = Vector2.zero;
            var topic = (JObject)Topics[topicIndex];
            var storyTopic = topic.Value<int>("action") == (int)DialogueAction.RecordStoryFact;
            var id = TextFieldFor(form, topic, "id", "ID темы", changed: () =>
                topicPicker.SetValueWithoutNotify(topicIndex));
            id.SetEnabled(storyTopic);

            Heading("Текст");
            var label = TextFieldFor(form, topic, "textKey", "Ключ названия (RU и EN)");
            label.SetEnabled(storyTopic);
            TextFieldFor(form, topic, "replyKey", "Ключ ответа");
            if (storyTopic)
            {
                TextFieldFor(form, topic, "confirmKey", "Ключ подтверждения");
                TextFieldFor(form, topic, "failureKey", "Ключ ошибки записи");
            }

            Heading("Условие");
            var condition = topic["condition"] as JObject ?? new JObject();
            void ChangeCondition()
            {
                if (condition.HasValues)
                    topic["condition"] = condition;
                else
                    topic.Remove("condition");
                MarkDirty();
            }

            var sale = new Toggle("После первой продажи") { name = "requiresSale",
                value = condition.Value<bool>("requiresSale") };
            sale.RegisterValueChangedCallback(change =>
            {
                if (change.newValue)
                    condition["requiresSale"] = true;
                else
                    condition.Remove("requiresSale");
                ChangeCondition();
            });
            form.Add(sale);
            FactList(condition, "requiresFacts", "Требуются все факты", ChangeCondition);
            FactList(condition, "excludesFacts", "Скрыть, если известны все факты", ChangeCondition);
            ChoiceField(topic, "availableQuestId", "Доступное поручение", questIds, optional: storyTopic);

            if (storyTopic)
            {
                Heading("Подтверждение");
                ChoiceField(topic, "grantsFact", "Подтверждаемый факт", factIds, optional: false);
                FactList(topic, "detailFacts", "Факты в реплике до подтверждения", MarkDirty);
            }
        }

        private void Heading(string text)
        {
            var heading = new Label(text);
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            heading.style.marginTop = 12;
            heading.style.marginBottom = 4;
            form.Add(heading);
        }

        private TextField TextFieldFor(VisualElement parent, JObject target, string field, string label,
            Action changed = null)
        {
            var input = new TextField(label) { name = field, value = target.Value<string>(field) };
            AlignLabel(input.labelElement);
            input.RegisterValueChangedCallback(change =>
            {
                target[field] = change.newValue;
                MarkDirty();
                changed?.Invoke();
            });
            parent.Add(input);
            return input;
        }

        private void ChoiceField(JObject target, string field, string label, string[] options, bool optional)
        {
            var value = target.Value<string>(field);
            var choices = new List<string>(options);
            if (optional || string.IsNullOrEmpty(value))
                choices.Insert(0, NoSelection);
            if (!string.IsNullOrEmpty(value) && !choices.Contains(value))
                choices.Add(value);
            var input = new DropdownField(label, choices, string.IsNullOrEmpty(value) ? NoSelection : value)
                { name = field };
            AlignLabel(input.labelElement);
            input.RegisterValueChangedCallback(change =>
            {
                if (change.newValue == NoSelection)
                    target.Remove(field);
                else
                    target[field] = change.newValue;
                MarkDirty();
            });
            form.Add(input);
        }

        private void FactList(JObject target, string field, string label, Action changed)
        {
            var selected = target[field]?.Values<string>().ToList() ?? new List<string>();
            var list = new Foldout { name = field, value = false };
            UpdateLabel();
            form.Add(list);
            foreach (var id in factIds.Union(selected).ToArray())
            {
                var option = new Toggle(id) { name = $"{field}-{id}", value = selected.Contains(id) };
                option.RegisterValueChangedCallback(change =>
                {
                    if (change.newValue)
                        selected.Add(id);
                    else
                        selected.RemoveAll(fact => fact == id);
                    if (selected.Count == 0)
                        target.Remove(field);
                    else
                        target[field] = new JArray(selected);
                    UpdateLabel();
                    changed();
                });
                list.Add(option);
            }

            void UpdateLabel() => list.text = selected.Count == 0 ? label : $"{label} ({selected.Count})";
        }

        private string TopicLabel(int index) => Topics[index].Value<string>("id");

        private static void AlignLabel(Label label)
        {
            label.style.minWidth = 176;
            label.style.width = 176;
        }

        private void MarkDirty()
        {
            draft = document.ToString(Formatting.None);
            hasUnsavedChanges = true;
            status.style.display = DisplayStyle.None;
            UpdateControls();
        }

        private void UpdateControls()
        {
            editor?.SetEnabled(!EditorApplication.isPlayingOrWillChangePlaymode);
            save?.SetEnabled(hasUnsavedChanges);
        }

        private void ShowStatus(string message, HelpBoxMessageType type)
        {
            status.text = message;
            status.messageType = type;
            status.style.display = DisplayStyle.Flex;
        }

        private static bool IsDataError(Exception error) =>
            error is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException
                or ArgumentException or InvalidCastException;
    }
}
