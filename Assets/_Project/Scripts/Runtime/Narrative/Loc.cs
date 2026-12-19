using System;

namespace Eclipse.Narrative
{
    /// <summary>
    /// Dvojjazyčný text CZ/EN přímo v datech příběhu. Prototyp – ve fázi 7 se texty přesunou do Unity Localization
    /// tabulek (klíč = id uzlu), formát dat je na to připravený.
    /// </summary>
    [Serializable]
    public sealed class LocText
    {
        public string cs;
        public string en;

        public string Get() => Loc.Language == "en" && !string.IsNullOrEmpty(en) ? en : cs ?? en ?? string.Empty;
        public bool IsEmpty => string.IsNullOrEmpty(cs) && string.IsNullOrEmpty(en);
        public override string ToString() => Get();
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Loc
    {
        /// <summary>"cs" (výchozí) nebo "en".</summary>
        public static string Language { get; set; } = "cs";

        public static string T(string cs, string en) => Language == "en" ? en : cs;
    }
}
