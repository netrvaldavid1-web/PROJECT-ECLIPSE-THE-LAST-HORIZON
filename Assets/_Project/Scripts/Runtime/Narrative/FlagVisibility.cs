using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.Narrative
{
    /// <summary>Zapíná/vypíná objekty podle stavu příběhu (např. Mara se objeví až po kontrole tabletu).</summary>
    public sealed class FlagVisibility : MonoBehaviour
    {
        [SerializeField] NarrativeDirector director;
        [SerializeField] List<Condition> visibleWhen = new();
        [SerializeField] GameObject[] targets = System.Array.Empty<GameObject>();

        public void Configure(NarrativeDirector dir, IEnumerable<Condition> when, params GameObject[] objs)
        {
            director = dir; visibleWhen = new List<Condition>(when); targets = objs;
        }

        void OnEnable() { if (director != null) director.Flags.Changed += OnFlag; Refresh(); }
        void OnDisable() { if (director != null) director.Flags.Changed -= OnFlag; }
        void OnFlag(string _) => Refresh();

        public void Refresh()
        {
            if (director == null) return;
            bool on = NarrativeLogic.CheckAll(visibleWhen, director);
            foreach (var t in targets) if (t != null && t.activeSelf != on) t.SetActive(on);
        }
    }
}
