using UnityEngine;

namespace Eclipse.Gameplay.Interaction
{
    /// <summary>
    /// PROTOTYP: jednoduchá výzva k interakci a zprávy přes IMGUI. Ve fázi 3 nahradí UI Toolkit HUD podle 10-UI-UX.
    /// </summary>
    public sealed class InteractionHud : MonoBehaviour
    {
        [SerializeField] Interactor interactor;
        string _message;
        float _messageUntil;
        GUIStyle _style, _small;

        public void Bind(Interactor i)
        {
            if (interactor != null) interactor.Message -= OnMessage;
            interactor = i;
            if (isActiveAndEnabled && interactor != null) interactor.Message += OnMessage;
        }

        void OnEnable() { if (interactor != null) interactor.Message += OnMessage; }
        void OnDisable() { if (interactor != null) interactor.Message -= OnMessage; }

        void OnMessage(string m) { _message = m; _messageUntil = Time.time + 3f; }

        void OnGUI()
        {
            if (interactor == null) return;
            _style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 20, normal = { textColor = new Color(0.93f, 0.93f, 0.9f) } };
            _small ??= new GUIStyle(_style) { fontSize = 16, normal = { textColor = new Color(0.8f, 0.82f, 0.85f) } };
            float w = Screen.width, h = Screen.height;
            // Malý středový bod – jen pro prototyp
            GUI.Label(new Rect(w * 0.5f - 10, h * 0.5f - 12, 20, 24), "·", _style);
            if (interactor.Current != null)
                GUI.Label(new Rect(0, h * 0.62f, w, 30), "[E]  " + interactor.Current.Prompt, _style);
            if (!string.IsNullOrEmpty(_message) && Time.time < _messageUntil)
                GUI.Label(new Rect(0, h * 0.68f, w, 26), _message, _small);
        }
    }
}
