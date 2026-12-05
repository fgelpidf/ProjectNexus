using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ProjectNexus.Core;
using ProjectNexus.Save;
using ProjectNexus.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectNexus.Diagnostics
{
    /// <summary>
    /// Automated smoke run of a built player. It only exists when the process is started with
    /// <c>-nexusSmoke &lt;output folder&gt;</c>; add <c>-nexusGod</c> for an invulnerable run to victory or
    /// <c>-nexusIdle</c> for a run that never fights and therefore ends in defeat. <c>-nexusTour</c> stages every
    /// screen of the interface for screenshots, at the size given on the command line and <c>-nexusUiScale</c>.
    /// It uses its own profile file, so the player's settings and best score are never touched.
    /// </summary>
    public sealed partial class SmokeRunner : MonoBehaviour
    {
        private const float SimulatedStep = 1f / 30f;
        private const float SimulatedTimeLimit = 1500f;
        private const float StallInterval = 90f;

        private readonly StringBuilder _report = new StringBuilder();
        private readonly List<string> _errors = new List<string>();
        private string _output;
        private bool _god;
        private bool _idle;
        private bool _tour;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, "-nexusSmoke");
            if (index < 0 || index + 1 >= args.Length)
                return;

            var runner = new GameObject("SmokeRunner").AddComponent<SmokeRunner>();
            runner._output = Path.GetFullPath(args[index + 1]);
            runner._god = Array.IndexOf(args, "-nexusGod") >= 0;
            runner._idle = Array.IndexOf(args, "-nexusIdle") >= 0;
            runner._tour = Array.IndexOf(args, "-nexusTour") >= 0;
            Directory.CreateDirectory(runner._output);
            var profile = Path.Combine(runner._output, "smoke-profile.json");
            if (File.Exists(profile))
                File.Delete(profile);
            ProfileStore.OverridePath(profile);
            var settings = new GameSettings();
            var changed = false;
            if (Number(args, "-nexusQuality", out var level))
            {
                settings.qualityLevel = (int)level;
                changed = true;
            }

            // The tour keeps the window at the requested size even after the settings screen applies the display.
            if (runner._tour && Number(args, "-screen-width", out var width) && Number(args, "-screen-height", out var height))
            {
                settings.fullscreen = false;
                settings.resolutionWidth = (int)width;
                settings.resolutionHeight = (int)height;
                changed = true;
            }

            if (Number(args, "-nexusUiScale", out var scale))
            {
                settings.uiScale = scale;
                changed = true;
            }

            if (changed)
                ProfileStore.SaveSettings(settings);
            DontDestroyOnLoad(runner.gameObject);
        }

        private static bool Number(string[] args, string name, out float value)
        {
            var index = Array.IndexOf(args, name);
            value = 0f;
            return index >= 0 && index + 1 < args.Length &&
                   float.TryParse(args[index + 1], System.Globalization.NumberStyles.Float,
                       System.Globalization.CultureInfo.InvariantCulture, out value);
        }

        private void OnEnable() => Application.logMessageReceived += OnLog;

        private void OnDisable() => Application.logMessageReceived -= OnLog;

        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                _errors.Add(message);
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            Note($"mode: {(_tour ? "tour" : _idle ? "idle" : _god ? "god" : "normal")}");
            Note($"machine: {SystemInfo.processorType} | {SystemInfo.graphicsDeviceName} | {SystemInfo.systemMemorySize} MB");
            Note($"resolution: {Screen.width}x{Screen.height} quality: {QualitySettings.names[QualitySettings.GetQualityLevel()]}");

            yield return WaitForScene(SceneNames.MainMenu);
            yield return Realtime(1.5f);
            var menu = FindAnyObjectByType<MainMenuController>();
            if (menu == null)
            {
                Finish("FAIL: main menu not found");
                yield break;
            }

            yield return Shot("01_main_menu");
            yield return Menus(menu);
            if (_tour)
            {
                yield return Tour(menu);
                yield break;
            }

            menu.NewRunButton.onClick.Invoke();
            yield return WaitForScene(SceneNames.Arena);
            yield return Realtime(1f);

            var run = FindAnyObjectByType<RunController>();
            var screens = FindAnyObjectByType<RunScreens>();
            if (run == null || screens == null)
            {
                Finish("FAIL: arena did not load");
                yield break;
            }

            yield return Shot("03_arena_start");
            var pilot = new SmokeAutopilot(run);
            if (!_idle)
                run.Player.Input = pilot;
            run.PlayerHealth.Invulnerable = _god;
            var damageTaken = 0f;
            run.PlayerHealth.Damaged += (_, amount) => damageTaken += amount;

            QualitySettings.vSyncCount = 0;
            Time.captureDeltaTime = SimulatedStep;
            var simulated = 0f;
            var wave = 0;
            var stallCheck = StallInterval;
            var combatShot = 0;
            var intermissionShot = false;
            var pauseShot = false;
            var damageShot = false;
            var bossShot = false;
            var shieldShot = false;
            var measured = false;

            while (run.State != GameState.Victory && run.State != GameState.GameOver && simulated < SimulatedTimeLimit)
            {
                if (!_idle)
                    pilot.Think();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                yield return null;
                simulated += SimulatedStep;

                if (run.Waves.WaveNumber != wave)
                {
                    wave = run.Waves.WaveNumber;
                    stallCheck = simulated + StallInterval;
                    Note($"wave {wave} started at {simulated:0}s sim, health {run.PlayerHealth.Health.Current:0}, score {run.Score.Score}");
                }

                if (run.State == GameState.WaveActive)
                {
                    if (!_idle && simulated >= stallCheck)
                    {
                        stallCheck = simulated + StallInterval;
                        NoteStall(run, simulated);
                    }

                    if (!_god && !_idle && !damageShot && run.PlayerHealth.Health.Fraction < 0.95f)
                    {
                        damageShot = true;
                        yield return Shot("04_damage");
                    }

                    var wanted = wave == 1 ? 1 : wave == 4 ? 2 : wave == 7 ? 3 : 0;
                    if (wanted > combatShot && run.Factory.Active.Count >= 3)
                    {
                        combatShot = wanted;
                        yield return Shot($"04_combat_wave{wave}");
                        if (!pauseShot)
                        {
                            pauseShot = true;
                            run.TogglePause();
                            yield return Shot("05_pause");
                            run.TogglePause();
                        }
                    }

                    if (wave == 9 && !measured && run.Factory.Active.Count >= 8)
                    {
                        measured = true;
                        yield return Measure(pilot, run);
                    }

                    var boss = run.Waves.Warden;
                    if (boss != null && !bossShot && boss.GetComponent<Enemies.EnemyBrain>().State != Enemies.EnemyState.Spawning)
                    {
                        bossShot = true;
                        yield return Realtime(0.2f);
                        yield return Shot("07_boss");
                    }

                    if (boss != null && boss.Shielded && !shieldShot)
                    {
                        shieldShot = true;
                        yield return Shot("08_boss_shield");
                    }
                }

                if (run.AwaitingUpgrade)
                {
                    if (!intermissionShot)
                    {
                        intermissionShot = true;
                        yield return Shot("06_intermission");
                    }

                    run.ChooseUpgrade(0);
                }
                else if (run.State == GameState.Intermission && run.Countdown < 6f)
                {
                    run.SkipCountdown();
                }
            }

            Time.captureDeltaTime = 0f;
            yield return Realtime(1.8f);
            yield return Shot("09_results");
            Note($"final state: {run.State}, wave {run.Waves.WaveNumber}, score {run.Score.Score}, kills {run.Score.Kills}");
            Note($"accuracy {run.Score.Accuracy * 100f:0}%, simulated {simulated:0}s, damage taken {damageTaken:0}");
            Note($"saved best score: {ProfileStore.Load().bestScore}");
            Note($"results screen visible: {screens.ResultsVisible}");

            // Restart must produce a clean run inside the same process.
            run.Restart();
            yield return Realtime(1.5f);
            var again = FindAnyObjectByType<RunController>();
            var clean = again != null && again.Score.Score == 0 && again.Waves.WaveNumber <= 1 && again.Factory.Active.Count == 0;
            Note($"restart produced a clean run: {clean}");
            again.ReturnToMenu();
            yield return WaitForScene(SceneNames.MainMenu);
            yield return Realtime(0.5f);
            yield return Shot("10_menu_after_run");

            var expected = _idle ? GameState.GameOver : GameState.Victory;
            var ok = clean && _errors.Count == 0 && (!_idle && !_god || run.State == expected);
            Finish(ok ? "PASS" : "FAIL");
        }

        private IEnumerator Menus(MainMenuController menu)
        {
            menu.CreditsButton.onClick.Invoke();
            yield return Realtime(0.6f);
            yield return Shot("02_credits");
            menu.CreditsBackButton.onClick.Invoke();
            menu.OptionsButton.onClick.Invoke();
            yield return Settings(menu.Options, "02_settings");
            menu.Options.Close();
            yield return Realtime(0.6f);
        }

        private IEnumerator Settings(OptionsPanel options, string prefix)
        {
            var names = new[] { "controls", "video", "audio", "interface" };
            for (var i = 0; i < options.TabCount; i++)
            {
                options.ShowTab(i);
                yield return Realtime(0.5f);
                yield return Shot($"{prefix}_{names[i]}");
            }
        }

        /// <summary>Records who is still standing when a wave drags on, so a stuck run can be diagnosed.</summary>
        private void NoteStall(RunController run, float simulated)
        {
            var player = run.Player.transform.position;
            var eye = run.Player.Camera.transform.position;
            var weapon = run.Weapons.Current;
            Note($"long wave at {simulated:0}s: {run.Factory.Active.Count} active, player {player:F1}, weapon {run.Weapons.CurrentIndex} ammo {weapon.Ammo.Magazine}/{weapon.Ammo.Reserve}, kills {run.Score.Kills}");
            foreach (var enemy in run.Factory.Active)
            {
                var weak = enemy.transform.position + Vector3.up;
                foreach (var hitbox in enemy.GetComponentsInChildren<Combat.Hitbox>())
                {
                    if (!hitbox.WeakPoint)
                        continue;
                    weak = hitbox.transform.position;
                    break;
                }

                var blocked = Physics.Linecast(eye, weak, GameLayers.EnvironmentMask, QueryTriggerInteraction.Ignore);
                Note($"  {enemy.Definition.role} {enemy.State} at {enemy.transform.position:F1}, health {enemy.Health.Health.Current:0}/{enemy.Health.Health.Max:0}, shielded {enemy.Health.Shielded}, weak point {(blocked ? "hidden" : "visible")} {Vector3.Distance(eye, weak):0.0} m");
            }
        }

        private IEnumerator Measure(SmokeAutopilot pilot, RunController run)
        {
            Time.captureDeltaTime = 0f;
            var frames = 0;
            var worst = 0f;
            var elapsed = 0f;
            while (elapsed < 6f && run.State == GameState.WaveActive)
            {
                pilot.Think();
                yield return null;
                frames++;
                elapsed += Time.unscaledDeltaTime;
                if (frames > 2)
                    worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            }

            if (elapsed > 0f)
                Note($"performance (wave 9, {run.Factory.Active.Count} active, vsync off): average {frames / elapsed:0} fps, worst frame {worst * 1000f:0.0} ms over {elapsed:0.0}s");
            yield return Shot("07a_wave9");
            Time.captureDeltaTime = SimulatedStep;
        }

        private static IEnumerator WaitForScene(string name)
        {
            for (var i = 0; i < 600 && SceneManager.GetActiveScene().name != name; i++)
                yield return null;
            yield return null;
        }

        private static IEnumerator Realtime(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        private IEnumerator Shot(string name)
        {
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_output, name + ".png"));
            yield return null;
        }

        private void Note(string line)
        {
            _report.AppendLine(line);
            Debug.Log($"[SMOKE] {line}");
            File.WriteAllText(Path.Combine(_output, "report.txt"), _report.ToString());
        }

        private void Finish(string verdict)
        {
            Note($"errors logged: {_errors.Count}");
            foreach (var error in _errors)
                Note("  " + error);
            Note($"result: {verdict}");
            Application.Quit(verdict == "PASS" ? 0 : 1);
        }
    }
}
