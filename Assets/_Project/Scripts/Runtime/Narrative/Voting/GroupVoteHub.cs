using System;
using System.Collections.Generic;

namespace Eclipse.Narrative.Voting
{
    /// <summary>Jedna možnost skupinového hlasování: popisek a efekty, které server provede, když vyhraje.</summary>
    [Serializable]
    public sealed class GroupVoteOption
    {
        public string id;
        public LocText label;
        public List<Effect> effects = new();
    }

    /// <summary>Návrh hlasování z dialogu (GDD 8.4): klíčová volba se ve skupině nerozhoduje jednou osobou.</summary>
    [Serializable]
    public sealed class GroupVoteRequest
    {
        public string voteId;
        public LocText prompt;
        public List<GroupVoteOption> options = new();
        /// <summary>Volba hráče, který hlasování spustil – počítá se jako jeho hlas.</summary>
        public string initiatorChoice;
    }

    /// <summary>
    /// Most mezi příběhem/UI a síťovou vrstvou (UI ani Narrative nesmí záviset na netcode).
    /// Síť nastaví IsGroupSession/Propose/CastHandler a publikuje stav; UI ho jen zobrazuje.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class GroupVoteHub
    {
        public static Func<bool> IsGroupSession;
        public static Action<GroupVoteRequest> Propose;
        public static Action<string> CastHandler;

        public static VoteSnapshot Current { get; private set; }
        public static GroupVoteRequest CurrentRequest { get; private set; }
        public static event Action<VoteSnapshot, GroupVoteRequest> Changed;

        public static bool Active => IsGroupSession != null && IsGroupSession() && Propose != null;

        public static void Publish(VoteSnapshot snapshot, GroupVoteRequest request)
        {
            Current = snapshot;
            CurrentRequest = request;
            Changed?.Invoke(snapshot, request);
        }

        public static void Cast(string optionId) => CastHandler?.Invoke(optionId);

        public static string LabelOf(string optionId)
        {
            if (CurrentRequest == null) return optionId;
            foreach (var o in CurrentRequest.options)
                if (o.id == optionId) return o.label != null ? o.label.Get() : optionId;
            return optionId;
        }
    }
}
