using System.Collections.Generic;
using ProjectNexus.Core;
using UnityEngine;

namespace ProjectNexus.Audio
{
    /// <summary>Plays library sounds through a fixed pool of voices and applies the user volumes to the mixer.</summary>
    public sealed class AudioService : MonoBehaviour
    {
        public const string MasterParameter = "MasterVolume";
        public const string MusicParameter = "MusicVolume";
        public const string SfxParameter = "SfxVolume";

        [SerializeField] private SoundLibrary _library;
        [SerializeField, Min(4)] private int _voices = 24;
        [SerializeField] private bool _playMusicOnStart = true;
        [SerializeField] private SoundId _music = SoundId.MusicMenu;
        [SerializeField] private bool _playAmbience;

        private readonly Dictionary<SoundId, SoundLibrary.Entry> _entries = new Dictionary<SoundId, SoundLibrary.Entry>();
        private readonly Dictionary<SoundId, float> _lastPlayed = new Dictionary<SoundId, float>();
        private AudioSource[] _pool;
        private AudioSource _musicSource;
        private AudioSource _ambienceSource;
        private GameSettings _settings;
        private int _next;

        private void Awake()
        {
            if (_library == null)
            {
                Debug.LogError("AudioService: sound library is missing.", this);
                enabled = false;
                return;
            }

            foreach (var entry in _library.entries)
                _entries[entry.id] = entry;

            _pool = new AudioSource[_voices];
            for (var i = 0; i < _voices; i++)
                _pool[i] = CreateSource($"Voice_{i}");
            _musicSource = CreateSource("Music");
            _ambienceSource = CreateSource("Ambience");
        }

        private void Start()
        {
            // AudioMixer parameters are ignored before Start.
            ApplyVolumes(_settings ?? Save.ProfileStore.Load().settings);
            if (_playMusicOnStart)
                Loop(_musicSource, _music);
            if (_playAmbience)
                Loop(_ambienceSource, SoundId.AmbienceReactor);
        }

        public void ApplyVolumes(GameSettings settings)
        {
            _settings = settings;
            if (_library == null || _library.mixer == null)
            {
                AudioListener.volume = settings.masterVolume;
                return;
            }

            _library.mixer.SetFloat(MasterParameter, ToDecibels(settings.masterVolume));
            _library.mixer.SetFloat(MusicParameter, ToDecibels(settings.musicVolume));
            _library.mixer.SetFloat(SfxParameter, ToDecibels(settings.sfxVolume));
        }

        public static float ToDecibels(float linear) => linear <= 0.0001f ? -80f : 20f * Mathf.Log10(linear);

        public void Play(SoundId id) => Play(id, null);

        public void PlayAt(SoundId id, Vector3 position) => Play(id, position);

        private void Play(SoundId id, Vector3? position)
        {
            if (!TryGet(id, out var entry))
                return;

            var now = Time.unscaledTime;
            if (entry.minInterval > 0f && _lastPlayed.TryGetValue(id, out var last) && now - last < entry.minInterval)
                return;
            _lastPlayed[id] = now;

            var source = NextVoice();
            Configure(source, entry);
            source.spatialBlend = position.HasValue ? 0.85f : 0f;
            source.transform.position = position ?? transform.position;
            source.pitch = 1f + Random.Range(-entry.pitchJitter, entry.pitchJitter);
            source.loop = false;
            source.Play();
        }

        private AudioSource NextVoice()
        {
            for (var i = 0; i < _pool.Length; i++)
            {
                _next = (_next + 1) % _pool.Length;
                if (!_pool[_next].isPlaying)
                    return _pool[_next];
            }

            _next = (_next + 1) % _pool.Length;
            return _pool[_next];
        }

        private void Loop(AudioSource source, SoundId id)
        {
            if (!TryGet(id, out var entry))
                return;

            Configure(source, entry);
            source.loop = true;
            source.Play();
        }

        private bool TryGet(SoundId id, out SoundLibrary.Entry entry)
        {
            entry = null;
            return _pool != null && _entries.TryGetValue(id, out entry) && entry.clip != null;
        }

        private void Configure(AudioSource source, SoundLibrary.Entry entry)
        {
            source.clip = entry.clip;
            source.volume = entry.volume;
            var bus = (int)entry.bus;
            source.outputAudioMixerGroup = bus < _library.busGroups.Length ? _library.busGroups[bus] : null;
            // Menus must stay audible while the game audio is paused.
            source.ignoreListenerPause = entry.bus == AudioBus.Ui || entry.bus == AudioBus.Music;
        }

        private AudioSource CreateSource(string name)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(transform, false);
            source.playOnAwake = false;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 4f;
            source.maxDistance = 70f;
            source.dopplerLevel = 0f;
            return source;
        }
    }
}
