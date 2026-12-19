using System;
using System.Collections.Generic;
using Eclipse.Gameplay.Interaction;
using UnityEngine;

namespace Eclipse.Narrative.Coop
{
    /// <summary>
    /// Pojistka kooperativní mise (kap. 1, mise 4 „Rozhlas“): drží ji hráč, který u ní stojí, nebo ji zajistí klín.
    /// Stav je příznak světa (replikuje server): klíč = "held" / "wedged" / nenastaveno.
    /// Klínů lze použít max(0, 3 − počet hráčů): sólo 2, dva hráči 1, tři a více 0 – skupina musí spolupracovat.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class CoopFuse : MonoBehaviour, IInteractable
    {
        public const string WedgeItem = "fuse_wedge";
        static readonly List<CoopFuse> All = new();

        [SerializeField] NarrativeDirector director;
        [SerializeField] string flagKey = "ch1.m4.fuse_a";
        [SerializeField] List<Condition> activeWhen = new();
        [SerializeField] float holdRange = 2.2f;

        Interactor _holder; // jen u hráče, který pojistku drží (lokálně)
        float _graceUntil;  // klient: příznak se vrátí ze serveru až po RTT

        public string FlagKey => flagKey;
        public string State => director != null ? director.Flags.Get(flagKey) : null;
        public bool Secured => State != null;

        public void Configure(NarrativeDirector dir, string key, IEnumerable<Condition> when)
        {
            director = dir; flagKey = key; activeWhen = new List<Condition>(when);
        }

        void OnEnable() => All.Add(this);
        void OnDisable() { All.Remove(this); Release(); }

        public static int AllowedWedges => Math.Clamp(3 - Party.Count, 0, 2);

        static int UsedWedges()
        {
            int n = 0;
            foreach (var f in All) if (f.State == "wedged") n++;
            return n;
        }

        bool CanWedge(Interactor who) => who.Inventory != null && who.Inventory.Data.Count(WedgeItem) > 0 && UsedWedges() < AllowedWedges;

        public Vector3 InteractionPoint => transform.position;

        public string Prompt
        {
            get
            {
                if (State == "wedged") return Loc.T("Pojistka zajištěna klínem", "Fuse wedged");
                if (_holder != null) return Loc.T("Pustit pojistku", "Release the fuse");
                if (State == "held") return Loc.T("Pojistku drží někdo jiný", "Someone else is holding it");
                return Loc.T("Držet pojistku", "Hold the fuse");
            }
        }

        public bool CanInteract(Interactor who)
            => director != null && NarrativeLogic.CheckAll(activeWhen, director) && State != "wedged" && (State == null || _holder != null);

        public void Interact(Interactor who)
        {
            if (_holder != null) { Release(); return; }
            if (CanWedge(who))
            {
                NarrativeLogic.ApplyAll(new[]
                {
                    new Effect { op = "take", key = WedgeItem, value = "1" },
                    new Effect { op = "set", key = flagKey, value = "wedged" },
                }, director);
                who.ShowMessage(Loc.T("Pojistku jsi zajistil klínem.", "You wedged the fuse in place."));
                return;
            }
            _holder = who;
            _graceUntil = Time.unscaledTime + 1.5f;
            director.SetFlag(flagKey, "held");
            who.ShowMessage(Loc.T("Držíš pojistku. Neodcházej – jinak vyskočí.", "You're holding the fuse. Don't walk away or it pops."));
        }

        void Release()
        {
            if (_holder == null) return;
            _holder = null;
            if (director != null && State == "held") NarrativeLogic.Apply(new Effect { op = "remove", key = flagKey }, director);
        }

        void Update()
        {
            if (_holder == null) return;
            // Kdo odejde od pojistky (nebo ji mezitím někdo jiný změnil), ten ji pustí.
            bool lost = Time.unscaledTime > _graceUntil && State != "held";
            if (lost || Vector3.Distance(_holder.transform.position, transform.position) > holdRange)
            {
                var who = _holder;
                Release();
                who.ShowMessage(Loc.T("Pustil jsi pojistku.", "You let go of the fuse."));
            }
        }

        public static bool AllSecured(IEnumerable<string> keys, WorldFlags flags)
        {
            foreach (var k in keys) if (!flags.Has(k)) return false;
            return true;
        }
    }
}
