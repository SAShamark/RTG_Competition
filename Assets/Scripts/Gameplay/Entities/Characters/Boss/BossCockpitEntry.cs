using System;
using Gameplay.Entities.Characters.Player;
using Gameplay.Entities.Interactive;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    public sealed class BossCockpitEntry : Interactable
    {
        [SerializeField] private BossMechControl _boss;
        [SerializeField] private string _hint = "Сісти в робота";

        public bool IsOccupied { get; set; }
        public override bool CanInteract => _boss.IsCockpitOpen && !IsOccupied;
        public override HandGesture Gesture => HandGesture.Grab;

        public event Action Requested;

        public override string GetHint(Transform interactor) => _hint;

        protected override void OnInteract(Transform interactor) => Requested?.Invoke();
    }
}
