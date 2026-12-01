using UnityEngine;

namespace Services.Audio
{
    public interface ISoundLoop
    {
        bool IsPlaying { get; }
        void SetVolume(float volume);
        void SetPitch(float pitch);
        void Stop();
    }

    public sealed class SilentLoop : ISoundLoop
    {
        public static SilentLoop Instance { get; } = new();

        public bool IsPlaying => false;
        public void SetVolume(float volume) { }
        public void SetPitch(float pitch) { }
        public void Stop() { }
    }

    public sealed class SoundLoop : ISoundLoop
    {
        private readonly AudioSource _source;
        private readonly float _baseVolume;
        private readonly AudioService _service;

        public SoundLoop(AudioSource source, float baseVolume, AudioService service)
        {
            _source = source;
            _baseVolume = baseVolume;
            _service = service;
        }

        public bool IsPlaying => _source.isPlaying;

        public void SetVolume(float volume) => _source.volume = _baseVolume * volume;

        public void SetPitch(float pitch) => _source.pitch = pitch;

        public void Stop() => _service.Return(_source);
    }
}
