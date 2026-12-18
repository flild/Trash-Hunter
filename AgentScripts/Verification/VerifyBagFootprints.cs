using System;
using Newtonsoft.Json.Linq;
using TrashHunter;
using UnityEngine;

var checks = 0;
void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
    checks++;
}

void CheckShape(BagPlacement placement, params string[] expected)
{
    Check(placement.Width == expected[0].Length && placement.Height == expected.Length, "Rotated bounds");
    for (var y = 0; y < placement.Height; y++)
        for (var x = 0; x < placement.Width; x++)
            Check(placement.Contains(placement.Column + x, placement.Row + y) == (expected[y][x] == '#'),
                $"Turn {placement.QuarterTurns}: cell ({x}, {y})");
}

void RejectShape(params string[] rows)
{
    try { _ = new BagFootprint(rows); }
    catch (ArgumentException) { checks++; return; }
    throw new InvalidOperationException("Malformed shape was accepted.");
}

// Test the authored data after the real catalog parser and definition binding.
var catalogType = typeof(GameState).Assembly.GetType("TrashHunter.LootCatalog", true);
var catalog = catalogType.GetMethod("Load").Invoke(null, null);
var indexer = catalogType.GetProperty("Item");
var entries = (JArray)JObject.Parse(Resources.Load<TextAsset>("LootCatalog").text)["items"];

BagFootprint Footprint(string id)
{
    var entry = indexer.GetValue(catalog, new object[] { id });
    var definition = entry.GetType().GetProperty("Definition").GetValue(entry);
    return (BagFootprint)definition.GetType().GetProperty("PackingFootprint").GetValue(definition);
}

foreach (var entry in entries)
{
    var footprint = Footprint((string)entry["id"]);
    var size = entry["size"];
    if (entry["packingShape"] == null)
        Check(footprint.Width == (int)size["x"] * 2 && footprint.Height == (int)size["y"] * 2,
            $"Scaled fallback for {entry["id"]}");
}

var hammer = Footprint("wooden-hammer-a");
CheckShape(new BagPlacement(2, 1, hammer, 0), "###", ".#.", ".#.", ".#.");
CheckShape(new BagPlacement(2, 1, hammer, 1), "...#", "####", "...#");
CheckShape(new BagPlacement(2, 1, hammer, 2), ".#.", ".#.", ".#.", "###");
CheckShape(new BagPlacement(2, 1, hammer, 3), "#...", "####", "#...");
CheckShape(new BagPlacement(0, 0, Footprint("power-drill-a"), 0), "####", "####", ".#..", "##..");

var bag = new BagInventory(6, 4);
var tool = new BagPlacement(0, 0, hammer, 0);
var little = new BagPlacement(2, 1, Footprint("ceramic-mug-a"), 0);
var collision = new BagPlacement(1, 1, Footprint("ceramic-mug-a"), 0);
Check(!tool.Contains(0, 1) && tool.Contains(1, 1), "Clicking the empty notch does not select the tool");
Check(!tool.Overlaps(little) && !little.Overlaps(tool), "Intersecting bounds with disjoint occupied cells");
Check(tool.Overlaps(collision) && collision.Overlaps(tool), "Real cell intersection in both directions");
Check(bag.TryPack("hammer", tool) && bag.TryPack("mug", little), "Fit the mug beside the handle");
Check(bag.Count == 2 && bag.Check(collision) == BagFit.Occupied, "Occupied cells reject subsequent cargo");
Check(bag.Check(tool, "hammer") == BagFit.Fits, "Moving a packed item ignores itself");
Check(bag.Check(new BagPlacement(-1, 0, hammer, 0)) == BagFit.Outside, "Negative anchor rejected");
Check(bag.Check(new BagPlacement(4, 0, hammer, 0)) == BagFit.Outside, "Right edge rejected");
Check(bag.Check(new BagPlacement(0, 2, hammer, 1)) == BagFit.Outside, "Rotated bottom edge rejected");
Check(bag.Check(default) == BagFit.Outside, "Empty placement rejected");
bag.Remove("hammer");
bag.Remove("mug");
Check(bag.Count == 0 && bag.TryPack("hammer", new BagPlacement(2, 1, hammer, 1)), "Removal frees cells for a rotated placement");
Check(!bag.TryPack("hammer", new BagPlacement(0, 0, new BagFootprint(1, 1), 0)) && bag.Count == 1,
    "A duplicate ID is rejected");

var fridge = Footprint("fridge-a");
Check(new BagInventory(6, 6).Check(new BagPlacement(0, 0, fridge, 1)) == BagFit.Outside,
    "Fridge is too long for the backpack");
Check(new BagInventory(8, 6).TryPack("fridge", new BagPlacement(0, 0, fridge, 1)), "Rotated fridge fits the proposed cart");

// A caller using the old constructor and boolean rotation keeps the old rectangle semantics.
var legacyBag = new BagInventory();
var legacyBackpack = new BagInventory(true);
Check(legacyBag.Width == 3 && legacyBag.Height == 2 && legacyBackpack.Width == 3 && legacyBackpack.Height == 3,
    "Active legacy grid dimensions");
var old = new BagPlacement(1, 0, 1, 2, true);
Check(old.Rotated && old.QuarterTurns == 1 && old.Width == 2 && old.Height == 1 && old.Contains(2, 0),
    "Boolean rotation is backwards compatible");
Check(legacyBag.TryPack("old", old) && legacyBag.Check(new BagPlacement(2, 0, 1, 1, false)) == BagFit.Occupied &&
    legacyBag.Check(new BagPlacement(2, 1, 1, 1, false)) == BagFit.Fits, "Legacy rectangular collisions");
Check(legacyBag.Check(new BagPlacement(3, 0, 1, 1, false)) == BagFit.Outside &&
    legacyBag.Check(new BagPlacement(0, 0, 0, 1, false)) == BagFit.Outside, "Legacy invalid placement checks");

RejectShape();
RejectShape("##", "#");
RejectShape("#?", "##");
RejectShape("..", "##");
RejectShape(".#", ".#");
RejectShape("..");
var editable = new[] { "##", ".#" };
var immutable = new BagFootprint(editable);
editable[0] = "..";
CheckShape(new BagPlacement(0, 0, immutable, 0), "##", ".#");

return new { checks, entries = entries.Count, status = "passed" };
