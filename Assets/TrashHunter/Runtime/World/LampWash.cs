using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TrashHunter
{
    internal sealed class LampWash : IDisposable
    {
        private const float BrushRadius = 0.022f;
        private readonly MeshCollider[] surfaces;
        private readonly MudPatch[] patches;
        private readonly Material mud;
        private MudPatch lastPatch;
        private ulong lastPass;
        private Vector2? previousPointer;

        internal LampWash(GameObject lamp, Renderer[] shell, DirtLevel dirt)
        {
            mud = new Material(shell[0].sharedMaterial.shader) { name = "SV-04 Workbench Mud" };
            mud.SetColor("_BaseColor", new Color(0.23f, 0.15f, 0.085f));
            mud.SetFloat("_Smoothness", 0f);

            var meshes = lamp.GetComponentsInChildren<MeshFilter>();
            surfaces = new MeshCollider[meshes.Length];
            for (var i = 0; i < meshes.Length; i++)
            {
                var probe = new GameObject("Wash surface") { layer = 2 }; // Ignore Raycast
                probe.transform.SetParent(meshes[i].transform, false);
                surfaces[i] = probe.AddComponent<MeshCollider>();
                surfaces[i].sharedMesh = meshes[i].sharedMesh;
            }

            var basePanel = shell[0].transform;
            var shade = shell[1].transform;
            var spots = new List<MudPatch>
            {
                new(basePanel, mud, Vector3.right, Vector3.back, new(-0.28f, 0.23f), new(0.23f, 0.31f)),
                new(shade, mud, Vector3.right, Vector3.back, new(0.04f, 0.09f), new(0.50f, 0.37f))
            };
            if (dirt == DirtLevel.Heavy)
            {
                spots.Add(new MudPatch(shade, mud, Vector3.right, Vector3.up, new(0.01f, 0.02f), new(0.59f, 0.67f)));
                spots.Add(new MudPatch(basePanel, mud, Vector3.left, Vector3.up, new(0.26f, 0f), new(0.25f, 0.72f)));
            }

            patches = spots.ToArray();
        }

        internal void EndStroke() => previousPointer = null;

        internal bool Stroke(Camera camera, Vector2 pointer, bool freshPress)
        {
            if (freshPress)
                EndStroke();
            if (!camera.pixelRect.Contains(pointer))
            {
                EndStroke();
                return false;
            }

            var start = previousPointer ?? pointer;
            if (previousPointer.HasValue && start == pointer)
                return false;

            previousPointer = pointer;
            Physics.SyncTransforms();
            var step = Mathf.Max(2f, camera.pixelHeight * 0.006f);
            var samples = Mathf.CeilToInt(Vector2.Distance(start, pointer) / step);
            for (var i = 1; i <= Mathf.Max(1, samples); i++)
            {
                var position = samples == 0 ? pointer : Vector2.Lerp(start, pointer, (float)i / samples);
                if (WipeAt(camera.ScreenPointToRay(position), camera.farClipPlane))
                    return true;
            }

            return false;
        }

        private bool WipeAt(Ray ray, float distance)
        {
            Collider surface = null;
            var position = Vector3.zero;
            foreach (var candidate in surfaces)
            {
                if (candidate.Raycast(ray, out var hit, distance))
                {
                    surface = candidate;
                    position = hit.point;
                    distance = hit.distance;
                }
            }

            if (surface == null)
                return false;

            foreach (var patch in patches)
            {
                if (patch.Surface != surface.transform.parent)
                    continue;

                var removed = patch.Wipe(position);
                if (removed != 0)
                {
                    lastPatch = patch;
                    lastPass = removed;
                }
            }

            foreach (var patch in patches)
            {
                if (!patch.IsClean)
                    return false;
            }

            return true;
        }

        internal void RestoreFinalContact()
        {
            lastPatch.Restore(lastPass);
            lastPatch = null;
            lastPass = 0;
        }

        public void Dispose()
        {
            foreach (var patch in patches)
                patch.Dispose();
            foreach (var surface in surfaces)
            {
                surface.gameObject.SetActive(false);
                Object.Destroy(surface.gameObject);
            }
            Object.Destroy(mud);
        }

        private sealed class MudPatch : IDisposable
        {
            private const int Columns = 7;
            private const string Pattern =
                "  ###  " +
                " #### #" +
                "#######" +
                " ######" +
                "  ## # ";

            private readonly GameObject mark;
            private readonly Mesh mesh;
            private readonly Vector3 normal;
            private readonly Vector3[] centers = new Vector3[Pattern.Length];
            private readonly List<int> triangles = new(Pattern.Length * 6);
            private ulong cells;

            internal Transform Surface => mark.transform.parent;
            internal bool IsClean => cells == 0;

            internal MudPatch(Transform surface, Material material, Vector3 u, Vector3 v, Vector2 offset, Vector2 size)
            {
                mark = new GameObject("Mud patch");
                mark.transform.SetParent(surface, false);
                mark.AddComponent<MeshRenderer>().sharedMaterial = material;
                mesh = new Mesh { name = "SV-04 Mud Patch" };
                mesh.MarkDynamic();
                mark.AddComponent<MeshFilter>().sharedMesh = mesh;

                normal = Vector3.Cross(u, v);
                var center = normal * 0.505f + u * offset.x + v * offset.y;
                var dx = u * (size.x / Columns);
                var dy = v * (size.y / (Pattern.Length / Columns));
                var start = center - (u * size.x + v * size.y) * 0.5f;
                var vertices = new Vector3[Pattern.Length * 4];
                var normals = new Vector3[vertices.Length];
                for (var i = 0; i < Pattern.Length; i++)
                {
                    if (Pattern[i] == ' ')
                        continue;

                    cells |= 1UL << i;
                    var corner = start + dx * (i % Columns) + dy * (i / Columns);
                    var vertex = 4 * i;
                    vertices[vertex] = corner;
                    vertices[vertex + 1] = corner + dx;
                    vertices[vertex + 2] = corner + dx + dy;
                    vertices[vertex + 3] = corner + dy;
                    centers[i] = corner + (dx + dy) * 0.5f;
                    for (var j = 0; j < 4; j++)
                        normals[vertex + j] = normal;
                }

                mesh.vertices = vertices;
                mesh.normals = normals;
                mesh.RecalculateBounds();
                Refresh();
            }

            internal ulong Wipe(Vector3 position)
            {
                var local = Surface.InverseTransformPoint(position);
                if (Mathf.Abs(Vector3.Dot(local, normal) - 0.5f) > 0.01f)
                    return 0;

                ulong removed = 0;
                for (var i = 0; i < centers.Length; i++)
                {
                    var cell = 1UL << i;
                    if ((cells & cell) != 0 &&
                        (Surface.TransformPoint(centers[i]) - position).sqrMagnitude <= BrushRadius * BrushRadius)
                        removed |= cell;
                }

                if (removed != 0)
                {
                    cells &= ~removed;
                    Refresh();
                }
                return removed;
            }

            internal void Restore(ulong cellsToRestore)
            {
                cells |= cellsToRestore;
                Refresh();
            }

            private void Refresh()
            {
                triangles.Clear();
                for (var i = 0; i < centers.Length; i++)
                {
                    if ((cells & (1UL << i)) == 0)
                        continue;

                    var vertex = 4 * i;
                    triangles.Add(vertex);
                    triangles.Add(vertex + 1);
                    triangles.Add(vertex + 2);
                    triangles.Add(vertex);
                    triangles.Add(vertex + 2);
                    triangles.Add(vertex + 3);
                }
                mesh.SetTriangles(triangles, 0, false);
            }

            public void Dispose()
            {
                mark.SetActive(false);
                Object.Destroy(mark);
                Object.Destroy(mesh);
            }
        }
    }
}
