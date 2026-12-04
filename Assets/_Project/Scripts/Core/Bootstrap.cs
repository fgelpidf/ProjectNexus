using System.Globalization;
using UnityEngine;

namespace ProjectNexus.Core
{
    /// <summary>First scene of the player: applies process-wide defaults and opens the main menu.</summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        private void Start()
        {
            // The interface is English only, so numbers follow the same convention on every machine.
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

            // A command line resolution (automated runs) wins over the saved one.
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-screen-width") < 0)
                SettingsApplier.ApplyDisplay(Save.ProfileStore.Load().settings);
            SceneFlow.LoadMainMenu();
        }
    }
}
