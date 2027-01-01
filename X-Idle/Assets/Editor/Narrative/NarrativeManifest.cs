using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace After.Narrative.Editor
{
    public static class NarrativeManifest
    {
        public const string Introduction = "intro.MainBuilding";

        public static IReadOnlyDictionary<string, string> Load()
        {
            var docs = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Docs"));
            var coverage = Read(Path.Combine(docs, "NarrativeCoverage.csv"),
                "event_key,template_id,target_level,building_requirements");
            var cast = Read(Path.Combine(docs, "NarrativeCast.csv"),
                "speaker_id,display_name,comic_id,identity,building_type,extra_event,future_building," +
                "gameplay_keys,planned_keys,assignment,dossier_url");

            if (cast.Select(row => row[0]).Distinct(StringComparer.OrdinalIgnoreCase).Count() != cast.Length)
                throw new InvalidDataException("Duplicate speaker in the cast report.");

            var keys = coverage.Select(row => row[0]).Append(Introduction).ToArray();
            var owners = new Dictionary<string, string>();
            foreach (string key in keys)
            {
                string[] parts = key.Split('.');
                if (parts.Length < 2 || owners.ContainsKey(key))
                    throw new InvalidDataException($"Malformed or duplicate key '{key}'.");

                bool building = parts[0] is "build" or "upgrade" or "dismantle";
                var matches = cast.Where(row => row[9] == "approved" &&
                    (building ? row[4] == parts[1] : row[5] == key)).ToArray();
                if (matches.Length != 1 || string.IsNullOrWhiteSpace(matches[0][0]))
                    throw new InvalidDataException($"Expected one approved speaker for {key}.");
                owners.Add(key, matches[0][0]);
            }

            foreach (var row in cast)
            {
                var events = owners.Where(pair => pair.Value == row[0]).Select(pair => pair.Key).ToList();
                if (events.Count != int.Parse(row[8]) || events.Count(key => key != Introduction) != int.Parse(row[7]))
                    throw new InvalidDataException($"Coverage changed for {row[0]}. Review the cast report.");
            }
            return owners;
        }

        // Both generated manifests have fixed headers and no quoted or multiline fields.
        private static string[][] Read(string path, string header)
        {
            string[] lines = File.ReadAllLines(path);
            int width = header.Split(',').Length;
            if (lines.Length < 2 || lines[0] != header ||
                lines.Skip(1).Any(line => line.Contains('"') || line.Split(',').Length != width))
                throw new InvalidDataException($"Unexpected manifest format in {path}.");
            return lines.Skip(1).Select(line => line.Split(',')).ToArray();
        }
    }
}
