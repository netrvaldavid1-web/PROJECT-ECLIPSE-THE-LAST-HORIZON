using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Eclipse.Narrative
{
    public sealed class Note
    {
        public string Id, Date, Author, TitleCs, TitleEn, Cs, En;
    }

    /// <summary>
    /// Nalezené poznámky (CSV: id;datum;autor;nazev_cs;nazev_en;cs;en). Archiv tabletu zná jen příznak "doc.&lt;id&gt;"
    /// – i po načtení uložené hry nebo u hráče, který poznámku sám nesebral – proto se texty hledají zde, ne v objektu ve scéně.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class NoteTable
    {
        const string ResourcePath = "Narrative/HarborNotes";
        static NoteTable _shared;

        readonly List<Note> _all = new();
        readonly Dictionary<string, Note> _byId = new(StringComparer.Ordinal);

        public IReadOnlyList<Note> All => _all;

        public static NoteTable Shared
        {
            get
            {
                if (_shared != null) return _shared;
                var asset = Resources.Load<TextAsset>(ResourcePath);
                if (asset == null) Debug.LogError("Chybí poznámky: Resources/" + ResourcePath);
                return _shared = Parse(asset != null ? asset.text : string.Empty);
            }
        }

        public bool TryGet(string id, out Note note) => _byId.TryGetValue(id ?? string.Empty, out note);

        public static NoteTable Parse(string csv)
        {
            var table = new NoteTable();
            using var reader = new StringReader((csv ?? string.Empty).TrimStart('\uFEFF'));
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                var f = line.Split(';');
                if (f.Length != 7 || f[0].Trim() == "id" || Array.Exists(f, string.IsNullOrWhiteSpace)) continue;
                var n = new Note { Id = f[0].Trim(), Date = f[1].Trim(), Author = f[2].Trim(), TitleCs = f[3].Trim(), TitleEn = f[4].Trim(), Cs = f[5].Trim(), En = f[6].Trim() };
                if (table._byId.TryAdd(n.Id, n)) table._all.Add(n);
            }
            return table;
        }

    }
}
