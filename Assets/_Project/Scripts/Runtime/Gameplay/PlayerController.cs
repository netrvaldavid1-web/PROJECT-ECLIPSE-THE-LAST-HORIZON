using UnityEngine;

namespace Eclipse.Gameplay
{
    /// <summary>
    /// Pohyb hráčské postavy (CharacterController). Směr pohybu je relativní ke kameře.
    /// Ve 3. osobě se tělo otáčí do směru pohybu, v 1. osobě drží směr pohledu.
    /// Pozn.: v multiplayeru (fáze 4) bude tento kód běžet jako klientská predikce + serverová simulace.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] MotorSettings motor = MotorSettings.Default;
        [SerializeField] PlayerInputReader input;
        [SerializeField] PlayerCameraRig cameraRig;
        [SerializeField] float gravity = -9.81f;
        [SerializeField] float turnSpeedDegrees = 540f;
        [SerializeField] float standingHeight = 1.8f;
        [SerializeField] float crouchHeight = 1.15f;

        CharacterController _cc;
        IMoveSpeedModifier[] _modifiers = System.Array.Empty<IMoveSpeedModifier>();
        float _speed;
        float _verticalVelocity;
        Vector3 _lastDir = Vector3.forward;

        public MoveMode Mode { get; private set; } = MoveMode.Run;
        public float CurrentSpeed => _speed;
        public bool IsCrouching => Mode == MoveMode.Crouch;
        public PlayerInputReader Input => input;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (input == null) input = GetComponent<PlayerInputReader>();
            RefreshModifiers();
        }

        /// <summary>Znovu načte komponenty IMoveSpeedModifier na hráči (po přidání/odebrání).</summary>
        public void RefreshModifiers() => _modifiers = GetComponents<IMoveSpeedModifier>();

        /// <summary>Teleport (načtení hry, přechody) – CharacterController jinak pozici přepíše.</summary>
        public void Teleport(Vector3 position, float yawDegrees)
        {
            _cc.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yawDegrees, 0f));
            _cc.enabled = true;
            _speed = 0f; _verticalVelocity = 0f;
        }

        /// <summary>Když je true (dialog, tablet), postava stojí a nereaguje na vstup pohybu.</summary>
        public bool InputLocked { get; set; }

        /// <summary>True, dokud se pod hráčem načítá buňka světa (postava stojí).</summary>
        public bool WaitingForWorld { get; private set; }

        public void SetCameraRig(PlayerCameraRig rig) => cameraRig = rig;

        void Update()
        {
            if (input == null) return;
            float dt = Time.deltaTime;

            float yaw = cameraRig != null ? cameraRig.Yaw : transform.eulerAngles.y;
            Vector2 move = InputLocked ? Vector2.zero : input.Move;
            float mult = 1f; bool canSprint = true;
            foreach (var m in _modifiers) { mult *= Mathf.Clamp01(m.SpeedMultiplier); canSprint &= m.CanSprint; }
            Vector3 dir = PlayerMotorMath.WorldDirection(move, yaw);

            Mode = PlayerMotorMath.ResolveMode(input.SprintHeld && canSprint, input.CrouchToggled, input.WalkHeld, move.magnitude);
            float target = PlayerMotorMath.TargetSpeed(motor, Mode, move.magnitude) * mult;
            _speed = PlayerMotorMath.StepSpeed(motor, _speed, target, dt);
            if (dir != Vector3.zero) _lastDir = dir;

            UpdateHeight(dt);

            // Buňka světa pod hráčem se ještě načítá (teleport, respawn) – nepadat skrz prázdno.
            if (!Eclipse.Core.WorldReadiness.IsReadyAt(transform.position))
            {
                _speed = 0f; _verticalVelocity = 0f;
                WaitingForWorld = true;
                return;
            }
            WaitingForWorld = false;

            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += gravity * dt;

            Vector3 velocity = _lastDir * _speed + Vector3.up * _verticalVelocity;
            _cc.Move(velocity * dt);

            UpdateRotation(dir, yaw, dt);
            foreach (var m in _modifiers) m.ReportMovement(Mode, _speed, dt);
        }

        void UpdateHeight(float dt)
        {
            float targetH = IsCrouching ? crouchHeight : standingHeight;
            float h = Mathf.MoveTowards(_cc.height, targetH, 4f * dt);
            _cc.height = h;
            _cc.center = new Vector3(0f, h * 0.5f, 0f);
        }

        void UpdateRotation(Vector3 dir, float cameraYaw, float dt)
        {
            bool firstPerson = cameraRig != null && cameraRig.IsFirstPerson;
            Quaternion target;
            if (firstPerson) target = Quaternion.Euler(0f, cameraYaw, 0f);
            else if (dir != Vector3.zero) target = Quaternion.LookRotation(dir, Vector3.up);
            else return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeedDegrees * dt);
        }
    }
}
