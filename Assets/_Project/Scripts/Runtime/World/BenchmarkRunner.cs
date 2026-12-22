#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Eclipse.World.Streaming;
using Unity.Profiling;
using UnityEngine;

namespace Eclipse.World
{
    /// <summary>
    /// Výkonnostní měření ve vývojovém sestavení: „hra.exe -benchmark vystup.csv“. Pevná stanoviště v ulicích Velmontu,
    /// na každém otočka kamery o 360° – jednou se vším a jednou bez zaparkovaných vozidel. Na konci hru ukončí.
    /// </summary>
    public sealed class BenchmarkRunner : MonoBehaviour
    {
        const float MeasureSeconds = 3f, WarmupSeconds = 1f;

        static readonly (string name, Vector3 pos)[] Stops =
        {
            ("Harbor_nabrezi", new Vector3(-10f, 1.7f, -70f)), ("Harbor_ulice", new Vector3(-100f, 1.7f, 60f)),
            ("Harbor_sever", new Vector3(40f, 1.7f, 175f)), ("OldQuarter", new Vector3(40f, 1.7f, 330f)),
            ("OldQuarter_x0", new Vector3(-30f, 1.7f, 440f)), ("Meridian", new Vector3(40f, 1.7f, 620f)),
            ("Meridian_sever", new Vector3(80f, 1.7f, 740f)), ("Kampus", new Vector3(230f, 1.7f, 330f)),
        };
        static readonly string[] VehiclePrefixes = { "Kestrel", "Auric", "Vellman", "Northline" };

        string _output;
        Camera _cam;
        readonly List<float> _frames = new(4096);
        readonly FrameTiming[] _timing = new FrameTiming[1];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-benchmark");
            if (i < 0 || i + 1 >= args.Length) return;
            var go = new GameObject("BenchmarkRunner");
            DontDestroyOnLoad(go);
            go.AddComponent<BenchmarkRunner>()._output = args[i + 1];
        }

        void LateUpdate()
        {
            // NetWorld nastavuje cíle streamování na hráče; při měření rozhoduje kamera.
            CellStreamer.TargetsProvider = AddCamera;
            foreach (var c in Camera.allCameras) if (c != _cam) c.enabled = false;
        }

        void AddCamera(List<Vector3> targets) { if (_cam != null) targets.Add(_cam.transform.position); }

        IEnumerator Start()
        {
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0; Application.runInBackground = true;
            _cam = new GameObject("BenchmarkCamera").AddComponent<Camera>();
            _cam.fieldOfView = 60f; _cam.farClipPlane = 1500f; _cam.depth = 100f;
            DontDestroyOnLoad(_cam.gameObject);
            yield return new WaitForSecondsRealtime(3f);
            // měření nesmí přepsat uloženou hru
            foreach (var m in FindObjectsByType<MonoBehaviour>()) if (m.GetType().Name == "SaveService") m.enabled = false;
            var time = FindAnyObjectByType<WorldTimeDriver>();

            var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            var pass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            var mem = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            var gfx = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Gfx Used Memory");

            var csv = new StringBuilder("misto;auta;fps;ms_prumer;ms_p95;ms_p99;cpu_hlavni;cpu_render;gpu;draw_calls;setpass;trojuhelniky_mil;pamet_MB;gfx_MB;nacteni_s\n");
            foreach (var (name, pos) in Stops)
            {
                _cam.transform.SetPositionAndRotation(pos, Quaternion.identity);
                float t0 = Time.realtimeSinceStartup;
                yield return null; yield return null;
                var streamer = CellStreamer.Instance;
                float idleSince = Time.realtimeSinceStartup;
                while (streamer != null && Time.realtimeSinceStartup - idleSince < 1.2f && Time.realtimeSinceStartup - t0 < 60f)
                {
                    if (streamer.IsBusy) idleSince = Time.realtimeSinceStartup;
                    yield return null;
                }
                float load = Time.realtimeSinceStartup - t0 - 1.2f;
                if (time != null) time.SetHour(10.5f);
                foreach (bool cars in new[] { true, false })
                {
                    if (!cars) SetVehicles(false);
                    for (float w = 0; w < WarmupSeconds; w += Time.unscaledDeltaTime) { Spin(w / WarmupSeconds); yield return null; }
                    _frames.Clear();
                    double cpu = 0, render = 0, gpu = 0, d = 0, tr = 0, sp = 0; int timed = 0;
                    for (float w = 0; w < MeasureSeconds; w += Time.unscaledDeltaTime)
                    {
                        Spin(w / MeasureSeconds);
                        yield return null;
                        _frames.Add(Time.unscaledDeltaTime * 1000f);
                        d += draws.LastValue; tr += tris.LastValue; sp += pass.LastValue;
                        FrameTimingManager.CaptureFrameTimings();
                        if (FrameTimingManager.GetLatestTimings(1, _timing) == 0) continue;
                        cpu += _timing[0].cpuMainThreadFrameTime; render += _timing[0].cpuRenderThreadFrameTime; gpu += _timing[0].gpuFrameTime; timed++;
                    }
                    if (!cars) SetVehicles(true);
                    int n = _frames.Count; float sum = 0; foreach (float f in _frames) sum += f;
                    _frames.Sort(); timed = Mathf.Max(1, timed);
                    csv.AppendLine(string.Format(CultureInfo.InvariantCulture,
                        "{0};{1};{2:F0};{3:F2};{4:F2};{5:F2};{6:F2};{7:F2};{8:F2};{9:F0};{10:F0};{11:F2};{12:F0};{13:F0};{14:F1}",
                        name, cars ? "ano" : "ne", 1000f * n / sum, sum / n, _frames[(int)(n * .95f)], _frames[(int)(n * .99f)],
                        cpu / timed, render / timed, gpu / timed, d / n, sp / n, tr / n / 1e6, mem.LastValue / 1048576.0, gfx.LastValue / 1048576.0, load));
                }
                File.WriteAllText(_output, csv.ToString());
                ScreenCapture.CaptureScreenshot(Path.ChangeExtension(_output, null) + "_" + name + ".png");
                yield return null; yield return null;
            }
            csv.AppendLine($"# {SystemInfo.graphicsDeviceName}; {SystemInfo.processorType}; {Screen.width}x{Screen.height}; {SystemInfo.graphicsDeviceType}; kvalita {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
            File.WriteAllText(_output, csv.ToString());
            draws.Dispose(); tris.Dispose(); pass.Dispose(); mem.Dispose(); gfx.Dispose();
            Application.Quit();
        }

        void Spin(float turn) => _cam.transform.rotation = Quaternion.Euler(4f, turn * 360f, 0f);

        readonly List<GameObject> _hidden = new();
        void SetVehicles(bool visible)
        {
            if (visible) { foreach (var g in _hidden) if (g != null) g.SetActive(true); _hidden.Clear(); return; }
            foreach (var g in FindObjectsByType<LODGroup>())
                if (Array.Exists(VehiclePrefixes, p => g.name.StartsWith(p, StringComparison.Ordinal))) { g.gameObject.SetActive(false); _hidden.Add(g.gameObject); }
        }
    }
}
#endif
