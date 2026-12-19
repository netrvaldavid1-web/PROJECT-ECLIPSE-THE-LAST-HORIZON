using System.Collections.Generic;
using Eclipse.Narrative;
using Eclipse.Narrative.Voting;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.Narrative
{
    public class GroupVoteDialogueTests
    {
        GroupVoteRequest _proposed;

        [SetUp] public void SetUp() { _proposed = null; }

        [TearDown] public void TearDown()
        {
            GroupVoteHub.IsGroupSession = null;
            GroupVoteHub.Propose = null;
        }

        static DialogueGraph MaraGraph()
        {
            var json = System.IO.File.ReadAllText("Assets/_Project/Data/Narrative/Chapter1/D_Mara.json");
            return JsonUtility.FromJson<DialogueGraph>(json);
        }

        static DialogueRunner RunToAsk(DialogueGraph g, INarrativeContext ctx)
        {
            var r = new DialogueRunner(g, ctx);
            typeof(DialogueRunner).GetMethod("Enter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(r, new object[] { "ask" });
            return r;
        }

        [Test] public void Solo_ChoiceAppliesEffectDirectly()
        {
            var ctx = new FakeContext();
            var r = RunToAsk(MaraGraph(), ctx);
            r.Choose(1); // council
            Assert.AreEqual("council", ctx.Flags.Get("ch1.k1_mini"));
            Assert.IsFalse(r.IsFinished, "solo continues to the follow-up node");
        }

        [Test] public void Group_ChoiceBecomesVoteProposal()
        {
            GroupVoteHub.IsGroupSession = () => true;
            GroupVoteHub.Propose = req => _proposed = req;
            var ctx = new FakeContext();
            var r = RunToAsk(MaraGraph(), ctx);
            r.Choose(1);
            Assert.IsNull(ctx.Flags.Get("ch1.k1_mini"), "effect must wait for the vote");
            Assert.IsTrue(r.IsFinished);
            Assert.NotNull(_proposed);
            Assert.AreEqual("ch1.k1", _proposed.voteId);
            Assert.AreEqual(3, _proposed.options.Count, "'later' choice has no effects and is not an option");
            Assert.AreEqual("o1", _proposed.initiatorChoice);
            Assert.AreEqual("council", _proposed.options[1].effects[0].value);
        }

        [Test] public void Group_NonDecisiveChoiceStaysLocal()
        {
            GroupVoteHub.IsGroupSession = () => true;
            GroupVoteHub.Propose = req => _proposed = req;
            var r = RunToAsk(MaraGraph(), new FakeContext());
            r.Choose(3); // later
            Assert.IsNull(_proposed);
        }

        [Test] public void Request_RoundTripsThroughJson()
        {
            var req = new GroupVoteRequest { voteId = "x", prompt = new LocText { cs = "a", en = "b" } };
            req.options.Add(new GroupVoteOption { id = "o0", label = new LocText { cs = "c", en = "d" },
                effects = new List<Effect> { new Effect { op = "set", key = "k", value = "v" } } });
            var back = JsonUtility.FromJson<GroupVoteRequest>(JsonUtility.ToJson(req));
            Assert.AreEqual("v", back.options[0].effects[0].value);
            Assert.AreEqual("b", back.prompt.en);
        }
    }
}
