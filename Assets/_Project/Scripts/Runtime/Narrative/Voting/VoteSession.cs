using System;
using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.Narrative.Voting
{
    /// <summary>Voting mode (GDD 8.4).</summary>
    public enum VoteMode
    {
        Majority = 0,
        HostDecides = 1 // "Rozhoduje hostitel"
    }

    /// <summary>State of a vote.</summary>
    public enum VoteOutcome
    {
        Pending = 0,
        Decided = 1,
        NoVotes = 2
    }

    /// <summary>Serializable snapshot for network replication (clients only display it).</summary>
    [Serializable]
    public class VoteSnapshot
    {
        public string id;
        public string[] options;
        public int[] counts;
        public float remainingSeconds;
        public VoteOutcome outcome;
        public string winningOption;
        public VoteMode mode;
    }

    /// <summary>
    /// Server-side group vote. Pure C#, advanced by <see cref="Tick"/>.
    /// Tie rule (Majority): if the leader voted for one of the tied options, that option wins;
    /// otherwise the tied option whose current count was reached earliest wins (each change of
    /// an option's count stamps it with an increasing sequence number; lowest stamp wins).
    /// HostDecides: only the leader's vote counts; if the leader never voted, outcome is NoVotes.
    /// </summary>
    public sealed class VoteSession
    {
        public const float MinDiscussionSeconds = 60f;
        public const float MaxDiscussionSeconds = 180f;

        private readonly List<string> _options;
        private readonly HashSet<ulong> _eligible;
        private readonly Dictionary<ulong, string> _votes = new Dictionary<ulong, string>();
        private readonly Dictionary<string, int> _counts = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _stamps = new Dictionary<string, int>();
        private int _seq;

        public string Id { get; }
        public ulong LeaderId { get; }
        public VoteMode Mode { get; }
        public float DiscussionSeconds { get; }
        public float RemainingSeconds { get; private set; }
        public VoteOutcome Outcome { get; private set; } = VoteOutcome.Pending;
        public string WinningOption { get; private set; }
        public IReadOnlyList<string> Options => _options;

        public event Action<VoteSession> Completed;

        public VoteSession(string id, IEnumerable<string> options, IEnumerable<ulong> eligibleVoters,
            ulong leaderId, float discussionSeconds = 120f, VoteMode mode = VoteMode.Majority)
        {
            Id = id;
            LeaderId = leaderId;
            Mode = mode;
            DiscussionSeconds = Mathf.Clamp(discussionSeconds, MinDiscussionSeconds, MaxDiscussionSeconds);
            RemainingSeconds = DiscussionSeconds;
            _options = new List<string>();
            if (options != null)
            {
                foreach (var o in options)
                {
                    if (string.IsNullOrEmpty(o) || _counts.ContainsKey(o)) continue;
                    _options.Add(o);
                    _counts[o] = 0;
                    _stamps[o] = 0;
                }
            }
            _eligible = new HashSet<ulong>(eligibleVoters ?? new ulong[0]);
        }

        public bool IsEligible(ulong voter) => _eligible.Contains(voter);

        public int CountOf(string option) => option != null && _counts.TryGetValue(option, out var c) ? c : 0;

        public string VoteOf(ulong voter) => _votes.TryGetValue(voter, out var o) ? o : null;

        public int TotalVotes => _votes.Count;

        /// <summary>Cast or change a vote. False if finished, voter not eligible or option unknown.</summary>
        public bool Vote(ulong voter, string option)
        {
            if (Outcome != VoteOutcome.Pending) return false;
            if (!_eligible.Contains(voter)) return false;
            if (option == null || !_counts.ContainsKey(option)) return false;

            if (_votes.TryGetValue(voter, out var prev))
            {
                if (prev == option) return true;
                Change(prev, -1);
            }
            _votes[voter] = option;
            Change(option, +1);
            CheckEarlyCompletion();
            return true;
        }

        /// <summary>An eligible voter left: their vote is removed and the vote may complete early.</summary>
        public void RemoveVoter(ulong voter)
        {
            if (Outcome != VoteOutcome.Pending) return;
            if (!_eligible.Remove(voter)) return;
            if (_votes.TryGetValue(voter, out var prev))
            {
                _votes.Remove(voter);
                Change(prev, -1);
            }
            CheckEarlyCompletion();
        }

        /// <summary>Advance time; completes the vote when the discussion time runs out.</summary>
        public void Tick(float seconds)
        {
            if (Outcome != VoteOutcome.Pending || seconds <= 0f) return;
            RemainingSeconds -= seconds;
            if (RemainingSeconds <= 0f)
            {
                RemainingSeconds = 0f;
                Finish();
            }
        }

        /// <summary>Voters whose vote differs from the winning option (ascending id). Empty unless Decided.</summary>
        public IReadOnlyList<ulong> Dissenters
        {
            get
            {
                var list = new List<ulong>();
                if (Outcome != VoteOutcome.Decided) return list;
                foreach (var kv in _votes)
                    if (kv.Value != WinningOption) list.Add(kv.Key);
                list.Sort();
                return list;
            }
        }

        public VoteSnapshot Capture()
        {
            var counts = new int[_options.Count];
            for (int i = 0; i < counts.Length; i++) counts[i] = _counts[_options[i]];
            return new VoteSnapshot
            {
                id = Id,
                options = _options.ToArray(),
                counts = counts,
                remainingSeconds = RemainingSeconds,
                outcome = Outcome,
                winningOption = WinningOption,
                mode = Mode
            };
        }

        private void Change(string option, int delta)
        {
            _counts[option] += delta;
            _stamps[option] = ++_seq;
        }

        private void CheckEarlyCompletion()
        {
            if (Mode == VoteMode.HostDecides)
            {
                if (_votes.ContainsKey(LeaderId)) Finish();
            }
            else if (_eligible.Count > 0 && _votes.Count >= _eligible.Count)
            {
                Finish();
            }
        }

        private void Finish()
        {
            if (Outcome != VoteOutcome.Pending) return;
            WinningOption = ComputeWinner();
            Outcome = WinningOption == null ? VoteOutcome.NoVotes : VoteOutcome.Decided;
            Completed?.Invoke(this);
        }

        private string ComputeWinner()
        {
            if (Mode == VoteMode.HostDecides)
                return _votes.TryGetValue(LeaderId, out var lv) ? lv : null;

            int max = 0;
            foreach (var o in _options) if (_counts[o] > max) max = _counts[o];
            if (max == 0) return null;

            string best = null;
            foreach (var o in _options)
            {
                if (_counts[o] != max) continue;
                if (best == null || _stamps[o] < _stamps[best]) best = o;
            }
            // Leader tie-break: leader's vote wins if it is one of the tied options.
            if (_votes.TryGetValue(LeaderId, out var leaderVote) && _counts[leaderVote] == max)
                return leaderVote;
            return best;
        }
    }
}
