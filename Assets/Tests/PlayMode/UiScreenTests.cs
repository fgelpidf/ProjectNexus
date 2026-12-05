using System.Collections;
using NUnit.Framework;
using ProjectNexus.Combat;
using ProjectNexus.Core;
using ProjectNexus.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ProjectNexus.Tests.PlayMode
{
    public sealed class UiScreenTests : ArenaTestBase
    {
        private static GameObject Selected => EventSystem.current.currentSelectedGameObject;

        private IEnumerator OpenMenu()
        {
            Run.ReturnToMenu();
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Menu_FocusStartsOnNewRun_AndReturnsToTheButtonThatOpenedAScreen()
        {
            yield return OpenMenu();
            var menu = Find<MainMenuController>();
            Assert.AreEqual(menu.NewRunButton.gameObject, Selected);

            menu.CreditsButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(menu.CreditsVisible);
            Assert.AreEqual(menu.CreditsBackButton.gameObject, Selected);
            menu.CreditsBackButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(menu.CreditsButton.gameObject, Selected);

            menu.OptionsButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(menu.Options.IsOpen);
            menu.Options.Close();
            yield return null;
            Assert.AreEqual(menu.OptionsButton.gameObject, Selected);
        }

        [UnityTest]
        public IEnumerator Settings_OnlyTheShownSectionCanBeFocused()
        {
            yield return OpenMenu();
            var options = Find<MainMenuController>().Options;
            options.Open();
            Assert.AreEqual(4, options.TabCount);
            for (var tab = 0; tab < options.TabCount; tab++)
            {
                options.ShowTab(tab);
                yield return null;
                var visible = 0;
                foreach (var slider in options.GetComponentsInChildren<Slider>())
                {
                    if (slider.IsInteractable())
                        visible++;
                }

                // Controls, video, audio and interface hold 1, 1, 3 and 1 sliders.
                Assert.AreEqual(tab == 2 ? 3 : 1, visible, $"tab {tab}");
            }

            options.Close();
        }

        [UnityTest]
        public IEnumerator Pause_FocusesResume_ComesBackFromOptions_AndSummarisesTheRun()
        {
            yield return null;
            Run.TogglePause();
            yield return null;
            Assert.AreEqual(Screens.ResumeButton.gameObject, Selected);
            StringAssert.Contains("MAX HEALTH  100", Find<PauseSummary>().UpgradesText);

            Screens.OptionsButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(Screens.Options.IsOpen);
            Assert.IsFalse(Screens.PauseVisible);
            Screens.Options.Close();
            yield return null;
            Assert.IsTrue(Screens.PauseVisible);
            Assert.AreEqual(Screens.OptionsButton.gameObject, Selected);
        }

        [UnityTest]
        public IEnumerator Results_CountTheScoreAndFocusNewRun()
        {
            yield return null;
            Run.PlayerHealth.ApplyDamage(new DamageInfo(1000f, null, DamageType.Ballistic, Player.transform.position));
            yield return Seconds(1.2f);
            Assert.IsTrue(Screens.ResultsVisible);
            Assert.AreEqual("GAME OVER", Screens.ResultsTitle);
            Assert.AreEqual(Screens.RestartButton.gameObject, Selected);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.AreEqual(Run.Score.Score.ToString("N0"), Find<ResultsView>().ScoreText);
        }

        [UnityTest]
        public IEnumerator Prompt_BackingShowsOnlyWithText()
        {
            yield return null;
            var crosshair = Find<CrosshairController>();
            StringAssert.Contains("ENTER", crosshair.PromptText);
            var plate = crosshair.transform.Find("Prompt/Plate").gameObject;
            Assert.IsTrue(plate.activeSelf);
            Run.SkipCountdown();
            yield return Seconds(0.2f);
            Assert.AreEqual("", crosshair.PromptText);
            Assert.IsFalse(plate.activeSelf);
        }
    }
}
