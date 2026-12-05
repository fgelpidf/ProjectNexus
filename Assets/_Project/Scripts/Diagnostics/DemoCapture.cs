using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ProjectNexus.World;
using UnityEngine;

namespace ProjectNexus.Diagnostics
{
    /// <summary>
    /// Screenshots and frame times of the demo player from its four fixed viewpoints. It only exists when the
    /// process is started with <c>-nexusCapture &lt;output folder&gt;</c>.
    /// </summary>
    public sealed class DemoCapture : MonoBehaviour
    {
        private const int Viewpoints = 4;
        private const int HighQuality = 2;
        private const float SettleSeconds = 4f;
        private const float MeasureSeconds = 6f;

        private readonly StringBuilder _report = new StringBuilder();
        private readonly List<string> _errors = new List<string>();
        private string _output;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, "-nexusCapture");
            if (index < 0 || index + 1 >= args.Length)
                return;

            var capture = new GameObject("DemoCapture").AddComponent<DemoCapture>();
            capture._output = Path.GetFullPath(args[index + 1]);
            Directory.CreateDirectory(capture._output);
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
            QualitySettings.SetQualityLevel(HighQuality, true);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(2f);

            var path = FindAnyObjectByType<CameraPath>();
            if (path == null || path.ViewpointCount < Viewpoints)
            {
                Finish("FAIL: demo camera path not found");
                yield break;
            }

            Note($"machine: {SystemInfo.processorType} | {SystemInfo.graphicsDeviceName} | {SystemInfo.systemMemorySize} MB");
            Note($"resolution: {Screen.width}x{Screen.height} quality: {QualitySettings.names[QualitySettings.GetQualityLevel()]} vsync: off");

            for (var i = 0; i < Viewpoints; i++)
            {
                path.Hold(i);
                yield return new WaitForSecondsRealtime(SettleSeconds);

                var frames = 0;
                var elapsed = 0f;
                var worst = 0f;
                while (elapsed < MeasureSeconds)
                {
                    yield return null;
                    frames++;
                    elapsed += Time.unscaledDeltaTime;
                    worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                }

                Note($"view {i + 1}: mean {elapsed / frames * 1000f:0.00} ms ({frames / elapsed:0} fps), worst {worst * 1000f:0.0} ms");
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(_output, $"view{i + 1}.png"));
                yield return new WaitForSecondsRealtime(1f);
            }

            Finish(_errors.Count == 0 ? "PASS" : "FAIL");
        }

        private void Note(string line)
        {
            _report.AppendLine(line);
            Debug.Log($"[CAPTURE] {line}");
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
