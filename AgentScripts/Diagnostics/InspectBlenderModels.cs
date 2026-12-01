using UnityEngine.SceneManagement;

var root = "Assets/TrashHunter/Content/Models";
var paths = AssetDatabase.FindAssets("t:Model", new[] { root }).Select(AssetDatabase.GUIDToAssetPath)
    .Where(p => p.EndsWith(".fbx"));
return new
{
    scenes = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
        .Select(s => new { s.path, s.isDirty }).ToArray(),
    models = paths.Select(path =>
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return new
        {
            name = model.name, bounds = bounds.ToString("F4"),
            materials = renderers.SelectMany(r => r.sharedMaterials).Distinct().Select(m =>
                $"{m.name}:{m.color}:{m.mainTexture?.name}").ToArray(),
            parts = model.name.StartsWith("Folding") ? renderers.Select(r => $"{r.name} {r.bounds.ToString("F3")} {r.sharedMaterial.name}").ToArray() : null
        };
    }).ToArray()
};