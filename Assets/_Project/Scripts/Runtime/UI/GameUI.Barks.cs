using Eclipse.Narrative;
using UnityEngine;
using UnityEngine.UIElements;

namespace Eclipse.UI
{
    public sealed partial class GameUI
    {
        const string BarkLabelName = "npc-bark";

        Label _barkLabel;
        float _barkExpire;

        public string BarkText { get; private set; }

        void BindBarks()
        {
            NpcBarks.Spoken -= OnBarkSpoken;
            NpcBarks.Spoken += OnBarkSpoken;
        }

        void UnbindBarks()
        {
            NpcBarks.Spoken -= OnBarkSpoken;
            HideBark();
        }

        void QueryBarks(VisualElement root)
        {
            if (root == null)
            {
                HideBark();
                _barkLabel = null;
                return;
            }

            if (_barkLabel != null && _barkLabel.parent == root) return;

            HideBark();
            _barkLabel = root.Q<Label>(BarkLabelName);

            if (_barkLabel == null)
            {
                _barkLabel = new Label
                {
                    name = BarkLabelName,
                    enableRichText = false,
                    pickingMode = PickingMode.Ignore
                };

                var style = _barkLabel.style;
                style.position = Position.Absolute;
                style.bottom = Length.Percent(18f);
                style.left = Length.Percent(50f);
                style.translate = new Translate(Length.Percent(-50f), 0f);
                style.maxWidth = Length.Percent(60f);
                style.whiteSpace = WhiteSpace.Normal;
                style.unityTextAlign = TextAnchor.MiddleCenter;
                style.color = Color.white;
                style.fontSize = 20f;
                style.backgroundColor = new Color(0.03f, 0.04f, 0.05f, 0.65f);
                style.paddingLeft = 16f;
                style.paddingRight = 16f;
                style.paddingTop = 8f;
                style.paddingBottom = 8f;
                style.display = DisplayStyle.None;

                root.Add(_barkLabel);
            }

            HideBark();
        }

        void OnBarkSpoken(NpcBarks speaker, string speakerName, string text)
        {
            if (_barkLabel == null || IsModalOpen || string.IsNullOrEmpty(text))
                return;

            BarkText = $"{speakerName}: {text}";
            _barkLabel.text = BarkText;
            _barkLabel.style.display = DisplayStyle.Flex;
            _barkExpire = Time.unscaledTime + Mathf.Max(3f, 0.06f * text.Length);
        }

        void TickBarks()
        {
            if (BarkText == null) return;

            if (IsModalOpen || Time.unscaledTime >= _barkExpire)
                HideBark();
        }

        void HideBark()
        {
            BarkText = null;
            _barkExpire = 0f;

            if (_barkLabel == null) return;

            _barkLabel.style.display = DisplayStyle.None;
            _barkLabel.text = string.Empty;
        }
    }
}
