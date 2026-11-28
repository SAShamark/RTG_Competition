using System;
using Services.Audio;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    [Serializable]
    public sealed class BossAudioLogic
    {
        [SerializeField] private SoundType _engineLoop = SoundType.BossEngineLoop;
        [SerializeField] private SoundType _fireShot = SoundType.BossShotFire;
        [SerializeField] private SoundType _waterShot = SoundType.BossShotWater;
        [SerializeField] private SoundType _modeSwitch = SoundType.BossModeSwitch;
        [SerializeField] private SoundType _cockpitOpen = SoundType.BossCockpitOpen;
        [SerializeField] private SoundType _cockpitClose = SoundType.BossCockpitClose;
        [SerializeField] private SoundType _horn = SoundType.BossHorn;
        [SerializeField] private Vector2 _enginePitch = new(0.92f, 1.22f);
        [SerializeField] private Vector2 _engineVolume = new(0.55f, 1f);
        [SerializeField, Min(0.01f)] private float _fullSpeed = 1.3f;
        [SerializeField, Min(0f)] private float _engineResponse = 3f;

        private Transform _root;
        private ISoundLoop _engine = SilentLoop.Instance;
        private float _load;

        public void Init(Transform root)
        {
            _root = root;
            if (AudioService.Instance != null)
            {
                _engine = AudioService.Instance.PlayLoop(_engineLoop, root);
            }
        }

        public void Dispose() => _engine.Stop();

        public void Tick(float speed, float deltaTime)
        {
            _load = Mathf.MoveTowards(_load, Mathf.Clamp01(speed / _fullSpeed), _engineResponse * deltaTime);
            _engine.SetPitch(Mathf.Lerp(_enginePitch.x, _enginePitch.y, _load));
            _engine.SetVolume(Mathf.Lerp(_engineVolume.x, _engineVolume.y, _load));
        }

        public void PlayShot(BossMode mode, Vector3 position) => Play(mode == BossMode.Fire ? _fireShot : _waterShot, position);

        public void PlayModeSwitch() => Play(_modeSwitch, _root.position);

        public void PlayCockpit(bool isOpening) => Play(isOpening ? _cockpitOpen : _cockpitClose, _root.position);

        public void PlayHorn() => Play(_horn, _root.position);

        private static void Play(SoundType sound, Vector3 position)
        {
            if (AudioService.Instance != null)
            {
                AudioService.Instance.PlayAt(sound, position);
            }
        }
    }
}
