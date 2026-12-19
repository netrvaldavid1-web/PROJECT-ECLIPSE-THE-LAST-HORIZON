using System;
using System.Collections.Generic;

namespace Eclipse.Narrative
{
    [Serializable]
    public sealed class DialogueChoice
    {
        public LocText text;
        public string next;
        public List<Condition> when = new();
        public List<Effect> set = new();
    }

    [Serializable]
    public sealed class DialogueNode
    {
        public string id;
        /// <summary>Volitelně jiný mluvčí než výchozí postava grafu (např. hráč, rádio).</summary>
        public LocText speaker;
        public LocText text;
        public List<Effect> set = new();
        public string next;
        public List<DialogueChoice> choices = new();
        /// <summary>Id skupinového hlasování: ve hře více hráčů volby s efekty nerozhoduje jeden hráč (GDD 8.4).</summary>
        public string groupVote;
    }

    [Serializable]
    public sealed class DialogueEntry
    {
        public List<Condition> when = new();
        public string node;
    }

    [Serializable]
    public sealed class DialogueGraph
    {
        public string id;
        public LocText speaker;
        /// <summary>První vstup, jehož podmínky platí, určí začátek rozhovoru (stav příběhu).</summary>
        public List<DialogueEntry> entries = new();
        public List<DialogueNode> nodes = new();

        public DialogueNode Find(string nodeId) => nodes.Find(n => n.id == nodeId);

        /// <summary>Kontrola dat: všechny odkazy vedou na existující uzly. Vrací seznam chyb.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            var ids = new HashSet<string>();
            foreach (var n in nodes)
                if (!ids.Add(n.id)) errors.Add($"{id}: duplicitní uzel {n.id}");
            void Ref(string from, string to) { if (!string.IsNullOrEmpty(to) && !ids.Contains(to)) errors.Add($"{id}: {from} → neexistující {to}"); }
            foreach (var e in entries) Ref("entry", e.node);
            foreach (var n in nodes)
            {
                Ref(n.id, n.next);
                foreach (var c in n.choices) Ref(n.id + "/choice", c.next);
                if (n.text == null || n.text.IsEmpty) errors.Add($"{id}: uzel {n.id} nemá text");
            }
            return errors;
        }
    }

    /// <summary>Průchod jedním rozhovorem. Čistá logika – UI jen zobrazuje Current a volá Continue/Choose.</summary>
    public sealed class DialogueRunner
    {
        readonly DialogueGraph _graph;
        readonly INarrativeContext _ctx;
        readonly List<DialogueChoice> _visible = new();

        public DialogueNode Current { get; private set; }
        /// <summary>Vyvolá se při vstupu do každého uzlu (hlas, animace, kamera).</summary>
        public event Action<DialogueNode> NodeEntered;
        /// <summary>Volba se poslala skupině k hlasování; rozhovor tím končí.</summary>
        public event Action<Voting.GroupVoteRequest> GroupVoteProposed;
        public bool IsFinished => Current == null;
        public IReadOnlyList<DialogueChoice> VisibleChoices => _visible;
        public DialogueGraph Graph => _graph;

        public DialogueRunner(DialogueGraph graph, INarrativeContext ctx)
        {
            _graph = graph ?? throw new ArgumentNullException(nameof(graph));
            _ctx = ctx;
        }

        /// <summary>Začne rozhovor; vrátí false, pokud žádný vstup neplatí. První uzel ohlásí i NodeEntered.</summary>
        public bool Start()
        {
            foreach (var e in _graph.entries)
                if (NarrativeLogic.CheckAll(e.when, _ctx)) { Enter(e.node); return Current != null; }
            Current = null;
            return false;
        }

        public string SpeakerName => Current?.speaker != null && !Current.speaker.IsEmpty ? Current.speaker.Get() : _graph.speaker?.Get();

        /// <summary>Pokračuje u uzlu bez voleb.</summary>
        public void Continue()
        {
            if (Current == null) return;
            if (_visible.Count > 0) throw new InvalidOperationException("Uzel má volby – použij Choose().");
            Enter(Current.next);
        }

        public void Choose(int visibleIndex)
        {
            if (Current == null) return;
            var c = _visible[visibleIndex];
            if (!string.IsNullOrEmpty(Current.groupVote) && c.set.Count > 0 && Voting.GroupVoteHub.Active)
            {
                var request = BuildVote(Current, c);
                Voting.GroupVoteHub.Propose(request);
                GroupVoteProposed?.Invoke(request);
                _visible.Clear();
                Current = null;
                return;
            }
            NarrativeLogic.ApplyAll(c.set, _ctx);
            Enter(c.next);
        }

        static Voting.GroupVoteRequest BuildVote(DialogueNode node, DialogueChoice chosen)
        {
            var r = new Voting.GroupVoteRequest { voteId = node.groupVote, prompt = node.text };
            for (int i = 0; i < node.choices.Count; i++)
            {
                var c = node.choices[i];
                if (c.set.Count == 0) continue; // „rozmyslím si to“ není možnost hlasování
                string id = "o" + i;
                r.options.Add(new Voting.GroupVoteOption { id = id, label = c.text, effects = new List<Effect>(c.set) });
                if (c == chosen) r.initiatorChoice = id;
            }
            return r;
        }

        void Enter(string nodeId)
        {
            _visible.Clear();
            if (string.IsNullOrEmpty(nodeId)) { Current = null; return; }
            Current = _graph.Find(nodeId) ?? throw new InvalidOperationException($"{_graph.id}: uzel {nodeId} neexistuje");
            NarrativeLogic.ApplyAll(Current.set, _ctx);
            foreach (var c in Current.choices)
                if (NarrativeLogic.CheckAll(c.when, _ctx)) _visible.Add(c);
            NodeEntered?.Invoke(Current);
        }
    }
}
