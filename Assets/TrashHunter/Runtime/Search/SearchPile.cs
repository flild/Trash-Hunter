using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = System.Random;

namespace TrashHunter
{
    internal sealed class SearchPile
    {
        public const int StoryGeneratorVersion = 3;
        public const int GeneratorVersion = 24;
        private const float GridStep = 0.10f;
        private const float FallbackGridStep = 0.04f;
        private const int FirstYardLayoutAttempts = 12;
        private const int StandardLayoutAttempts = 5;
        private const float Clearance = 0.02f;
        private const float SupportSearchHeight = 0.24f;

        private readonly Vector3 cabinetSize;
        private readonly (string Id, Vector3 Size) crate;
        private readonly WorldItem cabinetStart;
        private readonly (string Id, Vector3 Size, string[] Contents)[] packages;
        private readonly (string Id, Vector3 Size)[] looseFinds;
        private readonly Dictionary<string, (Vector3 Size, WorldItem Pose)> optionalFinds;
        private readonly HashSet<string> dirtCandidates;
        private readonly Scene scene;
        private readonly int layoutAttempts;
        private readonly Rect pileArea;
        private readonly float floorHeight;
        private readonly Collider[] hits = new Collider[32];
        private readonly RaycastHit[] supports = new RaycastHit[16];
        private readonly List<(Vector2 Point, float Score)> candidates = new();

        public SearchPile(SearchItem[] items, BoxCollider floorCollider, Vector3 entry, bool secondYard)
        {
            layoutAttempts = secondYard ? StandardLayoutAttempts : FirstYardLayoutAttempts;
            dirtCandidates = items.Where(item => item.CanGetDirty).Select(item => item.Id).ToHashSet();
            // Capture the authored dimensions and cabinet pose before the finds move.
            var cabinet = items.Single(item => item.Id == "cabinet-a");
            cabinetStart = cabinet.LayoutPose(0);
            cabinetSize = cabinet.GetComponent<BoxCollider>().size;
            packages = items.Where(item => item.IsPackage)
                .Select(item => (item.Id, item.GetComponent<BoxCollider>().size,
                    item.InitialContents.Select(content => content.Id).ToArray())).ToArray();
            var nested = packages.SelectMany(package => package.Contents).ToHashSet();
            var finds = items.Where(item => !item.LegacyLayoutOnly && item != cabinet && !item.IsPackage && !item.OptionalLayout &&
                    !(secondYard && item.FirstYardOnly) && !nested.Contains(item.Id))
                .Select(item => (item.Id, Size: item.GetComponent<BoxCollider>().size)).ToArray();
            optionalFinds = items.Where(item => item.OptionalLayout)
                .ToDictionary(item => item.Id, item => (item.GetComponent<BoxCollider>().size, item.LayoutPose(0)));
            crate = finds.Single(find => find.Id == "crate-a");
            looseFinds = finds.Where(find => find.Id != crate.Id).ToArray();
            scene = floorCollider.gameObject.scene;
            var floor = floorCollider.bounds;
            floorHeight = floor.max.y;
            // Leave the entry landing and an aisle on the left. The cabinet faces the entry
            // from the right, with free space above and in front of it for the first pull.
            pileArea = Rect.MinMaxRect(entry.x - 0.62f, entry.z + 0.55f, floor.max.x - 0.30f, floor.max.z - 0.55f);
        }

        public WorldItem[] Generate(int seed, int expedition, string questFind, string evidence)
        {
            var random = new Random(seed);
            // System.Random starts opposite signed seeds in the same state.
            if (seed < 0)
                random.Next();

            // Favor the first layout. A crowded roll can leave no legal spot for a late
            // find even on the finer grid, so retry using the same seeded sequence.
            string unplaced = null;
            for (var attempt = 0; attempt < layoutAttempts; attempt++)
            {
                var compact = attempt >= StandardLayoutAttempts;
                var layout = TryGenerate(random, expedition, questFind, evidence, compact, out unplaced);
                if (layout != null)
                    return layout;
            }
            throw new InvalidDataException($"Не удалось разместить предмет навала ({unplaced}).");
        }

        private WorldItem[] TryGenerate(Random random, int expedition, string questFind, string evidence,
            bool compact, out string unplaced)
        {
            var placed = new List<Placement>(looseFinds.Length + packages.Length + 2);
            var cabinetPose = cabinetStart;
            cabinetPose.position += new Vector3(Between(random, -0.08f, 0.08f), 0, Between(random, -0.07f, 0.07f));
            cabinetPose.rotation *= Quaternion.Euler(0, Between(random, -12, 12), 0);
            placed.Add(new Placement(cabinetPose, Footprint(cabinetPose.position,
                HorizontalExtents(cabinetSize * 0.5f, cabinetPose.rotation)), cabinetSize.y));

            var focus = new Vector2(pileArea.center.x + Between(random, -0.38f, 0.38f),
                pileArea.center.y + Between(random, -0.50f, 0.50f));
            unplaced = crate.Id;
            if (!TryPlaceOnFloor(unplaced, crate.Size, focus, random, placed, out var cratePlacement, compact))
                return null;
            placed.Add(cratePlacement);

            var contents = new List<WorldItem>();
            for (var i = 0; i < packages.Length; i++)
            {
                var package = packages[i];
                var approach = new Vector2(pileArea.xMin + 0.45f + i * 1.1f, pileArea.yMin + 0.45f);
                unplaced = package.Id;
                if (!TryPlaceOnFloor(unplaced, package.Size, approach, random, placed, out var placement, compact))
                    return null;
                placed.Add(placement);
                foreach (var id in package.Contents)
                {
                    var nested = placement.Pose;
                    nested.key = id;
                    nested.package = package.Id;
                    contents.Add(nested);
                }
            }

            if (evidence != null)
            {
                var (size, pose) = optionalFinds[evidence];
                placed.Add(new Placement(pose, Footprint(pose.position,
                    HorizontalExtents(size * 0.5f, pose.rotation)), size.y));
            }
            if (questFind != null)
            {
                unplaced = questFind;
                if (!TryPlaceOnFloor(unplaced, optionalFinds[questFind].Size, focus, random, placed, out var questPlacement, compact))
                    return null;
                placed.Add(questPlacement);
            }

            var top = cratePlacement.Area;
            // Use the inscribed rectangle of the slightly rotated crate for reliable support.
            top = Rect.MinMaxRect(top.xMin + 0.11f, top.yMin + 0.11f, top.xMax - 0.11f, top.yMax - 0.11f);
            var stacked = 0;
            var finds = looseFinds
                .OrderByDescending(find => Mathf.Max(find.Size.x, find.Size.z) * Between(random, 0.80f, 1.20f));

            foreach (var find in finds)
            {
                var rotation = Quaternion.Euler(0f, compact ? 90f * random.Next(4) : Between(random, -180f, 180f), 0f);
                if (stacked < 3 && (compact || random.Next(2) == 0) &&
                    TryPlace(find.Id, find.Size, rotation, top, cratePlacement.Top, top.center, random, placed, out var upper))
                {
                    placed.Add(upper);
                    stacked++;
                }
                else
                {
                    unplaced = find.Id;
                    if (!TryPlaceOnFloor(unplaced, find.Size, focus, random, placed, out var floorPlacement, compact))
                        return null;
                    placed.Add(floorPlacement);
                }
            }
            var world = placed.Select(placement => placement.Pose).Concat(contents).ToArray();
            // Consecutive trips alternate the two dirt grades for washable loot.
            var dirt = expedition % 2 == 0 ? DirtLevel.Light : DirtLevel.Heavy;
            for (var i = 0; i < world.Length; i++)
                if (dirtCandidates.Contains(world[i].key))
                    world[i].dirt = dirt;
            return world;
        }

        private bool TryPlaceOnFloor(string id, Vector3 size, Vector2 focus, Random random, List<Placement> placed,
            out Placement placement, bool compact)
        {
            // Reserve less floor space per find when a dense layout has exhausted the ordinary attempts.
            if (compact)
            {
                var squareRotation = Quaternion.Euler(0, 90f * random.Next(4), 0);
                return TryPlace(id, size, squareRotation, pileArea, null, focus, random, placed, out placement, FallbackGridStep) ||
                    TryPlace(id, size, squareRotation * Quaternion.Euler(0, 90, 0), pileArea, null, focus, random, placed,
                        out placement, FallbackGridStep);
            }

            var yaw = id == crate.Id ? Between(random, -10f, 10f) : Between(random, -180f, 180f);
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            var lengthwise = Quaternion.Euler(0, 90, 0);
            // Axis-aligned poses and finer samples fit gaps left by the earlier pieces.
            return TryPlace(id, size, rotation, pileArea, null, focus, random, placed, out placement) ||
                TryPlace(id, size, Quaternion.identity, pileArea, null, focus, random, placed, out placement) ||
                TryPlace(id, size, lengthwise, pileArea, null, focus, random, placed, out placement) ||
                TryPlace(id, size, Quaternion.identity, pileArea, null, focus, random, placed, out placement, FallbackGridStep) ||
                TryPlace(id, size, lengthwise, pileArea, null, focus, random, placed, out placement, FallbackGridStep);
        }

        private bool TryPlace(string id, Vector3 size, Quaternion rotation, Rect area, float? surface,
            Vector2 focus, Random random, List<Placement> placed, out Placement best, float gridStep = GridStep)
        {
            best = default;
            var halfSize = size * 0.5f;
            var extents = HorizontalExtents(halfSize, rotation);

            // A different grid origin and target per find break up rows and concentrate the heap.
            var offset = new Vector2(Between(random, 0, gridStep), Between(random, 0, gridStep));
            var target = focus + new Vector2(Between(random, -0.75f, 0.75f), Between(random, -0.65f, 0.65f));

            candidates.Clear();
            for (var x = area.xMin + extents.x + offset.x; x + extents.x <= area.xMax; x += gridStep)
            {
                for (var z = area.yMin + extents.y + offset.y; z + extents.y <= area.yMax; z += gridStep)
                {
                    var point = new Vector2(x, z);
                    candidates.Add((point, (point - target).sqrMagnitude));
                }
            }

            // The old grid traversal preferred the first point at equal distance.
            // Visiting the same candidates nearest first keeps that layout and avoids
            // physics queries on candidates farther away than the first valid point.
            candidates.Sort(static (left, right) =>
            {
                var comparison = left.Score.CompareTo(right.Score);
                if (comparison != 0)
                    return comparison;
                comparison = left.Point.x.CompareTo(right.Point.x);
                return comparison != 0 ? comparison : left.Point.y.CompareTo(right.Point.y);
            });

            foreach (var (point, _) in candidates)
            {
                var bottom = (surface ?? FindSurface(point.x, point.y)) + Clearance;
                var position = new Vector3(point.x, bottom + halfSize.y, point.y);
                var footprint = Footprint(position, extents + Vector2.one * Clearance);
                if (OverlapsFind(footprint, bottom, position.y + halfSize.y, placed) ||
                    HitsScenery(position, halfSize, rotation))
                    continue;

                best = new Placement(new WorldItem { key = id, position = position, rotation = rotation },
                    Footprint(position, extents), size.y);
                return true;
            }
            return false;
        }

        private float FindSurface(float x, float z)
        {
            // During departure, the home scene is still loaded while the pile is prepared.
            var start = new Vector3(x, floorHeight + SupportSearchHeight, z);
            var count = Physics.RaycastNonAlloc(start, Vector3.down, supports, SupportSearchHeight,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var surface = floorHeight;
            for (var i = 0; i < count; i++)
            {
                var hit = supports[i];
                if (hit.collider.gameObject.scene == scene && hit.rigidbody == null && hit.normal.y > 0.99f)
                    surface = Mathf.Max(surface, hit.point.y);
            }
            return surface;
        }

        private static bool OverlapsFind(Rect footprint, float bottom, float top, List<Placement> placed)
        {
            foreach (var other in placed)
                if (bottom < other.Top && top > other.Bottom && footprint.Overlaps(other.Area))
                    return true;
            return false;
        }

        private bool HitsScenery(Vector3 position, Vector3 halfSize, Quaternion rotation)
        {
            var count = Physics.OverlapBoxNonAlloc(position, halfSize, hits, rotation,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
                if (hits[i].gameObject.scene == scene && hits[i].attachedRigidbody == null)
                    return true;
            return count == hits.Length;
        }

        private static Vector2 HorizontalExtents(Vector3 halfSize, Quaternion rotation)
        {
            var right = rotation * Vector3.right;
            var forward = rotation * Vector3.forward;
            return new Vector2(Mathf.Abs(right.x) * halfSize.x + Mathf.Abs(forward.x) * halfSize.z,
                Mathf.Abs(right.z) * halfSize.x + Mathf.Abs(forward.z) * halfSize.z);
        }

        private static Rect Footprint(Vector3 center, Vector2 extents) =>
            Rect.MinMaxRect(center.x - extents.x, center.z - extents.y, center.x + extents.x, center.z + extents.y);

        private static float Between(Random random, float min, float max) => min + (max - min) * (float)random.NextDouble();

        private readonly struct Placement
        {
            public readonly WorldItem Pose;
            public readonly Rect Area;
            public readonly float Bottom;
            public readonly float Top;

            public Placement(WorldItem pose, Rect area, float height)
            {
                Pose = pose;
                Area = area;
                Bottom = pose.position.y - height * 0.5f;
                Top = pose.position.y + height * 0.5f;
            }
        }
    }
}
