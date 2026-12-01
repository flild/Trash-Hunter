using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TrashHunter
{
    internal sealed class LampWash : IDisposable
    {
        private const float BrushRadius = 0.022f;
        private readonly WorkbenchSurfaces surfaces;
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

            surfaces = new WorkbenchSurfaces(lamp);

            Physics.SyncTransforms();
            var basePanel = Array.Find(lamp.GetComponentsInChildren<Renderer>(),
                renderer => renderer.name == "Base_Lower") ?? shell[0];
            var shade = shell[1];
            var spots = new List<MudPatch>
            {
                new(basePanel, lamp.transform, surfaces, mud, Vector3.back, new(-0.17f, 0f), new(0.24f, 0.32f)),
                new(shade, lamp.transform, surfaces, mud, Vector3.back, new(-0.27f, 0.14f), new(0.24f, 0.27f))
            };
            if (dirt == DirtLevel.Heavy)
            {
                spots.Add(new MudPatch(shade, lamp.transform, surfaces, mud, Vector3.up, new(0.01f, 0.02f), new(0.59f, 0.67f)));
                spots.Add(new MudPatch(basePanel, lamp.transform, surfaces, mud, Vector3.forward, new(0.22f, 0f), new(0.25f, 0.32f)));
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
            var surface = surfaces.Hit(ray, distance, out var position);

            if (surface == null)
                return false;

            foreach (var patch in patches)
            {
                if (patch.Surface != surface)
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
            surfaces.Dispose();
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
            private readonly Vector3[] centers = new Vector3[Pattern.Length];
            private readonly List<int> triangles = new(Pattern.Length * 6);
            private ulong cells;

            internal Transform Surface => mark.transform.parent;
            internal bool IsClean => cells == 0;

            internal MudPatch(Renderer surface, Transform lamp, WorkbenchSurfaces surfaces, Material material,
                Vector3 direction, Vector2 offset, Vector2 size)
            {
                mark = new GameObject("Mud patch");
                mark.transform.SetParent(surface.transform, false);
                mark.AddComponent<MeshRenderer>().sharedMaterial = material;
                mesh = new Mesh { name = "SV-04 Mud Patch" };
                mesh.MarkDynamic();
                mark.AddComponent<MeshFilter>().sharedMesh = mesh;

                // Project the cells onto the imported mesh so rounded panels remain washable.
                var normal = lamp.TransformDirection(direction);
                var u = lamp.right;
                var v = Vector3.Cross(normal, u);
                var matrix = lamp.worldToLocalMatrix * surface.localToWorldMatrix;
                var bounds = surface.localBounds;
                var localExtents = Abs(matrix.MultiplyVector(Vector3.right * bounds.extents.x)) +
                    Abs(matrix.MultiplyVector(Vector3.up * bounds.extents.y)) +
                    Abs(matrix.MultiplyVector(Vector3.forward * bounds.extents.z));
                var width = 2f * localExtents.x;
                var height = 2f * (direction.y == 0f ? localExtents.y : localExtents.z);
                var dx = u * (size.x * width / Columns);
                var dy = v * (size.y * height / (Pattern.Length / Columns));
                var center = surface.bounds.center + u * (offset.x * width) + v * (offset.y * height);
                var start = center - (dx * Columns + dy * (Pattern.Length / Columns)) * 0.5f;
                var vertices = new Vector3[Pattern.Length * 4];
                var normals = new Vector3[vertices.Length];
                for (var i = 0; i < Pattern.Length; i++)
                {
                    if (Pattern[i] == ' ')
                        continue;

                    var corner = start + dx * (i % Columns) + dy * (i / Columns);
                    var vertex = 4 * i;
                    if (!Project(corner, vertex) || !Project(corner + dx, vertex + 1) ||
                        !Project(corner + dx + dy, vertex + 2) || !Project(corner + dy, vertex + 3))
                        continue;
                    cells |= 1UL << i;
                    centers[i] = (vertices[vertex] + vertices[vertex + 1] + vertices[vertex + 2] + vertices[vertex + 3]) * .25f;
                }

                mesh.vertices = vertices;
                mesh.normals = normals;
                mesh.RecalculateBounds();

                bool Project(Vector3 point, int index)
                {
                    if (!surfaces.Project(surface.transform, new Ray(point + normal, -normal), out var hit))
                        return false;
                    vertices[index] = Surface.InverseTransformPoint(hit.point + hit.normal * .0015f);
                    normals[index] = Surface.InverseTransformDirection(hit.normal);
                    return true;
                }
                Refresh();
            }

            private static Vector3 Abs(Vector3 value) => new(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));

            internal ulong Wipe(Vector3 position)
            {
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
