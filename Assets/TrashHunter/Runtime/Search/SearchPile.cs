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
        public const int CompactStarterVersion = 47;
        public const int StoneIdolVersion = 48;
        public const int CacheVersion = 49;
        public const int TicketVersion = 50;
        public const int MechanicalFindVersion = 51;
        public const int SeriesVersion = 52;
        public const int GeneratorVersion = SeriesVersion;
        private static readonly string[] StarterGoods =
        {
            "plug-a", "plug-b", "fuse-a", "fuse-b", "dial-a", "dial-b", "bell-a", "bell-b", "tin-b"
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
            var layout = GenerateLayout(run, rules, questFind, evidence, forcedClass);
            if (run.pileGeneratorVersion >= SeriesVersion)
                AssignSeries(layout, run.pileSeed);
            // At most one VHS per pile. Only bringing it home advances the sequence.
            var tape = System.Array.FindIndex(layout, item => item.key == HomeAppliance.Tape);
            if (tape >= 0)
                layout[tape].recording = run.nextTapeBirthday ? TapeRecording.Birthday : TapeRecording.RainYard;
            return layout;
        }

        internal static void AssignSeries(WorldItem[] layout, int seed)
        {
            // Keep the series draw independent of loot selection and placement retries.
            var random = new Random(seed ^ 0x51A7B3);
            for (var i = 0; i < layout.Length; i++)
                if (layout[i].key is "radio-a" or "radio-b" or "radio-c")
                    layout[i].rareSeries = random.Next(5) == 0;
        }

        private WorldItem[] GenerateLayout(RunSnapshot run, PileRules rules, string questFind, string evidence, int forcedClass)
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
            var stoneIdol = run.pileGeneratorVersion >= StoneIdolVersion && StoneIdol.MayAppear(run);
            var ticket = LotteryTicket.Draw(run);

            for (Attempts = 1; Attempts <= 4; Attempts++)
            {
                occupied.Clear();
                placed.Clear();
                if (TryPlace(goods, run.hasParcel, questFind, evidence, random, stoneIdol, ticket,
                    run.pileGeneratorVersion >= SurvivalVersion ? Survival.Draw(run).ToArray() : System.Array.Empty<string>()))
                {
                    var layout = Survival.AssignFoodRisks(run, placed.Values.ToArray());
                    ItemCache.Assign(run, layout);
                    return layout;
                }
            }
            throw new InvalidDataException($"Не удалось безопасно разместить навал {stage.id}.");
        }

        private WorldItem[] GenerateStarter(RunSnapshot run)
        {
            var random = new Random(run.pileSeed);
            run.pileStage = "starter";
            run.hasParcel = false;
            run.pileClass = 0;
            run.goodsCount = 4;
            var loose = StarterGoods.OrderBy(_ => random.Next()).Take(run.goodsCount - (run.hasSold ? 0 : 1)).ToArray();
            var inside = Survival.Draw(run);
            if (!run.hasSold) inside = inside.Prepend("radio-b");
            var manifest = inside.ToArray();

            for (Attempts = 1; Attempts <= 24; Attempts++)
            {
                occupied.Clear();
                placed.Clear();
                if (manifest.All(id => PlaceInStarterBin(id, random)) && PlaceBesideStarterBin(loose, random))
                    return placed.Values.ToArray();
            }
            throw new InvalidDataException("Не удалось разместить добычу в стартовом баке.");
        }

        private bool PlaceInStarterBin(string id, Random random)
        {
            var radius = floorBounds.extents;
            var center = floorBounds.center;
            var size = Size(id);
            var firstTurn = random.Next(4);
            var isRadio = id == "radio-b";
            var pose = isRadio ? Quaternion.Euler(0, 0, 90) : Quaternion.identity;
            for (var turn = 0; turn < 4; turn++)
            {
                var rotation = Quaternion.Euler(0, (firstTurn + turn) % 4 * 90, 0) * pose;
                var half = Extents(size, rotation);
                var step = .025f;
                var xSteps = Mathf.FloorToInt((radius.x - half.x - Gap) / step);
                var zSteps = Mathf.FloorToInt((radius.z - half.z - Gap) / step);
                if (xSteps < 0 || zSteps < 0) continue;
                var columns = 2 * xSteps + 1;
                var count = columns * (2 * zSteps + 1);
                var start = random.Next(count);
                for (var offset = 0; offset < count; offset++)
                {
                    var index = (start + offset) % count;
                    var x = (index % columns - xSteps) * step;
                    var z = (index / columns - zSteps) * step;
                    // Keep the high radio behind the supplies so both are visible from the approach.
                    if (isRadio ? z < .025f : z > -.05f) continue;
                    // Bound the farthest corner of the box by the elliptical support.
                    var ellipseX = (Mathf.Abs(x) + half.x + Gap) / radius.x;
                    var ellipseZ = (Mathf.Abs(z) + half.z + Gap) / radius.z;
                    if (ellipseX * ellipseX + ellipseZ * ellipseZ > 1) continue;
                    if (Add(new WorldItem { key = id, rotation = rotation,
                        position = new Vector3(center.x + x, floorHeight + half.y + Gap, center.z + z) }))
                        return true;
                }
            }
            return false;
        }

        private bool PlaceBesideStarterBin(string[] goods, Random random)
        {
            // Loose scrap sits to the side, leaving the approach to the opening clear.
            var center = floorBounds.center;
            var positions = new[] { new Vector2(.53f, -.34f), new Vector2(1.03f, -.34f),
                new Vector2(.53f, .14f), new Vector2(1.03f, .14f) }.OrderBy(_ => random.Next()).ToArray();
            for (var i = 0; i < goods.Length; i++)
            {
                var point = new Vector3(center.x + positions[i].x, floorHeight, center.z + positions[i].y);
                var support = Physics.RaycastAll(point, Vector3.down, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    .Where(hit => hit.collider.gameObject.scene == scene && hit.collider.attachedRigidbody == null)
                    .OrderBy(hit => hit.distance).FirstOrDefault();
                if (support.collider == null || support.normal.y < .8f ||
                    !Add(new WorldItem { key = goods[i], rotation = Quaternion.identity,
                        position = support.point + Vector3.up * (Size(goods[i]).y * .5f + Gap) }))
                    return false;
            }
            return true;
        }

        private bool TryPlace(List<WorldItem> goods, bool large, string quest, string evidence,
            Random random, bool stoneIdol, LotteryTicket ticket, string[] supplies)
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
            // Reserve a spot on the front stack before placing ordinary scrap there.
            if (stoneIdol && !Add(new WorldItem
            {
                key = StoneIdol.Id,
                position = new Vector3(.42f, floorHeight + PileSupport.FrontHeight + Size(StoneIdol.Id).y * .5f + Gap, 2.69f),
                rotation = Quaternion.Euler(0f, 175f, 0f)
            }))
                return false;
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
            if (ticket.condition == TicketCondition.None) return true;
            var card = new WorldItem { key = LotteryTicket.Id, ticket = ticket };
            return PlaceOn(card, front, PileSupport.FrontHeight) || PlaceOn(card, top, crateTop) ||
                PlaceOn(card, side, sideHeight);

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
