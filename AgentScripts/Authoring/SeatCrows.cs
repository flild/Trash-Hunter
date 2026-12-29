using System;
using System.Linq;
using System.Reflection;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SeatCrows
{
    const string Prefab = "Assets/TrashHunter/Content/Models/Environment/Crow/Prefabs/Crow.prefab";
    const int Wire = 5, FirstRook = 49188, Removed = 5 * 136;
    static readonly float[] Seats = { .21f, .304f, .65f, .705f, .76f };
    static readonly float[] Phases = { .04f, .62f, .27f, .83f, .45f };

    static Mesh Yard()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty ||
            scene.path != "Assets/TrashHunter/Scenes/SecondYard.unity")
            throw new InvalidOperationException("Open clean SecondYard in Edit Mode.");
        var yard = scene.GetRootGameObjects().Single(r => r.name == "After the rain");
        var mesh = yard.GetComponent<MeshFilter>().sharedMesh;
        if (yard.transform.localToWorldMatrix != Matrix4x4.identity ||
            yard.GetComponent<MeshRenderer>().sharedMaterials[Wire].name != "Wire" ||
            AssetDatabase.GetAssetPath(mesh) != "Assets/TrashHunter/Content/Courtyards/SecondYard.asset")
            throw new InvalidOperationException("Unexpected yard geometry.");
        return mesh;
    }

    // The middle cable is 16 four-sided rods. Read their axes from opposite corners.
    static Pose Seat(Vector3[] vertices, float t, bool faceYard)
    {
        var span = Mathf.FloorToInt(t * 16);
        int start = 48676 + span * 16;
        var a = (vertices[start] + vertices[start + 8]) * .5f;
        var b = (vertices[start + 3] + vertices[start + 11]) * .5f;
        var axis = (b - a).normalized;
        var up = Vector3.Cross(Vector3.forward, axis);
        var point = Vector3.Lerp(a, b, t * 16 - span);
        if (Mathf.Abs(point.z - 7.55f) > .0001f || Mathf.Min((point-a).magnitude, (point-b).magnitude) < .075f)
            throw new InvalidOperationException("Check wire and toe clearance.");
        foreach (var corner in new[] { Vector3.forward, -up, Vector3.back, up })
        {
            if ((vertices[start] - a - corner * .014f).magnitude > .0001f ||
                (vertices[start + 3] - b - corner * .014f).magnitude > .0001f)
                throw new InvalidOperationException("Unexpected cable section.");
            start += 4;
        }
        return new Pose(point, Quaternion.LookRotation(faceYard ? Vector3.back : Vector3.forward, up));
    }

    // One-time migration of the LY-010 mesh. Preserve all channels and other submeshes.
    public static object Apply()
    {
        var mesh = Yard();
        var v = mesh.vertices;
        var scene = SceneManager.GetActiveScene();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        if (!prefab || v.Length != 63252 || mesh.subMeshCount != 22 || mesh.GetVertexAttributes().Length != 5 ||
            scene.GetRootGameObjects().Any(r => r.GetComponentInChildren<CrowIdle>(true)))
            throw new InvalidOperationException("Expected the original SecondYard.");
        var poses = Seats.Select((t, i) => Seat(v, t, i != 3)).ToArray();
        var triangles = Enumerable.Range(0, mesh.subMeshCount).Select(i => mesh.GetTriangles(i)).ToArray();
        bool Rook(int index) => index >= FirstRook && index < FirstRook + Removed;
        var expected = Enumerable.Range(0, Removed / 4)
            .SelectMany(q => new[] { 0, 1, 2, 0, 2, 3 }.Select(i => FirstRook + q * 4 + i));
        if (!triangles[Wire].Where(Rook).SequenceEqual(expected) ||
            triangles.Where((_, i) => i != Wire).Any(indices => indices.Any(Rook)))
            throw new InvalidOperationException("Unexpected Wire topology.");
        var old = new[] { .21f, .31f, .65f, .705f, .76f };
        for (int i = 0; i < old.Length; i++)
        {
            float t = old[i];
            var leg = new Vector3(-5.54f + 9.76f*t + .014f, 5.64f - 3.08f*t*(1-t), 7.55f);
            if ((v[FirstRook + 136*i + 108] - leg).magnitude > .0001f)
                throw new InvalidOperationException("Rook positions changed.");
        }

        T[] Keep<T>(T[] data) => data.Take(FirstRook).Concat(data.Skip(FirstRook + Removed)).ToArray();
        var normals = Keep(mesh.normals);
        var tangents = Keep(mesh.tangents);
        var colors = Keep(mesh.colors32);
        var uv = Keep(mesh.uv);
        mesh.Clear();
        mesh.vertices = Keep(v);
        mesh.normals = normals;
        mesh.tangents = tangents;
        mesh.colors32 = colors;
        mesh.uv = uv;
        mesh.subMeshCount = triangles.Length;
        for (int i = 0; i < triangles.Length; i++)
            mesh.SetTriangles(triangles[i].Where(j => !Rook(j))
                .Select(j => j < FirstRook ? j : j - Removed).ToArray(), i, false);
        mesh.RecalculateBounds();

        var flock = new GameObject("Crows on wire");
        for (int i = 0; i < poses.Length; i++)
        {
            var bird = (GameObject)PrefabUtility.InstantiatePrefab(prefab, flock.transform);
            bird.name = $"Crow {i+1}";
            bird.transform.SetPositionAndRotation(poses[i].position, poses[i].rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(bird.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(bird);
            var idle = new SerializedObject(bird.AddComponent<CrowIdle>());
            idle.FindProperty("phase").floatValue = Phases[i];
            idle.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssetIfDirty(mesh);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save SecondYard.");
        return Check();
    }

    // Both destinations are at the midpoint of a free, straight section of cable.
    public static object AddFlight()
    {
        Check();
        var vertices = Yard().vertices;
        var flock = GameObject.Find("Crows on wire");
        if (flock.GetComponent<CrowFlight>()) throw new InvalidOperationException("Flight is already configured.");
        var flight = new SerializedObject(flock.AddComponent<CrowFlight>());
        flight.FindProperty("session").objectReferenceValue = UnityEngine.Object.FindObjectsByType<SearchSession>().Single();
        flight.FindProperty("leader").objectReferenceValue = flock.transform.Find("Crow 5").GetComponent<CrowIdle>();
        flight.FindProperty("follower").objectReferenceValue = flock.transform.Find("Crow 4").GetComponent<CrowIdle>();
        flight.FindProperty("leaderPerch").boxedValue = Seat(vertices, 6.5f / 16, false);
        flight.FindProperty("followerPerch").boxedValue = Seat(vertices, 8.5f / 16, true);
        flight.ApplyModifiedPropertiesWithoutUndo();
        var scene = flock.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save SecondYard.");
        return Check();
    }

    public static object CheckFlight()
    {
        Check();
        var wire = Yard().vertices;
        var source = GameObject.Find("Crows on wire");
        var data = new SerializedObject(source.GetComponent<CrowFlight>());
        var poses = new[] { Seat(wire, 6.5f / 16, false), Seat(wire, 8.5f / 16, true) };
        var preview = EditorSceneManager.NewPreviewScene();
        var mesh = new Mesh();
        try
        {
            var vertices = new System.Collections.Generic.List<Vector3>();
            var type = typeof(CrowFlight).GetNestedType("Bird", BindingFlags.NonPublic);
            var sample = type.GetMethod("Sample");
            float minSide = 10, minMiddle = 10, minFoot = 10, minBird = 10, maxSpan = 0, maxStep = 0;
            string closest = null;
            var boxes = new Bounds[2, 260];
            var neighbours = Seats.Take(3).Select(t => new Bounds(Seat(wire, t, true).position +
                Vector3.up * .17f, new Vector3(.34f, .46f, .7f))).ToArray();
            var names = new[] { "leader", "follower" };
            const int rate = 120;
            for (int n = 0; n < 2; n++)
            {
                var original = (CrowIdle)data.FindProperty(names[n]).objectReferenceValue;
                var perch = data.FindProperty(names[n] + "Perch");
                var target = new Pose(perch.FindPropertyRelative("position").vector3Value,
                    perch.FindPropertyRelative("rotation").quaternionValue);
                if (original.name != "Crow " + (5-n) || target.position != poses[n].position ||
                    Quaternion.Angle(target.rotation, poses[n].rotation) > .05f)
                    throw new InvalidOperationException("Flight seats changed.");
                var crow = (CrowIdle)UnityEngine.Object.Instantiate(original, preview);
                var skin = crow.GetComponentInChildren<SkinnedMeshRenderer>();
                var animator = crow.GetComponent<Animator>();
                var bird = Activator.CreateInstance(type, crow, target);
                animator.Rebind();
                animator.Update(0);
                var prior = crow.transform.position;
                foreach (bool outbound in new[] { true, false })
                for (int f = 0; f < boxes.GetLength(1); f++)
                {
                    animator.Update(1f / rate);
                    float time = f / (float)rate - n * .32f;
                    sample.Invoke(bird, new object[] { time, outbound });
                    skin.BakeMesh(mesh);
                    mesh.GetVertices(vertices);
                    var matrix = skin.transform.localToWorldMatrix;
                    var box = new Bounds(crow.transform.position, Vector3.zero);
                    maxStep = Mathf.Max(maxStep, Vector3.Distance(prior, crow.transform.position));
                    prior = crow.transform.position;
                    foreach (var vertex in vertices)
                    {
                        var p = matrix.MultiplyPoint3x4(vertex);
                        box.Encapsulate(p);
                        // Three cables, each made of 16 rods. Interpolate the actual
                        // segment, not the parabola used to place the original knots.
                        float x = (p.x + 5.54f) / .61f;
                        int span = Mathf.FloorToInt(x);
                        int cable = Mathf.RoundToInt((p.z - 7.55f) / .85f);
                        if (Math.Abs(cable) > 1) continue;
                        int k = 48676 + cable * 256 + span * 16;
                        var a = (wire[k] + wire[k+8]) * .5f;
                        var b = (wire[k+3] + wire[k+11]) * .5f;
                        var d = p - Vector3.Lerp(a, b, x - span);
                        if (cable != 0) minSide = Mathf.Min(minSide, d.magnitude);
                        else if (time > .225f && time < 1.535f) minMiddle = Mathf.Min(minMiddle, d.magnitude);
                        else minFoot = Mathf.Min(minFoot, Mathf.Abs(d.y) + Mathf.Abs(d.z));
                    }
                    maxSpan = Mathf.Max(maxSpan, box.size.x, box.size.z);
                    if (box.min.y < 4.65f || box.min.x < -2.35f || box.max.x > 2.8f ||
                        box.min.z < 5.4f || box.max.z > 9.7f)
                        throw new InvalidOperationException($"Outside clear yard volume {n}/{f}: {box}");
                    void CheckGap(Bounds other)
                    {
                        var gap = Vector3.Max(other.min - box.max, box.min - other.max);
                        if (Mathf.Max(gap.x, gap.y, gap.z) < minBird) closest = $"{n} {outbound} {time:F3} {box} vs {other}";
                        minBird = Mathf.Min(minBird, Mathf.Max(gap.x, gap.y, gap.z));
                    }
                    if (n == 0) boxes[outbound ? 0 : 1, f] = box;
                    else CheckGap(boxes[outbound ? 0 : 1, f]);
                    foreach (var other in neighbours) CheckGap(other);
                }
            }
            // Idle toe pads grip 1 mm into the 14 mm diamond section.
            if (minBird < .01f || minSide < .05f || minMiddle < .03f || minFoot < .0129f ||
                maxSpan < .9f || maxStep > .065f)
                throw new InvalidOperationException($"Check flight: {minBird}, {minSide}, {minMiddle}, {minFoot}, {maxSpan}, {maxStep}, {closest}");
            return new { rate, samples = 4 * boxes.GetLength(1), minSide, minMiddle, minFoot, minBird, maxSpan, maxStep };
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mesh);
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    public static object Check()
    {
        var mesh = Yard();
        var v = mesh.vertices;
        var roots = SceneManager.GetActiveScene().GetRootGameObjects();
        var birds = roots.SelectMany(r => r.GetComponentsInChildren<Animator>(true))
            .Where(a => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(a) == Prefab)
            .OrderBy(a => a.transform.position.x).ToArray();
        if (v.Length != 63252 - Removed || mesh.GetIndices(Wire).Length != 31320 || birds.Length != Seats.Length ||
            Enumerable.Range(0, mesh.subMeshCount).Any(i => mesh.GetSubMesh(i).bounds.size == Vector3.zero))
            throw new InvalidOperationException("Check silhouettes and prefab count.");
        for (int i = 0; i < birds.Length; i++)
        {
            var bird = birds[i];
            var seat = Seat(v, Seats[i], i != 3);
            var idle = new SerializedObject(bird.GetComponent<CrowIdle>());
            if (Vector3.Distance(bird.transform.position, seat.position) > .0001f ||
                Quaternion.Angle(bird.transform.rotation, seat.rotation) > .05f ||
                bird.transform.lossyScale != Vector3.one || !bird.isActiveAndEnabled ||
                bird.GetComponentInChildren<Collider>(true) || idle.FindProperty("phase").floatValue != Phases[i])
                throw new InvalidOperationException($"Check {bird.name}.");
        }
        return new { mesh.vertexCount, seats = birds.Select(b => b.transform.position.ToString("F5")).ToArray(),
            lights = roots.Sum(r => r.GetComponentsInChildren<Light>(true).Length),
            colliders = roots.Sum(r => r.GetComponentsInChildren<Collider>(true).Length) };
    }
}
