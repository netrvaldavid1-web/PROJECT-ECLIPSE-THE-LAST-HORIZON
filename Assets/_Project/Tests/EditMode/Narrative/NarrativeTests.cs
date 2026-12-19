using System.Collections.Generic;
using Eclipse.Gameplay.Interaction;
using Eclipse.Narrative;
using Eclipse.Save;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests
{
    /// <summary>Testovací kontext: příznaky + inventář bez scény.</summary>
    sealed class FakeContext : INarrativeContext
    {
        public readonly Inventory Inv = new(20f);
        public WorldFlags Flags { get; } = new();
        public int ItemCount(string id) => Inv.Count(id);
        public bool GiveItem(string id, int n) => Inv.TryAdd(id, n, 0.1f);
        public bool TakeItem(string id, int n) => Inv.TryRemove(id, n);
    }

    public class ConditionTests
    {
        [Test] public void FlagOperators()
        {
            var c = new FakeContext();
            c.Flags.Set("a", "mara"); c.Flags.Set("n", "3");
            Assert.IsTrue(NarrativeLogic.Check(new Condition { key = "a" }, c));
            Assert.IsTrue(NarrativeLogic.Check(new Condition { key = "b", op = "unset" }, c));
            Assert.IsTrue(NarrativeLogic.Check(new Condition { key = "a", op = "==", value = "mara" }, c));
            Assert.IsFalse(NarrativeLogic.Check(new Condition { key = "a", op = "!=", value = "mara" }, c));
            Assert.IsTrue(NarrativeLogic.Check(new Condition { key = "n", op = ">=", value = "3" }, c));
            Assert.IsFalse(NarrativeLogic.Check(new Condition { key = "n", op = ">", value = "3" }, c));
        }

        [Test] public void ItemConditionAndGiveTakeEffects()
        {
            var c = new FakeContext();
            var has2 = new Condition { type = "item", key = "water_bottle", op = ">=", value = "2" };
            Assert.IsFalse(NarrativeLogic.Check(has2, c));
            NarrativeLogic.Apply(new Effect { op = "give", key = "water_bottle", value = "2" }, c);
            Assert.IsTrue(NarrativeLogic.Check(has2, c));
            NarrativeLogic.Apply(new Effect { op = "take", key = "water_bottle", value = "1" }, c);
            Assert.AreEqual(1, c.Inv.Count("water_bottle"));
        }

        [Test] public void AddEffectCounts()
        {
            var c = new FakeContext();
            NarrativeLogic.Apply(new Effect { op = "add", key = "x" }, c);
            NarrativeLogic.Apply(new Effect { op = "add", key = "x", value = "4" }, c);
            Assert.AreEqual(5, c.Flags.GetInt("x"));
        }

        [Test] public void UnknownTypeThrows()
            => Assert.Throws<System.ArgumentException>(() => NarrativeLogic.Check(new Condition { type = "magic" }, new FakeContext()));
    }

    public class QuestRunnerTests
    {
        static QuestDefinition TwoStep() => new()
        {
            id = "q", title = new LocText { cs = "Úkol" },
            startWhen = { new Condition { key = "start" } },
            steps =
            {
                new QuestStep { id = "s1", completeWhen = { new Condition { type = "item", key = "medicine_box" } } },
                new QuestStep { id = "s2", completeWhen = { new Condition { key = "talked" } }, onComplete = { new Effect { op = "take", key = "medicine_box" } } },
            },
            onComplete = { new Effect { key = "q.reward" } },
        };

        [Test] public void FullLifecycle()
        {
            var c = new FakeContext();
            var r = new QuestRunner(c); r.Add(TwoStep());
            var q = r.Quests[0];
            r.Evaluate();
            Assert.AreEqual(QuestStatus.NotStarted, r.StatusOf(q));
            c.Flags.Set("start", "1"); r.Evaluate();
            Assert.AreEqual("s1", r.CurrentStep(q).id);
            c.GiveItem("medicine_box", 1); r.Evaluate();
            Assert.AreEqual("s2", r.CurrentStep(q).id);
            c.Flags.Set("talked", "1"); r.Evaluate();
            Assert.AreEqual(QuestStatus.Completed, r.StatusOf(q));
            Assert.AreEqual(0, c.Inv.Count("medicine_box"), "Odevzdání léků");
            Assert.IsTrue(c.Flags.Has("q.reward"));
        }

        [Test] public void ChainedStepsResolveInOneEvaluate()
        {
            var c = new FakeContext();
            c.Flags.Set("start", "1"); c.GiveItem("medicine_box", 1); c.Flags.Set("talked", "1");
            var r = new QuestRunner(c); r.Add(TwoStep());
            r.Evaluate();
            Assert.AreEqual(QuestStatus.Completed, r.StatusOf(r.Quests[0]));
        }

        [Test] public void StateSurvivesFlagSnapshot()
        {
            var c = new FakeContext();
            var r = new QuestRunner(c); r.Add(TwoStep());
            c.Flags.Set("start", "1"); r.Evaluate();
            var snap = JsonUtility.ToJson(c.Flags.Capture());
            var c2 = new FakeContext();
            c2.Flags.Restore(JsonUtility.FromJson<WorldFlags.Snapshot>(snap));
            var r2 = new QuestRunner(c2); r2.Add(TwoStep());
            Assert.AreEqual("s1", r2.CurrentStep(r2.Quests[0]).id);
        }

        [Test] public void QuestWithoutSteps_Throws()
            => Assert.Throws<System.ArgumentException>(() => new QuestRunner(new FakeContext()).Add(new QuestDefinition { id = "x" }));
    }

    public class DialogueRunnerTests
    {
        static DialogueGraph Graph() => new()
        {
            id = "lena", speaker = new LocText { cs = "Lena" },
            entries =
            {
                new DialogueEntry { when = { new Condition { key = "met", op = "set" } }, node = "again" },
                new DialogueEntry { node = "hello" },
            },
            nodes =
            {
                new DialogueNode { id = "hello", text = new LocText { cs = "Ahoj." }, set = { new Effect { key = "met" } }, next = "ask" },
                new DialogueNode { id = "ask", text = new LocText { cs = "Pomůžeš?" }, choices =
                {
                    new DialogueChoice { text = new LocText { cs = "Ano" }, next = "yes", set = { new Effect { key = "helps" } } },
                    new DialogueChoice { text = new LocText { cs = "Mám léky" }, next = "yes", when = { new Condition { type = "item", key = "medicine_box" } } },
                    new DialogueChoice { text = new LocText { cs = "Ne" } },
                } },
                new DialogueNode { id = "yes", text = new LocText { cs = "Díky." } },
                new DialogueNode { id = "again", text = new LocText { cs = "Zase ty." } },
            },
        };

        [Test] public void WalksGraph_AppliesEffects_HidesUnavailableChoices()
        {
            var c = new FakeContext();
            var d = new DialogueRunner(Graph(), c);
            Assert.IsTrue(d.Start());
            Assert.AreEqual("hello", d.Current.id);
            Assert.IsTrue(c.Flags.Has("met"));
            d.Continue();
            Assert.AreEqual(2, d.VisibleChoices.Count, "Volba s léky je skrytá");
            d.Choose(0);
            Assert.IsTrue(c.Flags.Has("helps"));
            Assert.AreEqual("yes", d.Current.id);
            d.Continue();
            Assert.IsTrue(d.IsFinished);
        }

        [Test] public void EntryDependsOnFlags()
        {
            var c = new FakeContext(); c.Flags.Set("met", "1");
            var d = new DialogueRunner(Graph(), c); d.Start();
            Assert.AreEqual("again", d.Current.id);
        }

        [Test] public void Validate_FindsBrokenLinks()
        {
            var g = Graph();
            Assert.IsEmpty(g.Validate());
            g.nodes[0].next = "missing";
            Assert.IsNotEmpty(g.Validate());
        }

        [Test] public void English_FallsBackToCzech()
        {
            Loc.Language = "en";
            try { Assert.AreEqual("Ahoj.", new LocText { cs = "Ahoj." }.Get()); Assert.AreEqual("Hi", new LocText { cs = "Ahoj", en = "Hi" }.Get()); }
            finally { Loc.Language = "cs"; }
        }
    }

    public class SaveFormatTests
    {
        static SaveGame Sample() => new()
        {
            savedAtUtc = "2034-10-20T08:00:00Z", sceneName = "HarborLane", clockTotalHours = 31.5,
            playerPosition = new Vector3(1, 2, 3), playerYaw = 90,
            entries = { new SaveEntry { id = "player.inventory", json = "{\"items\":[]}" } },
        };

        [Test] public void RoundTrip()
        {
            var text = SaveSerializer.Serialize(Sample());
            Assert.AreEqual(LoadError.None, SaveSerializer.TryDeserialize(text, out var g));
            Assert.AreEqual(31.5, g.clockTotalHours, 1e-9);
            Assert.AreEqual(new Vector3(1, 2, 3), g.playerPosition);
            Assert.AreEqual("{\"items\":[]}", g.Get("player.inventory"));
        }

        [Test] public void TamperedFile_IsDetected()
        {
            var text = SaveSerializer.Serialize(Sample()).Replace("31.5", "999.5");
            Assert.AreEqual(LoadError.ChecksumMismatch, SaveSerializer.TryDeserialize(text, out _));
        }

        [Test] public void GarbageAndEmpty()
        {
            Assert.AreEqual(LoadError.Missing, SaveSerializer.TryDeserialize("", out _));
            Assert.AreNotEqual(LoadError.None, SaveSerializer.TryDeserialize("{not json", out _));
        }

        [Test] public void NewerVersion_IsRejected()
        {
            var s = Sample(); s.schemaVersion = SaveGame.CurrentVersion + 1;
            Assert.AreEqual(LoadError.TooNew, SaveSerializer.TryDeserialize(SaveSerializer.Serialize(s), out _));
        }

        [Test] public void Version0_IsMigrated()
        {
            var s = Sample(); s.schemaVersion = 0; s.entries = null;
            Assert.AreEqual(LoadError.None, SaveSerializer.TryDeserialize(SaveSerializer.Serialize(s), out var g));
            Assert.AreEqual(SaveGame.CurrentVersion, g.schemaVersion);
            Assert.IsNotNull(g.entries);
        }

        [Test] public void InventorySnapshot_RoundTrip()
        {
            var inv = new Inventory(5f); inv.TryAdd("water_bottle", 2, 0.55f);
            var copy = new Inventory(5f);
            copy.Restore(JsonUtility.FromJson<Inventory.Snapshot>(JsonUtility.ToJson(inv.Capture())));
            Assert.AreEqual(2, copy.Count("water_bottle"));
            Assert.AreEqual(1.1f, copy.CurrentWeightKg, 1e-4f);
        }
    }
}
