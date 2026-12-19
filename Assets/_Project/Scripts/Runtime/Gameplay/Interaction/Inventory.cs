using System;
using System.Collections.Generic;

namespace Eclipse.Gameplay.Interaction
{
    /// <summary>
    /// Realistický inventář s omezenou nosností (kg). Čistá logika bez Unity – testovatelná a serializovatelná.
    /// Příběhové předměty nemají hmotnost (GDD 4.5).
    /// </summary>
    [Serializable]
    public sealed class Inventory
    {
        readonly Dictionary<string, int> _counts = new();
        readonly Dictionary<string, float> _unitWeights = new();

        public float CapacityKg { get; }
        public float CurrentWeightKg { get; private set; }

        public Inventory(float capacityKg) { CapacityKg = capacityKg; }

        public IReadOnlyDictionary<string, int> Items => _counts;

        public int Count(string itemId) => _counts.TryGetValue(itemId, out int c) ? c : 0;
        public bool Has(string itemId, int amount = 1) => Count(itemId) >= amount;

        public bool CanAdd(float unitWeight, int amount) => CurrentWeightKg + unitWeight * amount <= CapacityKg + 1e-4f;

        public bool TryAdd(string itemId, int amount, float unitWeightKg)
        {
            if (string.IsNullOrEmpty(itemId)) throw new ArgumentException("itemId");
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (unitWeightKg < 0f) throw new ArgumentOutOfRangeException(nameof(unitWeightKg));
            if (!CanAdd(unitWeightKg, amount)) return false;
            _counts[itemId] = Count(itemId) + amount;
            _unitWeights[itemId] = unitWeightKg;
            CurrentWeightKg += unitWeightKg * amount;
            return true;
        }

        public bool TryRemove(string itemId, int amount = 1)
        {
            if (amount <= 0 || !Has(itemId, amount)) return false;
            int left = Count(itemId) - amount;
            CurrentWeightKg -= _unitWeights[itemId] * amount;
            if (CurrentWeightKg < 0f) CurrentWeightKg = 0f;
            if (left == 0) _counts.Remove(itemId); else _counts[itemId] = left;
            return true;
        }
    }
}
