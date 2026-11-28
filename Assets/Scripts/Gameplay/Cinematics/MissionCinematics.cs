using System;
using Gameplay.Entities.Characters.Player;
using Gameplay.Entities.Interactive;
using Services.Audio;
using UI.Managers;
using UI.Popups.Variants.Results;
using UI.Screens.Variants.Gameplay;
using UnityEngine;

namespace Gameplay.Cinematics
{
    [Serializable]
    public sealed class MissionCinematics : IDisposable
    {
        [SerializeField] private IntroCutscene _introCutscene;
        [SerializeField] private BossArrivalCutscene _bossArrival;
        [SerializeField] private UncleBurstCutscene _uncleBurstCutscene;
        [SerializeField] private EvacuationThrowCutscene _throwCutscene;
        [SerializeField] private GasBurstCutscene _gasBurstCutscene;
        [SerializeField] private FinaleCutscene _finale;
        [SerializeField] private ResultsPhotoRig _photoRig = new();

        private CinematicPresenter _presenter;
        private GameplayScreen _screen;
        private FirstPersonController _player;
        private bool _hasStory;

        public EvacuationThrowCutscene Throw => _throwCutscene;
        public ResultsPhotoRig PhotoRig => _photoRig;
        public FireSource[] HouseFires => _finale.HouseFires;

        public event Action IntroFinished;
        public event Action UncleBurstFinished;
        public event Action GasBurstFinished;
        public event Action FinaleJumpFinished;
        public event Action<Texture> FinaleFinished;

        public void Initialize(UIManager uiManager, GameplayScreen screen, FirstPersonController player, Camera camera, bool hasStory)
        {
            _presenter = new CinematicPresenter(uiManager);
            _screen = screen;
            _player = player;
            _hasStory = hasStory;

            _introCutscene.Finished += HandleIntroFinished;
            if (_bossArrival != null)
            {
                _bossArrival.Finished += HandleBossArrivalFinished;
            }

            if (_hasStory)
            {
                _uncleBurstCutscene.Init(player, camera);
                _finale.Init(camera);
                _uncleBurstCutscene.Finished += HandleUncleBurstFinished;
                _gasBurstCutscene.Finished += HandleGasBurstFinished;
                _finale.Finished += HandleFinaleFinished;
            }
        }

        public void Dispose()
        {
            _introCutscene.Finished -= HandleIntroFinished;
            if (_bossArrival != null)
            {
                _bossArrival.Finished -= HandleBossArrivalFinished;
            }

            if (_hasStory)
            {
                _uncleBurstCutscene.Finished -= HandleUncleBurstFinished;
                _gasBurstCutscene.Finished -= HandleGasBurstFinished;
                _finale.Finished -= HandleFinaleFinished;
            }

            _presenter.Dispose();
        }

        public bool TryPresentOpening()
        {
            if (_introCutscene.IsPlaying)
            {
                Present(_introCutscene);
                return true;
            }

            if (_bossArrival == null)
            {
                return false;
            }

            PlayBossArrival();
            return true;
        }

        public void PlayUncleBurst()
        {
            _uncleBurstCutscene.Play();
            Present(_uncleBurstCutscene);
        }

        public void PlayGasBurst()
        {
            _gasBurstCutscene.Play(_player);
            Present(_gasBurstCutscene);
        }

        public void PlayFinale()
        {
            _finale.Play(_player);
            Present(_finale);
        }

        public void PlayFinaleEnding()
        {
            _finale.PlayEnding(_player);
            Present(_finale);
        }

        public void ReleaseFinale() => _finale.Release(_player);

        public void Present(ICinematic cinematic)
        {
            _screen.SetCrosshairVisible(false);
            _presenter.Present(cinematic);
        }

        private void HandleIntroFinished()
        {
            if (_bossArrival == null)
            {
                IntroFinished?.Invoke();
                return;
            }

            PlayBossArrival();
        }

        private void PlayBossArrival()
        {
            _bossArrival.Play(_player);
            Present(_bossArrival);
        }

        private void HandleBossArrivalFinished() => IntroFinished?.Invoke();

        private void HandleUncleBurstFinished() => UncleBurstFinished?.Invoke();

        private void HandleGasBurstFinished() => GasBurstFinished?.Invoke();

        private void HandleFinaleFinished()
        {
            if (_finale.IsEnding)
            {
                FinaleFinished?.Invoke(_finale.CapturedFrame);
            }
            else
            {
                FinaleJumpFinished?.Invoke();
            }
        }
    }
}
