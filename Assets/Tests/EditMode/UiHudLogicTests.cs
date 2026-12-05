using System.Linq;
using NUnit.Framework;
using ProjectNexus.Core;
using ProjectNexus.UI;
using UnityEngine;

namespace ProjectNexus.Tests.EditMode
{
    public sealed class UiHudLogicTests
    {
        private const float Tolerance = 0.01f;

        [TestCase(0f, 0f, 10f, 0f)]
        [TestCase(0f, 10f, 0f, 90f)]
        [TestCase(0f, 0f, -10f, 180f)]
        [TestCase(0f, -10f, 0f, -90f)]
        public void Bearing_IsMeasuredClockwiseFromWorldNorth(float _, float x, float z, float expected)
        {
            var bearing = CompassMath.Bearing(Vector3.zero, new Vector3(x, 5f, z));
            Assert.AreEqual(0f, Mathf.DeltaAngle(expected, bearing), Tolerance);
        }

        [TestCase(0f, 45f, 45f)]
        [TestCase(350f, 10f, 20f)]
        [TestCase(10f, 350f, -20f)]
        [TestCase(90f, 0f, -90f)]
        public void Offset_TakesTheShortWayRound(float heading, float bearing, float expected) =>
            Assert.AreEqual(expected, CompassMath.Offset(heading, bearing), Tolerance);

        [Test]
        public void BossBar_ShrinksOnlyWhenTheCornersWouldBeCovered()
        {
            Assert.AreEqual(1f, ProjectNexus.UI.BossHudController.FitScale(1920f, 620f, 456f));
            var scale = ProjectNexus.UI.BossHudController.FitScale(1400f, 620f, 456f);
            Assert.LessOrEqual(620f * scale * 0.5f, 700f - 456f + 0.01f);
        }

        [Test]
        public void StripPosition_ScalesWithTheVisibleArc_AndClampsOutsideIt()
        {
            Assert.AreEqual(0f, CompassMath.StripPosition(0f, 75f, 500f, out var outside), Tolerance);
            Assert.IsFalse(outside);
            Assert.AreEqual(125f, CompassMath.StripPosition(37.5f, 75f, 500f, out outside), Tolerance);
            Assert.IsFalse(outside);
            Assert.AreEqual(-250f, CompassMath.StripPosition(-140f, 75f, 500f, out outside), Tolerance);
            Assert.IsTrue(outside);
        }

        [Test]
        public void Radar_PutsWhatIsAheadAtTheTop_ForAnyHeading()
        {
            var east = RadarMath.Project(new Vector3(15f, 3f, 0f), 90f, 30f, 100f, out var clamped);
            Assert.AreEqual(0f, east.x, Tolerance);
            Assert.AreEqual(50f, east.y, Tolerance);
            Assert.IsFalse(clamped);

            var right = RadarMath.Project(new Vector3(15f, 0f, 0f), 0f, 30f, 100f, out _);
            Assert.AreEqual(50f, right.x, Tolerance);
            Assert.AreEqual(0f, right.y, Tolerance);

            var behind = RadarMath.Project(new Vector3(0f, 0f, -15f), 0f, 30f, 100f, out _);
            Assert.AreEqual(-50f, behind.y, Tolerance);
        }

        [Test]
        public void Radar_HoldsDistantContactsOnTheRim()
        {
            var point = RadarMath.Project(new Vector3(0f, 0f, 300f), 0f, 30f, 100f, out var clamped);
            Assert.IsTrue(clamped);
            Assert.AreEqual(100f, point.magnitude, Tolerance);
        }

        [TestCase(GameState.Ready, false, 0, false, false, ObjectiveKind.Standby)]
        [TestCase(GameState.WaveActive, false, 3, false, false, ObjectiveKind.Survive)]
        [TestCase(GameState.WaveActive, false, 10, true, true, ObjectiveKind.DestroyNodes)]
        [TestCase(GameState.WaveActive, false, 10, true, false, ObjectiveKind.KillWarden)]
        [TestCase(GameState.Intermission, true, 3, false, false, ObjectiveKind.ChooseUpgrade)]
        [TestCase(GameState.Intermission, false, 3, false, false, ObjectiveKind.Prepare)]
        public void Objective_FollowsTheRunState(GameState state, bool awaiting, int wave, bool boss, bool shielded, ObjectiveKind expected) =>
            Assert.AreEqual(expected, ObjectiveRules.Evaluate(state, awaiting, wave, boss, shielded));

        [Test]
        public void Notifications_ShowOneAtATime_InPriorityOrder_WithoutLosingAny()
        {
            var queue = new NotificationQueue(1);
            queue.Push("WAVE 3", NotificationKind.Wave, 50, 2f);
            queue.Push("SHOTGUN UNLOCKED", NotificationKind.Unlock, 60, 2f);

            Assert.AreEqual("SHOTGUN UNLOCKED", queue.Visible.Single().Title);
            queue.Tick(2.1f);
            Assert.AreEqual("WAVE 3", queue.Visible.Single().Title);
            queue.Tick(2.1f);
            Assert.IsEmpty(queue.Visible);
        }

        [Test]
        public void Notifications_NeverExceedTheCapacity_AndMergeByKey()
        {
            var queue = new NotificationQueue(3);
            for (var i = 0; i < 20; i++)
                queue.Push($"KILL {i}", NotificationKind.Kill, 10, 1f);
            queue.Push("COMBO x1.3", NotificationKind.Combo, 20, 1f, "combo");
            queue.Push("COMBO x1.4", NotificationKind.Combo, 20, 1f, "combo");

            Assert.LessOrEqual(queue.Visible.Count, 3);
            Assert.AreEqual(1, queue.Visible.Count(n => n.Key == "combo"));
            Assert.AreEqual("COMBO x1.4", queue.Visible.Single(n => n.Key == "combo").Title);
            for (var i = 0; i < 20; i++)
                queue.Tick(1.1f);
            Assert.IsEmpty(queue.Visible);
        }

        [Test]
        public void Notifications_HonourTheirDuration_AndCanBeCleared()
        {
            var queue = new NotificationQueue(1);
            queue.Push("PICKUP", NotificationKind.Pickup, 10, 3f);
            queue.Tick(2.9f);
            Assert.AreEqual(1, queue.Visible.Count);
            queue.Clear();
            Assert.IsEmpty(queue.Visible);
        }
    }
}
