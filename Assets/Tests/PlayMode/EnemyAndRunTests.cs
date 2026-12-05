using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectNexus.Combat;
using ProjectNexus.Core;
using ProjectNexus.Enemies;
using ProjectNexus.Save;
using ProjectNexus.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNexus.Tests.PlayMode
{
    public sealed class EnemyAiTests : ArenaTestBase
    {
        private static readonly Vector3 PlayerSpot = new Vector3(-8f, 0.05f, -24f);

        private IEnumerator Stage()
        {
            IsolateFromWaves();
            Player.Teleport(PlayerSpot);
            Player.SetLook(0f, 0f);
            yield return Seconds(0.2f);
        }

        [UnityTest]
        public IEnumerator Rusher_Chases_Telegraphs_ThenDamages()
        {
            yield return Stage();
            var rusher = Run.Factory.Spawn(Enemy(EnemyRole.Rusher), new Vector3(-8f, 0f, -10f), Quaternion.Euler(0f, 180f, 0f));
            var health = Run.PlayerHealth.Health;
            yield return Until(() => rusher.State == EnemyState.Windup, 8f, "rusher telegraph");
            Assert.AreEqual(health.Max, health.Current, "No damage before the telegraph ends");
            yield return Until(() => health.Current < health.Max, 3f, "rusher damage");
        }

        [UnityTest]
        public IEnumerator Rusher_WalksOnScreen_WhileItChases()
        {
            yield return Stage();
            var rusher = Run.Factory.Spawn(Enemy(EnemyRole.Rusher), new Vector3(-8f, 0f, -10f), Quaternion.Euler(0f, 180f, 0f));
            var animator = rusher.GetComponentInChildren<Animator>();
            if (animator == null)
                Assert.Ignore("Third-party packs are not on disk: primitive enemies have no animator.");

            yield return Until(() => animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"), 4f, "walk animation");
        }

        [UnityTest]
        public IEnumerator Rusher_CanBeDodgedDuringTheTelegraph()
        {
            yield return Stage();
            var rusher = Run.Factory.Spawn(Enemy(EnemyRole.Rusher), new Vector3(-8f, 0f, -20f), Quaternion.Euler(0f, 180f, 0f));
            var strikes = 0;
            rusher.Struck += _ => strikes++;
            yield return Until(() => rusher.State == EnemyState.Windup, 6f, "rusher telegraph");
            Player.Teleport(new Vector3(8f, 0.05f, -26f));
            yield return Until(() => strikes > 0, 2f, "strike");
            Assert.AreEqual(Run.PlayerHealth.Health.Max, Run.PlayerHealth.Health.Current);
        }

        [UnityTest]
        public IEnumerator Gunner_KeepsDistance_AndHitsWithProjectiles()
        {
            yield return Stage();
            var gunner = Run.Factory.Spawn(Enemy(EnemyRole.Gunner), new Vector3(-8f, 0f, -10f), Quaternion.Euler(0f, 180f, 0f));
            yield return Until(() => Run.PlayerHealth.Health.Current < Run.PlayerHealth.Health.Max, 10f, "gunner hit");
            yield return Seconds(3f);
            Assert.Greater(Vector3.Distance(gunner.transform.position, Player.transform.position), 6f);
        }

        [UnityTest]
        public IEnumerator Heavy_SlamIsTelegraphed_AndLeavesAVulnerabilityWindow()
        {
            yield return Stage();
            var heavy = Run.Factory.Spawn(Enemy(EnemyRole.Heavy), new Vector3(-8f, 0f, -19f), Quaternion.Euler(0f, 180f, 0f));
            yield return Until(() => heavy.State == EnemyState.Windup, 6f, "heavy telegraph");
            var started = Time.time;
            yield return Until(() => Run.PlayerHealth.Health.Current < Run.PlayerHealth.Health.Max, 3f, "slam");
            Assert.GreaterOrEqual(Time.time - started, heavy.Definition.windupSeconds - 0.1f);
            Assert.AreEqual(EnemyState.Recover, heavy.State);
            Assert.Greater(heavy.Health.DamageMultiplier, 1f);
        }

        [UnityTest]
        public IEnumerator Warden_RaisesShieldAtThreshold_AndDropsItWhenNodesDie()
        {
            yield return Stage();
            Run.PlayerHealth.Invulnerable = true;
            var warden = Run.Factory.Spawn(Enemy(EnemyRole.Warden), new Vector3(-8f, 0f, -6f), Quaternion.Euler(0f, 180f, 0f));
            var controller = warden.GetComponent<WardenController>();
            var supports = 0;
            controller.ReinforcementsRequested += n => supports += n;
            controller.BeginEncounter();
            yield return Until(() => warden.State == EnemyState.Chase, 4f, "warden active");

            var lethal = new DamageInfo(99999f, null, DamageType.Ballistic, Vector3.zero);
            warden.Health.ApplyDamage(lethal);
            Assert.IsTrue(warden.Health.IsAlive, "A burst stops at the phase threshold");
            yield return Until(() => controller.Shielded, 1f, "shield");
            Assert.AreEqual(0f, warden.Health.ApplyDamage(lethal));
            Assert.Greater(supports, 0);

            foreach (var node in controller.Nodes.ToArray())
                node.ApplyDamage(lethal);
            Assert.IsFalse(controller.Shielded);
            warden.Health.ApplyDamage(lethal);
            yield return Until(() => controller.Shielded, 1f, "second shield");
            foreach (var node in controller.Nodes.ToArray())
                node.ApplyDamage(lethal);
            warden.Health.ApplyDamage(lethal);
            Assert.AreEqual(EnemyState.Dead, warden.State);
        }

        [UnityTest]
        public IEnumerator LethalProjectile_EndsTheRun_WithoutErrors()
        {
            Run.SkipCountdown();
            yield return Until(() => Run.Factory.Active.Count > 0, 6f, "first enemy");
            var shots = Find<ProjectileSystem>();
            var chest = Player.transform.position + Vector3.up;
            var ahead = Player.transform.forward;
            // A second shot still in flight, which the end of the run clears in the middle of the same update.
            shots.Fire(chest + Vector3.up * 2f, Vector3.up, 1f, 1f, null, Color.red);
            shots.Fire(chest + ahead * 1.5f, -ahead, 20f, 1000f, null, Color.red);

            yield return Until(() => Run.State == GameState.GameOver, 2f, "death by projectile");
            yield return null;

            Assert.AreEqual(0, shots.ActiveCount);
        }

        [UnityTest]
        public IEnumerator PlayerDeath_EndsInGameOver_AndRestartResetsEverything()
        {
            Run.SkipCountdown();
            yield return Until(() => Run.Factory.Active.Count > 0, 6f, "first enemy");
            Run.PlayerHealth.ApplyDamage(new DamageInfo(1000f, null, DamageType.Melee, Vector3.zero));
            yield return null;
            Assert.AreEqual(GameState.GameOver, Run.State);
            Assert.IsFalse(Player.ControlsEnabled);
            yield return Until(() => Screens.ResultsVisible, 3f, "results");
            Assert.AreEqual("GAME OVER", Screens.ResultsTitle);

            var old = Run;
            Screens.RestartButton.onClick.Invoke();
            yield return null;
            yield return null;
            Bind();
            Assert.AreNotSame(old, Run);
            Assert.AreEqual(GameState.Ready, Run.State);
            Assert.AreEqual(0, Run.Score.Score);
            Assert.AreEqual(0, Run.Waves.WaveNumber);
            Assert.AreEqual(0, Run.Factory.Active.Count);
            Assert.AreEqual(Run.PlayerHealth.Health.Max, Run.PlayerHealth.Health.Current);
        }
    }

    public sealed class RunFlowTests : ArenaTestBase
    {
        private static readonly DamageInfo Lethal = new DamageInfo(99999f, null, DamageType.Ballistic, Vector3.zero);

        /// <summary>Plays the whole run by killing whatever the director spawns, checking the invariants every frame.</summary>
        private IEnumerator PlayUntil(System.Func<bool> done, float timeout)
        {
            Run.PlayerHealth.Invulnerable = true;
            yield return Until(() =>
            {
                if (done())
                    return true;

                if (Run.Waves.IsRunning)
                {
                    var wave = Run.Waves.Waves.waves[Run.Waves.WaveNumber - 1];
                    Assert.LessOrEqual(Run.Factory.Active.Count, wave.maxAlive, "Alive cap");
                }

                foreach (var enemy in Run.Factory.Active.ToArray())
                {
                    if (enemy.State == EnemyState.Spawning)
                    {
                        Assert.Greater(Vector3.Distance(enemy.transform.position, Player.transform.position), 5f);
                        continue;
                    }

                    if (enemy.TryGetComponent(out WardenController warden) && warden.Shielded)
                    {
                        foreach (var node in warden.Nodes.ToArray())
                            node.ApplyDamage(Lethal);
                    }

                    enemy.Health.ApplyDamage(Lethal);
                }

                if (Run.AwaitingUpgrade)
                    Run.ChooseUpgrade(0);
                else
                    Run.SkipCountdown();
                return false;
            }, timeout, "run progress");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator FullRun_TenWaves_EndsInVictory_AndSavesTheBestScore()
        {
            var started = new System.Collections.Generic.List<int>();
            Run.Waves.WaveStarted += started.Add;
            var bossSeen = false;
            Run.Waves.BossAppeared += _ => bossSeen = true;

            yield return PlayUntil(() => Run.State == GameState.Victory, 900f);

            CollectionAssert.AreEqual(Enumerable.Range(1, 10), started, "Every wave starts exactly once, in order");
            Assert.IsTrue(bossSeen);
            var expected = Run.Waves.Waves.waves.Sum(w => w.TotalEnemies);
            Assert.GreaterOrEqual(Run.Score.Kills, expected);
            Assert.AreEqual(0, Run.Factory.Active.Count);
            Assert.AreEqual(Run.Score.Score, ProfileStore.Load().bestScore);
            Assert.IsTrue(ProfileStore.Load().bestRunWasVictory);
            yield return Until(() => Screens.ResultsVisible, 3f, "results");
            Assert.AreEqual("VICTORY", Screens.ResultsTitle);
        }

        [UnityTest]
        public IEnumerator Intermission_OffersUpgrades_AndWaitsForTheChoice()
        {
            yield return PlayUntil(() => Run.State == GameState.Intermission, 90f);
            yield return null;
            Assert.IsTrue(Screens.IntermissionVisible);
            Assert.IsFalse(Player.ControlsEnabled);
            Assert.AreEqual(3, Run.Offer.Count);
            yield return Seconds(20f);
            Assert.AreEqual(GameState.Intermission, Run.State, "The next wave waits for the choice");
            Screens.Choices[1].onClick.Invoke();
            yield return null;
            Assert.IsFalse(Screens.IntermissionVisible);
            Assert.IsTrue(Player.ControlsEnabled);
            yield return Until(() => Run.State == GameState.WaveActive, 15f, "wave 2");
            Assert.AreEqual(2, Run.Waves.WaveNumber);
        }

        [UnityTest]
        public IEnumerator Pause_FreezesTimersAndEnemies_AndEscapeResumes()
        {
            Run.PlayerHealth.Invulnerable = true;
            Run.SkipCountdown();
            yield return Until(() => Run.Factory.Active.Count > 0, 6f, "enemy");
            yield return Seconds(1f);
            Input.PressPause();
            yield return null;
            yield return null;
            Assert.AreEqual(GameState.Paused, Run.State);
            Assert.IsTrue(Screens.PauseVisible);
            Assert.IsFalse(Player.ControlsEnabled);

            var enemy = Run.Factory.Active[0];
            var position = enemy.transform.position;
            var time = Run.Score.ElapsedSeconds;
            var count = Run.Factory.Active.Count;
            for (var i = 0; i < 100; i++)
                yield return null;
            Assert.AreEqual(position, enemy.transform.position);
            Assert.AreEqual(time, Run.Score.ElapsedSeconds);
            Assert.AreEqual(count, Run.Factory.Active.Count);

            Input.PressPause();
            yield return null;
            yield return null;
            Assert.AreEqual(GameState.WaveActive, Run.State);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Options_ApplyLive_AndPersistAcrossScenes()
        {
            Run.TogglePause();
            yield return null;
            var options = Screens.Options;
            options.Open();
            yield return null;
            var slider = options.GetComponentsInChildren<UnityEngine.UI.Slider>()
                .First(s => Mathf.Approximately(s.maxValue, GameSettings.MaxFov));
            slider.value = 105f;
            Assert.AreEqual(105f, Run.Settings.fieldOfView);
            options.Close();
            Assert.AreEqual(105f, ProfileStore.Load().settings.fieldOfView);

            yield return Load();
            Assert.AreEqual(105f, Run.Settings.fieldOfView);
        }

        [UnityTest]
        public IEnumerator Hud_ReflectsRunState()
        {
            var hud = Find<HudPresenter>();
            yield return null;
            StringAssert.Contains("100", hud.HealthText);
            StringAssert.Contains("30", hud.AmmoText);
            Run.SkipCountdown();
            yield return Seconds(0.2f);
            StringAssert.Contains("WAVE 1 / 10", hud.WaveText);
        }

        [UnityTest]
        public IEnumerator MainMenu_NewRunLoadsTheArena_AndPauseMenuReturns()
        {
            Run.ReturnToMenu();
            yield return null;
            yield return null;
            var menu = Find<MainMenuController>();
            Assert.IsNotNull(menu);
            menu.NewRunButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual(SceneNames.Arena, SceneManager.GetActiveScene().name);
        }
    }
}
