using UnityEngine;

namespace Eclipse.Gameplay
{
    /// <summary>Stav pohybu postavy. Rychlosti odpovídají reálným lidským hodnotám.</summary>
    public enum MoveMode { Walk, Run, Sprint, Crouch }

    [System.Serializable]
    public struct MotorSettings
    {
        public float walkSpeed;
        public float runSpeed;
        public float sprintSpeed;
        public float crouchSpeed;
        public float acceleration;
        public float deceleration;

        public static MotorSettings Default => new MotorSettings
        {
            walkSpeed = 1.5f,   // klidná chůze
            runSpeed = 3.2f,    // výchozí klus
            sprintSpeed = 5.6f, // sprint (stojí únavu – fáze 3)
            crouchSpeed = 1.1f,
            acceleration = 10f,
            deceleration = 14f,
        };
    }

    /// <summary>Čistá matematika pohybu – testovaná EditMode testy, bez závislosti na scéně.</summary>
    public static class PlayerMotorMath
    {
        public static MoveMode ResolveMode(bool sprint, bool crouch, bool walk, float inputMagnitude)
        {
            if (crouch) return MoveMode.Crouch;
            if (sprint && inputMagnitude > 0.5f) return MoveMode.Sprint;
            if (walk) return MoveMode.Walk;
            return MoveMode.Run;
        }

        public static float TargetSpeed(in MotorSettings s, MoveMode mode, float inputMagnitude)
        {
            float m = Mathf.Clamp01(inputMagnitude);
            float max = mode switch
            {
                MoveMode.Walk => s.walkSpeed,
                MoveMode.Sprint => s.sprintSpeed,
                MoveMode.Crouch => s.crouchSpeed,
                _ => s.runSpeed,
            };
            return max * m;
        }

        /// <summary>Plynulé zrychlení / zpomalení k cílové rychlosti.</summary>
        public static float StepSpeed(in MotorSettings s, float current, float target, float dt)
        {
            float rate = target > current ? s.acceleration : s.deceleration;
            return Mathf.MoveTowards(current, target, rate * dt);
        }

        /// <summary>Převede vstup (x = doprava, y = dopředu) na směr ve světě podle natočení kamery (yaw ve stupních).</summary>
        public static Vector3 WorldDirection(Vector2 input, float cameraYawDegrees)
        {
            if (input.sqrMagnitude < 1e-6f) return Vector3.zero;
            Vector2 clamped = Vector2.ClampMagnitude(input, 1f);
            Quaternion yaw = Quaternion.Euler(0f, cameraYawDegrees, 0f);
            Vector3 dir = yaw * new Vector3(clamped.x, 0f, clamped.y);
            return dir.normalized;
        }
    }
}
