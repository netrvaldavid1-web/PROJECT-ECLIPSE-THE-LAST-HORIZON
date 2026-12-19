using System;
using System.Collections.Generic;
using Eclipse.Core;
using Eclipse.Gameplay.Interaction;
using UnityEngine;

namespace Eclipse.Narrative
{
    /// <summary>
    /// Řídí příběh ve scéně: drží příznaky světa, vyhodnocuje úkoly a spouští rozhovory.
    /// Fáze 4: poběží na serveru; klienti dostanou stav příznaků a aktivních úkolů.
    /// </summary>
    public sealed class NarrativeDirector : MonoBehaviour, INarrativeContext, ISaveable, IEffectInterceptor
    {
        [SerializeField] TextAsset[] questFiles = Array.Empty<TextAsset>();
        [SerializeField] PlayerInventory inventory;
        [SerializeField] float evaluateInterval = 0.25f;

        readonly WorldFlags _flags = new();
        QuestRunner _quests;
        float _next;

        public WorldFlags Flags => _flags;
        public QuestRunner Quests => _quests ??= CreateRunner();
        public PlayerInventory Inventory { get => inventory; set => inventory = value; }

        /// <summary>Krátké zprávy pro HUD („Nový úkol: …“).</summary>
        public event Action<string> Notify;
        public event Action QuestsChanged;
        public event Action<DialogueRunner> DialogueStarted;

        /// <summary>False na klientovi: úkoly nevyhodnocuje, stav příběhu dostává ze serveru.</summary>
        public bool Authoritative { get; private set; } = true;
        Func<Effect, bool> _remoteEffects;
        /// <summary>Server: počet předmětů v celé skupině (úkolové podmínky). Null = jen vlastní inventář.</summary>
        public Func<string, int> PartyItemCount { get; set; }

        /// <summary>Přepne do režimu klienta: efekty (příznaky, předměty) posílá na server.</summary>
        public void SetRemote(Func<Effect, bool> forward)
        {
            _remoteEffects = forward;
            Authoritative = forward == null;
        }

        public bool Intercept(Effect e) => _remoteEffects != null && _remoteEffects(e);

        /// <summary>Nastaví příznak – na klientovi přes server.</summary>
        public void SetFlag(string key, string value) => NarrativeLogic.Apply(new Effect { op = "set", key = key, value = value }, this);

        void OnEnable() => _flags.Changed += OnFlagChanged;
        void OnDisable() => _flags.Changed -= OnFlagChanged;

        // Na klientovi odvodí hlášky o úkolech ze zrcadlených příznaků „quest.<id>“.
        void OnFlagChanged(string key)
        {
            if (Authoritative) return;
            if (key == null) { QuestsChanged?.Invoke(); return; }
            if (!key.StartsWith("quest.", StringComparison.Ordinal)) return;
            string id = key.Substring(6);
            foreach (var q in Quests.Quests)
            {
                if (q.id != id) continue;
                string v = _flags.Get(key);
                if (v == "done") Notify?.Invoke(Loc.T("Splněno: ", "Completed: ") + q.title.Get());
                else if (q.steps.Count > 0 && v == "active:" + q.steps[0].id) Notify?.Invoke(Loc.T("Nový úkol: ", "New objective: ") + q.title.Get());
            }
            QuestsChanged?.Invoke();
        }

        public string SaveId => "world.narrative";

        QuestRunner CreateRunner()
        {
            var r = new QuestRunner(this);
            foreach (var f in questFiles)
            {
                if (f == null) continue;
                var q = JsonUtility.FromJson<QuestDefinition>(f.text);
                r.Add(q);
            }
            r.Started += q => Notify?.Invoke(Loc.T("Nový úkol: ", "New objective: ") + q.title.Get());
            r.Completed += q => Notify?.Invoke(Loc.T("Splněno: ", "Completed: ") + q.title.Get());
            return r;
        }

        public void SetQuestFiles(TextAsset[] files) { questFiles = files; _quests = null; }

        void Start() { if (Authoritative) Evaluate(); }

        void Update()
        {
            if (!Authoritative || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + evaluateInterval;
            Evaluate();
        }

        public void Evaluate()
        {
            if (!Authoritative) return;
            if (Quests.Evaluate()) QuestsChanged?.Invoke();
        }

        /// <summary>Aktivní hlavní úkol pro HUD (první aktivní v pořadí souborů).</summary>
        public (QuestDefinition quest, QuestStep step) ActiveObjective()
        {
            foreach (var q in Quests.Quests)
                if (Quests.StatusOf(q) == QuestStatus.Active) return (q, Quests.CurrentStep(q));
            return (null, null);
        }

        public DialogueRunner BeginDialogue(DialogueGraph graph, Action<DialogueNode> onNode = null)
        {
            var runner = new DialogueRunner(graph, this);
            if (onNode != null) runner.NodeEntered += onNode;
            if (!runner.Start()) return null;
            DialogueStarted?.Invoke(runner);
            return runner;
        }

        // ---- INarrativeContext ----
        public int ItemCount(string itemId)
            => PartyItemCount != null ? PartyItemCount(itemId) : inventory != null ? inventory.Data.Count(itemId) : 0;

        public bool GiveItem(string itemId, int amount)
        {
            if (inventory == null) return false;
            bool ok = inventory.Data.TryAdd(itemId, amount, ItemCatalog.WeightOf(itemId));
            Notify?.Invoke(ok ? Loc.T("Získáno: ", "Received: ") + ItemCatalog.NameOf(itemId) : Loc.T("Batoh je plný.", "Backpack is full."));
            return ok;
        }

        public bool TakeItem(string itemId, int amount) => inventory != null && inventory.Data.TryRemove(itemId, amount);

        // ---- ISaveable ----
        public string CaptureState() => JsonUtility.ToJson(_flags.Capture());

        public void RestoreState(string json)
        {
            _flags.Restore(JsonUtility.FromJson<WorldFlags.Snapshot>(json));
            QuestsChanged?.Invoke();
        }
    }
}
