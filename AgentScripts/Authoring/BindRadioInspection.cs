using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BindRadioInspection
{
    public static object Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before authoring.");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/TrashHunter/Content/Models/Items/Radio/Prefabs/RadioSV17.prefab");
        if (prefab == null)
            throw new InvalidOperationException("SV-17 prefab is missing.");

        var active = SceneManager.GetActiveScene();
        var paths = new[] { "ContainerSearch", "SecondYard" }
            .Select(name => $"Assets/TrashHunter/Scenes/{name}.unity").ToArray();
        foreach (var path in paths)
            if (SceneManager.GetSceneByPath(path).isDirty)
                throw new InvalidOperationException($"Scene has unsaved changes: {path}");

        foreach (var path in paths)
        {
            var scene = SceneManager.GetSceneByPath(path);
            var opened = !scene.isLoaded;
            if (opened)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var session = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<SearchSession>(true)).Single();
                var serialized = new SerializedObject(session);
                var field = serialized.FindProperty("radioInspectionPrefab");
                if (field.objectReferenceValue == prefab)
                    continue;
                field.objectReferenceValue = prefab;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException($"Could not save {path}");
            }
            finally
            {
                if (opened)
                    EditorSceneManager.CloseScene(scene, true);
                if (active.IsValid() && active.isLoaded)
                    SceneManager.SetActiveScene(active);
            }
        }
        return paths;
    }
}