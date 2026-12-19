using System;
using UnityEngine;

namespace Eclipse.Gameplay.Survival
{
    public enum SurvivalMode { Off, Light, Realistic }
    public enum Need { Hydration, Satiety, Energy, Warmth }
    public enum NeedSeverity { None, Mild, Severe }
    public enum ActivityLevel { Low, Medium, High }

    /// <summary>
    /// Lehký survival (GDD 4.3). Čistá logika, hodnoty 0..1 (1 = v pořádku). Sazby jsou za herní hodinu.
    /// Hodnoty nikdy neklesnou pod "floor" – potřeby hráče nezabíjejí, jen zhoršují pohyb.
    /// </summary>
    [Serializable]
    public sealed class NeedsModel
    {
        public const float MildBelow = 0.6f;
        public const float SevereBelow = 0.3f;
        public const float HydrationFloor = 0.15f;
        public const float SatietyFloor = 0.15f;
        public const float EnergyFloor = 0.10f;
        public const float WarmthFloor = 0.20f;
        public const float MinSpeedMultiplier = 0.75f;
        public const float RealisticFactor = 1.6f;

        // Sazby (Light) za herní hodinu: voda Mild po 24 h, jídlo Mild po 72 h.
        const float HydrationPerHour = 0.45f / 24f;
        const float SatietyPerHour = 0.45f / 72f;
        const float EnergyPerHour = 0.02f;
        const float RestPerHour = 0.125f;       // 8 h spánku = plná energie
        const float WarmthChangePerHour = 0.25f;

        public SurvivalMode mode = SurvivalMode.Light;
        public float hydration = 1f;
        public float satiety = 1f;
        public float energy = 1f;
        public float warmth = 1f;

        public NeedsModel() { }
        public NeedsModel(SurvivalMode mode) { this.mode = mode; }

        float ModeFactor => mode switch { SurvivalMode.Off => 0f, SurvivalMode.Realistic => RealisticFactor, _ => 1f };

        static float ActivityFactor(ActivityLevel a, float low, float med, float high)
            => a == ActivityLevel.High ? high : a == ActivityLevel.Medium ? med : low;

        public void Tick(float gameHours, ActivityLevel activity, float coldExposure, float insulation)
        {
            float f = ModeFactor;
            if (gameHours <= 0f || f <= 0f) return;
            hydration = Mathf.Max(HydrationFloor, hydration - HydrationPerHour * ActivityFactor(activity, 1f, 1.2f, 1.6f) * f * gameHours);
            satiety = Mathf.Max(SatietyFloor, satiety - SatietyPerHour * ActivityFactor(activity, 1f, 1.2f, 1.5f) * f * gameHours);
            energy = Mathf.Max(EnergyFloor, energy - EnergyPerHour * ActivityFactor(activity, 1f, 1.5f, 3f) * f * gameHours);

            float target = 1f - Mathf.Clamp01(coldExposure) * (1f - Mathf.Clamp01(insulation));
            target = Mathf.Max(WarmthFloor, target);
            float step = Mathf.Min(1f, WarmthChangePerHour * f * gameHours);
            warmth = Mathf.Max(WarmthFloor, Mathf.Lerp(warmth, target, step));
        }

        /// <summary>Spánek/odpočinek: obnoví energii, hlad a žízeň během něj rostou poloviční rychlostí.</summary>
        public void Rest(float gameHours)
        {
            if (gameHours <= 0f || mode == SurvivalMode.Off) return;
            float f = ModeFactor;
            hydration = Mathf.Max(HydrationFloor, hydration - HydrationPerHour * 0.5f * f * gameHours);
            satiety = Mathf.Max(SatietyFloor, satiety - SatietyPerHour * 0.5f * f * gameHours);
            energy = Mathf.Min(1f, energy + RestPerHour * gameHours);
        }

        public float Get(Need need) => need switch
        {
            Need.Hydration => hydration,
            Need.Satiety => satiety,
            Need.Energy => energy,
            _ => warmth,
        };

        public void Restore(Need need, float amount)
        {
            float v = Mathf.Clamp01(Get(need) + amount);
            switch (need)
            {
                case Need.Hydration: hydration = v; break;
                case Need.Satiety: satiety = v; break;
                case Need.Energy: energy = v; break;
                default: warmth = v; break;
            }
        }

        public NeedSeverity Severity(Need need)
        {
            if (mode == SurvivalMode.Off) return NeedSeverity.None;
            float v = Get(need);
            return v < SevereBelow ? NeedSeverity.Severe : v < MildBelow ? NeedSeverity.Mild : NeedSeverity.None;
        }

        public bool IsRelevant(Need need) => Severity(need) != NeedSeverity.None;

        public bool SprintAllowed =>
            mode == SurvivalMode.Off ||
            (Severity(Need.Hydration) == NeedSeverity.None && Severity(Need.Energy) != NeedSeverity.Severe);

        /// <summary>Únava, žízeň a zima zpomalují (min 0.75).</summary>
        public float SpeedMultiplier
        {
            get
            {
                if (mode == SurvivalMode.Off) return 1f;
                float m = 1f;
                m *= Pen(Severity(Need.Energy), 0.95f, 0.85f);
                m *= Pen(Severity(Need.Hydration), 0.97f, 0.92f);
                m *= Pen(Severity(Need.Warmth), 0.97f, 0.92f);
                return Mathf.Clamp(m, MinSpeedMultiplier, 1f);
            }
        }

        /// <summary>Násobitel regenerace výdrže: hlad a únava ji zpomalují.</summary>
        public float StaminaRegenMultiplier
        {
            get
            {
                if (mode == SurvivalMode.Off) return 1f;
                return Pen(Severity(Need.Satiety), 0.8f, 0.6f) * Pen(Severity(Need.Energy), 0.9f, 0.8f);
            }
        }

        static float Pen(NeedSeverity s, float mild, float severe) => s == NeedSeverity.Severe ? severe : s == NeedSeverity.Mild ? mild : 1f;
    }
}
