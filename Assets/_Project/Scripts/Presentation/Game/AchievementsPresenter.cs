using System;
using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;
using Tetriblox.Puzzle.Missions;

namespace Tetriblox.Presentation.Game
{
    public class AchievementsPresenter : MonoBehaviour
    {
        public static void Create(Transform parent, AchievementManager manager, Font titleFont, Font bodyFont)
        {
            GameObject container = new GameObject("AchievementsOverlay", typeof(RectTransform), typeof(Image));
            container.transform.SetParent(parent, false);

            RectTransform rt = container.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            Image backdrop = container.GetComponent<Image>();
            backdrop.color = new Color(0.04f, 0.05f, 0.09f, 0.95f);

            AchievementsPresenter presenter = container.AddComponent<AchievementsPresenter>();
            presenter.Init(manager, titleFont, bodyFont);
        }

        private AchievementManager? _manager;
        private Font _titleFont = null!;
        private Font _bodyFont = null!;
        private GameObject? _listContainer;

        private void Init(AchievementManager manager, Font titleFont, Font bodyFont)
        {
            _manager = manager;
            _titleFont = titleFont;
            _bodyFont = bodyFont;

            CreateLayout();
            PopulateAchievements();
        }

        private void CreateLayout()
        {
            // Close Button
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
            closeTxt.font = _titleFont;
            closeTxt.fontSize = 28;
            closeTxt.color = Color.white;
            closeTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform cTxtRt = closeTxtObj.GetComponent<RectTransform>();
            cTxtRt.anchorMin = Vector2.zero;
            cTxtRt.anchorMax = Vector2.one;
            cTxtRt.sizeDelta = Vector2.zero;

            closeBtnObj.GetComponent<Button>();
            TouchButtonJuice closeJuice = closeBtnObj.AddComponent<TouchButtonJuice>();
            closeJuice.OnPressed = () => { Destroy(gameObject); };

            // Panel Title
            GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(transform, false);
            Text titleTxt = titleObj.GetComponent<Text>();
            titleTxt.text = "ACHIEVEMENTS";
            titleTxt.font = _titleFont;
            titleTxt.fontSize = 54;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0, 420);
            titleRt.sizeDelta = new Vector2(800, 80);

            // Container
            _listContainer = new GameObject("AchievementsList", typeof(RectTransform), typeof(VerticalLayoutGroup));
            _listContainer.transform.SetParent(transform, false);
            RectTransform listRt = _listContainer.GetComponent<RectTransform>();
            listRt.anchoredPosition = new Vector2(0, -60);
            listRt.sizeDelta = new Vector2(860, 600);

            VerticalLayoutGroup layout = _listContainer.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 30f;
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;

            UIAnimation.PopIn(listRt, 0.4f);
        }

        private void PopulateAchievements()
        {
            if (_listContainer == null || _manager == null) return;

            // Clear existing children
            foreach (Transform child in _listContainer.transform) Destroy(child.gameObject);

            Bootstrapper bootstrapper = FindFirstObjectByType<Bootstrapper>();
            var saveService = bootstrapper?.Container.Resolve<Services.Save.ISaveService>();
            if (saveService == null) return;

            var saveList = saveService.CurrentSaveData.Achievements;

            // Count unlocked achievements
            int unlockedCount = 0;
            foreach (var def in _manager.GetDefinitions())
            {
                var rec = saveList.Find(a => a.AchievementId == def.AchievementId);
                if (rec != null && rec.Unlocked) unlockedCount++;
            }

            if (unlockedCount == 0)
            {
                GameObject emptyState = new GameObject("EmptyStateCard", typeof(RectTransform), typeof(Image));
                emptyState.transform.SetParent(_listContainer.transform, false);
                RectTransform esRt = emptyState.GetComponent<RectTransform>();
                esRt.sizeDelta = new Vector2(860, 160);
                Image esImg = emptyState.GetComponent<Image>();
                UIDesignSystem.StyleSecondaryCard(esImg, true);
                esImg.color = new Color(0.12f, 0.14f, 0.22f, 0.6f);

                GameObject emptyTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                emptyTxtObj.transform.SetParent(emptyState.transform, false);
                Text emptyTxt = emptyTxtObj.GetComponent<Text>();
                emptyTxt.text = "No achievements unlocked yet.\nComplete levels to earn rewards.";
                emptyTxt.font = _bodyFont;
                emptyTxt.fontSize = 22;
                emptyTxt.color = UIDesignSystem.TextSecondaryColor;
                emptyTxt.alignment = TextAnchor.MiddleCenter;

                RectTransform esTxtRt = emptyTxtObj.GetComponent<RectTransform>();
                esTxtRt.anchorMin = Vector2.zero;
                esTxtRt.anchorMax = Vector2.one;
                esTxtRt.sizeDelta = Vector2.zero;
            }

            foreach (var def in _manager.GetDefinitions())
            {
                var rec = saveList.Find(a => a.AchievementId == def.AchievementId);
                int progress = rec?.Progress ?? 0;
                bool unlocked = rec?.Unlocked ?? false;

                CreateAchievementCard(_listContainer.transform, def, progress, unlocked);
            }
        }

        private void CreateAchievementCard(Transform parent, AchievementDefinition def, int progress, bool unlocked)
        {
            GameObject card = new GameObject($"Card_{def.AchievementId}", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(parent, false);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(860, 160);

            Image img = card.GetComponent<Image>();
            UIDesignSystem.StyleSecondaryCard(img, true);
            img.color = unlocked ? new Color(0.08f, 0.18f, 0.12f, 1f) : new Color(0.12f, 0.14f, 0.22f, 1f);

            // Title text
            GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(card.transform, false);
            Text titleTxt = titleObj.GetComponent<Text>();
            titleTxt.text = def.Title;
            titleTxt.font = _titleFont;
            titleTxt.fontSize = 26;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAnchor.MiddleLeft;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0, 0.5f);
            titleRt.anchorMax = new Vector2(1, 1);
            titleRt.pivot = new Vector2(0.5f, 0.5f);
            titleRt.anchoredPosition = new Vector2(40, -10);
            titleRt.sizeDelta = new Vector2(-460, -20);

            // Description text
            GameObject descObj = new GameObject("Desc", typeof(RectTransform), typeof(Text));
            descObj.transform.SetParent(card.transform, false);
            Text descTxt = descObj.GetComponent<Text>();
            descTxt.text = def.Description;
            descTxt.font = _bodyFont;
            descTxt.fontSize = 20;
            descTxt.color = new Color(0.7f, 0.73f, 0.82f, 1f);
            descTxt.alignment = TextAnchor.MiddleLeft;
            RectTransform descRt = descObj.GetComponent<RectTransform>();
            descRt.anchorMin = new Vector2(0, 0);
            descRt.anchorMax = new Vector2(1, 0.5f);
            descRt.pivot = new Vector2(0.5f, 0.5f);
            descRt.anchoredPosition = new Vector2(40, 15);
            descRt.sizeDelta = new Vector2(-460, -20);

            // Progress text and bar
            GameObject pBar = new GameObject("ProgressBarBg", typeof(RectTransform), typeof(Image));
            pBar.transform.SetParent(card.transform, false);
            RectTransform pBarRt = pBar.GetComponent<RectTransform>();
            pBarRt.anchorMin = new Vector2(1, 0.5f);
            pBarRt.anchorMax = new Vector2(1, 0.5f);
            pBarRt.pivot = new Vector2(1, 0.5f);
            pBarRt.anchoredPosition = new Vector2(-40, 0);
            pBarRt.sizeDelta = new Vector2(260, 24);
            pBar.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.14f, 1f);

            GameObject pFill = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
            pFill.transform.SetParent(pBar.transform, false);
            RectTransform pFillRt = pFill.GetComponent<RectTransform>();
            pFillRt.anchorMin = new Vector2(0, 0.5f);
            pFillRt.anchorMax = new Vector2(0, 0.5f);
            pFillRt.pivot = new Vector2(0, 0.5f);
            pFillRt.anchoredPosition = Vector2.zero;
            float fillPct = Mathf.Clamp01((float)progress / def.TargetValue);
            pFillRt.sizeDelta = new Vector2(260f * fillPct, 24);
            pFill.GetComponent<Image>().color = unlocked ? new Color(0.13f, 0.77f, 0.37f, 1f) : new Color(0.1f, 0.8f, 1.0f);

            GameObject pTxtObj = new GameObject("ProgressText", typeof(RectTransform), typeof(Text));
            pTxtObj.transform.SetParent(pBar.transform, false);
            Text pTxt = pTxtObj.GetComponent<Text>();
            pTxt.text = unlocked ? "COMPLETED" : $"{progress}/{def.TargetValue}";
            pTxt.font = _bodyFont;
            pTxt.fontSize = 14;
            pTxt.color = Color.white;
            pTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform pTxtRt = pTxtObj.GetComponent<RectTransform>();
            pTxtRt.anchorMin = Vector2.zero;
            pTxtRt.anchorMax = Vector2.one;
            pTxtRt.sizeDelta = Vector2.zero;
        }
    }
}
