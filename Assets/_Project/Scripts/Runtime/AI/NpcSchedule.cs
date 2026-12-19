using System;
using System.Collections.Generic;

namespace Eclipse.AI
{
    /// <summary>Jedna položka denního režimu NPC: od které hodiny, co dělá a kde (id místa ve scéně).</summary>
    [Serializable]
    public struct ScheduleEntry
    {
        public float startHour;
        public string activity;
        public string placeId;

        public ScheduleEntry(float startHour, string activity, string placeId)
        {
            this.startHour = startHour; this.activity = activity; this.placeId = placeId;
        }
    }

    /// <summary>
    /// Denní režim NPC (úroveň B/C, TDD 7.1). Položky platí cyklicky přes půlnoc. Čistá logika – testovaná.
    /// </summary>
    [Serializable]
    public sealed class NpcSchedule
    {
        readonly List<ScheduleEntry> _entries;

        public NpcSchedule(IEnumerable<ScheduleEntry> entries)
        {
            _entries = new List<ScheduleEntry>(entries);
            if (_entries.Count == 0) throw new ArgumentException("Režim musí mít aspoň jednu položku.");
            foreach (var e in _entries)
                if (e.startHour < 0f || e.startHour >= 24f) throw new ArgumentOutOfRangeException(nameof(entries), "startHour musí být 0–24");
            _entries.Sort((a, b) => a.startHour.CompareTo(b.startHour));
        }

        public int Count => _entries.Count;

        /// <summary>Položka platná v danou hodinu. Před první položkou dne platí poslední položka předchozího dne.</summary>
        public ScheduleEntry At(float hourOfDay)
        {
            float h = ((hourOfDay % 24f) + 24f) % 24f;
            ScheduleEntry current = _entries[_entries.Count - 1];
            foreach (var e in _entries)
            {
                if (e.startHour <= h) current = e;
                else break;
            }
            return current;
        }
    }
}
