using System.Collections;
using UnityEngine;

namespace Tetriblox.Presentation.Game
{
    public interface ICameraEffectsService
    {
        void PlayShake(float duration, float magnitude);
        void PlayFlash(Color color, float duration);
        void PlayZoom(float magnitude, float duration);
        void PlayImpact(float punchMagnitude, float duration = 0.15f);
        void PlayPulse(float frequency, float duration = 0.5f);
    }

    public class CameraEffectsService : MonoBehaviour, ICameraEffectsService
    {
        public static CameraEffectsService? Instance { get; private set; }

        private Vector3 _originalPos;
        private Camera? _mainCamera;
        private Coroutine? _shakeCoroutine;
        private Coroutine? _zoomCoroutine;

        private void Awake()
        {
            Instance = this;
            _mainCamera = Camera.main;
            if (_mainCamera != null)
            {
                _originalPos = _mainCamera.transform.position;
            }
        }

        public void PlayShake(float duration, float magnitude)
        {
            if (_shakeCoroutine != null) StopCoroutine(_shakeCoroutine);
            _shakeCoroutine = StartCoroutine(ShakeCoroutine(duration, magnitude));
        }

        private IEnumerator ShakeCoroutine(float duration, float magnitude)
        {
            if (_mainCamera == null) yield break;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float pct = 1f - (elapsed / duration); // Dampen shake over time
                float x = Random.Range(-1f, 1f) * magnitude * pct;
                float y = Random.Range(-1f, 1f) * magnitude * pct;
                _mainCamera.transform.position = _originalPos + new Vector3(x, y, 0);
                yield return null;
            }
            _mainCamera.transform.position = _originalPos;
        }

        public void PlayFlash(Color color, float duration)
        {
            StartCoroutine(FlashCoroutine(color, duration));
        }

        private IEnumerator FlashCoroutine(Color color, float duration)
        {
            var canvas = GameObject.Find("Canvas");
            if (canvas == null) yield break;

            GameObject flashObj = new GameObject("FlashOverlay", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            flashObj.transform.SetParent(canvas.transform, false);
            var rt = flashObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            var img = flashObj.GetComponent<UnityEngine.UI.Image>();
            img.color = color;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                img.color = new Color(color.r, color.g, color.b, (1f - (elapsed / duration)) * 0.4f); // Cap max alpha to 0.4 for gameplay visibility
                yield return null;
            }
            Destroy(flashObj);
        }

        public void PlayZoom(float magnitude, float duration)
        {
            if (_zoomCoroutine != null) StopCoroutine(_zoomCoroutine);
            _zoomCoroutine = StartCoroutine(ZoomCoroutine(magnitude, duration));
        }

        private IEnumerator ZoomCoroutine(float magnitude, float duration)
        {
            if (_mainCamera == null) yield break;
            float originalSize = _mainCamera.orthographicSize;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float pct = elapsed / duration;
                float sizeOffset = Mathf.Sin(pct * Mathf.PI) * magnitude;
                _mainCamera.orthographicSize = originalSize - sizeOffset;
                yield return null;
            }
            _mainCamera.orthographicSize = originalSize;
        }

        public void PlayImpact(float punchMagnitude, float duration = 0.15f)
        {
            PlayZoom(punchMagnitude, duration);
            PlayShake(duration * 1.5f, punchMagnitude * 0.3f);
        }

        public void PlayPulse(float frequency, float duration = 0.5f)
        {
            StartCoroutine(PulseCoroutine(frequency, duration));
        }

        private IEnumerator PulseCoroutine(float frequency, float duration)
        {
            if (_mainCamera == null) yield break;
            float originalSize = _mainCamera.orthographicSize;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float pct = elapsed / duration;
                float sizeOffset = Mathf.Sin(pct * frequency * 2f * Mathf.PI) * 0.05f * (1f - pct);
                _mainCamera.orthographicSize = originalSize - sizeOffset;
                yield return null;
            }
            _mainCamera.orthographicSize = originalSize;
        }
    }
}
