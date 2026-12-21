using System;
using System.Collections.Generic;
using System.Linq;
using TrashHunter;
using UnityEditor.SceneManagement;
using UnityEngine;

// Measure the broad side of each authored model on a 5 cm grid, independent of its pile pose.
const float cell = BagInventory.CellMeters;
var result = new List<object>();
var scene = EditorSceneManager.OpenPreviewScene("Assets/TrashHunter/Scenes/ItemTest.unity");
try
{
    foreach (var item in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SearchItem>(true)).OrderBy(item => item.Id))
    {
        var meshes = new List<(Vector3[] vertices, int[] triangles)>();
        var toAxes = Matrix4x4.TRS(item.transform.position, item.transform.rotation, Vector3.one).inverse;
        var bounds = new Bounds();
        var hasVertices = false;
        foreach (var renderer in item.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (renderer.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null)
                Include(filter.sharedMesh, filter.transform);
        }
        foreach (var renderer in item.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var baked = new Mesh();
            try { renderer.BakeMesh(baked); Include(baked, renderer.transform); }
            finally { UnityEngine.Object.DestroyImmediate(baked); }
        }
        if (!hasVertices) throw new InvalidOperationException($"No geometry for {item.Id}");

        var size = bounds.size;
        var lay = size.y <= size.x && size.y <= size.z ? Quaternion.identity :
            size.z <= size.x && size.z <= size.y ? Quaternion.Euler(90, 0, 0) :
            Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, 90, 0);
        var projected = meshes.Select(mesh => (vertices: mesh.vertices.Select(vertex =>
        {
            var point = lay * vertex;
            return new Vector2(point.x, -point.z);
        }).ToArray(), mesh.triangles)).ToArray();
        var points = projected.SelectMany(mesh => mesh.vertices).ToArray();
        var min = new Vector2(points.Min(p => p.x), points.Min(p => p.y));
        var max = new Vector2(points.Max(p => p.x), points.Max(p => p.y));
        var width = Mathf.Max(1, Mathf.CeilToInt((max.x - min.x - .00001f) / cell));
        var height = Mathf.Max(1, Mathf.CeilToInt((max.y - min.y - .00001f) / cell));
        var origin = (min + max - new Vector2(width, height) * cell) / 2f;
        var occupied = new bool[height, width];
        foreach (var mesh in projected)
        {
            for (var i = 0; i < mesh.triangles.Length; i += 3)
            {
                var a = (mesh.vertices[mesh.triangles[i]] - origin) / cell;
                var b = (mesh.vertices[mesh.triangles[i + 1]] - origin) / cell;
                var c = (mesh.vertices[mesh.triangles[i + 2]] - origin) / cell;
                var left = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x)));
                var right = Mathf.Min(width - 1, Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x)));
                var top = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y, c.y)));
                var bottom = Mathf.Min(height - 1, Mathf.FloorToInt(Mathf.Max(a.y, b.y, c.y)));
                for (var row = top; row <= bottom; row++)
                    for (var column = left; column <= right; column++)
                        if (!occupied[row, column] && Overlaps(a, b, c, new Vector2(column + .5f, row + .5f)))
                            occupied[row, column] = true;
            }
        }
        var mask = Enumerable.Range(0, height).Select(y => new string(Enumerable.Range(0, width)
            .Select(x => occupied[y, x] ? '#' : '.').ToArray())).ToArray();
        var angles = lay.eulerAngles;
        result.Add(new { id = item.Id, mesh = size.ToString("F3"), width, height, shape = mask,
            euler = new { x = Mathf.RoundToInt(angles.x), y = Mathf.RoundToInt(angles.y), z = Mathf.RoundToInt(angles.z) } });

        void Include(Mesh mesh, Transform part)
        {
            var matrix = toAxes * part.localToWorldMatrix;
            var vertices = mesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();
            foreach (var point in vertices)
            {
                if (!hasVertices) { bounds = new Bounds(point, Vector3.zero); hasVertices = true; }
                else bounds.Encapsulate(point);
            }
            meshes.Add((vertices, mesh.triangles));
        }
    }
}
finally { EditorSceneManager.ClosePreviewScene(scene); }
return result;

// The bounding-box test is performed by the caller. The three triangle edge normals
// provide the remaining separating axes for a triangle and an axis-aligned cell.
bool Overlaps(Vector2 a, Vector2 b, Vector2 c, Vector2 center)
{
    return Axis(a, b) && Axis(b, c) && Axis(c, a);

    bool Axis(Vector2 from, Vector2 to)
    {
        var edge = to - from;
        var normal = new Vector2(-edge.y, edge.x);
        var radius = (Mathf.Abs(normal.x) + Mathf.Abs(normal.y)) * .5f;
        var p = Vector2.Dot(a - center, normal);
        var q = Vector2.Dot(b - center, normal);
        var r = Vector2.Dot(c - center, normal);
        return Mathf.Min(p, q, r) <= radius && Mathf.Max(p, q, r) >= -radius;
    }
}

