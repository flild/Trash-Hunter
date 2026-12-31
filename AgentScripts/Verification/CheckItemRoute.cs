using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TrashHunter;
using Unity.Pipeline.Scripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using UnityEngine.Video;
using Object = UnityEngine.Object;

public static class CheckITM010
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.Flashlight, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.Flashlight, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Flashlight, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Flashlight, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Flashlight, "resume");
    public static void Restore() => CheckItemRoute.Restore();

}

public static class CheckITM020
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.Radio, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.Radio, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Radio, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Radio, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Radio, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM030
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.Camcorder, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.Camcorder, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Camcorder, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Camcorder, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Camcorder, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM040
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.Microwave, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.Microwave, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Microwave, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Microwave, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Microwave, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM050
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.Drill, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.Drill, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Drill, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Drill, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Drill, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM060
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.CassettePlayer, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.CassettePlayer, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.CassettePlayer, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.CassettePlayer, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.CassettePlayer, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM070
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.RetroMobile, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.RetroMobile, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.RetroMobile, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM070English
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.RetroMobile, "en");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.RetroMobile, "en");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM080
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.RotaryPhone, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.RotaryPhone, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.RotaryPhone, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.RotaryPhone, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.RotaryPhone, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM090
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.VhsTape, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.VhsTape, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.VhsTape, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.VhsTape, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.VhsTape, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM100
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.Vcr, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.Vcr, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Vcr, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Vcr, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Vcr, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM120
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.CrtMonitor, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.CrtMonitor, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.CrtMonitor, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.CrtMonitor, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.CrtMonitor, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM130
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.DesktopComputer, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.DesktopComputer, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.DesktopComputer, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.DesktopComputer, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.DesktopComputer, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM150
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.Boombox, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.Boombox, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Boombox, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Boombox, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Boombox, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM160
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.Typewriter, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.Typewriter, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Typewriter, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Typewriter, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Typewriter, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM170
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.Speaker, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.Speaker, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Speaker, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Speaker, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Speaker, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM180
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.TvRemote, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.TvRemote, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.TvRemote, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.TvRemote, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.TvRemote, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM190
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.AlarmClock, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.AlarmClock, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.AlarmClock, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.AlarmClock, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.AlarmClock, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM200
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.WallClock, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.WallClock, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.WallClock, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.WallClock, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.WallClock, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM210
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.DeskFan, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.DeskFan, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.DeskFan, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.DeskFan, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.DeskFan, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM220
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.ElectricKettle, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.ElectricKettle, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.ElectricKettle, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.ElectricKettle, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.ElectricKettle, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM260
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.LavaLamp, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.LavaLamp, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.LavaLamp, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.LavaLamp, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.LavaLamp, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM270
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.Toolbox, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.Toolbox, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Toolbox, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Toolbox, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Toolbox, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM280
{
    public static void RefreshCatalog() => AssetDatabase.ImportAsset(
        "Assets/TrashHunter/Resources/LootCatalog.json",
        ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);

    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.Wrench, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Wrench, "route");
    public static object PreparePrevious() => CheckItemRoute.Prepare(CheckItemRoute.Wrench, "previous");
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.Wrench, phase);
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Wrench, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Wrench, "resume");
    public static Task<object> RunPrevious() => CheckItemRoute.Run(CheckItemRoute.Wrench, "previous");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM290
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.TireWrench, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.TireWrench, phase);
    public static object PrepareEnglish() => CheckItemRoute.Prepare(CheckItemRoute.TireWrench, "en");
    public static Task<object> RunEnglish() => CheckItemRoute.Run(CheckItemRoute.TireWrench, "en");
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.TireWrench, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.TireWrench, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.TireWrench, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM300
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.WoodenHammer, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.WoodenHammer, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.WoodenHammer, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM310
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.BowSaw, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.BowSaw, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.BowSaw, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM320
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Scissors, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Scissors, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Scissors, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM330
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Padlock, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Padlock, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Padlock, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM440
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Extinguisher, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Extinguisher, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Extinguisher, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM450
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.GasCan, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.GasCan, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.GasCan, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM460
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Fridge, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Fridge, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Fridge, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM470
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Oven, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Oven, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Oven, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM480
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Washer, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Washer, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Washer, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM490
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Generator, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Generator, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Generator, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM110
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.VintageCRT, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.VintageCRT, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.VintageCRT, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM500
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Lamp, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Lamp, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Lamp, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM450Lighter
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Lighter, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Lighter, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Lighter, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM350
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.SprayPaint, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.SprayPaint, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.SprayPaint, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM340
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.DuctTape, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.DuctTape, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.DuctTape, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM360
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.CoffeeTin, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.CoffeeTin, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.CoffeeTin, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM370
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.CeramicMug, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.CeramicMug, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.CeramicMug, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM380
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.RolyPolyDoll, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.RolyPolyDoll, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.RolyPolyDoll, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM400
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.TeddyBear, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.TeddyBear, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.TeddyBear, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM390
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.SpringToyIntact, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.SpringToyIntact, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.SpringToyIntact, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM390Crushed
{
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.SpringToyCrushed, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.SpringToyCrushed, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.SpringToyCrushed, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM250
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.EspressoMachine, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.EspressoMachine, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.EspressoMachine, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.EspressoMachine, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.EspressoMachine, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM240
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.TableBlender, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.TableBlender, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.TableBlender, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.TableBlender, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.TableBlender, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

public static class CheckITM230
{
    public static object Prepare(string phase) => CheckItemRoute.Prepare(CheckItemRoute.Toaster, phase);
    public static Task<object> Run(string phase) => CheckItemRoute.Run(CheckItemRoute.Toaster, phase);
    public static object PrepareRoute() => CheckItemRoute.Prepare(CheckItemRoute.Toaster, "route");
    public static Task<object> RunRoute() => CheckItemRoute.Run(CheckItemRoute.Toaster, "route");
    public static Task<object> RunResume() => CheckItemRoute.Run(CheckItemRoute.Toaster, "resume");
    public static void Restore() => CheckItemRoute.Restore();
}

internal static class CheckItemRoute
{
    internal sealed class RouteItem
    {
        public string Step;
        public string Id;
        public string BrandId;
        public string RunId;
        public string Brand;
        public string Housing;
        public string BrokenPart;
        public string RepairedPart;
        public string LightLayer;
        public string HeavyLayer;
        public string Plate;
        public string Ink;
        public Vector2Int Size;
        public int DirtyPrice;
        public int WashedPrice;
        public int RepairFee;
        public int RepairedPrice;
        public string Damage;
        public string RepairTitle;
        public string RepairDetail;
        public string Repaired;
        public string EnglishName;
        public string EnglishDamage;
        public string EnglishRepairDetail;
        public int PreviousVersion;
        public string PreviousSlot;
        public bool NeedsBackpack;

        public string Output => "Logs/" + Step;
    }

    internal static readonly RouteItem Flashlight = new()
    {
        Step = "ITM-010",
        Id = "flashlight-a",
        BrandId = "lampochkin",
        RunId = "0000000a000000000000000000000001",
        Brand = "Лампочкин",
        Housing = "FlashlightCase",
        BrokenPart = "BatteryWell",
        RepairedPart = "BatteryCover",
        LightLayer = "DirtLight",
        HeavyLayer = "DirtHeavy",
        Plate = "Lampochkin_Plate",
        Ink = "Lampochkin_Ink",
        Size = new(2, 1),
        DirtyPrice = 9,
        WashedPrice = 15,
        RepairFee = 7,
        RepairedPrice = 26,
        Damage = "Нет крышки батарейного отсека.",
        RepairTitle = "Мастер · Ручной фонарь",
        RepairDetail = "Мастер подгонит и установит крышку",
        Repaired = "Крышка отсека установлена.",
        EnglishName = "Handheld flashlight",
        EnglishDamage = "The battery cover is missing.",
        EnglishRepairDetail = "The repairer will fit a replacement battery cover.",
    };

    internal static readonly RouteItem Radio = new()
    {
        Step = "ITM-020",
        PreviousVersion = 4,
        PreviousSlot = "AgentScripts/Fixtures/itm020-first-yard-v4.json",
        Id = "handheld-radio-a",
        BrandId = "nasvyasi",
        RunId = "00000007000000000000000000000001",
        Brand = "На связи",
        Housing = "RadioCase",
        BrokenPart = "AntennaBroken",
        RepairedPart = "AntennaIntact",
        LightLayer = "RadioDirtLight",
        HeavyLayer = "RadioDirtHeavy",
        Plate = "Brand_nasvyasi_Plate",
        Ink = "Brand_nasvyasi_Ink",
        Size = new(1, 2),
        DirtyPrice = 11,
        WashedPrice = 18,
        RepairFee = 9,
        RepairedPrice = 33,
        Damage = "Антенна сломана.",
        RepairTitle = "Мастер · Переносная рация",
        RepairDetail = "Мастер заменит сломанную антенну.",
        Repaired = "Антенна заменена.",
        EnglishName = "Handheld radio",
        EnglishDamage = "The antenna is broken.",
        EnglishRepairDetail = "The repairer will replace the broken antenna.",
    };

    internal static readonly RouteItem RetroMobile = new()
    {
        Step = "ITM-070",
        Id = "retro-mobile-a",
        BrandId = "nasvyasi",
        RunId = "00000001000000000000000000000001",
        Brand = "На связи",
        Damage = "Телефон обесточен.",
        Size = new(1, 2),
        DirtyPrice = 36,
    };

    internal static readonly RouteItem Camcorder = new()
    {
        Step = "ITM-030",
        PreviousVersion = 5,
        PreviousSlot = "AgentScripts/Fixtures/itm030-first-yard-v5.json",
        Id = "vhs-camcorder-a",
        BrandId = "jivisi",
        RunId = "00000007000000000000000000000001",
        Brand = "ЖивиСи",
        Housing = "CamcorderBody",
        BrokenPart = "BatteryMissing",
        RepairedPart = "BatteryInstalled",
        LightLayer = "CamcorderDirtLight",
        HeavyLayer = "CamcorderDirtHeavy",
        Plate = "CamcorderBadgePlate",
        Ink = "Brand_jivisi_Ink",
        Size = new(2, 2),
        DirtyPrice = 24,
        WashedPrice = 34,
        RepairFee = 14,
        RepairedPrice = 62,
        Damage = "Нет аккумулятора.",
        RepairTitle = "Мастер · VHS-видеокамера",
        RepairDetail = "Мастер подберёт и установит аккумулятор.",
        Repaired = "Аккумулятор установлен.",
        EnglishName = "VHS camcorder",
        EnglishDamage = "The battery pack is missing.",
        EnglishRepairDetail = "The repairer will fit a replacement battery pack.",
    };

    internal static readonly RouteItem Microwave = new()
    {
        Step = "ITM-040",
        PreviousVersion = 6,
        PreviousSlot = "AgentScripts/Fixtures/itm040-first-yard-v6.json",
        NeedsBackpack = true,
        Id = "microwave-a",
        BrandId = "samsunduk",
        RunId = "00000007000000000000000000000001",
        Brand = "Самсундук",
        Housing = "MicrowaveBody",
        BrokenPart = "TurntableMissing",
        RepairedPart = "TurntableInstalled",
        LightLayer = "MicrowaveDirtLight",
        HeavyLayer = "MicrowaveDirtHeavy",
        Plate = "MicrowaveBadgePlate",
        Ink = "Brand_samsunduk_Ink",
        Size = new(3, 3),
        DirtyPrice = 47,
        WashedPrice = 59,
        RepairFee = 16,
        RepairedPrice = 90,
        Damage = "Нет поворотной тарелки.",
        RepairTitle = "Мастер · Микроволновка",
        RepairDetail = "Мастер подберёт и установит поворотную тарелку.",
        Repaired = "Поворотная тарелка установлена.",
        EnglishName = "Microwave",
        EnglishDamage = "The turntable plate is missing.",
        EnglishRepairDetail = "The repairer will fit a replacement turntable plate.",
    };

    internal static readonly RouteItem Drill = new()
    {
        Step = "ITM-050",
        PreviousVersion = 7,
        PreviousSlot = "AgentScripts/Fixtures/itm050-first-yard-v7.json",
        Id = "power-drill-a",
        BrandId = "shurup",
        RunId = "00000007000000000000000000000001",
        Brand = "Шуруп",
        Housing = "DrillBody",
        BrokenPart = "ChuckJammed",
        RepairedPart = "ChuckRepaired",
        LightLayer = "DrillDirtLight",
        HeavyLayer = "DrillDirtHeavy",
        Plate = "DrillBadgePlate",
        Ink = "Brand_shurup_Ink",
        Size = new(2, 2),
        DirtyPrice = 19,
        WashedPrice = 27,
        RepairFee = 11,
        RepairedPrice = 44,
        Damage = "Патрон заклинило.",
        RepairTitle = "Мастер · Электродрель",
        RepairDetail = "Мастер заменит заклинивший патрон.",
        Repaired = "Патрон снова вращается.",
        EnglishName = "Power drill",
        EnglishDamage = "The chuck is jammed.",
        EnglishRepairDetail = "The repairer will replace the jammed chuck.",
    };

    internal static readonly RouteItem CassettePlayer = new()
    {
        Step = "ITM-060",
        PreviousVersion = 8,
        PreviousSlot = "AgentScripts/Fixtures/itm060-first-yard-v8.json",
        Id = "portable-cassette-player-a",
        BrandId = "nasvyasi",
        RunId = "00000007000000000000000000000001",
        Brand = "На связи",
        Housing = "CassetteHousing",
        BrokenPart = "LatchBroken",
        RepairedPart = "LatchFixed",
        LightLayer = "CassetteDirtLight",
        HeavyLayer = "CassetteDirtHeavy",
        Plate = "Brand_nasvyasi_Plate",
        Ink = "Brand_nasvyasi_Ink",
        Size = new(1, 2),
        DirtyPrice = 11,
        WashedPrice = 18,
        RepairFee = 7,
        RepairedPrice = 29,
        Damage = "Защёлка кассетной крышки сломана.",
        RepairTitle = "Мастер · Кассетный плеер",
        RepairDetail = "Мастер заменит защёлку крышки.",
        Repaired = "Защёлка заменена.",
        EnglishName = "Portable cassette player",
        EnglishDamage = "The cassette door latch is broken.",
        EnglishRepairDetail = "The repairer will replace the door latch.",
    };

    internal static readonly RouteItem RotaryPhone = new()
    {
        Step = "ITM-080",
        PreviousVersion = 9,
        PreviousSlot = "AgentScripts/Fixtures/itm080-first-yard-v9.json",
        Id = "rotary-phone-a",
        BrandId = "zvonko",
        RunId = "00000007000000000000000000000001",
        Brand = "Звонко",
        Housing = "PhoneHousing",
        BrokenPart = "CordBroken",
        RepairedPart = "CordRepaired",
        LightLayer = "PhoneDirtLight",
        HeavyLayer = "PhoneDirtHeavy",
        Plate = "Brand_zvonko_Plate",
        Ink = "Brand_zvonko_Ink",
        Size = new(2, 2),
        DirtyPrice = 17,
        WashedPrice = 25,
        RepairFee = 10,
        RepairedPrice = 39,
        Damage = "Шнур трубки оборван.",
        RepairTitle = "Мастер · Дисковый телефон",
        RepairDetail = "Мастер заменит оборванный шнур трубки.",
        Repaired = "Шнур трубки заменён.",
        EnglishName = "Rotary phone",
        EnglishDamage = "The handset cord is broken.",
        EnglishRepairDetail = "The repairer will replace the broken handset cord.",
    };

    internal static readonly RouteItem VhsTape = new()
    {
        Step = "ITM-090",
        PreviousVersion = 10,
        PreviousSlot = "AgentScripts/Fixtures/itm090-first-yard-v10.json",
        Id = "vhs-tape-a",
        RunId = "00000007000000000000000000000001",
        Housing = "TapeCase",
        Size = new(2, 1),
        DirtyPrice = 9,
        Damage = "Корпус потёрт.",
        EnglishName = "VHS tape",
        EnglishDamage = "The case is scuffed.",
    };

    internal static readonly RouteItem Vcr = new()
    {
        Step = "ITM-100",
        PreviousVersion = 11,
        PreviousSlot = "AgentScripts/Fixtures/itm100-first-yard-v11.json",
        NeedsBackpack = true,
        Id = "vcr-a",
        BrandId = "jivisi",
        RunId = "00000007000000000000000000000001",
        Brand = "ЖивиСи",
        Housing = "VcrHousing",
        BrokenPart = "ShutterBroken",
        RepairedPart = "ShutterRepaired",
        LightLayer = "VcrDirtLight",
        HeavyLayer = "VcrDirtHeavy",
        Plate = "VcrBadgePlate",
        Ink = "Brand_jivisi_Ink",
        Size = new(3, 3),
        DirtyPrice = 44,
        WashedPrice = 54,
        RepairFee = 13,
        RepairedPrice = 77,
        Damage = "Заслонка кассетоприёмника сломана.",
        RepairTitle = "Мастер · Видеомагнитофон",
        RepairDetail = "Мастер заменит заслонку кассетоприёмника.",
        Repaired = "Заслонка кассетоприёмника заменена.",
        EnglishName = "VCR",
        EnglishDamage = "The tape slot flap is broken.",
        EnglishRepairDetail = "The repairer will replace the tape slot flap.",
    };

    internal static readonly RouteItem CrtMonitor = new()
    {
        Step = "ITM-120",
        PreviousVersion = 12,
        PreviousSlot = "AgentScripts/Fixtures/itm120-first-yard-v12.json",
        NeedsBackpack = true,
        Id = "crt-monitor-a",
        BrandId = "samsunduk",
        RunId = "00000007000000000000000000000001",
        Brand = "Самсундук",
        Housing = "CrtBezel",
        BrokenPart = "ConnectorCoverBroken",
        RepairedPart = "ConnectorCoverRepaired",
        LightLayer = "CrtDirtLight",
        HeavyLayer = "CrtDirtHeavy",
        Plate = "CrtBadgePlate",
        Ink = "Brand_samsunduk_Ink",
        Size = new(3, 3),
        DirtyPrice = 57,
        WashedPrice = 69,
        RepairFee = 16,
        RepairedPrice = 98,
        Damage = "Крышка разъёмов сломана.",
        RepairTitle = "Мастер · ЭЛТ-монитор",
        RepairDetail = "Мастер заменит сломанную крышку разъёмов.",
        Repaired = "Крышка разъёмов заменена.",
        EnglishName = "CRT monitor",
        EnglishDamage = "The connector cover is broken.",
        EnglishRepairDetail = "The repairer will replace the broken connector cover.",
    };

    internal static readonly RouteItem DesktopComputer = new()
    {
        Step = "ITM-130",
        PreviousVersion = 13,
        PreviousSlot = "AgentScripts/Fixtures/itm130-first-yard-v13.json",
        NeedsBackpack = true,
        Id = "desktop-computer-a",
        BrandId = "samsunduk",
        RunId = "00000007000000000000000000000001",
        Brand = "Самсундук",
        Housing = "DesktopHousing",
        BrokenPart = "SideCoverBroken",
        RepairedPart = "SideCoverRepaired",
        LightLayer = "DesktopDirtLight",
        HeavyLayer = "DesktopDirtHeavy",
        Plate = "DesktopBadgePlate",
        Ink = "Brand_samsunduk_Ink",
        Size = new(3, 3),
        DirtyPrice = 61,
        WashedPrice = 74,
        RepairFee = 17,
        RepairedPrice = 104,
        Damage = "Боковая крышка сломана.",
        RepairTitle = "Мастер · Системный блок",
        RepairDetail = "Мастер заменит сломанную боковую крышку.",
        Repaired = "Боковая крышка заменена.",
        EnglishName = "Desktop computer",
        EnglishDamage = "The side cover is broken.",
        EnglishRepairDetail = "The repairer will replace the broken side cover.",
    };

    internal static readonly RouteItem Boombox = new()
    {
        Step = "ITM-150",
        PreviousVersion = 14,
        PreviousSlot = "AgentScripts/Fixtures/itm150-first-yard-v14.json",
        NeedsBackpack = true,
        Id = "boombox-a",
        BrandId = "radioolly",
        RunId = "00000007000000000000000000000001",
        Brand = "Радиолли",
        Housing = "BoomboxHousing",
        BrokenPart = "AntennaBroken",
        RepairedPart = "AntennaIntact",
        LightLayer = "BoomboxDirtLight",
        HeavyLayer = "BoomboxDirtHeavy",
        Plate = "BoomboxBadgePlate",
        Ink = "Brand_radioolly_Ink",
        Size = new(3, 3),
        DirtyPrice = 47,
        WashedPrice = 58,
        RepairFee = 14,
        RepairedPrice = 82,
        Damage = "Антенна сломана.",
        RepairTitle = "Мастер · Стереомагнитола",
        RepairDetail = "Мастер заменит сломанную антенну.",
        Repaired = "Антенна заменена.",
        EnglishName = "Boombox",
        EnglishDamage = "The antenna is broken.",
        EnglishRepairDetail = "The repairer will replace the broken antenna.",
    };

    internal static readonly RouteItem Typewriter = new()
    {
        Step = "ITM-160",
        PreviousVersion = 15,
        PreviousSlot = "AgentScripts/Fixtures/itm160-first-yard-v15.json",
        NeedsBackpack = true,
        Id = "typewriter-a",
        BrandId = "seikol",
        RunId = "00000008000000000000000000000001",
        Brand = "Сейкол",
        Housing = "TypewriterHousing",
        BrokenPart = "CarriageLeverBroken",
        RepairedPart = "CarriageLeverIntact",
        LightLayer = "TypewriterDirtLight",
        HeavyLayer = "TypewriterDirtHeavy",
        Plate = "TypewriterBadgePlate",
        Ink = "Brand_seikol_Ink",
        Size = new(3, 3),
        DirtyPrice = 54,
        WashedPrice = 66,
        RepairFee = 13,
        RepairedPrice = 89,
        Damage = "Рычаг каретки сломан.",
        RepairTitle = "Мастер · Печатная машинка",
        RepairDetail = "Мастер заменит сломанный рычаг каретки.",
        Repaired = "Рычаг каретки заменён.",
        EnglishName = "Typewriter",
        EnglishDamage = "The carriage return lever is broken.",
        EnglishRepairDetail = "The repairer will replace the carriage return lever.",
    };

    internal static readonly RouteItem Speaker = new()
    {
        Step = "ITM-170",
        PreviousVersion = 16,
        PreviousSlot = "AgentScripts/Fixtures/itm170-first-yard-v16.json",
        NeedsBackpack = true,
        Id = "speaker-a",
        BrandId = "radioolly",
        RunId = "00000008000000000000000000000001",
        Brand = "Радиолли",
        Housing = "SpeakerHousing",
        BrokenPart = "GrilleTorn",
        RepairedPart = "GrilleIntact",
        LightLayer = "SpeakerDirtLight",
        HeavyLayer = "SpeakerDirtHeavy",
        Plate = "SpeakerBadgePlate",
        Ink = "Brand_radioolly_Ink",
        Size = new(3, 3),
        DirtyPrice = 36,
        WashedPrice = 44,
        RepairFee = 10,
        RepairedPrice = 60,
        Damage = "Ткань на решётке порвана.",
        RepairTitle = "Мастер · Акустическая колонка",
        RepairDetail = "Мастер заменит тканевую решётку.",
        Repaired = "Тканевая решётка заменена.",
        EnglishName = "Loudspeaker",
        EnglishDamage = "The grille cloth is torn.",
        EnglishRepairDetail = "The repairer will replace the cloth grille.",
    };

    internal static readonly RouteItem TvRemote = new()
    {
        Step = "ITM-180",
        PreviousVersion = 17,
        PreviousSlot = "AgentScripts/Fixtures/itm180-first-yard-v17.json",
        Id = "tv-remote-a",
        BrandId = "samsunduk",
        RunId = "00000008000000000000000000000001",
        Brand = "Самсундук",
        Housing = "RemoteHousing",
        BrokenPart = "RemoteBatteryWell",
        RepairedPart = "RemoteBatteryCover",
        LightLayer = "RemoteDirtLight",
        HeavyLayer = "RemoteDirtHeavy",
        Plate = "RemoteRearLabel",
        Ink = "Brand_samsunduk_Ink",
        Size = new(1, 2),
        DirtyPrice = 12,
        WashedPrice = 16,
        RepairFee = 5,
        RepairedPrice = 23,
        Damage = "Нет крышки батарейного отсека.",
        RepairTitle = "Мастер · Пульт телевизора",
        RepairDetail = "Мастер установит крышку батарейного отсека.",
        Repaired = "Крышка отсека установлена.",
        EnglishName = "TV remote",
        EnglishDamage = "The battery cover is missing.",
        EnglishRepairDetail = "The repairer will fit a battery cover.",
    };

    internal static readonly RouteItem AlarmClock = new()
    {
        Step = "ITM-190",
        PreviousVersion = 18,
        PreviousSlot = "AgentScripts/Fixtures/itm190-first-yard-v18.json",
        Id = "alarm-clock-a",
        BrandId = "budil",
        RunId = "00000008000000000000000000000001",
        Brand = "Будиль",
        Housing = "AlarmHousing",
        BrokenPart = "AlarmBrokenStem",
        RepairedPart = "AlarmReplacementBell",
        LightLayer = "AlarmDirtLight",
        HeavyLayer = "AlarmDirtHeavy",
        Plate = "AC_Dial",
        Ink = "Brand_budil_Ink",
        Size = new(2, 2),
        DirtyPrice = 12,
        WashedPrice = 18,
        RepairFee = 6,
        RepairedPrice = 27,
        Damage = "Второй звонок отломан.",
        RepairTitle = "Мастер · Будильник",
        RepairDetail = "Мастер установит второй звонок.",
        Repaired = "Второй звонок установлен.",
        EnglishName = "Alarm clock",
        EnglishDamage = "One bell has snapped off.",
        EnglishRepairDetail = "The repairer will fit a replacement bell.",
    };

    internal static readonly RouteItem WallClock = new()
    {
        Step = "ITM-200",
        PreviousVersion = 19,
        PreviousSlot = "AgentScripts/Fixtures/itm200-first-yard-v19.json",
        Id = "wall-clock-a",
        BrandId = "budil",
        RunId = "00000008000000000000000000000001",
        Brand = "Будиль",
        Housing = "WallClockHousing",
        BrokenPart = "ClockBrokenGlass",
        RepairedPart = "ClockReplacementGlass",
        LightLayer = "ClockDirtLight",
        HeavyLayer = "ClockDirtHeavy",
        Plate = "WallClockHousing",
        Ink = "Brand_budil_Ink",
        Size = new(3, 3),
        NeedsBackpack = true,
        DirtyPrice = 15,
        WashedPrice = 22,
        RepairFee = 8,
        RepairedPrice = 33,
        Damage = "Стекло треснуло.",
        RepairTitle = "Мастер · Настенные часы",
        RepairDetail = "Мастер заменит стекло циферблата.",
        Repaired = "Стекло заменено.",
        EnglishName = "Wall clock",
        EnglishDamage = "The glass is cracked.",
        EnglishRepairDetail = "The repairer will replace the dial glass.",
    };

    internal static readonly RouteItem DeskFan = new()
    {
        Step = "ITM-210",
        PreviousVersion = 20,
        PreviousSlot = "AgentScripts/Fixtures/itm210-first-yard-v20.json",
        Id = "desk-fan-a",
        BrandId = "shurup",
        RunId = "00000008000000000000000000000001",
        Brand = "Шуруп",
        Housing = "CR_Base",
        BrokenPart = "FanGrilleLoose",
        RepairedPart = "FanGrilleIntact",
        LightLayer = "FanDirtLight",
        HeavyLayer = "FanDirtHeavy",
        Plate = "FanBrandPlate",
        Ink = "Brand_shurup_Ink",
        Size = new(3, 3),
        NeedsBackpack = true,
        DirtyPrice = 18,
        WashedPrice = 26,
        RepairFee = 9,
        RepairedPrice = 38,
        Damage = "Верхнее крепление решётки сломано.",
        RepairTitle = "Мастер · Настольный вентилятор",
        RepairDetail = "Мастер заменит верхнее крепление решётки.",
        Repaired = "Крепление решётки заменено.",
        EnglishName = "Desk fan",
        EnglishDamage = "The upper grille clip is broken.",
        EnglishRepairDetail = "The repairer will replace the upper grille clip.",
    };

    internal static readonly RouteItem ElectricKettle = new()
    {
        Step = "ITM-220",
        PreviousVersion = 21,
        PreviousSlot = "AgentScripts/Fixtures/itm220-first-yard-v21.json",
        Id = "electric-kettle-a",
        BrandId = "samsunduk",
        RunId = "00000008000000000000000000000001",
        Brand = "Самсундук",
        Housing = "KettleHousing",
        BrokenPart = "KettleOpenLiner",
        RepairedPart = "KettleLid",
        LightLayer = "KettleDirtLight",
        HeavyLayer = "KettleDirtHeavy",
        Plate = "KettleBrandPlate",
        Ink = "Brand_samsunduk_Ink",
        Size = new(2, 2),
        DirtyPrice = 21,
        WashedPrice = 28,
        RepairFee = 8,
        RepairedPrice = 40,
        Damage = "Нет крышки.",
        RepairTitle = "Мастер · Электрочайник",
        RepairDetail = "Мастер установит крышку чайника.",
        Repaired = "Крышка установлена.",
        EnglishName = "Electric kettle",
        EnglishDamage = "The lid is missing.",
        EnglishRepairDetail = "The repairer will fit a kettle lid.",
    };

    internal static readonly RouteItem Toaster = new()
    {
        Step = "ITM-230",
        PreviousVersion = 22,
        PreviousSlot = "AgentScripts/Fixtures/itm230-first-yard-v22.json",
        Id = "toaster-a",
        BrandId = "samsunduk",
        RunId = "00000004000000000000000000000001",
        Brand = "Самсундук",
        Housing = "ToasterHousing",
        BrokenPart = "ToasterBrokenLever",
        RepairedPart = "ToasterLever",
        LightLayer = "ToasterDirtLight",
        HeavyLayer = "ToasterDirtHeavy",
        Plate = "ToasterBrandPlate",
        Ink = "Brand_samsunduk_Ink",
        Size = new(2, 2),
        DirtyPrice = 18,
        WashedPrice = 24,
        RepairFee = 7,
        RepairedPrice = 34,
        Damage = "Рычаг сломан.",
        RepairTitle = "Мастер · Тостер",
        RepairDetail = "Мастер заменит рычаг тостера.",
        Repaired = "Рычаг заменён.",
        EnglishName = "Toaster",
        EnglishDamage = "The lever is broken.",
        EnglishRepairDetail = "The repairer will replace the toaster lever.",
    };

    internal static readonly RouteItem TableBlender = new()
    {
        Step = "ITM-240",
        PreviousVersion = 23,
        PreviousSlot = "AgentScripts/Fixtures/itm240-first-yard-v23.json",
        Id = "table-blender-a",
        BrandId = "samsunduk",
        RunId = "00000004000000000000000000000001",
        Brand = "Самсундук",
        Housing = "BlenderBase",
        BrokenPart = "BlenderOpenJar",
        RepairedPart = "BlenderLid",
        LightLayer = "BlenderDirtLight",
        HeavyLayer = "BlenderDirtHeavy",
        Plate = "BlenderBrandPlate",
        Ink = "Brand_samsunduk_Ink",
        Size = new(2, 2),
        DirtyPrice = 24,
        WashedPrice = 32,
        RepairFee = 9,
        RepairedPrice = 46,
        Damage = "На чаше нет крышки.",
        RepairTitle = "Мастер · Настольный блендер",
        RepairDetail = "Мастер установит крышку чаши.",
        Repaired = "Крышка чаши установлена.",
        EnglishName = "Countertop blender",
        EnglishDamage = "The jar lid is missing.",
        EnglishRepairDetail = "The repairer will fit a jar lid.",
    };

    internal static readonly RouteItem EspressoMachine = new()
    {
        Step = "ITM-250",
        PreviousVersion = 24,
        PreviousSlot = "AgentScripts/Fixtures/itm250-first-yard-v24.json",
        NeedsBackpack = true,
        Id = "espresso-machine-a",
        BrandId = "samsunduk",
        RunId = "00000004000000000000000000000001",
        Brand = "Самсундук",
        Housing = "EspressoHousing",
        BrokenPart = "EspressoTrayRails",
        RepairedPart = "EspressoDripTray",
        LightLayer = "EspressoDirtLight",
        HeavyLayer = "EspressoDirtHeavy",
        Plate = "EspressoBrandPlate",
        Ink = "Brand_samsunduk_Ink",
        Size = new(3, 3),
        DirtyPrice = 37,
        WashedPrice = 48,
        RepairFee = 12,
        RepairedPrice = 70,
        Damage = "Не хватает поддона для капель.",
        RepairTitle = "Мастер · Кофеварка",
        RepairDetail = "Мастер установит поддон для капель.",
        Repaired = "Поддон установлен.",
        EnglishName = "Espresso machine",
        EnglishDamage = "The drip tray is missing.",
        EnglishRepairDetail = "The repairer will fit a drip tray.",
    };

    internal static readonly RouteItem LavaLamp = new()
    {
        Step = "ITM-260",
        PreviousVersion = 25,
        PreviousSlot = "AgentScripts/Fixtures/itm260-first-yard-v25.json",
        Id = "lava-lamp-a",
        BrandId = "lampochkin",
        RunId = "00000004000000000000000000000001",
        Brand = "Лампочкин",
        Housing = "LavaBase",
        BrokenPart = "LavaStopper",
        RepairedPart = "LavaCap",
        LightLayer = "LavaDirtLight",
        HeavyLayer = "LavaDirtHeavy",
        Plate = "LavaBrandPlate",
        Ink = "Lampochkin_Ink",
        Size = new(3, 1),
        DirtyPrice = 16,
        WashedPrice = 22,
        RepairFee = 7,
        RepairedPrice = 32,
        Damage = "Нет верхнего колпака.",
        RepairTitle = "Мастер · Лавовая лампа",
        RepairDetail = "Мастер установит верхний колпак.",
        Repaired = "Верхний колпак установлен.",
        EnglishName = "Lava lamp",
        EnglishDamage = "The top cap is missing.",
        EnglishRepairDetail = "The repairer will fit a top cap.",
    };

    internal static readonly RouteItem Toolbox = new()
    {
        Step = "ITM-270",
        PreviousVersion = 26,
        PreviousSlot = "AgentScripts/Fixtures/itm260-first-yard-v25.json",
        Id = "toolbox-a",
        BrandId = "shurup",
        RunId = "00000004000000000000000000000001",
        Brand = "Шуруп",
        Housing = "default",
        BrokenPart = "ToolboxLatchBroken",
        RepairedPart = "ToolboxLatchRepaired",
        Size = new(2, 1),
        DirtyPrice = 22,
        WashedPrice = 28,
        RepairFee = 6,
        RepairedPrice = 31,
        Damage = "Защёлка крышки сломана.",
        RepairTitle = "Мастер · Металлический ящик",
        RepairDetail = "Мастер заменит сломанную защёлку крышки.",
        Repaired = "Защёлка заменена.",
        EnglishName = "Metal toolbox",
        EnglishDamage = "The lid latch is broken.",
        EnglishRepairDetail = "The repairer will replace the broken lid latch.",
    };

    internal static readonly RouteItem Wrench = new()
    {
        Step = "ITM-280",
        PreviousVersion = 26,
        PreviousSlot = "AgentScripts/Fixtures/itm280-first-yard-v26.json",
        Id = "wrench-a",
        BrandId = "shurup",
        RunId = "00000004000000000000000000000001",
        Brand = "Шуруп",
        Housing = "WrenchBody",
        BrokenPart = "WrenchJawDamaged",
        RepairedPart = "WrenchJawRepaired",
        LightLayer = "WrenchDirtLight",
        HeavyLayer = "WrenchDirtHeavy",
        Plate = "Brand mount",
        Ink = "Brand mount",
        Size = new(1, 2),
        DirtyPrice = 7,
        WashedPrice = 11,
        RepairFee = 5,
        RepairedPrice = 18,
        Damage = "Губки ключа погнуты.",
        RepairTitle = "Мастер · Гаечный ключ",
        RepairDetail = "Мастер выправит губки ключа.",
        Repaired = "Губки ключа выправлены.",
        EnglishName = "Wrench",
        EnglishDamage = "The wrench jaws are bent.",
        EnglishRepairDetail = "The repairer will straighten the wrench jaws.",
    };

    internal static readonly RouteItem TireWrench = new()
    {
        Step = "ITM-290",
        PreviousVersion = 28,
        Id = "tire-wrench-a",
        RunId = "00000004000000000000000000000002",
        Brand = "Баллонный ключ",
        Size = new(1, 2),
        DirtyPrice = 14,
        EnglishName = "Wheel wrench",
        EnglishDamage = string.Empty,
    };

    internal static readonly RouteItem WoodenHammer = new()
    {
        Step = "ITM-300",
        PreviousVersion = 29,
        Id = "wooden-hammer-a",
        RunId = "00000004000000000000000000000003",
        Brand = "Молоток",
        Size = new(1, 2),
        DirtyPrice = 16,
        EnglishName = "Wooden hammer",
        EnglishDamage = string.Empty,
    };

    internal static readonly RouteItem BowSaw = new()
    {
        Step = "ITM-310",
        PreviousVersion = 30,
        Id = "bow-saw-a",
        RunId = "00000004000000000000000000000004",
        Brand = "Лучковая пила",
        Size = new(1, 2),
        DirtyPrice = 16,
        EnglishName = "Bow saw",
        EnglishDamage = string.Empty,
    };

    internal static readonly RouteItem Scissors = new()
    {
        Step = "ITM-320",
        PreviousVersion = 31,
        Id = "scissors-a",
        RunId = "00000004100000000000000000000004",
        Brand = "Ножницы",
        Damage = "Перекошен шарнир.",
        Size = new(1, 2),
        DirtyPrice = 10,
        EnglishName = "Scissors",
        EnglishDamage = "Bent hinge.",
    };

    internal static readonly RouteItem Padlock = new()
    {
        Step = "ITM-330",
        PreviousVersion = 32,
        Id = "padlock-a",
        RunId = "00000008000000000000000000000005",
        Brand = "Навесной замок",
        Damage = "Дужка не входит в гнездо.",
        Size = new(1, 1),
        DirtyPrice = 12,
        EnglishName = "Padlock",
        EnglishDamage = "The shackle misses its socket.",
    };

    internal static readonly RouteItem DuctTape = new()
    {
        Step = "ITM-340",
        PreviousVersion = 33,
        Id = "duct-tape-a",
        RunId = "00000008000000000000000000000006",
        Brand = "Рулон клейкой ленты",
        Damage = "Край рулона потёрт.",
        Size = new(1, 1),
        DirtyPrice = 5,
        EnglishName = "Roll of duct tape",
        EnglishDamage = "The edge of the roll is scuffed.",
    };

    internal static readonly RouteItem Fridge = new()
    {
        Step = "ITM-460",
        Id = "fridge-a",
        RunId = "00000027000000000000000000000007", // Expedition 3, seed 3066.
        BrandId = "samsunduk",
        Brand = "Самсундук",
        Size = new(2, 4),
        NeedsBackpack = true
    };

    internal static readonly RouteItem Oven = new()
    {
        Step = "ITM-470",
        Id = "oven-a",
        RunId = "00000001000000000000000000000007", // Expedition 3, seed 3028.
        BrandId = "samsunduk",
        Brand = "Самсундук",
        Size = new(3, 4),
        NeedsBackpack = true
    };

    internal static readonly RouteItem Washer = new()
    {
        Step = "ITM-480",
        Id = "washer-a",
        RunId = "0000000d000000000000000000000007", // Expedition 3, seed 3040.
        BrandId = "samsunduk",
        Brand = "Самсундук",
        Size = new(3, 4),
        NeedsBackpack = true
    };

    internal static readonly RouteItem Lamp = new()
    {
        Step = "ITM-500",
        Id = "desk-lamp-a",
        RunId = "00000006000000000000000000000007", // Workshop seed 3033.
        BrandId = "lampochkin",
        Brand = "Лампочкин",
        Size = new(2, 2),
        DirtyPrice = 34
    };

    internal static readonly RouteItem Generator = new()
    {
        Step = "ITM-490",
        Id = "generator-a",
        RunId = "0000000c000000000000000000000007", // Expedition 3, seed 3039.
        BrandId = "samsunduk",
        Brand = "Самсундук",
        Size = new(4, 3),
        NeedsBackpack = true
    };

    internal static readonly RouteItem VintageCRT = new()
    {
        Step = "ITM-110",
        Id = "vintage-crt-a",
        RunId = "00000040000000000000000000000007", // Expedition 3, seed 3091.
        BrandId = "nasvyasi",
        Brand = "На связи",
        Size = new(4, 3),
        NeedsBackpack = true
    };

    internal static readonly RouteItem GasCan = new()
    {
        Step = "ITM-450",
        Id = "gas-can-a",
        RunId = "00000015000000000000000000000007", // Workshop seed 3048.
        Brand = "Канистра",
        Size = new(2, 2),
        DirtyPrice = 16
    };

    internal static readonly RouteItem Lighter = new()
    {
        Step = "ITM-450",
        Id = "lighter-a",
        RunId = "00000015000000000000000000000007",
        Brand = "Зажигалка",
        Size = new(1, 1),
        DirtyPrice = 8
    };

    internal static readonly RouteItem Extinguisher = new()
    {
        Step = "ITM-440",
        Id = "fire-extinguisher-a",
        RunId = "00000002000000000000000000000007", // Expedition 3, workshop seed 3029.
        Brand = "Огнетушитель",
        Size = new(1, 2),
        DirtyPrice = 16
    };

    internal static readonly RouteItem SprayPaint = new()
    {
        Step = "ITM-350",
        PreviousVersion = 34,
        Id = "spray-paint-ochre",
        RunId = "00000008000000000000000000000007",
        Brand = "Баллончик краски (охра)",
        Damage = "Колпачок потёрт.",
        Size = new(1, 1),
        DirtyPrice = 8,
        EnglishName = "Spray paint (ochre)",
        EnglishDamage = "The cap is scuffed.",
    };

    internal static readonly RouteItem CoffeeTin = new()
    {
        Step = "ITM-360",
        PreviousVersion = 35,
        Id = "coffee-tin-a",
        RunId = "00000008000000000000000000000007",
        Brand = "Кофейная банка",
        Damage = "На крышке вмятина.",
        Size = new(1, 1),
        DirtyPrice = 6,
        EnglishName = "Coffee tin",
        EnglishDamage = "The lid is dented.",
    };

    internal static readonly RouteItem CeramicMug = new()
    {
        Step = "ITM-370",
        PreviousVersion = 36,
        Id = "ceramic-mug-a",
        RunId = "00000008000000000000000000000007",
        Brand = "Керамическая кружка",
        Damage = "На ободке скол.",
        Size = new(1, 1),
        DirtyPrice = 6,
        EnglishName = "Ceramic mug",
        EnglishDamage = "The rim is chipped.",
    };

    internal static readonly RouteItem RolyPolyDoll = new()
    {
        Step = "ITM-380",
        PreviousVersion = 37,
        Id = "roly-poly-doll-a",
        RunId = "00000008000000000000000000000007",
        Brand = "Неваляшка",
        Damage = "Краска на корпусе потёрлась.",
        Size = new(1, 1),
        DirtyPrice = 6,
        EnglishName = "Roly-poly doll",
        EnglishDamage = "The paint is scuffed.",
    };

    internal static readonly RouteItem SpringToyIntact = new()
    {
        Step = "ITM-390",
        PreviousVersion = 38,
        Id = "spring-toy-a",
        RunId = "00000008000000000000000000000007",
        Brand = "Игрушка-пружинка",
        Damage = "Витки расправляются.",
        Size = new(1, 1),
        DirtyPrice = 8,
        EnglishName = "Spring toy",
        EnglishDamage = "The coils spring back.",
    };

    internal static readonly RouteItem SpringToyCrushed = new()
    {
        Step = "ITM-390",
        PreviousVersion = 38,
        Id = "spring-toy-crushed",
        RunId = "00000008000000000000000000000007",
        Brand = "Игрушка-пружинка",
        Damage = "Несколько витков смяты.",
        Size = new(1, 1),
        DirtyPrice = 5,
        EnglishName = "Spring toy",
        EnglishDamage = "Several coils are crushed.",
    };

    internal static readonly RouteItem TeddyBear = new()
    {
        Step = "ITM-400",
        PreviousVersion = 39,
        Id = "teddy-bear-a",
        RunId = "00000008000000000000000000000007",
        Brand = "Плюшевый медведь",
        Damage = "Шов на спине, лапы испачканы.",
        Size = new(1, 1),
        DirtyPrice = 6,
        EnglishName = "Teddy bear",
        EnglishDamage = "A seam on the back and dirt on the paws.",
    };

    private const int YardVersion = 42;
    private const int StandardFinds = 68;
    private const int BackpackCost = 45;
    private const int StartingCash = 20;
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.ItemRoute.Environment";
    private const string Exposure = "AgentScripts/Fixtures/i190-trader-start.json";
    private const string PriorYard = "AgentScripts/Fixtures/i110-pile-measurement.json";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Prepare(RouteItem item, string phase)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || phase is not ("route" or "light" or "legacy" or "previous" or "en" or "waist") ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Prepare an isolated fixture in Edit Mode.");

        if (SessionState.GetString(RestoreKey, "") == "")
            SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
            {
                Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
                AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            }));

        var folder = Path.GetFullPath($"{item.Output}/{phase}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var slot = Path.Combine(folder, "slot.json");
        if (phase is "legacy" or "previous")
            File.Copy(phase == "previous" ? (item.PreviousSlot ?? throw new InvalidOperationException("No previous fixture for this item.")) : PriorYard, slot);
        else
        {
            var data = Read(Exposure);
            var currentFixture = Read("AgentScripts/Fixtures/gp010-ContainerSearch.json");
            data["format"] = currentFixture["format"].DeepClone();
            foreach (var field in currentFixture.Properties().Where(p => p.Name.StartsWith("debt", StringComparison.Ordinal)))
                data[field.Name] = field.Value.DeepClone();
            data.Remove("heldRotated");
            data["heldQuarterTurns"] = 0;
            data["homePaint"] = new JArray();
            data["washerLoad"] = new JArray();
            data["learnedSkills"] = new JArray();
            if (item == Lamp || item == Extinguisher || item == GasCan || item == Lighter || item == Fridge || item == Oven || item == Washer || item == Generator || item == VintageCRT)
                data["story"] = 7;
            data["runId"] = item.RunId;
            data["expedition"] = phase == "light" ? 1 : 2;
            data["location"] = (int)(phase == "en" && item != RetroMobile ? RunLocation.Trader : RunLocation.Home);
            data["cash"] = StartingCash + (item.NeedsBackpack && phase == "route" ? BackpackCost : 0);
            data["hasBackpack"] = false;
            data["hasSold"] = true;
            data["home"] = phase == "en" ? new JArray(new JObject
            {
                ["key"] = item.Id, ["expedition"] = 1, ["brandId"] = item.BrandId, ["work"] = item.RepairFee > 0 ? 1 : 0
            }) : new JArray();
            data["quests"] = new JArray(new JObject { ["id"] = "trader-turntable", ["acceptedExpedition"] = 1 });
            data["contacts"] = new JArray("repairer");
            var payload = data.ToString(Formatting.None);
            using var sha = SHA256.Create();
            File.WriteAllText(slot, new JObject
            {
                ["payload"] = payload,
                ["checksum"] = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(payload)))
            }.ToString(Formatting.None));
        }
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, phase == "en" ? "en" : "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder, phase };
    }

    public static void Restore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before restoring settings.");
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved == "")
            return;
        var previous = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SaveDir, previous[0]);
        Environment.SetEnvironmentVariable(Locale, previous[1]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous[2])
            ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous[2]);
        SessionState.EraseString(RestoreKey);
    }

    public static async Task<object> Run(RouteItem item, string phase)
    {
        var id = item.Id;
        var isMobile = item == RetroMobile;
        var canRepair = item.RepairFee > 0;
        var canPaint = item == SprayPaint;
        var canFoam = item == Extinguisher;
        var oversized = item == Fridge || item == Oven || item == Washer || item == Generator || item == VintageCRT;
        var workshop = item == Lamp || canFoam || item == GasCan || item == Lighter || oversized;
        var salePrice = canRepair ? item.RepairedPrice : item.DirtyPrice;
        var repairedCash = StartingCash - item.RepairFee;
        var soldCash = repairedCash + salePrice;
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null || phase is not ("route" or "resume" or "light" or "legacy" or "previous" or "en" or "waist") ||
            !folder.StartsWith(Path.GetFullPath(item.Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Use an isolated {item.Step} slot in Play Mode.");

        var slot = Path.Combine(folder, "slot.json");
        var checks = new List<string>();
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var input = settings.editorInputBehaviorInPlayMode;
        var oldKeyboard = Keyboard.current;
        var oldMouse = Mouse.current;
        var isolatedDevices = Array.Empty<InputDevice>();
        Keyboard keyboard = null;
        Mouse mouse = null;
        var started = 0;

        try
        {
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            isolatedDevices = InputSystem.devices.Where(device => device.enabled && device is (Keyboard or Mouse)).ToArray();
            foreach (var device in isolatedDevices)
                InputSystem.DisableDevice(device);
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            keyboard.MakeCurrent();
            mouse.MakeCurrent();
            started = Time.frameCount;
            Check(isolatedDevices.All(device => !device.enabled) && keyboard.enabled && mouse.enabled,
                $"Virtual input is enabled and {isolatedDevices.Length} existing keyboard/mouse devices are muted in Input System.");

            if (oversized && phase == "resume")
            {
                var yard = await SearchReady();
                var loaded = State(yard);
                var appliance = FindItem(yard, id);
                var saved = Read(slot)["world"].Single(row => (string)row["key"] == id);
                if (item == Washer)
                {
                    var hatch = appliance.transform.Find("Housing/Door");
                    var reference = AssetDatabase.LoadAssetAtPath<GameObject>(
                        "Assets/TrashHunter/Content/Models/Items/Washer/Prefabs/Washer.prefab");
                    Check(hatch.localRotation == reference.transform.Find("Housing/Door").localRotation,
                        "Washer hatch is closed on resume");
                }
                Check(loaded.Error == null && loaded.RecoveryNotice == null && loaded.HasBackpack &&
                    loaded.HeldItemId == null && !loaded.Bag.TryGetPlacement(id, out _) && !(bool)saved["packed"],
                    "The same unpacked appliance remains in the expedition");
                Check(appliance.gameObject.activeInHierarchy && (string)saved["brandId"] == item.BrandId &&
                    Vector3.Distance(appliance.transform.position, saved["position"].ToObject<Vector3>()) < .02f &&
                    Quaternion.Angle(appliance.transform.rotation, saved["rotation"].ToObject<Quaternion>()) < .2f,
                    "Restored the saved appliance pose and brand");
                await Tap(Key.Enter);
                Check(!Object.FindAnyObjectByType<SearchHud>().Expedition.gameObject.activeSelf &&
                    appliance.GetComponent<BoxCollider>().enabled, "Continued search with physical appliance");
                return Report();
            }

            if (phase is "legacy" or "previous")
            {
                var oldSearch = await SearchReady();
                var oldState = State(oldSearch);
                var oldVersion = phase == "previous" ? item.PreviousVersion : 2;
                var saved = Read(slot);
                var savedIds = saved["world"].Select(row => (string)row["key"]).ToHashSet();
                Check((int)saved["pileGeneratorVersion"] == oldVersion &&
                    oldState.Expedition == (int)saved["expedition"] && oldState.Error == null && oldState.RecoveryNotice == null,
                    $"The saved version-{oldVersion} search opens through Startup.");
                var sceneItems = (SearchItem[])Field(oldSearch, "items");
                Check(sceneItems.Where(view => oldState.TryGetPose(view.Id, out _)).Select(view => view.Id).ToHashSet().SetEquals(savedIds) &&
                    sceneItems.Where(view => !savedIds.Contains(view.Id)).All(view => !view.gameObject.activeSelf),
                    "The earlier layout retains its saved IDs and omits newly introduced finds.");
                await Tap(Key.Enter);
                Check(!Object.FindAnyObjectByType<SearchHud>().Expedition.gameObject.activeSelf, "Continue closes the old search overlay.");
                return Report();
            }

            var sceneName = phase == "resume" || phase == "en" && !isMobile ? "Trader" : "Home";
            var session = await SettlementReady(sceneName);
            var state = (GameState)Field(session, "state");
            if (workshop)
                await Frames(6);
            await Tap(Key.Enter);
            if (sceneName == "Trader") await UseTrader("traderCounterTop");
            if (workshop)
                Check(Field(session, "mode").ToString() == sceneName,
                    $"Startup Enter opens {sceneName} stock with the virtual keyboard.");
            Check(state.Error == null && state.RecoveryNotice == null, "Startup loads the isolated slot normally.");

            if (phase == "en")
            {
                if (isMobile)
                {
                    await Tap(Key.B);
                    await Tap(Key.Q);
                    TextIncludes("Old mobile phone", "The phone has no power.",
                        "Residents passed this phone from one entrance to the next for their duty shifts.");
                    return Report("route");
                }
                await Tap(Key.Enter);
                TextIncludes(item.EnglishName, item.EnglishDamage);
                if (canRepair)
                {
                    await Tap(Key.M);
                    TextIncludes("Repairer · " + item.EnglishName, item.EnglishRepairDetail);
                }
                await Tap(Key.Escape);
                Check(state.Balance == StartingCash && !Flag(state.Home.Single(), "IsRepaired"),
                    "Reading the English offer leaves the balance and item state unchanged.");
                return Report();
            }

            if (phase == "resume")
            {
                Check(state.Balance == repairedCash && state.Home.Single() is { expedition: 3 } restored && restored.key == id &&
                    string.Equals((string)Field(restored, "brandId") ?? "", item.BrandId ?? "", StringComparison.Ordinal) &&
                    Flag(restored, "IsRepaired") == canRepair && !Flag(restored, "IsDirty") && state.Quote(restored).Price == salePrice,
                    $"A fresh Play session restores the same item, condition and brand at {salePrice} rubles.");
                await Tap(Key.Enter);
                if (workshop)
                    Check(Counter(session) != null, $"Resume Enter opens the offer. Mode: {Field(session, "mode")}.");
                View(Counter(session), false, false, canRepair);
                if (item == LavaLamp)
                {
                    await Capture($"{id}-counter");
                    await CheckLavaMotion(Counter(session));
                }
                if (!canRepair)
                {
                    TextIncludes(SaleName(), item.Damage ?? string.Empty, $"{salePrice} ₽");
                    if (item == VhsTape || item == TireWrench || item == WoodenHammer || item == BowSaw)
                        await Capture($"{id}-counter");
                }
                await Tap(Key.Escape);
                await UseTrader("traderExit");
                session = await SettlementReady("Home");
                if (canPaint)
                {
                    var savedPaint = Read(slot)["homePaint"].ToArray();
                    Check(savedPaint.Length > 2 && savedPaint.All(mark => (int)mark["color"] == 1) &&
                        PaintMeshes().Sum(mesh => mesh.sharedMesh.vertexCount) == savedPaint.Length * 25,
                        "A new Play session restores the same ochre painting vertices at home.");
                }
                await Tap(Key.B);
                View(Bench(session), false, false, canRepair);
                if (item == LavaLamp)
                    await CheckLavaMotion(Bench(session));
                TextIncludes(item.Brand ?? "VHS-кассета", canRepair ? item.Repaired : item.Damage ?? string.Empty);
                if (canRepair)
                    await Capture($"{id}-repaired-bench");
                await Tap(Key.Q);
                if (item == TvRemote)
                    await ViewRemoteBack(session);
                await CloseUp();
                await Capture(canRepair ? $"{id}-repaired-detail" : $"{id}-bench-detail");
                if (item == LavaLamp)
                {
                    var light = Bench(session).GetComponentInChildren<Light>();
                    light.enabled = false;
                    try
                    {
                        await Capture($"{id}-repaired-detail-bulb-off");
                    }
                    finally
                    {
                        light.enabled = true;
                    }
                }
                await Tap(Key.Q);
                await Tap(Key.Escape);
                await Tap(Key.T);
                session = await SettlementReady("Trader");
                await UseTrader("traderCounterTop");
                if (canFoam)
                {
                    Check(GameObject.Find("Surface foam") == null, "No temporary foam follows the player to the trader.");
                    await Tap(Key.R);
                    await CheckFoam((SearchPlayer)Field(session, "player"), "Trader");
                    await UseTrader("traderCounterTop");
                }
                if (item == SpringToyIntact)
                    CheckSpringSaleTable(session, state);
                await Tap(Key.Enter);
                var displayed = Counter(session);
                View(displayed, false, false, canRepair);
                await Tap(Key.Enter);
                if (item == LavaLamp)
                    Check(!displayed.GetComponentInChildren<Light>(true).isActiveAndEnabled,
                        "The light goes out when the sold lava lamp leaves the counter.");
                Check(state.Home.Count == 0 && state.Balance == soldCash && (int)Read(slot)["cash"] == soldCash &&
                    !Read(slot)["home"].Any(), $"Sale pays {salePrice} rubles exactly once and persists the empty stock.");
                if (canFoam)
                    Check(!Read(slot)["homePaint"].Any(), "The sale persists no foam or paint.");
                if (item == GasCan)
                    await CheckFire(session, state);
                if (canPaint || canFoam)
                    await PaintOtherColorsAtHome(session, state);
                return Report();
            }

            if (item.NeedsBackpack && phase == "route")
            {
                Check(!state.HasBackpack && state.Bag.Height == BagInventory.Rows,
                    "The checkpoint begins with the waist bag.");
                await Tap(Key.T);
                await SettlementReady("Trader");
                await UseTrader("traderCounterTop");
                await Tap(Key.K);
                await Tap(Key.Enter);
                Check(state.HasBackpack && state.Bag.Height == BagInventory.BackpackRows &&
                    state.Balance == StartingCash && (bool)Read(slot)["hasBackpack"],
                    "The usual trader purchase enables and persists the 6 by 6 backpack.");
                await UseTrader("traderExit");
                await SettlementReady("Home");
            }
            Check(state.AtHome && state.Home.Count == 0 && state.Balance == StartingCash, "The starting checkpoint has empty stock and repair funds.");
            await Tap(workshop ? Key.V : Key.E);
            var search = await SearchReady();
            var view = FindItem(search, id);
            var player = (SearchPlayer)Field(search, "player");
            var hud = Object.FindAnyObjectByType<SearchHud>();
            var snapshot = Read(slot);
            var world = snapshot["world"];
            var find = world.Single(row => (string)row["key"] == id);
            var shape = item == RolyPolyDoll ? (Collider)view.GetComponent<CapsuleCollider>() : view.GetComponent<BoxCollider>();
            var heavy = phase is "route" or "waist";
            if (workshop)
            {
                var dimensions = item == Lamp ? new Vector3(.262f, .448f, .4216f) :
                    item == Generator ? new Vector3(.808f, .5555f, .44f) :
                    item == VintageCRT ? new Vector3(.476f, .641f, .331f) :
                    item == Washer ? new Vector3(.68976f, .86879f, .72618f) :
                    item == Oven ? new Vector3(.80279f, .79449f, .61418f) :
                    item == Fridge ? new Vector3(.70827f, 1.62995f, .67258f) :
                    item == GasCan ? new Vector3(.302f, .48f, .182f) :
                    item == Lighter ? Vector3.one * .08f : new Vector3(.20106f, .45262f, .11804f);
                Check((bool)snapshot["secondYard"] && (int)snapshot["pileGeneratorVersion"] == (item == VintageCRT ? 42 : 41) &&
                    (int)snapshot["goodsCount"] == 12 && string.IsNullOrEmpty((string)find["package"]) &&
                    Vector3.Distance(((BoxCollider)shape).size, dimensions) < .001f,
                    $"Workshop profile {(item == VintageCRT ? 42 : 41)} yields loose {id} with the expected dimensions.");
                player.Place((Transform)Field(search, "outside"));
                await Frames();
                if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
            }
            else if (isMobile)
            {
                Check((int)snapshot["pileGeneratorVersion"] == 42 && !(bool)snapshot["secondYard"] &&
                    (int)snapshot["goodsCount"] == 10 && string.IsNullOrEmpty((string)find["package"]) &&
                    Vector3.Distance(((BoxCollider)shape).size, new Vector3(.048f, .198f, .054f)) < .001f,
                    "The first-yard draw yields a loose phone with a body-only collider.");
            }
            else
                Check((int)snapshot["pileGeneratorVersion"] == YardVersion && world.Count() == StandardFinds + 1 &&
                    world.Select(row => (string)row["key"]).Distinct().Count() == world.Count(),
                    $"The first yard generates {world.Count()} distinct IDs in version {YardVersion}, including the story tag.");
            Check((int)find["dirt"] == (canRepair ? (heavy ? 2 : 1) : 0) &&
                ((string)find["brandId"] ?? "") == (item.BrandId ?? "") &&
                shape.enabled && !view.GetComponent<Rigidbody>().isKinematic,
                "The physical find restores its catalog state and has an enabled rigid collider.");
            View(view.gameObject, canRepair, canRepair && heavy, false);
            if (item == CassettePlayer)
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"],
                    "The cassette player is loose first-yard loot.");
            if (item == RotaryPhone)
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"],
                    "The rotary phone is loose first-yard loot.");
            if (item == VhsTape)
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    Vector3.Distance(view.GetComponent<BoxCollider>().size, new Vector3(.187f, .0254f, .103f)) < .001f,
                    "The VHS tape is loose first-yard loot with a full-size cassette collider.");
            if (item == Vcr)
            {
                var tape = FindItem(search, VhsTape.Id);
                var deckSize = view.GetComponent<BoxCollider>().size;
                var tapeSize = tape.GetComponent<BoxCollider>().size;
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    tape.gameObject.activeInHierarchy && tape.GetComponent<BoxCollider>().enabled &&
                    Vector3.Distance(deckSize, new Vector3(.430f, .0925f, .346f)) < .001f &&
                    Mathf.Abs(tapeSize.x - .187f) < .001f,
                    "The deck and the standalone tape are loose first-yard finds at their distinct full sizes.");
            }
            if (item == CrtMonitor)
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    Vector3.Distance(view.GetComponent<BoxCollider>().size, new Vector3(.440f, .5004f, .473f)) < .001f,
                    "The monitor is loose first-yard loot with a full-size collider including its stand.");

            if (item == DesktopComputer)
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    Vector3.Distance(view.GetComponent<BoxCollider>().size, new Vector3(.451f, .1429f, .4478f)) < .001f,
                    "The desktop computer is loose first-yard loot with a measured case collider.");

            if (item == Boombox)
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    Vector3.Distance(view.GetComponent<BoxCollider>().size, new Vector3(.62f, .36f, .16f)) < .001f,
                    "The boombox is loose first-yard loot with a measured case collider.");

            if (item == Typewriter)
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    Vector3.Distance(view.GetComponent<BoxCollider>().size, new Vector3(.4405f, .385f, .33875f)) < .001f,
                    "The typewriter is loose first-yard loot with a measured full-size collider.");

            if (item == Speaker)
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    Vector3.Distance(view.GetComponent<BoxCollider>().size, new Vector3(.360f, .360f, .2193f)) < .001f,
                    "The speaker is loose first-yard loot with a measured full-size collider.");

            if (item == TvRemote)
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    Vector3.Distance(view.GetComponent<BoxCollider>().size, new Vector3(.051f, .025f, .180f)) < .0005f,
                    "The remote is loose first-yard loot with a measured full-size collider.");

            if (item == AlarmClock)
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    Vector3.Distance(view.GetComponent<BoxCollider>().size, new Vector3(.103f, .158f, .074f)) < .0005f,
                    "The alarm clock is loose first-yard loot with a measured full-size collider.");

            if (item == WallClock)
            {
                var clockSize = view.GetComponent<BoxCollider>().size;
                var alarmSize = FindItem(search, AlarmClock.Id).GetComponent<BoxCollider>().size;
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    Vector3.Distance(clockSize, new Vector3(.306f, .306f, .045f)) < .0005f &&
                    clockSize.x > 2.5f * alarmSize.x && clockSize.z < alarmSize.z,
                    "The loose first-yard wall clock is wide and thin beside the alarm clock.");
            }

            if (item == DeskFan)
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    Vector3.Distance(view.GetComponent<BoxCollider>().size, new Vector3(.282f, .348f, .220f)) < .0005f,
                    "The compact fan is loose first-yard loot with a collider enclosing both grille states.");

            if (item == ElectricKettle)
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    Vector3.Distance(view.GetComponent<BoxCollider>().size, new Vector3(.215f, .244f, .159f)) < .0005f,
                    "The kettle is loose first-yard loot with a measured collider.");

            if (item == Toaster)
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    Vector3.Distance(view.GetComponent<BoxCollider>().size, new Vector3(.140f, .177f, .293f)) < .0005f,
                    "The toaster is loose first-yard loot with a measured collider.");

            if (item == TableBlender)
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    Vector3.Distance(view.GetComponent<BoxCollider>().size, new Vector3(.178f, .349f, .146f)) < .0005f,
                    "The blender is loose first-yard loot with a collider enclosing the fitted lid.");

            if (item == EspressoMachine)
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    Vector3.Distance(view.GetComponent<BoxCollider>().size, new Vector3(.338f, .4124f, .5494f)) < .0005f,
                    "The espresso machine is loose first-yard loot at full scale.");

            if (item == LavaLamp)
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    Vector3.Distance(view.GetComponent<BoxCollider>().size, new Vector3(.148f, .432f, .148f)) < .0005f,
                    "The lava lamp is loose first-yard loot at full scale.");

            if (item == Scissors)
            {
                var collider = view.GetComponent<BoxCollider>();
                var expectedSize = new Vector3(.19568f, .02944f, .10713f);
                Check(string.IsNullOrEmpty((string)find["package"]) &&
                    Vector3.Distance(collider.size, expectedSize) < .001f,
                    "The scissors spawn loose with a collider fitted to the bent model.");
            }

            if (item == Padlock || item == DuctTape || item == CoffeeTin || item == CeramicMug || item == RolyPolyDoll || item == TeddyBear)
            {
                var catalogType = typeof(SearchSession).Assembly.GetType("TrashHunter.LootCatalog");
                var catalog = catalogType.GetMethod("Load").Invoke(null, null);
                var firstYard = catalogType.GetMethod("FirstYardKeys", Members);
                var introduced = item.PreviousVersion + 1;
                var before = (IEnumerable<string>)firstYard.Invoke(catalog, new object[] { item.PreviousVersion });
                var current = (IEnumerable<string>)firstYard.Invoke(catalog, new object[] { introduced });
                var secondYard = (HashSet<string>)catalogType.GetProperty("SecondYardKeys").GetValue(catalog);
                Check(current.Except(before).SequenceEqual(new[] { id }) && !before.Except(current).Any() &&
                    !secondYard.Contains(id), $"The first yard adds only {id} in version {introduced}.");
                var size = item == Padlock ? new Vector3(.043482f, .064162f, .024355f)
                    : item == DuctTape ? new Vector3(.096f, .048f, .096f)
                    : item == CoffeeTin ? new Vector3(.081f, .125f, .081f)
                    : item == CeramicMug ? new Vector3(.12483f, .100f, .080f)
                    : item == TeddyBear ? new Vector3(.19283f, .230f, .18373f)
                    : new Vector3(.142f, .2439f, .125f);
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    Vector3.Distance(view.GetComponent<BoxCollider>().size, size) < .0005f,
                    $"The {item.EnglishName} is loose first-yard loot with a fitted collider.");
            }

            var isSpring = item == SpringToyIntact || item == SpringToyCrushed;
            if (isSpring)
            {
                var catalogType = typeof(SearchSession).Assembly.GetType("TrashHunter.LootCatalog");
                var catalog = catalogType.GetMethod("Load").Invoke(null, null);
                var firstYard = catalogType.GetMethod("FirstYardKeys", Members);
                var before = ((IEnumerable<string>)firstYard.Invoke(catalog, new object[] { 38 })).ToHashSet();
                var current = ((IEnumerable<string>)firstYard.Invoke(catalog, new object[] { 39 })).ToHashSet();
                var secondYard = (HashSet<string>)catalogType.GetProperty("SecondYardKeys").GetValue(catalog);
                var springIds = new[] { SpringToyIntact.Id, SpringToyCrushed.Id };
                Check(current.Except(before).ToHashSet().SetEquals(springIds) && before.IsSubsetOf(current) &&
                    !secondYard.Overlaps(springIds) && Read(slot)["world"].Count(row =>
                        springIds.Contains((string)row["key"]) && string.IsNullOrEmpty((string)row["package"])) == 2,
                    "Version 39 adds both loose spring conditions only to the first yard.");
                var crushedView = FindItem(search, SpringToyCrushed.Id);
                var intactView = FindItem(search, SpringToyIntact.Id);
                Check(crushedView.GetComponent<BoxCollider>().size.z > intactView.GetComponent<BoxCollider>().size.z + .025f &&
                    Mathf.Abs(intactView.GetComponent<BoxCollider>().size.x - .22310f) < .001f,
                    "The fitted colliders enclose the intact outline and the bowed crushed mesh.");
            }

            if (item == BowSaw)
                Check(string.IsNullOrEmpty((string)find["package"]) &&
                    Vector3.Distance(view.GetComponent<BoxCollider>().size, new Vector3(.358f, .175f, .016f)) < .001f &&
                    view.GetComponent<LootVisualState>() == null,
                    "The bow saw is loose loot with a full frame-and-handle collider and no repair state.");

            if (item == TireWrench || item == WoodenHammer)
                Check(string.IsNullOrEmpty((string)find["package"]) && !(bool)snapshot["secondYard"] &&
                    Vector3.Distance(view.GetComponent<BoxCollider>().size, item == WoodenHammer ? new Vector3(.112f, .280f, .024f) : new Vector3(.35f, .02913f, .08383f)) < .002f &&
                    view.GetComponentInChildren<ItemBrandMount>(true) == null && view.GetComponent<LootVisualState>() == null,
                    $"The {item.EnglishName} is a loose unbranded find with no repair or dirt state.");

            Check(Resources.Load<Sprite>("LootIcons/" + id) != null, "The item uses its own inventory sprite.");
            var entrance = player.transform.position;
            await Tap(Key.E);
            Check(Vector3.Distance(entrance, player.transform.position) > .5f, "Normal E enters the pile.");
            var inside = player.transform.position;
            await MoveKeys(Key.A, 14);
            Check(Vector3.Distance(inside, player.transform.position) > .15f, "The player can move away from the entry landing.");
            if (!heavy)
                return Report();
            if ((item == TvRemote || item == AlarmClock || item == WallClock || item == DeskFan || item == ElectricKettle || item == Toaster || item == TableBlender || item == EspressoMachine || item == LavaLamp) && inside.x - player.transform.position.x < .42f)
                await MoveKeys(Key.A, 8);
            if (phase == "route" && !workshop && !isMobile)
                CheckSeeds(search);
            var aim = FindAim(player.ViewCamera.transform.position, shape);
            // Movement is camera-relative: face the target before approaching it.
            // Turning does not change ray visibility, but changes where W takes us.
            if (!aim.HasValue)
            {
                var toTarget = shape.bounds.center - player.ViewCamera.transform.position;
                var yaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
                var pitch = Mathf.Atan2(-toTarget.y, new Vector2(toTarget.x, toTarget.z).magnitude) * Mathf.Rad2Deg;
                await AimAt(player, player.ViewCamera.transform.position + Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward);
                aim = FindAim(player.ViewCamera.transform.position, shape);
            }
            // Walk along the left aisle until nearby finds no longer obscure the target.
            for (var step = 0; !aim.HasValue && step < 8; step++)
            {
                await MoveKeys(Key.W, 12);
                aim = FindAim(player.ViewCamera.transform.position, shape);
            }
            // Nearby loot can hide small finds from the left aisle.
            // Test visibility while sidestepping through the container.
            if (item == DuctTape || item == CeramicMug || item == RolyPolyDoll || item == TeddyBear || isSpring || canPaint || item == Lighter || isMobile)
            {
                for (var direction = 0; !aim.HasValue && direction < 2; direction++)
                {
                    var key = direction == 0 ? Key.A : Key.D;
                    for (var step = 0; !aim.HasValue && step < 12; step++)
                    {
                        await MoveKeys(key, 6);
                        aim = FindAim(player.ViewCamera.transform.position, shape);
                    }
                    if (!aim.HasValue)
                        await MoveKeys(direction == 0 ? Key.D : Key.A, 72);
                }
            }
            var aimDiagnostics = aim.HasValue ? "" : DescribeAimFailure(player, shape);
            Check(aim.HasValue, $"The generated find can be reached from inside the container.{aimDiagnostics}");
            await AimAt(player, aim.Value);
            // Thin finds can settle between the visibility probe and the next physics step.
            for (var attempt = 0; attempt < 8 && (SearchItem)Field(search, "aimedItem") != view; attempt++)
            {
                aim = FindAim(player.ViewCamera.transform.position, shape);
                if (aim.HasValue)
                    await AimAt(player, aim.Value);
                else
                    await Frames();
            }
            Check((SearchItem)Field(search, "aimedItem") == view,
                $"The search ray identifies the find from {player.ViewCamera.transform.position:F3} looking {player.ViewCamera.transform.forward:F3} towards {shape.bounds.center:F3}.");
            if (item == VintageCRT)
            {
                await Tap(Key.R);
                Check(view.GetComponent<VintageCRTDisplay>().IsPlaying &&
                    view.GetComponentInChildren<VideoPlayer>(true) != null,
                    "R starts the looping puppet show while the television is aimed at");
                await Tap(Key.R);
                Check(!view.GetComponent<VintageCRTDisplay>().IsPlaying &&
                    view.GetComponentInChildren<VideoPlayer>(true).targetTexture == null &&
                    view.GetComponentInChildren<VideoPlayer>(true).clip == null,
                    "R stops the puppet show while the television is aimed at");
            }
            if (item == Lamp)
            {
                await Tap(Key.R);
                CheckLamp(view, true, "aim");
                TextIncludes("Выключить лампу");
            }
            if (item == Generator)
            {
                await Tap(Key.R);
                Check((SearchItem)Field(search, "aimedItem") == view && state.HeldItemId == null &&
                    Field(search, "mode").ToString() == "Search", "R leaves the loose generator in search mode");
            }
            var door = item == Oven || item == Washer ? view.transform.Find("Housing/Door") : null;
            var closed = door ? door.localRotation : default;
            if (door)
            {
                await Tap(Key.R);
                var until = Time.time + .9f;
                await Wait.Until(() => !view.GetComponent<GlassApplianceDoor>().enabled || Time.time >= until);
                var swing = item == Washer ? Quaternion.Euler(0, 105, 0) : Quaternion.Euler(90, 0, 0);
                Check(Quaternion.Angle(door.localRotation, swing * closed) < .1f,
                    $"R opens the generated {id} towards the aisle");
            }
            Quaternion freezerClosed = default, coolerClosed = default;
            Transform freezer = null, cooler = null;
            if (item == Fridge)
            {
                freezer = view.transform.Find("Housing/FreezerDoor");
                cooler = view.transform.Find("Housing/CoolerDoor");
                freezerClosed = freezer.localRotation;
                coolerClosed = cooler.localRotation;
                await Tap(Key.R);
                var until = Time.time + .7f;
                await Wait.Until(() => !view.GetComponent<FridgeDoors>().enabled || Time.time >= until);
                Check(Mathf.Abs(Quaternion.Angle(freezerClosed, freezer.localRotation) +
                    Quaternion.Angle(coolerClosed, cooler.localRotation) - 110f) < .1f,
                    "R opens one compartment on the generated fridge");
            }
            if (isSpring)
            {
                await Frames();
                Check(view.GetComponentInChildren<Renderer>().HasPropertyBlock(),
                    "Aiming at the spring highlights the ribbon.");
            }
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
            await Frames();
            Check(state.HeldItemId == id && view.IsHeld, "LMB picks up the physical find.");
            if (item == Lamp)
            {
                await Tap(Key.R);
                CheckLamp(view, false, "hand");
                await Tap(Key.R);
                CheckLamp(view, true, "hand");
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames(35);
                Check(state.HeldItemId == null, "Released the lamp");
                CheckLamp(view, true, "release");
                await Tap(Key.F5);
                await Wait.Until(() => search == null, because: "the yard reloads after F5");
                search = await SearchReady();
                state = State(search);
                player = (SearchPlayer)Field(search, "player");
                hud = Object.FindAnyObjectByType<SearchHud>();
                view = FindItem(search, id);
                shape = view.GetComponent<BoxCollider>();
                CheckLamp(view, true, "reloaded yard");
                if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                aim = FindAim(player.ViewCamera.transform.position, shape);
                Check(aim.HasValue, "Reach reloaded lamp." + (aim.HasValue ? "" : DescribeAimFailure(player, shape)));
                await AimAt(player, aim.Value);
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                await Frames();
                Check(state.HeldItemId == id, "Picked up the illuminated lamp after F5");
            }
            if (door)
                Check(door.localRotation == closed, $"{id} closes on pickup");
            if (item == Fridge)
                Check(freezer.localRotation == freezerClosed && cooler.localRotation == coolerClosed,
                    "Both doors close on pickup");
            if (item == DuctTape)
            {
                var camera = player.ViewCamera.transform;
                var horizontal = Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized;
                await AimAt(player, camera.position + horizontal + Vector3.up * .8f);
            }
            await Tap(Key.Q);
            TextIncludes(item.Brand ?? "VHS-кассета", item.Damage ?? string.Empty);
            if (isMobile)
            {
                TextIncludes("Сложить / выдвинуть антенну", "Подъезды передавали этот телефон друг другу на время дежурства.");
                var antenna = (Transform)Field(view.GetComponent<RetroMobileAntenna>(), "antenna");
                var extended = antenna.localScale;
                var mount = antenna.localPosition;
                Check(Mathf.Approximately(extended.z, 100f), "A new phone has an extended antenna.");
                await Capture("retro-mobile-front");
                await Tap(Key.R);
                await Wait.Until(() => Mathf.Abs(antenna.localScale.z - .12f * extended.z) < .01f);
                Check(antenna.localPosition == mount && antenna.localScale.x == extended.x && antenna.localScale.y == extended.y &&
                    (bool)Read(slot)["world"].Single(row => (string)row["key"] == id)["antennaFolded"],
                    "R telescopes the antenna at its mount and saves the folded state.");
                await Tap(Key.R);
                await Wait.Until(() => antenna.localScale == extended);
                Check(!(bool)Read(slot)["world"].Single(row => (string)row["key"] == id)["antennaFolded"],
                    "R extends the antenna and saves the new state.");
                var front = view.transform.rotation;
                InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(327, 0));
                await Frames(8);
                Check(Quaternion.Angle(front, view.transform.rotation) > 150f, "Mouse exposes the back of the phone.");
                await Capture("retro-mobile-label");
                await Tap(Key.R);
                await Wait.Until(() => Mathf.Abs(antenna.localScale.z - .12f * extended.z) < .01f);
            }
            if (item == Lamp)
            {
                await Capture("lamp-on");
                await Tap(Key.R);
                CheckLamp(view, false, "inspection");
                await Capture("lamp-off");
                await Tap(Key.R);
                CheckLamp(view, true, "inspection");
            }
            var orientation = view.transform.rotation;
            if (isSpring)
                await CheckSpring(view);
            if (item == TeddyBear)
            {
                await CheckSqueeze(view, "Удерживать E — Сжать медведя", .82f);
                InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(327, -18));
                await Frames(8);
                Check(Quaternion.Angle(orientation, view.transform.rotation) > 160f,
                    "Mouse input turns the bear more than 160 degrees for a view of its back.");
                await Capture($"{id}-inspection-back");
            }
            if (item == VhsTape)
            {
                var cameraTransform = player.ViewCamera.transform;
                Check(Vector3.Dot(view.transform.up, -cameraTransform.forward) > .85f &&
                    Vector3.Dot(view.transform.right, -cameraTransform.right) > .95f,
                    "The first inspection pose faces the label towards the player in reading orientation.");
                await Capture($"{id}-search-inspection");
            }
            var facesPlayer = oversized || item == Vcr || item == CrtMonitor || item == DesktopComputer || item == Boombox ||
                item == Typewriter || item == Speaker || item == AlarmClock || item == WallClock ||
                item == DeskFan || item == ElectricKettle || item == Toaster || item == TableBlender || item == EspressoMachine || item == LavaLamp;
            if (facesPlayer)
            {
                var facing = Vector3.Dot(view.transform.forward, -player.ViewCamera.transform.forward);
                Check(facing > .9f,
                    $"The initial inspection pose shows the front panel and badge (facing {facing:F2}).");
                await Capture($"{id}-search-inspection");
            }
            if (item == TvRemote)
            {
                var cameraTransform = player.ViewCamera.transform;
                Check(Vector3.Dot(view.transform.up, -cameraTransform.forward) > .95f,
                    "The initial inspection pose shows the remote's button face.");
                await Capture($"{id}-search-inspection");
            }
            if (item == Scissors || item == Padlock || item == DuctTape || item == CoffeeTin || item == CeramicMug)
            {
                // Let the inspection pose reach the rendered frame before capture.
                await Frames(8);
                await Capture($"{id}-search-inspection");
            }

            InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(58, -16));
            await Frames();
            Check(Quaternion.Angle(orientation, view.transform.rotation) > 5, "Mouse input rotates the held item in inspection.");
            if (item != Lamp && item != VhsTape && item != TvRemote && item != Scissors && item != Padlock && item != DuctTape &&
                item != CoffeeTin && item != CeramicMug && !isSpring && item != TeddyBear && !facesPlayer && !isMobile)
                await Capture($"{id}-search-inspection");
            await Tap(Key.Q);
            if (isMobile)
            {
                await Tap(Key.F5);
                await Wait.Until(() => search == null, because: "F5 reloads the yard");
                search = await SearchReady();
                state = State(search);
                player = (SearchPlayer)Field(search, "player");
                hud = Object.FindAnyObjectByType<SearchHud>();
                view = FindItem(search, id);
                var antenna = (Transform)Field(view.GetComponent<RetroMobileAntenna>(), "antenna");
                Check(state.HeldItemId == id && view.IsHeld && Mathf.Abs(antenna.localScale.z - 12f) < .01f,
                    "F5 restores the phone in hand with its antenna folded.");
            }
            if (item == Generator)
            {
                await Tap(Key.R);
                Check(state.HeldItemId == id && Field(search, "mode").ToString() == "Search",
                    "R does not equip or start the held generator");
            }
            if (canFoam)
            {
                await Tap(Key.R);
                player.Place(GameObject.Find("Yard Exit").transform);
                await CheckFoam(player, "SecondYard");
                Check(state.HeldItemId == id, "R returns the same extinguisher to the hand.");
            }
            if (item == GasCan || item == Lighter)
            {
                player.Place(GameObject.Find("Yard Exit").transform);
                await Tap(Key.R);
                if (item == GasCan)
                {
                    var cap = view.transform.Find("GasCanModel/Cap");
                    Check(!cap.gameObject.activeSelf, "R removes the cap.");
                    await Pour(player, true);
                    await Tap(Key.R);
                    Check(cap.gameObject.activeSelf, "R replaces the cap.");
                }
                else
                {
                    TextIncludes("ЛКМ — поджечь бензин");
                    await Click(1);
                    Check(GameObject.Find("Fuel flames").GetComponent<ParticleSystem>().particleCount == 0,
                        "No fuel, no fire.");
                    await Tap(Key.R);
                }
            }
            var yardPaint = Array.Empty<MeshFilter>();
            if (canPaint)
            {
                await Tap(Key.R);
                var model = view.transform.Find("SprayPaintModel");
                Check(!model.Find("Cap").gameObject.activeSelf && model.Find("Nozzle").gameObject.activeSelf,
                    "R uncaps the physical can held in the yard.");
                player.Place(GameObject.Find("Yard Exit").transform);
                await PaintAtFeet(player, false);
                yardPaint = PaintMeshes();
                Check(yardPaint.Length > 0 && !Read(slot)["homePaint"].Any(),
                    "LMB applies paint in the yard without writing it to home paint.");
                await Tap(Key.R);
                Check(model.Find("Cap").gameObject.activeSelf && !model.Find("Nozzle").gameObject.activeSelf &&
                    state.HeldItemId == id, "R puts the cap back and leaves the same can in hand.");
            }
            await Tap(Key.Tab);
            InputSystem.QueueStateEvent(mouse, new MouseState());
            await Frames();
            var grid = (RectTransform)hud.Bag.transform.Find("BagPanel/BagGrid");
            Canvas.ForceUpdateCanvases();
            var pointer = RectTransformUtility.WorldToScreenPoint(null,
                grid.TransformPoint(new Vector3(BagView.CellSize * .5f, -BagView.CellSize * .5f)));
            await Click(1, pointer);
            if (oversized)
            {
                Check(state.HasBackpack && state.HeldItemId == id && !state.Bag.TryGetPlacement(id, out _) &&
                    view.Placement(0, 0, 0).Width == item.Size.x * 2 && view.Placement(0, 0, 0).Height == item.Size.y * 2,
                    "The backpack rejects the upright appliance");
                await Tap(Key.R);
                await Click(1, pointer);
                Check(state.HeldItemId == id && !state.Bag.TryGetPlacement(id, out _) &&
                    new BagInventory().Check(view.Placement(0, 0, 0)) == BagFit.Outside &&
                    new BagInventory().Check(view.Placement(0, 0, 1)) == BagFit.Outside &&
                    state.Bag.Check(view.Placement(0, 0, 1)) == BagFit.Outside,
                    "Both orientations rejected by waist bag and backpack");
                await Tap(Key.Tab);
                await Frames(25);
                Check(state.HeldItemId == null, "Release returns the appliance to the yard");
                await Tap(Key.F5);
                await Wait.Until(() => search == null, because: "the yard reloads after F5");
                await SearchReady();
                Check(!(bool)Read(slot)["world"].Single(row => (string)row["key"] == id)["packed"],
                    "F5 saved the loose appliance");
                return Report();
            }
            if (phase == "waist")
            {
                Check(!state.HasBackpack && state.HeldItemId == id &&
                    !state.Bag.TryGetPlacement(id, out _) &&
                    (string)Read(slot)["held"] == id && !(bool)Read(slot)["world"].Single(row => (string)row["key"] == id)["packed"],
                    "The waist-bag grid refuses the pickup, leaving the same item in hand.");
                return Report();
            }
            var packed = state.Bag.TryGetPlacement(id, out var placement);
            Check(state.HeldItemId == null && packed &&
                placement.Column == 0 && placement.Row == 0 && placement.Width == view.Placement(0, 0, 0).Width && placement.Height == view.Placement(0, 0, 0).Height,
                $"The item occupies {view.Placement(0, 0, 0).Width} by {view.Placement(0, 0, 0).Height} cells in the {(item.NeedsBackpack ? "backpack" : "waist bag")}.");
            if (item == Lamp)
                CheckLamp(view, false, "packed");
            if (item == RolyPolyDoll)
                player = await PlaceAndPickUpDoll(search, view, player, state, pointer);

            if (item.NeedsBackpack)
                Check(new BagInventory().Check(placement) == BagFit.Outside &&
                    new BagInventory().Check(view.Placement(0, 0, 1)) == BagFit.Outside,
                    "The item needs the backpack in either orientation.");
            for (var y = 0; y < state.Bag.Height; y++)
                for (var x = 0; x < state.Bag.Width; x++)
                    Check((state.Bag.Check(new BagPlacement(x, y, new BagFootprint(1, 1), 0)) == BagFit.Occupied) == placement.Contains(x, y),
                        $"Packed occupancy matches the silhouette at ({x}, {y}).");
            await Tap(Key.Tab);
            player.Place(GameObject.Find("Yard Exit").transform);
            await Tap(Key.E);
            await Tap(Key.Enter);
            session = await SettlementReady("Home");
            if (!canRepair)
            {
                if (canPaint)
                {
                    Check(yardPaint.All(mesh => mesh == null) && PaintMeshes().Length == 0,
                        "Leaving the yard unloads its paint.");
                    await Tap(Key.R);
                    Check((GameObject)Field(session, "handCan") != null, "R equips the stocked can at home.");
                    await PaintAtFeet((SearchPlayer)Field(session, "player"), true);
                    await Capture("spray-paint-home-stroke");
                    await Tap(Key.Escape);
                    var savedPaint = Read(slot)["homePaint"].ToArray();
                    Check(savedPaint.Length > 2 && savedPaint.All(mark => (int)mark["color"] == 1) &&
                        PaintMeshes().Sum(mesh => mesh.sharedMesh.vertexCount) == savedPaint.Length * 25,
                        "Releasing LMB saves the home stroke and its ochre color to the same slot.");
                }
                if (canFoam)
                {
                    Check(GameObject.Find("Surface foam") == null, "The yard foam was unloaded.");
                    await Tap(Key.R);
                    await CheckFoam((SearchPlayer)Field(session, "player"), "Home");
                }
                if (item == GasCan)
                {
                    Check(GameObject.Find("Wet fuel") == null, "Yard fuel was unloaded.");
                    await Tap(Key.R);
                    await Pour((SearchPlayer)Field(session, "player"), false);
                    await Tap(Key.Escape);
                }
                var stored = state.Home.Single();
                var saved = Read(slot);
                Check(stored.key == id && stored.expedition == 3 && ((string)Field(stored, "brandId") ?? "") == (item.BrandId ?? "") &&
                    !Flag(stored, "IsDirty") && !Flag(stored, "IsRepaired") && state.Quote(stored).Price == salePrice,
                    "The find reaches home stock with its catalog brand and value.");
                Check((int)saved["story"] == (int)snapshot["story"] && (string)saved["home"].Single()["key"] == id,
                "Putting the find in stock writes the ordinary item and leaves story facts unchanged.");
                await Tap(Key.B);
                View(Bench(session), false, false, false);
                await Capture($"{id}-bench-detail");
                await Tap(Key.Q);
                TextIncludes(item.Brand ?? "VHS-кассета", item.Damage ?? string.Empty);
                await Tap(Key.Q);
                await Tap(Key.Escape);
                await Tap(Key.T);
                session = await SettlementReady("Trader");
                await UseTrader("traderCounterTop");
                if (canPaint)
                {
                    Check(PaintMeshes().Length == 0, "Home paint does not appear at the trader.");
                    var savedPaint = Read(slot)["homePaint"].ToString();
                    await Tap(Key.R);
                    await PaintAtFeet((SearchPlayer)Field(session, "player"), false);
                    Check(PaintMeshes().Length > 0 && Read(slot)["homePaint"].ToString() == savedPaint,
                        "The can paints the trader floor without changing the saved home drawing.");
                    await Tap(Key.Escape);
                    await UseTrader("traderExit");
                    session = await SettlementReady("Home");
                    Check(PaintMeshes().Length > 0, "Returning from the trader restores the home drawing.");
                    await Tap(Key.T);
                    session = await SettlementReady("Trader");
                    await UseTrader("traderCounterTop");
                    Check(PaintMeshes().Length == 0, "Returning to the trader starts with a clean floor.");
                }
                await Tap(Key.Enter);
                View(Counter(session), false, false, false);
                await Capture($"{id}-counter");
                TextIncludes(SaleName(), item.Damage ?? string.Empty, $"{salePrice} ₽");
                await Tap(Key.Escape);
                return Report();
            }
            Check(state.Home.Single() is { expedition: 3 } dirty && dirty.key == id &&
                (string)Field(dirty, "brandId") == item.BrandId && Flag(dirty, "IsDirty") && state.Quote(dirty).Price == item.DirtyPrice, $"The packed item goes home with heavy dirt, its brand and a {item.DirtyPrice}-ruble quote.");
            await Tap(Key.B);
            View(Bench(session), true, true, false);
            await Capture($"{id}-dirty-bench");
            await Tap(Key.Q);
            TextIncludes(item.Brand, item.Damage);
            if (item == TvRemote)
                await ViewRemoteBack(session);
            await CloseUp();
            await Capture($"{id}-dirty-detail");
            await Tap(Key.Q);
            await Tap(Key.W);
            View(Bench(session), false, false, false);
            Check(!Flag(state.Home.Single(), "IsDirty") && state.Quote(state.Home.Single()).Price == item.WashedPrice,
                $"W washes both dirt layers, retains the defect and raises the quote to {item.WashedPrice} rubles.");
            await Tap(Key.Escape);
            await Tap(Key.T);
            session = await SettlementReady("Trader");
            await UseTrader("traderCounterTop");
            await Tap(Key.Enter);
            View(Counter(session), false, false, false);
            if (item == LavaLamp)
            {
                var drop = Counter(session).GetComponentsInChildren<Transform>().Single(part => part.name == "LavaWaxLower");
                var still = drop.localPosition;
                await Frames(15);
                Check(still == drop.localPosition, "The cold wax stays still before repair.");
            }
            await Tap(Key.M);
            TextIncludes(item.RepairTitle, item.RepairDetail);
            await Tap(Key.Enter);
            View(Counter(session), false, false, true);
            if (item == LavaLamp)
                await CheckLavaMotion(Counter(session));
            TextIncludes(item.Repaired);
            Check(Flag(state.Home.Single(), "IsRepaired") && state.Balance == repairedCash && state.Quote(state.Home.Single()).Price == item.RepairedPrice,
                $"Specialist work costs {item.RepairFee} rubles, repairs the part and raises the quote to {item.RepairedPrice} rubles.");
            Check((int)Read(slot)["cash"] == repairedCash && (string)Read(slot)["home"].Single()["brandId"] == item.BrandId,
                "The completed repair and exact brand are recorded in the slot.");
            return Report();
        }
        finally
        {
            if (mouse?.added == true) InputSystem.RemoveDevice(mouse);
            if (keyboard?.added == true) InputSystem.RemoveDevice(keyboard);
            foreach (var device in isolatedDevices)
            {
                if (device.added) InputSystem.EnableDevice(device);
            }
            if (oldMouse?.added == true && oldMouse.enabled) oldMouse.MakeCurrent();
            if (oldKeyboard?.added == true && oldKeyboard.enabled) oldKeyboard.MakeCurrent();
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = input;
        }

        object Report(string reportPhase = null) => new
        {
            phase = reportPhase ?? phase, folder, frames = Time.frameCount - started, passed = checks.Count, checks
        };

        string SaleName() => isMobile ? "Старый мобильный телефон" :
            item == Lamp ? "Настольная лампа" : item.Brand ?? "VHS-кассета";

        void Check(bool success, string message)
        {
            if (!success)
                throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }

        void CheckLamp(SearchItem lamp, bool on, string stage)
        {
            var beam = lamp.GetComponentInChildren<Light>(true);
            var bulb = lamp.transform.Find("Bulb").GetComponent<Renderer>();
            var reflector = lamp.transform.Find("Reflector").GetComponent<Renderer>();
            var lever = lamp.transform.Find("Switch");
            Check(beam.enabled == on && beam.isActiveAndEnabled == on && beam.type == LightType.Spot &&
                bulb.sharedMaterial.IsKeywordEnabled("_EMISSION") == on &&
                reflector.sharedMaterial.IsKeywordEnabled("_EMISSION") == on &&
                Quaternion.Angle(lever.localRotation, Quaternion.Euler(on ? 28 : -28, 0, 0)) < .1f &&
                (bool)Read(slot)["world"].Single(row => (string)row["key"] == id)["lampOn"] == on,
                $"Lamp {stage}: beam, bulb, reflector, lever and slot agree ({on})");
        }

        void View(GameObject model, bool light, bool heavy, bool repaired)
        {
            if (isMobile)
            {
                var mark = model.transform.Find("Housing/Brand mount/Brand_nasvyasi");
                var materials = model.GetComponentsInChildren<MeshRenderer>().SelectMany(r => r.sharedMaterials).ToArray();
                var lcd = materials.Single(m => m.name == "LCD Off");
                Check(mark && mark.gameObject.activeInHierarchy && !lcd.IsKeywordEnabled("_EMISSION") &&
                    materials.Any(m => m.mainTexture && m.mainTexture.name == "RetroMobile_RepairLabel"),
                    $"{model.scene.name}: the model displays its brand, unlit LCD and repair label.");
                return;
            }
            if (item == Lamp)
            {
                var mark = model.transform.Find("Nameplate/Brand mount/Brand_lampochkin");
                Check(mark && mark.gameObject.activeInHierarchy && model.GetComponent<DeskLamp>() &&
                    !model.GetComponentInChildren<Light>(true).enabled &&
                    model.transform.Find("Enamel").GetComponent<Renderer>().sharedMaterial.mainTexture.width == 128,
                    $"{model.scene.name}: mustard enamel, Lampochkin plate and unlit bulb");
                return;
            }
            if (oversized)
            {
                if (item == VintageCRT)
                {
                    var display = model.GetComponent<VintageCRTDisplay>();
                    var mark = model.transform.Find("Housing/Brand mount/Brand_nasvyasi");
                    Check(display && mark && mark.gameObject.activeInHierarchy &&
                        model.GetComponentsInChildren<MeshRenderer>().Where(r => r.GetComponent<TextMesh>() == null).All(r => r.sharedMaterial &&
                            r.sharedMaterial.shader.name == "Universal Render Pipeline/Lit"),
                        "VintageCRT has an enabled screen controller, Nasvyasi mark and URP materials");
                    return;
                }
                var mount = item == Fridge ? "Housing/FreezerDoor/" : "Housing/";
                var ink = model.transform.Find(mount + "Brand mount/Brand_samsunduk");
                Check(ink && ink.gameObject.activeInHierarchy &&
                    (model.GetComponent<ApplianceDoors>() != null) == (item != Generator) &&
                    model.GetComponentsInChildren<MeshRenderer>().All(r => r.sharedMaterials.All(m =>
                        m && m.shader.name == "Universal Render Pipeline/Lit")),
                    "Appliance has URP materials and a Samsunduk mark");
                return;
            }
            if (item == SpringToyIntact || item == SpringToyCrushed)
            {
                var renderer = model.GetComponentsInChildren<Renderer>().Single();
                var intact = item == SpringToyIntact;
                Check(renderer.enabled && renderer.sharedMaterial.shader.name == "Universal Render Pipeline/Lit" &&
                    renderer.sharedMaterial.mainTexture is { width: 64, height: 64 } &&
                    (renderer is SkinnedMeshRenderer) == intact &&
                    (model.GetComponent<SqueezableLoot>() != null) == intact,
                    $"{model.scene.name}: the model shows its ribbon geometry and muted plastic.");
                return;
            }
            if (item == TeddyBear)
            {
                var plush = model.GetComponentsInChildren<SkinnedMeshRenderer>().Single();
                Check(plush.enabled && plush.sharedMaterial.shader.name == "Universal Render Pipeline/Lit" &&
                    plush.sharedMaterial.mainTexture is { width: 512, height: 512 } &&
                    plush.sharedMaterial.GetFloat("_Smoothness") < .1f &&
                    model.GetComponent<SqueezableLoot>() != null && plush.GetBlendShapeWeight(0) == 0f,
                    $"{model.scene.name}: the bear shows its relaxed cloth mesh and matte material.");
                return;
            }
            var parts = model.GetComponentsInChildren<Transform>(true).ToDictionary(part => part.name);
            if (item == GasCan || item == Lighter)
            {
                if (item == GasCan)
                    Check(parts["Cap"].gameObject.activeInHierarchy && parts.ContainsKey("Outlet") &&
                        parts["Shell"].GetComponent<Renderer>().sharedMaterial.mainTexture.width == 512,
                        $"{model.scene.name}: capped can with textured shell and outlet.");
                else
                    Check(parts["LighterModel"].gameObject.activeInHierarchy, $"{model.scene.name}: visible placeholder.");
                return;
            }
            if (canFoam)
            {
                var body = parts["FireExtinguisherModel"].GetComponent<MeshRenderer>();
                Check(body.enabled && body.gameObject.activeInHierarchy,
                    $"{model.scene.name}: active extinguisher mesh.");
                Check(body.sharedMaterial.mainTexture is { width: 512, height: 512 } &&
                    body.sharedMaterial.shader.name == "Universal Render Pipeline/Lit" && parts.ContainsKey("Outlet"),
                    "The labelled extinguisher uses the URP material and nozzle.");
                return;
            }
            if (canPaint)
            {
                var cap = parts["Cap"];
                var can = parts["CanBody"].GetComponent<MeshRenderer>();
                Check(cap.gameObject.activeInHierarchy && !parts["Nozzle"].gameObject.activeSelf &&
                    can.sharedMaterial.mainTexture.width == 512 && can.sharedMaterial.mainTexture.height == 256,
                    "The stock model shows the cap and its own label.");
                return;
            }
            if (item == RolyPolyDoll)
            {
                var renderers = model.GetComponentsInChildren<MeshRenderer>();
                Check(renderers.Length == 5 && parts.ContainsKey("Face") && parts.ContainsKey("Shell") &&
                    renderers.All(renderer => renderer.enabled &&
                        renderer.sharedMaterial.shader.name == "Universal Render Pipeline/Lit" &&
                        renderer.sharedMaterial.mainTexture is { width: 512, height: 512 }),
                    $"{model.scene.name}: the doll displays its faceted shell, face and weathered plastic.");
                return;
            }
            if (item == CeramicMug)
            {
                var body = parts["CupBody"].GetComponent<MeshRenderer>();
                var handle = parts["CeramicHandle"].GetComponent<MeshRenderer>();
                var glaze = body.sharedMaterial;
                Check(body.enabled && body.gameObject.activeInHierarchy &&
                    handle.enabled && handle.gameObject.activeInHierarchy && glaze == handle.sharedMaterial &&
                    glaze.shader.name == "Universal Render Pipeline/Lit" &&
                    glaze.mainTexture is { width: 256, height: 256 } &&
                    model.GetComponentInChildren<ItemBrandMount>(true) == null &&
                    model.GetComponent<LootVisualState>() == null,
                    $"{model.scene.name}: the mug and handle use the unbranded glaze.");
                return;
            }
            if (item == CoffeeTin)
            {
                var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
                Check(renderers.Length == 3 && parts.ContainsKey("DentedLid") && parts.ContainsKey("PrintedBody") &&
                    renderers.All(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy &&
                        renderer.sharedMaterial.shader.name == "Universal Render Pipeline/Lit" &&
                        renderer.sharedMaterial.mainTexture is { width: 512, height: 512 }) &&
                    model.GetComponentInChildren<ItemBrandMount>(true) == null && model.GetComponent<LootVisualState>() == null,
                    $"{model.scene.name}: the lid, printed body and rolled base use the unbranded tin model.");
                return;
            }
            if (item == DuctTape)
            {
                var roll = model.GetComponentsInChildren<MeshRenderer>(true).Single();
                var material = roll.sharedMaterial;
                Check(roll.enabled && roll.gameObject.activeInHierarchy &&
                    material.shader.name == "Universal Render Pipeline/Lit" &&
                    material.mainTexture is { width: 256, height: 128 } &&
                    model.GetComponentInChildren<ItemBrandMount>(true) == null && model.GetComponent<LootVisualState>() == null,
                    $"{model.scene.name}: the unbranded roll uses its textured URP material and has a single visual state.");
                return;
            }
            if (item == Padlock)
            {
                var body = parts["PadlockBody"].GetComponent<MeshRenderer>();
                var shackle = parts["PadlockShackle"].GetComponent<MeshRenderer>();
                var atlas = body.sharedMaterial.mainTexture;
                Check(body.enabled && body.gameObject.activeInHierarchy &&
                    shackle.enabled && shackle.gameObject.activeInHierarchy &&
                    shackle.sharedMaterial != body.sharedMaterial && shackle.sharedMaterial.mainTexture == atlas &&
                    atlas.width == 256 && model.GetComponentInChildren<ItemBrandMount>(true) == null,
                    $"{model.scene.name}: the unbranded case and separate steel shackle use the padlock atlas.");
                return;
            }
            if (item == Scissors)
            {
                var body = parts["ScissorsBody"];
                var lever = parts["ScissorsLever"];
                var material = body.GetComponent<MeshRenderer>().sharedMaterial;
                var bend = Quaternion.Angle(body.rotation, lever.rotation);
                Check(body.gameObject.activeInHierarchy && lever.gameObject.activeInHierarchy &&
                    Mathf.Abs(bend - 9f) < .1f &&
                    material.IsKeywordEnabled("_METALLICSPECGLOSSMAP") &&
                    material.GetTexture("_MetallicGlossMap") != null,
                    $"{model.scene.name}: both scissors halves, the bent hinge and the metal/plastic map are present.");
                return;
            }
            if (item == TireWrench || item == WoodenHammer || item == BowSaw)
            {
                var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
                Check(renderers.Length > 0 && renderers.All(renderer => renderer.enabled) &&
                    model.GetComponentInChildren<ItemBrandMount>(true) == null && model.GetComponent<LootVisualState>() == null,
                    $"{model.scene.name}: the unbranded, single-state {item.EnglishName} is visible.");
                return;
            }
            if (item == VhsTape)
            {
                Check(parts[item.Housing].gameObject.activeInHierarchy && parts["CaseWear"].gameObject.activeInHierarchy &&
                    parts["PaperLabel"].gameObject.activeInHierarchy &&
                    parts["PaperLabel"].GetComponent<MeshRenderer>().sharedMaterial.mainTexture.width == 128 &&
                    model.GetComponentInChildren<ItemBrandMount>(true) == null,
                    $"{model.scene.name}: the VHS housing, paper label and scuffs are shown.");
                return;
            }
            if (item == CassettePlayer)
                Check(parts["CassetteLid"].gameObject.activeInHierarchy && parts["LatchSeat"].gameObject.activeInHierarchy &&
                      parts[item.Housing].GetComponent<MeshRenderer>().sharedMaterial.mainTexture.width == 512,
                    "The separate cassette lid and its latch seat are present with a 512-pixel atlas.");
            if (item == RotaryPhone)
                Check(parts["HandsetShell"].parent == parts["Handset"] && parts["HandsetShell"].gameObject.activeInHierarchy &&
                      parts["CordBodyEnd"].gameObject.activeInHierarchy != repaired &&
                      parts["Wire_0_1"].gameObject.activeInHierarchy != repaired &&
                      parts["NumberCard"].GetComponent<MeshRenderer>().sharedMaterial.mainTexture.width == 512,
                    "The handset and number card are present, and both broken ends change with the cord.");
            if (item == Vcr)
                Check(parts["TapeSlot"].gameObject.activeInHierarchy && parts["Display"].gameObject.activeInHierarchy &&
                    parts["FrontPrint"].GetComponent<MeshRenderer>().sharedMaterial.mainTexture.width == 1024 &&
                    parts[item.Ink].GetComponent<MeshRenderer>().bounds.size.magnitude > .05f &&
                    !parts.ContainsKey("Tape"),
                    "The deck has its own slot, display, front print and readable-size badge.");
            if (item == CrtMonitor)
                Check(parts["ScreenGlass"].gameObject.activeInHierarchy && parts["StandBase"].gameObject.activeInHierarchy &&
                    parts["ConnectorSocket"].gameObject.activeInHierarchy &&
                    parts[item.Ink].GetComponent<MeshRenderer>().bounds.size.magnitude > .055f &&
                    Mathf.Abs(Vector3.Dot(parts[item.Ink].forward, model.transform.forward)) > .99f,
                    "The unpowered glass, stand and connector are present, with a front badge at full size.");

            if (item == DesktopComputer)
                Check(parts["DriveFascia"].GetComponent<MeshRenderer>().sharedMaterial.mainTexture.width == 80 &&
                    parts["CoverRecess"].gameObject.activeInHierarchy &&
                    parts[item.Ink].GetComponent<MeshRenderer>().bounds.size.magnitude > .042f &&
                    Mathf.Abs(Vector3.Dot(parts[item.Ink].forward, model.transform.forward)) > .99f,
                    "The separate cover seat, textured front drives and readable-size front badge are present.");

            if (item == Boombox)
                Check(parts["SpeakerGrilles"].GetComponent<MeshRenderer>().bounds.size.magnitude > .56f &&
                    parts["TunerScale"].GetComponent<MeshRenderer>().sharedMaterial.mainTexture.width == 1024 &&
                    parts["CassetteWindow"].GetComponent<MeshRenderer>().sharedMaterial.renderQueue >= 3000 &&
                    parts[item.Ink].GetComponent<MeshRenderer>().bounds.size.magnitude > .045f,
                    "The stereo grilles, tuner scale, smoked cassette window and front badge are present.");

            if (item == Typewriter)
                Check(parts["Keyboard"].GetComponent<MeshRenderer>().sharedMaterial.mainTexture != null &&
                    parts["TypedPage"].GetComponent<MeshRenderer>().bounds.size.y > .18f &&
                    parts[item.Ink].GetComponent<MeshRenderer>().bounds.size.magnitude > .042f &&
                    parts[item.RepairedPart].GetComponent<MeshRenderer>().bounds.size.magnitude >
                    parts[item.BrokenPart].GetComponent<MeshRenderer>().bounds.size.magnitude + .025f,
                    "The marked keyboard and paper retain the silhouette; the intact lever is visibly longer.");

            if (item == Speaker)
                Check(parts["WooferCone"].gameObject.activeInHierarchy &&
                    parts[item.BrokenPart].GetComponent<MeshFilter>().sharedMesh.vertexCount >
                    parts[item.RepairedPart].GetComponent<MeshFilter>().sharedMesh.vertexCount &&
                    parts[item.RepairedPart].GetComponent<MeshRenderer>().sharedMaterial.mainTexture.width == 256 &&
                    model.transform.InverseTransformPoint(parts[item.Plate].GetComponent<MeshRenderer>().bounds.center).y < -.10f &&
                    parts[item.Plate].GetComponent<MeshRenderer>().sharedMaterial.color.grayscale >
                    2f * parts[item.Ink].GetComponent<MeshRenderer>().sharedMaterial.color.grayscale,
                    "The woven covers, exposed paper driver and lower front badge are present.");

            if (item == TvRemote)
            {
                var ink = parts[item.Ink].GetComponent<MeshRenderer>().bounds;
                var plate = parts[item.Plate].GetComponent<MeshRenderer>().bounds;
                Check(parts[item.Housing].GetComponent<MeshRenderer>().sharedMaterial.mainTexture.width == 256 &&
                    parts["RemoteContacts"].gameObject.activeInHierarchy != repaired &&
                    parts["RemoteCoverGrip"].gameObject.activeInHierarchy == repaired &&
                    model.transform.InverseTransformPoint(ink.center).y <
                    model.transform.InverseTransformPoint(plate.center).y,
                    "The original button texture, rear mark, and matching contacts or cover grips are shown.");
            }

            if (item == AlarmClock)
            {
                var dial = parts[item.Plate].GetComponent<MeshRenderer>().bounds;
                var brand = parts[item.Ink].GetComponent<MeshRenderer>().bounds;
                var dialOffset = model.transform.InverseTransformDirection(brand.center - dial.center);
                Check(parts["AC_BellL"].gameObject.activeInHierarchy &&
                    parts[item.Housing].GetComponent<MeshRenderer>().sharedMaterial.mainTexture.width == 512 &&
                    dialOffset.z > 0 && dialOffset.y > 0 &&
                    brand.size.magnitude > .025f,
                    "The left bell remains visible and the Budil mark reads on the upper dial.");
            }

            if (item == WallClock)
            {
                var housing = parts[item.Housing].GetComponent<MeshRenderer>();
                var brand = parts[item.Ink].GetComponent<MeshRenderer>();
                var positions = model.transform.InverseTransformDirection(brand.bounds.center - housing.bounds.center);
                var hands = new[] { "HOUR", "MINUTE", "SECOND" };
                Check(hands.All(hand => parts["WALLCLOCK_HAND_" + hand].gameObject.activeInHierarchy) &&
                    parts["ClockFractures"].gameObject.activeInHierarchy != repaired &&
                    parts[repaired ? item.RepairedPart : item.BrokenPart].GetComponent<MeshRenderer>().sharedMaterial.renderQueue >= 3000 &&
                    housing.sharedMaterial.mainTexture.width == 256 && positions.y > 0 && positions.z > 0,
                    "Three separate hands and the upper dial mark remain visible under the matching glass state.");
            }

            if (item == DeskFan)
            {
                var ink = parts[item.Ink].GetComponent<MeshRenderer>().bounds;
                var basePlate = parts[item.Plate].GetComponent<MeshRenderer>().bounds;
                Check(parts["CR_Blades"].gameObject.activeInHierarchy &&
                    parts["FanLatchFracture"].gameObject.activeInHierarchy != repaired &&
                    parts["FanLatch"].gameObject.activeInHierarchy == repaired &&
                    parts[item.Housing].GetComponent<MeshRenderer>().sharedMaterial.mainTexture.width == 512 &&
                    model.transform.InverseTransformPoint(basePlate.center).y < -.10f &&
                    model.transform.InverseTransformDirection(ink.center - basePlate.center).y > 0 &&
                    ink.size.magnitude > .035f,
                    "The rotor, matching clip and raised brand on the textured base are visible.");
            }

            if (item == ElectricKettle)
            {
                var housing = parts[item.Housing].GetComponent<MeshRenderer>();
                var ink = parts[item.Ink].GetComponent<MeshRenderer>().bounds;
                var plate = parts[item.Plate].GetComponent<MeshRenderer>().bounds;
                var inkOffset = model.transform.InverseTransformDirection(ink.center - plate.center);
                var dirtColor = parts[item.HeavyLayer].GetComponent<MeshRenderer>().sharedMaterial.GetColor("_BaseColor");
                Check(parts["KettleWear"].gameObject.activeInHierarchy &&
                    parts["KettleBase"].gameObject.activeInHierarchy &&
                    housing.sharedMaterial.shader.name == "Universal Render Pipeline/Lit" &&
                    housing.sharedMaterial.GetFloat("_Smoothness") < .3f &&
                    dirtColor.r > dirtColor.g && dirtColor.g > dirtColor.b &&
                    model.transform.InverseTransformPoint(plate.center).z > .06f &&
                    inkOffset.z > 0 && ink.size.magnitude > .038f,
                    "The matte housing keeps the wear and contact base, with a readable side mark.");
            }

            if (item == Toaster)
            {
                var housing = parts[item.Housing].GetComponent<MeshRenderer>();
                var ink = parts[item.Ink].GetComponent<MeshRenderer>().bounds;
                var plate = parts[item.Plate];
                var plateBounds = plate.GetComponent<MeshRenderer>().bounds;
                var inkOffset = model.transform.InverseTransformDirection(ink.center - plateBounds.center);
                var handle = parts[item.RepairedPart].GetComponent<MeshRenderer>();
                var stub = parts[item.BrokenPart].GetComponent<MeshRenderer>();
                var handleWidth = Width(handle);
                var stubWidth = Width(stub);
                float Width(MeshRenderer part) => model.transform.InverseTransformVector(
                    part.transform.TransformVector(Vector3.right * part.localBounds.size.x)).magnitude;
                var handleRise = model.transform.InverseTransformDirection(handle.bounds.center - stub.bounds.center).y;
                var plateDepth = model.transform.InverseTransformPoint(plateBounds.center).z;
                Check(parts["ToasterWear"].gameObject.activeInHierarchy &&
                    parts["ToasterTop"].gameObject.activeInHierarchy &&
                    parts["ToasterSlots"].gameObject.activeInHierarchy &&
                    parts["ToasterDial"].gameObject.activeInHierarchy &&
                    parts["ToasterFracture"].gameObject.activeInHierarchy != repaired &&
                    housing.sharedMaterial.shader.name == "Universal Render Pipeline/Lit" &&
                    housing.sharedMaterial.GetFloat("_Smoothness") < .3f &&
                    plateDepth > .12f && inkOffset.z > 0 && ink.size.magnitude > .042f &&
                    handleWidth > stubWidth * 2f && handleRise > .04f,
                    $"The top slots, dial, scuffs and short-end brand remain visible; lever width {handleWidth:F3}/{stubWidth:F3} and rise {handleRise:F3}. Badge depth {plateDepth:F3}, ink offset {inkOffset.z:F4}.");
            }

            if (item == TableBlender)
            {
                var plate = parts[item.Plate].GetComponent<MeshRenderer>().bounds;
                var ink = parts[item.Ink].GetComponent<MeshRenderer>().bounds;
                var rim = parts["BlenderRim"].GetComponent<MeshRenderer>().bounds;
                var lid = parts[item.RepairedPart].GetComponent<MeshRenderer>().bounds;
                Check(parts["BlenderJar"].gameObject.activeInHierarchy &&
                    parts["BlenderHandle"].gameObject.activeInHierarchy &&
                    parts["BlenderSocket"].gameObject.activeInHierarchy &&
                    parts["BlenderWear"].gameObject.activeInHierarchy &&
                    parts["BlenderBlade"].gameObject.activeInHierarchy != repaired &&
                    parts["BlenderLidUnderside"].gameObject.activeInHierarchy == repaired &&
                    model.transform.InverseTransformPoint(plate.center).y < -.08f &&
                    model.transform.InverseTransformDirection(ink.center - plate.center).z > 0 &&
                    ink.size.magnitude > .040f &&
                    model.transform.InverseTransformDirection(lid.center - rim.center).y > .010f,
                    "The motor socket, handle and wear stay visible; the front badge sits below the jar and the lid fits its rim.");
            }

            if (item == LavaLamp)
            {
                var vessel = parts["LavaVessel"].GetComponent<MeshRenderer>();
                var plate = parts[item.Plate].GetComponent<MeshRenderer>().bounds;
                var ink = parts[item.Ink].GetComponent<MeshRenderer>().bounds;
                var wax = parts.Values.Where(part => part.name.StartsWith("LavaWax", StringComparison.Ordinal))
                    .Select(part => part.GetComponent<MeshRenderer>()).ToArray();
                var bulb = model.GetComponentInChildren<Light>(true);
                var effect = model.GetComponentInChildren<LavaLampEffect>(true);
                Check(vessel.gameObject.activeInHierarchy && vessel.sharedMaterial.renderQueue >= 3000 &&
                    wax.Length == 5 && wax.All(blob => blob.gameObject.activeInHierarchy &&
                        blob.sharedMaterial.IsKeywordEnabled("_EMISSION") == repaired) &&
                    bulb != null && bulb.type == LightType.Point && bulb.intensity > 0f && bulb.isActiveAndEnabled == repaired &&
                    parts["LavaWear"].gameObject.activeInHierarchy &&
                    ink.size.magnitude > .043f && model.transform.InverseTransformDirection(ink.center - plate.center).z > 0,
                    $"The glass, wax and front mark are visible. Repaired={repaired}, " +
                    $"emissive wax={wax.Count(blob => blob.sharedMaterial.IsKeywordEnabled("_EMISSION"))}/{wax.Length}, " +
                    $"light={bulb?.type}/{bulb?.isActiveAndEnabled}, effect={effect?.isActiveAndEnabled}, material={wax[0].sharedMaterial.name}.");
            }

            if (item == EspressoMachine)
            {
                var housing = parts[item.Housing].GetComponent<MeshRenderer>();
                var plate = parts[item.Plate].GetComponent<MeshRenderer>().bounds;
                var ink = parts[item.Ink].GetComponent<MeshRenderer>().bounds;
                var tray = parts[item.RepairedPart].GetComponent<MeshRenderer>().bounds;
                var baseBounds = parts["EspressoTrayBase"].GetComponent<MeshRenderer>().bounds;
                Check(parts["EspressoTrayBase"].gameObject.activeInHierarchy &&
                    parts["EspressoGauge"].gameObject.activeInHierarchy &&
                    parts["EspressoWear"].gameObject.activeInHierarchy &&
                    parts["EspressoTrayGrille"].gameObject.activeInHierarchy == repaired &&
                    housing.sharedMaterial.shader.name == "Universal Render Pipeline/Lit" &&
                    housing.sharedMaterial.GetFloat("_Metallic") < .30f &&
                    housing.sharedMaterial.GetFloat("_Smoothness") < .35f &&
                    model.transform.InverseTransformDirection(ink.center - plate.center).z > 0 &&
                    ink.size.magnitude > .05f &&
                    model.transform.InverseTransformDirection(tray.center - baseBounds.center).y > .01f,
                    "The satin body retains its gauge, scuffs and front badge. A fitted tray covers the exposed rails.");
            }

            if (item == Microwave)
                Check(parts["MicrowaveDoor"].TryGetComponent<MeshRenderer>(out var door) &&
                      door.sharedMaterials.Length == 2 && door.sharedMaterials[1].renderQueue >= 3000 &&
                      parts[item.Ink].GetComponent<MeshRenderer>().bounds.size.magnitude > .04f,
                    "The separate door keeps a transparent window and the badge has readable dimensions.");

            Check(parts[item.Housing].gameObject.activeInHierarchy &&
                parts[item.LightLayer].gameObject.activeInHierarchy == light &&
                parts[item.HeavyLayer].gameObject.activeInHierarchy == heavy &&
                parts[item.BrokenPart].gameObject.activeInHierarchy != repaired &&
                parts[item.RepairedPart].gameObject.activeInHierarchy == repaired &&
                parts[item.Plate].gameObject.activeInHierarchy && parts[item.Ink].gameObject.activeInHierarchy,
                $"{model.scene.name}: the model, brand, dirt layers and defect parts match the item state.");
        }

        void TextIncludes(params string[] snippets)
        {
            Canvas.ForceUpdateCanvases();
            var labels = Object.FindObjectsByType<Text>();
            Check(snippets.All(snippet => labels.Any(label => label.text.Contains(snippet) &&
                label.preferredWidth <= label.rectTransform.rect.width + 2f &&
                label.preferredHeight <= label.rectTransform.rect.height + 2f)),
                "Visible text fits: " + string.Join(" / ", snippets));
        }

        async Task<SearchPlayer> PlaceAndPickUpDoll(SearchSession search, SearchItem doll, SearchPlayer player,
            GameState state, Vector2 pointer)
        {
            await Tap(Key.Tab);
            player.Place(GameObject.Find("Yard Exit").transform);
            var camera = player.ViewCamera.transform;
            await AimAt(player, camera.position + Vector3.forward - Vector3.up * .55f);
            var forward = Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized;
            await Tap(Key.Tab);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
            await Frames();
            await Tap(Key.G);

            var collider = doll.GetComponent<CapsuleCollider>();
            var body = doll.GetComponent<Rigidbody>();
            Check(!state.Bag.TryGetPlacement(id, out _) && state.HeldItemId == null && collider.enabled &&
                !doll.GetComponent<BoxCollider>().enabled && !body.isKinematic && body.centerOfMass.y < collider.radius,
                $"G places the tilted doll with its rounded collider and low weight. {DescribeAimFailure(player, collider)}");
            var initialTilt = Vector3.Dot(doll.transform.up, forward);
            var minimumTilt = initialTilt;
            var maximumTilt = initialTilt;
            var deadline = Time.fixedTime + 6f;
            while (Time.fixedTime < deadline && !(minimumTilt < -.04f && maximumTilt > .2f &&
                Vector3.Angle(doll.transform.up, Vector3.up) < 3f && body.angularVelocity.magnitude < .18f))
            {
                var tilt = Vector3.Dot(doll.transform.up, forward);
                minimumTilt = Mathf.Min(minimumTilt, tilt);
                maximumTilt = Mathf.Max(maximumTilt, tilt);
                await Frames(1);
            }
            Check(minimumTilt < -.04f && maximumTilt > .2f &&
                Vector3.Angle(doll.transform.up, Vector3.up) < 3f && body.angularVelocity.magnitude < .18f,
                $"The placed doll rocks through vertical and settles upright (signed tilt {minimumTilt:F3} to " +
                $"{maximumTilt:F3}, final angle {Vector3.Angle(doll.transform.up, Vector3.up):F2}°, " +
                $"bottom {collider.bounds.min.y:F3} m, asleep {body.IsSleeping()}, " +
                $"angular speed {body.angularVelocity.magnitude:F3} rad/s).");

            await Tap(Key.F5);
            var placed = Read(slot)["world"].Single(row => (string)row["key"] == id);
            var savedRotation = placed["rotation"].ToObject<Quaternion>();
            Check(!(bool)placed["packed"] && Vector3.Angle(savedRotation * Vector3.up, Vector3.up) < 3f,
                "Saving the placed doll writes its settled world pose.");
            await Wait.Until(() => search == null, because: "the yard scene reloads after F5");
            var restored = await SearchReady();
            player = (SearchPlayer)Field(restored, "player");
            doll = FindItem(restored, id);
            collider = doll.GetComponent<CapsuleCollider>();
            var savedPosition = placed["position"].ToObject<Vector3>();
            Check(collider.enabled && Vector3.Distance(doll.transform.position, savedPosition) < .04f &&
                Vector3.Angle(doll.transform.up, Vector3.up) < 3f,
                "The reloaded yard restores the doll upright in the same place.");

            var aim = FindAim(player.ViewCamera.transform.position, collider);
            Check(aim.HasValue, $"The placed doll can be aimed at again. {DescribeAimFailure(player, collider)}");
            await AimAt(player, aim.Value);
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
            await Frames();
            Check(state.HeldItemId == id && doll.IsHeld, "LMB picks up the placed doll again.");
            await Tap(Key.Tab);
            InputSystem.QueueStateEvent(mouse, new MouseState());
            await Frames();
            await Click(1, pointer);
            Check(state.Bag.TryGetPlacement(id, out _), "The recovered doll fits back into the bag.");
            return player;
        }

        void CheckSeeds(SearchSession search)
        {
            var pile = Field(search, "pile");
            var area = (Rect)Field(pile, "pileArea");
            var findView = FindItem(search, id);
            var half = findView.GetComponent<BoxCollider>().size * .5f;
            var generate = pile.GetType().GetMethod("Generate", Members);
            IEnumerable<int> seeds = new[] { -19341, 12, 102, 2027, 3036, 6073, 9004, 50050 };
            if (item == DesktopComputer || item == Boombox || item == Typewriter || item == Speaker)
                seeds = seeds.Concat(Enumerable.Range(1, 24).Select(index => index * -7057));
            foreach (var seed in seeds)
            {
                object[] rows;
                try
                {
                    rows = ((Array)generate.Invoke(pile, new object[] { seed, 3, null, null })).Cast<object>().ToArray();
                }
                catch (TargetInvocationException error)
                {
                    throw new InvalidOperationException($"Generation failed for seed {seed}: {error.InnerException?.Message}", error);
                }
                var row = rows.Single(candidate => (string)Field(candidate, "key") == id);
                var pos = (Vector3)Field(row, "position");
                var rotation = (Quaternion)Field(row, "rotation");
                var dx = Mathf.Abs((rotation * Vector3.right).x) * half.x +
                    Mathf.Abs((rotation * Vector3.forward).x) * half.z;
                Check(rows.Length == StandardFinds && rows.Select(candidate => (string)Field(candidate, "key")).Distinct().Count() == rows.Length &&
                    area.Contains(new Vector2(pos.x, pos.z)) && pos.x - dx >= area.xMin - .001f,
                    $"Seed {seed} generates all finds with the find clear of the left aisle.");
            }
        }

        async Task Pour(SearchPlayer hero, bool yard)
        {
            var camera = hero.ViewCamera.transform;
            var forward = Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized;
            await AimAt(hero, camera.position + forward * .86f + Vector3.down * 1.6f);
            Check(Physics.Raycast(camera.position, camera.forward, out var hit, 3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider.name is "Floor" or "Asphalt",
                $"Ground under cursor: {hit.collider?.name}, player={hero.transform.position}, eye={camera.position}, aim={camera.forward}");
            TextIncludes("ЛКМ — лить бензин");
            var stream = GameObject.Find("Fuel stream").GetComponent<LineRenderer>();
            var film = GameObject.Find("Wet fuel").GetComponent<ParticleSystem>();
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
            await Frames(5);
            Check(stream.enabled && film.particleCount > 0 && Vector3.Distance(stream.GetPosition(11), hit.point) < .06f,
                $"Stream reaches ground, LMB={mouse.leftButton.isPressed}, {DescribeAimFailure(hero, hit.collider)}");
            if (yard)
            {
                await MoveKeys(Key.D, 15);
                await Capture("fuel-stream");
                Check(film.particleCount > 2, $"Walking leaves {film.particleCount} wet marks.");
            }
            InputSystem.QueueStateEvent(mouse, new MouseState());
            await Frames();
            Check(!stream.enabled && film.particleCount > 0 && !Read(slot)["homePaint"].Any(),
                "Releasing LMB stops pouring and keeps the wet film outside the slot.");
        }

        async Task CheckFire(SettlementSession shop, GameState game)
        {
            // The ordinary sale is complete. Provide both tools and foam together for a controlled test.
            var snapshot = Field(game, "current");
            snapshot.GetType().GetField("home", Members).SetValue(snapshot, new[]
            {
                new HomeItem { key = GasCan.Id, expedition = 3 },
                new HomeItem { key = Lighter.Id, expedition = 3 },
                new HomeItem { key = Extinguisher.Id, expedition = 3 }
            });
            await UseTrader("traderExit");
            var home = await SettlementReady("Home");
            var hero = (SearchPlayer)Field(home, "player");
            await Tap(Key.R);
            await Pour(hero, false);
            var trail = Field(home, "fuel");
            object[] Spots() => ((System.Collections.IEnumerable)Field(trail, "spots")).Cast<object>().ToArray();
            bool Lit(object spot) => (bool)Field(spot, "Burning");
            Vector3 Point(object spot) => (Vector3)Field(spot, "Point");
            var separate = Spots().Single();
            var film = GameObject.Find("Wet fuel").GetComponent<ParticleSystem>();
            var flames = GameObject.Find("Fuel flames").GetComponent<ParticleSystem>();
            var camera = hero.ViewCamera.transform;
            var side = camera.right;
            var direction = Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized;
            var startPoint = Point(separate) - side * .85f;
            await AimAt(hero, startPoint);
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
            var start = Time.time;
            while (Time.time - start < 1.3f) await Frames();
            var puddle = Spots().Last();
            Check((float)Field(puddle, "Radius") > .25f && Vector3.Distance(Point(puddle), startPoint) < .08f,
                $"Stationary pour forms a puddle at {Point(puddle)} near {startPoint}.");
            for (var i = 1; i <= 14; i++)
                await AimAt(hero, startPoint + direction * .08f * i);
            InputSystem.QueueStateEvent(mouse, new MouseState());
            await Frames();
            var end = Spots().Last();
            Check(Vector3.Distance(Point(end), startPoint) > .75f, $"Continuous stroke has {Spots().Length} spots.");
            await Tap(Key.R);
            await Tap(Key.DownArrow);
            await Tap(Key.R);
            TextIncludes("ЛКМ — поджечь бензин");
            await AimAt(hero, Point(end));
            await Click(1);
            Check(Lit(end) && !Lit(puddle) && !Lit(separate), "Click ignites only the end first.");
            var ignition = Time.time;
            while (Time.time - ignition < 1.6f) await Frames();
            Check(Spots().Where(s => s != separate).All(Lit) && !Lit(separate) && flames.particleCount > 0,
                "Fire runs along the connected trail only.");
            await AimAt(hero, Vector3.Lerp(Point(end), Point(puddle), .5f));
            await Capture("fuel-fire");
            await AimAt(hero, Point(separate));
            await Click(1);
            Check(Lit(separate), "A separate click lights the isolated patch.");
            await Tap(Key.R);
            await Tap(Key.DownArrow);
            await Tap(Key.R);
            await AimAt(hero, Point(separate));
            await Click(1);
            Check(!Spots().Contains(separate) && Spots().Contains(puddle) && Lit(puddle),
                "Foam removes only the burning fuel under its spray.");
            await Tap(Key.R);
            var scale = Time.timeScale;
            try
            {
                Time.timeScale = 6f;
                while (Time.time - ignition < 11.5f) await Frames();
                Check(!Spots().Contains(end) && Spots().Contains(puddle), "The puddle outlasts the trail.");
                while (Time.time - ignition < 15.5f) await Frames();
                Check(Spots().Length == 0 && film.particleCount == 0 && flames.particleCount == 0,
                    "Burnt fuel and flames disappear.");
                Time.timeScale = scale;
                await Tap(Key.UpArrow);
                await Tap(Key.UpArrow);
                await Tap(Key.R);
                await Pour(hero, false);
                await Tap(Key.Escape);
                var released = Time.time;
                Time.timeScale = 8f;
                while (Time.time - released < 30f) await Frames();
                var particles = new ParticleSystem.Particle[16];
                Check(film.GetParticles(particles) > 0 && particles[0].startColor.a is > 90 and < 160,
                    "Unlit fuel gradually fades.");
                while (Time.time - released < 61f) await Frames();
                Check(Spots().Length == 0 && film.particleCount == 0, "Unlit fuel disappears after a minute.");
            }
            finally { Time.timeScale = scale; }
        }

        async Task CheckFoam(SearchPlayer hero, string scene)
        {
            var yard = scene == "SecondYard";
            var camera = hero.ViewCamera.transform;
            var forward = Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized;
            await AimAt(hero, camera.position + forward * 1.1f + Vector3.down * 1.5f);
            Check(Physics.Raycast(camera.position, camera.forward, out var hit, 3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore),
                $"Crosshair reaches {hit.collider?.name}.");
            var jet = GameObject.Find("Foam jet").GetComponent<ParticleSystem>();
            var foam = GameObject.Find("Surface foam").GetComponent<ParticleSystem>();
            TextIncludes("ЛКМ — подавать пену");
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
            await Frames(18);
            var bubbles = new ParticleSystem.Particle[foam.main.maxParticles];
            var count = foam.GetParticles(bubbles);
            Check(jet.particleCount > 0 && count > 0 && bubbles.Take(count).All(b =>
                Vector3.Distance(b.position, hit.point) < .22f && b.startLifetime == 8f),
                $"Held LMB produces a jet and {count} temporary bubbles at the hit.");
            if (yard)
                await Capture("foam-jet");
            InputSystem.QueueStateEvent(mouse, new MouseState());
            await Frames();
            var released = Time.time;
            await Tap(yard ? Key.R : Key.Escape);
            while (Time.time - released < .4f) await Frames();
            Check(jet.particleCount == 0 && foam.particleCount > 0 && !Read(slot)["homePaint"].Any(),
                "Release stops the jet, the foam remains outside the slot.");
            if (scene != "Home") return;
            while (Time.time - released < 8.2f) await Frames();
            Check(foam.particleCount == 0, "All bubbles disappear after eight seconds outside spray mode.");
            await Tap(Key.R);
            await Click(1);
            Check(foam.particleCount > 0, "A second use leaves new foam without a refill.");
            await Tap(Key.Escape);
        }

        async Task PaintOtherColorsAtHome(SettlementSession session, GameState state)
        {
            // Start the color-specific check with the other variants in the isolated stock.
            var snapshot = Field(state, "current");
            snapshot.GetType().GetField("home", Members).SetValue(snapshot, new[]
            {
                new HomeItem { key = "spray-paint-blue", expedition = 3 },
                new HomeItem { key = "spray-paint-red", expedition = 3 }
            });
            await UseTrader("traderExit");
            session = await SettlementReady("Home");
            await Tap(Key.R);
            TextIncludes("ЛКМ — распылять");
            var player = (SearchPlayer)Field(session, "player");
            var eye = player.ViewCamera.transform.position;
            var wall = GameObject.Find("Left Wall").GetComponent<BoxCollider>();
            await AimAt(player, wall.ClosestPoint(eye));
            for (var attempt = 0; attempt < 8 &&
                Vector3.Distance(player.ViewCamera.transform.position, wall.ClosestPoint(player.ViewCamera.transform.position)) > 2.2f; attempt++)
                await MoveKeys(Key.W, 12);
            eye = player.ViewCamera.transform.position;
            var target = wall.ClosestPoint(eye);
            await AimAt(player, target);
            Check(Physics.Raycast(eye, player.ViewCamera.transform.forward, out var hit, 3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == wall,
                $"The player approaches and aims at the left wall. {DescribeAimFailure(player, wall)}");
            await Click(1);
            await Tap(Key.R);
            var blue = Read(slot)["homePaint"].Where(mark => (int)mark["color"] == 2).ToArray();
            Check(blue.Length > 0 && blue.All(mark => Mathf.Abs((float)mark["normal"]["y"]) < .1f),
                "Selecting the blue can paints a vertical home surface.");

            await Tap(Key.DownArrow);
            await Tap(Key.R);
            await PaintAtFeet(player, false);
            await Tap(Key.R);
            var marks = Read(slot)["homePaint"].ToArray();
            var expectedColors = canFoam ? new[] { 2, 3 } : new[] { 1, 2, 3 };
            Check(marks.Select(mark => (int)mark["color"]).ToHashSet().SetEquals(expectedColors),
                "The red can adds its color without replacing earlier home paint.");

            var prior = session;
            await Tap(Key.F5);
            await Wait.Until(() => prior == null, because: "the painted home scene unloads");
            session = await SettlementReady("Home");
            Check(PaintMeshes().Sum(mesh => mesh.sharedMesh.vertexCount) == marks.Length * 25 &&
                Read(slot)["homePaint"].ToArray().SequenceEqual(marks, JToken.EqualityComparer),
                "Reload rebuilds all saved colors on the original floor and wall surfaces.");
        }

        MeshFilter[] PaintMeshes() => Object.FindObjectsByType<MeshFilter>()
            .Where(mesh => mesh.name == "Spray paint" && mesh.sharedMesh.vertexCount > 0).ToArray();

        async Task PaintAtFeet(SearchPlayer player, bool stroke)
        {
            var view = player.ViewCamera.transform;
            var forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            await AimAt(player, view.position + forward * .9f + Vector3.down * 1.5f);
            Check(Physics.Raycast(view.position, view.forward, out var hit, 3f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && hit.collider.gameObject.scene == player.gameObject.scene,
                $"The normal crosshair ray reaches a paint surface ({hit.collider?.name}).");
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
            await Frames();
            if (stroke)
            {
                for (var index = 0; index < 4; index++)
                {
                    InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(62, 0));
                    await Frames();
                }
            }
            InputSystem.QueueStateEvent(mouse, new MouseState());
            await Frames();
        }

        async Task ViewRemoteBack(SettlementSession session)
        {
            var model = Bench(session).transform;
            var camera = ((Camera)Field(session, "viewCamera")).transform;
            var rear = camera.InverseTransformDirection(-model.up);
            var pitch = Mathf.Atan2(rear.y, rear.z) * Mathf.Rad2Deg + 180f;
            var yaw = Mathf.Atan2(rear.x, new Vector2(rear.y, rear.z).magnitude) * Mathf.Rad2Deg;
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 2 });
            await Frames();
            InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(-yaw, Mathf.DeltaAngle(0f, pitch)) / .55f);
            await Frames();
            Check(Vector3.Dot(-model.up, -camera.forward) > .99f,
                "Mouse rotation brings the rear face and its battery compartment into view.");

            var labelUp = camera.InverseTransformDirection(model.forward);
            var roll = Mathf.Atan2(labelUp.x, labelUp.y) * Mathf.Rad2Deg;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift));
            InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(-roll / .55f, 0));
            await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.QueueStateEvent(mouse, new MouseState());
            await Frames();
        }

        async Task CloseUp()
        {
            var isSpring = item == SpringToyIntact || item == SpringToyCrushed;
            var spring = isSpring ? Bench(Object.FindAnyObjectByType<SettlementSession>()) : null;
            var scaleBeforeZoom = spring != null ? spring.transform.localScale.x : 0f;
            if (isSpring)
                TextIncludes("ПКМ  Вращать");
            if (item == Flashlight)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 2 });
                await Frames();
                InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(-52, -65));
                await Frames();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
            }
            if (item == RotaryPhone)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 2 });
                await Frames();
                InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(0, -55));
                await Frames();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
            }
            if (item == Vcr || item == Boombox || item == Typewriter)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 2 });
                await Frames();
                InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(0, -42));
                await Frames();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
            }
            if (item == CrtMonitor)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 2 });
                await Frames();
                InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(327, 0));
                await Frames();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
            }

            for (var notch = 0; notch < 4; notch++)
            {
                InputSystem.QueueDeltaStateEvent(mouse.scroll, new Vector2(0, 120));
                await Frames();
            }
            if (isSpring)
                Check(spring.transform.localScale.x > scaleBeforeZoom * 1.1f,
                    "The workbench frames the ribbon and zooms it with the mouse wheel.");
        }

        async Task Capture(string name)
        {
            await Wait.Until(() => !ShaderUtil.anythingCompiling, because: "the game view shaders are ready");
            await Frames();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            await Frames();
        }

        void CheckSpringSaleTable(SettlementSession session, GameState state)
        {
            var counter = Object.FindAnyObjectByType<CounterDisplay>();
            var quote = state.Quote(state.Home.Single());
            typeof(CounterDisplay).GetMethod("ShowTable", Members).Invoke(counter,
                new object[] { new[] { quote, quote }, Field(session, "catalog") });
            try
            {
                var copies = (List<GameObject>)Field(counter, "tableModels");
                var top = ((Collider)Field(counter, "surface")).bounds.max.y;
                Check(copies.Count == 2 && Vector3.Distance(copies[0].transform.position, copies[1].transform.position) > .2f &&
                    copies.All(copy => Mathf.Abs(copy.GetComponentInChildren<SkinnedMeshRenderer>().bounds.min.y - top) < .002f),
                    "The sale table fits two deformable ribbon models on its surface.");
            }
            finally
            {
                typeof(CounterDisplay).GetMethod("Hide", Members).Invoke(counter, null);
            }
        }

        async Task CheckSpring(SearchItem view)
        {
            if (item != SpringToyCrushed)
            {
                await CheckSqueeze(view, "Удерживать E — Сжать витки", .75f);
                return;
            }

            await Capture($"{id}-inspection");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
            await Frames(20);
            Check(view.GetComponentInChildren<SkinnedMeshRenderer>() == null &&
                view.GetComponent<SqueezableLoot>() == null && view.IsHeld,
                "Holding R leaves the permanently crushed ribbon in the same inspected pose.");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }

        async Task CheckSqueeze(SearchItem view, string hint, float widthRatio)
        {
            TextIncludes(hint);
            await Frames(8);
            await Capture($"{id}-inspection");
            var renderer = view.GetComponentInChildren<SkinnedMeshRenderer>();
            Check(renderer != null && renderer.GetBlendShapeWeight(0) == 0f, "The mesh starts relaxed.");
            var baked = new Mesh();
            try
            {
                var width = BakedWidth();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
                await Wait.Until(() => renderer.GetBlendShapeWeight(0) >= 99f,
                    because: "R visibly compresses the inspected mesh");
                var compressedRatio = BakedWidth() / width;
                Check(compressedRatio < widthRatio,
                    $"Held R reduces the actual mesh width by {1 - compressedRatio:P0}.");
                await Capture($"{id}-compressed");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Wait.Until(() => renderer.GetBlendShapeWeight(0) == 0f,
                    because: "the mesh returns to its relaxed pose");
                Check(view.IsHeld && Mathf.Abs(BakedWidth() - width) < .005f * width,
                    "Releasing R restores the original shape in hand.");
            }
            finally
            {
                Object.Destroy(baked);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            }

            float BakedWidth()
            {
                renderer.BakeMesh(baked);
                baked.RecalculateBounds();
                return baked.bounds.size.x;
            }
        }

        async Task CheckLavaMotion(GameObject model)
        {
            var drop = model.GetComponentsInChildren<Transform>().Single(part => part.name == "LavaWaxLower");
            var y = drop.localPosition.y;
            var scale = drop.localScale;
            await Wait.Until(() => Mathf.Abs(drop.localPosition.y - y) > .003f && (drop.localScale - scale).magnitude > .015f,
                because: "the warm wax drifts and stretches across rendered frames");
            Check(true, "Repaired wax moves more than 3 mm and visibly stretches with time.");
        }

        async Task UseTrader(string target)
        {
            var trader = await SettlementReady("Trader");
            typeof(SettlementSession).GetMethod("UpdateTraderTarget", Members)
                .Invoke(trader, new[] { Field(trader, target), true });
            await Frames();
        }

        async Task Tap(Key key)
        {
            await MoveKeys(key, 3);
            if (key is Key.Q or Key.Escape)
            {
                var search = Object.FindAnyObjectByType<SearchSession>();
                if (search != null && (float)Field(search, "inspectionExitStarted") >= 0f)
                    await Wait.Until(() => (float)Field(search, "inspectionExitStarted") < 0f,
                        because: "return from inspection to physical grip");
            }
            var settlement = Object.FindAnyObjectByType<SettlementSession>();
            if (settlement != null && Field(settlement,"mode").ToString() == "Departure")
                await MoveKeys(Key.Enter, 3);
        }

        async Task MoveKeys(Key key, int frames)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames(frames);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }

        async Task Click(ushort buttons, Vector2 position = default)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = buttons, position = position });
            await Frames();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            await Frames();
        }

        async Task AimAt(SearchPlayer player, Vector3 world)
        {
            var view = player.ViewCamera.transform;
            mouse.MakeCurrent();
            var angles = Quaternion.LookRotation(world - view.position).eulerAngles;
            var current = view.eulerAngles;
            InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(
                Mathf.DeltaAngle(current.y, angles.y), -Mathf.DeltaAngle(current.x, angles.x)) / .11f);
            await Frames();
        }
    }

    private static bool Flag(HomeItem item, string name) => (bool)typeof(HomeItem).GetProperty(name, Members).GetValue(item);

    private static JObject Read(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);

    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);

    private static GameState State(SearchSession session) => (GameState)Field(session, "state");

    private static GameObject Bench(SettlementSession session) => (GameObject)Field(Field(session, "workbench"), "displayed");

    private static GameObject Counter(SettlementSession session) => (GameObject)Field(Field(session, "counter"), "displayed");

    private static SearchItem FindItem(SearchSession session, string id) =>
        ((SearchItem[])Field(session, "items")).Single(item => item.Id == id);

    private static Vector3? FindAim(Vector3 origin, Collider collider)
    {
        var box = collider as BoxCollider;
        var bounds = collider.bounds;
        return (from x in new[] { 0f, -.34f, .34f }
                from y in new[] { .31f, 0f, -.31f }
                from z in new[] { 0f, -.34f, .34f }
                let sample = new Vector3(x, y, z)
                let point = box != null
                    ? box.transform.TransformPoint(box.center + Vector3.Scale(box.size, sample))
                    : bounds.center + Vector3.Scale(bounds.size, sample)
                where Physics.Raycast(origin, point - origin, out var hit, 3f, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && hit.collider == collider
                select (Vector3?)point).FirstOrDefault();
    }

    private static string DescribeAimFailure(SearchPlayer player, Collider shape)
    {
        var camera = player.ViewCamera.transform;
        var bounds = shape.bounds;
        var offset = bounds.center - camera.position;
        var blocker = "none";
        if (Physics.Raycast(camera.position, offset.normalized, out var hit, offset.magnitude + .1f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            blocker = $"{hit.collider.name} (tag={hit.collider.tag}, layer={LayerMask.LayerToName(hit.collider.gameObject.layer)}, distance={hit.distance:F3} m)";
        }

        return $"\nDiagnostics: player={player.transform.position:F3}, camera={camera.position:F3}, " +
               $"forward={camera.forward:F3}, target={bounds.center:F3}, boundsSize={bounds.size:F3}, " +
               $"distance={offset.magnitude:F3} m, angle={Vector3.Angle(camera.forward, offset):F1}°, " +
               $"collider={shape.name} (enabled={shape.enabled}, trigger={shape.isTrigger}, " +
               $"layer={LayerMask.LayerToName(shape.gameObject.layer)}), firstBlocker={blocker}";
    }

    private static async Task<SearchSession> SearchReady()
    {
        SearchSession session = null;
        await Wait.Until(() =>
        {
            session = Object.FindAnyObjectByType<SearchSession>();
            return session != null && Field(session, "state") != null && HasControl(session);
        }, because: "the yard has control");
        return session;
    }

    private static async Task<SettlementSession> SettlementReady(string sceneName)
    {
        SettlementSession session = null;
        await Wait.Until(() =>
        {
            session = Object.FindObjectsByType<SettlementSession>().FirstOrDefault(candidate =>
                candidate.gameObject.scene.name == sceneName && HasControl(candidate));
            return session != null;
        }, because: sceneName + " has control");
        return session;
    }

    private static bool HasControl(Component session) => Field(session, "scenes") is object coordinator &&
        (bool)coordinator.GetType().GetProperty("HasControl", Members).GetValue(coordinator);

    private static async Task Frames(int count = 3)
    {
        var until = Time.frameCount + count;
        await Wait.Until(() => Time.frameCount >= until);
    }
}
