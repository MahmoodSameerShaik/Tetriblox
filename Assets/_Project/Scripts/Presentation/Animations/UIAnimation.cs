using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Tetriblox.Presentation.Animations
{
    /// <summary>
    /// Easing types supported by the UIAnimation engine.
    /// Eliminates linear feel across menus, popups, numbers, and gameplay juice.
    /// </summary>
    public enum EasingType
    {
        Linear,
        EaseOutQuad,
        EaseInOutQuad,
        EaseInCubic,
        EaseOutCubic,
        EaseOutBack,
        ElasticOut,
        Spring
    }

    /// <summary>
    /// Static animation engine providing easing formulas and lightweight coroutine tweens
    /// without relying on third-party plugins.
    /// </summary>
    public static class UIAnimation
    {
        /// <summary>
        /// Accessibility: when true, every tween below collapses to its end state instantly
        /// instead of animating. Set once from PlayerSettings.ReducedMotion at boot/settings
        /// change rather than threading a flag through every call site.
        /// </summary>
        public static bool ReducedMotion = false;

        #region Easing Evaluation
        public static float Evaluate(EasingType easing, float t)
        {
            t = Mathf.Clamp01(t);
            switch (easing)
            {
                case EasingType.Linear:
                    return t;
                case EasingType.EaseOutQuad:
                    return 1f - (1f - t) * (1f - t);
                case EasingType.EaseInOutQuad:
                    return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
                case EasingType.EaseInCubic:
                    return t * t * t;
                case EasingType.EaseOutCubic:
                    return 1f - Mathf.Pow(1f - t, 3f);
                case EasingType.EaseOutBack:
                    const float c1 = 1.70158f;
                    const float c3 = c1 + 1f;
                    return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
                case EasingType.ElasticOut:
                    if (t <= 0f) return 0f;
                    if (t >= 1f) return 1f;
                    return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * (2f * Mathf.PI) / 3f) + 1f;
                case EasingType.Spring:
                    // Dampened harmonic oscillator spring curve
                    return 1f - Mathf.Exp(-6f * t) * Mathf.Cos(2f * Mathf.PI * 2.5f * t);
                default:
                    return t;
            }
        }
        #endregion

        #region Reusable Coroutine Tweens
        /// <summary>
        /// Instantly starts a spring/back scale pop-in animation on any Transform/RectTransform.
        /// </summary>
        public static Coroutine? PopIn(Transform target, float duration = 0.35f, float startScale = 0.6f)
        {
            if (target == null || target.gameObject == null) return null;
            MonoBehaviour? runner = target.GetComponent<MonoBehaviour>();
            if (runner == null)
            {
                runner = target.gameObject.AddComponent<AnimationRunner>();
            }
            return runner.StartCoroutine(TweenScale(target, Vector3.one * startScale, Vector3.one, duration, EasingType.EaseOutBack));
        }

        /// <summary>
        /// Tweens a transform's localScale from startScale to endScale over duration using specified easing.
        /// </summary>
        public static IEnumerator TweenScale(Transform target, Vector3 startScale, Vector3 endScale, float duration, EasingType easing = EasingType.EaseOutBack, Action? onComplete = null)
        {
            if (target == null) yield break;
            if (ReducedMotion) duration = 0f;
            target.localScale = startScale;

            if (duration <= 0f)
            {
                target.localScale = endScale;
                onComplete?.Invoke();
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (target == null) yield break;
                elapsed += Time.deltaTime;
                float t = Evaluate(easing, elapsed / duration);
                target.localScale = Vector3.LerpUnclamped(startScale, endScale, t);
                yield return null;
            }

            if (target != null) target.localScale = endScale;
            onComplete?.Invoke();
        }

        /// <summary>
        /// Tweens a RectTransform's anchoredPosition over time.
        /// </summary>
        public static IEnumerator TweenPosition(RectTransform target, Vector2 startPos, Vector2 endPos, float duration, EasingType easing = EasingType.EaseOutCubic, Action? onComplete = null)
        {
            if (target == null) yield break;
            if (ReducedMotion) duration = 0f;
            target.anchoredPosition = startPos;

            if (duration <= 0f)
            {
                target.anchoredPosition = endPos;
                onComplete?.Invoke();
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (target == null) yield break;
                elapsed += Time.deltaTime;
                float t = Evaluate(easing, elapsed / duration);
                target.anchoredPosition = Vector2.LerpUnclamped(startPos, endPos, t);
                yield return null;
            }

            if (target != null) target.anchoredPosition = endPos;
            onComplete?.Invoke();
        }

        /// <summary>
        /// Tweens a CanvasGroup opacity from startAlpha to endAlpha.
        /// </summary>
        public static IEnumerator TweenAlpha(CanvasGroup target, float startAlpha, float endAlpha, float duration, EasingType easing = EasingType.EaseInOutQuad, Action? onComplete = null)
        {
            if (target == null) yield break;
            if (ReducedMotion) duration = 0f;
            target.alpha = startAlpha;

            if (duration <= 0f)
            {
                target.alpha = endAlpha;
                onComplete?.Invoke();
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (target == null) yield break;
                elapsed += Time.deltaTime;
                float t = Evaluate(easing, elapsed / duration);
                target.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
                yield return null;
            }

            if (target != null) target.alpha = endAlpha;
            onComplete?.Invoke();
        }

        /// <summary>
        /// Animates a number count-up on a UI Text component (used on Victory screen and stats).
        /// </summary>
        public static IEnumerator CountUpNumber(Text target, int startVal, int endVal, float duration, string prefix = "", string suffix = "", Action? onComplete = null)
        {
            if (target == null) yield break;
            if (ReducedMotion) duration = 0f;

            if (duration <= 0f || startVal == endVal)
            {
                target.text = $"{prefix}{endVal:N0}{suffix}";
                onComplete?.Invoke();
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (target == null) yield break;
                elapsed += Time.deltaTime;
                float t = Evaluate(EasingType.EaseOutCubic, elapsed / duration);
                int current = Mathf.RoundToInt(Mathf.Lerp(startVal, endVal, t));
                target.text = $"{prefix}{current:N0}{suffix}";
                yield return null;
            }

            if (target != null) target.text = $"{prefix}{endVal:N0}{suffix}";
            onComplete?.Invoke();
        }

        /// <summary>
        /// Applies a screen/rect shake impulse (used for line clear juice).
        /// </summary>
        public static IEnumerator ShakeRect(Transform target, float duration, float magnitude)
        {
            if (target == null) yield break;
            if (ReducedMotion) duration = 0f;
            Vector3 originalPos = target.localPosition;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (target == null) yield break;
                elapsed += Time.deltaTime;
                float damper = 1f - Mathf.Clamp01(elapsed / duration);
                float offsetX = UnityEngine.Random.Range(-1f, 1f) * magnitude * damper;
                float offsetY = UnityEngine.Random.Range(-1f, 1f) * magnitude * damper;
                target.localPosition = originalPos + new Vector3(offsetX, offsetY, 0f);
                yield return null;
            }

            if (target != null) target.localPosition = originalPos;
        }

        /// <summary>
        /// Runs <paramref name="action"/> one frame later instead of immediately. Use this to defer
        /// a synchronous GameObject deactivate/destroy out of the same event-handler frame that
        /// triggered it (e.g. a popup's own close button, via TouchButtonJuice.OnPressed) - Unity's
        /// Button/EventSystem internals don't handle their own click target disappearing mid-click
        /// cleanly, which otherwise manifests as a NullReferenceException or a "Coroutine couldn't
        /// be started because the game object is inactive" warning.
        /// </summary>
        public static Coroutine? RunNextFrame(MonoBehaviour owner, Action action)
        {
            if (owner == null || !owner.gameObject.activeInHierarchy) return null;
            return owner.StartCoroutine(RunNextFrameRoutine(action));
        }

        private static IEnumerator RunNextFrameRoutine(Action action)
        {
            yield return null;
            action?.Invoke();
        }
        #endregion
    }

    /// <summary>
    /// Internal MonoBehaviour helper to run coroutines on UI GameObjects that lack a script component.
    /// </summary>
    public class AnimationRunner : MonoBehaviour { }
}
