using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Shared placeholder overlay for both Privacy Policy and Terms of Service, reachable from
    /// Settings. The actual document lives at a URL sourced from RemoteConfigManager (defaulting
    /// to a clearly-marked placeholder) so the real link can be dropped in without a code change -
    /// the body text here is a stand-in until that real document is published.
    /// </summary>
    public class LegalPresenter : MonoBehaviour
    {
        public static void Create(Transform parent, string title, string url, Font titleFont, Font bodyFont)
        {
            string overlayName = $"LegalOverlay_{title.Replace(" ", "")}";
            Transform? existing = parent.Find(overlayName);
            if (existing != null)
            {
                existing.gameObject.SetActive(true);
                UIAnimation.PopIn(existing.GetComponent<RectTransform>(), 0.22f);
                return;
            }

            GameObject container = new GameObject(overlayName, typeof(RectTransform), typeof(Image));
            container.transform.SetParent(parent, false);
            RectTransform rt = container.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            container.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.09f, 0.96f);

            LegalPresenter presenter = container.AddComponent<LegalPresenter>();
            presenter.Init(title, url, titleFont, bodyFont);

            UIAnimation.PopIn(rt, 0.22f);
        }

        private void Init(string title, string url, Font titleFont, Font bodyFont)
        {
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
            titleTxt.text = title.ToUpperInvariant();
            titleTxt.font = titleFont;
            titleTxt.fontSize = 54;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0, 420);
            titleRt.sizeDelta = new Vector2(800, 80);

            // Placeholder body
            GameObject bodyObj = new GameObject("Body", typeof(RectTransform), typeof(Text));
            bodyObj.transform.SetParent(transform, false);
            Text bodyTxt = bodyObj.GetComponent<Text>();
            bodyTxt.text = $"The full {title} will be available here before release.\n\nUntil then, this placeholder links out to:\n\n{url}";
            bodyTxt.font = bodyFont;
            bodyTxt.fontSize = 24;
            bodyTxt.color = new Color(0.85f, 0.87f, 0.92f, 1f);
            bodyTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform bodyRt = bodyObj.GetComponent<RectTransform>();
            bodyRt.anchoredPosition = new Vector2(0, 60);
            bodyRt.sizeDelta = new Vector2(900, 400);

            // Open in Browser button
            GameObject openBtnObj = new GameObject("OpenBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            openBtnObj.transform.SetParent(transform, false);
            RectTransform openRt = openBtnObj.GetComponent<RectTransform>();
            openRt.anchorMin = new Vector2(0.5f, 0f);
            openRt.anchorMax = new Vector2(0.5f, 0f);
            openRt.pivot = new Vector2(0.5f, 0.5f);
            openRt.anchoredPosition = new Vector2(0, 180);
            openRt.sizeDelta = new Vector2(420, 90);
            UIDesignSystem.StyleButton(openBtnObj.GetComponent<Image>(), new Color(0.24f, 0.5f, 0.9f, 1f));

            GameObject openTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            openTxtObj.transform.SetParent(openBtnObj.transform, false);
            Text openTxt = openTxtObj.GetComponent<Text>();
            openTxt.text = "OPEN IN BROWSER";
            openTxt.font = titleFont;
            openTxt.fontSize = 26;
            openTxt.color = Color.white;
            openTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform openTxtRt = openTxtObj.GetComponent<RectTransform>();
            openTxtRt.anchorMin = Vector2.zero;
            openTxtRt.anchorMax = Vector2.one;
            openTxtRt.sizeDelta = Vector2.zero;

            TouchButtonJuice openJuice = openBtnObj.AddComponent<TouchButtonJuice>();
            openJuice.OnPressed = () => Application.OpenURL(url);
        }
    }
}
