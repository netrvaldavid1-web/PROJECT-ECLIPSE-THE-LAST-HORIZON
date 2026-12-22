#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Text;
using Eclipse.Core;
using Eclipse.Gameplay;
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
            yield return Characters(log);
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

        /// <summary>Postavy ve skutečném sestavení: načtené modely, chůze, řeč, vlasy ve větru.</summary>
        IEnumerator Characters(StringBuilder log)
        {
            var player = NetPlayer.Local;
            var body = player != null ? player.GetComponent<PlayerBody>() : null;
            log.AppendLine($"hrac postava={(body != null && body.Figure != null ? body.Figure.name : "CHYBI")}");
            foreach (var f in FindObjectsByType<CharacterAnimator>())
                foreach (var r in f.GetComponentsInChildren<SkinnedMeshRenderer>())
                    foreach (var m in r.sharedMaterials)
                        if (m == null || m.shader == null || !m.shader.isSupported || m.shader.name.Contains("Error")) log.AppendLine($"CHYBA material {f.name}/{r.name}");

            var rig = FindAnyObjectByType<PlayerCameraRig>();
            var cam = rig.Camera.transform;
            var input = player.GetComponent<PlayerInputReader>();
            var cc = player.GetComponent<CharacterController>();
            void Teleport(Vector3 p, float yaw) { cc.enabled = false; player.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f)); cc.enabled = true; }

            FindAnyObjectByType<WeatherController>().SetWeatherImmediate(WeatherType.Overcast);
            rig.enabled = false;
            Teleport(new Vector3(-8f, 0.2f, -72f), 90f);
            yield return new WaitForSecondsRealtime(1f);
            input.SetOverride(new Vector2(0f, 1f), sprint: true);
            for (float t = 0f; t < 1.6f; t += Time.unscaledDeltaTime)
            {
                Vector3 p = player.transform.position;
                cam.SetPositionAndRotation(p + new Vector3(1.6f, 1.4f, -2.4f), Quaternion.LookRotation(new Vector3(-1.4f, -.35f, 2.4f)));
                yield return null;
            }
            log.AppendLine($"beh rychlost={player.Controller.CurrentSpeed:F1}");
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, "beh.png"));
            yield return null;
            input.SetOverride(Vector2.zero);

            // portréty: hráč stojí před postavou, ta se na něj dívá a mluví; bouřkový vítr
            Wind.Speed = 9f;
            foreach (string n in new[] { "Lena", "Mara", "Tomas", "Irena", "Felix" })
            {
                var npc = Array.Find(FindObjectsByType<CharacterAnimator>(FindObjectsInactive.Include), f => f.name.StartsWith(n));
                if (npc == null) { log.AppendLine($"CHYBI {n}"); continue; }
                var root = npc.transform.parent;
                bool off = !root.gameObject.activeInHierarchy;
                if (off) root.gameObject.SetActive(true);
                var agent = root.GetComponent<NavMeshAgent>();
                if (agent != null) agent.speed = 0f;
                yield return new WaitForSecondsRealtime(.3f);
                float top = npc.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head).position.y + .07f;
                Teleport(root.position + root.forward * 1.9f + root.right * .5f + Vector3.up * .05f, root.eulerAngles.y + 180f);
                var face = npc.GetComponent<CharacterFace>();
                var head = new Vector3(root.position.x, top, root.position.z);
                Vector3 eye = head + root.forward * .85f + root.right * .12f;
                cam.SetPositionAndRotation(eye, Quaternion.LookRotation(head - Vector3.up * .06f - eye));
                yield return new WaitForSecondsRealtime(1.6f);
                yield return Shot("tvar_" + n);
                face.Speak(3f);
                eye = head + root.forward * 2.3f - root.right * .9f;
                cam.SetPositionAndRotation(eye, Quaternion.LookRotation(head - Vector3.up * .45f - eye));
                yield return new WaitForSecondsRealtime(1.6f);
                log.AppendLine($"{n} mluvi={npc.Talking} zeme={npc.transform.localPosition.y:F2} vitr={Wind.Speed:F1}");
                yield return Shot("rec_" + n);
                if (off) root.gameObject.SetActive(false);
            }
            rig.enabled = true;
        }

        IEnumerator Shot(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name + ".png"));
            yield return new WaitForSecondsRealtime(.7f);
        }
    }
}
#endif
