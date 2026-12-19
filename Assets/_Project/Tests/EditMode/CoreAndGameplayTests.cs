using System.Collections.Generic;
using Eclipse.AI;
using Eclipse.Core;
using Eclipse.Gameplay;
using Eclipse.Gameplay.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests
{
    public class GameClockTests
    {
        [Test] public void Advance_FullRealDay_AddsTwentyFourHours()
        {
            var c = new GameClock(48f, 0);
            c.Advance(48f * 60f);
            Assert.AreEqual(24.0, c.TotalHours, 1e-6);
            Assert.AreEqual(1, c.Day);
        }

        [Test] public void DayLength_IsClampedToAllowedRange()
        {
            Assert.AreEqual(GameClock.MinDayLengthMinutes, new GameClock(1f).DayLengthMinutes);
            Assert.AreEqual(GameClock.MaxDayLengthMinutes, new GameClock(500f).DayLengthMinutes);
        }

        [Test] public void NightAndDay_AreDetected()
        {
            var c = new GameClock();
            c.SetTime(0, 12f); Assert.IsFalse(c.IsNight);
            c.SetTime(0, 23f); Assert.IsTrue(c.IsNight);
            c.SetTime(0, 3f); Assert.IsTrue(c.IsNight);
        }

        [Test] public void CalendarDate_StartsOn20October2034()
        {
            var c = new GameClock(48f, 8);
            Assert.AreEqual(new System.DateTime(2034, 10, 20, 8, 0, 0), c.CalendarDate);
        }

        [Test] public void NegativeAdvance_IsIgnored()
        {
            var c = new GameClock(48f, 5);
            c.Advance(-10f);
            Assert.AreEqual(5.0, c.TotalHours, 1e-9);
        }
    }

    public class PlayerMotorMathTests
    {
        readonly MotorSettings s = MotorSettings.Default;

        [Test] public void Crouch_WinsOverSprint()
            => Assert.AreEqual(MoveMode.Crouch, PlayerMotorMath.ResolveMode(true, true, false, 1f));

        [Test] public void Sprint_NeedsMeaningfulInput()
        {
            Assert.AreEqual(MoveMode.Sprint, PlayerMotorMath.ResolveMode(true, false, false, 1f));
            Assert.AreEqual(MoveMode.Run, PlayerMotorMath.ResolveMode(true, false, false, 0.3f));
        }

        [Test] public void Speeds_AreRealisticallyOrdered()
        {
            Assert.Less(s.crouchSpeed, s.walkSpeed);
            Assert.Less(s.walkSpeed, s.runSpeed);
            Assert.Less(s.runSpeed, s.sprintSpeed);
            Assert.LessOrEqual(s.sprintSpeed, 7f, "Sprint nesmí být nereálně rychlý");
        }

        [Test] public void TargetSpeed_ScalesWithStickAndClamps()
        {
            Assert.AreEqual(s.runSpeed * 0.5f, PlayerMotorMath.TargetSpeed(s, MoveMode.Run, 0.5f), 1e-5f);
            Assert.AreEqual(s.runSpeed, PlayerMotorMath.TargetSpeed(s, MoveMode.Run, 3f), 1e-5f);
        }

        [Test] public void StepSpeed_AcceleratesWithoutOvershoot()
        {
            float v = 0f;
            for (int i = 0; i < 100; i++) v = PlayerMotorMath.StepSpeed(s, v, 3.2f, 0.02f);
            Assert.AreEqual(3.2f, v, 1e-4f);
        }

        [Test] public void WorldDirection_FollowsCameraYaw()
        {
            Vector3 d = PlayerMotorMath.WorldDirection(new Vector2(0, 1), 90f);
            Assert.AreEqual(1f, d.x, 1e-4f);
            Assert.AreEqual(0f, d.z, 1e-4f);
            Assert.AreEqual(Vector3.zero, PlayerMotorMath.WorldDirection(Vector2.zero, 0f));
        }

        [Test] public void WorldDirection_DiagonalIsNotFaster()
            => Assert.AreEqual(1f, PlayerMotorMath.WorldDirection(new Vector2(1, 1), 0f).magnitude, 1e-4f);
    }

    public class InteractionSelectorTests
    {
        [Test] public void PicksTargetClosestToViewCenter()
        {
            var pts = new List<Vector3> { new Vector3(0.8f, 0, 1.5f), new Vector3(0, 0, 2f) };
            Assert.AreEqual(1, InteractionSelector.SelectBest(pts, Vector3.zero, Vector3.forward, 2.5f, 35f));
        }

        [Test] public void IgnoresTargetsBehindOrTooFar()
        {
            var pts = new List<Vector3> { new Vector3(0, 0, -1f), new Vector3(0, 0, 5f) };
            Assert.AreEqual(-1, InteractionSelector.SelectBest(pts, Vector3.zero, Vector3.forward, 2.5f, 35f));
        }

        [Test] public void EmptyList_ReturnsMinusOne()
            => Assert.AreEqual(-1, InteractionSelector.SelectBest(new List<Vector3>(), Vector3.zero, Vector3.forward, 2f, 30f));
    }

    public class InventoryTests
    {
        [Test] public void RespectsWeightCapacity()
        {
            var inv = new Inventory(2f);
            Assert.IsTrue(inv.TryAdd("water", 3, 0.5f));
            Assert.IsFalse(inv.TryAdd("water", 2, 0.5f));
            Assert.AreEqual(3, inv.Count("water"));
            Assert.AreEqual(1.5f, inv.CurrentWeightKg, 1e-5f);
        }

        [Test] public void StoryItemsWeighNothing()
        {
            var inv = new Inventory(0f);
            Assert.IsTrue(inv.TryAdd("courier_tablet", 1, 0f));
        }

        [Test] public void Remove_UpdatesWeightAndCount()
        {
            var inv = new Inventory(10f);
            inv.TryAdd("bandage", 2, 0.1f);
            Assert.IsTrue(inv.TryRemove("bandage"));
            Assert.AreEqual(1, inv.Count("bandage"));
            Assert.AreEqual(0.1f, inv.CurrentWeightKg, 1e-5f);
            Assert.IsFalse(inv.TryRemove("bandage", 5));
            Assert.IsTrue(inv.TryRemove("bandage"));
            Assert.IsFalse(inv.Has("bandage"));
        }

        [Test] public void InvalidArguments_Throw()
        {
            var inv = new Inventory(5f);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => inv.TryAdd("x", 0, 1f));
            Assert.Throws<System.ArgumentException>(() => inv.TryAdd("", 1, 1f));
        }
    }

    public class NpcScheduleTests
    {
        static NpcSchedule Make() => new NpcSchedule(new[]
        {
            new ScheduleEntry(22f, "sleep", "home"),
            new ScheduleEntry(7f, "work", "harbor"),
            new ScheduleEntry(12f, "lunch", "cafe"),
        });

        [Test] public void ReturnsEntryActiveAtHour()
        {
            var s = Make();
            Assert.AreEqual("work", s.At(9f).activity);
            Assert.AreEqual("lunch", s.At(12f).activity);
            Assert.AreEqual("sleep", s.At(23.5f).activity);
        }

        [Test] public void WrapsOverMidnight()
            => Assert.AreEqual("sleep", Make().At(3f).activity);

        [Test] public void InvalidHour_Throws()
            => Assert.Throws<System.ArgumentOutOfRangeException>(() => new NpcSchedule(new[] { new ScheduleEntry(25f, "x", "y") }));
    }
}
