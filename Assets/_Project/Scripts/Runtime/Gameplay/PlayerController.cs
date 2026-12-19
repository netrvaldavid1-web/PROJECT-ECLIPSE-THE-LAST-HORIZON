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
        }

        public void SetCameraRig(PlayerCameraRig rig) => cameraRig = rig;

        void Update()
        {
            if (input == null) return;
            float dt = Time.deltaTime;

            float yaw = cameraRig != null ? cameraRig.Yaw : transform.eulerAngles.y;
            Vector2 move = input.Move;
            Vector3 dir = PlayerMotorMath.WorldDirection(move, yaw);

            Mode = PlayerMotorMath.ResolveMode(input.SprintHeld, input.CrouchToggled, input.WalkHeld, move.magnitude);
            float target = PlayerMotorMath.TargetSpeed(motor, Mode, move.magnitude);
            _speed = PlayerMotorMath.StepSpeed(motor, _speed, target, dt);
            if (dir != Vector3.zero) _lastDir = dir;

            UpdateHeight(dt);

            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += gravity * dt;

            Vector3 velocity = _lastDir * _speed + Vector3.up * _verticalVelocity;
            _cc.Move(velocity * dt);

            UpdateRotation(dir, yaw, dt);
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
