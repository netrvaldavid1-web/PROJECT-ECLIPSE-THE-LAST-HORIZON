using System;
using System.Collections.Generic;
using System.Globalization;

namespace Eclipse.Narrative
{
    /// <summary>
    /// Příznaky světa – jediné místo pravdy pro stav příběhu (TDD 3.3). Klíče s prefixem kapitoly, např. "ch1.k1".
    /// Hodnoty jsou řetězce; číselné operace je interpretují jako int.
    /// </summary>
    public sealed class WorldFlags
    {
        readonly Dictionary<string, string> _values = new();
        public event Action<string> Changed;

        public bool Has(string key) => _values.ContainsKey(key);
        public string Get(string key) => _values.TryGetValue(key, out var v) ? v : null;

        public int GetInt(string key)
            => _values.TryGetValue(key, out var v) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i) ? i : 0;

        public void Set(string key, string value)
        {
            if (string.IsNullOrEmpty(key)) throw new ArgumentException("key");
            if (_values.TryGetValue(key, out var old) && old == value) return;
            _values[key] = value;
            Changed?.Invoke(key);
        }

        public void Add(string key, int amount) => Set(key, (GetInt(key) + amount).ToString(CultureInfo.InvariantCulture));

        public void Remove(string key)
        {
            if (_values.Remove(key)) Changed?.Invoke(key);
        }

        public IReadOnlyDictionary<string, string> All => _values;

        [Serializable] public struct Pair { public string k; public string v; }
        [Serializable] public sealed class Snapshot { public List<Pair> items = new(); }

        public Snapshot Capture()
        {
            var s = new Snapshot();
            foreach (var kv in _values) s.items.Add(new Pair { k = kv.Key, v = kv.Value });
            return s;
        }

        public void Restore(Snapshot s)
        {
            _values.Clear();
            if (s?.items != null) foreach (var p in s.items) _values[p.k] = p.v;
            Changed?.Invoke(null);
        }
    }
}
