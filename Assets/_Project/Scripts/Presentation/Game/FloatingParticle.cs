using UnityEngine;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Lightweight ambient particle that slowly drifts upward, wraps when off-screen,
    /// and pulses its alpha. Used on world map and main menu backgrounds.
    /// </summary>
    public class FloatingParticle : MonoBehaviour
    {
        private RectTransform? _rt;
        private float _speed;
        private float _alphaSpeed;
        private float _alphaBase;
        private float _alphaRange;
        private float _timeOffset;
        private float _panelHeight;
        private float _panelWidth;
        private UnityEngine.UI.Image? _img;
        private Color _baseColor;

        public void Init(Color color, float panelWidth, float panelHeight, float speed = -1f)
        {
            _rt = GetComponent<RectTransform>();
            _img = GetComponent<UnityEngine.UI.Image>();
            _panelHeight = panelHeight;
            _panelWidth = panelWidth;
            _speed = speed < 0 ? Random.Range(18f, 45f) : speed;
            _alphaBase = Random.Range(0.15f, 0.45f);
            _alphaRange = Random.Range(0.08f, 0.22f);
            _alphaSpeed = Random.Range(0.6f, 1.8f);
            _timeOffset = Random.Range(0f, Mathf.PI * 2f);
            _baseColor = color;
            if (_img != null) _img.color = color;
        }

        private void Update()
        {
            if (_rt == null || _img == null) return;

            // Drift upward
            _rt.anchoredPosition += Vector2.up * _speed * Time.deltaTime;

            // Wrap to bottom when off top
            if (_rt.anchoredPosition.y > _panelHeight * 0.5f + 20f)
            {
                float newX = Random.Range(-_panelWidth * 0.45f, _panelWidth * 0.45f);
                _rt.anchoredPosition = new Vector2(newX, -_panelHeight * 0.5f - 10f);
            }

            // Alpha pulse
            float alpha = _alphaBase + Mathf.Sin(Time.time * _alphaSpeed + _timeOffset) * _alphaRange;
            Color c = _baseColor;
            c.a = Mathf.Clamp01(alpha);
            _img.color = c;
        }
    }
}
