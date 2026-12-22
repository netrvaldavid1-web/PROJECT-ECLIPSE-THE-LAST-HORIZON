using System;
using Eclipse.Core;
using Eclipse.Gameplay;
using Eclipse.Gameplay.Interaction;
using UnityEngine;

namespace Eclipse.Narrative
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class NpcBarks : MonoBehaviour
    {
        const float TickSeconds = 0.25f;
        const float ListenerSearchSeconds = 2f;
        const float GlobalGapSeconds = 5f;

        [SerializeField] TextAsset csv;
        [SerializeField] string characterId;
        [SerializeField] string displayName;
        [SerializeField] MonoBehaviour clockSource;
        [SerializeField] MonoBehaviour weatherSource;
        [SerializeField] float hearDistance = 7f;
        [SerializeField] float greetDistance = 3.5f;
        [SerializeField] Vector2 pauseSeconds = new Vector2(25f, 60f);
        [SerializeField] float greetCooldown = 180f;

        public static event Action<NpcBarks, string, string> Spoken;

        static float _nextGlobalBark;

        readonly System.Random _rng = new System.Random();

        BarkTable _table;
        CharacterFace _face;
        TextAsset _loadedCsv;
        Transform _listener;
        Interactor _foundInteractor;
        bool _autoListener;
        bool _inHearingRange;
        bool _inGreetingRange;
        bool _greetingPending;
        float _nextSearch;
        float _nextAmbient;
        float _nextGreeting;
        string _lastId;

        public bool Muted { get; set; }

        public Transform Listener
        {
            get => _listener;
            set
            {
                if (_listener != value) ResetProximity();
                _listener = value;
                _foundInteractor = null;
                _autoListener = false;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Spoken = null;
            _nextGlobalBark = 0f;
        }

        public void Configure(TextAsset csv, string characterId, string displayName,
                              MonoBehaviour clock, MonoBehaviour weather)
        {
            this.csv = csv;
            this.characterId = characterId;
            this.displayName = displayName;
            clockSource = clock;
            weatherSource = weather;

            _loadedCsv = null;
            _table = null;
            _lastId = null;
            _nextGreeting = 0f;
            ResetProximity();
            LoadTable();
        }

        void OnEnable()
        {
            LoadTable();
            ResetProximity();
            InvokeRepeating(nameof(Tick), 0f, TickSeconds);
        }

        void OnDisable()
        {
            CancelInvoke(nameof(Tick));
            ResetProximity();
        }

        void LoadTable()
        {
            if (csv == null)
            {
                _loadedCsv = null;
                _table = null;
                return;
            }

            if (_loadedCsv == csv && _table != null) return;

            _loadedCsv = csv;
            _table = BarkTable.Parse(csv.text);
            _lastId = null;
        }

        void ResetProximity()
        {
            _inHearingRange = false;
            _inGreetingRange = false;
            _greetingPending = false;
        }

        bool EnsureListener(float now)
        {
            // Automaticky nalezený hráč může být vypnutý.
            if (_autoListener &&
                (_foundInteractor == null || !_foundInteractor.isActiveAndEnabled))
            {
                Listener = null;
            }

            if (_listener != null) return true;
            if (now < _nextSearch) return false;

            _nextSearch = now + ListenerSearchSeconds;
            var interactor = FindAnyObjectByType<Interactor>();
            if (interactor == null || !interactor.isActiveAndEnabled) return false;

            _foundInteractor = interactor;
            _listener = interactor.transform;
            _autoListener = true;
            ResetProximity();
            return true;
        }

        void ScheduleAmbient(float now)
        {
            float min = Mathf.Max(0f, Mathf.Min(pauseSeconds.x, pauseSeconds.y));
            float max = Mathf.Max(min, Mathf.Max(pauseSeconds.x, pauseSeconds.y));
            _nextAmbient = now + Mathf.Lerp(min, max, (float)_rng.NextDouble());
        }

        void Tick()
        {
            if (Muted || csv == null)
            {
                ResetProximity();
                return;
            }

            LoadTable();

            float now = Time.time;
            if (_table == null || !EnsureListener(now))
            {
                ResetProximity();
                return;
            }

            float distanceSq = (_listener.position - transform.position).sqrMagnitude;
            bool hearing = distanceSq <= hearDistance * hearDistance;
            bool greeting = hearing && distanceSq <= greetDistance * greetDistance;

            if (!hearing)
            {
                ResetProximity();
                return;
            }

            if (!_inHearingRange)
            {
                _inHearingRange = true;
                ScheduleAmbient(now);
            }

            // Pozdrav jen při vstupu do blízkosti.
            if (greeting && !_inGreetingRange)
                _greetingPending = now >= _nextGreeting;

            if (!greeting) _greetingPending = false;
            _inGreetingRange = greeting;

            if (now < _nextGlobalBark) return;

            if (_greetingPending)
            {
                _greetingPending = false;
                if (Say("greeting")) return;
            }

            if (now < _nextAmbient) return;

            bool night = clockSource != null &&
                         clockSource is IGameClockProvider clock &&
                         clock.Clock != null && clock.Clock.IsNight;

            float rain = weatherSource != null && weatherSource is IRainProvider weather
                ? weather.RainIntensity
                : 0f;

            string situation = BarkTable.SituationFor(night, rain);
            if (!Say(situation)) ScheduleAmbient(now);
        }

        public bool Say(string situation)
        {
            if (!isActiveAndEnabled || Muted || csv == null) return false;

            float now = Time.time;
            if (now < _nextGlobalBark || !EnsureListener(now)) return false;

            float distanceSq = (_listener.position - transform.position).sqrMagnitude;
            if (distanceSq > hearDistance * hearDistance) return false;

            bool greeting = string.Equals(situation, "greeting",
                                          StringComparison.OrdinalIgnoreCase);
            if (greeting && now < _nextGreeting) return false;

            LoadTable();
            if (_table == null ||
                !_table.TryPick(characterId, situation, _lastId, _rng, out var bark))
                return false;

            // Rezervace před vyvoláním události.
            _nextGlobalBark = now + GlobalGapSeconds;
            _lastId = bark.Id;

            if (greeting)
            {
                _nextGreeting = now + greetCooldown;
                _greetingPending = false;
            }

            ScheduleAmbient(now);

            string name = string.IsNullOrWhiteSpace(displayName) ? characterId : displayName;
            string line = Loc.T(bark.Cs, bark.En);
            if (_face == null) _face = GetComponentInChildren<CharacterFace>();
            if (_face != null) _face.Speak(CharacterFace.SpeechSeconds(line.Length));
            Spoken?.Invoke(this, name, line);
            return true;
        }
    }
}
