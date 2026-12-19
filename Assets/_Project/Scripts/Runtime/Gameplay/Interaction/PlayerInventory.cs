using Eclipse.Core;
using UnityEngine;

namespace Eclipse.Gameplay.Interaction
{
    /// <summary>Inventář hráče ve scéně. Data drží čistá třída <see cref="Inventory"/>.</summary>
    public sealed class PlayerInventory : MonoBehaviour, ISaveable
    {
        [SerializeField] float capacityKg = 18f; // běžný batoh

        Inventory _inv;
        public Inventory Data => _inv ??= new Inventory(capacityKg);

        public string SaveId => "player.inventory";
        public string CaptureState() => JsonUtility.ToJson(Data.Capture());
        public void RestoreState(string json) => Data.Restore(JsonUtility.FromJson<Inventory.Snapshot>(json));
    }
}
