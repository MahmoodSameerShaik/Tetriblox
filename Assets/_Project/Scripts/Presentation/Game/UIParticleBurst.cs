using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// UI-space equivalent of ParticleManager's world-space bursts (Image/RectTransform tweened
    /// via UIAnimation, not SpriteRenderer) - for ScreenSpaceOverlay screens like WorldMapPresenter
    /// where there's no clean world-position mapping to ParticleManager's camera-based particles.
    /// Fires rarely (level unlock/completion, not every frame), so unlike ParticleManager this
    /// doesn't need pooling.
    /// </summary>
    public static class UIParticleBurst
    {
        /// <summary>Spawns a burst of circular particles centered on `parent` (zero anchored offset), so the caller controls positioning simply by choosing which RectTransform to parent under.</summary>
        public static void Spawn(Transform parent, Color color, int count = 14, float speed = 90f, float size = 16f)
        {
            GameObject container = new GameObject("UIParticleBurst", typeof(RectTransform));
            container.transform.SetParent(parent, false);
            RectTransform containerRt = container.GetComponent<RectTransform>();
            containerRt.anchorMin = new Vector2(0.5f, 0.5f);
            containerRt.anchorMax = new Vector2(0.5f, 0.5f);
            containerRt.pivot = new Vector2(0.5f, 0.5f);
            containerRt.anchoredPosition = Vector2.zero;
            containerRt.sizeDelta = Vector2.zero;

            AnimationRunner runner = container.AddComponent<AnimationRunner>();
            runner.StartCoroutine(BurstRoutine(container, color, count, speed, size));
        }

        private static IEnumerator BurstRoutine(GameObject container, Color color, int count, float speed, float size)
        {
            var rects = new RectTransform[count];
            var images = new Image[count];
            var velocities = new Vector2[count];

            for (int i = 0; i < count; i++)
            {
                GameObject p = new GameObject($"P{i}", typeof(RectTransform), typeof(Image));
                p.transform.SetParent(container.transform, false);
                RectTransform rt = p.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(size, size);
                rects[i] = rt;

                Image img = p.GetComponent<Image>();
                img.sprite = UIDesignSystem.GetCircleSprite(32);
                img.color = color;
                images[i] = img;

                float angle = UnityEngine.Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float spd = speed * UnityEngine.Random.Range(0.6f, 1.4f);
                velocities[i] = new Vector2(Mathf.Cos(angle) * spd, Mathf.Sin(angle) * spd);
            }

            float duration = 0.7f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;

                for (int i = 0; i < count; i++)
                {
                    if (rects[i] == null) continue;
                    rects[i].anchoredPosition += velocities[i] * Time.deltaTime;
                    velocities[i] += Vector2.down * 70f * Time.deltaTime;
                    float scale = Mathf.Lerp(1f, 0f, UIAnimation.Evaluate(EasingType.EaseInCubic, t));
                    rects[i].localScale = Vector3.one * scale;
                    Color c = color;
                    c.a = Mathf.Lerp(color.a, 0f, t);
                    images[i].color = c;
                }
                yield return null;
            }

            if (container != null) Object.Destroy(container);
        }
    }
}
