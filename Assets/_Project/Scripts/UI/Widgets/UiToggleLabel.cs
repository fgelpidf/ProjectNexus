using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>Writes the state of a toggle in words, so it does not depend on colour.</summary>
    [RequireComponent(typeof(Toggle))]
    public sealed class UiToggleLabel : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;

        private Toggle _toggle;

        private void OnEnable()
        {
            _toggle = GetComponent<Toggle>();
            _toggle.onValueChanged.AddListener(Show);
            Show(_toggle.isOn);
        }

        private void OnDisable() => _toggle.onValueChanged.RemoveListener(Show);

        private void Show(bool on) => _label.text = on ? "ON" : "OFF";
    }
}
