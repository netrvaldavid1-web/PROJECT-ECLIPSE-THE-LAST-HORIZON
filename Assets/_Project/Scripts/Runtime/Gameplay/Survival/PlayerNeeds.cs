using System;
using Eclipse.Core;
using Eclipse.Gameplay.Interaction;
using UnityEngine;

namespace Eclipse.Gameplay.Survival
{
    /// <summary>Potřeby hráče (jídlo, voda, únava, teplo). Čas bere z herních hodin, ne z Time.deltaTime.</summary>
    public sealed class PlayerNeeds : MonoBehaviour, IMoveSpeedModifier, ISaveable
    {
        const float TickStepHours = 0.01f;     // ~1.2 s reálného času při 48min dni
        const float SkipThresholdHours = 0.5f; // větší skok = posun času (spánek), aktivita se ignoruje

        [SerializeField] SurvivalMode mode = SurvivalMode.Light;
        [SerializeField] MonoBehaviour clockSource;
        [SerializeField] string saveId = "player.needs";
        [SerializeField, Range(0f, 1f)] float coldExposure;
        [SerializeField, Range(0f, 1f)] float insulation = 0.5f;

        NeedsModel _model;
        IGameClockProvider _clock;
        double _lastHours;
        double _pendingHours;
        double _restCredit;
        ActivityLevel _activity;
        string _lastMessage = "";

        public NeedsModel Model => _model ??= new NeedsModel(mode);
        public string LastMessage => _lastMessage;
        public event Action Changed;

        /// <summary>Vnější vstup: 0 = teplo, 1 = silná zima (počasí, noc, Northridge).</summary>
        public float ColdExposure { get => coldExposure; set => coldExposure = Mathf.Clamp01(value); }
        /// <summary>Izolace oblečení 0..1.</summary>
        public float Insulation { get => insulation; set => insulation = Mathf.Clamp01(value); }

        public SurvivalMode Mode
        {
            get => mode;
            set { mode = value; Model.mode = value; Changed?.Invoke(); }
        }

        public string SaveId => saveId;
        public float SpeedMultiplier => Model.SpeedMultiplier;
        public bool CanSprint => Model.SprintAllowed;
        public float StaminaRegenMultiplier => Model.StaminaRegenMultiplier;

        void Awake() { Model.mode = mode; }

        void Start()
        {
            _clock = clockSource as IGameClockProvider;
            if (_clock == null)
            {
                foreach (var mb in FindObjectsByType<MonoBehaviour>())
                    if (mb is IGameClockProvider p) { _clock = p; break; }
            }
            if (_clock != null) _lastHours = _clock.Clock.TotalHours;
        }

        void Update()
        {
            if (_clock == null) return;
            double now = _clock.Clock.TotalHours;
            double delta = now - _lastHours;
            _lastHours = now;
            if (delta <= 0.0) return;
            if (_restCredit > 0.0)
            {
                double used = Math.Min(_restCredit, delta);
                _restCredit -= used;
                delta -= used;
            }
            _pendingHours += delta;
            if (_pendingHours < TickStepHours) return;

            float h = (float)_pendingHours;
            _pendingHours = 0.0;
            Model.Tick(h, h > SkipThresholdHours ? ActivityLevel.Low : _activity, coldExposure, insulation);
            _activity = ActivityLevel.Low;
            Changed?.Invoke();
        }

        public void ReportMovement(MoveMode moveMode, float speed, float deltaTime)
        {
            ActivityLevel a = moveMode == MoveMode.Sprint ? ActivityLevel.High
                : moveMode == MoveMode.Run ? ActivityLevel.Medium : ActivityLevel.Low;
            if (speed < 0.1f) a = ActivityLevel.Low;
            if (a > _activity) _activity = a;
        }

        /// <summary>Odpočinek/spánek. Pokud po něm hodiny skočí o stejný čas, započte se to jen jednou.</summary>
        public void Rest(float gameHours)
        {
            if (gameHours <= 0f) return;
            Model.Rest(gameHours);
            _restCredit += gameHours;
            Changed?.Invoke();
        }

        public bool Consume(string itemId)
        {
            var inv = GetComponent<PlayerInventory>();
            if (inv == null) { _lastMessage = "Nemáš batoh."; return false; }
            bool ok = ItemEffects.TryConsume(inv.Data, Model, itemId, out _lastMessage);
            if (ok) Changed?.Invoke();
            return ok;
        }

        public string CaptureState() => JsonUtility.ToJson(Model);

        public void RestoreState(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            JsonUtility.FromJsonOverwrite(json, Model);
            Model.mode = mode;
            if (_clock != null) _lastHours = _clock.Clock.TotalHours;
            _pendingHours = 0.0;
            _restCredit = 0.0;
            Changed?.Invoke();
        }
    }
}
