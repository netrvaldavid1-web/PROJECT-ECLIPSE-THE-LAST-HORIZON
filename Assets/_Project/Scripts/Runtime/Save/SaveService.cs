using System;
using System.Collections.Generic;
using System.IO;
using Eclipse.Core;
using Eclipse.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Eclipse.Save
{
    /// <summary>
    /// Ukládání a načítání sólo hry: všechny ISaveable ve scéně + pozice hráče + herní čas.
    /// F5 = rychlé uložení, F9 = načtení (prototyp; menu ukládání přijde s hlavním menu).
    /// Automatické ukládání každých 5 minut (TDD 8).
    /// </summary>
    public sealed class SaveService : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField] MonoBehaviour clockSource; // IGameClockProvider
        [SerializeField] float autosaveMinutes = 5f;
        [SerializeField] string slot = "quicksave";

        float _nextAutosave;
        public event Action<string> Notify;

        public static string Folder => Path.Combine(Application.persistentDataPath, "saves");
        public string PathFor(string slotName) => Path.Combine(Folder, slotName + ".json");
        public string LastError { get; private set; }

        public void Bind(PlayerController p, MonoBehaviour clock) { player = p; clockSource = clock; }

        void Start() => _nextAutosave = Time.unscaledTime + autosaveMinutes * 60f;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f5Key.wasPressedThisFrame) Save(slot);
                if (kb.f9Key.wasPressedThisFrame) Load(slot);
            }
            if (autosaveMinutes > 0f && Time.unscaledTime >= _nextAutosave)
            {
                _nextAutosave = Time.unscaledTime + autosaveMinutes * 60f;
                Save("autosave", quiet: true);
            }
        }

        /// <summary>Po načtení hry (síťová vrstva rozešle stav klientům).</summary>
        public event Action Applied;

        // Ve hře více hráčů jsou ve scéně i kopie ostatních hráčů – ukládá se jen ten lokální.
        IEnumerable<ISaveable> FindSaveables()
        {
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                if (mb is not ISaveable s || string.IsNullOrEmpty(s.SaveId)) continue;
                if (mb.CompareTag("Player") && (player == null || mb.gameObject != player.gameObject)) continue;
                yield return s;
            }
        }

        public SaveGame Capture()
        {
            var game = new SaveGame
            {
                savedAtUtc = DateTime.UtcNow.ToString("o"),
                sceneName = SceneManager.GetActiveScene().name,
            };
            if (clockSource is IGameClockProvider c && c.Clock != null) game.clockTotalHours = c.Clock.TotalHours;
            if (player != null) { game.playerPosition = player.transform.position; game.playerYaw = player.transform.eulerAngles.y; }
            var seen = new HashSet<string>();
            foreach (var s in FindSaveables())
            {
                if (!seen.Add(s.SaveId)) { Debug.LogWarning($"Duplicitní SaveId '{s.SaveId}' – ukládá se jen první."); continue; }
                game.entries.Add(new SaveEntry { id = s.SaveId, json = s.CaptureState() });
            }
            return game;
        }

        public void Apply(SaveGame game)
        {
            if (clockSource is IGameClockProvider c && c.Clock != null)
            {
                int day = (int)Math.Floor(game.clockTotalHours / 24.0);
                c.Clock.SetTime(day, (float)(game.clockTotalHours - day * 24.0));
            }
            foreach (var s in FindSaveables())
            {
                string json = game.Get(s.SaveId);
                if (json != null) s.RestoreState(json);
            }
            if (player != null) player.Teleport(game.playerPosition, game.playerYaw);
            Applied?.Invoke();
        }

        public bool Save(string slotName, bool quiet = false)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                string path = PathFor(slotName);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, SaveSerializer.Serialize(Capture()));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path); // atomické nahrazení – pád uprostřed zápisu nepoškodí starší uložení
                if (!quiet) Notify?.Invoke("Hra uložena.");
                return true;
            }
            catch (Exception e)
            {
                LastError = e.Message;
                Debug.LogError("Uložení selhalo: " + e);
                Notify?.Invoke("Uložení selhalo.");
                return false;
            }
        }

        public bool Load(string slotName)
        {
            string path = PathFor(slotName);
            if (!File.Exists(path)) { Notify?.Invoke("Žádné uložení."); return false; }
            var err = SaveSerializer.TryDeserialize(File.ReadAllText(path), out var game);
            if (err != LoadError.None)
            {
                LastError = err.ToString();
                Notify?.Invoke("Uložení nelze načíst: " + err);
                return false;
            }
            Apply(game);
            Notify?.Invoke("Hra načtena.");
            return true;
        }
    }
}
