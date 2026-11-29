using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace TrashHunter.Authoring
{
    internal static class StoryEpisodeDocument
    {
        internal const string ResourceFolder = "Assets/TrashHunter/Resources/";
        internal const string DialoguePath = ResourceFolder + "TraderDialogue.json";
        private const string StoryPath = ResourceFolder + "ChapterStory.json";
        private const string QuestPath = ResourceFolder + "QuestCatalog.json";

        internal static JObject ReadDialogue(string json)
        {
            var document = JObject.Parse(json);
            if (document["topics"] is not JArray { Count: > 0 } topics ||
                topics.Any(topic => topic is not JObject))
                throw new InvalidOperationException($"Проверьте список тем в {DialoguePath}.");

            return document;
        }

        internal static string[] FactIds() => ReadIds(StoryPath, "facts");

        internal static string[] QuestIds() => ReadIds(QuestPath, "quests");

        internal static string Save(JObject document, string original)
        {
            var json = document.ToString(Formatting.Indented) + "\n";
            var loot = LootCatalog.Load();
            var story = StoryCatalog.Parse(File.ReadAllText(StoryPath), loot);
            var quests = QuestCatalog.Parse(File.ReadAllText(QuestPath), loot);
            DialogueCatalog.Parse(json, quests, story);
            CheckTextKeys(document, "ru");
            CheckTextKeys(document, "en");

            var temporaryPath = Path.Combine("Temp", $"TraderDialogue-{Guid.NewGuid():N}.json");
            try
            {
                File.WriteAllText(temporaryPath, json);
                if (File.ReadAllText(DialoguePath) != original)
                    throw new InvalidOperationException(
                        "TraderDialogue.json изменился на диске. Скопируйте нужные правки и откройте окно заново.");

                File.Replace(temporaryPath, DialoguePath, null);
            }
            finally
            {
                File.Delete(temporaryPath);
            }

            AssetDatabase.ImportAsset(DialoguePath, ImportAssetOptions.ForceSynchronousImport);
            return json;
        }

        private static string[] ReadIds(string path, string array) =>
            ReadArray(path, array).Values<string>("id").ToArray();

        private static JArray ReadArray(string path, string field) =>
            JObject.Parse(File.ReadAllText(path))[field] as JArray ??
            throw new InvalidOperationException($"Проверьте список «{field}» в {path}.");

        private static void CheckTextKeys(JObject document, string locale)
        {
            var path = ResourceFolder + $"Localization/{locale}.json";
            var keys = ReadArray(path, "entries").Values<string>("key").ToHashSet(StringComparer.Ordinal);
            foreach (var topic in document["topics"].OfType<JObject>())
            {
                CheckKey("textKey");
                CheckKey("replyKey");
                if (topic.Value<int>("action") == (int)DialogueAction.RecordStoryFact)
                {
                    CheckKey("confirmKey");
                    CheckKey("failureKey");
                }

                void CheckKey(string field)
                {
                    var key = topic.Value<string>(field);
                    if (!keys.Contains(key))
                        throw new InvalidOperationException(
                            $"Тема «{topic["id"]}». Ключ «{key}» ({field}) отсутствует в {locale.ToUpperInvariant()}.");
                }
            }
        }
    }
}
