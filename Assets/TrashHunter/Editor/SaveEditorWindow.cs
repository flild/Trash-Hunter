using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace TrashHunter.Authoring
{
    internal sealed class SaveEditorWindow : EditorWindow
    {
        private const string Title = "Сохранения Trash Hunter";
        private const string FreshMenu = "Tools/Trash Hunter/Start From Scratch";

        [SerializeField] private string folder;
        [SerializeField] private string baseline;
        [SerializeField] private string draft;
        [SerializeField] private bool showJson;
        private string notice;
        private HelpBoxMessageType noticeType;
        private HelpBox status;

        [MenuItem("Tools/Trash Hunter/Save Editor")]
        private static void Open() => GetWindow<SaveEditorWindow>(Title);

        [MenuItem(FreshMenu, true)]
        private static bool CanStartFromScratch() => !EditorApplication.isPlayingOrWillChangePlaymode &&
            GameState.ResolveExplicitSlotFolder() == null;

        [MenuItem(FreshMenu)]
        private static void StartFromScratch()
        {
            if (HasOpenInstances<SaveEditorWindow>())
            {
                GetWindow<SaveEditorWindow>(Title).LaunchPlayMode(true);
                return;
            }

            try
            {
                SaveEditorPlay.Start(true);
            }
            catch (Exception error) when (SaveEditorSlots.IsEditorSaveError(error) || error is InvalidOperationException)
            {
                EditorUtility.DisplayDialog(Title, error.Message, "Закрыть");
            }
        }

        private void OnEnable()
        {
            minSize = new Vector2(490, 340);
            saveChangesMessage = "Записать изменения в автослот?";
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable() => EditorApplication.playModeStateChanged -= OnPlayModeChanged;

        private void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode && !hasUnsavedChanges)
                Reload();
            else
                Build();
        }

        public void CreateGUI()
        {
            hasUnsavedChanges = baseline != null && draft != baseline;
            if (!hasUnsavedChanges && !EditorApplication.isPlayingOrWillChangePlaymode)
                Reload();
            else
                Build();
        }

        public override void SaveChanges()
        {
            if (!hasUnsavedChanges || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            Run(() =>
            {
                RequireActiveFolder();
                baseline = draft = SaveEditorSlots.Save(folder, baseline, draft);
                base.SaveChanges();
                SetNotice("Изменения записаны в автослот.");
                Build();
            });
        }

        public override void DiscardChanges()
        {
            draft = baseline;
            base.DiscardChanges();
        }

        private void Reload()
        {
            folder = GameState.ResolveSlotFolder();
            baseline = draft = null;
            hasUnsavedChanges = false;
            SetNotice(null);
            Run(() =>
            {
                baseline = draft = SaveEditorSlots.Read(folder, out var recovery);
                SetNotice(recovery, HelpBoxMessageType.Warning);
            });
            Build();
        }

        private void Build()
        {
            var root = rootVisualElement;
            root.Clear();
            root.style.paddingLeft = root.style.paddingRight = 12;
            root.style.paddingTop = root.style.paddingBottom = 8;

            status = new HelpBox { name = "status" };
            status.style.marginBottom = 6;
            root.Add(status);
            UpdateNotice();

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                root.Add(new HelpBox("Остановите Play Mode, чтобы выбрать или изменить сохранение.", HelpBoxMessageType.Info));
                return;
            }

            Run(() => BuildControls(root));
        }

        private void BuildControls(VisualElement root)
        {
            var active = GameState.ResolveSlotFolder();
            var external = GameState.ResolveExplicitSlotFolder() != null;
            var profiles = SaveEditorSlots.Profiles();
            if (!profiles.Contains(active))
                profiles.Add(active);

            string LabelFor(string path) => external && path == active ? "Каталог из параметров запуска" : SaveEditorSlots.ProfileLabel(path);
            var picker = new PopupField<string>("Автослот", profiles, profiles.IndexOf(active), LabelFor, LabelFor)
                { name = "profile", tooltip = active };
            picker.SetEnabled(!external);
            picker.RegisterValueChangedCallback(change =>
            {
                if (!ConfirmDiscard())
                {
                    picker.SetValueWithoutNotify(change.previousValue);
                    return;
                }

                SaveEditorSlots.SelectProfile(change.newValue);
                Reload();
            });
            root.Add(picker);

            var play = Row(root);
            AddButton(play, "Играть из этого слота", "play-selected", () => LaunchPlayMode(false));
            AddButton(play, "Начать с нуля", "play-fresh", () => LaunchPlayMode(true)).SetEnabled(!external);
            AddButton(play, "Показать папку", "reveal-folder", () => EditorUtility.RevealInFinder(active))
                .SetEnabled(Directory.Exists(active));

            var actions = Row(root);
            AddButton(actions, "Перечитать", "reload", () => { if (ConfirmDiscard()) Reload(); });
            var canEdit = baseline != null && folder == active;
            AddButton(actions, "Создать копию", "copy", Copy).SetEnabled(canEdit && !external);
            var save = AddButton(actions, "Записать правки", "save", SaveChanges);
            save.SetEnabled(canEdit && hasUnsavedChanges);

            if (!canEdit)
            {
                if (string.IsNullOrEmpty(notice))
                    root.Add(new HelpBox("Слот пуст. Сохранение появится после записи прогресса в игре.", HelpBoxMessageType.Info));
                return;
            }

            var snapshot = JsonUtility.FromJson<RunSnapshot>(baseline);
            var location = snapshot.location switch
            {
                RunLocation.Home => "Дом",
                RunLocation.Trader => "Старьёвщик",
                _ => snapshot.Yard switch
                {
                    SearchYard.Workshop => "Двор мастерских",
                    SearchYard.Residential => "Жилой двор",
                    SearchYard.Starter => "Малый контейнер",
                    _ => "Поиск"
                }
            };
            var summary = new Label($"{location} · Вылазка {snapshot.expedition} · Ревизия {snapshot.revision}") { name = "summary" };
            summary.style.marginTop = 4;
            summary.style.marginBottom = 4;
            root.Add(summary);

            var cash = new LongField("Деньги, ₽") { name = "cash" };
            var backpack = new Toggle("Рюкзак") { name = "backpack" };
            root.Add(cash);
            root.Add(backpack);

            var advanced = new Foldout { text = "Данные автослота (JSON)", value = showJson, name = "advanced" };
            advanced.style.flexGrow = 1;
            advanced.style.minHeight = 0;
            advanced.contentContainer.style.flexGrow = 1;
            advanced.contentContainer.style.minHeight = 0;
            advanced.RegisterValueChangedCallback(change => showJson = change.newValue);
            root.Add(advanced);

            var json = new TextField { multiline = true, value = draft, name = "payload" };
            json.verticalScrollerVisibility = ScrollerVisibility.Auto;
            json.style.flexBasis = 0;
            json.style.flexGrow = 1;
            json.style.flexShrink = 1;
            json.style.minHeight = 0;
            advanced.Add(json);

            void SyncQuickFields()
            {
                var data = ReadQuickFields(draft, cash, backpack);
                cash.SetEnabled(data);
                backpack.SetEnabled(data);
            }

            void SetQuickField(string name, JToken value)
            {
                Run(() =>
                {
                    var document = SaveEditorSlots.ParseJson(draft);
                    document[name] = value;
                    json.value = document.ToString(Formatting.Indented);
                });
            }

            json.RegisterValueChangedCallback(change =>
            {
                draft = change.newValue;
                hasUnsavedChanges = draft != baseline;
                save.SetEnabled(hasUnsavedChanges);
                SyncQuickFields();
            });
            cash.RegisterValueChangedCallback(change => SetQuickField("cash", new JValue(change.newValue)));
            backpack.RegisterValueChangedCallback(change => SetQuickField("hasBackpack", new JValue(change.newValue)));
            SyncQuickFields();
        }

        private static bool ReadQuickFields(string draft, LongField cash, Toggle backpack)
        {
            try
            {
                var data = SaveEditorSlots.ParseJson(draft);
                if (data["cash"]?.Type != JTokenType.Integer || data["hasBackpack"]?.Type != JTokenType.Boolean)
                    return false;
                cash.SetValueWithoutNotify(data.Value<long>("cash"));
                backpack.SetValueWithoutNotify(data.Value<bool>("hasBackpack"));
                return true;
            }
            catch (Exception error) when (error is JsonException or OverflowException or InvalidCastException)
            {
                return false;
            }
        }

        private void Copy()
        {
            if (!ConfirmDiscard())
                return;

            Run(() =>
            {
                RequireActiveFolder();
                var copy = SaveEditorSlots.Copy(folder, baseline);
                SaveEditorSlots.SelectProfile(copy);
                Reload();
                SetNotice("Копия создана и выбрана для следующего запуска.");
            });
        }

        private void LaunchPlayMode(bool fromScratch)
        {
            if (!ConfirmDiscard())
                return;
            Run(() => SaveEditorPlay.Start(fromScratch));
        }

        private bool ConfirmDiscard()
        {
            if (!hasUnsavedChanges)
                return true;
            if (!EditorUtility.DisplayDialog(Title, "В окне есть незаписанные правки.", "Сбросить правки", "Отмена"))
                return false;
            DiscardChanges();
            Build();
            return true;
        }

        private void RequireActiveFolder()
        {
            if (folder != GameState.ResolveSlotFolder())
                throw new InvalidOperationException("Выбран другой автослот. Перечитайте данные.");
        }

        private void Run(Action operation)
        {
            try
            {
                operation();
            }
            catch (Exception error) when (SaveEditorSlots.IsEditorSaveError(error) || error is InvalidOperationException)
            {
                SetNotice(error.Message, HelpBoxMessageType.Error);
            }
        }

        private void SetNotice(string message, HelpBoxMessageType type = HelpBoxMessageType.Info)
        {
            notice = message;
            noticeType = type;
            UpdateNotice();
        }

        private void UpdateNotice()
        {
            if (status == null)
                return;
            status.text = notice ?? string.Empty;
            status.messageType = noticeType;
            status.style.display = string.IsNullOrEmpty(notice) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private static VisualElement Row(VisualElement root)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.marginBottom = 4;
            root.Add(row);
            return row;
        }

        private static Button AddButton(VisualElement root, string title, string name, Action click)
        {
            var button = new Button(click) { text = title, name = name };
            root.Add(button);
            return button;
        }
    }
}
