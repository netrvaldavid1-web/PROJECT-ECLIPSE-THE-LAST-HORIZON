namespace Eclipse.Core
{
    /// <summary>Zdroj herního času pro systémy, které nesmí záviset na konkrétní scéně (NPC, potřeby…).</summary>
    public interface IGameClockProvider
    {
        GameClock Clock { get; }
    }
}
