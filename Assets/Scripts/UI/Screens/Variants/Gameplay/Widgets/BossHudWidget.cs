using System;
using System.Globalization;
using Services;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Screens.Variants.Gameplay.Widgets
{
    [Serializable]
    public sealed class BossHudModeLook
    {
        [SerializeField] private Sprite _modeIcon;
        [SerializeField] private Sprite _primaryIcon;
        [SerializeField] private Sprite _secondaryIcon;
        [SerializeField] private Sprite _primaryKey;
        [SerializeField] private Sprite _secondaryKey;
        [SerializeField] private Gradient _gauge = new();
        [SerializeField] private Color _accent = Color.white;

        public Sprite ModeIcon => _modeIcon;
        public Sprite PrimaryIcon => _primaryIcon;
        public Sprite SecondaryIcon => _secondaryIcon;
        public Sprite PrimaryKey => _primaryKey;
        public Sprite SecondaryKey => _secondaryKey;
        public Gradient Gauge => _gauge;
        public Color Accent => _accent;
    }

    public sealed class BossHudWidget : MonoBehaviour
    {
        private const float FullCircle = Mathf.PI * 2f;
        private const float TenthsPerSecond = 10f;
        private const string SecondsFormat = "0.0";

        [SerializeField] private CanvasGroup _group;
        [SerializeField] private CanvasGroup _frame;
        [SerializeField] private BossHudModeLook _fire = new();
        [SerializeField] private BossHudModeLook _water = new();

        [Header("Mode")]
        [SerializeField] private Image _modeRing;
        [SerializeField] private Image _modeIcon;

        [Header("Primary")]
        [SerializeField] private Image _primaryIcon;
        [SerializeField] private Image _primaryFrame;
        [SerializeField] private Image _primaryKey;
        [SerializeField, Range(0f, 1f)] private float _warnLevel = 0.75f;

        [Header("Secondary")]
        [SerializeField] private Image _secondaryIcon;
        [SerializeField] private Image _secondaryFrame;
        [SerializeField] private Image _secondaryKey;
        [SerializeField] private Text _secondaryTime;

        [Header("Look")]
        [SerializeField] private Color _lockedColor = new(1f, 0.2f, 0.12f);
        [SerializeField] private Color _idleColor = Color.white;
        [SerializeField] private Color _dimmedColor = new(0.45f, 0.45f, 0.45f);
        [SerializeField, Min(0f)] private float _fadeSpeed = 6f;
        [SerializeField, Min(0f)] private float _blinkFrequency = 3f;
        [SerializeField, Range(0f, 1f)] private float _warnWhiten = 0.5f;

        [Header("Mode change")]
        [SerializeField, Min(0.01f)] private float _changeTime = 0.4f;
        [SerializeField, Range(0f, 1f)] private float _changeShrink = 0.45f;
        [SerializeField, Min(0f)] private float _changeOvershoot = 2.2f;
        [SerializeField, Min(0.01f)] private float _levelSmoothTime = 0.12f;

        private BossHudModeLook _look;
        private Color _accentFrom;
        private bool _isShown;
        private bool _isLocked;
        private float _level;
        private float _shownLevel;
        private float _levelVelocity;
        private float _change = 1f;
        private int _shownTenths = -1;

        private void Awake()
        {
            _group.alpha = 0f;
            _frame.alpha = 0f;
            Apply(_fire);
            _accentFrom = _fire.Accent;
        }

        public void Show(bool isShown) => _isShown = isShown;

        public void SetGauge(bool isFire, float level, bool isLocked)
        {
            BossHudModeLook look = isFire ? _fire : _water;
            if (look != _look)
            {
                _accentFrom = _look.Accent;
                _change = 0f;
                Apply(look);
            }

            _level = level;
            _isLocked = isLocked;
            _primaryIcon.color = isLocked ? _dimmedColor : _idleColor;
        }

        public void SetModeSwitch(float progress) => _modeRing.fillAmount = progress;

        public void SetReload(float progress, float secondsLeft)
        {
            bool isReady = progress >= 1f;
            _secondaryFrame.fillAmount = progress;
            _secondaryIcon.color = isReady ? _idleColor : _dimmedColor;
            int tenths = isReady ? 0 : Mathf.CeilToInt(secondsLeft * TenthsPerSecond);
            if (tenths != _shownTenths)
            {
                _shownTenths = tenths;
                _secondaryTime.text = isReady ? string.Empty : (tenths / TenthsPerSecond).ToString(SecondsFormat, CultureInfo.InvariantCulture);
            }
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _group.alpha = Mathf.MoveTowards(_group.alpha, _isShown ? 1f : 0f, _fadeSpeed * deltaTime);
            _frame.alpha = _group.alpha;
            _change = Mathf.MoveTowards(_change, 1f, deltaTime / _changeTime);
            _shownLevel = Mathf.SmoothDamp(_shownLevel, _level, ref _levelVelocity, _levelSmoothTime, Mathf.Infinity, deltaTime);

            float blink = 0.5f + 0.5f * Mathf.Sin(Time.time * _blinkFrequency * FullCircle);
            float warning = _isLocked ? blink : Mathf.InverseLerp(_warnLevel, 1f, _shownLevel) * blink;
            Color accent = Color.Lerp(_accentFrom, _look.Accent, _change);
            _modeRing.color = accent;
            _secondaryFrame.color = accent;
            Color gauge = Color.Lerp(_look.Gauge.Evaluate(_shownLevel), _idleColor, warning * _warnWhiten);
            _primaryFrame.color = _isLocked ? Color.Lerp(_lockedColor, _idleColor, blink) : gauge;
            _primaryFrame.fillAmount = _shownLevel;

            Vector3 pop = Vector3.one * Mathf.LerpUnclamped(1f - _changeShrink, 1f, Easing.OutBack(_change, _changeOvershoot));
            _modeIcon.rectTransform.localScale = pop;
            _primaryIcon.rectTransform.localScale = pop;
            _secondaryIcon.rectTransform.localScale = pop;
        }

        private void Apply(BossHudModeLook look)
        {
            _look = look;
            _modeIcon.sprite = look.ModeIcon;
            _primaryIcon.sprite = look.PrimaryIcon;
            _secondaryIcon.sprite = look.SecondaryIcon;
            _primaryKey.sprite = look.PrimaryKey;
            _secondaryKey.sprite = look.SecondaryKey;
        }
    }
}
