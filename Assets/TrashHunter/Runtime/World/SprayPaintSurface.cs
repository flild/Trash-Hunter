using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrashHunter
{
    internal enum SprayColor { None, Ochre, Blue, Red }

    [Serializable]
    internal struct PaintMark
    {
        public Vector3 point;
        public Vector3 normal;
        public float radius;
        public SprayColor color;
        public HomeFixtureKind fixture;

        internal bool IsValid =>
            color is SprayColor.Ochre or SprayColor.Blue or SprayColor.Red &&
            float.IsFinite(point.x) && float.IsFinite(point.y) && float.IsFinite(point.z) &&
            Mathf.Abs(normal.sqrMagnitude - 1f) < .02f && radius is >= .04f and <= .16f &&
            (fixture == HomeFixtureKind.None || HomeFixture.IsMoving(fixture));
    }

    internal sealed class SprayPaintSurface : MonoBehaviour
    {
        private const float Reach = 3f;
        private const float Spacing = .037f;
        private const float ProbeDepth = .035f;
        private const float Lift = .0018f;
        private const int Grid = 5;
        private const int ChunkSize = 64;

        private readonly List<Mesh> meshes = new();
        private readonly List<GameObject> markObjects = new();
        private readonly bool[] contacts = new bool[Grid * Grid];
        private readonly Vector3[] points = new Vector3[Grid * Grid];
        private readonly List<Vector3> vertices = new(ChunkSize * Grid * Grid);
        private readonly List<Vector2> uv = new(ChunkSize * Grid * Grid);
        private readonly List<Color32> colors = new(ChunkSize * Grid * Grid);
        private readonly List<int> indices = new(ChunkSize * (Grid - 1) * (Grid - 1) * 6);
        private GameState home;
        private Material material;
        private Collider target;
        private Mesh mesh;
        private int marksInChunk;
        private Collider lastTarget;
        private Vector3 lastPoint;
        private Vector3 lastNormal;

        internal static Vector3 HandOffset => new(.225f, -.26f, .52f);
        internal static Quaternion HandRotation => Quaternion.Euler(12f, -10f, -8f);

        internal static Color32 Tint(SprayColor color) => color switch
        {
            SprayColor.Ochre => new Color32(206, 144, 55, 235),
            SprayColor.Blue => new Color32(52, 124, 188, 235),
            SprayColor.Red => new Color32(189, 62, 53, 235),
            _ => default
        };

        internal static void OpenCan(GameObject can, bool open)
        {
            var model = can.transform.Find("SprayPaintModel");
            model.Find("Cap").gameObject.SetActive(!open);
            model.Find("Nozzle").gameObject.SetActive(open);
        }

        internal void RestoreHome(GameState state, HomeFixture[] fixtures)
        {
            home = state;
            Physics.SyncTransforms();
            foreach (var saved in state.Snapshot.homePaint)
            {
                var mark = saved;
                if (mark.fixture != HomeFixtureKind.None)
                {
                    var fixture = Array.Find(fixtures, candidate => candidate.Kind == mark.fixture);
                    if (fixture == null || fixture.MovingPart == null) continue;
                    mark.point = fixture.MovingPart.TransformPoint(mark.point);
                    mark.normal = fixture.MovingPart.TransformDirection(mark.normal);
                }
                if (Physics.Raycast(mark.point + mark.normal * ProbeDepth, -mark.normal,
                    out var hit, 2f * ProbeDepth, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    IsSurface(hit.collider) && Vector3.Dot(hit.normal, mark.normal) > .85f)
                    AddMark(hit.collider, mark);
            }
            Upload();
        }

        internal void BreakStroke() => lastTarget = null;

        internal void ClearHomePaint()
        {
            BreakStroke();
            foreach (var mark in markObjects) Destroy(mark);
            foreach (var allocated in meshes) Destroy(allocated);
            markObjects.Clear();
            meshes.Clear();
            mesh = null;
            target = null;
        }

        internal void Spray(Transform view, SprayColor color)
        {
            if (!Physics.Raycast(view.position, view.forward, out var hit, Reach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                !IsSurface(hit.collider))
            {
                BreakStroke();
                return;
            }

            var radius = .058f + .025f * hit.distance;
            var count = 1;
            var step = Vector3.zero;
            if (hit.collider == lastTarget && Vector3.Dot(lastNormal, hit.normal) > .85f)
            {
                var displacement = hit.point - lastPoint;
                var distance = displacement.magnitude;
                if (distance < Spacing)
                    return;
                if (distance <= .6f)
                {
                    count = Mathf.FloorToInt(distance / Spacing);
                    step = displacement.normalized * Spacing;
                }
            }

            var point = step == Vector3.zero ? hit.point : lastPoint + step;
            for (var index = 0; index < count; index++, point += step)
            {
                var normal = hit.normal;
                var probe = new Ray(point + normal * ProbeDepth, -normal);
                if (!hit.collider.Raycast(probe, out var sample, 2f * ProbeDepth))
                    continue;

                var mark = new PaintMark { point = sample.point, normal = sample.normal, radius = radius, color = color };
                if (AddMark(hit.collider, mark))
                {
                    var fixture = hit.collider.GetComponentInParent<HomeFixture>();
                    if (home != null && fixture != null && HomeFixture.IsMoving(fixture.Kind) && fixture.MovingPart != null)
                    {
                        mark.fixture = fixture.Kind;
                        mark.point = fixture.MovingPart.InverseTransformPoint(mark.point);
                        mark.normal = fixture.MovingPart.InverseTransformDirection(mark.normal);
                    }
                    home?.RecordPaint(mark);
                }
            }

            lastTarget = hit.collider;
            lastPoint = point - step;
            lastNormal = hit.normal;
            Upload();
        }

        private bool IsSurface(Collider collider) => collider.gameObject.scene == gameObject.scene &&
            collider is not CharacterController && (home == null || collider.GetComponentInParent<HomeAppliance>() == null);

        private bool AddMark(Collider surface, PaintMark mark)
        {
            var normal = mark.normal;
            var up = Mathf.Abs(normal.y) > .9f ? Vector3.forward : Vector3.up;
            var right = Vector3.Cross(up, normal).normalized;
            up = Vector3.Cross(normal, right);
            var parent = surface.transform;

            for (var row = 0; row < Grid; row++)
            for (var column = 0; column < Grid; column++)
            {
                var index = row * Grid + column;
                var x = 2f * column / (Grid - 1) - 1f;
                var y = 2f * row / (Grid - 1) - 1f;
                var sample = mark.point + mark.radius * (right * x + up * y);
                var ray = new Ray(sample + normal * ProbeDepth, -normal);
                contacts[index] = surface.Raycast(ray, out var hit, 2f * ProbeDepth) &&
                    Vector3.Dot(normal, hit.normal) > .65f;
                points[index] = contacts[index]
                    ? parent.InverseTransformPoint(hit.point + hit.normal * Lift)
                    : parent.InverseTransformPoint(sample + normal * Lift);
            }

            if (!contacts[Grid * Grid / 2])
                return false;
            if (target != surface || mesh == null || marksInChunk >= ChunkSize)
                StartChunk(surface);
            var start = vertices.Count;
            var firstIndex = indices.Count;
            for (var row = 0; row < Grid - 1; row++)
            for (var column = 0; column < Grid - 1; column++)
            {
                var i = row * Grid + column;
                AddTriangle(i, i + 1, i + Grid);
                AddTriangle(i + 1, i + Grid + 1, i + Grid);
            }
            if (indices.Count == firstIndex)
                return false;

            Color32 color = ((Color)Tint(mark.color)).linear;
            for (var row = 0; row < Grid; row++)
            for (var column = 0; column < Grid; column++)
            {
                vertices.Add(points[row * Grid + column]);
                uv.Add(new Vector2((float)column / (Grid - 1), (float)row / (Grid - 1)));
                colors.Add(color);
            }
            marksInChunk++;
            return true;

            void AddTriangle(int a, int b, int c)
            {
                if (!contacts[a] || !contacts[b] || !contacts[c])
                    return;
                indices.Add(start + a);
                indices.Add(start + b);
                indices.Add(start + c);
            }
        }

        private void StartChunk(Collider surface)
        {
            Upload();
            target = surface;
            marksInChunk = 0;
            vertices.Clear();
            uv.Clear();
            colors.Clear();
            indices.Clear();

            if (material == null)
                material = new Material(Resources.Load<Shader>("SprayPaintMark"));
            var markObject = new GameObject("Spray paint");
            markObjects.Add(markObject);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(markObject, surface.gameObject.scene);
            markObject.transform.SetParent(surface.transform, false);
            mesh = new Mesh { name = "Spray paint" };
            mesh.MarkDynamic();
            meshes.Add(mesh);
            markObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = markObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingOrder = meshes.Count;
        }

        private void Upload()
        {
            if (mesh == null || indices.Count == 0)
                return;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
        }

        private void OnDestroy()
        {
            foreach (var allocated in meshes)
                Destroy(allocated);
            Destroy(material);
        }
    }
}
