using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eclipse.World.Streaming
{
    /// <summary>
    /// Načítá buňky světa (scény „Cell_X_Z“ v Build Settings, 256 × 256 m) aditivně a asynchronně kolem cílů
    /// a uvolňuje vzdálené (s hysterezí). Buňky obsahují jen statickou geometrii bez NetworkObjectů,
    /// takže každý peer (server i klient) streamuje nezávisle kolem svých cílů – viz TDD §4.2.
    /// Najednou běží jen jedna operace načtení/uvolnění, aby nevznikaly špičky.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class CellStreamer : MonoBehaviour
    {
        /// <summary>Odkud brát pozice cílů. Výchozí = hlavní kamera. Server ho nastavuje na pozice všech hráčů.</summary>
        public static Action<List<Vector3>> TargetsProvider;
        public static CellStreamer Instance { get; private set; }

        [SerializeField, Min(0)] int loadRadius = 1;
        [SerializeField, Min(0)] int unloadRadius = 2;
        [SerializeField, Min(0.05f)] float interval = 0.5f;

        readonly Dictionary<CellCoord, string> _available = new();   // buňky v Build Settings
        readonly Dictionary<CellCoord, Scene> _loaded = new();
        readonly HashSet<CellCoord> _loadedKeys = new();
        readonly List<Vector3> _targets = new();
        readonly List<CellCoord> _toLoad = new(), _toUnload = new();
        AsyncOperation _busy;
        CellCoord _busyCell;
        bool _busyLoading;
        float _next;

        public int LoadRadius { get => loadRadius; set => loadRadius = Mathf.Max(0, value); }
        public int UnloadRadius { get => unloadRadius; set => unloadRadius = Mathf.Max(loadRadius, value); }
        public IReadOnlyCollection<CellCoord> LoadedCells => _loadedKeys;
        public IReadOnlyCollection<CellCoord> AvailableCells => _available.Keys;
        public bool IsBusy => _busy != null;

        void Awake()
        {
            Instance = this;
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                var path = UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(i);
                var name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (CellCoord.TryParse(name, out var c)) _available[c] = path;
            }
            // Buňky už otevřené (např. v editoru) převezmi jako načtené.
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (s.isLoaded && CellCoord.TryParse(s.name, out var c)) { _loaded[c] = s; _loadedKeys.Add(c); }
            }
        }

        void OnEnable() => Eclipse.Core.WorldReadiness.Provider = IsReadyAt;
        void OnDisable() { if (Eclipse.Core.WorldReadiness.Provider == (System.Func<Vector3, bool>)IsReadyAt) Eclipse.Core.WorldReadiness.Provider = null; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>
        /// Je pozice připravená? True, pokud pro její buňku žádná scéna neexistuje (obsah hlavní scény)
        /// nebo je buňka načtená. Chybějící buňku navíc hned zařadí – další Tick ji načte přednostně.
        /// </summary>
        public bool IsReadyAt(Vector3 position)
        {
            var c = WorldGrid.FromWorld(position);
            if (!_available.ContainsKey(c) || _loadedKeys.Contains(c)) return true;
            _next = 0f; // naplánuj hned
            return false;
        }

        void Update()
        {
            if (_busy != null)
            {
                if (!_busy.isDone) return;
                FinishBusy();
            }
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + interval;
            Tick();
        }

        /// <summary>Jeden krok plánování; veřejné kvůli testům.</summary>
        public void Tick()
        {
            if (_busy != null) return;
            _targets.Clear();
            if (TargetsProvider != null) TargetsProvider(_targets);
            else if (Camera.main != null) _targets.Add(Camera.main.transform.position);

            WorldGrid.PlanStreaming(_targets, loadRadius, Mathf.Max(loadRadius, unloadRadius), _loadedKeys, _toLoad, _toUnload);

            // uvolňování má přednost (paměť), pak nejbližší chybějící buňka, která existuje
            foreach (var c in _toUnload)
            {
                if (!_loaded.TryGetValue(c, out var scene) || !scene.isLoaded) { _loaded.Remove(c); _loadedKeys.Remove(c); continue; }
                _busy = SceneManager.UnloadSceneAsync(scene);
                if (_busy == null) continue;
                _busyCell = c; _busyLoading = false;
                return;
            }
            foreach (var c in _toLoad)
            {
                if (!_available.TryGetValue(c, out var path)) continue;
                _busy = SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
                if (_busy == null) continue;
                _busyCell = c; _busyLoading = true;
                return;
            }
        }

        void FinishBusy()
        {
            if (_busyLoading)
            {
                var s = SceneManager.GetSceneByPath(_available[_busyCell]);
                if (s.IsValid() && s.isLoaded) { _loaded[_busyCell] = s; _loadedKeys.Add(_busyCell); }
                else Debug.LogWarning($"[CellStreamer] Buňka {_busyCell} se nenačetla.");
            }
            else
            {
                _loaded.Remove(_busyCell); _loadedKeys.Remove(_busyCell);
            }
            _busy = null;
        }
    }
}
