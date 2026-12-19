using Eclipse.Gameplay.Interaction;
using Eclipse.Gameplay.Survival;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.Survival
{
    public class SurvivalTests
    {
        static void Run(NeedsModel m, float hours, ActivityLevel a = ActivityLevel.Low)
        {
            for (float t = 0; t < hours; t += 0.1f) m.Tick(0.1f, a, 0f, 1f);
        }

        [Test]
        public void Light_OneDayWithoutWater_MildThirst_NoSprint()
        {
            var m = new NeedsModel(SurvivalMode.Light);
            Assert.IsTrue(m.SprintAllowed);
            Run(m, 24f);
            Assert.GreaterOrEqual((int)m.Severity(Need.Hydration), (int)NeedSeverity.Mild);
            Assert.IsTrue(m.IsRelevant(Need.Hydration));
            Assert.IsFalse(m.SprintAllowed);
        }

        [Test]
        public void Light_ThreeDays_NeverKills()
        {
            var m = new NeedsModel(SurvivalMode.Light);
            Run(m, 72f, ActivityLevel.High);
            Assert.GreaterOrEqual(m.hydration, NeedsModel.HydrationFloor);
            Assert.GreaterOrEqual(m.satiety, NeedsModel.SatietyFloor);
            Assert.GreaterOrEqual(m.energy, NeedsModel.EnergyFloor);
            Assert.Greater(m.hydration, 0f);
            Assert.GreaterOrEqual(m.SpeedMultiplier, 0.75f);
            Assert.Greater(m.StaminaRegenMultiplier, 0f);
        }

        [Test]
        public void Light_HungerShowsAfterAboutThreeDays_NotBefore()
        {
            var m = new NeedsModel(SurvivalMode.Light);
            Run(m, 48f);
            Assert.AreEqual(NeedSeverity.None, m.Severity(Need.Satiety));
            Run(m, 26f);
            Assert.AreEqual(NeedSeverity.Mild, m.Severity(Need.Satiety));
            Assert.Less(m.StaminaRegenMultiplier, 1f);
        }

        [Test]
        public void Off_NeverChanges()
        {
            var m = new NeedsModel(SurvivalMode.Off);
            Run(m, 96f, ActivityLevel.High);
            Assert.AreEqual(1f, m.hydration);
            Assert.AreEqual(1f, m.satiety);
            Assert.AreEqual(1f, m.energy);
            Assert.AreEqual(1f, m.warmth);
            Assert.IsTrue(m.SprintAllowed);
            Assert.AreEqual(1f, m.SpeedMultiplier);
        }

        [Test]
        public void Realistic_FasterThanLight()
        {
            var l = new NeedsModel(SurvivalMode.Light);
            var r = new NeedsModel(SurvivalMode.Realistic);
            Run(l, 12f); Run(r, 12f);
            Assert.Less(r.hydration, l.hydration);
            Assert.Less(r.satiety, l.satiety);
        }

        [Test]
        public void Sprint_DrainsEnergyFasterThanWalking()
        {
            var w = new NeedsModel(); var s = new NeedsModel();
            Run(w, 4f, ActivityLevel.Low); Run(s, 4f, ActivityLevel.High);
            Assert.Less(s.energy, w.energy);
        }

        [Test]
        public void Rest_RestoresEnergy()
        {
            var m = new NeedsModel();
            Run(m, 20f);
            float before = m.energy;
            m.Rest(8f);
            Assert.Greater(m.energy, before);
        }

        [Test]
        public void Cold_LowersWarmth_ClothingHelps()
        {
            var bare = new NeedsModel(); var dressed = new NeedsModel();
            for (int i = 0; i < 100; i++) { bare.Tick(0.1f, ActivityLevel.Low, 1f, 0f); dressed.Tick(0.1f, ActivityLevel.Low, 1f, 0.8f); }
            Assert.Less(bare.warmth, dressed.warmth);
            Assert.GreaterOrEqual(bare.warmth, NeedsModel.WarmthFloor);
        }

        [Test]
        public void ConsumeWater_RestoresAndRemovesItem()
        {
            var inv = new Inventory(20f);
            inv.TryAdd("water_bottle", 2, 0.5f);
            var m = new NeedsModel { hydration = 0.4f };
            Assert.IsTrue(ItemEffects.TryConsume(inv, m, "water_bottle", out string msg));
            Assert.AreEqual("Napil ses.", msg);
            Assert.AreEqual(0.85f, m.hydration, 1e-4f);
            Assert.AreEqual(1, inv.Count("water_bottle"));
        }

        [Test]
        public void ConsumeFood_RestoresSatiety()
        {
            var inv = new Inventory(20f);
            inv.TryAdd("canned_food", 1, 0.4f);
            var m = new NeedsModel { satiety = 0.5f, hydration = 0.5f };
            Assert.IsTrue(ItemEffects.TryConsume(inv, m, "canned_food", out string msg));
            Assert.AreEqual("Najedl ses.", msg);
            Assert.AreEqual(0.85f, m.satiety, 1e-4f);
            Assert.AreEqual(0.55f, m.hydration, 1e-4f);
            Assert.AreEqual(0, inv.Count("canned_food"));
        }

        [Test]
        public void ConsumeUnknown_ReturnsMessage_KeepsItem()
        {
            var inv = new Inventory(20f);
            inv.TryAdd("rusty_key", 1, 0.1f);
            var m = new NeedsModel();
            Assert.IsFalse(ItemEffects.TryConsume(inv, m, "rusty_key", out string msg));
            Assert.AreEqual("Tohle se nedá sníst.", msg);
            Assert.AreEqual(1, inv.Count("rusty_key"));
        }

        [Test]
        public void Json_RoundTrip()
        {
            var m = new NeedsModel(SurvivalMode.Realistic);
            Run(m, 30f);
            var copy = JsonUtility.FromJson<NeedsModel>(JsonUtility.ToJson(m));
            Assert.AreEqual(m.mode, copy.mode);
            Assert.AreEqual(m.hydration, copy.hydration, 1e-6f);
            Assert.AreEqual(m.satiety, copy.satiety, 1e-6f);
            Assert.AreEqual(m.energy, copy.energy, 1e-6f);
            Assert.AreEqual(m.warmth, copy.warmth, 1e-6f);
        }
    }
}
