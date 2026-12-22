namespace Eclipse.Core
{
    /// <summary>Zdroj intenzity deště (0–1) pro systémy, které nesmí záviset na Eclipse.World.</summary>
    public interface IRainProvider
    {
        float RainIntensity { get; }
    }
}
