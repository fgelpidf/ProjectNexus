using System.Text;
using ProjectNexus.Core;
using TMPro;
using UnityEngine;

namespace ProjectNexus.UI
{
    /// <summary>The state of the run, read once each time the pause screen opens.</summary>
    public sealed class PauseSummary : MonoBehaviour
    {
        [SerializeField] private TMP_Text _wave;
        [SerializeField] private TMP_Text _score;
        [SerializeField] private TMP_Text _kills;
        [SerializeField] private TMP_Text _upgrades;

        public string UpgradesText => _upgrades.text;

        public void Show(RunController run)
        {
            _wave.text = run.Waves.WaveNumber > 0 ? $"{run.Waves.WaveNumber} / {run.Waves.WaveCount}" : "STAND BY";
            _score.text = run.Score.Score.ToString("N0");
            _kills.text = run.Score.Kills.ToString();

            var m = run.Modifiers;
            var text = new StringBuilder();
            if (m.Damage > 1f) text.AppendLine($"DAMAGE  +{(m.Damage - 1f) * 100f:0}%");
            if (m.ReloadSpeed > 1f) text.AppendLine($"RELOAD SPEED  +{(m.ReloadSpeed - 1f) * 100f:0}%");
            if (m.Handling < 1f) text.AppendLine($"HANDLING  +{(1f - m.Handling) * 100f:0}%");
            if (m.PickupEfficiency > 1f) text.AppendLine($"PICKUPS  +{(m.PickupEfficiency - 1f) * 100f:0}%");
            var definition = run.PlayerHealth.Health.Max;
            text.AppendLine($"MAX HEALTH  {definition:0}");
            if (m.Damage <= 1f && m.ReloadSpeed <= 1f && m.Handling >= 1f && m.PickupEfficiency <= 1f)
                text.AppendLine("NO WEAPON UPGRADES YET");
            _upgrades.text = text.ToString().TrimEnd();
        }
    }
}
