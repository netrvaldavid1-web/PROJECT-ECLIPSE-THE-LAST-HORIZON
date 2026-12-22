using UnityEngine;

namespace Eclipse.Gameplay
{
    // Lokomoce jen z pohybu kořene: hráč, síť i NPC.
    [RequireComponent(typeof(Animator)), DefaultExecutionOrder(100)]
    public sealed class CharacterAnimator : MonoBehaviour
    {
        const float SpeedTau = 0.1f;
        const float TeleportMeters = 3f;
        const float TalkSpeedMax = 0.2f;
        const float IdleTau = 1f;
        const float IdlePeriodMin = 8f;
        const float IdlePeriodMax = 16f;
        const float CrouchBlendSeconds = 0.25f;
        const float LookRate = 2.5f;
        const float LookRange = 6f;
        const float LookAngle = 80f;
        const float LookHeight = 1.6f;
        const float EyeAboveBone = 0.07f;
        const float HeadLimit = 60f;
        const float CrouchEpsilon = 0.001f;
        const float LookEpsilon = 0.0001f;

        static readonly int HashSpeed = Animator.StringToHash("Speed");
        static readonly int HashTalking = Animator.StringToHash("Talking");
        static readonly int HashIdle = Animator.StringToHash("IdleVariant");
        static readonly int HashCycle = Animator.StringToHash("CycleOffset");

        [SerializeField] Transform root;
        [Tooltip("NPC: sleduje očima a hlavou místního hráče v okolí.")]
        [SerializeField] bool autoLook;
        [SerializeField] float crouchDrop = 0.42f;
        [SerializeField] float spineLeanDegrees = 18f;

        public bool Crouching { get; set; }
        public bool Talking { get; set; }
        public Transform LookTarget { get; set; }

        Animator _animator;
        System.Random _rng;
        Vector3 _prevPos;
        float _speed;
        float _idleVariant;
        float _idleTarget;
        float _idleTimer;
        float _cycleOffset;
        bool _cycleApplied;
        float _crouch;
        float _ground;
        float _lookW;
        Vector3 _lookPos;
        bool _lookValid;
        Transform _head, _neck;
        Vector3 _faceLocal, _aim;

        void Awake()
        {
            _animator = GetComponent<Animator>();
            if (root == null)
                root = transform.parent;
            if (root != null)
                _prevPos = root.position;
            EnsureRng();
            // Výchozí póza modelu hledí rovně: podle ní známe směr obličeje v souřadnicích kosti.
            _head = _animator.GetBoneTransform(HumanBodyBones.Head);
            _neck = _animator.GetBoneTransform(HumanBodyBones.Neck);
            if (_head != null) _faceLocal = _head.InverseTransformDirection(transform.forward);
        }

        void OnEnable()
        {
            if (_animator == null)
                _animator = GetComponent<Animator>();
            EnsureRng();
            if (root != null)
                _prevPos = root.position;
            // Jednou za zapnutí, ne každý snímek.
            _cycleOffset = (float)_rng.NextDouble();
            _cycleApplied = false;
            TryApplyCycleOffset();
        }

        public void Configure(Transform root, bool lookAtPlayer = false)
        {
            this.root = root;
            autoLook = lookAtPlayer;
            if (root != null)
                _prevPos = root.position;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || root == null)
                return;

            Vector3 pos = root.position;
            if (!AnimatorReady())
            {
                _prevPos = pos;
                return;
            }

            bool teleport = (pos - _prevPos).sqrMagnitude > TeleportMeters * TeleportMeters;
            _speed = teleport ? 0f : SmoothSpeed(_speed, HorizontalSpeed(_prevPos, pos, dt), dt, SpeedTau);
            _prevPos = pos;
            if (autoLook)
            {
                LookTarget = PlayerBody.Local;
                SnapToGround(pos, dt);
            }

            _animator.SetFloat(HashSpeed, _speed);
            _animator.SetBool(HashTalking, Talking && _speed < TalkSpeedMax);

            _idleTimer -= dt;
            if (_idleTimer <= 0f)
            {
                _idleTarget = _rng.Next(0, 3);
                _idleTimer = IdlePeriodMin + (float)_rng.NextDouble() * (IdlePeriodMax - IdlePeriodMin);
            }

            _idleVariant = SmoothSpeed(_idleVariant, _idleTarget, dt, IdleTau);
            _animator.SetFloat(HashIdle, _idleVariant);
            TryApplyCycleOffset();
        }

        // NavMesh je oproti chodníku o pár centimetrů výš nebo níž; postava má stát na skutečné zemi.
        void SnapToGround(Vector3 pos, float dt)
        {
            float target = 0f;
            if (Physics.Raycast(pos + Vector3.up * 0.6f, Vector3.down, out var hit, 1.2f, ~0, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(root))
                target = Mathf.Clamp(hit.point.y - pos.y, -0.35f, 0.35f);
            _ground = Mathf.Lerp(_ground, target, 1f - Mathf.Exp(-dt * 12f));
            transform.localPosition = new Vector3(0f, _ground, 0f);
        }

        void OnAnimatorIK(int layer)
        {
            if (layer != 0 || !AnimatorReady())
                return;

            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                float crouchTarget = Crouching ? 1f : 0f;
                _crouch = Mathf.MoveTowards(_crouch, crouchTarget, dt / CrouchBlendSeconds);
            }

            if (_crouch > CrouchEpsilon)
                ApplyCrouch();

        }

        void LateUpdate()
        {
            if (_head != null && AnimatorReady()) ApplyLook(Time.deltaTime);
        }

        void ApplyCrouch()
        {
            // Nejdřív uložit animované cíle nohou.
            Vector3 leftPos = _animator.GetIKPosition(AvatarIKGoal.LeftFoot);
            Quaternion leftRot = _animator.GetIKRotation(AvatarIKGoal.LeftFoot);
            Vector3 rightPos = _animator.GetIKPosition(AvatarIKGoal.RightFoot);
            Quaternion rightRot = _animator.GetIKRotation(AvatarIKGoal.RightFoot);

            Vector3 body = _animator.bodyPosition;
            body.y -= crouchDrop * _crouch;
            _animator.bodyPosition = body;

            _animator.SetIKPosition(AvatarIKGoal.LeftFoot, leftPos);
            _animator.SetIKRotation(AvatarIKGoal.LeftFoot, leftRot);
            _animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, _crouch);
            _animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, _crouch);

            _animator.SetIKPosition(AvatarIKGoal.RightFoot, rightPos);
            _animator.SetIKRotation(AvatarIKGoal.RightFoot, rightRot);
            _animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, _crouch);
            _animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, _crouch);

            Transform basis = root != null ? root : transform;
            Vector3 fwd = basis.forward;
            Vector3 side = basis.right;
            const float hintFwd = 0.4f;
            const float hintOut = 0.15f;
            const float hintUp = 0.45f;

            // Kolena dopředu a mírně ven.
            _animator.SetIKHintPosition(AvatarIKHint.LeftKnee, leftPos + fwd * hintFwd - side * hintOut + Vector3.up * hintUp);
            _animator.SetIKHintPositionWeight(AvatarIKHint.LeftKnee, _crouch);
            _animator.SetIKHintPosition(AvatarIKHint.RightKnee, rightPos + fwd * hintFwd + side * hintOut + Vector3.up * hintUp);
            _animator.SetIKHintPositionWeight(AvatarIKHint.RightKnee, _crouch);

            Transform spine = _animator.GetBoneTransform(HumanBodyBones.Spine);
            if (spine == null)
                return;

            // Pravá osa postavy v lokálu kosti (Biped má libovolné osy).
            Vector3 axisLocal = spine.InverseTransformDirection(side);
            if (axisLocal.sqrMagnitude < 1e-8f)
                return;
            Quaternion lean = Quaternion.AngleAxis(spineLeanDegrees * _crouch, axisLocal);
            _animator.SetBoneLocalRotation(HumanBodyBones.Spine, spine.localRotation * lean);
        }

        void ApplyLook(float dt)
        {
            Transform basis = root != null ? root : transform;
            bool canLook = false;
            if (LookTarget != null)
            {
                Vector3 to = LookTarget.position - basis.position;
                if (to.sqrMagnitude <= LookRange * LookRange && Vector3.Angle(basis.forward, to) <= LookAngle)
                {
                    canLook = true;
                    _lookPos = LookTarget.position + Vector3.up * LookHeight;
                    _lookValid = true;
                }
            }

            if (dt > 0f)
                _lookW = SmoothSpeed(_lookW, canLook ? 1f : 0f, dt, 1f / LookRate);

            // Při dohasnutí držet poslední bod.
            if (!_lookValid || _lookW <= LookEpsilon)
                return;

            // Vestavěné LookAt vychází z nulové polohy avataru a hlavy zaklání; tady míří skutečný směr obličeje.
            Vector3 want = AimDirection(basis.forward, _lookPos - _head.position - Vector3.up * EyeAboveBone, HeadLimit);
            _aim = _aim == Vector3.zero ? want : Vector3.Slerp(_aim, want, 1f - Mathf.Exp(-dt * 7f));
            float w = _lookW * 0.9f;
            if (_neck != null) Turn(_neck, w * 0.4f);
            Turn(_head, w);
        }

        void Turn(Transform bone, float weight)
        {
            var delta = Quaternion.FromToRotation(_head.TransformDirection(_faceLocal), _aim);
            bone.rotation = Quaternion.Slerp(Quaternion.identity, delta, weight) * bone.rotation;
        }

        /// <summary>Směr k cíli omezený na úhel, o který jde hlavu přirozeně otočit.</summary>
        public static Vector3 AimDirection(Vector3 forward, Vector3 toTarget, float limitDegrees)
            => toTarget.sqrMagnitude < 1e-6f ? forward : Vector3.RotateTowards(forward, toTarget.normalized, limitDegrees * Mathf.Deg2Rad, 0f);

        // Exponenciální vyhlazení, tau je časová konstanta.
        public static float SmoothSpeed(float current, float target, float dt, float tau)
        {
            if (dt <= 0f)
                return current;
            if (tau <= 0f)
                return target;
            float a = 1f - Mathf.Exp(-dt / tau);
            return current + (target - current) * a;
        }

        // Vodorovná rychlost; svislá složka se nepočítá.
        public static float HorizontalSpeed(Vector3 from, Vector3 to, float dt)
        {
            if (dt <= 0f)
                return 0f;
            float dx = to.x - from.x;
            float dz = to.z - from.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist > TeleportMeters)
                return 0f;
            return dist / dt;
        }

        bool AnimatorReady()
        {
            return _animator != null && _animator.isInitialized && _animator.runtimeAnimatorController != null;
        }

        void EnsureRng()
        {
            if (_rng != null)
                return;
            // Vlastní seed, ať se postavy nesynchronizují.
            _rng = new System.Random(GetHashCode());
            _idleTarget = _rng.Next(0, 3);
            _idleVariant = _idleTarget;
            _idleTimer = IdlePeriodMin + (float)_rng.NextDouble() * (IdlePeriodMax - IdlePeriodMin);
        }

        void TryApplyCycleOffset()
        {
            if (_cycleApplied || !AnimatorReady())
                return;
            _animator.SetFloat(HashCycle, _cycleOffset);
            _cycleApplied = true;
        }
    }
}
