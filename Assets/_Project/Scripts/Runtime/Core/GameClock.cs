using System;

namespace Eclipse.Core
{
    /// <summary>
    /// Herní čas světa. Čistá logika bez závislosti na scéně (testovatelné).
    /// Délka herního dne v reálných minutách je nastavitelná (GDD 4.3: výchozí 48, rozsah 24–96).
    /// </summary>
    [Serializable]
    public sealed class GameClock
    {
        public const float MinDayLengthMinutes = 24f;
        public const float MaxDayLengthMinutes = 96f;

        /// <summary>Počet uplynulých herních hodin od začátku hry (0 = půlnoc prvního dne).</summary>
        public double TotalHours { get; private set; }
        public float DayLengthMinutes { get; private set; }

        public GameClock(float dayLengthMinutes = 48f, double startHour = 8.0)
        {
            SetDayLength(dayLengthMinutes);
            if (startHour < 0) throw new ArgumentOutOfRangeException(nameof(startHour));
            TotalHours = startHour;
        }

        public void SetDayLength(float minutes)
        {
            DayLengthMinutes = Math.Clamp(minutes, MinDayLengthMinutes, MaxDayLengthMinutes);
        }

        /// <summary>Herní hodiny za jednu reálnou sekundu.</summary>
        public double HoursPerRealSecond => 24.0 / (DayLengthMinutes * 60.0);

        public void Advance(float realSeconds)
        {
            if (realSeconds <= 0f) return;
            TotalHours += realSeconds * HoursPerRealSecond;
        }

        /// <summary>Den od 0. Den 0 = 20. 10. 2034 (Story Bible: začátek hry).</summary>
        public int Day => (int)Math.Floor(TotalHours / 24.0);

        /// <summary>Hodina dne 0–24.</summary>
        public float HourOfDay => (float)(TotalHours - Day * 24.0);

        /// <summary>0..1, kde 0 = půlnoc, 0.5 = poledne.</summary>
        public float DayFraction => HourOfDay / 24f;

        public bool IsNight => HourOfDay < 6.5f || HourOfDay >= 19f;

        public DateTime CalendarDate => new DateTime(2034, 10, 20).AddHours(TotalHours);

        public void SetTime(int day, float hour)
        {
            if (day < 0) throw new ArgumentOutOfRangeException(nameof(day));
            TotalHours = day * 24.0 + Math.Clamp(hour, 0f, 23.9999f);
        }
    }
}
