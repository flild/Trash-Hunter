using System;
using System.Collections.Generic;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AuthorSearchYards
{
    private const string UndoLabel = "Install search yard models";
    private const string Models = "Assets/TrashHunter/Content/Models/Environment";
    private const float Tolerance = 0.003f;
    private static readonly string[] Yards = { "ContainerSearch", "SecondYard" };
    private static readonly Dictionary<string, int> MeshCounts = new()
    {
        ["RollOffContainer"] = 24, ["Wall_Straight_2m"] = 1, ["WorkshopFacade"] = 31,
        ["YardPallet"] = 19, ["YardBoardOffcuts"] = 5, ["YardSheetMetal"] = 2,
        ["YardWoodenCrate"] = 24, ["YardMetalCabinet"] = 21
    };

    public static object Preview() => Visit(apply: false, verify: false);
    public static object Apply() => Visit(apply: true, verify: false);
    public static object Verify() => Visit(apply: false, verify: true);

    private static object Visit(bool apply, bool verify)
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode required.");
        var active = SceneManager.GetActiveScene();
        var opened = new List<Scene>();
        var scenes = new List<Scene>();
        var saved = new List<Scene>();
        var checks = new List<string>();
        var group = -1;
        try
        {
            foreach (var name in Yards)
            {
                var path = $"Assets/TrashHunter/Scenes/{name}.unity";
                var scene = SceneManager.GetSceneByPath(path);
                Require(!scene.IsValid() || (scene.isLoaded && !scene.isDirty), $"Scene must be clean: {path}.");
                if (!apply)
                {
                    scene = EditorSceneManager.OpenPreviewScene(path);
                    opened.Add(scene);
                }
                else if (!scene.isLoaded)
                {
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    opened.Add(scene);
                }
                scenes.Add(scene);
            }

            var assets = MeshCounts.Keys.ToDictionary(name => name, Load);
            if (apply)
            {
                Undo.IncrementCurrentGroup();
                group = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName(UndoLabel);
            }
            foreach (var scene in scenes)
            {
                var before = ProtectedState(scene);
                var author = new Yard(scene, assets, apply, verify);
                author.Install();
                Require(ProtectedState(scene) == before, $"Original collider, body, marker or gameplay component changed in {scene.path}.");
                checks.AddRange(author.Checks);
            }
            if (apply)
            {
                Undo.FlushUndoRecordObjects();
                foreach (var scene in scenes)
                {
                    Require(EditorSceneManager.SaveScene(scene), $"Save failed: {scene.path}.");
                    saved.Add(scene);
                }
                Undo.CollapseUndoOperations(group);
            }
            return new
            {
                mode = apply ? "saved" : verify ? "reopened" : "preview",
                guids = assets.ToDictionary(pair => pair.Key, pair => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(pair.Value))),
                checks
            };
        }
        catch
        {
            if (group >= 0)
            {
                Undo.FlushUndoRecordObjects();
                Undo.RevertAllDownToGroup(group);
                foreach (var scene in saved)
                    Require(EditorSceneManager.SaveScene(scene), $"Could not restore {scene.path} after a save failure.");
            }
            throw;
        }
        finally
        {
            foreach (var scene in opened.AsEnumerable().Reverse())
            {
                if (active.isLoaded && SceneManager.GetActiveScene() != active)
                    SceneManager.SetActiveScene(active);
                if (apply)
                    EditorSceneManager.CloseScene(scene, true);
                else
                    EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }

    private sealed class Yard
    {
        private readonly Scene scene;
        private readonly Dictionary<string, GameObject> assets;
        private readonly bool recordUndo;
        private readonly bool verify;
        private readonly bool workshop;
        private readonly Transform environment;
        private readonly Transform yard;
        private readonly Transform container;
        private readonly Transform scrap;
        private readonly List<MeshRenderer> installed = new();
        private int hidden;
        private int instances;
        public List<string> Checks { get; } = new();

        public Yard(Scene scene, Dictionary<string, GameObject> assets, bool recordUndo, bool verify)
        {
            this.scene = scene;
            this.assets = assets;
            this.recordUndo = recordUndo;
            this.verify = verify;
            workshop = scene.path.EndsWith("/SecondYard.unity");
            environment = Root(scene, "Environment");
            yard = Child(environment, workshop ? "Workshop Yard" : "Service Yard");
            container = Child(environment, workshop ? "Workshop Skip" : "Roll-off Container");
            scrap = Child(environment, "Fixed Scrap");
        }

        public void Install()
        {
            InstallBoundaryWalls();
            InstallContainer();
            InstallScrap();
            if (workshop)
                InstallWorkshop();
            CheckRoute();
            foreach (var renderer in installed)
                CheckRenderer(renderer);
            Checks.Insert(0, $"{scene.name}: {instances} FBX instances, {installed.Count} enabled meshes, {hidden} disabled original renderers");
        }

        private void InstallBoundaryWalls()
        {
            var rear = Child(yard, "Concrete rear wall");
            var rearBounds = Box(rear);
            TileWall(rear, rearBounds, rearBounds.min.x, rearBounds.max.x, alongX: true);
            var side = Child(yard, "Concrete side wall");
            var sideBounds = Box(side);
            // End the side modules at the near face of the rear run to avoid a doubled corner.
            TileWall(side, sideBounds, sideBounds.min.z, rearBounds.min.z, alongX: false);
        }

        private void TileWall(Transform block, Bounds volume, float start, float end, bool alongX)
        {
            var finish = block.GetComponent<MeshRenderer>().sharedMaterial;
            var count = Mathf.CeilToInt((end - start) / 2f);
            for (var index = 0; index < count; index++)
            {
                var low = start + 2f * index;
                var high = Mathf.Min(low + 2f, end);
                var target = Slice(volume, alongX ? 0 : 2, low, high);
                var panel = Model(yard, "Wall_Straight_2m", $"{block.name} panel {index + 1}", alongX ? 0f : 90f);
                Fit(panel, target);
                if (!verify)
                {
                    var renderer = Renderers(panel).Single();
                    Record(renderer);
                    renderer.sharedMaterial = finish;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
                Require(Renderers(panel).Single().sharedMaterial == finish, $"Wrong concrete finish: {panel.name}.");
            }
            Hide(block.GetComponent<MeshRenderer>());
        }

        private void InstallContainer()
        {
            var originals = container.GetComponentsInChildren<MeshRenderer>()
                .Where(r => PrefabUtility.GetNearestPrefabInstanceRoot(r) == null)
                .ToArray();
            var model = Model(container, "RollOffContainer", "RollOffContainer", 180);
            var floor = Box(Child(container, "Floor"));
            var access = Box(Child(container, "Access rim"));
            var back = Box(Child(container, "Back wall"));
            Fit(Part(model, "Container_Floor_Pan"), floor);
            Fit(Part(model, "Container_Wall_Left"), Box(Child(container, "Left wall")));
            Fit(Part(model, "Container_Wall_Right"), Box(Child(container, "Right wall")));
            Fit(Part(model, "Container_Wall_Far"), back);
            Fit(Part(model, "Container_Wall_Entry"), access);
            Fit(Part(model, "Container_Rim_Entry"), RenderBounds(Child(container, "Front lip")));
            Fit(Part(model, "Container_Rim_Far"), Slice(back, 1, back.max.y - 0.018f, back.max.y + 0.072f));
            var lips = originals.Where(r => r.name == "Side lip").OrderBy(r => r.transform.position.x).ToArray();
            Require(lips.Length == 2, "Two side lips required.");
            Fit(Part(model, "Container_Rim_Left"), lips[0].bounds);
            Fit(Part(model, "Container_Rim_Right"), lips[1].bounds);
            Fit(Part(model, "Step_Outer"), RenderBounds(Child(container, "Exterior step")));
            Fit(Part(model, "Step_Inner"), RenderBounds(Child(container, "Interior step")));

            MoveAssembly(model, "Drain_", new Vector3(-1.55f, floor.max.y, 0.77f), alignBottom: true);
            MoveAssembly(model, "Exit_Sign_", new Vector3(0, 1.02f, access.max.z + 0.026f), alignBottom: false);
            var plate = Part(model, "Exit_Sign_Plate");
            var arrow = Part(model, "Exit_Sign_Arrowhead");
            Require(arrow.GetComponent<MeshRenderer>().bounds.center.z < plate.GetComponent<MeshRenderer>().bounds.center.z,
                "Exit arrow must point towards the yard.");

            ApplyContainerFinishes(model, write: !verify);


            var markings = new[] { "Access marking", "Access stripe outside", "Access stripe inside" };
            foreach (var renderer in originals.Where(r => !markings.Contains(r.name)))
                Hide(renderer);
        }

        private void ApplyContainerFinishes(Transform model, bool write)
        {
            var wall = Child(container, "Access rim").GetComponent<MeshRenderer>().sharedMaterial;
            var metal = Child(container, "Floor").GetComponent<MeshRenderer>().sharedMaterial;
            var concrete = Child(yard, "Concrete rear wall").GetComponent<MeshRenderer>().sharedMaterial;
            foreach (var renderer in Renderers(model))
            {
                var name = renderer.name;
                Material expected = null;
                if (name.StartsWith("Container_Wall_"))
                    expected = wall;
                else if (name.StartsWith("Step_"))
                    expected = concrete;
                else if (name.StartsWith("Container_") || name.StartsWith("Drain_") || name.StartsWith("Exit_Sign_Arrow"))
                    expected = metal;

                if (expected == null)
                    continue;
                if (write)
                {
                    Record(renderer);
                    renderer.sharedMaterial = expected;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
                Require(renderer.sharedMaterial == expected, $"Unexpected finish: {renderer.name}.");
            }
        }


        private void InstallScrap()
        {
            ReplaceBox(scrap, "Boards on left", "YardBoardOffcuts");
            ReplaceBox(scrap, "Folded sheet", "YardSheetMetal");
            ReplaceBox(scrap, "Pallet under lamp", "YardPallet");

            var finds = Root(scene, "Search Items").GetComponentsInChildren<SearchItem>(true);
            foreach (var (id, asset, yaw) in new[] { ("crate-a", "YardWoodenCrate", 180f), ("cabinet-a", "YardMetalCabinet", 180f) })
            {
                var item = finds.Single(x => x.Id == id);
                var root = item.transform;
                var box = root.GetComponent<BoxCollider>();
                Require(box != null && root.GetComponent<Rigidbody>() != null, $"Missing physics: {id}.");
                var model = Model(root, asset, asset, yaw);
                var target = new Bounds(Quaternion.Inverse(root.rotation) * root.TransformPoint(box.center), box.size);
                Fit(model, target, root.rotation);
                if (id == "cabinet-a")
                {
                    var actual = Part(model, "YardMetalCabinet_Door_-1");
                    var doorCenter = root.InverseTransformPoint(actual.GetComponent<MeshRenderer>().bounds.center);
                    Require(doorCenter.z < 0, "Cabinet doors must face the original front.");
                }
                foreach (var renderer in Renderers(root).Where(r => !r.transform.IsChildOf(model)))
                    Hide(renderer);
            }
        }

        private void ReplaceBox(Transform parent, string name, string asset)
        {
            var block = Child(parent, name);
            var box = block.GetComponent<BoxCollider>();
            var target = new Bounds(Quaternion.Inverse(block.rotation) * block.TransformPoint(box.center),
                Vector3.Scale(box.size, block.lossyScale));
            var model = Model(parent, asset, asset, block.eulerAngles.y);
            if (!verify)
            {
                Record(model);
                model.rotation = block.rotation;
                PrefabUtility.RecordPrefabInstancePropertyModifications(model);
            }
            Fit(model, target, block.rotation);
            Hide(block.GetComponent<MeshRenderer>());
        }

        private void InstallWorkshop()
        {
            var model = Model(yard, "WorkshopFacade", "WorkshopFacade", -90);
            var wall = Child(yard, "Workshop wall");
            var shutter = Child(yard, "Service shutter");
            var wallVolume = Box(wall);
            var shutterVolume = RenderBounds(shutter);
            var sillTop = shutterVolume.min.y;
            var headerBottom = shutterVolume.max.y;
            var threshold = Slice(wallVolume, 1, wallVolume.min.y, sillTop);
            var header = Slice(wallVolume, 1, headerBottom, wallVolume.max.y);
            Fit(Part(model, "Facade_Base_Course"), Slice(threshold, 2, shutterVolume.min.z, shutterVolume.max.z));
            Fit(Part(model, "Facade_Lintel"), Slice(header, 2, shutterVolume.min.z, shutterVolume.max.z));
            var positivePier = Slice(wallVolume, 2, shutterVolume.max.z, wallVolume.max.z);
            var negativePier = Slice(wallVolume, 2, wallVolume.min.z, shutterVolume.min.z);
            FitAssembly(new[] { "Facade_Pier_Left", "Facade_Seam", "Facade_Seam.001" }.Select(n => Part(model, n)),
                positivePier);
            FitAssembly(new[] { "Facade_Pier_Right", "Facade_Seam.002", "Facade_Seam.003" }.Select(n => Part(model, n)),
                negativePier);
            var shutterTarget = Slice(shutterVolume, 0, 4.65f, wallVolume.min.x + 0.02f);
            FitAssembly(Renderers(model).Where(r => r.name.StartsWith("Shutter_")).Select(r => r.transform), shutterTarget);

            var pier = Child(yard, "Gate pier");
            var crossbar = Child(yard, "Gate crossbar");
            var left = Box(pier);
            var beam = Box(crossbar);
            // Put the second support under the existing beam at the far edge of the opening.
            var right = new Bounds(new Vector3(beam.max.x - left.size.x / 2f, left.center.y, left.center.z), left.size);
            var gateLeft = Part(model, "Vehicle_Gate_Post_Left");
            var gateRight = Part(model, "Vehicle_Gate_Post_Right");
            var gateBeam = Part(model, "Vehicle_Gate_Crossbar");
            foreach (var gatePart in new[] { gateLeft, gateRight, gateBeam })
                FaceGate(gatePart);
            Fit(gateLeft, left);
            Fit(gateRight, right);
            Fit(gateBeam, beam);

            for (var index = 0; index < 2; index++)
            {
                var hinge = Part(model, index == 0 ? "Gate_Hinge_Plate" : "Gate_Hinge_Plate.001");
                FaceGate(hinge);
                var center = new Vector3(left.center.x, index == 0 ? .42f : 1.86f, left.min.z - .008f);
                Fit(hinge, new Bounds(center, new Vector3(.26f, .12f, .018f)));
            }

            var support = gateRight.GetComponent<BoxCollider>();
            Require(verify == (support != null), "Unexpected right gate collider state.");
            if (!verify)
            {
                support = recordUndo ? Undo.AddComponent<BoxCollider>(gateRight.gameObject) : gateRight.gameObject.AddComponent<BoxCollider>();
                var meshBounds = gateRight.GetComponent<MeshFilter>().sharedMesh.bounds;
                support.center = meshBounds.center;
                support.size = meshBounds.size;
            }
            Match(Box(gateRight), right, "Right gate support");

            foreach (var name in new[] { "Workshop wall", "Service shutter", "Shutter rib", "Gate pier", "Gate crossbar" })
                foreach (var original in yard.Cast<Transform>().Where(t => t.name == name))
                    Hide(original.GetComponent<MeshRenderer>());

            var stack = Child(yard, "Stack at gate");
            var stackVolume = Box(stack);
            const int palletCount = 8;
            var height = stackVolume.size.y / palletCount;
            for (var index = 0; index < palletCount; index++)
            {
                var low = stackVolume.min.y + index * height;
                var pallet = Model(yard, "YardPallet", $"Gate pallet {index + 1}", 90f);
                Fit(pallet, Slice(stackVolume, 1, low, low + height));
            }
            Hide(stack.GetComponent<MeshRenderer>());
        }

        private void FaceGate(Transform part)
        {
            if (verify)
                return;
            Record(part);
            part.rotation = Quaternion.AngleAxis(90, Vector3.up) * part.rotation;
        }

        private void CheckRoute()
        {
            var markers = Root(scene, "Interaction Points");
            var outside = Child(markers, "Climb from yard").position;
            var inside = Child(markers, "Climb from container").position;
            var exit = Child(markers, "Yard Exit").position;
            var access = Box(Child(container, "Access rim"));
            var floor = Box(Child(container, "Floor"));
            var yardFloor = Box(Child(yard, "Asphalt"));
            Require(outside.z < access.min.z && inside.z > access.max.z && exit.z < access.min.z,
                "Climb or exit marker is on the wrong side of the rim.");
            Require(inside.x > floor.min.x && inside.x < floor.max.x && inside.z < floor.max.z &&
                inside.y >= floor.max.y && inside.y - floor.max.y < .03f &&
                Mathf.Abs(outside.y - yardFloor.max.y) < .02f,
                "Missing climb landing support.");
            Require(Root(scene, "Search Scope").GetComponents<Component>().All(c => c != null), "Missing Search Scope script.");
            var colliderCount = scene.GetRootGameObjects().Sum(root => root.GetComponentsInChildren<Collider>(true).Length);
            Checks.Add($"  {colliderCount} colliders; climb Y {outside.y:F3}/{inside.y:F3}, landing surface Y {floor.max.y:F3}.");
            if (!workshop)
                return;
            var entry = Child(yard, "Workshop Gate Entry").position;
            var left = Box(Child(yard, "Gate pier"));
            var right = Box(Part(Child(yard, "WorkshopFacade"), "Vehicle_Gate_Post_Right"));
            var beam = Box(Child(yard, "Gate crossbar"));
            Require(exit.z < entry.z && entry.z < beam.min.z && Mathf.Abs(entry.x - exit.x) < Tolerance &&
                entry.x - left.max.x > .8f && right.min.x - entry.x > .8f && beam.min.y - entry.y > 2f,
                "Workshop gate clearance is too small.");
            Checks.Add($"  Gate aperture {right.min.x - left.max.x:F3} x {beam.min.y - yardFloor.max.y:F3} m; entry and exit on its centerline.");
        }

        private Transform Model(Transform parent, string asset, string name, float yaw)
        {
            var existing = parent.Find(name);
            Require(verify == (existing != null), $"Unexpected model state: {parent.name}/{name}.");
            if (!verify)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(assets[asset], parent);
                Require(model != null && model.scene == scene, $"Could not place {name} in {scene.path}.");
                model.name = name;
                model.transform.localRotation = Quaternion.Euler(0, yaw, 0) * model.transform.localRotation;
                if (recordUndo)
                    Undo.RegisterCreatedObjectUndo(model, UndoLabel);
                PrefabUtility.RecordPrefabInstancePropertyModifications(model);
                PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
                existing = model.transform;
            }
            Require(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(existing) == AssetDatabase.GetAssetPath(assets[asset]),
                $"Model connection lost: {name}.");
            Require(existing.GetComponentsInChildren<Collider>(true).Length == (verify && asset == "WorkshopFacade" ? 1 : 0), $"Unexpected model collider: {name}.");
            var renderers = Renderers(existing);
            Require(renderers.Length == MeshCounts[asset], $"Missing parts: {name}.");
            installed.AddRange(renderers);
            instances++;
            return existing;
        }

        private void Fit(Transform part, Bounds target, Quaternion? orientation = null) =>
            FitAssembly(new[] { part }, target, orientation);

        private void FitAssembly(IEnumerable<Transform> parts, Bounds target, Quaternion? orientation = null)
        {
            var group = parts.ToArray();
            var frame = orientation ?? Quaternion.identity;
            var before = InFrame(group, frame);
            if (!verify)
            {
                var scale = Divide(target.size, before.size);
                var inverse = Quaternion.Inverse(frame);
                foreach (var part in group)
                {
                    Record(part);
                    var axes = inverse * part.rotation;
                    var sizeScale = new Vector3(
                        Vector3.Scale(axes * Vector3.right, scale).magnitude,
                        Vector3.Scale(axes * Vector3.up, scale).magnitude,
                        Vector3.Scale(axes * Vector3.forward, scale).magnitude);
                    part.localScale = Vector3.Scale(part.localScale, sizeScale);
                    part.position = frame * (target.center + Vector3.Scale(inverse * part.position - before.center, scale));
                    PrefabUtility.RecordPrefabInstancePropertyModifications(part);
                }
            }
            Match(InFrame(group, frame), target, group[0].name);
        }

        private void MoveAssembly(Transform model, string prefix, Vector3 target, bool alignBottom)
        {
            var group = Renderers(model).Where(r => r.name.StartsWith(prefix)).Select(r => r.transform).ToArray();
            Vector3 Anchor()
            {
                var bounds = InFrame(group, Quaternion.identity);
                return new Vector3(bounds.center.x, alignBottom ? bounds.min.y : bounds.center.y, bounds.center.z);
            }
            if (!verify)
            {
                var offset = target - Anchor();
                foreach (var part in group)
                {
                    Record(part);
                    part.position += offset;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(part);
                }
            }
            Require((Anchor() - target).magnitude < Tolerance, $"Wrong position: {prefix} in {scene.path}.");
        }

        private void Hide(MeshRenderer renderer)
        {
            Require(renderer != null && (!verify || !renderer.enabled), $"Unexpected block-out state: {renderer?.name}.");
            if (!verify && renderer.enabled)
            {
                Record(renderer);
                renderer.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            hidden++;
        }

        private void Record(Object target)
        {
            if (recordUndo)
                Undo.RecordObject(target, UndoLabel);
        }
    }

    private static string ProtectedState(Scene scene) => string.Join("\n", scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<Component>(true))
        .Where(c => (c is Transform || c is Collider || c is Rigidbody || c is MonoBehaviour) &&
            PrefabUtility.GetNearestPrefabInstanceRoot(c) == null)
        .Select(c => c is Transform t
            ? $"{t.GetEntityId()}:{t.localPosition:F6}:{t.localRotation:F6}:{t.localScale:F6}:{t.parent?.GetEntityId()}:{t.GetSiblingIndex()}"
            : $"{c.GetEntityId()}:{EditorJsonUtility.ToJson(c)}"));

    private static GameObject Load(string name)
    {
        var folder = name == "Wall_Straight_2m" ? "ConcreteWallKit" : name;
        var path = $"{Models}/{folder}/Export/{name}.fbx";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Require(model != null && !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path)), $"Missing imported FBX: {path}.");
        var renderers = Renderers(model.transform);
        Require(renderers.Length == MeshCounts[name], $"Unexpected mesh count in {path}.");
        foreach (var renderer in renderers)
            CheckRenderer(renderer);
        return model;
    }

    private static void CheckRenderer(MeshRenderer renderer)
    {
        var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
        Require(renderer.enabled && mesh != null && mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0) &&
            renderer.sharedMaterials.Length == mesh.subMeshCount &&
            renderer.sharedMaterials.All(m => m != null && m.shader != null &&
                m.shader.name == "Universal Render Pipeline/Lit" && m.shader.isSupported),
            $"Missing mesh, UV or supported URP material: {renderer.name}.");
    }

    private static MeshRenderer[] Renderers(Transform root) => root.GetComponentsInChildren<MeshRenderer>(true);

    private static Bounds InFrame(IEnumerable<Transform> parts, Quaternion frame)
    {
        var inverse = Quaternion.Inverse(frame);
        var points = parts.SelectMany(Renderers).SelectMany(renderer =>
        {
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh.bounds;
            return Enumerable.Range(0, 8).Select(corner => inverse * renderer.transform.TransformPoint(new Vector3(
                (corner & 1) == 0 ? mesh.min.x : mesh.max.x,
                (corner & 2) == 0 ? mesh.min.y : mesh.max.y,
                (corner & 4) == 0 ? mesh.min.z : mesh.max.z)));
        });
        using var e = points.GetEnumerator();
        Require(e.MoveNext(), "Cannot measure empty mesh group.");
        var bounds = new Bounds(e.Current, Vector3.zero);
        while (e.MoveNext())
            bounds.Encapsulate(e.Current);
        return bounds;
    }

    private static Bounds RenderBounds(Transform t) => t.GetComponent<MeshRenderer>().bounds;

    private static Bounds Box(Transform t)
    {
        var box = t.GetComponent<BoxCollider>();
        Require(box != null && box.enabled && !box.isTrigger && box.gameObject.activeInHierarchy, $"Missing solid BoxCollider: {t.name}.");
        return box.bounds;
    }

    private static Bounds Slice(Bounds bounds, int axis, float low, float high)
    {
        var min = bounds.min;
        var max = bounds.max;
        min[axis] = low;
        max[axis] = high;
        bounds.SetMinMax(min, max);
        return bounds;
    }

    private static void Match(Bounds actual, Bounds target, string label) =>
        Require((actual.min - target.min).magnitude < Tolerance && (actual.max - target.max).magnitude < Tolerance,
            $"{label}: actual {actual.ToString("F4")}, expected {target.ToString("F4")}.");

    private static Vector3 Divide(Vector3 a, Vector3 b) => new(a.x / b.x, a.y / b.y, a.z / b.z);
    private static Transform Root(Scene scene, string name) => scene.GetRootGameObjects().Single(r => r.name == name).transform;
    private static Transform Part(Transform model, string name) => Renderers(model).Single(r => r.name == name).transform;

    private static Transform Child(Transform parent, string name)
    {
        var child = parent.Find(name);
        Require(child != null, $"Missing {parent.name}/{name}.");
        return child;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
