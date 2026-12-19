using NUnit.Framework;
using UnityEngine;
using Eclipse.Narrative.Voting;

namespace Eclipse.Tests.Voting
{
    public class VoteSessionTests
    {
        private const ulong Leader = 1;

        private static VoteSession Make(VoteMode mode = VoteMode.Majority, float t = 120f, params ulong[] voters)
        {
            if (voters.Length == 0) voters = new ulong[] { 1, 2, 3, 4, 5 };
            return new VoteSession("v1", new[] { "a", "b", "c" }, voters, Leader, t, mode);
        }

        [Test]
        public void Majority_PluralityWinsOnTimeout()
        {
            var v = Make();
            v.Vote(2, "b"); v.Vote(3, "b"); v.Vote(4, "a");
            v.Tick(200f);
            Assert.AreEqual(VoteOutcome.Decided, v.Outcome);
            Assert.AreEqual("b", v.WinningOption);
            Assert.AreEqual(2, v.CountOf("b"));
        }

        [Test]
        public void ChangingVote_MovesCount()
        {
            var v = Make();
            v.Vote(2, "a");
            v.Vote(2, "c");
            Assert.AreEqual(0, v.CountOf("a"));
            Assert.AreEqual(1, v.CountOf("c"));
            Assert.AreEqual("c", v.VoteOf(2));
            Assert.AreEqual(1, v.TotalVotes);
        }

        [Test]
        public void Tie_LeaderVoteDecides()
        {
            var v = Make();
            v.Vote(2, "a"); v.Vote(3, "b"); v.Vote(Leader, "b"); v.Vote(4, "a");
            v.Tick(500f);
            Assert.AreEqual("b", v.WinningOption, "leader voted b");
        }

        [Test]
        public void Tie_LeaderVotedElsewhere_EarliestReachedWins()
        {
            var v = Make();
            v.Vote(Leader, "c");
            v.Vote(2, "b"); v.Vote(3, "a"); v.Vote(4, "a"); v.Vote(5, "b");
            // a reached 2 at step 4, b reached 2 at step 5 -> a
            v.Tick(500f);
            Assert.AreEqual(VoteOutcome.Decided, v.Outcome);
            Assert.AreEqual("a", v.WinningOption);
        }

        [Test]
        public void Tie_LeaderNotVoted_EarliestReachedWins()
        {
            var v = Make();
            v.Vote(2, "b"); v.Vote(3, "a");
            v.Tick(500f);
            Assert.AreEqual("b", v.WinningOption);
        }

        [Test]
        public void HostDecides_LeaderVoteAloneDecidesAndEndsEarly()
        {
            var v = Make(VoteMode.HostDecides);
            v.Vote(2, "a"); v.Vote(3, "a"); v.Vote(4, "a");
            Assert.AreEqual(VoteOutcome.Pending, v.Outcome);
            v.Vote(Leader, "b");
            Assert.AreEqual(VoteOutcome.Decided, v.Outcome);
            Assert.AreEqual("b", v.WinningOption);
            Assert.AreEqual(3, v.CountOf("a"), "others recorded");
            CollectionAssert.AreEqual(new ulong[] { 2, 3, 4 }, v.Dissenters);
        }

        [Test]
        public void HostDecides_LeaderSilent_NoVotesOnTimeout()
        {
            var v = Make(VoteMode.HostDecides);
            v.Vote(2, "a");
            v.Tick(500f);
            Assert.AreEqual(VoteOutcome.NoVotes, v.Outcome);
            Assert.IsNull(v.WinningOption);
        }

        [Test]
        public void Majority_EndsEarlyWhenEveryoneVoted()
        {
            var v = Make(VoteMode.Majority, 120f, 1, 2, 3);
            int fired = 0;
            v.Completed += _ => fired++;
            v.Vote(1, "a"); v.Vote(2, "a");
            Assert.AreEqual(VoteOutcome.Pending, v.Outcome);
            v.Vote(3, "b");
            Assert.AreEqual(VoteOutcome.Decided, v.Outcome);
            Assert.AreEqual("a", v.WinningOption);
            Assert.AreEqual(1, fired);
            v.Tick(500f);
            Assert.AreEqual(1, fired, "completed only once");
        }

        [Test]
        public void RemoveVoter_RemovesVoteAndMayCompleteEarly()
        {
            var v = Make(VoteMode.Majority, 120f, 1, 2, 3);
            v.Vote(1, "a"); v.Vote(2, "b");
            v.RemoveVoter(3);
            Assert.AreEqual(VoteOutcome.Decided, v.Outcome);
            Assert.AreEqual("a", v.WinningOption, "leader breaks the tie");

            var w = Make(VoteMode.Majority, 120f, 1, 2, 3);
            w.Vote(2, "b");
            w.RemoveVoter(2);
            Assert.AreEqual(0, w.CountOf("b"));
            Assert.IsNull(w.VoteOf(2));
            Assert.AreEqual(VoteOutcome.Pending, w.Outcome);
            Assert.IsFalse(w.Vote(2, "a"), "removed voter no longer eligible");
        }

        [Test]
        public void Timeout_NoVotes()
        {
            var v = Make();
            v.Tick(60f);
            Assert.AreEqual(VoteOutcome.Pending, v.Outcome);
            v.Tick(60f);
            Assert.AreEqual(VoteOutcome.NoVotes, v.Outcome);
            Assert.IsNull(v.WinningOption);
            Assert.AreEqual(0f, v.RemainingSeconds);
            Assert.AreEqual(0, v.Dissenters.Count);
        }

        [Test]
        public void Duration_IsClamped()
        {
            Assert.AreEqual(60f, Make(VoteMode.Majority, 10f).DiscussionSeconds);
            Assert.AreEqual(180f, Make(VoteMode.Majority, 999f).DiscussionSeconds);
            Assert.AreEqual(90f, Make(VoteMode.Majority, 90f).DiscussionSeconds);
        }

        [Test]
        public void IneligibleVoterAndUnknownOption_Rejected()
        {
            var v = Make();
            Assert.IsFalse(v.Vote(99, "a"));
            Assert.IsFalse(v.Vote(2, "zzz"));
            Assert.IsFalse(v.Vote(2, null));
            Assert.AreEqual(0, v.TotalVotes);
            Assert.IsTrue(v.Vote(2, "a"));
        }

        [Test]
        public void VoteAfterCompletion_Rejected()
        {
            var v = Make();
            v.Tick(500f);
            Assert.IsFalse(v.Vote(2, "a"));
        }

        [Test]
        public void Dissenters_AreVotersAgainstWinner()
        {
            var v = Make();
            v.Vote(2, "a"); v.Vote(3, "a"); v.Vote(4, "b");
            v.Tick(500f);
            CollectionAssert.AreEqual(new ulong[] { 4 }, v.Dissenters);
        }

        [Test]
        public void Tick_ReducesRemainingSeconds()
        {
            var v = Make(VoteMode.Majority, 100f);
            v.Tick(30f);
            Assert.AreEqual(70f, v.RemainingSeconds, 0.001f);
        }

        [Test]
        public void Snapshot_JsonUtilityRoundTrip()
        {
            var v = Make();
            v.Vote(2, "b"); v.Vote(3, "b"); v.Vote(4, "a");
            v.Tick(20f);
            var snap = v.Capture();
            var back = JsonUtility.FromJson<VoteSnapshot>(JsonUtility.ToJson(snap));
            Assert.AreEqual("v1", back.id);
            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, back.options);
            CollectionAssert.AreEqual(new[] { 1, 2, 0 }, back.counts);
            Assert.AreEqual(100f, back.remainingSeconds, 0.001f);
            Assert.AreEqual(VoteOutcome.Pending, back.outcome);
            Assert.AreEqual(VoteMode.Majority, back.mode);

            v.Tick(500f);
            var done = JsonUtility.FromJson<VoteSnapshot>(JsonUtility.ToJson(v.Capture()));
            Assert.AreEqual(VoteOutcome.Decided, done.outcome);
            Assert.AreEqual("b", done.winningOption);
        }
    }
}
