using System.Collections.Generic;

namespace Eclipse.Narrative
{
    /// <summary>
    /// PROTOTYP: katalog předmětů (název, hmotnost, kategorie). Ve fázi 6 nahradí ScriptableObject databáze předmětů.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ItemCatalog
    {
        public sealed class Item
        {
            public string Id; public string Cs; public string En; public float WeightKg; public string Category;
        }

        static readonly Dictionary<string, Item> Items = new()
        {
            ["water_bottle"] = new Item { Id = "water_bottle", Cs = "Láhev vody", En = "Water bottle", WeightKg = 0.55f, Category = "consumable" },
            ["canned_food"] = new Item { Id = "canned_food", Cs = "Konzerva", En = "Canned food", WeightKg = 0.4f, Category = "consumable" },
            ["bandage"] = new Item { Id = "bandage", Cs = "Obvaz", En = "Bandage", WeightKg = 0.05f, Category = "medical" },
            ["medicine_box"] = new Item { Id = "medicine_box", Cs = "Krabice léků", En = "Box of medicine", WeightKg = 1.2f, Category = "quest" },
            ["insulin"] = new Item { Id = "insulin", Cs = "Inzulin (chlazený)", En = "Insulin (chilled)", WeightKg = 0.2f, Category = "quest" },
            ["batteries_aa"] = new Item { Id = "batteries_aa", Cs = "Baterie AA", En = "AA batteries", WeightKg = 0.025f, Category = "resource" },
            ["key_pharmacy"] = new Item { Id = "key_pharmacy", Cs = "Klíč od lékárny", En = "Pharmacy key", WeightKg = 0f, Category = "key" },
            ["courier_tablet"] = new Item { Id = "courier_tablet", Cs = "Kurýrní tablet", En = "Courier tablet", WeightKg = 0f, Category = "story" },
            ["data_card"] = new Item { Id = "data_card", Cs = "Paměťová karta z tabletu", En = "Tablet memory card", WeightKg = 0f, Category = "story" },
            ["fuse_wedge"] = new Item { Id = "fuse_wedge", Cs = "Dřevěný klín na pojistku", En = "Wooden fuse wedge", WeightKg = 0.1f, Category = "tool" },
        };

        public static Item Find(string id) => id != null && Items.TryGetValue(id, out var i) ? i : null;
        public static string NameOf(string id) { var i = Find(id); return i == null ? id : Loc.T(i.Cs, i.En); }
        public static float WeightOf(string id) => Find(id)?.WeightKg ?? 0.1f;
        public static string CategoryOf(string id) => Find(id)?.Category ?? "misc";
    }
}
