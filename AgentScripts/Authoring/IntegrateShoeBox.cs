using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class IntegrateShoeBox
{
    private const string Asset = "Assets/TrashHunter/Content/Models/Items/ShoeBox";
    private const string Workshop = "Assets/TrashHunter/Scenes/SecondYard.unity";

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount)
            .Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
            throw new InvalidOperationException("Shoe box authoring requires a clean Edit Mode scene setup.");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{Asset}/Export/ShoeBox.fbx");
        if (source == null)
            throw new InvalidOperationException("Import the ShoeBox FBX first.");

        var tray = Paper("Tray", new Color32(154, 132, 104, 255));
        var tissue = Paper("Tissue", new Color32(192, 177, 154, 255));
        var lid = Paper("Lid", new Color32(150, 78, 65, 255));
        var original = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene(Workshop, OpenSceneMode.Single);
            var carton = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SearchItem>(true))
                .Single(item => item.Id == "parcel-a");
            var parent = carton.transform;
            var collider = carton.GetComponent<BoxCollider>();
            var footprint = new Bounds(collider.center, collider.size);
            var data = new SerializedObject(carton);
            var closure = data.FindProperty("packageClosure");
            var interior = data.FindProperty("packageInterior");
            var previousClosed = (GameObject)closure.objectReferenceValue;
            var previousOpen = (GameObject)interior.objectReferenceValue;

            var closed = CreatePose("Shoe Box Closed");
            var opened = CreatePose("Shoe Box Open");
            var openLid = opened.transform.Find("Lid");
            openLid.localRotation = Quaternion.AngleAxis(180f, Vector3.right) * openLid.localRotation;
            MoveVertically(openLid, footprint.min.y - Measure(openLid).min.y);
            // The inverted lid sits under the tray. Leave space for its cardboard base.
            MoveVertically(opened.transform.Find("Tray"), 0.008f);
            MoveVertically(opened.transform.Find("Tissue"), 0.008f);
            var closedBounds = Measure(closed.transform);
            var openBounds = Measure(opened.transform);
            foreach (var bounds in new[] { closedBounds, openBounds })
                if (!footprint.Contains(bounds.min + Vector3.one * 0.001f) ||
                    !footprint.Contains(bounds.max - Vector3.one * 0.001f))
                    throw new InvalidOperationException($"Shoe box pose exceeds the existing collider: {bounds}.");

            opened.SetActive(false);
            closure.objectReferenceValue = closed;
            interior.objectReferenceValue = opened;
            data.ApplyModifiedPropertiesWithoutUndo();
            Object.DestroyImmediate(previousClosed);
            Object.DestroyImmediate(previousOpen);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Couldn't save the workshop scene.");

            return new { scene = Workshop, id = carton.Id, closed = closedBounds.size.ToString("F3"),
                opened = openBounds.size.ToString("F3"), collider = collider.size.ToString("F3") };

            GameObject CreatePose(string name)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
                model.name = name;
                model.transform.localPosition = new Vector3(footprint.center.x, footprint.min.y, footprint.center.z);
                model.transform.Find("Tray").GetComponent<MeshRenderer>().sharedMaterial = tray;
                model.transform.Find("Tissue").GetComponent<MeshRenderer>().sharedMaterial = tissue;
                model.transform.Find("Lid").GetComponent<MeshRenderer>().sharedMaterial = lid;
                return model;
            }

            void MoveVertically(Transform part, float height)
            {
                part.position += parent.TransformVector(new Vector3(0f, height, 0f));
            }

            Bounds Measure(Transform part)
            {
                Bounds? result = null;
                foreach (var filter in part.GetComponentsInChildren<MeshFilter>(true))
                {
                    var toCarton = parent.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                    foreach (var vertex in filter.sharedMesh.vertices)
                    {
                        var point = toCarton.MultiplyPoint3x4(vertex);
                        var bounds = result ?? new Bounds(point, Vector3.zero);
                        bounds.Encapsulate(point);
                        result = bounds;
                    }
                }
                return result ?? throw new InvalidOperationException($"Missing shoe box mesh under {part.name}.");
            }
        }
        finally
        {
            EditorSceneManager.RestoreSceneManagerSetup(original);
        }
    }

    private static Material Paper(string part, Color tint)
    {
        var path = $"{Asset}/Materials/ShoeBox{part}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", tint);
        material.SetFloat("_Smoothness", .1f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }
}
