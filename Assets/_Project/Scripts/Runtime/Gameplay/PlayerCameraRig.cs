using UnityEngine;

namespace Eclipse.Gameplay
{
    /// <summary>
    /// Kamera 1. a 3. osoby s plynulým přechodem a kolizí kamery se scénou.
    /// Prototyp používá vlastní rig místo Cinemachine kvůli plné kontrole nad přechodem mezi pohledy
    /// (rozhodnutí se přehodnotí ve fázi 3, viz 00-Index R-009).
    /// </summary>
    public sealed class PlayerCameraRig : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] PlayerInputReader input;
        [SerializeField] Camera cam;
        [Header("Citlivost")]
        [SerializeField] float mouseSensitivity = 0.12f;
        [SerializeField] float stickDegreesPerSecond = 160f;
        [SerializeField] float minPitch = -75f;
        [SerializeField] float maxPitch = 80f;
        [Header("1. osoba")]
        [SerializeField] float eyeHeight = 1.65f;
        [SerializeField] float crouchEyeHeight = 1.05f;
        [Header("3. osoba")]
        [SerializeField] float shoulderHeight = 1.55f;
        [SerializeField] Vector3 shoulderOffset = new Vector3(0.45f, 0.1f, 0f);
        [SerializeField] float distance = 3.0f;
        [SerializeField] float collisionRadius = 0.2f;
        [SerializeField] LayerMask collisionMask = ~0;
        [SerializeField] float blendSpeed = 5f;
        [SerializeField] bool startFirstPerson;
        [Tooltip("Rendery těla skryté v 1. osobě (zůstane jen stín). Prototyp – plné tělo v 1. osobě přijde s modelem postavy.")]
        [SerializeField] Renderer[] hideInFirstPerson = System.Array.Empty<Renderer>();

        float _yaw, _pitch, _blend; // _blend: 0 = 1. osoba, 1 = 3. osoba
        float _currentDistance;
        PlayerController _player;

        public float Yaw => _yaw;
        public float Pitch => _pitch;
        public bool IsFirstPerson { get; private set; }
        public Camera Camera => cam;

        public void Bind(Transform playerTarget, PlayerInputReader reader, Camera camera, Renderer[] bodyRenderers = null)
        {
            if (bodyRenderers != null) hideInFirstPerson = bodyRenderers;
            target = playerTarget;
            input = reader;
            cam = camera;
            Init();
        }

        void Start() => Init();

        void Init()
        {
            if (target == null) return;
            _player = target.GetComponent<PlayerController>();
            _yaw = target.eulerAngles.y;
            IsFirstPerson = startFirstPerson;
            _blend = IsFirstPerson ? 0f : 1f;
            _currentDistance = distance;
        }

        public void SetFirstPerson(bool fp) => IsFirstPerson = fp;

        void LateUpdate()
        {
            if (target == null || cam == null) return;
            float dt = Time.deltaTime;

            if (input != null)
            {
                if (input.ToggleViewPressed) IsFirstPerson = !IsFirstPerson;
                Vector2 d = input.LookDelta;
                if (input.LookIsPointer) d *= mouseSensitivity;
                else d *= stickDegreesPerSecond * dt;
                _yaw += d.x;
                _pitch = Mathf.Clamp(_pitch - d.y, minPitch, maxPitch);
            }

            _blend = Mathf.MoveTowards(_blend, IsFirstPerson ? 0f : 1f, blendSpeed * dt);
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);

            bool crouch = _player != null && _player.IsCrouching;
            Vector3 eye = target.position + Vector3.up * (crouch ? crouchEyeHeight : eyeHeight) + target.forward * 0.12f;

            Vector3 pivot = target.position + Vector3.up * (crouch ? shoulderHeight - 0.5f : shoulderHeight)
                            + Quaternion.Euler(0f, _yaw, 0f) * shoulderOffset;
            Vector3 back = rot * Vector3.back;
            float wanted = distance;
            if (Physics.SphereCast(pivot, collisionRadius, back, out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(target))
            {
                wanted = Mathf.Max(0.3f, hit.distance - 0.05f);
            }
            // Přiblížení okamžitě (kamera nesmí projít zdí), oddálení plynule.
            _currentDistance = wanted < _currentDistance ? wanted : Mathf.MoveTowards(_currentDistance, wanted, 4f * dt);
            Vector3 thirdPos = pivot + back * _currentDistance;

            bool hideBody = _blend < 0.35f;
            foreach (var r in hideInFirstPerson)
                if (r != null) r.shadowCastingMode = hideBody ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly
                                                              : UnityEngine.Rendering.ShadowCastingMode.On;

            float t = Mathf.SmoothStep(0f, 1f, _blend);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(eye, thirdPos, t), rot);
        }
    }
}
