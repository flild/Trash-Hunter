using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class AuthorTraderDialogue
{
    private const string HudPath = "Assets/TrashHunter/Content/Search/Prefabs/SearchHud.prefab";
    private const string TraderPath = "Assets/TrashHunter/Scenes/Trader.unity";
    private static readonly Color32 Panel = new(26, 34, 30, 255);
    private static readonly Color32 Ink = new(255, 246, 222, 255);
    private static readonly Color32 Accent = new(240, 199, 118, 255);

    public static object ApplyTopicScrolling()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Author the dialogue in Edit Mode.");

        var hudRoot = PrefabUtility.LoadPrefabContents(HudPath);
        try
        {
            var topics = (RectTransform)hudRoot.transform.Find("TraderDialogue/Panel/Topics");
            if (topics.GetComponent<ScrollRect>() != null)
                return new { prefab = HudPath, changed = false };

            var template = (RectTransform)topics.Find("TopicButton");
            UnityEngine.Object.DestroyImmediate(topics.GetComponent<VerticalLayoutGroup>());
            template.SetParent(AddTopicScroll(topics), false);
            if (PrefabUtility.SaveAsPrefabAsset(hudRoot, HudPath) == null)
                throw new InvalidOperationException("Could not save the dialogue prefab.");

            return new { prefab = HudPath, changed = true };
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(hudRoot);
        }
    }

    public static object Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Author the dialogue in Edit Mode with saved scenes.");

        var previousScene = SceneManager.GetActiveScene();
        var trader = SceneManager.GetSceneByPath(TraderPath);
        var alreadyOpen = trader.isLoaded;
        if (!alreadyOpen)
            trader = EditorSceneManager.OpenScene(TraderPath, OpenSceneMode.Additive);

        var hudRoot = PrefabUtility.LoadPrefabContents(HudPath);
        try
        {
            var hud = hudRoot.GetComponent<SearchHud>();
            var serialized = new SerializedObject(hud);
            var dialogueField = serialized.FindProperty("traderDialogue");
            var font = hudRoot.transform.Find("Prompt").GetComponent<Text>().font;
            if (dialogueField.objectReferenceValue != null || hudRoot.transform.Find("TraderDialogue") != null ||
                trader.GetRootGameObjects().Any(root => root.GetComponentInChildren<EventSystem>(true) != null))
                throw new InvalidOperationException("The initial Trader scene and SearchHud are required.");

            var view = Build(hudRoot.transform, font);
            if (!hudRoot.TryGetComponent<GraphicRaycaster>(out _))
                hudRoot.AddComponent<GraphicRaycaster>();
            dialogueField.objectReferenceValue = view;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var input = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            SceneManager.MoveGameObjectToScene(input, trader);
            input.GetComponent<InputSystemUIInputModule>().deselectOnBackgroundClick = false;

            if (PrefabUtility.SaveAsPrefabAsset(hudRoot, HudPath) == null || !EditorSceneManager.SaveScene(trader))
                throw new InvalidOperationException("Could not save the dialogue prefab or Trader scene.");
            return new { prefab = HudPath, scene = TraderPath };
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(hudRoot);
            if (!alreadyOpen)
                EditorSceneManager.CloseScene(trader, true);
            if (previousScene.isLoaded)
                SceneManager.SetActiveScene(previousScene);
        }
    }

    private static TraderDialogueView Build(Transform parent, Font font)
    {
        var root = Rect(parent, "TraderDialogue", Vector2.zero, Vector2.one);
        root.gameObject.SetActive(false);
        Fill(root, new Color32(12, 16, 14, 165), raycast: true);

        var panel = Rect(root, "Panel", new(0.20f, 0.35f), new(0.80f, 0.82f));
        Fill(panel, Panel);
        Fill(Rect(panel, "TopRule", new(0, 1), Vector2.one, new(0, -2)), Accent);

        var title = Label(Rect(panel, "Speaker", new(0, 1), Vector2.one, new(28, -64), new(-28, -12)),
            font, 28, Accent, TextAnchor.MiddleLeft);
        title.fontStyle = FontStyle.Bold;

        var topics = Rect(panel, "Topics", Vector2.zero, Vector2.one, new(28, 66), new(-28, -76));
        var topic = Button(Rect(AddTopicScroll(topics), "TopicButton", Vector2.zero, Vector2.one), font, out _);
        topic.gameObject.AddComponent<LayoutElement>().preferredHeight = 44;
        topic.gameObject.SetActive(false);

        var replyRect = Rect(panel, "Reply", Vector2.zero, Vector2.one, new(28, 72), new(-28, -76));
        var scroll = replyRect.gameObject.AddComponent<ScrollRect>();
        var viewport = Rect(replyRect, "Viewport", Vector2.zero, Vector2.one);
        Fill(viewport, Color.clear, raycast: true);
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = Rect(viewport, "Content", new(0, 1), Vector2.one);
        content.pivot = new Vector2(0.5f, 1);
        var replyLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        replyLayout.spacing = 12;
        replyLayout.childControlWidth = replyLayout.childControlHeight = replyLayout.childForceExpandWidth = true;
        replyLayout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var replyTitle = Label(Rect(content, "Question", Vector2.zero, Vector2.one), font, 21, Ink, TextAnchor.UpperLeft);
        replyTitle.fontStyle = FontStyle.Bold;
        var replyBody = Label(Rect(content, "Answer", Vector2.zero, Vector2.one), font, 20, Ink, TextAnchor.UpperLeft);
        replyBody.lineSpacing = 1.12f;
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.inertia = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 26;
        replyRect.gameObject.SetActive(false);

        Fill(Rect(panel, "FooterRule", Vector2.zero, Vector2.right, new(28, 64), new(-28, 65)),
            new Color32(77, 88, 79, 255));
        var footer = Button(Rect(panel, "BackOrEnd", Vector2.zero, Vector2.zero, new(28, 14), new(290, 54)),
            font, out var footerLabel);

        var hint = Label(Rect(panel, "NavigationHint", Vector2.zero, Vector2.right, new(300, 14), new(-28, 54)),
            font, 17, new Color32(211, 203, 185, 255), TextAnchor.MiddleRight);
        var view = root.gameObject.AddComponent<TraderDialogueView>();
        var serialized = new SerializedObject(view);
        Assign("panel", panel);
        Assign("navigationHint", hint);
        Assign("speaker", title);
        Assign("topics", topics);
        Assign("topicTemplate", topic);
        Assign("replyScroll", scroll);
        Assign("replyTitle", replyTitle);
        Assign("replyBody", replyBody);
        Assign("footer", footer);
        Assign("footerLabel", footerLabel);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return view;

        void Assign(string property, UnityEngine.Object value) =>
            serialized.FindProperty(property).objectReferenceValue = value;
    }

    private static RectTransform AddTopicScroll(RectTransform topics)
    {
        topics.anchorMin = Vector2.zero;
        topics.offsetMin = new Vector2(28, 66);
        Fill(topics, Color.clear, raycast: true);
        topics.gameObject.AddComponent<RectMask2D>();

        var content = Rect(topics, "Content", new(0, 1), Vector2.one);
        content.pivot = new Vector2(0.5f, 1);
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 8;
        layout.childControlWidth = layout.childControlHeight = layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = topics.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = topics;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.inertia = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 52;
        return content;
    }

    private static UnityEngine.UI.Button Button(RectTransform rect, Font font, out Text label)
    {
        var image = Fill(rect, Color.white, raycast: true);
        var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;
        button.colors = new ColorBlock
        {
            normalColor = new Color32(46, 59, 51, 255),
            highlightedColor = new Color32(69, 88, 73, 255),
            selectedColor = new Color32(111, 87, 51, 255),
            pressedColor = new Color32(49, 64, 54, 255),
            disabledColor = new Color32(36, 43, 38, 255),
            colorMultiplier = 1,
            fadeDuration = 0.09f
        };
        label = Label(Rect(rect, "Label", Vector2.zero, Vector2.one, new(13, 0), new(-13, 0)),
            font, 19, Ink, TextAnchor.MiddleLeft);
        return button;
    }

    private static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max,
        Vector2 offsetMin = default, Vector2 offsetMax = default)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return rect;
    }

    private static Text Label(RectTransform rect, Font font, int size, Color color, TextAnchor alignment)
    {
        var text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private static UnityEngine.UI.Image Fill(RectTransform rect, Color color, bool raycast = false)
    {
        var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }
}
