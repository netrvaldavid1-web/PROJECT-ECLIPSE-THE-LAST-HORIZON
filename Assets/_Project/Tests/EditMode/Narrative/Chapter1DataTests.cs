using System.IO;
using System.Linq;
using Eclipse.Narrative;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests
{
    /// <summary>Kontrola skutečných dat kapitoly 1: JSON se načte, odkazy sedí, celá hlavní linka jde dohrát.</summary>
    public class Chapter1DataTests
    {
        const string Dir = "Assets/_Project/Data/Narrative/Chapter1";
        static T Load<T>(string file) => JsonUtility.FromJson<T>(File.ReadAllText(Path.Combine(Dir, file)));
        static readonly string[] QuestFiles = { "Q1_After72Hours.json", "Q2_Supplies.json", "Q3_CourierTablet.json", "Q4_Radio.json" };

        [Test] public void DialoguesAreValid()
        {
            foreach (var f in new[] { "D_Lena.json", "D_Mara.json" })
            {
                var g = Load<DialogueGraph>(f);
                Assert.IsNotEmpty(g.nodes, f);
                CollectionAssert.IsEmpty(g.Validate(), f);
                foreach (var n in g.nodes) Assert.IsFalse(string.IsNullOrEmpty(n.text.en), $"{f}:{n.id} missing EN");
            }
        }

        [Test] public void QuestsLoad()
        {
            foreach (var f in QuestFiles)
            {
                var q = Load<QuestDefinition>(f);
                Assert.IsNotEmpty(q.steps, f);
                Assert.IsTrue(q.steps.All(s => s.objective != null && !s.objective.IsEmpty), f);
            }
        }

        /// <summary>Simulace hráče: projde mise 1–3 jen přes rozhovory a předměty, jak to udělá hra.</summary>
        [TestCase("mara")]
        [TestCase("council")]
        [TestCase("keep")]
        public void MainLine_IsCompletable(string k1)
        {
            var ctx = new FakeContext();
            var runner = new QuestRunner(ctx);
            foreach (var f in QuestFiles) runner.Add(Load<QuestDefinition>(f));
            var lena = Load<DialogueGraph>("D_Lena.json");
            var mara = Load<DialogueGraph>("D_Mara.json");

            void Talk(DialogueGraph g, params int[] picks)
            {
                var d = new DialogueRunner(g, ctx);
                Assert.IsTrue(d.Start(), g.id + " has no entry");
                int p = 0;
                for (int guard = 0; !d.IsFinished && guard < 50; guard++)
                {
                    if (d.VisibleChoices.Count > 0) d.Choose(p < picks.Length ? picks[p++] : 0);
                    else d.Continue();
                }
                runner.Evaluate();
            }

            runner.Evaluate();
            Talk(lena);
            Assert.IsTrue(ctx.Flags.Has("doc.pharmacy_list"));
            ctx.Flags.Set("ch1.surface", "1"); runner.Evaluate();
            Assert.AreEqual("done", ctx.Flags.Get("quest.ch1_m1_after72"));

            ctx.Flags.Set("ch1.found_pharmacy", "1");
            ctx.GiveItem("key_pharmacy", 1); runner.Evaluate();
            ctx.GiveItem("medicine_box", 1); ctx.GiveItem("insulin", 1); runner.Evaluate();
            Assert.AreEqual("active:return", ctx.Flags.Get("quest.ch1_m2_supplies"));

            Talk(lena);
            Assert.AreEqual("done", ctx.Flags.Get("quest.ch1_m2_supplies"));
            Assert.AreEqual(0, ctx.Inv.Count("insulin"), "meds handed over");
            Assert.AreEqual(1, ctx.Inv.Count("data_card"));

            int pick = k1 == "mara" ? 0 : k1 == "council" ? 1 : 2;
            Talk(mara, 0, pick);
            Assert.AreEqual(k1, ctx.Flags.Get("ch1.k1_mini"));
            Assert.AreEqual("done", ctx.Flags.Get("quest.ch1_m3_tablet"));
            Assert.IsTrue(ctx.Flags.Has("ch1.m3_done"));

            var after = new DialogueRunner(lena, ctx); after.Start();
            Assert.AreEqual("k1_" + k1, after.Current.id, "Lena reacts to the choice");
            while (!after.IsFinished) after.Continue();

            // Mise 4 – Rozhlas
            runner.Evaluate();
            Assert.AreEqual("active:cabinet", ctx.Flags.Get("quest.ch1_m4_radio"));
            var brief = new DialogueRunner(lena, ctx); brief.Start();
            Assert.AreEqual("radio_go", brief.Current.id, "k1 reaction plays once, then the radio brief");
            ctx.Flags.Set("ch1.m4_at_cabinet", "1"); runner.Evaluate();
            Assert.AreEqual("active:power", ctx.Flags.Get("quest.ch1_m4_radio"));
            ctx.Flags.Set("ch1.radio_on", "1"); runner.Evaluate();
            Assert.AreEqual("active:report", ctx.Flags.Get("quest.ch1_m4_radio"));
            Talk(lena);
            Assert.AreEqual("done", ctx.Flags.Get("quest.ch1_m4_radio"));
            Assert.IsTrue(ctx.Flags.Has("ch1.m4_done"));
        }

        [Test] public void Mara_LaterKeepsQuestOpen()
        {
            var ctx = new FakeContext();
            ctx.Flags.Set("ch1.tablet_checked", "1");
            var d = new DialogueRunner(Load<DialogueGraph>("D_Mara.json"), ctx);
            d.Start(); d.Choose(0); d.Continue(); // meet -> ev -> ask
            d.Choose(3);
            Assert.IsFalse(ctx.Flags.Has("ch1.k1_mini"));
            var again = new DialogueRunner(Load<DialogueGraph>("D_Mara.json"), ctx); again.Start();
            Assert.AreEqual("ask", again.Current.id);
        }
    }
}
