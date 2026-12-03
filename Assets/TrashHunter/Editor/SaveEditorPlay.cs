using System;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace TrashHunter.Authoring
{
    [InitializeOnLoad]
    internal static class SaveEditorPlay
    {
        private const string StartupPath = "Assets/TrashHunter/Scenes/Startup.unity";
        private const string PendingKey = "TrashHunter.SaveEditor.StartScenePending";
        private const string PreviousSceneKey = "TrashHunter.SaveEditor.PreviousStartScene";

        static SaveEditorPlay() => EditorApplication.playModeStateChanged += RestoreStartScene;

        internal static void Start(bool fromScratch)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (fromScratch && GameState.ResolveExplicitSlotFolder() != null)
                throw new InvalidOperationException("Каталог автослота задан параметрами запуска Unity. Снимите переопределение для старта с нуля.");

            var startup = AssetDatabase.LoadAssetAtPath<SceneAsset>(StartupPath);
            if (!startup)
                throw new InvalidOperationException("Сцена Startup не найдена.");

            if (fromScratch)
                SaveEditorSlots.SelectProfile(SaveEditorSlots.CreateProfile());

            SessionState.SetString(PreviousSceneKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool(PendingKey, true);
            EditorSceneManager.playModeStartScene = startup;
            EditorApplication.EnterPlaymode();
        }

        private static void RestoreStartScene(PlayModeStateChange change)
        {
            if (change is not (PlayModeStateChange.EnteredPlayMode or PlayModeStateChange.EnteredEditMode) ||
                !SessionState.GetBool(PendingKey, false))
                return;

            var path = SessionState.GetString(PreviousSceneKey, string.Empty);
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(path)
                ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            SessionState.EraseBool(PendingKey);
            SessionState.EraseString(PreviousSceneKey);
        }
    }
}
