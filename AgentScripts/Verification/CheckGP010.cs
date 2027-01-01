using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CheckGP010
{
    const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type Runtime(string name) => typeof(GameState).Assembly.GetType("TrashHunter." + name, true);
    static object Call(object target, string name, params object[] args) =>
        (target as Type ?? target.GetType()).GetMethod(name, Members).Invoke(target is Type ? null : target, args);
    static object Get(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
    static void Set(object target, string name, object value) => target.GetType().GetField(name, Members).SetValue(target, value);
    static string Id(object item) => (string)Get(item, "key");
    static object Entry(object loot, string key) => loot.GetType().GetProperty("Item", Members).GetValue(loot,new object[]{key});
    static string Histogram(int[] counts) => string.Join("/",counts);

    public static string Inspect() => InspectYards(false);
    public static string InspectAllYards() => InspectYards(true);

    public static object InspectCrows()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run in Edit Mode.");
        var yard = Enum.Parse(Runtime("SearchYard"), "Workshop");
        bool Roll(int seed, object target, bool seen) => (bool)Call(typeof(CrowFlight), "Roll", seed, target, seen);
        var seeds = Enumerable.Range(1, 4096).Select(i => unchecked(i * 1597334677)).ToArray();
        var watching = seeds.Where(s => Roll(s, yard, true)).ToArray();
        if (watching.Length is < 165 or > 245 || !watching.SequenceEqual(seeds.Where(s => Roll(s, yard, true))) ||
            seeds.Any(s => Roll(s, yard, false)) || Enum.GetValues(yard.GetType()).Cast<object>()
                .Any(y => !y.Equals(yard) && watching.Any(s => Roll(s, y, true))))
            throw new Exception("Check gaze frequency, repeatability, observation and yard.");

        var scene = SceneManager.GetSceneByName("SecondYard");
        bool loaded = scene.isLoaded;
        if (loaded && scene.isDirty) throw new InvalidOperationException("SecondYard has unsaved changes.");
        if (!loaded) scene = EditorSceneManager.OpenScene("Assets/TrashHunter/Scenes/SecondYard.unity", OpenSceneMode.Additive);
        try
        {
            var session = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SearchSession>(true)).Single();
            var loot = Call(Runtime("LootCatalog"), "Load");
            var story = Call(Runtime("StoryCatalog"), "Load", loot);
            using var state = (GameState)Activator.CreateInstance(typeof(GameState), Members, null,
                new[] { loot, Call(Runtime("QuestCatalog"), "Load", loot), story }, null);
            typeof(GameState).GetProperty("IsItemTest", Members).SetValue(state, true);
            foreach (var item in (SearchItem[])Get(session, "items")) Call(item, "CacheLayout");
            var pile = Call(session, "PreparePile", loot);
            var fixture = JObject.Parse((string)JObject.Parse(File.ReadAllText("AgentScripts/Fixtures/gp070-departure.json"))["payload"]);
            fixture["story"] = 7;
            var results = new List<string>();
            foreach (var (seed, kind) in new[] { (6142, "None"), (6247, "Move"), (6315, "WorkshopClosed"), (6117, "PickedOver") })
            {
                fixture["runId"] = (seed - 6 * 1009).ToString("x8") + "f1be47fe8490f649f7dfaf77";
                string Generate(bool seen)
                {
                    fixture["stoneIdolSeen"] = seen;
                    var run = JsonUtility.FromJson(fixture.ToString(), Runtime("RunSnapshot"));
                    Set(state, "current", run);
                    if (!(bool)Call(state, "Validate", run) || Roll(seed, yard, seen) != seen)
                        throw new Exception($"Invalid fixture or gaze for {seed}.");
                    var trip = Call(state, "PrepareDeparture", 5, pile, Get(run, "player"), yard);
                    if (trip == null || !(bool)Call(state, "Validate", trip) || (int)Get(trip, "pileSeed") != seed ||
                        Get(trip, "pileEvent").ToString() != kind || (bool)Get(trip, "stoneIdolSeen") != seen ||
                        (int)Get(trip, "story") != 7 || !((Array)Get(trip, "world")).Cast<object>().Any(i => Id(i) == "batch-recorder"))
                        throw new Exception($"Invalid trip {seed}: {state.Error}");
                    Set(trip, "utcTicks", 0L);
                    Set(trip, "stoneIdolSeen", false);
                    return JsonUtility.ToJson(trip);
                }
                if (Generate(false) != Generate(true)) throw new Exception($"Different trips for seed {seed}.");
                results.Add($"{seed} {kind}");
            }
            return new { visits = seeds.Length, hits = watching.Length, results };
        }
        finally { if (!loaded) EditorSceneManager.CloseScene(scene, true); }
    }

    public static object InspectStairwell()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount != 1 ||
            SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Start from one clean scene in Edit Mode.");
        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/TrashHunter/Scenes/ResidentialYard.unity");
            var session = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SearchSession>(true)).Single();
            var lights = session.GetComponent<StairwellLights>();
            var panes = (MeshRenderer[])Get(lights, "panes");
            var loot = Call(Runtime("LootCatalog"), "Load");
            var story = Call(Runtime("StoryCatalog"), "Load", loot);
            using var state = (GameState)Activator.CreateInstance(typeof(GameState), Members, null,
                new[] { loot, Call(Runtime("QuestCatalog"), "Load", loot), story }, null);
            // Use the Editor's in-memory publish path. Never open a player's slot.
            typeof(GameState).GetProperty("IsItemTest", Members).SetValue(state, true);
            foreach (var item in (SearchItem[])Get(session, "items")) Call(item, "CacheLayout");
            var pile = Call(session, "PreparePile", loot);
            var fixture = JObject.Parse((string)JObject.Parse(File.ReadAllText("AgentScripts/Fixtures/gp070-departure.json"))["payload"]);
            fixture["expedition"] = 4;
            fixture["supplies"][0]["expedition"] = 4;
            fixture["hasResidentialAccess"] = true;
            var yard = Enum.Parse(Runtime("SearchYard"), "Residential");
            bool Roll(int seed, int trip, object target) => (bool)Call(typeof(StairwellLights), "Roll", seed, trip, target);
            var seeds = Enumerable.Range(1, 4096).Select(i => unchecked(i * 1597334677)).ToArray();
            var hits = seeds.Where(s => Roll(s, 5, yard)).ToArray();
            if (hits.Length < 350 || hits.Length > 470 || !hits.SequenceEqual(seeds.Where(s => Roll(s, 5, yard))) ||
                Enumerable.Range(1, 4).Any(trip => Roll(256, trip, yard)) ||
                Enum.GetValues(yard.GetType()).Cast<object>().Any(y => !y.Equals(yard) && Roll(256, 5, y)))
                throw new Exception("Check chance, repeatability, trip and yard.");

            var resident = (GameObject)Get(session, "balconyResident");
            bool Water(int seed, int trip, object target) => (bool)Call(typeof(SearchSession), "RollResident", seed, trip, target);
            var visits = seeds.Where(s => Water(s, 5, yard)).ToArray();
            int both = visits.Intersect(hits).Count();
            if (resident.activeSelf || visits.Length < 350 || visits.Length > 470 || both == 0 || both >= visits.Length ||
                !visits.SequenceEqual(seeds.Where(s => Water(s, 5, yard))) ||
                Enumerable.Range(1, 4).Any(trip => Water(256, trip, yard)) ||
                Enum.GetValues(yard.GetType()).Cast<object>().Any(y => !y.Equals(yard) && Water(256, 5, y)))
                throw new Exception("Check balcony chance, repeatability, independence, trip and yard.");

            var pair = (GameObject)Get(session, "arguingNeighbours");
            bool Argue(int seed, int trip, object target) => (bool)Call(typeof(SearchSession), "RollArgument", seed, trip, target);
            var quiet = seeds.Except(hits).Except(visits).ToArray();
            var arguments = seeds.Where(s => Argue(s, 5, yard)).ToArray();
            if (pair.activeSelf || arguments.Length < quiet.Length * .08 || arguments.Length > quiet.Length * .12 ||
                arguments.Except(quiet).Any() || !arguments.SequenceEqual(seeds.Where(s => Argue(s, 5, yard))) ||
                Enumerable.Range(1, 4).Any(trip => Argue(5140, trip, yard)) ||
                Enum.GetValues(yard.GetType()).Cast<object>().Any(y => !y.Equals(yard) && Argue(5140, 5, y)))
                throw new Exception("Check argument chance, exclusions, repeatability, trip and yard.");

            var results = new List<string>();
            foreach (var (seed, kind) in new[] { (256, "None"), (205325353, "Move"),
                (133998275, "WorkshopClosed"), (1169280921, "PickedOver"), (5140, "None"), (5114, "Move") })
            {
                bool argument = seed is 5140 or 5114;
                if (Argue(seed, 5, yard) != argument || Roll(seed, 5, yard) == argument)
                    throw new Exception("Unexpected background event.");
                fixture["runId"] = (seed - 5 * 1009).ToString("x8") + "f1be47fe8490f649f7dfaf77";
                string Generate(bool show)
                {
                    var run = JsonUtility.FromJson(fixture.ToString(), Runtime("RunSnapshot"));
                    if (!(bool)Call(state, "Validate", run)) throw new Exception("Invalid departure fixture.");
                    Set(run, "location", RunLocation.Trader);
                    Set(state, "current", run);
                    if (show && !argument) Call(lights, "Begin", session);
                    pair.SetActive(show && argument);
                    resident.SetActive(show && Water(seed, 5, yard));
                    if (panes.Any(p => p.enabled != (show && !argument)) || !(bool)Call(state, "TryAskEventLead"))
                        throw new Exception("Stairwell or lead setup failed.");
                    var home = Get(state, "current");
                    var lead = $"{Get(home, "eventLeadYard")}/{Get(home, "eventLead")}";
                    if (!(bool)Get(home, "eventLeadChecked") || lead != (argument || kind == "None" ? "Service/None" : "Residential/" + kind))
                        throw new Exception($"Unexpected lead {lead} for {seed}.");
                    Set(home, "location", RunLocation.Home);
                    var trip = Call(state, "PrepareDeparture", 4, pile, Get(home, "player"), yard);
                    if (trip == null || (int)Get(trip, "pileSeed") != seed || Get(trip, "pileEvent").ToString() != kind ||
                        !(bool)Call(state, "Validate", trip))
                        throw new Exception($"Invalid trip {seed}: {state.Error}");
                    var ticket = ((Array)Get(trip, "world")).Cast<object>().Any(item => Id(item) == "lottery-ticket");
                    if (ticket != (seed == 256)) throw new Exception("Unexpected ticket draw.");
                    if (show) results.Add($"{seed} {Get(trip, "pileEvent")} ticket={ticket} lead={lead}");
                    Set(trip, "utcTicks", 0L);
                    return lead + JsonUtility.ToJson(trip);
                }
                if (Generate(false) != Generate(true)) throw new Exception($"Different trips for seed {seed}.");
                foreach (var pane in panes) pane.enabled = false;
                lights.enabled = false;
            }
            return new { visits = seeds.Length, hits = hits.Length, watering = visits.Length, both, quiet = quiet.Length, arguments = arguments.Length, results };
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }

    public static string InspectEvents()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first");
        var loot = Call(Runtime("LootCatalog"), "Load");
        var story = Call(Runtime("StoryCatalog"), "Load", loot);
        var rules = Call(Runtime("PileRules"), "Load", story, loot);
        using var state = (GameState)Activator.CreateInstance(typeof(GameState), Members, null,
            new[] { loot, Call(Runtime("QuestCatalog"), "Load", loot), story }, null);
        var kindType = Runtime("ExpeditionEvent");
        var yardType = Runtime("SearchYard");
        var signatures = new Dictionary<(int Progress, int Kind, int Seed), string>();
        var log = new List<string>();
        var fixture = JObject.Parse(File.ReadAllText("AgentScripts/Fixtures/gp010-ContainerSearch.json"));
        foreach (var (name, yard) in new[] { ("ContainerSearch", 0), ("SecondYard", 1), ("ResidentialYard", 2) })
        {
            var scene = SceneManager.GetSceneByName(name);
            var loaded = scene.isLoaded;
            if (!loaded) scene = EditorSceneManager.OpenScene($"Assets/TrashHunter/Scenes/{name}.unity", OpenSceneMode.Additive);
            try
            {
                var session = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SearchSession>(true)).Single();
                foreach (var item in (SearchItem[])Get(session, "items")) Call(item, "CacheLayout");
                Set(session, "searchPrepared", false);
                Set(session, "pile", null);
                var pile = Call(session, "PreparePile", loot);
                var run = JsonUtility.FromJson((string)fixture["payload"], Runtime("RunSnapshot"));
                if (!(bool)Call(state, "Validate", run)) throw new Exception("Current-format pre-event fixture invalid");
                Set(run, "pileGeneratorVersion", 43);
                Set(run, "secondYard", yard == 1);
                Set(run, "residentialYard", yard == 2);
                Set(run, "hasResidentialAccess", yard == 2);
                Set(run, "hasSold", true);
                var occurrence = new int[4];
                for (int n = 1; n <= 3000; n++)
                {
                    int seed = unchecked(n * 1597334677);
                    var target = Enum.ToObject(yardType, yard);
                    if (Convert.ToInt32(Call(rules, "RollEvent", seed, 1, target)) != 0)
                        throw new Exception("Training visit got an event");
                    occurrence[Convert.ToInt32(Call(rules, "RollEvent", seed, 3, target))]++;
                }
                if (occurrence.Any(count => count == 0)) throw new Exception("Missing event outcome");
                log.Add($"{name} event weights sample {Histogram(occurrence)}");
                foreach (var progress in new[] { 0, 7, 31 })
                {
                    var totals = new int[4, 4];
                    Set(run, "story", progress);
                    foreach (var kind in Enumerable.Range(0, 4))
                    {
                        Set(run, "pileEvent", Enum.ToObject(kindType, kind));
                        var attempts = new int[4];
                        for (var n = 1; n <= 100; n++)
                        {
                            var seed = unchecked(n * 1597334677);
                            Set(run, "pileSeed", seed);
                            var quest = yard == 0 ? "turntable-rp07" : null;
                            var evidence = yard == 0 ? "home-tag" : yard == 1 ? "batch-recorder" : null;
                            Array Generate() => (Array)Call(pile, "Generate", run, rules, quest, evidence, -1);
                            var world = Generate();
                            Set(run, "world", world);
                            if (!(bool)Call(state, "Validate", run)) throw new Exception($"Invalid {name}/{progress}/{kind}/{n}");
                            if (n <= 5)
                            {
                                var before = JsonUtility.ToJson(run);
                                Set(run, "world", Generate());
                                if (before != JsonUtility.ToJson(run)) throw new Exception("Event reroll changed the manifest");
                            }
                            var ids = world.Cast<object>().Select(Id).ToHashSet();
                            if (quest != null && !ids.Contains(quest) || evidence != null && !ids.Contains(evidence))
                                throw new Exception("Event displaced a required item");
                            var goods = world.Cast<object>().Where(item => Id(item) is not ("crate-a" or "cabinet-a" or
                                "sack-a" or "parcel-a" or "turntable-rp07" or "home-tag" or "batch-recorder")).ToArray();
                            int count = kind == 3 ? 6 : progress == 0 ? 10 : 12;
                            if (goods.Length != count || (int)Get(run, "goodsCount") != count)
                                throw new Exception("Event count differs from the profile");
                            foreach (var item in goods)
                                totals[kind, (int)Call(rules, "Category", Get(Entry(loot, Id(item)), "modelId"))]++;
                            var signature = string.Join(",", goods.OrderBy(Id).Select(item =>
                                $"{Id(item)}:{Get(item,"brandId")}:{Get(item,"dirt")}:{Get(item,"package")}"));
                            var key = (progress, kind, n);
                            if (yard != 0 && signatures[key] != signature) throw new Exception("Event assortment depends on yard");
                            signatures[key] = signature;
                            attempts[(int)pile.GetType().GetProperty("Attempts", Members).GetValue(pile) - 1]++;
                        }
                        log.Add($"{name} progress {progress} {Enum.ToObject(kindType,kind)}: groups " +
                            $"{Histogram(Enumerable.Range(0,4).Select(group => totals[kind,group]).ToArray())}; attempts {Histogram(attempts)}");
                    }
                    if (totals[1, 1] <= totals[0, 1] || totals[2, 0] <= totals[0, 0])
                        throw new Exception("Event did not increase its target category");
                }
                Set(run, "pileGeneratorVersion", 42);
                if ((bool)Call(state, "Validate", run)) throw new Exception("Old generator accepted an event");
            }
            finally { if (!loaded) EditorSceneManager.CloseScene(scene, true); }
        }
        return string.Join("\n", log);
    }

    private static string InspectYards(bool includeResidential)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first");
        var log = new List<string>();
        var loot = Call(Runtime("LootCatalog"), "Load");
        var story = Call(Runtime("StoryCatalog"), "Load", loot);
        var rules = Call(Runtime("PileRules"), "Load", story, loot);
        var edited = JObject.Parse(Resources.Load<TextAsset>("PileGeneration").text);
        var first = edited["stages"][0];
        first["chances"] = new JArray(0, 0, 0);
        try
        {
            Call(Runtime("PileRules"), "Parse", edited.ToString(), story, loot);
            throw new Exception("Empty class distribution accepted");
        }
        catch (TargetInvocationException e) when (e.InnerException is InvalidDataException)
        {
            log.Add("Empty class distribution rejected");
        }
        first["chances"] = new JArray(0, 0, 1);
        first["modelWeights"] = new JArray(new JObject { ["model"]="typewriter", ["weight"]=0 });
        var overrideRules = Call(Runtime("PileRules"), "Parse", edited.ToString(), story, loot);
        using var state = (GameState)Activator.CreateInstance(typeof(GameState), Members, null,
            new[] { loot, Call(Runtime("QuestCatalog"), "Load", loot), story }, null);
        var signatures = new Dictionary<(int,int,int),string>();
        Dictionary<string, Vector3> goodsShapes = null;
        foreach (var name in includeResidential ? new[] { "ContainerSearch", "SecondYard", "ResidentialYard" } :
            new[] { "ContainerSearch", "SecondYard" })
        {
            var second = name == "SecondYard";
            var residential = name == "ResidentialYard";
            var scene = SceneManager.GetSceneByName(name);
            var loaded = scene.isLoaded;
            if (!loaded) scene = EditorSceneManager.OpenScene($"Assets/TrashHunter/Scenes/{name}.unity", OpenSceneMode.Additive);
            try
            {
                var session = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SearchSession>(true)).Single();
                var items = (SearchItem[])Get(session, "items");
                foreach (var item in items) Call(item, "CacheLayout");
                Set(session, "searchPrepared", false);
                Set(session, "pile", null);
                var pile = Call(session, "PreparePile", loot);
                if (includeResidential)
                {
                    var shapes = items.Where(item => !(bool)item.GetType().GetProperty("OptionalLayout", Members).GetValue(item) &&
                        !(bool)item.GetType().GetProperty("LegacyLayoutOnly", Members).GetValue(item) &&
                        !(bool)item.GetType().GetProperty("IsPackage", Members).GetValue(item))
                        .ToDictionary(item => item.Id, item => item.GetComponent<BoxCollider>().size);
                    if (goodsShapes == null) goodsShapes = shapes;
                    else
                    {
                        var missing = goodsShapes.Keys.Except(shapes.Keys);
                        var excess = shapes.Keys.Except(goodsShapes.Keys);
                        var changed = shapes.Keys.Intersect(goodsShapes.Keys).Where(key => (shapes[key] - goodsShapes[key]).magnitude > .0001f)
                            .Select(key => $"{key} {goodsShapes[key]:F4} / {shapes[key]:F4}");
                        var differences = $"Missing {string.Join(",",missing)}; excess {string.Join(",",excess)}; changed {string.Join(",",changed)}";
                        if (missing.Any() || excess.Any() || changed.Any()) throw new Exception($"{name} goods shapes: {differences}");
                    }
                }
                var fixture = residential ? "ContainerSearch" : name;
                var old = JsonUtility.FromJson(File.ReadAllText($"AgentScripts/Fixtures/gp010-{fixture}.json"),
                    Runtime("SaveSlot").GetNestedType("Envelope",Members));
                var run = JsonUtility.FromJson((string)Get(old,"payload"), Runtime("RunSnapshot"));
                if (!(bool)Call(state,"Validate",run)) throw new Exception("Legacy validation failed");
                if (!residential) log.Add($"{name} v{Get(run,"pileGeneratorVersion")} restored");
                Set(run,"pileGeneratorVersion",includeResidential ? 42 : 41);
                Set(run,"residentialYard",residential);
                Set(run,"hasResidentialAccess",residential);
                Set(run,"hasSold",true);
                for (int seed=0; seed<20; seed++)
                {
                    Set(run,"pileSeed",seed);
                    var test = (Array)Call(pile,"Generate",run,overrideRules,null,null,-1);
                    if ((int)Get(run,"pileClass") != 2 || test.Cast<object>().Any(item=>Id(item)=="typewriter-a"))
                        throw new Exception("Stage override ignored");
                    Set(run,"world",test);
                    Set(run,"pileStage","retired-stage");
                    if (!(bool)Call(state,"Validate",run)) throw new Exception("Stage change invalidated save");
                    var index = Array.FindIndex(test.Cast<object>().ToArray(),item=>Id(item)=="sack-a");
                    var sack = test.GetValue(index);
                    Set(sack,"opened",true);
                    test.SetValue(sack,index);
                    if ((bool)Call(state,"Validate",run)) throw new Exception("Open sack with hidden items accepted");
                }
                log.Add("20 overrides, retired stage and inconsistent package checks passed");
                foreach (var progress in new[]{0,7,31})
                for (int grade = -1; grade < (progress == 31 ? 0 : 3); grade++)
                {
                    var attempts = new int[4];
                    var classes = new int[3];
                    var tiers = new int[5];
                    var forms = new int[3];
                    var groups = new int[((Array)Get(rules,"groups")).Length];
                    var condition = new int[3];
                    var dirt = new int[3];
                    var variants = new HashSet<string>();
                    var min = 100;
                    var repeats = 0;
                    Set(run,"story",progress);
                    for (int n = 1; n <= (grade < 0 ? 300 : 100); n++)
                    {
                        var seed = unchecked(n*1597334677);
                        Set(run,"pileSeed",seed);
                        Array Generate() => (Array)Call(pile,"Generate",run,rules,second || residential ? null : "turntable-rp07",
                            residential ? null : second ? "batch-recorder" : "home-tag",grade);
                        try
                        {
                            var world = Generate();
                            Set(run,"world",world);
                            if (!(bool)Call(state,"Validate",run)) throw new Exception("Invalid slot");
                            if (n <= 10)
                            {
                                var before=JsonUtility.ToJson(run);
                                Set(run,"world",Generate());
                                if (before!=JsonUtility.ToJson(run)) throw new Exception("Seed mismatch");
                            }
                            var itemsOut = world.Cast<object>().Where(i=>Id(i) is not ("crate-a" or "cabinet-a"
                                or "sack-a" or "parcel-a" or "turntable-rp07" or "home-tag" or "batch-recorder")).ToArray();
                            var key = (progress,grade,n);
                            var signature = string.Join(",",itemsOut.OrderBy(Id).Select(i=>
                                $"{Id(i)}:{Get(i,"brandId")}:{Get(i,"dirt")}:{Get(i,"package")}"));
                            if ((second || residential) && signatures[key]!=signature)
                                throw new Exception($"Yard-dependent goods: service [{signatures[key]}], {name} [{signature}]");
                            signatures[key]=signature;
                            variants.Add(signature);
                            classes[(int)Get(run,"pileClass")]++;
                            attempts[(int)pile.GetType().GetProperty("Attempts",Members).GetValue(pile)-1]++;
                            var models = new HashSet<string>();
                            int singles = 0;
                            foreach (var item in itemsOut)
                            {
                                var entry = Entry(loot,Id(item));
                                var model = (string)Get(entry,"modelId");
                                var size = (Vector2Int)Get(entry,"size");
                                var cells = size.x*size.y;
                                models.Add(model);
                                groups[(int)Call(rules,"Category",model)]++;
                                forms[cells <= 2 ? 0 : cells <= 6 ? 1 : 2]++;
                                tiers[(int)Call(entry,"TierFor",Get(item,"brandId"))-1]++;
                                dirt[Convert.ToInt32(Get(item,"dirt"))]++;
                                condition[(int)Call(rules,"Condition",entry)]++;
                                if (cells==1 && string.IsNullOrEmpty((string)Get(item,"package")) &&
                                    (int)Call(entry,"BaseValueFor",Get(item,"brandId"))-(int)Get(entry,"conditionDiscount")-
                                    (int)Call(entry,"DirtDiscount",Get(item,"dirt"))>0) singles++;
                            }
                            if (singles < 2 || itemsOut.Length != (progress==0?10:12) ||
                                models.Count < (progress==0?7:9)) throw new Exception("Composition");
                            min=Math.Min(min,models.Count);
                            repeats+=itemsOut.Length-models.Count;
                        }
                        catch (Exception ex)
                        {
                            var placed = (System.Collections.IDictionary)Get(pile,"placed");
                            var blockers = (Collider[])Get(pile,"hits");
                            throw new Exception($"{name} progress={progress} grade={grade} n={n} seed={seed} placed {string.Join(",", placed.Keys.Cast<string>())}, hits {string.Join(",", blockers.Where(b=>b!=null).Select(b=>b.name+b.bounds))} {ex.GetBaseException()}");
                        }
                    }
                    log.Add($"{name} {Get(run,"pileStage")} {grade} classes {Histogram(classes)} attempts {Histogram(attempts)} distinct {variants.Count} min {min} repeats {repeats} tiers {Histogram(tiers)} forms {Histogram(forms)} groups {Histogram(groups)} condition {Histogram(condition)} dirt {Histogram(dirt)}");
                }
            }
            finally { if (!loaded) EditorSceneManager.CloseScene(scene,true); }
        }
        return string.Join("\n",log);
    }
}
