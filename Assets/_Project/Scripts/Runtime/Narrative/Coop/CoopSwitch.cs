using System.Collections.Generic;
using Eclipse.Gameplay.Interaction;
using UnityEngine;

namespace Eclipse.Narrative.Coop
{
    /// <summary>Hlavní vypínač: zapne jen tehdy, když jsou všechny pojistky zajištěné (držené nebo zaklínované).</summary>
    public sealed class CoopSwitch : MonoBehaviour, IInteractable
    {
        [SerializeField] NarrativeDirector director;
        [SerializeField] List<string> fuseKeys = new();
        [SerializeField] List<Condition> activeWhen = new();
        [SerializeField] List<Effect> onSuccess = new();
        [SerializeField] string doneFlag = "ch1.radio_on";
        [SerializeField] Light statusLight;
        [SerializeField] AudioSource announcement;

        public void Configure(NarrativeDirector dir, IEnumerable<string> fuses, IEnumerable<Condition> when, IEnumerable<Effect> success,
                              string done, Light light, AudioSource audio)
        {
            director = dir; fuseKeys = new List<string>(fuses); activeWhen = new List<Condition>(when);
            onSuccess = new List<Effect>(success); doneFlag = done; statusLight = light; announcement = audio;
        }

        public Vector3 InteractionPoint => transform.position;
        bool Done => director != null && director.Flags.Has(doneFlag);
        public string Prompt => Loc.T("Zapnout hlavní vypínač", "Throw the main switch");

        public bool CanInteract(Interactor who) => director != null && !Done && NarrativeLogic.CheckAll(activeWhen, director);

        public void Interact(Interactor who)
        {
            if (!CoopFuse.AllSecured(fuseKeys, director.Flags))
            {
                who.ShowMessage(CoopFuse.AllowedWedges == 0
                    ? Loc.T("Pojistky vyskočily. Obě musí někdo držet, než zapneš.", "The fuses popped. Someone has to hold both before you switch on.")
                    : Loc.T("Pojistky vyskočily. Musí je někdo držet, nebo je zajisti klíny.", "The fuses popped. Hold them or wedge them first."));
                return;
            }
            NarrativeLogic.ApplyAll(onSuccess, director);
        }

        void OnEnable() { if (director != null) director.Flags.Changed += OnFlag; Refresh(false); }
        void OnDisable() { if (director != null) director.Flags.Changed -= OnFlag; }

        void OnFlag(string key) { if (key == null || key == doneFlag) Refresh(key == doneFlag); }

        void Refresh(bool justChanged)
        {
            if (statusLight != null) statusLight.color = Done ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.35f, 0.2f);
            if (justChanged && Done && announcement != null && announcement.clip != null) announcement.Play();
        }
    }
}
