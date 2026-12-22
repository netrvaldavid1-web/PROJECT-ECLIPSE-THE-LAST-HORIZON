using UnityEngine;

namespace Eclipse.Gameplay
{
    /// <summary>Mimika: mrkání a pohyb úst při řeči (podle hlasitosti nahrávky, jinak podle délky textu).
    /// PROTOTYP: ústa neodpovídají přesně hláskám.</summary>
    public sealed class CharacterFace : MonoBehaviour
    {
        const float CharsPerSecond = 15f;
        static readonly string[] Visemes = { "V_AA", "V_E", "V_O", "V_PP" };
        static readonly float[] Samples = new float[256];

        [SerializeField] SkinnedMeshRenderer[] faces = System.Array.Empty<SkinnedMeshRenderer>();
        [SerializeField] CharacterAnimator body;

        int[] _blinkL, _blinkR, _jaw, _brow;
        int[,] _vis;
        readonly float[] _w = new float[4];
        float _nextBlink, _blinkStart = -1f, _talkUntil, _nextViseme, _jawW;
        int _viseme;
        AudioSource _voice;

        public bool IsSpeaking => Time.time < _talkUntil;

        public void Configure(SkinnedMeshRenderer[] renderers, CharacterAnimator animator) { faces = renderers; body = animator; }

        /// <summary>Odhad délky řeči v sekundách podle počtu znaků.</summary>
        public static float SpeechSeconds(int characters) => Mathf.Clamp(characters / CharsPerSecond, 0.8f, 9f);

        public void Speak(float seconds, AudioSource voice = null)
        {
            _talkUntil = Time.time + Mathf.Max(0f, seconds);
            _voice = voice;
        }

        public void StopSpeaking() => _talkUntil = 0f;

        void Awake()
        {
            int n = faces.Length;
            _blinkL = new int[n]; _blinkR = new int[n]; _jaw = new int[n]; _brow = new int[n]; _vis = new int[n, Visemes.Length];
            for (int i = 0; i < n; i++)
            {
                var m = faces[i].sharedMesh;
                _blinkL[i] = m.GetBlendShapeIndex("BlinkL"); _blinkR[i] = m.GetBlendShapeIndex("BlinkR");
                _jaw[i] = m.GetBlendShapeIndex("JawOpen"); _brow[i] = m.GetBlendShapeIndex("BrowUp");
                for (int v = 0; v < Visemes.Length; v++) _vis[i, v] = m.GetBlendShapeIndex(Visemes[v]);
            }
            _nextBlink = Time.time + Random.Range(0.5f, 4f);
        }

        void LateUpdate()
        {
            float now = Time.time, dt = Time.deltaTime;
            bool talking = IsSpeaking;
            if (body != null) body.Talking = talking;

            if (_blinkStart < 0f && now >= _nextBlink) _blinkStart = now;
            float blink = 0f;
            if (_blinkStart >= 0f)
            {
                blink = BlinkCurve(now - _blinkStart);
                if (now - _blinkStart > 0.24f) { _blinkStart = -1f; _nextBlink = now + (Random.value < 0.12f ? 0.15f : Random.Range(2f, 6f)); }
            }

            float loud = 0f;
            if (talking)
            {
                if (_voice != null && _voice.isPlaying)
                {
                    _voice.GetOutputData(Samples, 0);
                    float sum = 0f;
                    foreach (float s in Samples) sum += s * s;
                    loud = Mathf.Clamp01(Mathf.Sqrt(sum / Samples.Length) * 7f);
                }
                else if (_voice == null) loud = 0.35f + 0.65f * Mathf.PerlinNoise(now * 4.2f, GetHashCode() % 97);
                if (now >= _nextViseme) { _viseme = Random.Range(0, 4); _nextViseme = now + Random.Range(0.08f, 0.19f); }
            }
            float a = 1f - Mathf.Exp(-dt * 18f);
            _jawW = Mathf.Lerp(_jawW, loud * 11f, a);
            for (int v = 0; v < 4; v++) _w[v] = Mathf.Lerp(_w[v], talking && v == _viseme ? loud * 42f : 0f, a);

            for (int i = 0; i < faces.Length; i++)
            {
                if (!faces[i].isVisible) continue;
                Set(i, _blinkL[i], blink * 100f); Set(i, _blinkR[i], blink * 100f);
                Set(i, _jaw[i], _jawW); Set(i, _brow[i], _jawW * 1.2f);
                for (int v = 0; v < 4; v++) Set(i, _vis[i, v], _w[v]);
            }
        }

        /// <summary>Zavření víčka za 70 ms, otevření za 150 ms.</summary>
        public static float BlinkCurve(float t)
            => t <= 0f || t >= 0.24f ? 0f : t < 0.07f ? t / 0.07f : t < 0.09f ? 1f : Mathf.SmoothStep(1f, 0f, (t - 0.09f) / 0.15f);

        void Set(int i, int shape, float w) { if (shape >= 0) faces[i].SetBlendShapeWeight(shape, w); }
    }
}
