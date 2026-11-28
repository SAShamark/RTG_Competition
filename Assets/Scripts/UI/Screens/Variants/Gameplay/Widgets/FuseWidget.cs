using System.Globalization;
using Gameplay.Entities.Interactive.Items;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Screens.Variants.Gameplay.Widgets
{
    public sealed class FuseWidget : MonoBehaviour
    {
        private const float TenthsPerSecond = 10f;
        private const string SecondsFormat = "0.0";

        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _ring;
        [SerializeField] private Image _fill;
        [SerializeField] private Image _glow;
        [SerializeField] private Text _seconds;
        [SerializeField] private Gradient _color = new();
        [SerializeField, Min(0f)] private float _fadeSpeed = 8f;
        [SerializeField, Min(0f)] private float _pulseScale = 0.12f;
        [SerializeField, Range(0f, 1f)] private float _glowAlpha = 0.85f;
        [SerializeField, Min(0f)] private float _warningShake = 3f;

        private FrostGrenadeLogic _grenade;
        private Vector2 _ringRest;
        private int _shownTenths = -1;

        public void Init(FrostGrenadeLogic grenade)
        {
            _grenade = grenade;
            _ringRest = _ring.anchoredPosition;
            _group.alpha = 0f;
            enabled = true;
        }

        private void Update()
        {
            bool isArmed = _grenade.IsArmed;
            _group.alpha = Mathf.MoveTowards(_group.alpha, isArmed ? 1f : 0f, _fadeSpeed * Time.deltaTime);
            if (!isArmed)
            {
                return;
            }

            float left = _grenade.FuseLeft;
            float pulse = _grenade.Pulse;
            Color color = _color.Evaluate(1f - left);
            _fill.fillAmount = left;
            _fill.color = color;
            _seconds.color = color;
            _glow.color = new Color(color.r, color.g, color.b, pulse * _glowAlpha);
            _ring.localScale = Vector3.one * (1f + _pulseScale * pulse);
            _ring.anchoredPosition = _ringRest + (_grenade.IsWarning ? Random.insideUnitCircle * _warningShake : Vector2.zero);

            int tenths = Mathf.CeilToInt(_grenade.SecondsLeft * TenthsPerSecond);
            if (tenths != _shownTenths)
            {
                _shownTenths = tenths;
                _seconds.text = (tenths / TenthsPerSecond).ToString(SecondsFormat, CultureInfo.InvariantCulture);
            }
        }
    }
}
