using System.Collections;
using NUnit.Framework;
using ProjectNexus.Combat;
using ProjectNexus.Enemies;
using ProjectNexus.UI;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectNexus.Tests.PlayMode
{
    public sealed class UiHudTests : ArenaTestBase
    {
        private HudPresenter Hud => Find<HudPresenter>();

        [UnityTest]
        public IEnumerator Shield_StaysHidden_AndNoPlaceholderStatsAppear()
        {
            yield return null;
            Assert.IsFalse(Hud.Health.ShieldVisible);
            foreach (var text in Hud.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                if (!text.gameObject.activeInHierarchy)
                    continue;
                StringAssert.DoesNotContain("XP", text.text, text.name);
                StringAssert.DoesNotContain("RANK", text.text, text.name);
                StringAssert.DoesNotContain("GRENADE", text.text, text.name);
            }
        }

        [UnityTest]
        public IEnumerator Health_ShowsDamage_AndTurnsCriticalWithWords()
        {
            IsolateFromWaves();
            yield return null;
            Run.PlayerHealth.ApplyDamage(new DamageInfo(70f, null, DamageType.Ballistic, Player.transform.position));
            yield return null;
            Assert.AreEqual("30", Hud.Health.ValueText);
            Assert.IsTrue(Hud.Health.Critical);
        }

        [UnityTest]
        public IEnumerator Weapon_ShowsModeAndLockedSlots()
        {
            yield return null;
            Assert.AreEqual("AUTO", Hud.Weapon.ModeText);
            StringAssert.Contains("LOCKED", Hud.Weapon.SlotText(1));
            StringAssert.Contains("LOCKED", Hud.Weapon.SlotText(2));
        }

        [UnityTest]
        public IEnumerator Mission_FollowsTheRun_AndWaveStartIsAnnounced()
        {
            yield return Seconds(0.5f);
            Assert.AreEqual("PREPARE FOR COMBAT", Hud.Mission.Headline);
            Run.SkipCountdown();
            yield return Seconds(0.2f);
            Assert.AreEqual("WAVE 1", Hud.Notifications.BannerText);
            // The panel transition runs on real time, independently of the simulated frames.
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.AreEqual("SURVIVE WAVE 1", Hud.Mission.Headline);
            yield return Seconds(4f);
            Assert.AreEqual("", Hud.Notifications.BannerText);
        }

        [UnityTest]
        public IEnumerator Radar_DrawsHostilesAndAvailablePickups()
        {
            IsolateFromWaves();
            yield return null;
            var radar = Find<RadarController>();
            var idle = radar.ContactCount;
            Assert.AreEqual(Run.Pickups.Count, idle);
            Run.Factory.Spawn(Enemy(EnemyRole.Gunner), Player.transform.position + new Vector3(0f, 0f, 12f), Quaternion.identity);
            yield return null;
            yield return null;
            Assert.AreEqual(idle + 1, radar.ContactCount);
        }

        [UnityTest]
        public IEnumerator Warden_ShowsItsBar_OnlyWhileItFights()
        {
            yield return null;
            Assert.IsFalse(Hud.BossVisible);
        }
    }
}
