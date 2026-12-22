using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Eclipse.EditorTools
{
    /// <summary>Vývojové sestavení pro měření výkonu (složka Builds je mimo git). Měří BenchmarkRunner.</summary>
    public static class BenchmarkBuild
    {
        public const string Path = "Builds/Benchmark/Eclipse.exe";

        [MenuItem("Eclipse/Build Benchmark (dev)")]
        public static void Menu() => UnityEngine.Debug.Log(Build());

        public static string Build()
        {
            bool before = PlayerSettings.enableFrameTimingStats;
            // Dvojtečka v názvu hry je na Windows neplatná ve složce, kterou Unity při sestavení vytváří.
            // Vlastní název navíc oddělí uložené pozice měření od skutečné hry.
            string product = PlayerSettings.productName;
            PlayerSettings.productName = "Eclipse Benchmark";
            PlayerSettings.enableFrameTimingStats = true; // časy CPU/GPU jen pro toto sestavení
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = Path, target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development,
                });
                var s = report.summary;
                return $"{s.result}, {s.totalSize / 1048576} MB, {s.totalTime.TotalSeconds:F0} s, chyby {s.totalErrors}";
            }
            finally { PlayerSettings.enableFrameTimingStats = before; PlayerSettings.productName = product; AssetDatabase.SaveAssets(); }
        }
    }
}
