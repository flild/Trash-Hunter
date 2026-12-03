using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class IntegrateBlenderModels
{
    private const string Models = "Assets/TrashHunter/Content/Models/Items/";

    public static object Props() => Process(false);
    public static object Lamps() => Process(true);

    private static object Process(bool lamps)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount)
            .Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
            throw new InvalidOperationException("Save open scenes and exit Play Mode before authoring.");

        var original = EditorSceneManager.GetSceneManagerSetup();
        var count = 0;
        try
        {
            foreach (var name in new[] { "ContainerSearch", "SecondYard", "Home", "Trader" })
            {
                var scene = EditorSceneManager.OpenScene($"Assets/TrashHunter/Scenes/{name}.unity", OpenSceneMode.Single);
                var roots = scene.GetRootGameObjects();
                foreach (var item in roots.SelectMany(root => root.GetComponentsInChildren<SearchItem>(true)))
                {
                    if (IsLamp(item.Id) != lamps || ModelFor(item.Id) == null)
                        continue;
                    var data = new SerializedObject(item);
                    var box = item.GetComponent<BoxCollider>();
                    var model = Replace(item.gameObject, item.Id, new Bounds(box.center, box.size), data);
                    if (lamps)
                    {
                        WriteShell(data.FindProperty("lampShell"), Shell(model));
                        data.FindProperty("secondLayoutFinish").objectReferenceValue = AlternateFinish();
                    }
                    data.ApplyModifiedPropertiesWithoutUndo();
                    count++;
                }

                if (!lamps && name is "ContainerSearch" or "SecondYard")
                {
                    var session = roots.SelectMany(root => root.GetComponentsInChildren<SearchSession>(true)).Single();
                    var bag = (BoxCollider)new SerializedObject(session).FindProperty("starterBag").objectReferenceValue;
                    Replace(bag.gameObject, "waist-bag", new Bounds(bag.center, bag.size));
                    count++;
                }

                if (name == "Home")
                {
                    var bench = roots.SelectMany(root => root.GetComponentsInChildren<Workbench>(true)).Single();
                    var data = new SerializedObject(bench);
                    if (lamps)
                    {
                        ReplaceDisplay(data, "intactLamp", "lamp-intact", "intactShell");
                        ReplaceDisplay(data, "crackedLamp", "lamp-cracked", "crackedShell");
                        ReplaceDisplay(data, "repairedLamp", "lamp-repaired", "repairedShell");
                        SetFinishes(data);
                        count += 3;
                    }
                    else
                    {
                        ReplaceDisplay(data, "turntable", "turntable-rp07");
                        count++;
                    }
                    data.ApplyModifiedPropertiesWithoutUndo();
                }

                if (name == "Trader")
                {
                    var counter = roots.SelectMany(root => root.GetComponentsInChildren<CounterDisplay>(true)).Single();
                    var data = new SerializedObject(counter);
                    var entries = data.FindProperty("models");
                    if (lamps && Enumerable.Range(0, entries.arraySize).All(i => Key(entries, i) != "lamp-repaired"))
                    {
                        var intact = Enumerable.Range(0, entries.arraySize).Single(i => Key(entries, i) == "lamp-intact");
                        var template = (GameObject)entries.GetArrayElementAtIndex(intact).FindPropertyRelative("view").objectReferenceValue;
                        var copy = Object.Instantiate(template, template.transform.parent, false);
                        copy.name = "lamp-repaired";
                        var index = entries.arraySize;
                        entries.arraySize = index + 1;
                        var entry = entries.GetArrayElementAtIndex(index);
                        entry.FindPropertyRelative("key").stringValue = "lamp-repaired";
                        entry.FindPropertyRelative("view").objectReferenceValue = copy;
                    }
                    for (var i = 0; i < entries.arraySize; i++)
                    {
                        var id = Key(entries, i);
                        if (IsLamp(id) != lamps || ModelFor(id) == null)
                            continue;
                        var entry = entries.GetArrayElementAtIndex(i);
                        var view = (GameObject)entry.FindPropertyRelative("view").objectReferenceValue;
                        var model = Replace(view, id, new Bounds(Vector3.zero, DisplaySize(id)), onSurface: true);
                        if (lamps)
                            WriteShell(entry.FindPropertyRelative("lampShell"), Shell(model));
                        count++;
                    }
                    if (lamps)
                        SetFinishes(data);
                    data.ApplyModifiedPropertiesWithoutUndo();
                }

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException($"Could not save {scene.path}.");
            }
            AssetDatabase.SaveAssets();
            return new { lamps, count };
        }
        finally
        {
            EditorSceneManager.RestoreSceneManagerSetup(original);
        }
    }

    private static string Key(SerializedProperty entries, int i) =>
        entries.GetArrayElementAtIndex(i).FindPropertyRelative("key").stringValue;

    private static bool IsLamp(string id) => id.StartsWith("lamp-");

    private static string ModelFor(string id) => id switch
    {
        "radio-a" or "radio-b" or "radio-c" => "Radio",
        "dial-a" or "dial-b" => "RadioTuningKnob",
        "batch-recorder" => "CassetteRecorder",
        "waist-bag" => "WaistBag",
        "parcel-a" => "CardboardBox",
        "sack-a" => "SearchSack",
        "lamp-a" or "lamp-cracked" or "lamp-intact" or "lamp-repaired" => "FoldingLampSV04",
        "turntable-rp07" => "RecordPlayerRP07",
        _ => null
    };

    private static Vector3 DisplaySize(string id) => id switch
    {
        "radio-a" or "radio-b" or "radio-c" => new(.27f, .19f, .15f),
        "dial-a" or "dial-b" => new(.15f, .12f, .17f),
        "batch-recorder" => new(.35f, .19f, .15f),
        "turntable-rp07" => new(.43f, .16f, .35f),
        _ => new(.62f, .32f, .34f)
    };

    private static GameObject Replace(GameObject target, string id, Bounds fit, SerializedObject data = null, bool onSurface = false)
    {
        var children = target.transform.Cast<Transform>().ToArray();
        var active = target.activeSelf;
        if (onSurface)
            target.SetActive(true);
        var oldRenderers = target.GetComponentsInChildren<Renderer>(true);
        var floor = onSurface && oldRenderers.Length != 0 ? oldRenderers.Min(renderer => renderer.bounds.min.y) : 0f;
        var asset = ModelFor(id);
        var suffix = id switch { "lamp-a" or "lamp-cracked" => "_Cracked", "lamp-repaired" => "_Repaired", _ => "" };
        var model = Add(target.transform, asset, suffix);
        var bounds = LocalBounds(model, target.transform);
        var ratios = fit.size;
        var scale = Mathf.Min(ratios.x / bounds.size.x, ratios.y / bounds.size.y, ratios.z / bounds.size.z);
        if (IsLamp(id) || asset == "RecordPlayerRP07")
            scale = Mathf.Min(1f, scale);
        var offset = fit.center - bounds.center * scale;
        if (!onSurface)
            offset.y = fit.min.y - bounds.min.y * scale;
        model.transform.localScale *= scale;
        model.transform.localPosition += offset;

        if (data != null && id is "parcel-a" or "sack-a")
        {
            var opened = Add(target.transform, asset, "_Open");
            opened.transform.localScale *= scale;
            opened.transform.localPosition += offset;
            opened.SetActive(false);
            data.FindProperty("packageClosure").objectReferenceValue = model;
            data.FindProperty("packageInterior").objectReferenceValue = opened;
        }
        if (asset == "Radio")
        {
            var knob = model.GetComponentsInChildren<Transform>(true).Single(part => part.name == "Tuning_Knob_REMOVABLE");
            knob.gameObject.SetActive(id != "radio-b");
            model.GetComponent<BoxCollider>().enabled = false;
        }

        foreach (var child in children)
            Object.DestroyImmediate(child.gameObject);
        foreach (var renderer in target.GetComponents<Renderer>())
            Object.DestroyImmediate(renderer);
        foreach (var mesh in target.GetComponents<MeshFilter>())
            Object.DestroyImmediate(mesh);
        if (onSurface)
        {
            float newFloor = model.GetComponentsInChildren<Renderer>(true).Min(renderer => renderer.bounds.min.y);
            model.transform.position += Vector3.up * (floor - newFloor);
            target.SetActive(active);
        }
        return model;
    }

    private static GameObject Add(Transform parent, string asset, string suffix)
    {
        var path = asset == "Radio" ? $"{Models}Radio/Prefabs/RadioSV17.prefab" : $"{Models}{asset}/Export/{asset}{suffix}.fbx";
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (source == null)
            throw new InvalidOperationException($"Missing model {path}.");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
        if (asset is "Radio" or "CassetteRecorder" or "FoldingLampSV04")
            model.transform.localRotation = Quaternion.Euler(0, 180, 0);
        if (asset != "Radio")
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterials = renderer.sharedMaterials.Select(material => ConvertMaterial(asset, material)).ToArray();
        return model;
    }

    private static Bounds LocalBounds(GameObject model, Transform parent)
    {
        var bounds = new Bounds();
        var first = true;
        foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            var local = renderer.localBounds;
            var matrix = parent.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
            for (var i = 0; i < 8; i++)
            {
                var point = new Vector3((i & 1) == 0 ? local.min.x : local.max.x,
                    (i & 2) == 0 ? local.min.y : local.max.y, (i & 4) == 0 ? local.min.z : local.max.z);
                point = matrix.MultiplyPoint3x4(point);
                if (first) bounds = new Bounds(point, Vector3.zero);
                else bounds.Encapsulate(point);
                first = false;
            }
        }
        return bounds;
    }

    private static Material ConvertMaterial(string asset, Material source)
    {
        var path = $"{Models}{asset}/Materials/{source.name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
            return existing;
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = source.name };
        material.SetColor("_BaseColor", source.color);
        material.SetTexture("_BaseMap", source.mainTexture);
        material.SetFloat("_Smoothness", source.color.a < 1 ? .46f : .19f);
        if (source.color.a < 1)
        {
            material.SetFloat("_Surface", 1);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.renderQueue = (int)RenderQueue.Transparent;
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void ReplaceDisplay(SerializedObject data, string field, string id, string shell = null)
    {
        var target = (GameObject)data.FindProperty(field).objectReferenceValue;
        var model = Replace(target, id, new Bounds(Vector3.zero, DisplaySize(id)), onSurface: true);
        if (shell != null)
            WriteShell(data.FindProperty(shell), Shell(model));
    }

    private static Renderer[] Shell(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        return new[] { renderers.Single(r => r.name.StartsWith("Base_Enamel")), renderers.Single(r => r.name.StartsWith("Shade_Enamel")) };
    }

    private static void WriteShell(SerializedProperty property, Renderer[] renderers)
    {
        property.arraySize = renderers.Length;
        for (var i = 0; i < renderers.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
    }

    private static void SetFinishes(SerializedObject data)
    {
        data.FindProperty("lampEnamel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(
            Models + "FoldingLampSV04/Materials/SV04_Clean_Enamel.mat");
        data.FindProperty("safetyPaint").objectReferenceValue = AlternateFinish();
    }

    private static Material AlternateFinish()
    {
        const string folder = Models + "FoldingLampSV04/Materials/";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(folder + "SV04_Alternate_Enamel.mat");
        if (existing != null)
            return existing;
        var material = new Material(AssetDatabase.LoadAssetAtPath<Material>(folder + "SV04_Clean_Enamel.mat"));
        material.SetColor("_BaseColor", new Color(1f, .79f, .53f));
        AssetDatabase.CreateAsset(material, folder + "SV04_Alternate_Enamel.mat");
        return material;
    }
}