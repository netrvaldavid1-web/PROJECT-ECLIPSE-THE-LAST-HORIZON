using System;
using System.Collections.Generic;

namespace Eclipse.Narrative
{
    [Serializable]
    public sealed class QuestStep
    {
        public string id;
        public LocText objective;
        public List<Condition> completeWhen = new();
        public List<Effect> onComplete = new();
    }

    [Serializable]
    public sealed class QuestDefinition
    {
        public string id;
        /// <summary>"main" | "side" | "coop"</summary>
        public string kind = "main";
        public LocText title;
        public List<Condition> startWhen = new();
        public List<QuestStep> steps = new();
        public List<Effect> onComplete = new();
    }

    public enum QuestStatus { NotStarted, Active, Completed }

    /// <summary>
    /// Průběh úkolů jako stavové automaty nad příznaky světa (TDD 3.3). Čistá logika – testovaná.
    /// Stav úkolu se zrcadlí do příznaků "quest.&lt;id&gt;" = "active:&lt;krok&gt;" / "done", takže je ukládání jednoduché
    /// a podmínky jiných úkolů/dialogů se na něj mohou ptát.
    /// </summary>
    public sealed class QuestRunner
    {
        readonly List<QuestDefinition> _quests = new();
        readonly INarrativeContext _ctx;

        public event Action<QuestDefinition> Started;
        public event Action<QuestDefinition, QuestStep> StepCompleted;
        public event Action<QuestDefinition> Completed;

        public QuestRunner(INarrativeContext ctx) { _ctx = ctx; }

        public IReadOnlyList<QuestDefinition> Quests => _quests;

        public void Add(QuestDefinition q)
        {
            if (q == null || string.IsNullOrEmpty(q.id)) throw new ArgumentException("Úkol musí mít id");
            if (q.steps == null || q.steps.Count == 0) throw new ArgumentException($"Úkol {q.id} nemá kroky");
            _quests.Add(q);
        }

        static string FlagKey(QuestDefinition q) => "quest." + q.id;

        public QuestStatus StatusOf(QuestDefinition q)
        {
            string v = _ctx.Flags.Get(FlagKey(q));
            if (v == null) return QuestStatus.NotStarted;
            return v == "done" ? QuestStatus.Completed : QuestStatus.Active;
        }

        public int StepIndexOf(QuestDefinition q)
        {
            string v = _ctx.Flags.Get(FlagKey(q));
            if (v == null || !v.StartsWith("active:")) return -1;
            string stepId = v.Substring("active:".Length);
            return q.steps.FindIndex(s => s.id == stepId);
        }

        public QuestStep CurrentStep(QuestDefinition q)
        {
            int i = StepIndexOf(q);
            return i >= 0 ? q.steps[i] : null;
        }

        /// <summary>Vyhodnotí všechny úkoly; vrátí true, pokud se něco změnilo.</summary>
        public bool Evaluate()
        {
            bool changed = false;
            // Opakuje, dokud se stav ustaluje (efekt jednoho kroku může splnit další), max. 32 průchodů.
            for (int pass = 0; pass < 32; pass++)
            {
                bool any = false;
                foreach (var q in _quests) any |= EvaluateOne(q);
                changed |= any;
                if (!any) break;
            }
            return changed;
        }

        bool EvaluateOne(QuestDefinition q)
        {
            switch (StatusOf(q))
            {
                case QuestStatus.Completed:
                    return false;
                case QuestStatus.NotStarted:
                    if (!NarrativeLogic.CheckAll(q.startWhen, _ctx)) return false;
                    _ctx.Flags.Set(FlagKey(q), "active:" + q.steps[0].id);
                    Started?.Invoke(q);
                    return true;
                default:
                {
                    int i = StepIndexOf(q);
                    if (i < 0) { _ctx.Flags.Set(FlagKey(q), "active:" + q.steps[0].id); return true; }
                    var step = q.steps[i];
                    if (!NarrativeLogic.CheckAll(step.completeWhen, _ctx)) return false;
                    NarrativeLogic.ApplyAll(step.onComplete, _ctx);
                    StepCompleted?.Invoke(q, step);
                    if (i + 1 < q.steps.Count)
                        _ctx.Flags.Set(FlagKey(q), "active:" + q.steps[i + 1].id);
                    else
                    {
                        _ctx.Flags.Set(FlagKey(q), "done");
                        NarrativeLogic.ApplyAll(q.onComplete, _ctx);
                        Completed?.Invoke(q);
                    }
                    return true;
                }
            }
        }
    }
}
