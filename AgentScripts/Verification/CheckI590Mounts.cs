using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CheckI590Mounts
{
    public static object Run()
    {
        var intersect = typeof(HandleUtility).GetMethod("IntersectRayMesh", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public,
            null, new[] { typeof(Ray), typeof(Mesh), typeof(Matrix4x4), typeof(RaycastHit).MakeByRefType() }, null);
        var results = new List<object>();
        var failures = new List<string>();
        foreach (var name in new[] { "ContainerSearch", "SecondYard", "Home", "Trader" })
        {
            var scene = EditorSceneManager.OpenPreviewScene($"Assets/TrashHunter/Scenes/{name}.unity");
            try
            {
                foreach (var mount in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ItemBrandMount>(true)))
                    Check(mount);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }

            void Check(ItemBrandMount component)
            {
                var mount = component.transform;
                var data = new SerializedObject(component);
                var plate = data.FindProperty("usePlate").boolValue;
                var library = (Transform)data.FindProperty("library").objectReferenceValue;
                var owner = mount.parent;
                var (body, surface, ids) = owner.name switch
                {
                    "RadioSV17" => (owner, "Face_Panel", "radioolly nasvyasi grundel"),
                    "CassetteRecorder" => (owner, "Housing lower ABS", "nasvyasi jivisi pionecho"),
                    "RecordPlayerRP07" => (owner, "RecordPlayerRP07", "technoshik"),
                    "motor-a" or "motor-b" or "Motor" => (owner, "Housing", "shurup"),
                    _ when owner.name.StartsWith("Shade_Enamel") => (owner, owner.name, "filipych"),
                    _ => (owner, "Housing", "shurup perekhodov amperia")
                };
                if (!plate && ids == "shurup perekhodov amperia")
                    ids = mount.localPosition.y > .06f ? "perekhodov" : mount.localPosition.y > .02f ? "amperia" : "shurup";
                var surfaces = body.GetComponentsInChildren<MeshFilter>(true)
                    .Where(mesh => mesh.name.Replace('_', ' ').StartsWith(surface.Replace('_', ' '), StringComparison.Ordinal))
                    .ToArray();
                if (surfaces.Length == 0)
                {
                    failures.Add($"{name}/{owner.name}: missing {surface} ({string.Join(", ", body.GetComponentsInChildren<MeshFilter>(true).Select(m => m.name))})");
                    return;
                }

                foreach (var id in ids.Split(' '))
                {
                    var mark = Object.Instantiate(library.Find($"Brand_{id}"), mount, false);
                    try
                    {
                        var ink = mark.GetComponentsInChildren<MeshFilter>().Single(mesh => mesh.name.EndsWith("_Ink"));
                        var vertices = ink.sharedMesh.vertices;
                        var triangles = ink.sharedMesh.triangles;
                        var normal = mount.up;
                        var nearest = float.PositiveInfinity;
                        var furthest = 0f;
                        var misses = 0;
                        for (var i = 0; i < triangles.Length; i += 3)
                        {
                            var center = (vertices[triangles[i]] + vertices[triangles[i + 1]] + vertices[triangles[i + 2]]) / 3f;
                            var ray = new Ray(ink.transform.TransformPoint(center) + normal * .01f, -normal);
                            var distance = float.PositiveInfinity;
                            foreach (var part in surfaces)
                            {
                                var args = new object[] { ray, part.sharedMesh, part.transform.localToWorldMatrix, null };
                                if ((bool)intersect.Invoke(null, args))
                                    distance = Mathf.Min(distance, ((RaycastHit)args[3]).distance);
                            }
                            if (distance <= .01001f || distance > .014f)
                                misses++;
                            nearest = Mathf.Min(nearest, distance);
                            furthest = Mathf.Max(furthest, distance);
                        }
                        if (misses > 0)
                            failures.Add($"{name}/{owner.name}/{id}: {misses}/{triangles.Length / 3}, gap {nearest - .01f:F6}–{furthest - .01f:F6}");
                        results.Add(new { name, body = owner.name, id, triangles = triangles.Length / 3, misses });
                    }
                    finally
                    {
                        Object.DestroyImmediate(mark.gameObject);
                    }
                }
            }
        }
        return new { mounts = results.Count, failures, results };
    }
}