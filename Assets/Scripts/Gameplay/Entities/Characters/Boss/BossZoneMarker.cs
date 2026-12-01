using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    public sealed class BossZoneMarker : MonoBehaviour
    {
        private static readonly int FadeId = Shader.PropertyToID("_Fade");

        [SerializeField] private Renderer _renderer;
        [SerializeField, Min(0.01f)] private float _appearTime = 0.45f;
        [SerializeField, Min(0f)] private float _holdTime = 3.6f;
        [SerializeField, Min(0.01f)] private float _fadeTime = 1.4f;

        private MaterialPropertyBlock _block;
        private float _age;

        private void Awake() => _block = new MaterialPropertyBlock();

        private void OnEnable()
        {
            _age = 0f;
            Apply();
        }

        private void Update()
        {
            _age += Time.deltaTime;
            Apply();
        }

        private void Apply()
        {
            float left = _appearTime + _holdTime + _fadeTime - _age;
            float fade = Mathf.Min(Mathf.Clamp01(_age / _appearTime), Mathf.Clamp01(left / _fadeTime));
            _block.SetFloat(FadeId, fade);
            _renderer.SetPropertyBlock(_block);
            _renderer.enabled = left > 0f;
        }
    }
}
