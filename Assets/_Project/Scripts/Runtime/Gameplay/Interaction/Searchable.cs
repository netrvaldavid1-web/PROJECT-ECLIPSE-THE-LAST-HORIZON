using System;
using System.Collections.Generic;
using Eclipse.Core;
using UnityEngine;

namespace Eclipse.Gameplay.Interaction
{
    /// <summary>Kontejner (skříň, zásuvka, kufr auta), který lze prohledat. Obsah dává smysl podle místa (GDD 5).</summary>
    public sealed class Searchable : MonoBehaviour, IInteractable, ISaveable
    {
        [Serializable]
        public struct Entry
        {
            public string itemId;
            public string displayName;
            public int amount;
            public float unitWeightKg;
        }

        [SerializeField] string containerName = "Skříňka";
        [SerializeField] List<Entry> contents = new();
        [SerializeField] string saveId;

        public bool Searched { get; private set; }
        public string Prompt => Searched ? $"{containerName} (prázdné)" : $"Prohledat: {containerName}";
        public Vector3 InteractionPoint => transform.position + Vector3.up * 0.5f;

        public string SaveId => saveId;
        [Serializable] sealed class State { public List<Entry> contents = new(); public bool searched; }
        public string CaptureState() => JsonUtility.ToJson(new State { contents = contents, searched = Searched });
        public void RestoreState(string json)
        {
            var s = JsonUtility.FromJson<State>(json);
            contents = s.contents ?? new List<Entry>(); Searched = s.searched;
        }

        public void SetSaveId(string id) => saveId = id;

        public void Configure(string name, params Entry[] entries)
        {
            containerName = name;
            contents = new List<Entry>(entries);
        }

        public bool CanInteract(Interactor who) => !Searched && who.Inventory != null;

        public void Interact(Interactor who)
        {
            var taken = new List<string>();
            for (int i = contents.Count - 1; i >= 0; i--)
            {
                var e = contents[i];
                if (who.Inventory.Data.TryAdd(e.itemId, e.amount, e.unitWeightKg))
                {
                    taken.Add(e.amount > 1 ? $"{e.displayName} ×{e.amount}" : e.displayName);
                    contents.RemoveAt(i);
                }
            }
            Searched = contents.Count == 0;
            who.ShowMessage(taken.Count == 0 ? (Searched ? "Nic tu není." : "Batoh je plný.") : "Nalezeno: " + string.Join(", ", taken));
        }
    }
}
