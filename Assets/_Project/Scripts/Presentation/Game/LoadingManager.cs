using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Async scene loading with a progress bar overlay, a minimum display duration, and fade
    /// in/out - an additive alternative to SceneTransition's synchronous SceneManager.LoadScene
    /// for heavier scene loads. Reuses the same black-fade-overlay technique SceneTransition
    /// already uses rather than inventing a separate visual language; SceneTransition itself is
    /// untouched and still used everywhere else.
    /// </summary>
    public class LoadingManager : MonoBehaviour
    {
        private static LoadingManager? _instance;

        public static LoadingManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject obj = new GameObject("LoadingManager");
                    DontDestroyOnLoad(obj);
                    _instance = obj.AddComponent<LoadingManager>();
                }
                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// Loads a scene asynchronously behind a fade-to-black + progress bar, holding the loading
        /// screen up for at least <paramref name="minDisplayDuration"/> seconds so a fast load
        /// doesn't flash the bar for a single frame.
        /// </summary>
        public static void LoadSceneAsync(string sceneName, float minDisplayDuration = 0.6f, float fadeDuration = 0.3f)
        {
            Instance.StartCoroutine(Instance.DoAsyncLoad(sceneName, minDisplayDuration, fadeDuration));
        }

        private IEnumerator DoAsyncLoad(string sceneName, float minDisplayDuration, float fadeDuration)
        {
            GameObject canvasObj = new GameObject("LoadingCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(canvasObj);
            Canvas c = canvasObj.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 999;

            GameObject overlayObj = new GameObject("BlackOverlay", typeof(RectTransform), typeof(Image));
            overlayObj.transform.SetParent(canvasObj.transform, false);
            Image img = overlayObj.GetComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            RectTransform rt = overlayObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            // Progress bar (hidden until the fade-to-black finishes)
            const float barWidth = 500f;
            GameObject barBgObj = new GameObject("ProgressBarBg", typeof(RectTransform), typeof(Image));
            barBgObj.transform.SetParent(canvasObj.transform, false);
            RectTransform barBgRt = barBgObj.GetComponent<RectTransform>();
            barBgRt.anchorMin = new Vector2(0.5f, 0f);
            barBgRt.anchorMax = new Vector2(0.5f, 0f);
            barBgRt.pivot = new Vector2(0.5f, 0f);
            barBgRt.anchoredPosition = new Vector2(0, 120);
            barBgRt.sizeDelta = new Vector2(barWidth, 16);
            barBgObj.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.15f);
            barBgObj.SetActive(false);

            GameObject barFillObj = new GameObject("ProgressBarFill", typeof(RectTransform), typeof(Image));
            barFillObj.transform.SetParent(barBgObj.transform, false);
            RectTransform barFillRt = barFillObj.GetComponent<RectTransform>();
            barFillRt.anchorMin = new Vector2(0f, 0f);
            barFillRt.anchorMax = new Vector2(0f, 1f);
            barFillRt.pivot = new Vector2(0f, 0.5f);
            barFillRt.anchoredPosition = Vector2.zero;
            barFillRt.sizeDelta = new Vector2(0f, 0f);
            barFillObj.GetComponent<Image>().color = new Color(1f, 0.62f, 0.08f, 1f); // Tetriblox orange

            // Fade to black
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                img.color = new Color(0f, 0f, 0f, Mathf.Clamp01(elapsed / fadeDuration));
                yield return null;
            }
            img.color = new Color(0f, 0f, 0f, 1f);
            barBgObj.SetActive(true);

            float loadStartTime = Time.unscaledTime;

            AsyncOperation? op = SceneManager.LoadSceneAsync(sceneName);
            if (op == null)
            {
                Destroy(canvasObj);
                yield break;
            }
            op.allowSceneActivation = false;

            // Unity reports progress 0..0.9 during the actual load, then holds at 0.9 until
            // activation is allowed - map that range to a full 0..1 bar.
            while (op.progress < 0.9f)
            {
                float pct = Mathf.Clamp01(op.progress / 0.9f);
                barFillRt.sizeDelta = new Vector2(barWidth * pct, 0f);
                yield return null;
            }
            barFillRt.sizeDelta = new Vector2(barWidth, 0f);

            float remaining = minDisplayDuration - (Time.unscaledTime - loadStartTime);
            if (remaining > 0f)
            {
                yield return new WaitForSecondsRealtime(remaining);
            }

            op.allowSceneActivation = true;
            yield return op;

            // Fade back in
            elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                img.color = new Color(0f, 0f, 0f, Mathf.Clamp01(1f - elapsed / fadeDuration));
                yield return null;
            }

            Destroy(canvasObj);
        }
    }
}
