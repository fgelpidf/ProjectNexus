using System;
using UnityEngine;
using UnityEngine.Audio;

namespace ProjectNexus.Audio
{
    public enum SoundId
    {
        RifleFire, ShotgunFire, EnergyFire,
        RifleReload, ShotgunReload, EnergyReload,
        DryFire, WeaponSwitch, Hit, WeakHit, KillConfirm, Impact,
        Footstep, Jump, Land, PlayerHurt, PlayerDeath,
        EnemyAlert, EnemyTelegraph, EnemyMelee, EnemyShot, EnemyHit, EnemyDeath, HeavySlam,
        BossReveal, ShieldUp, ShieldDown, SpawnWarning,
        WaveStart, WaveClear, Victory, GameOver, UiClick, Pickup, Upgrade,
        MusicMenu, MusicCombat, AmbienceReactor,
    }

    public enum AudioBus
    {
        Music, Ambience, Weapons, Enemies, Ui, Player,
    }

    [CreateAssetMenu(menuName = "Project Nexus/Sound Library", fileName = "SoundLibrary")]
    public sealed class SoundLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public SoundId id;
            public AudioClip clip;
            public AudioBus bus;
            [Range(0f, 1f)] public float volume = 1f;
            [Range(0f, 0.3f)] public float pitchJitter = 0.04f;
            [Tooltip("Minimum seconds between two plays, so crowds do not stack the same cue.")]
            [Min(0f)] public float minInterval;
        }

        public Entry[] entries = Array.Empty<Entry>();
        public AudioMixer mixer;

        [Tooltip("One group per AudioBus value, in enum order.")]
        public AudioMixerGroup[] busGroups = Array.Empty<AudioMixerGroup>();
    }
}
