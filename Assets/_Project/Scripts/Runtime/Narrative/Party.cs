using System;

namespace Eclipse.Narrative
{
    /// <summary>Počet hráčů ve hře (dodává síťová vrstva). Sólo = 1. Úkoly podle něj škálují kooperaci.</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class Party
    {
        public static Func<int> CountProvider;
        public static int Count => CountProvider != null ? Math.Max(1, CountProvider()) : 1;
    }
}
