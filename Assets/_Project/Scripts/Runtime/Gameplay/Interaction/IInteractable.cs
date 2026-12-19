using UnityEngine;

namespace Eclipse.Gameplay.Interaction
{
    /// <summary>Cokoli, s čím může hráč pracovat (dveře, předmět, skříň, NPC).</summary>
    public interface IInteractable
    {
        /// <summary>Text výzvy, např. „Otevřít dveře“. (Lokalizační klíče – fáze 3.)</summary>
        string Prompt { get; }
        bool CanInteract(Interactor who);
        void Interact(Interactor who);
        Vector3 InteractionPoint { get; }
    }
}
