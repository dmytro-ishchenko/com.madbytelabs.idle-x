using System;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace After.Narrative.Editor
{
    // TextAsset imports do not participate in Unity's serialized object Undo.
    [InitializeOnLoad]
    internal static class RestorationTextEdit
    {
        private const string Path = "Assets/AssetDataBase/Resources/Restoration/Story.json";
        private const string History = "After.Narrative.Story.";

        [Serializable]
        private sealed class Edit
        {
            public string Key, Before, After, Title;
        }

        static RestorationTextEdit() => Undo.undoRedoEvent += OnUndoRedo;

        internal static Action Prepare(string key, string previous, string next)
        {
            var edit = new Edit { Key = key, Before = previous, After = next, Title = Undo.GetCurrentGroupName() };
            var slot = History + Undo.GetCurrentGroup();
            var write = PrepareWrite(key, previous, next);
            return () =>
            {
                write();
                SessionState.SetString(slot, JsonUtility.ToJson(edit));
            };
        }

        private static void OnUndoRedo(in UndoRedoInfo info)
        {
            var json = SessionState.GetString(History + info.undoGroup, "");
            if (string.IsNullOrEmpty(json)) return;
            var edit = JsonUtility.FromJson<Edit>(json);
            if (info.undoName != edit.Title) return;

            try
            {
                var oldValue = info.isRedo ? edit.Before : edit.After;
                var newValue = info.isRedo ? edit.After : edit.Before;
                PrepareWrite(edit.Key, oldValue, newValue)();
            }
            catch (Exception error)
            {
                Debug.LogError($"Could not synchronize '{edit.Key}' after Undo/Redo. Check {Path}. {error.Message}");
            }
        }

        private static Action PrepareWrite(string key, string previous, string next)
        {
            if (!AssetDatabase.IsOpenForEdit(Path) || new FileInfo(Path).IsReadOnly)
                throw new IOException($"Cannot edit {Path}.");
            var bytes = File.ReadAllBytes(Path);
            var bom = Encoding.UTF8.GetPreamble();
            bool hasBom = bytes.Take(bom.Length).SequenceEqual(bom);
            int offset = hasBom ? bom.Length : 0;
            var utf8 = new UTF8Encoding(hasBom, true);
            var json = utf8.GetString(bytes, offset, bytes.Length - offset);
            var text = EnglishToken(json, key);
            if ((string)text != previous)
                throw new InvalidDataException($"English copy for '{key}' differs in {Path}. Reconcile it before saving.");

            // Replace only this JSON string. Preserve formatting, other translations and metadata.
            var location = (IJsonLineInfo)text;
            int lineStart = 0;
            for (int line = 1; line < location.LineNumber; line++)
                lineStart = json.IndexOf('\n', lineStart) + 1;
            int end = lineStart + location.LinePosition;
            int start = end - 1;
            while (--start >= lineStart)
            {
                if (json[start] != '"') continue;
                int slash = start - 1;
                while (slash >= lineStart && json[slash] == '\\') slash--;
                if ((start - 1 - slash) % 2 == 0) break;
            }
            if (start < lineStart || json[end - 1] != '"')
                throw new InvalidDataException("Cannot locate the English JSON string for " + key);

            var updated = json.Substring(0, start) + JsonConvert.ToString(next) + json.Substring(end);
            if ((string)EnglishToken(updated, key) != next)
                throw new InvalidDataException("Invalid story edit for " + key);

            return () =>
            {
                var temp = Path + "." + Guid.NewGuid().ToString("N") + "~";
                try
                {
                    File.WriteAllText(temp, updated, utf8);
                    if (!File.ReadAllBytes(Path).SequenceEqual(bytes))
                        throw new IOException("Story.json changed during the edit. Reopen the line.");
                    File.Replace(temp, Path, null);
                    try
                    {
                        AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceSynchronousImport);
                    }
                    catch
                    {
                        // The package will roll back its tables if this final import fails.
                        if (File.ReadAllText(Path) == updated)
                        {
                            File.WriteAllBytes(temp, bytes);
                            File.Replace(temp, Path, null);
                            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceSynchronousImport);
                        }
                        throw;
                    }
                }
                finally
                {
                    if (File.Exists(temp)) File.Delete(temp);
                }
            };
        }

        private static JToken EnglishToken(string json, string key)
        {
            var line = JObject.Parse(json)["Lines"]?.SingleOrDefault(item => (string)item["Id"] == key);
            var token = line?["Translations"]?.SingleOrDefault(t => (string)t["Locale"] == "en")?["Text"];
            if (token?.Type != JTokenType.String)
                throw new InvalidDataException($"Missing English text for '{key}' in {Path}.");
            return token;
        }
    }
}
