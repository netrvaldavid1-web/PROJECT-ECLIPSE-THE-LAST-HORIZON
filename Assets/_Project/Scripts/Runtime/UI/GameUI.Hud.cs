using System.Collections.Generic;
using Eclipse.Gameplay.Survival;
using Eclipse.Narrative;
using UnityEngine;
using UnityEngine.UIElements;

namespace Eclipse.UI
{
    public sealed partial class GameUI
    {
        sealed class Toast { public VisualElement El; public float Expire; }
        readonly struct NeedView
        {
            public readonly Need Need; public readonly string Name; public readonly string Mild; public readonly string Severe;
            public NeedView(Need n, string name, string mild, string severe) { Need = n; Name = name; Mild = mild; Severe = severe; }
        }

        VisualElement _objective, _toasts, _prompt;
        Label _objectiveTitle, _objectiveStep, _promptKey, _promptLabel;
        readonly List<Toast> _active = new();
        readonly Queue<string> _pending = new();
        readonly Dictionary<Need, NeedSeverity> _lastSeverity = new();
        readonly List<LogEntry> _log = new();
        string _promptText, _lastPolledPrompt;
        float _sessionStart;

        public readonly struct LogEntry
        {
            public readonly float Time; public readonly string Text;
            public LogEntry(float t, string s) { Time = t; Text = s; }
        }

        public IReadOnlyList<LogEntry> Log => _log;
        public int VisibleToastCount => _active.Count;
        public int QueuedToastCount => _pending.Count;
        public string PromptText => _promptText == null ? null : "[" + (_usingPad ? "A" : "E") + "] " + _promptText;
        public bool IsPromptVisible => _prompt != null && !_prompt.ClassListContains("hidden");

        void QueryElements(VisualElement root)
        {
            _objective = root.Q("objective");
            _objectiveTitle = root.Q<Label>("objective-title");
            _objectiveStep = root.Q<Label>("objective-step");
            _toasts = root.Q("toasts");
            _prompt = root.Q("prompt");
            _promptKey = root.Q<Label>("prompt-key");
            _promptLabel = root.Q<Label>("prompt-text");
            _active.Clear();
            QueryDialogue(root);
            QueryVote(root);
            QueryTablet(root);
        }

        // ---- cíl úkolu
        public void RefreshObjective()
        {
            if (_objective == null) return;
            if (_director == null) { _objective.AddToClassList("hidden"); return; }
            var (q, step) = _director.ActiveObjective();
            if (q == null) { _objective.AddToClassList("hidden"); return; }
            _objectiveTitle.text = q.title?.Get() ?? q.id;
            _objectiveStep.text = step?.objective?.Get() ?? string.Empty;
            _objectiveStep.EnableInClassList("hidden", string.IsNullOrEmpty(_objectiveStep.text));
            _objective.RemoveFromClassList("hidden");
        }

        /// <summary>Ruční nastavení cíle (testy/ladění), dokud se úkoly znovu nepřepočítají.</summary>
        public void SetObjective(string title, string step)
        {
            if (_objective == null) return;
            if (string.IsNullOrEmpty(title)) { _objective.AddToClassList("hidden"); return; }
            _objectiveTitle.text = title;
            _objectiveStep.text = step ?? string.Empty;
            _objectiveStep.EnableInClassList("hidden", string.IsNullOrEmpty(step));
            _objective.RemoveFromClassList("hidden");
        }

        // ---- výzva k interakci
        void PollPrompt()
        {
            string p = _interactor != null && _interactor.Current != null ? _interactor.Current.Prompt : null;
            if (p == _lastPolledPrompt) return;
            _lastPolledPrompt = p;
            if (p == null) HidePrompt(); else ShowPrompt(p);
        }

        public void ShowPrompt(string prompt)
        {
            _promptText = prompt;
            if (_promptLabel != null) _promptLabel.text = prompt;
            RefreshPromptVisibility();
        }

        public void HidePrompt()
        {
            _promptText = null;
            RefreshPromptVisibility();
        }

        void RefreshPromptVisibility()
        {
            _prompt?.EnableInClassList("hidden", string.IsNullOrEmpty(_promptText) || IsModalOpen);
        }

        // ---- zprávy
        /// <summary>Zpráva pro HUD i deník (notify, hlášky interakce, ukládání).</summary>
        public void Post(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            _log.Add(new LogEntry(Time.unscaledTime - _sessionStart, text));
            PushToast(text);
            if (IsTabletOpen && _tab == TabletTab.Journal) RefreshTablet();
        }

        public void PushToast(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            if (_active.Count >= MaxToasts || _toasts == null) { _pending.Enqueue(text); return; }
            var el = MakeEl("toast");
            el.pickingMode = PickingMode.Ignore;
            el.Add(MakeLabel(text, "toast__text"));
            _toasts.Add(el);
            _active.Add(new Toast { El = el, Expire = Time.unscaledTime + ToastSeconds });
            el.schedule.Execute(() => el.AddToClassList("toast--in")).ExecuteLater(30);
        }

        void UpdateToasts()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var t = _active[i];
                if (Time.unscaledTime < t.Expire) continue;
                _active.RemoveAt(i);
                var el = t.El;
                el.RemoveFromClassList("toast--in");
                el.schedule.Execute(() => el.RemoveFromHierarchy()).ExecuteLater(320);
            }
            while (_active.Count < MaxToasts && _pending.Count > 0) PushToast(_pending.Dequeue());
        }

        void ClearToasts()
        {
            foreach (var t in _active) t.El.RemoveFromHierarchy();
            _active.Clear();
            _pending.Clear();
            _toasts?.Clear();
        }

        // ---- přežití
        static readonly NeedView[] NeedViews =
        {
            new NeedView(Need.Hydration, "hydration", "Žízeň|Thirst", "Silná žízeň|Severe thirst"),
            new NeedView(Need.Satiety, "satiety", "Hlad|Hunger", "Silný hlad|Severe hunger"),
            new NeedView(Need.Energy, "energy", "Únava|Tiredness", "Vyčerpání|Exhaustion"),
            new NeedView(Need.Warmth, "warmth", "Chlad|Cold", "Podchlazení|Hypothermia"),
        };

        static string Pick(string pair)
        {
            int i = pair.IndexOf('|');
            return Loc.T(pair.Substring(0, i), pair.Substring(i + 1));
        }

        public void RefreshNeeds()
        {
            if (Root == null) return;
            foreach (var v in NeedViews)
            {
                var el = Root.Q("need-" + v.Name);
                if (el == null) continue;
                var sev = _needs != null && _needs.Model.IsRelevant(v.Need) ? _needs.Model.Severity(v.Need) : NeedSeverity.None;
                if (_lastSeverity.TryGetValue(v.Need, out var old) && old == sev) continue;
                _lastSeverity[v.Need] = sev;
                ApplyNeed(el, v, sev);
            }
        }

        /// <summary>Přímé nastavení závažnosti jedné potřeby (testy/ladění).</summary>
        public void SetNeedSeverity(Need need, NeedSeverity severity)
        {
            if (Root == null) return;
            foreach (var v in NeedViews)
                if (v.Need == need) ApplyNeed(Root.Q("need-" + v.Name), v, severity);
        }

        static void ApplyNeed(VisualElement el, NeedView v, NeedSeverity sev)
        {
            if (el == null) return;
            el.EnableInClassList("hidden", sev == NeedSeverity.None);
            el.EnableInClassList("need--mild", sev == NeedSeverity.Mild);
            el.EnableInClassList("need--severe", sev == NeedSeverity.Severe);
            var label = el.Q<Label>();
            if (label != null) label.text = Pick(sev == NeedSeverity.Severe ? v.Severe : v.Mild);
        }
    }
}
