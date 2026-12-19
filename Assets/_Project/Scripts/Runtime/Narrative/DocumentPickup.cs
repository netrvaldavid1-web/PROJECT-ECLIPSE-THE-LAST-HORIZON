using Eclipse.Gameplay.Interaction;
using UnityEngine;

namespace Eclipse.Narrative
{
    /// <summary>Dokument ve světě (dopis, leták, záznam). Přečtení ho uloží do archivu tabletu přes příznak "doc.&lt;id&gt;".</summary>
    public sealed class DocumentPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] NarrativeDirector director;
        [SerializeField] string documentId;
        [SerializeField] string titleCs;
        [SerializeField] string titleEn;

        public string Prompt => Loc.T("Přečíst: ", "Read: ") + Loc.T(titleCs, titleEn);
        public Vector3 InteractionPoint => transform.position;

        public void Configure(NarrativeDirector dir, string id, string cs, string en)
        {
            director = dir; documentId = id; titleCs = cs; titleEn = en;
        }

        public bool CanInteract(Interactor who) => director != null;

        public void Interact(Interactor who)
        {
            bool isNew = !director.Flags.Has("doc." + documentId);
            director.SetFlag("doc." + documentId, "1");
            who.ShowMessage(isNew ? Loc.T("Uloženo do tabletu: ", "Saved to tablet: ") + Loc.T(titleCs, titleEn)
                                  : Loc.T("Už máš v tabletu.", "Already in your tablet."));
            director.Evaluate();
        }
    }
}
