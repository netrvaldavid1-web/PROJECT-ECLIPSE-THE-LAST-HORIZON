using Eclipse.Gameplay.Interaction;
using UnityEngine;

namespace Eclipse.Narrative
{
    /// <summary>Postava (nebo předmět – rádio, tablet), se kterou lze mluvit. Obsah je v JSON grafu.</summary>
    public sealed class DialogueSpeaker : MonoBehaviour, IInteractable
    {
        [SerializeField] TextAsset dialogue;
        [SerializeField] NarrativeDirector director;
        [SerializeField] string verbCs = "Mluvit s";
        [SerializeField] string verbEn = "Talk to";

        DialogueGraph _graph;
        DialogueRunner _active;

        public DialogueGraph Graph => _graph ??= dialogue != null ? JsonUtility.FromJson<DialogueGraph>(dialogue.text) : null;
        public string Prompt => $"{Loc.T(verbCs, verbEn)}: {Graph?.speaker?.Get()}";
        public Vector3 InteractionPoint => transform.position + Vector3.up * 1.5f;

        public void Configure(TextAsset json, NarrativeDirector dir, string verbCzech = null, string verbEnglish = null)
        {
            dialogue = json; director = dir; _graph = null;
            if (verbCzech != null) verbCs = verbCzech;
            if (verbEnglish != null) verbEn = verbEnglish;
        }

        public bool CanInteract(Interactor who)
        {
            if (director == null || Graph == null) return false;
            if (_active != null && !_active.IsFinished) return false;
            // Mluvit lze, jen pokud pro aktuální stav příběhu existuje vstup do rozhovoru.
            foreach (var e in Graph.entries)
                if (NarrativeLogic.CheckAll(e.when, director)) return true;
            return false;
        }

        public void Interact(Interactor who)
        {
            _active = director.BeginDialogue(Graph);
            if (_active != null)
            {
                var look = who.transform.position - transform.position; look.y = 0;
                if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
            }
        }
    }
}
