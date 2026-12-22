using System;
using System.Collections.Generic;
using System.IO;

namespace Eclipse.Narrative
{
    public readonly struct Bark
    {
        public readonly string Id;
        public readonly string Character;
        public readonly string Situation;
        public readonly string Cs;
        public readonly string En;

        public Bark(string id, string character, string situation, string cs, string en)
        {
            Id = id;
            Character = character;
            Situation = situation;
            Cs = cs;
            En = en;
        }
    }

    public sealed class BarkTable
    {
        readonly List<Bark> _all = new();
        readonly Dictionary<string, Dictionary<string, List<Bark>>> _index =
            new(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyList<Bark> All => _all;

        BarkTable() { }

        public static BarkTable Parse(string csv)
        {
            var table = new BarkTable();
            if (string.IsNullOrWhiteSpace(csv)) return table;

            using var reader = new StringReader(csv.TrimStart('\uFEFF'));
            string line;

            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var fields = line.Split(';');
                if (fields.Length != 5) continue;

                bool valid = true;
                for (int i = 0; i < fields.Length; i++)
                {
                    fields[i] = fields[i].Trim();
                    if (fields[i].Length == 0) valid = false;
                }

                if (!valid) continue;

                // Přeskočíme záhlaví.
                if (string.Equals(fields[0], "id", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(fields[1], "postava", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(fields[2], "situace", StringComparison.OrdinalIgnoreCase))
                    continue;

                var bark = new Bark(fields[0], fields[1], fields[2], fields[3], fields[4]);
                table.Add(bark);
            }

            return table;
        }

        void Add(Bark bark)
        {
            _all.Add(bark);

            if (!_index.TryGetValue(bark.Character, out var situations))
            {
                situations = new Dictionary<string, List<Bark>>(StringComparer.OrdinalIgnoreCase);
                _index.Add(bark.Character, situations);
            }

            if (!situations.TryGetValue(bark.Situation, out var list))
            {
                list = new List<Bark>();
                situations.Add(bark.Situation, list);
            }

            list.Add(bark);
        }

        public IReadOnlyList<Bark> For(string character, string situation)
        {
            if (character != null && situation != null &&
                _index.TryGetValue(character, out var situations) &&
                situations.TryGetValue(situation, out var list))
                return list;

            return Array.Empty<Bark>();
        }

        public static string SituationFor(bool night, float rain)
        {
            if (rain > 0.3f) return "rain";
            return night ? "night" : "idle";
        }

        public bool TryPick(string character, string situation, string lastId,
                            Random rng, out Bark bark)
        {
            bark = default;
            var options = For(character, situation);
            if (options.Count == 0) return false;

            // Výběr bez pomocného seznamu.
            int alternatives = 0;
            for (int i = 0; i < options.Count; i++)
            {
                if (!string.Equals(options[i].Id, lastId, StringComparison.Ordinal))
                    alternatives++;
            }

            if (alternatives == 0)
            {
                bark = options[rng.Next(options.Count)];
                return true;
            }

            int selected = rng.Next(alternatives);
            for (int i = 0; i < options.Count; i++)
            {
                if (string.Equals(options[i].Id, lastId, StringComparison.Ordinal))
                    continue;

                if (selected-- == 0)
                {
                    bark = options[i];
                    return true;
                }
            }

            return false;
        }
    }
}
