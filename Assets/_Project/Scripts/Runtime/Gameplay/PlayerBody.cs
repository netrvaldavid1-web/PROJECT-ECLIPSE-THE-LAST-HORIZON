using UnityEngine;
using UnityEngine.Rendering;

namespace Eclipse.Gameplay
{
    /// <summary>Tělo hráče: podle slotu načte jednu z deseti postav (Resources/Characters/PlayerXX), aby v paměti byly jen použité.</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class PlayerBody : MonoBehaviour
    {
        public const int LookCount = 10;
        /// <summary>Kořen místního hráče; NPC na něj koukají.</summary>
        public static Transform Local { get; private set; }

        CharacterAnimator _figure;
        Renderer[] _renderers = System.Array.Empty<Renderer>();
        ResourceRequest _request;
        PlayerController _controller;
        int _look = -1;
        bool _hidden;

        /// <summary>Přikrčení vzdáleného hráče (místní se čte z PlayerControlleru).</summary>
        public bool RemoteCrouch { get; set; }
        public CharacterAnimator Figure => _figure;

        public static string LookPath(int slot) => $"Characters/Player{(slot % LookCount + LookCount) % LookCount + 1:00}";

        void Awake() => _controller = GetComponent<PlayerController>();
        void OnDestroy() { if (Local == transform) Local = null; }
        public void MarkLocal() => Local = transform;

        public void SetLook(int slot)
        {
            if (slot < 0 || slot == _look) return;
            _look = slot;
            var request = Resources.LoadAsync<GameObject>(LookPath(slot));
            _request = request;
            request.completed += _ => { if (this != null && _request == request) Attach(request.asset as GameObject); };
        }

        void Attach(GameObject prefab)
        {
            if (prefab == null) { Debug.LogError($"Chybí postava {LookPath(_look)}"); return; }
            if (_figure != null) Destroy(_figure.gameObject);
            var go = Instantiate(prefab, transform);
            go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            _figure = go.GetComponent<CharacterAnimator>();
            _figure.Configure(transform);
            _renderers = go.GetComponentsInChildren<Renderer>();
            Apply();
        }

        /// <summary>V pohledu 1. osoby zůstane z těla jen stín.</summary>
        public void SetHidden(bool hidden)
        {
            if (_hidden == hidden) return;
            _hidden = hidden;
            Apply();
        }

        void Apply()
        {
            foreach (var r in _renderers)
            {
                if (r.shadowCastingMode == ShadowCastingMode.Off) r.forceRenderingOff = _hidden; // chloupky stín nevrhají
                else r.shadowCastingMode = _hidden ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
        }

        void Update()
        {
            if (_figure != null) _figure.Crouching = _controller != null && _controller.enabled ? _controller.IsCrouching : RemoteCrouch;
        }
    }
}
