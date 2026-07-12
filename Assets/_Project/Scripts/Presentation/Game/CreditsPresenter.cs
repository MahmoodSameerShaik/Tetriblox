using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Simple scrollable credits list, reachable from Settings.
    /// </summary>
    public class CreditsPresenter : MonoBehaviour
    {
        private struct CreditEntry
        {
            public string Role;
            public string Name;
            public CreditEntry(string role, string name) { Role = role; Name = name; }
        }

        private static readonly CreditEntry[] Entries =
        {
            new CreditEntry("Game Design", "Tetriblox Team"),
            new CreditEntry("Programming", "Tetriblox Team"),
            new CreditEntry("Art & Visual Design", "Tetriblox Team"),
            new CreditEntry("Audio", "Tetriblox Team"),
            new CreditEntry("Special Thanks", "Everyone who playtested along the way"),
            new CreditEntry("Built With", "Unity 6"),
        };

        public static void Create(Transform parent, Font titleFont, Font bodyFont)
        {
            Transform? existing = parent.Find("CreditsOverlay");
            if (existing != null)
            {
                existing.gameObject.SetActive(true);
                UIAnimation.PopIn(existing.GetComponent<RectTransform>(), 0.22f);
                return;
            }

            GameObject container = new GameObject("CreditsOverlay", typeof(RectTransform), typeof(Image));
            container.transform.SetParent(parent, false);
            RectTransform rt = container.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            container.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.09f, 0.96f);

            CreditsPresenter presenter = container.AddComponent<CreditsPresenter>();
            presenter.Init(titleFont, bodyFont);

            UIAnimation.PopIn(rt, 0.22f);
        }

        private void Init(Font titleFont, Font bodyFont)
        {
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

            GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(transform, false);
            Text titleTxt = titleObj.GetComponent<Text>();
            titleTxt.text = "CREDITS";
            titleTxt.font = titleFont;
            titleTxt.fontSize = 54;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0, 420);
            titleRt.sizeDelta = new Vector2(800, 80);

            GameObject scrollObj = new GameObject("CreditsScrollView", typeof(RectTransform), typeof(ScrollRect));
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
            layout.spacing = 20f;
            layout.padding = new RectOffset(20, 20, 20, 20);
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewRt;
            scroll.content = contentRt;

            foreach (CreditEntry entry in Entries)
            {
                CreateCreditRow(content.transform, entry, titleFont, bodyFont);
            }
        }

        private void CreateCreditRow(Transform parent, CreditEntry entry, Font titleFont, Font bodyFont)
        {
            GameObject row = new GameObject($"Row_{entry.Role}", typeof(RectTransform), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().preferredHeight = 80;

            GameObject roleObj = new GameObject("Role", typeof(RectTransform), typeof(Text));
            roleObj.transform.SetParent(row.transform, false);
            Text roleTxt = roleObj.GetComponent<Text>();
            roleTxt.text = entry.Role;
            roleTxt.font = titleFont;
            roleTxt.fontSize = 22;
            roleTxt.color = UIDesignSystem.TextAccentGoldColor;
            roleTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform roleRt = roleObj.GetComponent<RectTransform>();
            roleRt.anchorMin = new Vector2(0, 0.5f);
            roleRt.anchorMax = new Vector2(1, 1);
            roleRt.sizeDelta = Vector2.zero;

            GameObject nameObj = new GameObject("Name", typeof(RectTransform), typeof(Text));
            nameObj.transform.SetParent(row.transform, false);
            Text nameTxt = nameObj.GetComponent<Text>();
            nameTxt.text = entry.Name;
            nameTxt.font = bodyFont;
            nameTxt.fontSize = 20;
            nameTxt.color = new Color(0.8f, 0.83f, 0.9f, 1f);
            nameTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform nameRt = nameObj.GetComponent<RectTransform>();
            nameRt.anchorMin = new Vector2(0, 0);
            nameRt.anchorMax = new Vector2(1, 0.5f);
            nameRt.sizeDelta = Vector2.zero;
        }
    }
}
