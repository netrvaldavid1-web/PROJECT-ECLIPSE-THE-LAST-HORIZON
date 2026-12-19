using UnityEngine;

namespace Eclipse.Gameplay.Interaction
{
    /// <summary>
    /// Přechod mezi dvěma místy (servisní tunel, sklep, šachta). PROTOTYP: okamžitý přesun; ve fázi 8 přijde
    /// krátká animace/zatmívačka a ve fázi 4 přesun přes server (hráč „vstoupí“ do jiné buňky světa).
    /// </summary>
    public sealed class TravelDoor : MonoBehaviour, IInteractable
    {
        [SerializeField] Transform destination;
        [SerializeField] string promptCs = "Projít";
        [SerializeField] string promptEn = "Go through";

        // Jazyk řeší Eclipse.Narrative.Loc (Gameplay ho nevidí) – zatím česky, EN text je uložený pro lokalizaci (fáze 7).
        public string Prompt => promptCs;
        public string PromptEnglish => promptEn;
        public Vector3 InteractionPoint => transform.position + Vector3.up * 1f;

        public void Configure(Transform dest, string cs, string en) { destination = dest; promptCs = cs; promptEn = en; }

        public bool CanInteract(Interactor who) => destination != null;

        public void Interact(Interactor who)
        {
            var pc = who.GetComponent<PlayerController>();
            if (pc != null) pc.Teleport(destination.position, destination.eulerAngles.y);
            else who.transform.SetPositionAndRotation(destination.position, destination.rotation);
        }
    }
}
