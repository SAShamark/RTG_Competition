using System;
using Gameplay.Cinematics;
using Gameplay.Entities.Characters.Boss;
using Gameplay.Entities.Characters.Player;
using UI.Screens.Variants.Gameplay;
using UnityEngine;

namespace Gameplay.Mission.Systems
{
    [Serializable]
    public sealed class BossRide
    {
        [SerializeField] private BossMechControl _boss;
        [SerializeField] private BossCockpitEntry _entry;
        [SerializeField] private BossPilotControl _pilot;
        [SerializeField] private BossBoardingCutscene _boarding;
        [SerializeField] private string _pilotHint = "ЛКМ — постріл   ПРОБІЛ — стрибок   R — режим   E — вийти";

        private FirstPersonController _player;
        private GameplayScreen _screen;
        private Action<ICinematic> _present;
        private bool _isExitPending;

        public bool IsConfigured => _boss != null;
        public bool IsPiloting => _pilot.IsActive;
        public Vector3 BossPosition => _boss.transform.position;

        public void Tick()
        {
            _screen.SetPilotHud(IsPiloting);
            _screen.SetBossReload(_boss.MissileReload, _boss.MissileReloadLeft);
            _screen.SetBossHeat(_boss.Mode == BossMode.Fire, _boss.ThermalLevel, _boss.IsThermalLocked);
            _screen.SetBossModeSwitch(_boss.ModeSwitchProgress);
        }

        public void Init(FirstPersonController player, GameplayScreen screen, Action<ICinematic> present)
        {
            _player = player;
            _screen = screen;
            _present = present;
            _entry.Requested += HandleEntryRequested;
            _pilot.ExitRequested += HandleExitRequested;
            _boarding.Finished += HandleBoardingFinished;
            _boss.CockpitOpened += HandleCockpitOpened;
        }

        public void Dispose()
        {
            _entry.Requested -= HandleEntryRequested;
            _pilot.ExitRequested -= HandleExitRequested;
            _boarding.Finished -= HandleBoardingFinished;
            _boss.CockpitOpened -= HandleCockpitOpened;
        }

        private void HandleEntryRequested()
        {
            _entry.IsOccupied = true;
            if (_player.Shield.IsActive)
            {
                _player.Shield.Toggle();
            }

            _boarding.Play(_player, true);
            _present(_boarding);
        }

        private void HandleExitRequested()
        {
            if (_isExitPending)
            {
                return;
            }

            _isExitPending = true;
            _pilot.SetControlled(false);
            _boss.OpenCockpit();
        }

        private void HandleCockpitOpened()
        {
            if (!_isExitPending)
            {
                return;
            }

            _isExitPending = false;
            _pilot.End();
            _player.gameObject.SetActive(true);
            _boarding.Play(_player, false);
            _present(_boarding);
        }

        private void HandleBoardingFinished()
        {
            _screen.SetCrosshairVisible(true);
            if (!_boarding.IsEntering)
            {
                _entry.IsOccupied = false;
                return;
            }

            _player.gameObject.SetActive(false);
            _pilot.Begin();
            _screen.ShowToast(_pilotHint);
        }
    }
}
