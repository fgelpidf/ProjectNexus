using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ProjectNexus.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using S = ProjectNexus.EditorTools.SoundSynth;

namespace ProjectNexus.EditorTools
{
    /// <summary>Generates the sound clips, the mixer and the sound library.</summary>
    public static class AudioBuilder
    {
        private const string MixerPath = "Assets/_Project/Audio/MIX_Nexus.mixer";
        private const string LibraryPath = "Assets/_Project/Data/SoundLibrary.asset";

        public static SoundLibrary Build()
        {
            var entries = new List<SoundLibrary.Entry>();

            void Add(SoundId id, AudioBus bus, float volume, float seconds, Func<float, System.Random, float> wave,
                float interval = 0f, float jitter = 0.04f, bool loop = false)
            {
                var prefix = bus == AudioBus.Music ? "MUS_" : bus == AudioBus.Ambience ? "AMB_" : "SFX_";
                entries.Add(new SoundLibrary.Entry
                {
                    id = id, bus = bus, volume = volume, minInterval = interval, pitchJitter = jitter,
                    clip = S.Create(prefix + id, seconds, wave, loop),
                });
            }

            var rifle = S.LowNoise(0.55f);
            Add(SoundId.RifleFire, AudioBus.Weapons, 0.55f, 0.18f,
                (t, r) => rifle(r) * S.Decay(t, 30f) + 0.7f * S.Sweep(t, 0.18f, 190f, 55f) * S.Decay(t, 24f));
            var shotgun = S.LowNoise(0.3f);
            Add(SoundId.ShotgunFire, AudioBus.Weapons, 0.8f, 0.45f,
                (t, r) => 1.4f * shotgun(r) * S.Decay(t, 11f) + S.Sweep(t, 0.45f, 120f, 35f) * S.Decay(t, 9f));
            var energy = S.LowNoise(0.8f);
            Add(SoundId.EnergyFire, AudioBus.Weapons, 0.7f, 0.5f,
                (t, r) => S.Sweep(t, 0.5f, 1500f, 90f) * S.Decay(t, 7f) + 0.35f * S.Square(t, 62f) * S.Decay(t, 9f) +
                          0.3f * energy(r) * S.Decay(t, 18f));
            Add(SoundId.RifleReload, AudioBus.Weapons, 0.5f, 1.2f, (t, r) => Clicks(t, r, 0.05f, 0.55f, 1.05f));
            Add(SoundId.ShotgunReload, AudioBus.Weapons, 0.5f, 1.6f, (t, r) => Clicks(t, r, 0.1f, 0.5f, 0.9f, 1.45f));
            Add(SoundId.EnergyReload, AudioBus.Weapons, 0.45f, 1.4f,
                (t, r) => 0.5f * S.Sweep(t, 1.4f, 120f, 760f) * Mathf.Clamp01(t * 3f) + Clicks(t, r, 0.05f, 1.3f));
            Add(SoundId.DryFire, AudioBus.Weapons, 0.5f, 0.08f, (t, r) => Clicks(t, r, 0f));
            Add(SoundId.WeaponSwitch, AudioBus.Weapons, 0.4f, 0.22f, (t, r) => Clicks(t, r, 0f, 0.14f));
            Add(SoundId.Impact, AudioBus.Weapons, 0.25f, 0.08f, (t, r) => S.Noise(r) * S.Decay(t, 70f), 0.05f);

            Add(SoundId.Hit, AudioBus.Player, 0.35f, 0.07f, (t, r) => S.Sine(t, 1250f) * S.Decay(t, 55f), 0.04f);
            Add(SoundId.WeakHit, AudioBus.Player, 0.45f, 0.11f,
                (t, r) => (S.Sine(t, 1900f) + S.Sine(t, 2550f)) * S.Decay(t, 38f), 0.04f);
            Add(SoundId.KillConfirm, AudioBus.Player, 0.45f, 0.2f, (t, r) => S.Arpeggio(t, 0.07f, 28f, 880f, 1320f));
            var step = S.LowNoise(0.08f);
            Add(SoundId.Footstep, AudioBus.Player, 0.3f, 0.14f, (t, r) => step(r) * S.Decay(t, 38f), 0f, 0.12f);
            Add(SoundId.Jump, AudioBus.Player, 0.25f, 0.18f, (t, r) => S.Sweep(t, 0.18f, 90f, 190f) * S.Decay(t, 20f));
            var land = S.LowNoise(0.1f);
            Add(SoundId.Land, AudioBus.Player, 0.45f, 0.25f,
                (t, r) => land(r) * S.Decay(t, 18f) + S.Sine(t, 65f) * S.Decay(t, 16f));
            Add(SoundId.PlayerHurt, AudioBus.Player, 0.65f, 0.28f,
                (t, r) => S.Square(t, 105f) * S.Decay(t, 14f) + 0.5f * S.Noise(r) * S.Decay(t, 30f), 0.12f);
            Add(SoundId.PlayerDeath, AudioBus.Player, 0.8f, 1.1f,
                (t, r) => S.Sweep(t, 1.1f, 320f, 40f) * S.Decay(t, 2.5f) + 0.3f * S.Square(t, 55f) * S.Decay(t, 3f));
            Add(SoundId.Pickup, AudioBus.Player, 0.5f, 0.3f, (t, r) => S.Arpeggio(t, 0.08f, 14f, 660f, 990f, 1320f));

            Add(SoundId.EnemyAlert, AudioBus.Enemies, 0.45f, 0.35f,
                (t, r) => S.Square(t, t < 0.15f ? 340f : 510f) * S.Decay(t, 6f), 0.2f);
            Add(SoundId.EnemyTelegraph, AudioBus.Enemies, 0.75f, 0.45f,
                (t, r) => (S.Sweep(t, 0.45f, 300f, 1150f) + 0.4f * S.Square(t, 38f)) * Mathf.Clamp01(t * 8f), 0.12f);
            var melee = S.LowNoise(0.4f);
            Add(SoundId.EnemyMelee, AudioBus.Enemies, 0.6f, 0.22f,
                (t, r) => melee(r) * S.Decay(t, 16f) + S.Sweep(t, 0.22f, 420f, 80f) * S.Decay(t, 14f), 0.08f);
            Add(SoundId.EnemyShot, AudioBus.Enemies, 0.55f, 0.22f,
                (t, r) => S.Sweep(t, 0.22f, 720f, 210f) * S.Decay(t, 15f) + 0.2f * S.Noise(r) * S.Decay(t, 35f), 0.05f);
            Add(SoundId.EnemyHit, AudioBus.Enemies, 0.25f, 0.09f,
                (t, r) => (S.Square(t, 215f) + S.Noise(r)) * S.Decay(t, 48f), 0.06f);
            var death = S.LowNoise(0.22f);
            Add(SoundId.EnemyDeath, AudioBus.Enemies, 0.65f, 0.6f,
                (t, r) => 1.3f * death(r) * S.Decay(t, 7f) + S.Sweep(t, 0.6f, 260f, 45f) * S.Decay(t, 6f), 0.07f);
            var slam = S.LowNoise(0.12f);
            Add(SoundId.HeavySlam, AudioBus.Enemies, 0.95f, 0.8f,
                (t, r) => 1.5f * slam(r) * S.Decay(t, 5f) + S.Sweep(t, 0.8f, 90f, 28f) * S.Decay(t, 4f), 0.1f);
            Add(SoundId.BossReveal, AudioBus.Enemies, 1f, 2.2f,
                (t, r) => (S.Square(t, 55f) + S.Square(t, 58.3f) + S.Sine(t, 110f)) * Mathf.Clamp01(t * 2f) * S.Decay(t, 1.2f), 0f, 0f);
            Add(SoundId.ShieldUp, AudioBus.Enemies, 0.7f, 0.7f,
                (t, r) => (S.Sweep(t, 0.7f, 180f, 880f) + S.Sine(t, 220f)) * S.Decay(t, 3f), 0.2f);
            Add(SoundId.ShieldDown, AudioBus.Enemies, 0.8f, 0.8f,
                (t, r) => (S.Sweep(t, 0.8f, 900f, 80f) + 0.4f * S.Noise(r) * S.Decay(t, 9f)) * S.Decay(t, 3f));
            Add(SoundId.SpawnWarning, AudioBus.Enemies, 0.4f, 0.5f,
                (t, r) => S.Square(t, 440f) * (Mathf.Repeat(t, 0.25f) < 0.12f ? 1f : 0f) * S.Decay(t, 2f), 0.3f, 0f);

            Add(SoundId.WaveStart, AudioBus.Ui, 0.6f, 0.9f, (t, r) => S.Arpeggio(t, 0.18f, 5f, 220f, 330f, 440f), 0f, 0f);
            Add(SoundId.WaveClear, AudioBus.Ui, 0.6f, 1f, (t, r) => S.Arpeggio(t, 0.16f, 5f, 440f, 554f, 659f, 880f), 0f, 0f);
            Add(SoundId.Victory, AudioBus.Ui, 0.75f, 2.2f,
                (t, r) => S.Arpeggio(t, 0.25f, 2.5f, 392f, 494f, 587f, 784f, 988f, 1175f), 0f, 0f);
            Add(SoundId.GameOver, AudioBus.Ui, 0.75f, 1.8f, (t, r) => S.Arpeggio(t, 0.35f, 3f, 330f, 262f, 196f, 131f), 0f, 0f);
            Add(SoundId.UiClick, AudioBus.Ui, 0.35f, 0.06f, (t, r) => S.Sine(t, 820f) * S.Decay(t, 60f), 0f, 0f);
            Add(SoundId.Upgrade, AudioBus.Ui, 0.6f, 0.5f, (t, r) => S.Arpeggio(t, 0.1f, 9f, 523f, 784f, 1047f, 1568f), 0f, 0f);

            Add(SoundId.MusicMenu, AudioBus.Music, 0.35f, 16f, (t, r) => Pad(t, 4f), 0f, 0f, true);
            var hat = S.LowNoise(0.9f);
            Add(SoundId.MusicCombat, AudioBus.Music, 0.35f, 16f, (t, r) =>
            {
                var beat = Mathf.Repeat(t, 0.5f);
                var kick = S.Sweep(beat, 0.5f, 105f, 38f) * S.Decay(beat, 11f);
                var bass = S.Square(t, Root(t, 4f)) * 0.18f * S.Decay(Mathf.Repeat(t, 0.25f), 9f);
                var tick = hat(r) * 0.14f * S.Decay(Mathf.Repeat(t + 0.25f, 0.5f), 45f);
                return kick * 0.8f + bass + tick + Pad(t, 4f) * 0.35f;
            }, 0f, 0f, true);
            var air = S.LowNoise(0.015f);
            Add(SoundId.AmbienceReactor, AudioBus.Ambience, 0.3f, 8f, (t, r) =>
                0.35f * S.Sine(t, 50f) + 0.18f * S.Sine(t, 100.25f) * (0.7f + 0.3f * S.Sine(t, 0.25f)) +
                air(r) * 2f * Mathf.Min(1f, Mathf.Min(t, 8f - t) * 4f), 0f, 0f, true);

            var library = AssetUtil.LoadOrCreate<SoundLibrary>(LibraryPath);
            library.entries = entries.ToArray();
            BuildMixer(library);
            EditorUtility.SetDirty(library);
            return library;
        }

        private static float Clicks(float t, System.Random random, params float[] times)
        {
            var value = 0f;
            foreach (var time in times)
            {
                var local = t - time;
                if (local >= 0f)
                    value += (S.Noise(random) * 0.6f + S.Sine(local, 2300f)) * S.Decay(local, 90f);
            }

            return value;
        }

        private static float Root(float t, float barSeconds)
        {
            var roots = new[] { 55f, 43.75f, 49f, 41.25f };
            return roots[(int)(t / barSeconds) % roots.Length];
        }

        private static float Pad(float t, float barSeconds)
        {
            var local = Mathf.Repeat(t, barSeconds);
            var root = Root(t, barSeconds) * 2f;
            var envelope = Mathf.Min(1f, Mathf.Min(local, barSeconds - local) * 1.6f);
            return (S.Sine(local, root) + 0.55f * S.Sine(local, root * 1.5f) + 0.35f * S.Sine(local, root * 2.01f) +
                    0.18f * S.Sine(local, root * 3f)) * 0.4f * envelope;
        }

        /// <summary>
        /// Unity has no public API to author an AudioMixer, so the editor's controller is driven through reflection.
        /// The mixer is created once and then only reused.
        /// </summary>
        private static void BuildMixer(SoundLibrary library)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            // A mixer without the exposed volumes is the leftover of an interrupted generation: rebuild it.
            if (existing == null || !existing.GetFloat(AudioService.SfxParameter, out _))
            {
                AssetDatabase.DeleteAsset(MixerPath);
                CreateMixer();
            }

            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer == null)
                throw new InvalidOperationException("The audio mixer could not be created.");

            var groups = mixer.FindMatchingGroups(string.Empty);
            library.mixer = mixer;
            library.busGroups = Enum.GetNames(typeof(AudioBus))
                .Select(name => groups.First(g => g.name == (name == "Ui" ? "UI" : name)))
                .ToArray();
        }

        private static void CreateMixer()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var editor = typeof(UnityEditor.Editor).Assembly;
            Type Find(string name) =>
                editor.GetType(name) ??
                AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null) ??
                throw new InvalidOperationException($"Editor type {name} not found.");

            var controllerType = Find("UnityEditor.Audio.AudioMixerController");
            var groupType = Find("UnityEditor.Audio.AudioMixerGroupController");
            var pathType = Find("UnityEditor.Audio.AudioGroupParameterPath");

            AssetUtil.EnsureFolder("Assets/_Project/Audio");
            var controller = controllerType.GetMethod("CreateMixerControllerAtPath", flags).Invoke(null, new object[] { MixerPath });
            var master = controllerType.GetProperty("masterGroup", flags).GetValue(controller);

            object Group(string name, object parent)
            {
                var group = controllerType.GetMethod("CreateNewGroup", flags).Invoke(controller, new object[] { name, false });
                controllerType.GetMethod("AddChildToParent", flags).Invoke(controller, new[] { group, parent });
                return group;
            }

            void Expose(object group, string parameterName)
            {
                var guid = groupType.GetMethod("GetGUIDForVolume", flags).Invoke(group, null);
                var path = Activator.CreateInstance(pathType, group, guid);
                controllerType.GetMethod("AddExposedParameter", flags).Invoke(controller, new[] { path });

                var property = controllerType.GetProperty("exposedParameters", flags);
                var parameters = (Array)property.GetValue(controller);
                var elementType = parameters.GetType().GetElementType();
                var guidField = elementType.GetField("guid", flags);
                var nameField = elementType.GetField("name", flags);
                for (var i = 0; i < parameters.Length; i++)
                {
                    var element = parameters.GetValue(i);
                    if (!guidField.GetValue(element).Equals(guid))
                        continue;

                    nameField.SetValue(element, parameterName);
                    parameters.SetValue(element, i);
                }

                property.SetValue(controller, parameters);
            }

            var music = Group("Music", master);
            Group("Ambience", music);
            var sfx = Group("SFX", master);
            Group("Weapons", sfx);
            Group("Enemies", sfx);
            Group("UI", sfx);
            Group("Player", sfx);

            Expose(master, AudioService.MasterParameter);
            Expose(music, AudioService.MusicParameter);
            Expose(sfx, AudioService.SfxParameter);

            EditorUtility.SetDirty((UnityEngine.Object)controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(MixerPath, ImportAssetOptions.ForceUpdate);
        }
    }
}
