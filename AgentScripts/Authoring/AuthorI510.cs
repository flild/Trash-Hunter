using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class AuthorI510
{
    private const string Root = "Assets/TrashHunter";
    private const string HudPath = Root + "/Content/Search/Prefabs/SearchHud.prefab";
    private const string IconFolder = Root + "/Resources/LootIcons";
    private static readonly Color32 Panel = new(26, 34, 30, 250);
    private static readonly Color32 Ink = new(255, 246, 222, 255);
    private static readonly Color32 Muted = new(216, 207, 183, 255);
    private static readonly Color32 Accent = new(240, 199, 118, 255);

    public static object BuildHud()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run in Edit Mode.");
        var prefab = PrefabUtility.LoadPrefabContents(HudPath);
        try
        {
            var hud = prefab.GetComponentInChildren<SearchHud>(true);
            var hudFields = new SerializedObject(hud);
            var old = hudFields.FindProperty("saleTable").objectReferenceValue as SaleTableView;
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var dialogue = (TraderDialogueView)hudFields.FindProperty("traderDialogue").objectReferenceValue;
            var dialogueFields = new SerializedObject(dialogue);
            var title = (Text)dialogueFields.FindProperty("speaker").objectReferenceValue;
            var topic = (Button)dialogueFields.FindProperty("topicTemplate").objectReferenceValue;
            var font = title.font;

            var root = Rect(hud.transform, "SaleTable", Vector2.zero, Vector2.one);
            var panel = Rect(root, "Panel", new(.05f, .025f), new(.95f, .49f));
            Fill(panel, Panel, true);
            Fill(Rect(panel, "TopRule", new(0, 1), Vector2.one, new(0, -2)), Accent);
            Fill(Rect(panel, "ColumnRule", new(.5f, 0), new(.5f, 1), new(0, 64), new(1, -48)), new Color32(77, 88, 79, 255));
            Fill(Rect(panel, "FooterRule", Vector2.zero, Vector2.right, new(16, 62), new(-16, 63)), new Color32(77, 88, 79, 255));

            var inventoryTitle = Label(Rect(panel, "InventoryTitle", new(0, 1), new(.5f, 1), new(16, -47), new(-14, -8)), font, 25, Accent, true);
            var tableTitle = Label(Rect(panel, "TableTitle", new(.5f, 1), Vector2.one, new(14, -47), new(-16, -8)), font, 25, Accent, true);
            var balance = Label(Rect(panel, "Balance", new(0, 1), new(.5f, 1), new(16, -47), new(-14, -8)), font, 18, Muted);
            balance.alignment = TextAnchor.MiddleRight;

            var inventory = Scroll(Rect(panel, "Inventory", Vector2.zero, new(.5f, 1), new(16, 70), new(-14, -50)));
            var table = Scroll(Rect(panel, "Table", new(.5f, 0), Vector2.one, new(14, 70), new(-16, -50)));
            var empty = Label(Rect(table.viewport, "EmptyTable", new(0, 1), Vector2.one, new(10, -44), new(-10, 0)), font, 18, Muted);

            var row = MakeButton(Rect(inventory.content, "RowTemplate", Vector2.zero, Vector2.one), topic.colors);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 62;
            var icon = Fill(Rect((RectTransform)row.transform, "Icon", new(0, .5f), new(0, .5f), new(6, -27), new(60, 27)), Color.white);
            icon.preserveAspect = true;
            Label(Rect((RectTransform)row.transform, "Name", new(0, 1), Vector2.one, new(69, -27), new(-100, -3)), font, 18, Ink, true);
            var detail = Label(Rect((RectTransform)row.transform, "Detail", Vector2.zero, Vector2.one, new(69, 3), new(-100, -26)), font, 15, Muted);
            detail.alignment = TextAnchor.UpperLeft;
            detail.resizeTextForBestFit = true;
            detail.resizeTextMinSize = 12;
            detail.resizeTextMaxSize = 15;
            var action = Label(Rect((RectTransform)row.transform, "Action", Vector2.right, Vector2.one, new(-96, 0), new(-11, 0)), font, 17, Accent, true);
            action.alignment = TextAnchor.MiddleRight;
            row.gameObject.SetActive(false);

            var cancel = FooterButton(Rect(panel, "Cancel", Vector2.zero, new(.28f, 0), new(16, 10), new(-6, 51)));
            var confirm = FooterButton(Rect(panel, "Confirm", new(.82f, 0), Vector2.right, new(6, 10), new(-16, 51)));
            var total = Label(Rect(panel, "Total", new(.62f, 0), new(.82f, 0), new(0, 10), new(-10, 51)), font, 23, Accent, true);
            total.alignment = TextAnchor.MiddleRight;
            var feedback = Label(Rect(panel, "Feedback", new(.28f, 0), new(.62f, 0), new(8, 8), new(-4, 54)), font, 17, new Color32(255, 170, 149, 255));
            var sale = root.gameObject.AddComponent<SaleTableView>();
            var fields = new SerializedObject(sale);
            Assign("inventoryTitle", inventoryTitle);
            Assign("tableTitle", tableTitle);
            Assign("balance", balance);
            Assign("total", total);
            Assign("feedback", feedback);
            Assign("emptyTable", empty);
            Assign("inventory", inventory);
            Assign("table", table);
            Assign("rowTemplate", row);
            Assign("confirm", confirm);
            Assign("cancel", cancel);
            fields.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);

            hudFields.FindProperty("saleTable").objectReferenceValue = sale;
            hudFields.ApplyModifiedPropertiesWithoutUndo();
            if (PrefabUtility.SaveAsPrefabAsset(prefab, HudPath) == null)
                throw new InvalidOperationException("Could not save search HUD.");
            return HudPath;

            void Assign(string field, Object value) => fields.FindProperty(field).objectReferenceValue = value;
            Button FooterButton(RectTransform rect)
            {
                var button = MakeButton(rect, topic.colors);
                var text = Label(Rect(rect, "Label", Vector2.zero, Vector2.one, new(6, 0), new(-6, 0)), font, 18, Ink, true);
                text.alignment = TextAnchor.MiddleCenter;
                return button;
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefab);
        }
    }

    private static ScrollRect Scroll(RectTransform viewport)
    {
        Fill(viewport, Color.clear, true);
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = Rect(viewport, "Content", Vector2.up, Vector2.one);
        content.pivot = new Vector2(.5f, 1f);
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 4;
        layout.childControlWidth = layout.childControlHeight = layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.inertia = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 66;
        return scroll;
    }

    private static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max, Vector2 inset = default, Vector2 end = default)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = inset;
        rect.offsetMax = end;
        return rect;
    }

    private static Image Fill(RectTransform rect, Color color, bool raycast = false)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    private static Text Label(RectTransform rect, Font font, int size, Color color, bool bold = false)
    {
        var text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        text.color = color;
        text.alignment = TextAnchor.MiddleLeft;
        text.raycastTarget = false;
        return text;
    }

    private static Button MakeButton(RectTransform rect, ColorBlock colors)
    {
        var graphic = Fill(rect, Color.white, true);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = graphic;
        button.colors = colors;
        return button;
    }

    public static object RenderIcons()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run in Edit Mode.");
        var openScenes = new List<Scene>();
        var previews = new Dictionary<string, GameObject>(StringComparer.Ordinal);
        try
        {
            var trader = Open("Trader");
            var search = Open("ContainerSearch");
            var second = Open("SecondYard");
            var counter = trader.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<CounterDisplay>(true)).Single();
            var models = new SerializedObject(counter).FindProperty("models");
            for (var i = 0; i < models.arraySize; i++)
            {
                var entry = models.GetArrayElementAtIndex(i);
                previews.Add(entry.FindPropertyRelative("key").stringValue,
                    (GameObject)entry.FindPropertyRelative("view").objectReferenceValue);
            }
            previews.Add("lamp-a", previews["lamp-cracked"]);
            foreach (var scene in new[] { search, second })
                foreach (var item in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SearchItem>(true)))
                    previews.TryAdd(item.Id, item.gameObject);

            var catalog = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Resources/LootCatalog.json");
            var ids = JObject.Parse(catalog.text)["items"].Select(item => (string)item["id"]).ToArray();
            if (ids.Any(id => !previews.ContainsKey(id)))
                throw new InvalidOperationException("Missing model for " + string.Join(", ", ids.Where(id => !previews.ContainsKey(id))));

            Directory.CreateDirectory(IconFolder);
            foreach (var id in ids)
                File.WriteAllBytes($"{IconFolder}/{id}.png", Render(previews[id]));
            AssetDatabase.Refresh();
            foreach (var id in ids)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath($"{IconFolder}/{id}.png");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return ids;
        }
        finally
        {
            foreach (var scene in openScenes.AsEnumerable().Reverse())
                EditorSceneManager.CloseScene(scene, true);
        }

        Scene Open(string name)
        {
            var path = $"{Root}/Scenes/{name}.unity";
            var scene = SceneManager.GetSceneByPath(path);
            if (scene.isLoaded)
                return scene;
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            openScenes.Add(scene);
            return scene;
        }
    }

    public static object RenderWoodenHammerIcon()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run in Edit Mode.");
        const string prefabPath = "Assets/TrashHunter/Content/Models/Items/WoodenHammer/Prefabs/WoodenHammer.prefab";
        const string iconPath = "Assets/TrashHunter/Resources/LootIcons/wooden-hammer-a.png";
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (source == null)
            throw new InvalidOperationException("Wooden hammer prefab is missing.");
        Directory.CreateDirectory(Path.GetDirectoryName(iconPath)!);
        File.WriteAllBytes(iconPath, Render(source));
        AssetDatabase.ImportAsset(iconPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(iconPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return new { iconPath, size = 128 };
    }

    public static object RenderPackingIcons()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run in Edit Mode.");
        var targets = new[]
        {
            ("wrench-a", "Wrench"), ("retro-mobile-a", "RetroMobile"),
            ("vintage-crt-a", "VintageCRT"), ("toolbox-a", "Toolbox")
        };
        foreach (var (id, model) in targets)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Content/Models/Items/{model}/Prefabs/{model}.prefab");
            if (prefab == null)
                throw new InvalidOperationException($"Missing prefab: {model}");
            var path = $"{IconFolder}/{id}.png";
            File.WriteAllBytes(path, Render(prefab));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        return targets.Select(target => target.Item1).ToArray();
    }

    private static byte[] Render(GameObject source)
    {
        const int size = 128;
        const int resolution = size * 2;
        var view = Matrix4x4.Rotate(Quaternion.Inverse(Quaternion.LookRotation(new Vector3(-.35f, -.42f, .83f))));
        var toLocal = source.transform.worldToLocalMatrix;
        var parts = new List<(Mesh mesh, Material[] materials, Vector3[] points)>();
        var lower = new Vector3(float.PositiveInfinity, float.PositiveInfinity, 0);
        var upper = new Vector3(float.NegativeInfinity, float.NegativeInfinity, 0);
        foreach (var renderer in source.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!renderer.enabled || !VisibleWithinSource(renderer.transform))
                continue;
            if (!renderer.TryGetComponent<MeshFilter>(out var filter))
                continue;
            var mesh = filter.sharedMesh;
            if (mesh == null)
                continue;
            var matrix = view * toLocal * renderer.localToWorldMatrix;
            var points = mesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();
            foreach (var point in points)
            {
                lower = Vector3.Min(lower, point);
                upper = Vector3.Max(upper, point);
            }
            parts.Add((mesh, renderer.sharedMaterials, points));
        }

        var extent = upper - lower;
        var width = Mathf.Max(extent.x, extent.y);
        if (width <= 0 || !float.IsFinite(width))
            throw new InvalidOperationException($"Icon for {source.name} has no visible mesh.");
        var center = (upper + lower) * .5f;
        var scale = resolution * .88f / width;
        var colors = new Color32[resolution * resolution];
        var depth = new float[colors.Length];
        Array.Fill(depth, float.PositiveInfinity);
        var light = new Vector3(-.38f, .66f, -.64f).normalized;
        foreach (var (mesh, materials, points) in parts)
        {
            for (var i = 0; i < points.Length; i++)
            {
                points[i].x = (points[i].x - center.x) * scale + resolution * .5f;
                points[i].y = (points[i].y - center.y) * scale + resolution * .5f;
                points[i].z *= scale;
            }
            for (var sub = 0; sub < mesh.subMeshCount; sub++)
            {
                if (mesh.GetTopology(sub) != MeshTopology.Triangles)
                    continue;
                var material = materials.Length > sub ? materials[sub] : null;
                var tint = material == null ? Color.gray : material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") :
                    material.HasProperty("_Color") ? material.GetColor("_Color") : Color.gray;
                var triangles = mesh.GetTriangles(sub);
                for (var i = 0; i < triangles.Length; i += 3)
                {
                    var first = points[triangles[i]];
                    var second = points[triangles[i + 1]];
                    var third = points[triangles[i + 2]];
                    var normal = Vector3.Cross(second - first, third - first).normalized;
                    if (normal.z > 0)
                        normal = -normal;
                    var shade = .58f + .42f * Mathf.Max(0, Vector3.Dot(normal, light));
                    Rasterize(first, second, third, new Color(tint.r * shade, tint.g * shade, tint.b * shade, 1));
                }
            }
        }

        var pixels = new Color32[size * size];
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var red = 0;
            var green = 0;
            var blue = 0;
            var count = 0;
            for (var dy = 0; dy < 2; dy++)
            for (var dx = 0; dx < 2; dx++)
            {
                var sample = colors[(2 * y + dy) * resolution + 2 * x + dx];
                if (sample.a == 0)
                    continue;
                count++;
                red += sample.r;
                green += sample.g;
                blue += sample.b;
            }
            if (count > 0)
                pixels[y * size + x] = new Color32((byte)(red / count), (byte)(green / count), (byte)(blue / count), (byte)(count * 255 / 4));
        }
        if (!pixels.Any(pixel => pixel.a > 32) || !pixels.Any(pixel => pixel.a == 0))
            throw new InvalidOperationException($"Icon for {source.name} has no silhouette or transparency.");
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        try
        {
            texture.SetPixels32(pixels);
            return texture.EncodeToPNG();
        }
        finally
        {
            Object.DestroyImmediate(texture);
        }

        bool VisibleWithinSource(Transform node)
        {
            while (node != source.transform)
            {
                if (!node.gameObject.activeSelf)
                    return false;
                node = node.parent;
            }
            return true;
        }

        void Rasterize(Vector3 a, Vector3 b, Vector3 c, Color32 color)
        {
            var ab = b - a;
            var ac = c - a;
            var area = ab.x * ac.y - ab.y * ac.x;
            if (Mathf.Abs(area) < .001f)
                return;
            var minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x)));
            var maxX = Mathf.Min(resolution - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x, c.x)));
            var minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y, c.y)));
            var maxY = Mathf.Min(resolution - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y, c.y)));
            for (var y = minY; y <= maxY; y++)
            for (var x = minX; x <= maxX; x++)
            {
                var px = x + .5f - a.x;
                var py = y + .5f - a.y;
                var u = (px * ac.y - py * ac.x) / area;
                var v = (ab.x * py - ab.y * px) / area;
                if (u < 0 || v < 0 || u + v > 1)
                    continue;
                var z = a.z + u * ab.z + v * ac.z;
                var index = y * resolution + x;
                if (z >= depth[index])
                    continue;
                depth[index] = z;
                colors[index] = color;
            }
        }
    }
}
