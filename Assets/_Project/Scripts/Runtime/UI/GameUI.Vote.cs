using System.Collections.Generic;
using Eclipse.Narrative;
using Eclipse.Narrative.Voting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Eclipse.UI
{
    /// <summary>Panel skupinového hlasování (GDD 8.4): nemodální, hráč se může dál hýbat a mluvit.</summary>
    public sealed partial class GameUI
    {
        /// <summary>Jak dlouho zůstane na obrazovce výsledek hlasování (sekundy, lze zkrátit v testech).</summary>
        public static float VoteResultSeconds = 5f;

        VisualElement _vote, _voteRows;
        Label _voteTitle, _votePrompt, _voteTimer, _voteNote, _voteResult, _voteMine;
        readonly List<string> _voteIds = new();
        readonly List<VisualElement> _voteRowEls = new();
        readonly List<Label> _voteCounts = new();
        readonly List<VisualElement> _voteBars = new();
        string _voteBuiltId;
        string _votePick, _pendingInitiatorPick;
        VoteSnapshot _voteSnap;
        float _voteSnapAt;
        float _voteHideAt = -1f;
        bool _voteSubscribed;

        public bool IsVoteVisible => _vote != null && !_vote.ClassListContains("hidden");
        public int VoteRowCount => _voteRowEls.Count;
        public string LocalVotePick => _votePick;
        public string VoteResultText => _voteResult?.text;

        void QueryVote(VisualElement root)
        {
            _vote = root.Q("vote");
            _voteRows = root.Q("vote-rows");
            _voteTitle = root.Q<Label>("vote-title");
            _votePrompt = root.Q<Label>("vote-prompt");
            _voteTimer = root.Q<Label>("vote-timer");
            _voteNote = root.Q<Label>("vote-note");
            _voteResult = root.Q<Label>("vote-result");
            _voteMine = root.Q<Label>("vote-mine");
            _voteBuiltId = null;
            _voteRowEls.Clear(); _voteCounts.Clear(); _voteBars.Clear(); _voteIds.Clear();
            _vote?.AddToClassList("hidden");
            if (GroupVoteHub.Current != null) OnVoteChanged(GroupVoteHub.Current, GroupVoteHub.CurrentRequest);
        }

        void InitVote()
        {
            if (_voteSubscribed) return;
            _voteSubscribed = true;
            GroupVoteHub.Changed += OnVoteChanged;
            if (GroupVoteHub.Current != null) OnVoteChanged(GroupVoteHub.Current, GroupVoteHub.CurrentRequest);
        }

        void TeardownVote()
        {
            if (_voteSubscribed) GroupVoteHub.Changed -= OnVoteChanged;
            _voteSubscribed = false;
            _voteHideAt = -1f;
            _votePick = null; _pendingInitiatorPick = null; _voteSnap = null;
            _vote?.AddToClassList("hidden");
        }

        void WatchDialogueForVote(DialogueRunner runner)
        {
            if (runner == null) return;
            // Hráč, který hlasování spustil, už má hlas odevzdaný (initiatorChoice).
            runner.GroupVoteProposed += r => _pendingInitiatorPick = r?.initiatorChoice;
        }

        void OnVoteChanged(VoteSnapshot snap, GroupVoteRequest req)
        {
            if (_vote == null) return;
            if (snap == null)
            {
                // Probíhá-li zobrazení výsledku, necháme ho doběhnout.
                if (_voteHideAt < 0f) HideVote();
                return;
            }
            if (_voteSnap == null || _voteSnap.id != snap.id)
            {
                _votePick = _pendingInitiatorPick; _pendingInitiatorPick = null;
                _voteHideAt = -1f;
            }
            _voteSnap = snap;
            _voteSnapAt = Time.unscaledTime;
            if (_voteBuiltId != snap.id || _voteRowEls.Count != (snap.options?.Length ?? 0)) BuildVoteRows(snap, req);
            _voteTitle.text = Loc.T("Skupinové hlasování", "Group vote");
            _votePrompt.text = req?.prompt?.Get() ?? string.Empty;
            _voteNote.text = Loc.T("Rozhoduje hostitel", "Host decides");
            _voteNote.EnableInClassList("hidden", snap.mode != VoteMode.HostDecides);
            RefreshVoteCounts(snap);

            bool pending = snap.outcome == VoteOutcome.Pending;
            _voteRows.EnableInClassList("hidden", !pending);
            _voteTimer.EnableInClassList("hidden", !pending);
            _voteResult.EnableInClassList("hidden", pending);
            _voteMine.AddToClassList("hidden");
            if (!pending)
            {
                if (snap.outcome == VoteOutcome.Decided)
                {
                    string win = GroupVoteHub.LabelOf(snap.winningOption);
                    _voteResult.text = Loc.T("Skupina rozhodla: ", "The group decided: ") + win;
                    if (!string.IsNullOrEmpty(_votePick) && _votePick != snap.winningOption)
                    {
                        _voteMine.text = Loc.T("Tvůj hlas: ", "Your vote: ") + GroupVoteHub.LabelOf(_votePick)
                                         + Loc.T(" – zapsáno do deníku", " – noted in the journal");
                        _voteMine.RemoveFromClassList("hidden");
                    }
                }
                else _voteResult.text = Loc.T("Nikdo nehlasoval", "Nobody voted");
                _voteNote.AddToClassList("hidden");
                if (_voteHideAt < 0f) _voteHideAt = Time.unscaledTime + VoteResultSeconds;
            }
            else UpdateVoteTimer();
            _vote.RemoveFromClassList("hidden");
        }

        void BuildVoteRows(VoteSnapshot snap, GroupVoteRequest req)
        {
            _voteBuiltId = snap.id;
            _voteRows.Clear();
            _voteRowEls.Clear(); _voteCounts.Clear(); _voteBars.Clear(); _voteIds.Clear();
            int n = snap.options?.Length ?? 0;
            for (int i = 0; i < n; i++)
            {
                int index = i;
                string id = snap.options[i];
                var row = MakeEl("vote-row");
                row.name = "vote-row-" + (i + 1);
                row.Add(MakeLabel((i + 1).ToString(), "vote-row__key"));
                var mid = MakeEl("vote-row__mid");
                mid.pickingMode = PickingMode.Ignore;
                mid.Add(MakeLabel(GroupVoteHub.LabelOf(id), "vote-row__label"));
                var track = MakeEl("vote-row__track");
                track.pickingMode = PickingMode.Ignore;
                var bar = MakeEl("vote-row__bar");
                bar.pickingMode = PickingMode.Ignore;
                track.Add(bar);
                mid.Add(track);
                row.Add(mid);
                var count = MakeLabel("0", "vote-row__count");
                row.Add(count);
                var btn = MakeEl("btn");
                btn.AddToClassList("vote-row__btn");
                btn.name = "vote-btn-" + (i + 1);
                btn.focusable = true;
                btn.Add(MakeLabel(Loc.T("Hlasovat", "Vote"), "btn__label"));
                btn.RegisterCallback<ClickEvent>(_ => CastVote(index));
                row.Add(btn);
                _voteRows.Add(row);
                _voteRowEls.Add(row); _voteCounts.Add(count); _voteBars.Add(bar); _voteIds.Add(id);
            }
        }

        void RefreshVoteCounts(VoteSnapshot snap)
        {
            int total = 0;
            if (snap.counts != null) foreach (var c in snap.counts) total += c;
            for (int i = 0; i < _voteRowEls.Count; i++)
            {
                int c = snap.counts != null && i < snap.counts.Length ? snap.counts[i] : 0;
                _voteCounts[i].text = c.ToString();
                _voteBars[i].style.width = Length.Percent(total > 0 ? 100f * c / total : 0f);
                _voteRowEls[i].EnableInClassList("vote-row--mine", _voteIds[i] == _votePick);
            }
        }

        /// <summary>Odevzdá hlas pro řádek (0 = první možnost) a zapamatuje si vlastní volbu.</summary>
        public void CastVote(int index)
        {
            if (index < 0 || index >= _voteIds.Count) return;
            if (_voteSnap == null || _voteSnap.outcome != VoteOutcome.Pending) return;
            _votePick = _voteIds[index];
            GroupVoteHub.Cast(_votePick);
            RefreshVoteCounts(_voteSnap);
        }

        void HideVote()
        {
            _voteHideAt = -1f;
            _vote?.AddToClassList("hidden");
        }

        void UpdateVoteTimer()
        {
            if (_voteSnap == null || _voteTimer == null) return;
            float left = Mathf.Max(0f, _voteSnap.remainingSeconds - (Time.unscaledTime - _voteSnapAt));
            int s = Mathf.CeilToInt(left);
            _voteTimer.text = (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }

        void UpdateVote(Keyboard kb)
        {
            if (!IsVoteVisible) return;
            if (_voteHideAt >= 0f)
            {
                if (Time.unscaledTime >= _voteHideAt) HideVote();
                return;
            }
            UpdateVoteTimer();
            if (kb == null || IsModalOpen) return;
            if (kb.digit1Key.wasPressedThisFrame) CastVote(0);
            else if (kb.digit2Key.wasPressedThisFrame) CastVote(1);
            else if (kb.digit3Key.wasPressedThisFrame) CastVote(2);
            else if (kb.digit4Key.wasPressedThisFrame) CastVote(3);
        }
    }
}
