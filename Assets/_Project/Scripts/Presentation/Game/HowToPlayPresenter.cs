using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;
using Tetriblox.Services;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Always-available reference version of the tutorial content (TutorialContent.Steps),
    /// reachable any time from Settings/Main Menu - not gated, unlike TutorialPresenter.
    /// </summary>
    public class HowToPlayPresenter : MonoBehaviour
    {
        private ILocalizationService? _localizationService;

        /// <summary>Resolves through the real localization backend when available, falling back to
        /// the given English default if the service isn't resolved at all (never a blank label).</summary>
        private string GetString(string key, string fallback) => _localizationService?.GetString(key) ?? fallback;

        public static void Create(Transform parent, Font titleFont, Font bodyFont)
        {
            // Reuse an already-built instance under this same parent instead of rebuilding every open.
            Transform? existing = parent.Find("HowToPlayOverlay");
            if (existing != null)
            {
                existing.gameObject.SetActive(true);
                UIAnimation.PopIn(existing.GetComponent<RectTransform>(), 0.22f);
                return;
            }

            GameObject container = new GameObject("HowToPlayOverlay", typeof(RectTransform), typeof(Image));
            container.transform.SetParent(parent, false);
            RectTransform rt = container.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            container.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.09f, 0.96f);

            HowToPlayPresenter presenter = container.AddComponent<HowToPlayPresenter>();
            presenter.Init(titleFont, bodyFont);

            UIAnimation.PopIn(rt, 0.22f);
        }

        private void Init(Font titleFont, Font bodyFont)
        {
            _localizationService = FindFirstObjectByType<Bootstrapper>()?.Container.Resolve<ILocalizationService>();

            // Close button
            GameObject closeBtnObj = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            closeBtnObj.transform.SetParent(transform, false);
            RectTransform closeRt = closeBtnObj.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1, 1);
            closeRt.anchorMax = new Vector2(1, 1);
            closeRt.pivot = new Vector2(1, 1);
            closeRt.sizeDelta = new Vector2(80, 80);
            closeRt.anchoredPosition = new Vector2(-40, -40);
            Image closeImg = closeBtnObj.GetComponent<Image>();
            UIDesignSystem.StyleSecondaryCard(closeImg, false);
            closeImg.color = new Color(0.25f, 0.15f, 0.15f, 1f);
            GameObject closeTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            closeTxtObj.transform.SetParent(closeBtnObj.transform, false);
            Text closeTxt = closeTxtObj.GetComponent<Text>();
            closeTxt.text = "✕";
            closeTxt.font = titleFont;
            closeTxt.fontSize = 28;
            closeTxt.color = Color.white;
            closeTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform cTxtRt = closeTxtObj.GetComponent<RectTransform>();
            cTxtRt.anchorMin = Vector2.zero;
            cTxtRt.anchorMax = Vector2.one;
            cTxtRt.sizeDelta = Vector2.zero;
            closeBtnObj.GetComponent<Button>();
            TouchButtonJuice closeJuice = closeBtnObj.AddComponent<TouchButtonJuice>();
            closeJuice.OnPressed = () => { UIAnimation.RunNextFrame(this, () => gameObject.SetActive(false)); };

            // Title
            GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(transform, false);
            Text titleTxt = titleObj.GetComponent<Text>();
            titleTxt.text = GetString("howtoplay.title", "HOW TO PLAY");
            titleTxt.font = titleFont;
            titleTxt.fontSize = 54;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0, 420);
            titleRt.sizeDelta = new Vector2(800, 80);

            CreateScrollView(titleFont, bodyFont);
        }

        private void CreateScrollView(Font titleFont, Font bodyFont)
        {
            GameObject scrollObj = new GameObject("HowToPlayScrollView", typeof(RectTransform), typeof(ScrollRect));
            scrollObj.transform.SetParent(transform, false);
            RectTransform scrollRt = scrollObj.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0, 0);
            scrollRt.anchorMax = new Vector2(1, 1);
            scrollRt.pivot = new Vector2(0.5f, 0.5f);
            scrollRt.sizeDelta = new Vector2(-120, -320);
            scrollRt.anchoredPosition = new Vector2(0, -80);

            ScrollRect scroll = scrollObj.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;

            GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Mask), typeof(Image));
            viewport.transform.SetParent(scrollObj.transform, false);
            RectTransform viewRt = viewport.GetComponent<RectTransform>();
            viewRt.anchorMin = Vector2.zero;
            viewRt.anchorMax = Vector2.one;
            viewRt.sizeDelta = Vector2.zero;
            viewport.GetComponent<Image>().color = new Color(0, 0, 0, 0.01f);

            GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0, 1);
            contentRt.anchorMax = new Vector2(1, 1);
            contentRt.pivot = new Vector2(0.5f, 1);
            contentRt.sizeDelta = new Vector2(0, 0);
            contentRt.anchoredPosition = Vector2.zero;

            VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 24f;
            layout.padding = new RectOffset(20, 20, 20, 20);
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewRt;
            scroll.content = contentRt;

            foreach (TutorialContent.Step step in TutorialContent.Steps)
            {
                CreateStepCard(content.transform, step, titleFont, bodyFont);
            }
        }

        private void CreateStepCard(Transform parent, TutorialContent.Step step, Font titleFont, Font bodyFont)
        {
            GameObject card = new GameObject($"Card_{step.TitleKey}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            card.transform.SetParent(parent, false);
            card.GetComponent<LayoutElement>().preferredHeight = 140;
            UIDesignSystem.StyleSecondaryCard(card.GetComponent<Image>(), true);
            card.GetComponent<Image>().color = new Color(0.12f, 0.14f, 0.22f, 1f);

            GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(card.transform, false);
            Text titleTxt = titleObj.GetComponent<Text>();
            titleTxt.text = GetString(step.TitleKey, step.TitleKey);
            titleTxt.font = titleFont;
            titleTxt.fontSize = 26;
            titleTxt.color = UIDesignSystem.TextAccentCyanColor;
            titleTxt.alignment = TextAnchor.UpperLeft;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0, 1);
            titleRt.anchorMax = new Vector2(1, 1);
            titleRt.pivot = new Vector2(0.5f, 1);
            titleRt.anchoredPosition = new Vector2(0, -16);
            titleRt.sizeDelta = new Vector2(-40, 36);

            GameObject bodyObj = new GameObject("Body", typeof(RectTransform), typeof(Text));
            bodyObj.transform.SetParent(card.transform, false);
            Text bodyTxt = bodyObj.GetComponent<Text>();
            bodyTxt.text = GetString(step.BodyKey, step.BodyKey);
            bodyTxt.font = bodyFont;
            bodyTxt.fontSize = 20;
            bodyTxt.color = new Color(0.85f, 0.87f, 0.92f, 1f);
            bodyTxt.alignment = TextAnchor.UpperLeft;
            RectTransform bodyRt = bodyObj.GetComponent<RectTransform>();
            bodyRt.anchorMin = new Vector2(0, 0);
            bodyRt.anchorMax = new Vector2(1, 1);
            bodyRt.pivot = new Vector2(0.5f, 1);
            bodyRt.anchoredPosition = new Vector2(0, -58);
            bodyRt.sizeDelta = new Vector2(-40, -70);
        }
    }
}
