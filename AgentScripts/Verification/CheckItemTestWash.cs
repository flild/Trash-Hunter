using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TrashHunter;
using Unity.Pipeline.Scripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class CheckItemTestWash
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
        BindingFlags.NonPublic | BindingFlags.Public;
    private const string ScenePath = "Assets/TrashHunter/Scenes/ItemTest.unity";
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.ItemTestWash.Restore";
    private const string Fixture = "AgentScripts/Fixtures/gp010-ContainerSearch.json";
    private static readonly Type Grime = typeof(SearchItem).Assembly.GetType("TrashHunter.ItemGrime");

    public static object PrepareRoute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Run the ItemTest wash check with an isolated Editor slot.");

        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));
        var folder = Path.GetFullPath($"Logs/ItemRoutes/ItemTestWash-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        File.Copy(Fixture, Path.Combine(folder, "slot.json"));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        return new { folder };
    }

    public static void Restore()
    {
        var previous = SessionState.GetString(RestoreKey, "");
        if (previous == "") return;
        var values = JsonConvert.DeserializeObject<string[]>(previous);
        Environment.SetEnvironmentVariable(SaveDir, values[0]);
        Environment.SetEnvironmentVariable(Locale, values[1]);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(values[2] ?? "");
        SessionState.EraseString(RestoreKey);
    }

    public static async Task<object> RunRoute()
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/ItemTestWash-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Play ItemTest with the isolated wash fixture.");

        var firstFrame = Time.frameCount;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        int passed = 0;
        try
        {
            var session = Object.FindAnyObjectByType<SearchSession>();
            var player = Object.FindAnyObjectByType<SearchPlayer>();
            var state = (GameState)typeof(SearchSession).GetField("state", Members).GetValue(session);
            var hud = (SearchHud)typeof(SearchSession).GetField("hud", Members).GetValue(session);
            var prompt = (Text)typeof(SearchHud).GetField("prompt", Members).GetValue(hud);
            var items = (SearchItem[])typeof(SearchSession).GetField("items", Members).GetValue(session);
            var trays = Object.FindObjectsByType<ItemTestWashStation>();
            Check(trays.Length == 2 && session.gameObject.scene.path == ScenePath &&
                typeof(GameState).GetField("slot", Members).GetValue(state) == null, "Editor-only stations and no open slot");
            var mud = trays.Single(tray => tray.name == "Dirt tray").transform.Find("Packed dirt");
            var wash = trays.Single(tray => tray.name == "Rinse basin").transform.Find("Water surface");
            var camera = player.ViewCamera;
            var marker = new GameObject("ItemTest wash test aim").transform;

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                await Frames();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
            }
            await Aim(mud.position);
            Check(prompt.text.StartsWith("Грязь") && prompt.text.Contains("Поднесите вещь"), "Russian empty-hand hint");

            var radio = items.Single(item => item.Id == "handheld-radio-a");
            var pickup = new Vector3(.78f, 1.15f, -3.64f);
            radio.Place(pickup, Quaternion.identity);
            radio.GetComponent<Rigidbody>().isKinematic = true;
            Physics.SyncTransforms();
            var shape = (Collider)typeof(SearchItem).GetProperty("Shape", Members).GetValue(radio);
            await Aim(shape.bounds.center, .2f);
            Physics.Raycast(camera.transform.position, camera.transform.forward, out var firstHit, 3f);
            Check(firstHit.collider == shape, $"Pickup pose {player.transform.position}, camera {camera.transform.position}, " +
                $"forward {camera.transform.forward}, target {shape.bounds}, first hit {firstHit.collider?.name}, HUD {prompt.text}");
            await KeyState(Key.E);
            await KeyState();
            Check(state.HeldItemId == radio.Id, $"Short E grip, actual item {state.HeldItemId}, HUD {prompt.text}, " +
                $"keyboard {Keyboard.current?.name}, cursor {Cursor.lockState}");
            radio.GetComponent<Rigidbody>().isKinematic = false;

            await Aim(mud.position);
            await Wait.Until(() => prompt.text == "E  Испачкать", because: "the gripped radio reaches the dirt tray");
            await KeyState(Key.E);
            await KeyState();
            var overlay = Overlays(radio).First();
            Check(state.HeldItemId == radio.Id && HasDirt(radio) && Overlays(radio).Length == 3,
                "The dirt tray applies the authored three radio patches and keeps the grip");
            var original = Cells(radio);
            Check(original.All(mask => mask != 0), "Dry dirt mask starts filled");

            await Aim(wash.position);
            await Wait.Until(() => prompt.text == "Удерживайте E, чтобы отмыть", because: "the radio reaches the rinse basin");
            await KeyState(Key.E);
            await Wait.Until(() => Progress(radio) >= .42f, because: "rinsing makes partial progress");
            await KeyState();
            var partial = Progress(radio);
            var partialMask = ReadMask(overlay).GetPixels();
            Check(partial < 1f && partialMask.Any(pixel => pixel.r > .5f) &&
                partialMask.Any(pixel => pixel.b > .5f), "Partial mask has both dirt and wet marks");
            await Frames(12);
            Check(Mathf.Approximately(partial, Progress(radio)) && state.HeldItemId == radio.Id, "Release pauses washing without dropping");
            await KeyState(Key.E);
            await Wait.Until(() => !HasDirt(radio), because: "the second rinse removes the remaining dirt");
            await KeyState();
            Check(prompt.text == "Мойка · Вещь чистая" && ReadMask(overlay).GetPixels().All(pixel => pixel.r < .5f) &&
                ReadMask(overlay).GetPixels().Any(pixel => pixel.b > .5f), "Full rinse leaves temporary wetness");
            await Wait.Until(() => Overlays(radio).Length == 0, timeoutMs: 12000, because: "the radio dries");

            await Aim(mud.position);
            await Wait.Until(() => prompt.text == "E  Испачкать", because: "the washed radio returns to the dirt tray");
            await KeyState(Key.E);
            await KeyState();
            Check(HasDirt(radio) && Mathf.Approximately(Progress(radio), 0f) &&
                Cells(radio).SequenceEqual(original),
                "Reapplying dirt restores the original mask");
            await Aim(new Vector3(.78f, 1.5f, -2.2f));
            await KeyState(Key.E);
            await KeyState();
            Check(state.HeldItemId == null, "Short E still releases away from the trays");

            foreach (var item in items)
            {
                Grime.GetMethod("SoilPreview", Members).Invoke(null, new object[] { item });
                var patches = Overlays(item);
                Check(patches.Length > 0 && Cells(item).All(mask => mask != 0),
                    $"Dirt mask on {item.Id}");
                Grime.GetMethod("RinsePreview", Members).Invoke(item.GetComponent(Grime), new object[] { 2f });
                Check(!HasDirt(item) && patches.All(patch => ReadMask(patch).GetPixels().All(pixel => pixel.r < .5f)),
                    $"Clean mask on {item.Id}");
            }
            var teddy = items.Single(item => item.Id == "teddy-bear-a");
            Grime.GetMethod("SoilPreview", Members).Invoke(null, new object[] { teddy });
            var skin = teddy.GetComponentsInChildren<SkinnedMeshRenderer>().Single(renderer => renderer.name != "Grime overlay");
            skin.SetBlendShapeWeight(0, 60f);
            await Frames();
            Check(Overlays(teddy).Cast<SkinnedMeshRenderer>().All(patch => Mathf.Approximately(patch.GetBlendShapeWeight(0), 60f)),
                "The grime layer follows the toy deformation");
            Check(File.ReadAllBytes(Path.Combine(folder, "slot.json")).SequenceEqual(File.ReadAllBytes(Fixture)) &&
                Directory.GetFiles(folder).Length == 1, "The fixture was never written");
            var mug = items.Single(item => item.Id == "ceramic-mug-a");
            mug.Place(mud.position + new Vector3(0, .13f, .18f), Quaternion.identity);
            Grime.GetMethod("SoilPreview", Members).Invoke(null, new object[] { mug });
            radio.Place(mud.position + new Vector3(-.27f, .17f, .13f), Quaternion.Euler(0, 165, 0));
            Grime.GetMethod("SoilPreview", Members).Invoke(null, new object[] { radio });
            marker.position = new Vector3(0, .05f, -2.75f);
            marker.rotation = Quaternion.LookRotation(new Vector3(0, .83f, -4.65f) -
                (marker.position + Vector3.up * (camera.transform.position.y - player.transform.position.y)));
            player.Place(marker);
            Object.Destroy(marker.gameObject);
            await Frames();
            return new { phase = "route", passed, items = items.Length, frames = Time.frameCount - firstFrame, folder };

            async Task Aim(Vector3 point, float xOffset = 0f)
            {
                var eye = camera.transform.position.y - player.transform.position.y;
                marker.position = new Vector3(point.x + xOffset, .05f, -2.6f);
                marker.rotation = Quaternion.LookRotation(point - (marker.position + Vector3.up * eye));
                player.Place(marker);
                Physics.SyncTransforms();
                await Frames();
            }
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
        }

        async Task KeyState(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            await Frames();
        }

        void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException(message);
            passed++;
        }
    }

    private static Renderer[] Overlays(SearchItem item) => item.GetComponentsInChildren<Renderer>()
        .Where(renderer => renderer.name == "Grime overlay").ToArray();

    private static Texture2D ReadMask(Renderer overlay)
    {
        var properties = new MaterialPropertyBlock();
        overlay.GetPropertyBlock(properties);
        return (Texture2D)properties.GetTexture("_GrimeMask");
    }

    private static float Progress(SearchItem item) => (float)Grime.GetProperty("PreviewRinseProgress", Members)
        .GetValue(item.GetComponent(Grime));

    private static bool HasDirt(SearchItem item) => (bool)Grime.GetProperty("HasPreviewDirt", Members)
        .GetValue(item.GetComponent(Grime));

    private static ulong[] Cells(SearchItem item) =>
        ((IEnumerable)Grime.GetField("patches", Members).GetValue(item.GetComponent(Grime))).Cast<object>()
            .Select(patch => (ulong)patch.GetType().GetField("cells", Members).GetValue(patch)).ToArray();

    private static async Task Frames(int count = 3)
    {
        var target = Time.frameCount + count;
        await Wait.Until(() => Time.frameCount >= target, because: "the test frames advance");
    }
}
