using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Tetriblox.Infrastructure.State;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Displays a polished loading/branding Canvas with spring logo animation, loading bar/spinner, and smooth fade transition to Main Menu.
    /// </summary>
    public class SplashPresenter : MonoBehaviour
    {
        private float _timer = 0f;
        private CanvasGroup? _canvasGroup;
        private Text? _loadingText;

        private void Start()
        {
            CreateUI();
        }

        private void Update()
        {
            _timer += Time.deltaTime;

            if (_loadingText != null)
            {
                int dots = (int)(_timer * 3f) % 4;
                _loadingText.text = "LOADING ADVANCED PUZZLE" + new string('.', dots);
            }

            // Fade out during the last 0.4 seconds (between 1.8s and 2.2s)
            if (_timer > 1.8f && _canvasGroup != null)
            {
                _canvasGroup.alpha = Mathf.Clamp01(1f - ((_timer - 1.8f) / 0.4f));
            }

            if (_timer >= 2.2f)
            {
                var bootstrapper = FindFirstObjectByType<Bootstrapper>();
                if (bootstrapper != null)
                {
                    var fsm = bootstrapper.Container.Resolve<IGameStateMachine>();
                    fsm.TransitionTo<MainMenuState>();
                }
                // Sprint 15: deliberately NOT wrapped in SceneTransition - this screen already
                // fades its own CanvasGroup.alpha to 0 over the preceding 0.4s (see Update() above),
                // so the transition is already smooth. Adding SceneTransition's own black-overlay
                // fade on top would double up and add ~0.35s of dead time to every app launch.
                SceneManager.LoadScene("MainMenu");
                enabled = false;
            }
        }

        private void CreateUI()
        {
            bool isPortrait = Screen.width < Screen.height;

            GameObject canvasObj = new GameObject("SplashCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = isPortrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            _canvasGroup = canvasObj.AddComponent<CanvasGroup>();

            // Dark background image with subtle warm tint
            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(canvasObj.transform, false);
            Image bg = bgObj.GetComponent<Image>();
            bg.color = new Color(0.07f, 0.07f, 0.10f, 1.0f);
            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.sizeDelta = Vector2.zero;

            Font titleFont = GetBestFont("Fonts/Outfit-Bold", "LegacyRuntime.ttf");
            Font bodyFont = GetBestFont("Fonts/Outfit-Regular", "LegacyRuntime.ttf");

            // Brand title "TETRIBLOX" in vibrant orange
            GameObject titleObj = new GameObject("BrandTitle", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(canvasObj.transform, false);
            Text titleText = titleObj.GetComponent<Text>();
            titleText.text = "TETRIBLOX";
            titleText.font = titleFont;
            titleText.fontSize = isPortrait ? 110 : 130;
            titleText.color = new Color(1.0f, 0.62f, 0.08f, 1.0f); // Bright Tetriblox Orange Token
            titleText.alignment = TextAnchor.MiddleCenter;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0, isPortrait ? 180 : 80);
            titleRt.sizeDelta = new Vector2(900, 220);

            // Trigger PopIn animation and attach breathing pulse
            UIAnimation.PopIn(titleRt, 0.45f);
            titleObj.AddComponent<SplashLogoPulse>();

            // Subtitle text
            GameObject subObj = new GameObject("SubtitleText", typeof(RectTransform), typeof(Text));
            subObj.transform.SetParent(canvasObj.transform, false);
            _loadingText = subObj.GetComponent<Text>();
            _loadingText.text = "LOADING ADVANCED PUZZLE...";
            _loadingText.font = bodyFont;
            _loadingText.fontSize = isPortrait ? 34 : 42;
            _loadingText.color = new Color(0.75f, 0.78f, 0.88f, 0.9f);
            _loadingText.alignment = TextAnchor.MiddleCenter;
            RectTransform subRt = subObj.GetComponent<RectTransform>();
            subRt.anchoredPosition = new Vector2(0, isPortrait ? -140 : -140);
            subRt.sizeDelta = new Vector2(800, 80);

            // Version / Sprint label
            GameObject verObj = new GameObject("VersionText", typeof(RectTransform), typeof(Text));
            verObj.transform.SetParent(canvasObj.transform, false);
            Text verText = verObj.GetComponent<Text>();
            // Reads PlayerSettings.bundleVersion at runtime so this never goes stale again.
            verText.text = $"v{Application.version}";
            verText.font = bodyFont;
            verText.fontSize = 24;
            verText.color = new Color(0.45f, 0.48f, 0.58f, 0.8f);
            verText.alignment = TextAnchor.MiddleCenter;
            RectTransform verRt = verObj.GetComponent<RectTransform>();
            verRt.anchorMin = new Vector2(0.5f, 0f);
            verRt.anchorMax = new Vector2(0.5f, 0f);
            verRt.pivot = new Vector2(0.5f, 0.5f);
            verRt.anchoredPosition = new Vector2(0, 60);
            verRt.sizeDelta = new Vector2(900, 50);
        }

        private Font GetBestFont(string customPath, string fallbackBuiltin)
        {
            Font f = Resources.Load<Font>(customPath);
            if (f != null) return f;

            f = (Font)Resources.GetBuiltinResource(typeof(Font), fallbackBuiltin);
            if (f != null) return f;

            f = (Font)Resources.GetBuiltinResource(typeof(Font), "Arial.ttf");
            if (f != null) return f;

            f = (Font)Resources.GetBuiltinResource(typeof(Font), "LegacyRuntime.ttf");
            if (f != null) return f;

            Font[] allFonts = Resources.FindObjectsOfTypeAll<Font>();
            if (allFonts != null && allFonts.Length > 0)
            {
                foreach (var font in allFonts)
                {
                    if (font != null && !string.IsNullOrEmpty(font.name)) return font;
                }
            }

            f = Font.CreateDynamicFontFromOSFont("Arial", 16);
            if (f != null) return f;

            string[] osNames = Font.GetOSInstalledFontNames();
            if (osNames != null && osNames.Length > 0)
            {
                f = Font.CreateDynamicFontFromOSFont(osNames[0], 16);
                if (f != null) return f;
            }

            return new Font();
        }
    }

    /// <summary>
    /// Helper component for subtle logo breathing animation on the splash screen.
    /// </summary>
    public class SplashLogoPulse : MonoBehaviour
    {
        private Vector3 _baseScale = Vector3.one;

        private void Start()
        {
            _baseScale = transform.localScale;
        }

        private void Update()
        {
            float wave = Mathf.Sin(Time.time * 3f);
            float scale = 1.0f + wave * 0.05f;
            transform.localScale = _baseScale * scale;
        }
    }
}
