using Eclipse.Gameplay.Interaction;

namespace Eclipse.Gameplay.Survival
{
    /// <summary>Tabulka konzumovatelných předmětů a jejich účinků na potřeby.</summary>
    public static class ItemEffects
    {
        public readonly struct Effect
        {
            public readonly float Hydration, Satiety, Energy, Warmth;
            public readonly string Message;
            public Effect(string message, float hydration = 0f, float satiety = 0f, float energy = 0f, float warmth = 0f)
            { Message = message; Hydration = hydration; Satiety = satiety; Energy = energy; Warmth = warmth; }
        }

        static bool TryGet(string itemId, out Effect e)
        {
            switch (itemId)
            {
                case "water_bottle": e = new Effect("Napil ses.", hydration: 0.45f); return true;
                case "canned_food": e = new Effect("Najedl ses.", satiety: 0.35f, hydration: 0.05f); return true;
                default: e = default; return false;
            }
        }

        public static bool IsConsumable(string itemId) => TryGet(itemId, out _);

        public static bool TryConsume(Inventory inv, NeedsModel needs, string itemId, out string message)
        {
            if (inv == null || needs == null || !IsConsumable(itemId)) { message = "Tohle se nedá sníst."; return false; }
            if (!inv.Has(itemId)) { message = "Nemáš to u sebe."; return false; }
            TryGet(itemId, out Effect e);
            inv.TryRemove(itemId);
            if (e.Hydration != 0f) needs.Restore(Need.Hydration, e.Hydration);
            if (e.Satiety != 0f) needs.Restore(Need.Satiety, e.Satiety);
            if (e.Energy != 0f) needs.Restore(Need.Energy, e.Energy);
            if (e.Warmth != 0f) needs.Restore(Need.Warmth, e.Warmth);
            message = e.Message;
            return true;
        }
    }
}
