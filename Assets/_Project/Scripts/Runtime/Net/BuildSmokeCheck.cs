#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Text;
using Eclipse.Narrative;
using Eclipse.UI;
using Eclipse.World;
using UnityEngine;
using UnityEngine.AI;

namespace Eclipse.Net
{
    /// <summary>
    /// Rychlá kontrola vývojového sestavení: „hra.exe -smoke slozka“. Hlídá to, co se v editoru chová jinak
    /// (písmo UI, shader deště, navigace NPC). Uloží snímky a výpis a hru ukončí.
    /// </summary>
    public sealed class BuildSmokeCheck : MonoBehaviour
    {
        string _dir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-smoke");
            if (i < 0 || i + 1 >= args.Length) return;
            var go = new GameObject("BuildSmokeCheck");
            DontDestroyOnLoad(go);
            go.AddComponent<BuildSmokeCheck>()._dir = args[i + 1];
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            yield return new WaitForSecondsRealtime(8f);
            var log = new StringBuilder();
            foreach (var a in FindObjectsByType<NavMeshAgent>()) log.AppendLine($"npc {a.name} naNavMeshi={a.isOnNavMesh} rychlost={a.velocity.magnitude:F2}");
            var ui = FindAnyObjectByType<GameUI>();
            var director = FindAnyObjectByType<NarrativeDirector>();
            foreach (var n in NoteTable.Shared.All) director.SetFlag("doc." + n.Id, "1");
            log.AppendLine("poznamky " + NoteTable.Shared.All.Count);
            yield return Shot("hud");
            ui.OpenTablet(TabletTab.Documents);
            ui.SelectDocument("harbor_01");
            yield return null;
            yield return Shot("tablet");
            ui.CloseTablet();

            // déšť venku na Harbor Lane
            var cam = new GameObject("SmokeCamera").AddComponent<Camera>();
            cam.depth = 100f; cam.transform.SetPositionAndRotation(new Vector3(0f, 1.7f, -70f), Quaternion.Euler(0f, 60f, 0f));
            FindAnyObjectByType<WeatherController>().SetWeatherImmediate(WeatherType.Rain);
            var rain = FindAnyObjectByType<RainController>();
            rain.Target = cam.transform;
            yield return new WaitForSecondsRealtime(3f);
            var r = rain.GetComponentInChildren<ParticleSystemRenderer>();
            log.AppendLine($"dest intenzita={rain.EffectiveIntensity:F2} castic={rain.GetComponentInChildren<ParticleSystem>().particleCount} material={(r.sharedMaterial != null ? r.sharedMaterial.shader.name : "CHYBI")}");
            yield return Shot("dest");

            // promočená ulice: kaluže musí odrážet zataženou oblohu, ne jasnou
            cam.transform.SetPositionAndRotation(new Vector3(38f, 1.7f, 4f), Quaternion.Euler(2f, 2f, 0f));
            var sky = FindAnyObjectByType<SkyLighting>();
            for (float w = 0f; w < 5f; w += Time.unscaledDeltaTime) { sky.ApplyImmediate(WeatherType.Rain, 1f, .6f); yield return null; }
            log.AppendLine($"odraz rezim={RenderSettings.defaultReflectionMode} textura={(RenderSettings.customReflectionTexture != null ? "ano" : "CHYBI")}");
            yield return Shot("mokro");
            File.WriteAllText(Path.Combine(_dir, "smoke.txt"), log.ToString());
            Application.Quit();
        }

        IEnumerator Shot(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name + ".png"));
            yield return new WaitForSecondsRealtime(.7f);
        }
    }
}
#endif
