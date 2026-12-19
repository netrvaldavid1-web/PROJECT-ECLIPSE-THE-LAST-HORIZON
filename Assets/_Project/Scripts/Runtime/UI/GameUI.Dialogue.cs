using System.Collections.Generic;
using Eclipse.Narrative;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Eclipse.UI
{
    public sealed partial class GameUI
    {
        VisualElement _dialogue, _choices, _continue;
        Label _speaker, _dialogueText, _continueLabel, _continueKey;
        DialogueRunner _runner;
        readonly List<VisualElement> _choiceEls = new();
        int _choiceIndex;

        public DialogueRunner ActiveDialogue => _runner;
        public int ChoiceCount => _choiceEls.Count;
        public int SelectedChoice => _choiceIndex;
        public bool IsContinueVisible => _continue != null && !_continue.ClassListContains("hidden");

        void QueryDialogue(VisualElement root)
        {
            _dialogue = root.Q("dialogue");
            _speaker = root.Q<Label>("dialogue-speaker");
            _dialogueText = root.Q<Label>("dialogue-text");
            _choices = root.Q("dialogue-choices");
            _continue = root.Q("dialogue-continue");
            _continueLabel = root.Q<Label>("dialogue-continue-label");
            _continueKey = root.Q<Label>("dialogue-continue-key");
            _continue.RegisterCallback<ClickEvent>(_ => ContinueDialogue());
            _choiceEls.Clear();
            if (_runner != null) RenderDialogue(); else _dialogue.AddToClassList("hidden");
        }

        /// <summary>Otevře dialogový panel pro rozběhnutý rozhovor (volá se z NarrativeDirector.DialogueStarted).</summary>
        public void ShowDialogue(DialogueRunner runner)
        {
            if (runner == null || runner.IsFinished) return;
            if (IsTabletOpen) CloseTablet();
            if (_runner != null) _runner.GroupVoteProposed -= OnGroupVoteProposed;
            _runner = runner;
            _runner.GroupVoteProposed += OnGroupVoteProposed;
            _choiceIndex = 0;
            ApplyModal();
            RenderDialogue();
        }

        // Volba se stala skupinovým hlasováním: rozhovor končí, výsledek ukáže panel hlasování.
        void OnGroupVoteProposed(Eclipse.Narrative.Voting.GroupVoteRequest _) => CloseDialogue();

        public void CloseDialogue()
        {
            if (_runner != null) _runner.GroupVoteProposed -= OnGroupVoteProposed;
            _runner = null;
            _choiceEls.Clear();
            _choices?.Clear();
            _dialogue?.AddToClassList("hidden");
            ApplyModal();
        }

        void RenderDialogue()
        {
            if (_dialogue == null) return;
            if (_runner == null || _runner.IsFinished) { CloseDialogue(); return; }
            var node = _runner.Current;
            _dialogue.RemoveFromClassList("hidden");
            _speaker.text = (_runner.SpeakerName ?? string.Empty).ToUpperInvariant();
            _speaker.EnableInClassList("hidden", string.IsNullOrEmpty(_speaker.text));
            _dialogueText.text = node.text?.Get() ?? string.Empty;
            _choices.Clear();
            _choiceEls.Clear();
            var choices = _runner.VisibleChoices;
            for (int i = 0; i < choices.Count; i++)
            {
                int index = i;
                var row = MakeEl("choice");
                row.name = "choice-" + (i + 1);
                row.focusable = true;
                row.Add(MakeLabel((i + 1).ToString(), "choice__num"));
                row.Add(MakeLabel(choices[i].text?.Get() ?? string.Empty, "choice__text"));
                row.RegisterCallback<ClickEvent>(_ => ChooseDialogue(index));
                row.RegisterCallback<PointerEnterEvent>(_ => SelectChoice(index));
                _choices.Add(row);
                _choiceEls.Add(row);
            }
            _choiceIndex = Mathf.Clamp(_choiceIndex, 0, Mathf.Max(0, _choiceEls.Count - 1));
            SelectChoice(_choiceIndex);
            _continueLabel.text = Loc.T("Pokračovat", "Continue");
            _continueKey.text = _usingPad ? "A" : "E";
            _continue.EnableInClassList("hidden", _choiceEls.Count > 0);
        }

        void SelectChoice(int index)
        {
            if (_choiceEls.Count == 0) return;
            _choiceIndex = Mathf.Clamp(index, 0, _choiceEls.Count - 1);
            for (int i = 0; i < _choiceEls.Count; i++) _choiceEls[i].EnableInClassList("choice--selected", i == _choiceIndex);
        }

        /// <summary>Vybere volbu podle pořadí (0 = první viditelná).</summary>
        public void ChooseDialogue(int visibleIndex)
        {
            if (_runner == null || visibleIndex < 0 || visibleIndex >= _runner.VisibleChoices.Count) return;
            _runner.Choose(visibleIndex);
            _choiceIndex = 0;
            RenderDialogue();
        }

        /// <summary>Pokračuje u uzlu bez voleb.</summary>
        public void ContinueDialogue()
        {
            if (_runner == null || _runner.VisibleChoices.Count > 0) return;
            _runner.Continue();
            RenderDialogue();
        }

        void HandleDialogueInput(Keyboard kb, Gamepad pad)
        {
            if (_runner == null) return;
            int count = _choiceEls.Count;
            if (count > 0)
            {
                if (kb != null)
                {
                    if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) { ChooseDialogue(0); return; }
                    if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) { ChooseDialogue(1); return; }
                    if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) { ChooseDialogue(2); return; }
                    if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) { ChooseDialogue(3); return; }
                    if (kb.upArrowKey.wasPressedThisFrame) SelectChoice((_choiceIndex + count - 1) % count);
                    if (kb.downArrowKey.wasPressedThisFrame) SelectChoice((_choiceIndex + 1) % count);
                    if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) { ChooseDialogue(_choiceIndex); return; }
                }
                if (pad != null)
                {
                    if (pad.dpad.up.wasPressedThisFrame) SelectChoice((_choiceIndex + count - 1) % count);
                    if (pad.dpad.down.wasPressedThisFrame) SelectChoice((_choiceIndex + 1) % count);
                    if (pad.buttonSouth.wasPressedThisFrame) ChooseDialogue(_choiceIndex);
                }
            }
            else
            {
                bool go = kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame
                                         || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                          || pad != null && pad.buttonSouth.wasPressedThisFrame;
                if (go) ContinueDialogue();
            }
        }
    }
}
