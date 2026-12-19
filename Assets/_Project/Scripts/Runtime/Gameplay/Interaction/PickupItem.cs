using Eclipse.Core;
using UnityEngine;

namespace Eclipse.Gameplay.Interaction
{
    /// <summary>Předmět ve světě, který lze sebrat do inventáře.</summary>
    public sealed class PickupItem : MonoBehaviour, IInteractable, ISaveable
    {
        [SerializeField] string itemId = "water_bottle";
        [SerializeField] string displayName = "Láhev vody";
        [SerializeField] int amount = 1;
        [SerializeField] float unitWeightKg = 0.5f;
        [SerializeField] string saveId;

        public string Prompt => $"Sebrat: {displayName}";
        public Vector3 InteractionPoint => transform.position;
        public bool PickedUp { get; private set; }

        public void Configure(string id, string name, int count, float weightKg, string persistentId = null)
        {
            itemId = id; displayName = name; amount = count; unitWeightKg = weightKg;
            if (persistentId != null) saveId = persistentId;
        }

        public string SaveId => saveId;
        public string CaptureState() => PickedUp ? "1" : "0";
        public void RestoreState(string json)
        {
            PickedUp = json == "1";
            gameObject.SetActive(!PickedUp);
        }

        public bool CanInteract(Interactor who) => !PickedUp && who.Inventory != null;

        public void Interact(Interactor who)
        {
            if (!who.Inventory.Data.TryAdd(itemId, amount, unitWeightKg))
            {
                who.ShowMessage("Batoh je plný.");
                return;
            }
            PickedUp = true;
            who.ShowMessage($"Sebráno: {displayName}");
            gameObject.SetActive(false);
        }
    }
}
