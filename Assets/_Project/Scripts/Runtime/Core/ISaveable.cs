namespace Eclipse.Core
{
    /// <summary>
    /// Objekt, jehož stav se ukládá. SaveId musí být stabilní mezi spuštěními (nastavuje ho stavitel scény / designer).
    /// Stav je JSON vytvořený přes JsonUtility (malé, verzovatelné struktury).
    /// </summary>
    public interface ISaveable
    {
        string SaveId { get; }
        string CaptureState();
        void RestoreState(string json);
    }
}
