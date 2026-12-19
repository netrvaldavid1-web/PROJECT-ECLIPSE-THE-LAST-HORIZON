using Eclipse.Narrative;

namespace Eclipse.Net
{
    /// <summary>Server: efekty z dialogu klienta – příznaky do sdíleného světa, předměty do inventáře toho hráče.</summary>
    public sealed class PlayerNarrativeContext : INarrativeContext
    {
        readonly NarrativeDirector _director;
        readonly NetPlayer _player;

        public PlayerNarrativeContext(NarrativeDirector director, NetPlayer player)
        {
            _director = director;
            _player = player;
        }

        public WorldFlags Flags => _director.Flags;
        public int ItemCount(string itemId) => _player.Inventory.Data.Count(itemId);

        public bool GiveItem(string itemId, int amount)
        {
            bool ok = _player.Inventory.Data.TryAdd(itemId, amount, ItemCatalog.WeightOf(itemId));
            _player.Interactor.ShowMessage(ok ? Loc.T("Získáno: ", "Received: ") + ItemCatalog.NameOf(itemId)
                                              : Loc.T("Batoh je plný.", "Backpack is full."));
            return ok;
        }

        public bool TakeItem(string itemId, int amount) => _player.Inventory.Data.TryRemove(itemId, amount);
    }
}
