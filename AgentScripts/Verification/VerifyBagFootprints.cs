using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using TrashHunter;
using UnityEngine;

var checks = 0;
void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
    checks++;
}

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
BagPlacement Placement(string id, int x, int y, int turn = 0) => new(x, y, Footprint(id), turn);
int Area(BagPlacement p) => Enumerable.Range(0, p.Height).Sum(y =>
    Enumerable.Range(0, p.Width).Count(x => p.Contains(p.Column + x, p.Row + y)));

var waist = new BagInventory();
var backpack = new BagInventory(true);
var cart = new BagInventory(BagInventory.CartColumns, BagInventory.CartRows);
Check(waist.Width == 12 && waist.Height == 8 && backpack.Width == 12 && backpack.Height == 12 &&
    cart.Width == 34 && cart.Height == 26 && BagInventory.CellMeters == .05f, "Confirmed grid sizes");
var carryable = 0;
var shaped = 0;
var waistFits = 0;
var backpackFits = 0;
var cartFits = 0;
foreach (var entry in entries)
{
    var id = (string)entry["id"];
    var footprint = Footprint(id);
    if ((int)entry["size"]["x"] == 0)
    {
        Check(footprint.Width == 0 && footprint.Height == 0 && entry["packingShape"] == null, $"Non-packable container {id}");
        continue;
    }
    carryable++;
    var rows = entry["packingShape"].ToObject<string[]>();
    if (rows.Any(row => row.Contains('.'))) shaped++;
    var fitsWaist = false;
    var fitsBackpack = false;
    var fitsCart = false;
    var area = rows.Sum(row => row.Count(c => c == '#'));
    for (var turn = 0; turn < 4; turn++)
    {
        var p = Placement(id, 1, 2, turn);
        Check(p.Width == rows[0].Length && p.Height == rows.Length, $"Rotated bounds {id}/{turn}");
        for (var y = 0; y < p.Height; y++)
            for (var x = 0; x < p.Width; x++)
                Check(p.Contains(x + 1, y + 2) == (rows[y][x] == '#'), $"Rotated cell {id}/{turn}/{x}/{y}");
        Check(Area(p) == area, $"Occupied area invariant {id}/{turn}");
        p = Placement(id, 0, 0, turn);
        fitsWaist |= waist.Check(p) == BagFit.Fits;
        fitsBackpack |= backpack.Check(p) == BagFit.Fits;
        fitsCart |= cart.Check(p) == BagFit.Fits;
        rows = Enumerable.Range(0, rows[0].Length)
            .Select(x => new string(rows.Reverse().Select(row => row[x]).ToArray())).ToArray();
    }
    if (fitsWaist) waistFits++;
    if (fitsBackpack) backpackFits++;
    if (fitsCart) cartFits++;
    Check(fitsCart, $"{id} fits the cart in at least one orientation");
}

foreach (var radioId in new[] { "radio-a", "radio-b", "radio-c" })
    foreach (var dialId in new[] { "dial-a", "dial-b" })
        for (var turn = 0; turn < 4; turn++)
        {
            var radio = Placement(radioId, 0, 0, turn);
            var dial = Placement(dialId, 0, 0, turn);
            Check(Area(dial) == 9 && Area(radio) == 35 && dial.Width < radio.Width && dial.Height < radio.Height,
                "A detached dial is smaller than every radio variant in all orientations");
        }

foreach (var id in new[] { "radio-b", "home-tag", "batch-recorder", "dial-a", "dial-b" })
    Check(waist.Check(Placement(id, 0, 0)) == BagFit.Fits, $"Required story/repair item fits waist: {id}");
Check(waist.TryPack("radio-b", Placement("radio-b", 0, 0)) &&
    waist.TryPack("supply-water", Placement("supply-water", 0, 5, 1)) &&
    waist.TryPack("supply-crackers", Placement("supply-crackers", 7, 0)) &&
    waist.TryPack("supply-can", Placement("supply-can", 10, 0)), "Radio and starter food/water share the waist bag");
Check(waist.Check(Placement("dial-a", 1, 1)) == BagFit.Occupied, "Collision rejects overlapping dial");
Check(waist.Check(Placement("radio-b", 8, 0)) == BagFit.Outside, "Edges reject oversized placement");
Check(waist.Check(Placement("radio-b", 0, 0), "radio-b") == BagFit.Fits, "Rearrangement ignores source");
var hammer = Placement("wooden-hammer-a", 0, 0);
var notch = new BagPlacement(2, 2, new BagFootprint(1, 1), 0);
var handle = new BagPlacement(1, 2, new BagFootprint(1, 1), 0);
Check(!hammer.Overlaps(notch) && hammer.Overlaps(handle), "Hammer has a usable silhouette notch");
Check(cart.TryPack("fridge", Placement("fridge-a", 0, 0, 1)), "Refrigerator fits sideways");
Check(!backpack.TryPack("fridge", Placement("fridge-a", 0, 0, 1)), "Refrigerator requires cart");
foreach (var id in new[] { "strip-a", "strip-b", "lamp-a", "lamp-cracked", "lamp-intact", "lamp-power-open", "cabinet-a" })
{
    var p = Placement(id, 0, 0);
    var rotated = Placement(id, 0, 0, 1);
    Check(backpack.Check(p) == BagFit.Outside && backpack.Check(rotated) == BagFit.Outside &&
        new BagInventory(BagInventory.CartColumns, BagInventory.CartRows).Check(p) == BagFit.Fits, $"Long cargo requires cart: {id}");
}

void RejectShape(params string[] rows)
{
    try { _ = new BagFootprint(rows); }
    catch (ArgumentException) { checks++; return; }
    throw new InvalidOperationException("Malformed shape was accepted.");
}
RejectShape();
RejectShape("##", "#");
RejectShape("#?", "##");
RejectShape("..", "##");
RejectShape(".#", ".#");
RejectShape("..");
var editable = new[] { "##", ".#" };
var immutable = new BagFootprint(editable);
editable[0] = "..";
Check(new BagPlacement(0, 0, immutable, 0).Contains(0, 0), "Mask owns its rows.");
Check(!waist.TryPack("radio-b", new BagPlacement(11, 7, new BagFootprint(1, 1), 0)), "Duplicate identity rejected.");
Check(waist.Check(default) == BagFit.Outside, "Empty placement rejected.");

int Price(string id, int dirt, bool repaired = false)
{
    var entry = indexer.GetValue(catalog, new object[] { id });
    var brand = (string)entry.GetType().GetProperty("DefaultBrandId").GetValue(entry);
    var home = JsonUtility.FromJson<HomeItem>(new JObject
    {
        ["key"] = id, ["brandId"] = brand, ["dirt"] = dirt, ["work"] = repaired ? 4 : 0
    }.ToString());
    return ((SaleOffer)Activator.CreateInstance(typeof(SaleOffer),
        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
        null, new object[] { home, entry }, null)).Price;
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

return new { checks, entries = entries.Count, carryable, shaped, waistFits, backpackFits, cartFits, status = "passed" };
