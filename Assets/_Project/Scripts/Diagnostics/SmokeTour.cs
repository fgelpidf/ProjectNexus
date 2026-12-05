using System.Collections;
using System.Linq;
using ProjectNexus.Combat;
using ProjectNexus.Core;
using ProjectNexus.Enemies;
using ProjectNexus.Save;
using ProjectNexus.UI;
using UnityEngine;

namespace ProjectNexus.Diagnostics
{
    /// <summary>
    /// A staged walk through every interface state. Enemies are removed with direct damage, so it photographs the
    /// screens quickly and proves nothing about balance.
    /// </summary>
    public sealed partial class SmokeRunner
    {
        private const float TourStep = 0.15f;
        private const float TourLimit = 240f;

        private IEnumerator Tour(MainMenuController menu)
        {
            menu.NewRunButton.onClick.Invoke();
            yield return WaitForScene(SceneNames.Arena);
            yield return Realtime(1.2f);
            var run = FindAnyObjectByType<RunController>();
            var screens = FindAnyObjectByType<RunScreens>();
            var hud = FindAnyObjectByType<HudPresenter>();
            if (run == null || screens == null || hud == null)
            {
                Finish("FAIL: arena did not load");
                yield break;
            }

            Note($"window: {Screen.width}x{Screen.height}, interface size {ProfileStore.Load().settings.uiScale:0.00}");
            run.PlayerHealth.Invulnerable = true;
            yield return Shot("03_arena_start");

            run.SkipCountdown();
            var deadline = Time.realtimeSinceStartup + 20f;
            while (run.Factory.Active.Count(e => e.State != EnemyState.Spawning) < 3 && Time.realtimeSinceStartup < deadline)
                yield return null;

            var target = run.Factory.Active.FirstOrDefault();
            if (target != null)
                Face(run, target.transform.position + Vector3.up);
            run.PlayerHealth.Invulnerable = false;
            var attacker = run.Player.transform.position + run.Player.transform.right * 5f;
            run.PlayerHealth.ApplyDamage(new DamageInfo(72f, null, DamageType.Ballistic, attacker));
            run.PlayerHealth.Invulnerable = true;
            yield return Realtime(0.15f);
            yield return Shot("04_hud_damage");

            if (target != null)
                Kill(target);
            yield return Realtime(0.4f);
            yield return Shot("05_hud_notifications");

            run.TogglePause();
            yield return Realtime(0.8f);
            yield return Shot("06_pause");
            screens.OptionsButton.onClick.Invoke();
            yield return Realtime(0.6f);
            yield return Shot("06_pause_settings");
            screens.Options.Close();
            run.TogglePause();

            yield return ClearUntil(run, () => run.AwaitingUpgrade);
            yield return Realtime(0.8f);
            yield return Shot("07_intermission");
            run.ChooseUpgrade(0);
            yield return Realtime(0.6f);
            yield return Shot("08_hud_countdown");

            yield return ClearUntil(run, () => run.Waves.Warden != null &&
                                               run.Waves.Warden.GetComponent<EnemyBrain>().State != EnemyState.Spawning);
            var warden = run.Waves.Warden;
            if (warden == null)
            {
                Finish("FAIL: the tour never reached the Warden");
                yield break;
            }

            Face(run, warden.transform.position + Vector3.up * 2f);
            yield return Realtime(1f);
            yield return Shot("09_boss");
            warden.GetComponent<EnemyHealth>().ApplyDamage(new DamageInfo(1e6f, null, DamageType.Ballistic, warden.transform.position));
            deadline = Time.realtimeSinceStartup + 5f;
            while (!warden.Shielded && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return Realtime(0.8f);
            yield return Shot("10_boss_shield");

            yield return ClearUntil(run, () => run.State == GameState.Victory);
            yield return Realtime(2f);
            yield return Shot("11_victory");
            Note($"victory screen: {screens.ResultsVisible} {screens.ResultsTitle}");
            var victory = screens.ResultsVisible && screens.ResultsTitle == "VICTORY";

            run.Restart();
            yield return Realtime(1.5f);
            run = FindAnyObjectByType<RunController>();
            screens = FindAnyObjectByType<RunScreens>();
            run.SkipCountdown();
            yield return Realtime(1.5f);
            run.PlayerHealth.ApplyDamage(new DamageInfo(1e6f, null, DamageType.Ballistic, run.Player.transform.position));
            yield return Realtime(2f);
            yield return Shot("12_game_over");
            Note($"defeat screen: {screens.ResultsVisible} {screens.ResultsTitle}");
            var defeat = screens.ResultsVisible && screens.ResultsTitle == "GAME OVER";

            run.ReturnToMenu();
            yield return WaitForScene(SceneNames.MainMenu);
            yield return Realtime(0.8f);
            yield return Shot("13_menu_record");
            Finish(victory && defeat && _errors.Count == 0 ? "PASS" : "FAIL");
        }

        /// <summary>Removes whatever stands and skips waiting until <paramref name="done"/> holds.</summary>
        private IEnumerator ClearUntil(RunController run, System.Func<bool> done)
        {
            var deadline = Time.realtimeSinceStartup + TourLimit;
            Time.captureDeltaTime = TourStep;
            while (!done() && Time.realtimeSinceStartup < deadline)
            {
                if (run.AwaitingUpgrade)
                    run.ChooseUpgrade(0);
                else if (run.State == GameState.Intermission || run.State == GameState.Ready)
                    run.SkipCountdown();

                var warden = run.Waves.Warden;
                if (warden != null && warden.Shielded)
                {
                    foreach (var node in warden.Nodes.ToArray())
                    {
                        if (node.IsAlive)
                            node.ApplyDamage(new DamageInfo(1e6f, null, DamageType.Ballistic, node.transform.position));
                    }
                }

                foreach (var enemy in run.Factory.Active.ToArray())
                {
                    if (enemy.State != EnemyState.Spawning)
                        Kill(enemy);
                    // One at a time near the goal keeps the state under test on screen.
                    if (done())
                        break;
                }

                yield return null;
            }

            Time.captureDeltaTime = 0f;
        }

        private static void Kill(EnemyBrain enemy) =>
            enemy.Health.ApplyDamage(new DamageInfo(1e6f, null, DamageType.Ballistic, enemy.transform.position));

        private static void Face(RunController run, Vector3 point)
        {
            var direction = point - run.Player.Camera.transform.position;
            var yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            var pitch = -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
            run.Player.SetLook(yaw, pitch);
        }
    }
}
