using Eclipse.Core;
using UnityEngine;

namespace Eclipse.Gameplay
{
    /// <summary>
    /// Vlasy (a delší vousy) jako tlumená kyvadla na kostech Hair_*: vlají ve větru a za běhu,
    /// při předklonu přepadávají dolů a neprochází hlavou. Počítá se jen u viditelných postav poblíž kamery.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class HairPhysics : MonoBehaviour
    {
        public struct Settings
        {
            public float Stiffness, Damping, Drag, GravityBlend, MaxAngle, InwardLimit;
            public static Settings Default => new() { Stiffness = 85f, Damping = 7.5f, Drag = 1.25f, GravityBlend = 0.55f, MaxAngle = 62f, InwardLimit = 0.06f };
        }

        const float MaxDistance = 22f;
        const float StepSeconds = 1f / 90f;

        [SerializeField] Transform[] bones = System.Array.Empty<Transform>();
        [SerializeField] Quaternion[] restRotation = System.Array.Empty<Quaternion>();
        [SerializeField] Vector3[] restDirection = System.Array.Empty<Vector3>(); // v prostoru hlavy
        [SerializeField] Vector3[] outward = System.Array.Empty<Vector3>();       // směr od osy hlavy
        [SerializeField] float[] length = System.Array.Empty<float>();
        [SerializeField] Renderer visibility;

        Vector3[] _tip, _vel, _prevAnchor;
        bool _ready;
        float _shelter = 1f, _shelterTarget = 1f, _nextShelterCheck;
        Transform _camera;

        /// <summary>Test a ukázky: pevný vítr místo počasí.</summary>
        public Vector3? WindOverride { get; set; }

        public void Configure(Transform[] hair, Transform head, Transform root, Renderer visible)
        {
            int n = hair.Length;
            bones = hair; visibility = visible;
            restRotation = new Quaternion[n]; restDirection = new Vector3[n]; outward = new Vector3[n]; length = new float[n];
            Vector3 centre = Vector3.zero; int ring = 0;
            foreach (var b in hair) if (!b.name.Contains("Beard")) { centre += b.position; ring++; }
            if (ring > 0) centre /= ring;
            for (int i = 0; i < n; i++)
            {
                bool beard = hair[i].name.Contains("Beard");
                restRotation[i] = hair[i].localRotation;
                restDirection[i] = head.InverseTransformDirection(beard ? (Vector3.down + root.forward * 0.15f).normalized : Vector3.down);
                Vector3 o = beard ? root.forward : Vector3.ProjectOnPlane(hair[i].position - centre, Vector3.up).normalized;
                outward[i] = head.InverseTransformDirection(o);
                length[i] = beard ? 0.08f : 0.2f;
            }
        }

        void OnEnable() => _ready = false;

        void LateUpdate()
        {
            if (bones.Length == 0) return;
            float dt = Time.deltaTime;
            if (dt <= 0f || !Near()) { _ready = false; return; }
            Simulate(Mathf.Min(dt, 0.05f), Time.time);
        }

        bool Near()
        {
            if (visibility != null && !visibility.isVisible) return false;
            if (_camera == null) { var c = Camera.main; if (c == null) return true; _camera = c.transform; }
            return (_camera.position - transform.position).sqrMagnitude < MaxDistance * MaxDistance;
        }

        /// <summary>Jeden snímek simulace (veřejné kvůli testům a snímkům v editoru).</summary>
        public void Simulate(float dt, float time)
        {
            int n = bones.Length;
            var head = bones[0].parent;
            if (_tip == null || _tip.Length != n) { _tip = new Vector3[n]; _vel = new Vector3[n]; _prevAnchor = new Vector3[n]; _ready = false; }
            UpdateShelter(time, dt);
            var set = Settings.Default;
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / StepSeconds));
            float h = dt / steps;
            for (int i = 0; i < n; i++)
            {
                Vector3 anchor = bones[i].position, rest = head.TransformDirection(restDirection[i]), away = head.TransformDirection(outward[i]);
                if (!_ready || (anchor - _prevAnchor[i]).sqrMagnitude > 1f)
                {
                    _tip[i] = anchor + rest * length[i]; _vel[i] = Vector3.zero; _prevAnchor[i] = anchor;
                }
                Vector3 bodyVel = (anchor - _prevAnchor[i]) / dt;
                // proud kolem hlavy: každý pramen chytá vítr trochu jinak
                Vector3 wind = WindOverride ?? Wind.At(anchor + away * 1.5f, time + i * 0.13f) * _shelter;
                for (int s = 1; s <= steps; s++)
                {
                    Vector3 a = Vector3.Lerp(_prevAnchor[i], anchor, s / (float)steps);
                    Step(ref _tip[i], ref _vel[i], a, bodyVel, rest, away, length[i], wind, h, set);
                }
                _prevAnchor[i] = anchor;
                bones[i].rotation = Quaternion.FromToRotation(rest, _tip[i] - anchor) * (head.rotation * restRotation[i]);
            }
            _ready = true;
        }

        /// <summary>Krok kyvadla. Délka zůstává, špička nesmí dovnitř hlavy ani přes největší výchylku.</summary>
        public static void Step(ref Vector3 tip, ref Vector3 vel, Vector3 anchor, Vector3 anchorVel, Vector3 rest, Vector3 away,
            float length, Vector3 wind, float dt, in Settings s)
        {
            Vector3 hang = Vector3.Lerp(rest, Vector3.down, s.GravityBlend);
            hang = hang.sqrMagnitude > 1e-4f ? hang.normalized : rest;
            // nejdřív se pramen posune s hlavou, jinak by pružina zpoždění kroku brala jako výchylku a rušila odpor vzduchu
            tip += anchorVel * dt;
            Vector3 rel = vel - anchorVel;
            Vector3 acc = (anchor + hang * length - tip) * s.Stiffness - rel * s.Damping + (wind - anchorVel) * s.Drag;
            rel += acc * dt;
            tip += rel * dt;

            Vector3 d = tip - anchor;
            d = d.sqrMagnitude > 1e-8f ? d.normalized : rest;
            float inward = -Vector3.Dot(d, away);
            if (inward > s.InwardLimit) d = (d + away * (inward - s.InwardLimit)).normalized;
            float angle = Vector3.Angle(rest, d);
            if (angle > s.MaxAngle) d = Vector3.Slerp(rest, d, s.MaxAngle / angle).normalized;
            Vector3 fixedTip = anchor + d * length;
            // rychlost ve směru omezení se ztratí, zbytek zůstane
            vel = anchorVel + Vector3.ProjectOnPlane(rel, d);
            tip = fixedTip;
        }

        void UpdateShelter(float time, float dt)
        {
            if (time >= _nextShelterCheck || !_ready)
            {
                _nextShelterCheck = time + 1f;
                // pod střechou nebo v úkrytu vítr skoro není
                bool roof = Physics.Raycast(transform.position + Vector3.up * 2.1f, Vector3.up, 12f, ~0, QueryTriggerInteraction.Ignore);
                _shelterTarget = roof ? 0.12f : 1f;
                if (!_ready) _shelter = _shelterTarget;
            }
            _shelter = Mathf.MoveTowards(_shelter, _shelterTarget, dt * 0.8f);
        }
    }
}
