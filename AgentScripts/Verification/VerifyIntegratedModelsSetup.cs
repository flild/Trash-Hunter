using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class VerifyIntegratedModelsSetup
{
    private const string Slot = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string Key = "TrashHunter.ModelIntegration.Environment";

    public static string Prepare(string phase, string source = null)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(Key, false))
            throw new InvalidOperationException("Prepare in Edit Mode after restoring the previous fixture.");
        SessionState.SetBool(Key, true);
        SessionState.SetString(Key + Slot, Environment.GetEnvironmentVariable(Slot) ?? "");
        SessionState.SetString(Key + Locale, Environment.GetEnvironmentVariable(Locale) ?? "");
        SessionState.SetString(Key + "Scene", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        var folder = Path.GetFullPath(phase == "resume"
            ? $"Logs/I-230/U030-resume-{Guid.NewGuid():N}"
            : $"Logs/ModelIntegration/U030-{phase}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var fixture = source ?? (phase == "physical" ? "AgentScripts/Fixtures/i110-pile-measurement.json" : null);
        if (fixture != null)
            File.Copy(fixture, Path.Combine(folder, "slot.json"));
        Environment.SetEnvironmentVariable(Slot, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(
            "Assets/TrashHunter/Scenes/Startup.unity");
        return folder;
    }

    public static void Restore()
    {
        if (!SessionState.GetBool(Key, false))
            return;
        foreach (var name in new[] { Slot, Locale })
        {
            var value = SessionState.GetString(Key + name, "");
            Environment.SetEnvironmentVariable(name, string.IsNullOrEmpty(value) ? null : value);
            SessionState.EraseString(Key + name);
        }
        var scene = SessionState.GetString(Key + "Scene", "");
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(scene) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(scene);
        SessionState.EraseString(Key + "Scene");
        SessionState.EraseBool(Key);
    }
}