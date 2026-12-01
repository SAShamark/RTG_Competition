using System.Collections.Generic;
using UnityEngine;

namespace Services.Audio
{
    [DefaultExecutionOrder(-1000)]
    public sealed class AudioService : MonoSingleton<AudioService>
    {
        private const string MusicLevelKey = "MusicLevel";
        private const string SoundsLevelKey = "SoundsLevel";

        [SerializeField] private AudioConfig _config;
        [SerializeField] private AudioSource _voiceSource;
        [SerializeField] private AudioSource[] _oneShotSources;
        [SerializeField] private AudioSource[] _loopSources;

        [Header("Background")]
        [SerializeField] private AudioSource _music;
        [SerializeField] private AudioSource _streetAmbience;
        [SerializeField] private AudioSource _buildingAmbience;
        [SerializeField, Range(0f, 1f)] private float _musicVolume = 0.22f;
        [SerializeField, Range(0f, 1f)] private float _ambienceVolume = 0.5f;
        [SerializeField, Range(0f, 1f)] private float _duckedMusic = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _voiceDuck = 0.6f;
        [SerializeField] private float _fadeSpeed = 1.5f;

        private readonly List<AudioSource> _returning = new();
        private int _nextOneShot;
        private bool _isDucked;
        private bool _isIndoors;
        private float _voiceUntil;
        private Transform _listener;

        public float MusicLevel { get; private set; } = 1f;
        public float SoundsLevel { get; private set; } = 1f;
        public Vector3 ListenerPosition => _listener != null ? _listener.position : transform.position;

        private void Awake()
        {
            InitializeSingleton(false);
            AudioListener listener = FindAnyObjectByType<AudioListener>();
            _listener = listener != null ? listener.transform : null;
            MusicLevel = PlayerPrefs.GetFloat(MusicLevelKey, 1f);
            SoundsLevel = PlayerPrefs.GetFloat(SoundsLevelKey, 1f);
            AudioListener.volume = SoundsLevel;
            _music.ignoreListenerPause = true;
            _music.ignoreListenerVolume = true;
            _music.volume = 0f;
            _streetAmbience.volume = 0f;
            _buildingAmbience.volume = 0f;
            _music.Play();
            _streetAmbience.Play();
            _buildingAmbience.Play();
        }

        private void Update()
        {
            float step = Time.unscaledDeltaTime * _fadeSpeed;
            float duck = _isDucked && !AudioListener.pause ? _duckedMusic : 1f;
            if (Time.unscaledTime < _voiceUntil)
            {
                duck = Mathf.Min(duck, _voiceDuck);
            }

            _music.volume = Mathf.MoveTowards(_music.volume, _musicVolume * duck * MusicLevel, step * _musicVolume);
            _streetAmbience.volume = Mathf.MoveTowards(_streetAmbience.volume, _isIndoors ? 0f : _ambienceVolume, step * _ambienceVolume);
            _buildingAmbience.volume = Mathf.MoveTowards(_buildingAmbience.volume, _isIndoors ? _ambienceVolume : 0f, step * _ambienceVolume);
        }

        // loops are often stopped from OnDisable, while their anchor is being deactivated and cannot lose children:
        // the source stops at once and goes back under the service after the frame's updates
        private void LateUpdate()
        {
            for (int i = 0; i < _returning.Count; i++)
            {
                if (_returning[i] != null)
                {
                    _returning[i].transform.SetParent(transform, false);
                }
            }

            _returning.Clear();
        }

        public void Return(AudioSource source)
        {
            source.Stop();
            _returning.Add(source);
        }

        public void SetDucked(bool isDucked) => _isDucked = isDucked;

        public void SetMusicLevel(float level)
        {
            MusicLevel = Mathf.Clamp01(level);
            PlayerPrefs.SetFloat(MusicLevelKey, MusicLevel);
        }

        public void SetSoundsLevel(float level)
        {
            SoundsLevel = Mathf.Clamp01(level);
            AudioListener.volume = SoundsLevel;
            PlayerPrefs.SetFloat(SoundsLevelKey, SoundsLevel);
        }

        public void SetIndoors(bool isIndoors) => _isIndoors = isIndoors;

        public bool IsAudible(SoundType type, Vector3 position) =>
            _config.TryGet(type, out AudioConfig.SoundEntry entry) && (position - ListenerPosition).sqrMagnitude <= entry.MaxDistance * entry.MaxDistance;

        public void Play(SoundType type, float pitch = 1f) => PlayAt(type, transform.position, pitch, true);

        public void PlayAt(SoundType type, Vector3 position, float pitch = 1f) => PlayAt(type, position, pitch, false);

        public ISoundLoop PlayLoop(SoundType type, Transform anchor)
        {
            if (!_config.TryGet(type, out AudioConfig.SoundEntry entry))
            {
                return SilentLoop.Instance;
            }

            foreach (AudioSource source in _loopSources)
            {
                if (source.isPlaying)
                {
                    continue;
                }

                _returning.Remove(source);
                source.transform.SetParent(anchor, false);
                Setup(source, entry, false);
                source.Play();
                return new SoundLoop(source, entry.Volume, this);
            }

            return SilentLoop.Instance;
        }

        public bool IsVoicePlaying => Time.unscaledTime < _voiceUntil;

        public void PlayVoice(AudioClip clip)
        {
            _voiceSource.Stop();
            _voiceSource.clip = clip;
            _voiceSource.Play();
            _voiceUntil = Time.unscaledTime + clip.length;
        }

        private void PlayAt(SoundType type, Vector3 position, float pitch, bool isFlat)
        {
            if (!_config.TryGet(type, out AudioConfig.SoundEntry entry))
            {
                return;
            }

            AudioSource source = _oneShotSources[_nextOneShot];
            _nextOneShot = (_nextOneShot + 1) % _oneShotSources.Length;
            source.transform.position = position;
            Setup(source, entry, isFlat);
            source.pitch *= pitch;
            source.Play();
        }

        private static void Setup(AudioSource source, AudioConfig.SoundEntry entry, bool isFlat)
        {
            source.clip = entry.PickClip();
            source.volume = entry.Volume;
            source.pitch = entry.PickPitch();
            source.spatialBlend = isFlat ? 0f : entry.SpatialBlend;
            source.maxDistance = entry.MaxDistance;
        }
    }
}
