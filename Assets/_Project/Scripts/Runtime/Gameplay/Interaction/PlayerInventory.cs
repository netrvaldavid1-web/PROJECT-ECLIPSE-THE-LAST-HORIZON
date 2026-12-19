using UnityEngine;

namespace Eclipse.Gameplay.Interaction
{
    /// <summary>Inventář hráče ve scéně. Data drží čistá třída <see cref="Inventory"/>.</summary>
    public sealed class PlayerInventory : MonoBehaviour
    {
        [SerializeField] float capacityKg = 18f; // běžný batoh

        Inventory _inv;
        public Inventory Data => _inv ??= new Inventory(capacityKg);
    }
}
