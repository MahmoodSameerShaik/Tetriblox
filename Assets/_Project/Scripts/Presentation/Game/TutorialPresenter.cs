using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;
using Tetriblox.Services;
using Tetriblox.Services.Save;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// First-time-only gameplay walkthrough, gated by PlayerProgress.HasSeenTutorial. Steps
    /// through TutorialContent.Steps one at a time with Next/Skip, and marks the flag (+ saves)
    /// on dismissal so it never shows again.
    /// </summary>
    public class TutorialPresenter : MonoBehaviour
    {
        public static void ShowIfFirstTime(Transform parent, ISaveService saveService, Font titleFont, Font bodyFont)
        {
            if (saveService.CurrentSaveData.Progress.HasSeenTutorial) return;

            GameObject overlay = new GameObject("TutorialOverlay", typeof(RectTransform), typeof(Image), typeof(Canvas), typeof(GraphicRaycaster));
            overlay.transform.SetParent(parent, false);
            overlay.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.06f, 0.94f);

            Canvas canvas = overlay.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 150; // above SettingsPresenter (100) and gameplay overlays (20)

            RectTransform rt = overlay.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            TutorialPresenter presenter = overlay.AddComponent<TutorialPresenter>();
            presenter.Init(saveService, titleFont, bodyFont);
        }

        private ISaveService? _saveService;
        private ILocalizationService? _localizationService;
        private Font _titleFont = null!;
        private Font _bodyFont = null!;
        private int _stepIndex;
        private Text? _stepTitleText;
        private Text? _stepBodyText;
        private Text? _progressText;
        private Text? _nextBtnLabel;

        private void Init(ISaveService saveService, Font titleFont, Font bodyFont)
        {
            _saveService = saveService;
            _localizationService = FindFirstObjectByType<Bootstrapper>()?.Container.Resolve<ILocalizationService>();
            _titleFont = titleFont;
            _bodyFont = bodyFont;
            BuildUI();
            ShowStep(0);
        }

        private void BuildUI()
        {
            GameObject box = new GameObject("Box", typeof(RectTransform), typeof(Image));
            box.transform.SetParent(transform, false);
            UIDesignSystem.StylePrimaryCard(box.GetComponent<Image>());
            RectTransform boxRt = box.GetComponent<RectTransform>();
            boxRt.sizeDelta = new Vector2(700, 520);
            UIAnimation.PopIn(boxRt, 0.35f);

            // Skip button, top-right corner
            GameObject skipBtn = new GameObject("SkipBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            skipBtn.transform.SetParent(box.transform, false);
            RectTransform skipRt = skipBtn.GetComponent<RectTransform>();
            skipRt.anchorMin = new Vector2(1, 1);
            skipRt.anchorMax = new Vector2(1, 1);
            skipRt.pivot = new Vector2(1, 1);
            skipRt.sizeDelta = new Vector2(160, 56);
            skipRt.anchoredPosition = new Vector2(-30, -30);
            UIDesignSystem.StyleSecondaryCard(skipBtn.GetComponent<Image>(), false);
            GameObject skipTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            skipTxtObj.transform.SetParent(skipBtn.transform, false);
            Text skipTxt = skipTxtObj.GetComponent<Text>();
            skipTxt.text = GetString("tutorial.skip", "Skip");
            skipTxt.font = _bodyFont;
            skipTxt.fontSize = 20;
            skipTxt.color = new Color(0.7f, 0.73f, 0.82f, 1f);
            skipTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform skipTxtRt = skipTxtObj.GetComponent<RectTransform>();
            skipTxtRt.anchorMin = Vector2.zero;
            skipTxtRt.anchorMax = Vector2.one;
            skipTxtRt.sizeDelta = Vector2.zero;
            TouchButtonJuice skipJuice = skipBtn.AddComponent<TouchButtonJuice>();
            skipJuice.OnPressed = Dismiss;

            // Step title
            GameObject titleObj = new GameObject("StepTitle", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(box.transform, false);
            _stepTitleText = titleObj.GetComponent<Text>();
            _stepTitleText.font = _titleFont;
            _stepTitleText.fontSize = 40;
            _stepTitleText.color = UIDesignSystem.TextAccentCyanColor;
            _stepTitleText.alignment = TextAnchor.MiddleCenter;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0, 170);
            titleRt.sizeDelta = new Vector2(560, 70);

            // Step body
            GameObject bodyObj = new GameObject("StepBody", typeof(RectTransform), typeof(Text));
            bodyObj.transform.SetParent(box.transform, false);
            _stepBodyText = bodyObj.GetComponent<Text>();
            _stepBodyText.font = _bodyFont;
            _stepBodyText.fontSize = 26;
            _stepBodyText.color = Color.white;
            _stepBodyText.alignment = TextAnchor.MiddleCenter;
            RectTransform bodyRt = bodyObj.GetComponent<RectTransform>();
            bodyRt.anchoredPosition = new Vector2(0, 50);
            bodyRt.sizeDelta = new Vector2(580, 180);

            // Progress indicator ("Step X / N")
            GameObject progressObj = new GameObject("ProgressText", typeof(RectTransform), typeof(Text));
            progressObj.transform.SetParent(box.transform, false);
            _progressText = progressObj.GetComponent<Text>();
            _progressText.font = _bodyFont;
            _progressText.fontSize = 20;
            _progressText.color = new Color(0.6f, 0.63f, 0.72f, 0.9f);
            _progressText.alignment = TextAnchor.MiddleCenter;
            RectTransform progressRt = progressObj.GetComponent<RectTransform>();
            progressRt.anchoredPosition = new Vector2(0, -80);
            progressRt.sizeDelta = new Vector2(400, 40);

            // Next / Got It button
            GameObject nextBtn = new GameObject("NextBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            nextBtn.transform.SetParent(box.transform, false);
            RectTransform nextRt = nextBtn.GetComponent<RectTransform>();
            nextRt.anchoredPosition = new Vector2(0, -180);
            nextRt.sizeDelta = new Vector2(320, 84);
            UIDesignSystem.StyleButton(nextBtn.GetComponent<Image>(), new Color(0.13f, 0.77f, 0.37f, 1f));
            GameObject nextTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            nextTxtObj.transform.SetParent(nextBtn.transform, false);
            _nextBtnLabel = nextTxtObj.GetComponent<Text>();
            _nextBtnLabel.font = _titleFont;
            _nextBtnLabel.fontSize = 24;
            _nextBtnLabel.color = Color.white;
            _nextBtnLabel.alignment = TextAnchor.MiddleCenter;
            RectTransform nextTxtRt = nextTxtObj.GetComponent<RectTransform>();
            nextTxtRt.anchorMin = Vector2.zero;
            nextTxtRt.anchorMax = Vector2.one;
            nextTxtRt.sizeDelta = Vector2.zero;
            TouchButtonJuice nextJuice = nextBtn.AddComponent<TouchButtonJuice>();
            nextJuice.OnPressed = Advance;
        }

        /// <summary>Resolves through the real localization backend when available, falling back to
        /// the given English default if the service isn't resolved at all (never a blank label).</summary>
        private string GetString(string key, string fallback) => _localizationService?.GetString(key) ?? fallback;

        private void ShowStep(int index)
        {
            _stepIndex = index;
            TutorialContent.Step step = TutorialContent.Steps[index];
            if (_stepTitleText != null) _stepTitleText.text = GetString(step.TitleKey, step.TitleKey);
            if (_stepBodyText != null) _stepBodyText.text = GetString(step.BodyKey, step.BodyKey);
            if (_progressText != null) _progressText.text = $"{GetString("tutorial.step_label", "Step")} {index + 1} / {TutorialContent.Steps.Length}";
            if (_nextBtnLabel != null) _nextBtnLabel.text = index == TutorialContent.Steps.Length - 1 ? GetString("tutorial.got_it", "Got It!") : GetString("tutorial.next", "Next");
        }

        private void Advance()
        {
            if (_stepIndex >= TutorialContent.Steps.Length - 1)
            {
                Dismiss();
                return;
            }
            ShowStep(_stepIndex + 1);
        }

        private void Dismiss()
        {
            if (_saveService != null)
            {
                _saveService.CurrentSaveData.Progress.HasSeenTutorial = true;
                _saveService.Save();
            }
            Destroy(gameObject);
        }
    }
}
