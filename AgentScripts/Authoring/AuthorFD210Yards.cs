using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class AuthorFD210Yards
{
    private const string LightingPath = "Assets/TrashHunter/Content/Search/Lighting/";
    private const string ScenePath = "Assets/TrashHunter/Scenes/";

    private static readonly string[] Yards = { "StarterYard", "ContainerSearch", "SecondYard", "ResidentialYard" };

    public static object Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Yards.Any(name => SceneManager.GetSceneByPath(ScenePath + name + ".unity").isDirty))
            throw new InvalidOperationException("Finish the active Play Mode or save edited yards before authoring.");

        var sky = BuildSky();
        foreach (var yard in Yards)
            ApplyToYard(ScenePath + yard + ".unity", sky);
        return new { yards = Yards, sky = AssetDatabase.GetAssetPath(sky) };
    }

    private static Material BuildSky()
    {
        const string texturePath = LightingPath + "KloofendalOvercast2K.hdr";
        AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
        if (importer == null)
            throw new InvalidOperationException("The overcast HDR panorama is missing.");
        importer.textureShape = TextureImporterShape.Texture2D;
        importer.sRGBTexture = false;
        importer.mipmapEnabled = true;
        importer.wrapModeU = TextureWrapMode.Repeat;
        importer.wrapModeV = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();

        const string materialPath = LightingPath + "Yard Overcast.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            var shader = Shader.Find("Skybox/Panoramic");
            if (shader == null) throw new InvalidOperationException("Panoramic skybox shader is unavailable.");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        material.SetColor("_Tint", new Color(.50f, .47f, .43f));
        material.SetFloat("_Exposure", .82f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static void ApplyToYard(string path, Material sky)
    {
        var previous = SceneManager.GetActiveScene();
        var scene = SceneManager.GetSceneByPath(path);
        var alreadyOpen = scene.isLoaded;
        if (!alreadyOpen)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        try
        {
            SceneManager.SetActiveScene(scene);
            var roots = scene.GetRootGameObjects();
            var daylight = roots.SelectMany(root => root.GetComponentsInChildren<Light>(true))
                .Single(light => light.type == LightType.Directional && light.name == "Overcast daylight");
            daylight.color = new Color(.94f, .97f, 1f);
            daylight.intensity = .63f;
            daylight.shadows = LightShadows.Soft;
            daylight.shadowStrength = .92f;

            RenderSettings.skybox = sky;
            RenderSettings.sun = daylight;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.52f, .53f, .54f);
            RenderSettings.ambientEquatorColor = new Color(.31f, .32f, .33f);
            RenderSettings.ambientGroundColor = new Color(.17f, .17f, .16f);
            RenderSettings.reflectionIntensity = .55f;

            var session = roots.SelectMany(root => root.GetComponentsInChildren<SearchSession>(true)).Single();
            var settings = new SerializedObject(session);
            settings.FindProperty("naturalYardLighting").boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save " + path);
        }
        finally
        {
            if (previous != scene && previous.isLoaded)
                SceneManager.SetActiveScene(previous);
            if (!alreadyOpen)
                EditorSceneManager.CloseScene(scene, true);
        }
    }
}
