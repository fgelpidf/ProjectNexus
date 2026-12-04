using System.Linq;
using NUnit.Framework;
using ProjectNexus.Audio;
using ProjectNexus.Enemies;
using ProjectNexus.Waves;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectNexus.Tests.EditMode
{
    public sealed class ContentTests
    {
        private static WaveSetDefinition Waves =>
            AssetDatabase.LoadAssetAtPath<WaveSetDefinition>("Assets/_Project/Data/Waves/WaveSet_SectorA.asset");

        [Test]
        public void TenWaves_MatchTheDesignDocument_AndOnlyTheLastHasTheWarden()
        {
            var totals = new[] { 5, 7, 10, 12, 15, 17, 20, 23, 27, 9 };
            Assert.AreEqual(10, Waves.waves.Length);
            for (var i = 0; i < 10; i++)
            {
                var wave = Waves.waves[i];
                Assert.AreEqual(totals[i], wave.TotalEnemies, wave.name);
                var wardens = wave.groups.Count(g => g.enemy.role == EnemyRole.Warden);
                Assert.AreEqual(i == 9 ? 1 : 0, wardens, wave.name);
                foreach (var group in wave.groups)
                {
                    Assert.IsNotNull(group.enemy.prefab, group.enemy.name);
                    Assert.IsNotNull(group.enemy.prefab.Visuals, group.enemy.name);
                }
            }

            Assert.IsNotNull(Waves.waves[9].reinforcement);
        }

        [Test]
        public void SoundLibrary_CoversEverySound_AndMixerExposesVolumes()
        {
            var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>("Assets/_Project/Data/SoundLibrary.asset");
            foreach (SoundId id in System.Enum.GetValues(typeof(SoundId)))
                Assert.IsTrue(library.entries.Any(e => e.id == id && e.clip != null), id.ToString());
            Assert.AreEqual(System.Enum.GetValues(typeof(AudioBus)).Length, library.busGroups.Length);
            Assert.IsTrue(library.busGroups.All(g => g != null));
            foreach (var parameter in new[] { AudioService.MasterParameter, AudioService.MusicParameter, AudioService.SfxParameter })
                Assert.IsTrue(library.mixer.GetFloat(parameter, out _), parameter);
        }

        [Test]
        public void GeneratedScenes_HaveNoMissingScripts()
        {
            foreach (var scene in EditorBuildSettings.scenes)
            {
                var opened = EditorSceneManager.OpenScene(scene.path, OpenSceneMode.Single);
                foreach (var root in opened.GetRootGameObjects())
                {
                    foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                        Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject),
                            $"{scene.path}: {transform.name}");
                }
            }
        }
    }
}
