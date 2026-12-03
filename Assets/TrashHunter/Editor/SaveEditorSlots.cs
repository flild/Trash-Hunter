using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace TrashHunter.Authoring
{
    internal static class SaveEditorSlots
    {
        private const string ProfilePrefix = "run-";
        private static string ProfileRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/SaveEditor"));

        internal static List<string> Profiles()
        {
            var profiles = new List<string> { GameState.DefaultEditorSlotFolder };
            if (Directory.Exists(ProfileRoot))
                profiles.AddRange(Directory.GetDirectories(ProfileRoot, ProfilePrefix + "*")
                    .OrderByDescending(path => path, StringComparer.Ordinal));
            return profiles;
        }

        internal static string CreateProfile()
        {
            var id = $"{ProfilePrefix}{DateTime.Now:yyyy-MM-dd_HH-mm-ss}-{Guid.NewGuid():N}";
            return Directory.CreateDirectory(Path.Combine(ProfileRoot, id)).FullName;
        }

        internal static string ProfileLabel(string path)
        {
            if (path == GameState.DefaultEditorSlotFolder)
                return "Основное сохранение";

            var name = Path.GetFileName(path);
            var suffix = name.LastIndexOf('-');
            if (name.StartsWith(ProfilePrefix, StringComparison.Ordinal) && suffix > ProfilePrefix.Length &&
                Guid.TryParseExact(name[(suffix + 1)..], "N", out _))
                return $"{name[ProfilePrefix.Length..suffix].Replace('_', ' ')} · {name.Substring(suffix + 1, 6)}";
            return name;
        }

        internal static void SelectProfile(string path)
        {
            if (path == GameState.DefaultEditorSlotFolder)
                SessionState.EraseString(GameState.EditorSaveProfileKey);
            else
                SessionState.SetString(GameState.EditorSaveProfileKey, path);
        }

        internal static string Read(string path, out string recoveryNotice)
        {
            recoveryNotice = null;
            if (!Directory.Exists(path))
                return null;

            using var state = CreateValidator();
            using var slot = new SaveSlot(path, state.Validate);
            var snapshot = slot.Load();
            recoveryNotice = slot.RecoveryNotice;
            return snapshot == null ? null : ToJson(snapshot);
        }

        internal static string Save(string path, string baseline, string draft)
        {
            using var state = CreateValidator();
            using var slot = new SaveSlot(path, state.Validate);
            var original = RequireUnchanged(slot, baseline);
            var snapshot = ParseDraft(draft, baseline);
            snapshot.revision = checked(original.revision + 1);
            snapshot.utcTicks = DateTime.UtcNow.Ticks;
            Write(slot, state, snapshot);
            return ToJson(snapshot);
        }

        internal static string Copy(string path, string baseline)
        {
            using var state = CreateValidator();
            using var source = new SaveSlot(path, state.Validate);
            var snapshot = RequireUnchanged(source, baseline);

            var destination = CreateProfile();
            using var copy = new SaveSlot(destination, state.Validate);
            Write(copy, state, snapshot);
            return destination;
        }

        internal static bool IsEditorSaveError(Exception error) =>
            SaveSlot.IsReadError(error) || error is JsonException || error is OverflowException;

        internal static JObject ParseJson(string json) => JObject.Parse(json, new JsonLoadSettings
        {
            DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
        });

        private static RunSnapshot ParseDraft(string draft, string baseline)
        {
            var edited = ParseJson(draft);
            var original = ParseJson(baseline);
            var originalFields = original.Properties().Select(property => property.Name);
            if (!new HashSet<string>(originalFields, StringComparer.Ordinal).SetEquals(
                    edited.Properties().Select(property => property.Name)))
                throw new InvalidDataException("Состав полей верхнего уровня изменился. Оставьте все поля исходного автослота.");

            foreach (var field in original.Properties())
                if (field.Value.Type != edited[field.Name].Type)
                    throw new InvalidDataException($"Тип значения поля {field.Name} изменился.");

            foreach (var name in new[] { "format", "runId", "revision", "utcTicks" })
                if (!JToken.DeepEquals(edited[name], original[name]))
                    throw new InvalidDataException($"Поле {name} управляется игрой.");

            return JsonUtility.FromJson<RunSnapshot>(edited.ToString(Formatting.None));
        }

        private static RunSnapshot RequireUnchanged(SaveSlot slot, string baseline)
        {
            var snapshot = slot.Load();
            if (snapshot == null || ToJson(snapshot) != baseline)
                throw new InvalidDataException("Автослот изменился на диске. Перечитайте его перед повторной попыткой.");
            return snapshot;
        }

        private static void Write(SaveSlot slot, GameState state, RunSnapshot snapshot)
        {
            if (!state.Validate(snapshot))
                throw new InvalidDataException("Данные противоречат правилам автослота. Проверьте предметы, прогресс и локацию.");
            if (!slot.TryWrite(snapshot, out var error))
                throw new InvalidDataException(error);
        }

        private static string ToJson(RunSnapshot snapshot) => JsonUtility.ToJson(snapshot, true);

        private static GameState CreateValidator()
        {
            var catalog = LootCatalog.Load();
            return new GameState(catalog, QuestCatalog.Load(catalog), StoryCatalog.Load(catalog));
        }
    }
}
