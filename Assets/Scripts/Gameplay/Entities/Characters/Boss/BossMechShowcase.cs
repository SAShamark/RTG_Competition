using System.Collections;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    public sealed class BossMechShowcase : MonoBehaviour
    {
        [SerializeField] private BossMechControl _boss;
        [SerializeField] private Transform[] _waypoints;
        [SerializeField] private Transform _target;
        [SerializeField, Min(0f)] private float _arriveDistance = 0.8f;
        [SerializeField, Min(0f)] private float _blockedTimeout = 3f;
        [SerializeField, Min(0)] private int _shotsPerMode = 4;
        [SerializeField, Min(0f)] private float _modePause = 1.5f;
        [SerializeField, Min(0f)] private float _cockpitHold = 4f;
        [SerializeField, Min(0f)] private float _hatchHold = 2.5f;

        private IEnumerator Start()
        {
            while (true)
            {
                for (int i = 0; i < _waypoints.Length; i++)
                {
                    yield return WalkTo(_waypoints[i].position);
                }

                yield return Shoot(BossMode.Fire);
                yield return Shoot(BossMode.Water);
                _boss.SetMode(BossMode.Fire);
                yield return ShowHatches();
                yield return ShowCockpit();
            }
        }

        private IEnumerator WalkTo(Vector3 point)
        {
            float blockedTime = 0f;
            while (blockedTime < _blockedTimeout)
            {
                Vector3 offset = point - _boss.transform.position;
                offset.y = 0f;
                if (offset.magnitude < _arriveDistance)
                {
                    break;
                }

                blockedTime = _boss.IsBlocked ? blockedTime + Time.deltaTime : 0f;
                _boss.Move(offset.normalized);
                yield return null;
            }

            _boss.Stop();
            while (_boss.IsMoving)
            {
                yield return null;
            }
        }

        private IEnumerator Shoot(BossMode mode)
        {
            _boss.SetMode(mode);
            _boss.AimAt(_target.position);
            yield return new WaitForSeconds(_modePause);
            int shots = 0;
            while (shots < _shotsPerMode)
            {
                if (_boss.TryFire())
                {
                    shots++;
                }

                yield return null;
            }

            yield return new WaitForSeconds(_modePause);
            _boss.ClearAim();
        }

        private IEnumerator ShowHatches()
        {
            _boss.SetMissileHatches(true);
            yield return new WaitForSeconds(_hatchHold);
            _boss.SetMissileHatches(false);
            yield return new WaitForSeconds(_modePause);
        }

        private IEnumerator ShowCockpit()
        {
            _boss.OpenCockpit();
            while (!_boss.IsCockpitOpen)
            {
                yield return null;
            }

            yield return new WaitForSeconds(_cockpitHold);
            _boss.CloseCockpit();
            yield return null;
            while (_boss.IsCockpitBusy)
            {
                yield return null;
            }
        }
    }
}
