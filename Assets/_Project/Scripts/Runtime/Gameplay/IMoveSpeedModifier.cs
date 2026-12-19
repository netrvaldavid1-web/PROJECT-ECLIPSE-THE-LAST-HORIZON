namespace Eclipse.Gameplay
{
    /// <summary>Komponenta na hráči, která upravuje pohyb (únava, žízeň, zranění…). PlayerController je najde sám.</summary>
    public interface IMoveSpeedModifier
    {
        /// <summary>Násobitel rychlosti 0..1.</summary>
        float SpeedMultiplier { get; }
        /// <summary>Smí hráč sprintovat?</summary>
        bool CanSprint { get; }
        /// <summary>Volá PlayerController každý snímek – informace o aktuálním pohybu (pro výdej únavy).</summary>
        void ReportMovement(MoveMode mode, float speed, float deltaTime);
    }
}
