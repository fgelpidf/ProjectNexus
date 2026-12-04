using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using ProjectNexus.Combat;
using ProjectNexus.Core;
using ProjectNexus.Enemies;
using ProjectNexus.Save;
using ProjectNexus.Waves;
using UnityEngine;

namespace ProjectNexus.Tests.EditMode
{
    public sealed class RunRulesTests
    {
        [Test]
        public void StateMachine_PauseReturnsToThePreviousState()
        {
            var machine = new RunStateMachine();
            Assert.IsTrue(machine.TryTransition(GameState.Ready));
            Assert.IsTrue(machine.TryTransition(GameState.WaveActive));
            Assert.IsTrue(machine.TogglePause());
            Assert.AreEqual(GameState.WaveActive, machine.Underlying);
            Assert.IsFalse(machine.TryTransition(GameState.Intermission));
            Assert.IsTrue(machine.TogglePause());
            Assert.AreEqual(GameState.WaveActive, machine.Current);
        }

        [Test]
        public void StateMachine_EndStatesAreFinal()
        {
            var machine = new RunStateMachine();
            machine.TryTransition(GameState.Ready);
            machine.TryTransition(GameState.WaveActive);
            machine.TryTransition(GameState.GameOver);
            Assert.IsFalse(machine.TryTransition(GameState.WaveActive));
            Assert.IsFalse(machine.TogglePause());
            Assert.IsTrue(machine.IsOver);
        }

        [Test]
        public void Score_ComboGrowsCapsAndDecays()
        {
            var score = new ScoreTracker();
            Assert.AreEqual(100, score.RegisterKill(100, false));
            Assert.AreEqual(110, score.RegisterKill(100, false));
            for (var i = 0; i < 30; i++)
                score.RegisterKill(100, false);
            Assert.AreEqual(ScoreTracker.MaxMultiplier, score.Multiplier);
            score.Tick(ScoreTracker.ComboWindowSeconds + 0.1f);
            Assert.AreEqual(1f, score.Multiplier);
            Assert.AreEqual(125, score.RegisterKill(100, true));
        }

        [Test]
        public void Score_WaveClearSpeedBonus_AndAccuracy()
        {
            var score = new ScoreTracker();
            Assert.AreEqual(150, score.RegisterWaveClear(100, 30f, 60f));
            Assert.AreEqual(100, score.RegisterWaveClear(100, 90f, 60f));
            score.RegisterShot(true);
            score.RegisterShot(false);
            Assert.AreEqual(0.5f, score.Accuracy);
        }

        [Test]
        public void WaveProgress_RespectsCap_AndClearsOnlyWhenNothingRemains()
        {
            var wave = new WaveProgress<string>(new[] { "a", "b", "c" }, 2, 1f);
            Assert.IsTrue(wave.TryTakeSpawn(0f, out _));
            Assert.IsFalse(wave.TryTakeSpawn(0.5f, out _), "Pacing interval");
            Assert.IsTrue(wave.TryTakeSpawn(0.6f, out _));
            Assert.IsFalse(wave.TryTakeSpawn(5f, out _), "Alive cap");
            wave.NotifyDeath();
            wave.NotifyDeath();
            Assert.IsFalse(wave.IsCleared, "A spawn is still pending");
            Assert.IsTrue(wave.TryTakeSpawn(5f, out var last));
            Assert.AreEqual("c", last);
            wave.ReturnSpawn(last);
            Assert.AreEqual(1, wave.Pending);
            wave.TryTakeSpawn(5f, out _);
            wave.AddReinforcements("r", 2);
            wave.NotifyDeath();
            Assert.IsFalse(wave.IsCleared);
            Assert.AreEqual(2, wave.Remaining);
        }

        [Test]
        public void WaveComposer_KeepsEveryEnemy_AndSpreadsTypes()
        {
            var order = WaveComposer.Interleave(new List<(char, int)> { ('r', 6), ('g', 2) });
            Assert.AreEqual(8, order.Count);
            Assert.AreEqual(2, order.FindAll(c => c == 'g').Count);
            Assert.Greater(order.IndexOf('g'), 0);
            Assert.Less(order.IndexOf('g'), 4);
        }

        [Test]
        public void SpawnSelector_NeverSpawnsClose_AndPrefersHiddenGates()
        {
            var candidates = new List<SpawnCandidate>
            {
                new SpawnCandidate(new Vector3(0f, 0f, 3f), false),
                new SpawnCandidate(new Vector3(0f, 0f, 30f), true),
                new SpawnCandidate(new Vector3(0f, 0f, -30f), false),
            };
            for (var roll = 0f; roll <= 1f; roll += 0.25f)
                Assert.AreEqual(2, SpawnSelector.Choose(candidates, Vector3.zero, Vector3.forward, 14f, -1, roll));
            Assert.AreEqual(-1, SpawnSelector.Choose(candidates, Vector3.zero, Vector3.forward, 100f, -1, 0f));
        }

        [Test]
        public void EnemyDecision_RangedKeepsDistance_AndMeleeCloses()
        {
            Assert.AreEqual(EnemyIntent.Retreat, EnemyDecision.Decide(4f, true, true, 26f, 9f, 19f));
            Assert.AreEqual(EnemyIntent.StartAttack, EnemyDecision.Decide(14f, true, true, 26f, 9f, 19f));
            Assert.AreEqual(EnemyIntent.Hold, EnemyDecision.Decide(14f, true, false, 26f, 9f, 19f));
            Assert.AreEqual(EnemyIntent.Approach, EnemyDecision.Decide(14f, false, true, 26f, 9f, 19f));
            Assert.AreEqual(EnemyIntent.Approach, EnemyDecision.Decide(10f, true, true, 2f, 0f, 0f));
            Assert.AreEqual(EnemyIntent.StartAttack, EnemyDecision.Decide(1.8f, true, true, 2f, 0f, 0f));
        }

        [Test]
        public void BossPhases_TriggerOnce_AndCannotBeSkipped()
        {
            var phases = new BossPhases(0.66f, 0.33f);
            Assert.AreEqual(0.66f, phases.NextFloor);
            Assert.IsFalse(phases.TryAdvance(0.8f));
            Assert.IsTrue(phases.TryAdvance(0.66f));
            Assert.IsFalse(phases.TryAdvance(0.66f));
            Assert.IsTrue(phases.TryAdvance(0.33f));
            Assert.AreEqual(3, phases.Phase);
            Assert.AreEqual(0f, phases.NextFloor);
        }

        [Test]
        public void Upgrades_RespectStackCaps()
        {
            var modifiers = new RunModifiers();
            var health = new Health(100f);
            var state = new UpgradeState(modifiers, health);
            var upgrade = ScriptableObject.CreateInstance<UpgradeDefinition>();
            upgrade.kind = UpgradeKind.MaxHealth;
            upgrade.amount = 20f;
            upgrade.maxStacks = 2;

            Assert.IsTrue(state.Take(upgrade));
            Assert.IsTrue(state.Take(upgrade));
            Assert.IsFalse(state.Take(upgrade));
            Assert.AreEqual(140f, health.Max);
            Assert.IsEmpty(state.Offer(new[] { upgrade }, 3, new System.Random(1)));
        }

        [Test]
        public void Settings_AreSanitized()
        {
            var settings = new GameSettings { fieldOfView = 500f, mouseSensitivity = float.NaN, masterVolume = -2f, qualityLevel = 99, resolutionWidth = 10 };
            settings.Sanitize();
            Assert.AreEqual(GameSettings.MaxFov, settings.fieldOfView);
            Assert.AreEqual(0.1f, settings.mouseSensitivity);
            Assert.AreEqual(0f, settings.masterVolume);
            Assert.AreEqual(3, settings.qualityLevel);
            Assert.AreEqual(0, settings.resolutionWidth);
        }

        [Test]
        public void Profile_PersistsSettingsAndBestScore_AndSurvivesCorruption()
        {
            var path = Path.Combine(Application.temporaryCachePath, "nexus-editmode-profile.json");
            ProfileStore.OverridePath(path);
            try
            {
                if (File.Exists(path))
                    File.Delete(path);

                ProfileStore.SaveSettings(new GameSettings { fieldOfView = 100f, invertY = true });
                Assert.IsTrue(ProfileStore.SubmitRun(500, 4, false));
                Assert.IsFalse(ProfileStore.SubmitRun(100, 7, false));
                var loaded = ProfileStore.Load();
                Assert.AreEqual(100f, loaded.settings.fieldOfView);
                Assert.IsTrue(loaded.settings.invertY);
                Assert.AreEqual(500, loaded.bestScore);
                Assert.AreEqual(7, loaded.bestWave);

                File.WriteAllText(path, "{ not json");
                UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Profile could not be read"));
                Assert.AreEqual(0, ProfileStore.Load().bestScore);
            }
            finally
            {
                ProfileStore.OverridePath(null);
                File.Delete(path);
            }
        }
    }
}
