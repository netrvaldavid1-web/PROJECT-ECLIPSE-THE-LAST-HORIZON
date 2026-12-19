using Eclipse.Core;
using UnityEngine;

namespace Eclipse.World
{
    /// <summary>Vlastní <see cref="GameClock"/> a posouvá ho každý snímek. Bez singletonu – ostatní systémy dostanou referenci.</summary>
    public sealed class WorldTimeDriver : MonoBehaviour, IGameClockProvider
    {
        [SerializeField, Range(GameClock.MinDayLengthMinutes, GameClock.MaxDayLengthMinutes)]
        float dayLengthMinutes = 48f;
        [SerializeField, Range(0f, 24f)] float startHour = 8f;
        [Tooltip("Ladicí násobek rychlosti času (0 = pauza).")]
        [SerializeField, Min(0f)] float timeScaleMultiplier = 1f;

        GameClock _clock;

        public GameClock Clock => _clock ??= new GameClock(dayLengthMinutes, startHour);

        public float TimeScaleMultiplier
        {
            get => timeScaleMultiplier;
            set => timeScaleMultiplier = Mathf.Max(0f, value);
        }

        void Awake() { _clock = new GameClock(dayLengthMinutes, startHour); }

        void Update()
        {
            Clock.Advance(Time.deltaTime * timeScaleMultiplier);
        }

        /// <summary>Nastaví den a hodinu (např. po načtení hry).</summary>
        public void SetTime(int day, float hour) => Clock.SetTime(day, hour);

        /// <summary>Nastaví hodinu v aktuálním dni.</summary>
        public void SetHour(float hour) => Clock.SetTime(Clock.Day, hour);
    }
}
