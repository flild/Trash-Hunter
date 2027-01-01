using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class AuthorHero
{
    const string Folder = "Assets/TrashHunter/Content/Models/Childhood/";
    const string Model = Folder + "HeroAdult.fbx";
    const string Colors = "dc946c,bf6048,81382d,261e20,463127,97988a,f5e6bf,3b4959,284547,487676,694127,dfaa5b,936138,c18a48,1b2736,d5b67e,427461,9c3922,28232a,325982,6b8eb2,688153,325444,a8987e,757974,98b293";

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run in Edit Mode.");
        AssetDatabase.ImportAsset(Model, ImportAssetOptions.ForceSynchronousImport);
        var colors = Colors.Split(',');
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "Palette.asset");
        if (!texture)
        {
            texture = new Texture2D(colors.Length, 1, TextureFormat.RGBA32, false);
            AssetDatabase.CreateAsset(texture, Folder + "Palette.asset");
        }
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int i = 0; i < colors.Length; i++)
        {
            if (!ColorUtility.TryParseHtmlString("#" + colors[i], out var color))
                throw new InvalidOperationException(colors[i]);
            texture.SetPixel(i, 0, color);
        }
        texture.Apply();
        EditorUtility.SetDirty(texture);
        AssetDatabase.SaveAssetIfDirty(texture);
        var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Hero.mat");
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, Folder + "Hero.mat");
        }
        material.SetTexture("_BaseMap", texture);
        material.SetFloat("_Smoothness", .09f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Spruce"), material);
        importer.SaveAndReimport();
        var skin = AssetDatabase.LoadAssetAtPath<GameObject>(Model).GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh = skin.sharedMesh;
        if (skin.sharedMaterial != material || mesh.uv.Length != mesh.vertexCount || mesh.uv.Distinct().Count() < 10 ||
            skin.bones.Length == 0 || !skin.bones.Any(b => b.name == "Head"))
            throw new InvalidOperationException("Check palette and bones on HeroAdult.");
        return new { bones = skin.bones.Length, mesh.vertexCount, colors = mesh.uv.Distinct().Count(), height = skin.bounds.size.y };
    }
}
