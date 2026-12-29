using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class LightStairwell
{
    const string Art = "Assets/TrashHunter/Content/Courtyards/";

    public static object Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount != 1 ||
            SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Start from one clean scene in Edit Mode.");
        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/TrashHunter/Scenes/ResidentialYard.unity");
            var roots = scene.GetRootGameObjects();
            var yard = roots.Single(o => o.name == "After the rain");
            var session = roots.SelectMany(r => r.GetComponentsInChildren<SearchSession>(true)).Single();
            var block = roots.SelectMany(r => r.GetComponentsInChildren<Transform>())
                .Single(t => t.name == "Apartment block" && t.position.x > 0);
            var dark = AssetDatabase.LoadAssetAtPath<Material>(Art + "Cold glass.mat");
            var warm = AssetDatabase.LoadAssetAtPath<Material>(Art + "Curtains.mat");
            if (!dark || !warm ||
                yard.transform.localToWorldMatrix != Matrix4x4.identity ||
                block.position != new Vector3(1.5f, 0, 8.3f) || block.rotation != Quaternion.identity)
                throw new InvalidOperationException("Expected original front facade.");
            if (!session.TryGetComponent<StairwellLights>(out var lights))
                lights = session.gameObject.AddComponent<StairwellLights>();
            lights.enabled = false;
            var data = new SerializedObject(lights);
            data.FindProperty("litGlass").objectReferenceValue = warm;
            var panes = data.FindProperty("panes");
            panes.arraySize = 3;
            for (int i = 0; i < panes.arraySize; i++)
            {
                // In front of the pleats (129 mm), behind the glazing bars (160 mm).
                var link = panes.GetArrayElementAtIndex(i);
                var renderer = (MeshRenderer)link.objectReferenceValue;
                if (!renderer)
                {
                    var pane = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    UnityEngine.Object.DestroyImmediate(pane.GetComponent<Collider>());
                    pane.name = $"Stairwell glass {i + 1}";
                    pane.transform.SetParent(yard.transform, false);
                    renderer = pane.GetComponent<MeshRenderer>();
                    link.objectReferenceValue = renderer;
                }
                // Mask the full 82 cm of lit glass on the second floor, including the edges at an angle.
                renderer.transform.position = block.TransformPoint(0, 1.88f + 2.92f * i, -.137f);
                renderer.transform.localScale = i == 1 ? new Vector3(.84f, 1.49f, 1) : new Vector3(.56f, 1.46f, 1);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.sharedMaterial = dark;
                renderer.enabled = false;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException(scene.path);
            return new { scene = scene.name, count = panes.arraySize };
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }
}
