using System;
using System.Collections;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;
using Tetriblox.Services;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Replaces default Unity button feel with juicy mobile touch interaction:
    /// scale-down press feedback, release spring easing, brief color/glow flash,
    /// audio triggers, haptic selection, disabled state, and hover scale (editor).
    /// </summary>
    public class TouchButtonJuice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
                                    IPointerExitHandler, IPointerEnterHandler
    {
        public bool EnableLongPressRepeat = false;
        public float RepeatDelay = 0.22f;
        public float RepeatInterval = 0.08f;

        /// <summary>When true, button appears dimmed and ignores all interactions.</summary>
        public bool IsDisabled = false;

        public Action? OnPressed;
        public Action? OnRepeated;

        private bool _isPressed = false;
        private Coroutine? _scaleTween;
        private Coroutine? _repeatRoutine;
        private Image? _buttonImage;
        private Color _originalColor;
        private IAudioService? _audioService;
        private IHapticsService? _hapticsService;

        private void Awake()
        {
            _buttonImage = GetComponent<Image>();
            if (_buttonImage != null) _originalColor = _buttonImage.color;

            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            if (bootstrapper != null)
            {
                _audioService   = bootstrapper.Container.Resolve<IAudioService>();
                _hapticsService = bootstrapper.Container.Resolve<IHapticsService>();
            }

            ApplyDisabledVisuals();
        }

        private void ApplyDisabledVisuals()
        {
            if (_buttonImage == null) return;
            if (IsDisabled)
            {
                Color c = _originalColor;
                c.a = 0.38f;
                _buttonImage.color = c;
            }
            else
            {
                _buttonImage.color = _originalColor;
            }
        }

        public void SetDisabled(bool disabled)
        {
            IsDisabled = disabled;
            ApplyDisabledVisuals();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (IsDisabled) return;
            // Subtle hover scale (useful in Editor / desktop)
            if (_scaleTween != null) StopCoroutine(_scaleTween);
            if (gameObject.activeInHierarchy)
            {
                _scaleTween = StartCoroutine(UIAnimation.TweenScale(transform, transform.localScale, Vector3.one * 1.05f, 0.12f, EasingType.EaseOutCubic));
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsDisabled) return;
            _isPressed = true;
            _audioService?.PlayButton();
            _hapticsService?.VibrateSelection();

            if (_buttonImage != null)
                _buttonImage.color = Color.Lerp(_originalColor, UIDesignSystem.GlowColor, 0.4f);

            if (_scaleTween != null) StopCoroutine(_scaleTween);
            if (gameObject.activeInHierarchy)
            {
                _scaleTween = StartCoroutine(UIAnimation.TweenScale(transform, transform.localScale, Vector3.one * 0.87f, 0.08f, EasingType.EaseOutCubic));
            }

            if (EnableLongPressRepeat && gameObject.activeInHierarchy)
            {
                if (_repeatRoutine != null) StopCoroutine(_repeatRoutine);
                _repeatRoutine = StartCoroutine(LongPressLoop());
            }

            // Fires last: OnPressed may deactivate or destroy this GameObject (e.g. a popup's
            // close button) - nothing after this point may assume the object is still alive.
            OnPressed?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ReleaseButton();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_isPressed) ReleaseButton();
            else
            {
                // Return from hover scale
                if (_scaleTween != null) StopCoroutine(_scaleTween);
                if (gameObject.activeInHierarchy)
                {
                    _scaleTween = StartCoroutine(UIAnimation.TweenScale(transform, transform.localScale, Vector3.one, 0.18f, EasingType.EaseOutCubic));
                }
            }
        }

        private void ReleaseButton()
        {
            if (!_isPressed) return;
            _isPressed = false;

            if (_buttonImage != null) _buttonImage.color = _originalColor;

            if (_scaleTween != null) StopCoroutine(_scaleTween);
            if (gameObject.activeInHierarchy)
            {
                _scaleTween = StartCoroutine(UIAnimation.TweenScale(transform, transform.localScale, Vector3.one, 0.25f, EasingType.Spring));
            }

            if (_repeatRoutine != null)
            {
                StopCoroutine(_repeatRoutine);
                _repeatRoutine = null;
            }
        }

        private IEnumerator LongPressLoop()
        {
            yield return new WaitForSeconds(RepeatDelay);
            while (_isPressed)
            {
                OnRepeated?.Invoke();
                yield return new WaitForSeconds(RepeatInterval);
            }
        }
    }
}
