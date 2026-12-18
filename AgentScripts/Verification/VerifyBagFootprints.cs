using System;
using System.Linq;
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

var shaped = 0;
var waistFits = 0;
var backpackFits = 0;
var cartFits = 0;
foreach (var entry in entries)
{
    var footprint = Footprint((string)entry["id"]);
    var size = entry["size"];
    if (entry["packingShape"] == null)
        Check(footprint.Width == (int)size["x"] * 2 && footprint.Height == (int)size["y"] * 2,
            $"Scaled fallback for {entry["id"]}");
    if (footprint.Width == 0 || footprint.Height == 0)
        continue;
    var rows = entry["packingShape"]?.ToObject<string[]>() ??
        System.Linq.Enumerable.Repeat(new string('#', footprint.Width), footprint.Height).ToArray();
    if (entry["packingShape"] != null) shaped++;
    var fitsWaist = false;
    var fitsBackpack = false;
    var fitsCart = false;
    for (var turn = 0; turn < 4; turn++)
    {
        var placement = new BagPlacement(0, 0, footprint, turn);
        CheckShape(placement, rows);
        fitsWaist |= new BagInventory().Check(placement) == BagFit.Fits;
        fitsBackpack |= new BagInventory(true).Check(placement) == BagFit.Fits;
        fitsCart |= new BagInventory(10, 8).Check(placement) == BagFit.Fits;
        var rotated = new string[rows[0].Length];
        for (var x = 0; x < rotated.Length; x++)
        {
            var column = new char[rows.Length];
            for (var y = 0; y < rows.Length; y++) column[rows.Length - y - 1] = rows[y][x];
            rotated[x] = new string(column);
        }
        rows = rotated;
    }
    if (fitsWaist) waistFits++;
    if (fitsBackpack) backpackFits++;
    if (fitsCart) cartFits++;
}

var hammer = Footprint("wooden-hammer-a");
CheckShape(new BagPlacement(2, 1, hammer, 0), "###", ".#.", ".#.", ".#.");
CheckShape(new BagPlacement(2, 1, hammer, 1), "...#", "####", "...#");
CheckShape(new BagPlacement(2, 1, hammer, 2), ".#.", ".#.", ".#.", "###");
CheckShape(new BagPlacement(2, 1, hammer, 3), "#...", "####", "#...");
CheckShape(new BagPlacement(0, 0, Footprint("power-drill-a"), 0), "##..", "####", "##..", "##..");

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

// Live grids use the same scaled rectangle geometry as the catalog.
var waist = new BagInventory();
var backpack = new BagInventory(true);
Check(waist.Width == 6 && waist.Height == 4 && backpack.Width == 6 && backpack.Height == 6,
    "Active grid dimensions");
var rectangle = new BagPlacement(2, 0, new BagFootprint(2, 4), 1);
Check(rectangle.QuarterTurns == 1 && rectangle.Width == 4 && rectangle.Height == 2 && rectangle.Contains(5, 0),
    "Scaled rectangular rotation");
Check(waist.TryPack("rectangle", rectangle) && waist.Check(new BagPlacement(4, 0, new BagFootprint(2, 2), 0)) == BagFit.Occupied &&
    waist.Check(new BagPlacement(4, 2, new BagFootprint(2, 2), 0)) == BagFit.Fits, "Rectangular collisions");
Check(waist.Check(new BagPlacement(6, 0, new BagFootprint(2, 2), 0)) == BagFit.Outside &&
    waist.Check(new BagPlacement(0, 0, new BagFootprint(0, 2), 0)) == BagFit.Outside, "Invalid placement checks");

// Both December control hauls retain their exact packing at the new scale.
CheckControlHaul(("toaster-a", 0, 0, 0), ("tv-remote-a", 4, 0, 0),
    ("portable-cassette-player-a", 0, 4, 1), ("radio-a", 4, 4, 0));
CheckControlHaul(("pack-a", 0, 0, 0), ("radio-b", 0, 4, 0),
    ("dial-b", 2, 4, 0), ("fuse-a", 4, 4, 0));

void CheckControlHaul(params (string id, int x, int y, int turns)[] cargo)
{
    var inventory = new BagInventory(true);
    foreach (var item in cargo)
        Check(inventory.TryPack(item.id, new BagPlacement(item.x, item.y, Footprint(item.id), item.turns)),
            $"Control haul fits {item.id}");
    for (var y = 0; y < inventory.Height; y++)
        for (var x = 0; x < inventory.Width; x++)
            Check(inventory.Check(new BagPlacement(x, y, new BagFootprint(1, 1), 0)) == BagFit.Occupied,
                $"Control haul fills ({x}, {y})");
}

// New silhouettes leave usable space even when their bounding rectangles overlap.
var drillBag = new BagInventory();
Check(drillBag.TryPack("drill", new BagPlacement(0, 0, Footprint("power-drill-a"), 0)) &&
    drillBag.TryPack("mug", new BagPlacement(2, 2, Footprint("ceramic-mug-a"), 0)),
    "Mug occupies the drill's two-by-two notch");
Check(drillBag.TryPack("spray", new BagPlacement(2, 0, Footprint("spray-paint-red"), 1)) &&
    drillBag.TryPack("adapter", new BagPlacement(4, 0, Footprint("adapter-a"), 1)),
    "Four-item cargo fills the waist bag using both drill notches");
for (var y = 0; y < drillBag.Height; y++)
    for (var x = 0; x < drillBag.Width; x++)
        Check(drillBag.Check(new BagPlacement(x, y, new BagFootprint(1, 1), 0)) == BagFit.Occupied,
            "The four-item catalog cargo occupies every fine cell");

int Price(string id, int dirt, bool repaired = false)
{
    var entry = indexer.GetValue(catalog, new object[] { id });
    var brand = (string)entry.GetType().GetProperty("DefaultBrandId").GetValue(entry);
    var home = JsonUtility.FromJson<HomeItem>(new JObject
    {
        ["key"] = id, ["brandId"] = brand, ["dirt"] = dirt, ["work"] = repaired ? 4 : 0
    }.ToString());
    var offer = (SaleOffer)Activator.CreateInstance(typeof(SaleOffer),
        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
        null, new object[] { home, entry }, null);
    return offer.Price;
}
var catalogCargo = new[] { "power-drill-a", "ceramic-mug-a", "spray-paint-red", "adapter-a" };
Check(catalogCargo.Sum(id => Price(id, id == "power-drill-a" ? 2 : 0)) == 55 &&
    catalogCargo.Sum(id => Price(id, 0)) == 63, "Actual four-item offer: 55 dirty / 63 washed");
var washCargo = new[] { "toaster-a", "tv-remote-a", "portable-cassette-player-a", "radio-a" };
Check(washCargo.Sum(id => Price(id, id == "radio-a" ? 0 : 2)) == 67 &&
    washCargo.Sum(id => Price(id, 0)) == 84, "December wash haul prices are unchanged");
Check(Price("pack-a", 0) + Price("radio-b", 0) + Price("dial-b", 0) + Price("fuse-a", 0) == 58 &&
    Price("pack-a", 0) + Price("radio-b", 0, true) + Price("fuse-a", 0) == 68,
    "December repair haul prices are unchanged, including the consumed dial");

var lampBag = new BagInventory();
Check(lampBag.TryPack("lamp", new BagPlacement(0, 0, Footprint("desk-lamp-a"), 0)) &&
    lampBag.TryPack("spray", new BagPlacement(2, 0, Footprint("spray-paint-red"), 0)),
    "A spray can fits inside the desk lamp's bounds");
var writerBag = new BagInventory(true);
Check(writerBag.TryPack("writer", new BagPlacement(0, 0, Footprint("typewriter-a"), 0)) &&
    writerBag.TryPack("mug", new BagPlacement(4, 0, Footprint("ceramic-mug-a"), 0)),
    "Typewriter leaves space beside the paper in the backpack");
var cabinet = Footprint("cabinet-a");
Check(new BagInventory(8, 6).Check(new BagPlacement(0, 0, cabinet, 0)) == BagFit.Outside &&
    new BagInventory(8, 6).Check(new BagPlacement(0, 0, cabinet, 1)) == BagFit.Outside,
    "Cabinet does not fit the preliminary cart in either orientation");
Check(new BagInventory(10, 8).TryPack("cabinet", new BagPlacement(0, 0, cabinet, 0)),
    "Cabinet fits the enlarged cart");
foreach (var id in new[] { "fridge-a", "oven-a", "washer-a", "generator-a", "vintage-crt-a", "crate-a" })
    Check(new BagInventory(10, 8).TryPack(id, new BagPlacement(0, 0, Footprint(id), 0)), $"Cart fits {id}");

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

return new { checks, entries = entries.Count, shaped, waistFits, backpackFits, cartFits, status = "passed" };
