using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DressYards
{
    const string Art = "Assets/TrashHunter/Content/Courtyards/";

    // One-time split of the five garments. Pegs stay on the line even on wash-free sections.
    static Mesh[] Laundry(GameObject yard, Material fabric)
    {
        var renderer = yard.GetComponent<MeshRenderer>();
        var materials = renderer.sharedMaterials;
        int line = Array.IndexOf(materials, fabric);
        var mesh = yard.GetComponent<MeshFilter>().sharedMesh;
        if (line < 0 || mesh.vertexCount != 66020 || mesh.GetVertexAttributes().Length != 5 ||
            AssetDatabase.GetAssetPath(mesh) != Art + "StarterYard.asset")
            throw new InvalidOperationException("Expected the original StarterYard laundry.");

        var vertices = mesh.vertices;
        var normals = mesh.normals;
        var tangents = mesh.tangents;
        var colors = mesh.colors32;
        var uv = mesh.uv;
        var indices = Enumerable.Range(0, mesh.subMeshCount).Select(i => mesh.GetTriangles(i)).ToArray();
        var cloth = indices[line].Distinct().OrderBy(i => i).ToArray();
        // AuthorCourtyards.Laundry emits one continuous strip per garment, separated by the pegs.
        var strips = cloth.Select((v, i) => (v, gap: v - i)).GroupBy(p => p.gap)
            .Select(g => g.Select(p => p.v).ToArray()).ToArray();
        if (!strips.Select(g => g.Length).SequenceEqual(new[] { 640, 704, 640, 640, 704 }))
            throw new InvalidOperationException("Unexpected cloth topology.");

        var pieces = strips.Select((strip, i) => new Mesh
        {
            name = $"Laundry {i + 1}",
            vertices = strip.Select(v => vertices[v]).ToArray(),
            normals = strip.Select(v => normals[v]).ToArray(),
            tangents = strip.Select(v => tangents[v]).ToArray(),
            colors32 = strip.Select(v => colors[v]).ToArray(),
            uv = strip.Select(v => uv[v]).ToArray(),
            triangles = indices[line].Where(v => v >= strip[0] && v <= strip[^1]).Select(v => v - strip[0]).ToArray()
        }).ToArray();

        int[] keep = Enumerable.Range(0, vertices.Length).Except(cloth).ToArray();
        int[] remap = Enumerable.Repeat(-1, vertices.Length).ToArray();
        for (int i = 0; i < keep.Length; i++) remap[keep[i]] = i;
        var rest = indices.Where((_, i) => i != line).Select(group => group.Select(v => remap[v]).ToArray()).ToArray();
        if (rest.Any(group => group.Contains(-1)) || pieces.Sum(p => p.triangles.Length) != indices[line].Length)
            throw new InvalidOperationException("Clothing overlaps another material.");
        mesh.Clear();
        mesh.vertices = keep.Select(v => vertices[v]).ToArray();
        mesh.normals = keep.Select(v => normals[v]).ToArray();
        mesh.tangents = keep.Select(v => tangents[v]).ToArray();
        mesh.colors32 = keep.Select(v => colors[v]).ToArray();
        mesh.uv = keep.Select(v => uv[v]).ToArray();
        mesh.subMeshCount = rest.Length;
        for (int i = 0; i < rest.Length; i++) mesh.SetTriangles(rest[i], i, false);
        mesh.RecalculateBounds();
        renderer.sharedMaterials = materials.Where((_, i) => i != line).ToArray();
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssetIfDirty(mesh);
        return pieces;
    }

    // Local +Z points into the balcony. Fold around the 85 mm handrail, clear of the planter.
    static Mesh Throw(int style, float width, float length)
    {
        var wool = new[] { new Color(.57f,.105f,.057f), new Color(.055f,.29f,.31f), new Color(.59f,.30f,.065f) }[style];
        var cream = new Color(.85f,.68f,.42f);
        var vertices = new List<Vector3>();
        var colors = new List<Color32>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        const int columns = 24, rows = 18;
        void Stitch(int x, int y, Color color)
        {
            float u = x / (float)columns, v = Mathf.Max(0, y) / (float)rows;
            float wave = Mathf.Sin(28*u + v) + .55f*Mathf.Sin(13*u - v);
            float z = y switch { -3 => .085f, -2 => .056f, -1 => .0425f, 0 => -.0425f,
                _ => -.075f - v*(.048f + .022f*wave) };
            float h = y switch { -3 => -.39f, -2 => -.035f, _ => -v*(length + .012f*wave) };
            vertices.Add(new Vector3((u-.5f)*width, h, z));
            colors.Add(color * (.9f + .065f*wave));
            uv.Add(new Vector2(v*.12f, 0));
        }

        for (int y = -3; y < rows; y++)
        for (int x = 0; x < columns; x++)
        {
            int edge = Math.Min(x, columns-1-x);
            int diamond = Math.Abs(x%8*2-7) + Math.Abs(y*2-15);
            bool motif = style switch
            {
                0 => diamond == 8 || diamond == 2,
                1 => (x%8 < 2) != (y%8 < 2),
                _ => y is 4 or 6 or 11 or 13 || (y is 8 or 9) && x%4 < 2
            };
            var color = edge == 0 || y == 17 ? wool*.36f :
                edge == 1 || y == 15 || motif ? cream : wool;
            int k = vertices.Count;
            Stitch(x,y,color); Stitch(x+1,y,color); Stitch(x+1,y+1,color); Stitch(x,y+1,color);
            triangles.AddRange(new[] { k,k+1,k+2,k,k+2,k+3 });
        }
        var mesh = new Mesh { name = $"Balcony throw {style+1}" };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return mesh;
    }

    public static object Apply() => Visit(true);
    public static object Check() => Visit(false);

    static object Visit(bool write)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount != 1 ||
            SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Start from one clean scene in Edit Mode.");
        var setup = EditorSceneManager.GetSceneManagerSetup();
        var report = new List<object>();
        try
        {
            foreach (string room in new[] { "StarterYard", "ResidentialYard" })
            {
                var scene = EditorSceneManager.OpenScene($"Assets/TrashHunter/Scenes/{room}.unity");
                var roots = scene.GetRootGameObjects();
                var yard = roots.Single(o => o.name == "After the rain");
                var session = roots.SelectMany(r => r.GetComponentsInChildren<SearchSession>(true)).Single();
                var data = new SerializedObject(session);
                var details = data.FindProperty("yardDetails");
                var fabric = AssetDatabase.LoadAssetAtPath<Material>(Art + "Windfall.mat");
                bool starter = room == "StarterYard";
                if (write)
                {
                    if (details.arraySize != 0 || !fabric || yard.transform.localToWorldMatrix != Matrix4x4.identity ||
                        Directory.GetFiles(Art, starter ? "Laundry *.asset" : "Balcony throw *.asset").Length != 0)
                        throw new InvalidOperationException("Unexpected yard or already dressed.");
                    var pieces = starter ? Laundry(yard, fabric) :
                        new[] { Throw(0,1.18f,.89f), Throw(1,1.01f,.75f), Throw(2,1.14f,.83f) };
                    // Front two rails, then the west rail. Stay on the free side of each flower box.
                    var positions = new[] { new Vector3(-1.23f,4.257f,7.08f), new Vector3(2.97f,4.257f,7.08f),
                        new Vector3(-5.08f,4.257f,5.21f) };
                    details.arraySize = pieces.Length;
                    for (int i = 0; i < pieces.Length; i++)
                    {
                        var mesh = pieces[i];
                        AssetDatabase.CreateAsset(mesh, Art + mesh.name + ".asset");
                        var obj = new GameObject(mesh.name);
                        obj.transform.SetParent(yard.transform, false);
                        if (!starter) obj.transform.SetPositionAndRotation(positions[i], Quaternion.Euler(0,i == 2 ? -90 : 0,0));
                        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
                        var renderer = obj.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial = fabric;
                        details.GetArrayElementAtIndex(i).objectReferenceValue = renderer;
                    }
                    data.ApplyModifiedPropertiesWithoutUndo();
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException(room);
                }
                var renderers = Enumerable.Range(0, details.arraySize)
                    .Select(i => (MeshRenderer)details.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
                if (renderers.Length != (starter ? 5 : 3) || renderers.Distinct().Count() != renderers.Length ||
                    renderers.Any(r => !r || r.sharedMaterial != fabric || r.GetComponent<Collider>() ||
                        !r.GetComponent<MeshFilter>().sharedMesh || r.bounds.min.y < 2.5f) ||
                    yard.GetComponent<MeshRenderer>().sharedMaterials.Contains(fabric))
                    throw new InvalidOperationException("Check the decoration and its clearance.");
                var dress = typeof(SearchSession).GetMethod("DressYard", BindingFlags.NonPublic | BindingFlags.Instance);
                string Show(int seed)
                {
                    dress.Invoke(session, new object[] { seed });
                    return string.Concat(renderers.Select(r => r.enabled ? '1' : '0'));
                }
                var choices = Enumerable.Range(-256, 512).Select(Show).ToArray();
                if (choices.Distinct().Count() != (1 << renderers.Length)-1 ||
                    !choices.SequenceEqual(Enumerable.Range(-256, 512).Select(Show)))
                    throw new InvalidOperationException("Missing or unstable layout.");
                report.Add(new { room, layouts = choices.Distinct().Count(), first = Show(-64),
                    bounds = renderers.Select(r => r.bounds.ToString("F3")).ToArray() });
                foreach (var renderer in renderers) renderer.enabled = true;
            }
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
        return report;
    }
}
