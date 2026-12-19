using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.Narrative
{
    /// <summary>Oblast, která při vstupu hráče nastaví příznaky (např. "ch1.reached_pharmacy"). Jednorázová.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class FlagTrigger : MonoBehaviour
    {
        [SerializeField] NarrativeDirector director;
        [SerializeField] List<Effect> effects = new();
        [SerializeField] List<Condition> onlyIf = new();

        public void Configure(NarrativeDirector dir, IEnumerable<Effect> fx, IEnumerable<Condition> conditions = null)
        {
            director = dir;
            effects = new List<Effect>(fx);
            onlyIf = conditions != null ? new List<Condition>(conditions) : new List<Condition>();
            GetComponent<Collider>().isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (director == null || !other.CompareTag("Player")) return;
            if (!NarrativeLogic.CheckAll(onlyIf, director)) return;
            NarrativeLogic.ApplyAll(effects, director);
            director.Evaluate();
        }
    }
}
