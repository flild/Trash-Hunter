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
        public const int ProfileVersion = 41;
        public const int SurvivalVersion = 44;
        public const int FoodRiskVersion = 45;
        public const int GeneratorVersion = FoodRiskVersion;
        private static readonly string[] StarterGoods =
        {
            "radio-b", "plug-a", "plug-b", "fuse-a", "fuse-b", "dial-a", "dial-b", "bell-a", "bell-b", "tin-b"
        };
        private const float Gap = .012f;
        private readonly Dictionary<string, SearchItem> views;
        private readonly Dictionary<string, Vector3> sizes;
        private readonly Scene scene;
        private readonly float floorHeight;
        private readonly Bounds floorBounds;
        private readonly Collider[] hits = new Collider[32];
        private readonly List<Bounds> occupied = new();
        private readonly Dictionary<string, WorldItem> placed = new();
        private readonly WorldItem cabinet;
        internal int Attempts { get; private set; }

        public SearchPile(SearchItem[] items, BoxCollider floor)
        {
            views = items.ToDictionary(item => item.Id);
            sizes = items.ToDictionary(item => item.Id, item => item.GetComponent<BoxCollider>().size);
            cabinet = views["cabinet-a"].LayoutPose(0);
            scene = floor.gameObject.scene;
            floorHeight = floor.bounds.max.y;
            floorBounds = floor.bounds;
        }

        internal WorldItem[] Generate(RunSnapshot run, PileRules rules, string questFind, string evidence,
            int forcedClass = -1)
        {
            if (run.starterYard) return Survival.AssignFoodRisks(run, GenerateStarter(run));
            var stage = rules.Resolve(run);
            var random = new Random(run.pileSeed);
            if (run.pileSeed < 0) random.Next();
            var grade = PileRules.Roll(random, stage.chances);
            run.pileStage = stage.id;
            run.hasParcel = stage.settings.parcel;
            run.pileClass = forcedClass < 0 ? grade : forcedClass;
            var goods = PileSelection.Draw(rules, stage, run.pileClass, views.Values, random,
                run.pileGeneratorVersion);
            run.goodsCount = goods.Count;

            for (Attempts = 1; Attempts <= 4; Attempts++)
            {
                occupied.Clear();
                placed.Clear();
                if (TryPlace(goods, run.hasParcel, questFind, evidence, random,
                    run.pileGeneratorVersion >= SurvivalVersion ? Survival.Draw(run).ToArray() : System.Array.Empty<string>()))
                    return Survival.AssignFoodRisks(run, placed.Values.ToArray());
            }
            throw new InvalidDataException($"Не удалось безопасно разместить навал {stage.id}.");
        }

        private WorldItem[] GenerateStarter(RunSnapshot run)
        {
            var random = new Random(run.pileSeed);
            var pool = StarterGoods.OrderBy(id => id, System.StringComparer.Ordinal).Where(id => id != "radio-b")
                .OrderBy(_ => random.Next()).ToList();
            if (!run.hasSold) pool.Insert(0, "radio-b");
            run.pileStage = "starter";
            run.hasParcel = false;
            run.pileClass = 0;
            run.goodsCount = 4;
            occupied.Clear();
            placed.Clear();
            Attempts = 1;

            // Keep the landing clear and place the teaching radio at the front of the pile.
            var positions = new List<Vector3>();
            for (float z = floorBounds.min.z + .85f; z < floorBounds.max.z - .28f; z += .2f)
                for (float x = floorBounds.min.x + .28f; x < floorBounds.max.x - .28f; x += .2f)
                    if (Mathf.Abs(x) > .5f || z > 1.4f)
                        positions.Add(new Vector3(x, floorHeight + 1.35f, z));

            foreach (var id in pool.Take(run.goodsCount).Concat(run.pileGeneratorVersion >= SurvivalVersion
                         ? Survival.Draw(run) : System.Array.Empty<string>()))
            {
                var item = new WorldItem { key = id, rotation = Quaternion.identity, brandId = views[id].Entry.DefaultBrandId };
                var size = Size(id);
                var ordered = id == "radio-b" ? positions.OrderBy(p => p.z).ThenBy(p => Mathf.Abs(p.x - .8f)) :
                    positions.OrderBy(_ => random.Next());
                foreach (var point in ordered)
                {
                    var hit = Physics.RaycastAll(point, Vector3.down, 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        .Where(h => h.collider.gameObject.scene == scene && h.collider.attachedRigidbody == null)
                        .OrderBy(h => h.distance).FirstOrDefault();
                    if (hit.collider == null || hit.normal.y < .8f || hit.point.y > floorHeight + .5f) continue;
                    item.position = hit.point + Vector3.up * (size.y * .5f + Gap);
                    if (Add(item)) break;
                }
                if (!placed.ContainsKey(id)) throw new InvalidDataException($"Не удалось разместить {id} в стартовом контейнере.");
            }
            return placed.Values.ToArray();
        }

        private bool TryPlace(List<WorldItem> goods, bool large, string quest, string evidence, Random random, string[] supplies)
        {
            var fallback = Attempts == 4;
            float Offset() => fallback ? 0 : ((float)random.NextDouble() - .5f) * .10f;
            var crateX = .08f + Offset();
            var crateZ = 3.82f + Offset();
            const float pallet = .13f;
            var side = PileSupport.Side(large);
            var sideHeight = PileSupport.SideHeight(large);
            // Leave a landing at the rim, the left aisle, and clear vertical spill volumes.
            if (!Add(cabinet) ||
                !At("crate-a", crateX, crateZ, pallet) ||
                !At("sack-a", -.23f + Offset(), 1.99f + Offset(), 0) ||
                large && !At("parcel-a", .46f + Offset(), 2.03f + Offset(), 0) ||
                quest != null && !At(quest, 1.31f + Offset(), 2.09f + Offset(), .02f) ||
                evidence != null && !Add(views[evidence].LayoutPose(0)))
                return false;

            var front = PileSupport.Front;
            var top = new Rect(crateX - .395f, crateZ - .26f, .79f, .52f);
            var crateTop = pallet + Size("crate-a").y + Gap + .002f;
            // Keep two small items visible even with an active objective.
            var higher = Size(goods[0].key).y >= Size(goods[1].key).y ? 0 : 1;
            if (!PlaceOn(goods[higher], top, crateTop) || !PlaceOn(goods[1-higher], front, PileSupport.FrontHeight))
                return false;

            foreach (var item in goods.Skip(2).OrderByDescending(g => Size(g.key).x * Size(g.key).z))
            {
                if (!string.IsNullOrEmpty(item.package))
                {
                    var nested = item;
                    nested.position = placed[item.package].position;
                    nested.rotation = Quaternion.identity;
                    placed.Add(item.key, nested);
                    continue;
                }
                // Full-size appliances occupy the single large slot on the side stack.
                // Keep it upright with the front facing the central aisle.
                if (item.key is "fridge-a" or "oven-a" or "washer-a" or "generator-a" or "vintage-crt-a")
                {
                    var appliance = item;
                    appliance.rotation = Quaternion.Euler(0, -90, 0);
                    appliance.position = new Vector3(side.center.x, floorHeight + sideHeight + Size(item.key).y * .5f + Gap,
                        side.yMin + Size(item.key).x * .5f + Gap);
                    if (!Add(appliance)) return false;
                    continue;
                }
                if (PlaceOn(item, side, sideHeight) || PlaceOn(item, front, PileSupport.FrontHeight) ||
                    PlaceOn(item, top, crateTop)) continue;
                return false;
            }
            foreach (var id in supplies)
            {
                var item = new WorldItem { key = id };
                if (!PlaceOn(item, top, crateTop) && !PlaceOn(item, front, PileSupport.FrontHeight) &&
                    !PlaceOn(item, side, sideHeight)) return false;
            }
            return true;

            bool At(string key, float x, float z, float height) => Add(new WorldItem
            {
                key = key, position = new Vector3(x, floorHeight + height + Size(key).y * .5f + Gap, z),
                rotation = Quaternion.identity
            });

            bool PlaceOn(WorldItem item, Rect area, float height)
            {
                var size = Size(item.key);
                // Lay thin upright tools on their broad face.
                var baseRotation = size.z < .09f && size.y > size.z * 2 ?
                    Quaternion.Euler(90, 0, 0) : Quaternion.identity;
                for (int round = 0; round < 2; round++)
                {
                    var yaw = fallback ? round * 90 : random.Next(4) * 90 + random.Next(-14, 15);
                    item.rotation = Quaternion.Euler(0, yaw, 0) * baseRotation;
                    var half = Extents(size, item.rotation);
                    var x0 = area.xMin + half.x + Gap;
                    var z0 = area.yMin + half.z + Gap;
                    var dx = area.xMax - half.x - Gap - x0;
                    var dz = area.yMax - half.z - Gap - z0;
                    if (dx < 0 || dz < 0) continue;
                    int nx = Mathf.CeilToInt(dx / .04f) + 1, nz = Mathf.CeilToInt(dz / .04f) + 1;
                    var start = fallback ? 0 : random.Next(nx * nz);
                    for (int step = 0; step < nx * nz; step++)
                    {
                        int n = (start + step) % (nx * nz);
                        item.position = new Vector3(x0 + dx * (n % nx) / Mathf.Max(1, nx - 1),
                            floorHeight + height + half.y + Gap, z0 + dz * (n / nx) / Mathf.Max(1, nz - 1));
                        if (Add(item)) return true;
                    }
                }
                return false;
            }
        }

        private Vector3 Size(string key) => sizes[key];

        private bool Add(WorldItem item)
        {
            var size = Size(item.key);
            var bounds = new Bounds(item.position, Extents(size, item.rotation) * 2 + Vector3.one * Gap);
            foreach (var other in occupied)
                if (bounds.Intersects(other)) return false;
            var count = Physics.OverlapBoxNonAlloc(item.position, size * .5f, hits, item.rotation,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return false;
            for (var i = 0; i < count; i++)
                if (hits[i].gameObject.scene == scene && hits[i].attachedRigidbody == null)
                    return false;
            item.brandId ??= views[item.key].Entry.DefaultBrandId;
            placed.Add(item.key, item);
            occupied.Add(bounds);
            return true;
        }

        private static Vector3 Extents(Vector3 size, Quaternion rotation)
        {
            static Vector3 Abs(Vector3 v) => new(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
            return .5f * (Abs(rotation * (Vector3.right * size.x)) + Abs(rotation * (Vector3.up * size.y)) +
                Abs(rotation * (Vector3.forward * size.z)));
        }
    }
}
