using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Provides a smooth fade-to-black scene transition.
    /// Creates a temporary full-screen overlay, fades to black, loads the scene, then fades back in.
    /// Call SceneTransition.LoadScene() instead of SceneManager.LoadScene() for premium transitions.
    /// </summary>
    public class SceneTransition : MonoBehaviour
    {
        private static SceneTransition? _instance;

        public static SceneTransition Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject obj = new GameObject("SceneTransition");
                    DontDestroyOnLoad(obj);
                    _instance = obj.AddComponent<SceneTransition>();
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
        /// Fades to black then loads the specified scene.
        /// </summary>
        public static void LoadScene(string sceneName, float fadeDuration = 0.35f)
        {
            Instance.StartCoroutine(Instance.DoTransition(sceneName, fadeDuration));
        }

        private IEnumerator DoTransition(string sceneName, float fadeDuration)
        {
            // Create overlay canvas
            GameObject canvasObj = new GameObject("TransitionCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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

            // Fade to black
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                img.color = new Color(0f, 0f, 0f, Mathf.Clamp01(elapsed / fadeDuration));
                yield return null;
            }
            img.color = new Color(0f, 0f, 0f, 1f);

            // Load scene
            SceneManager.LoadScene(sceneName);
            yield return null; // wait one frame for scene to initialize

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
