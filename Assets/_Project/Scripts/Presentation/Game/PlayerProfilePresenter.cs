using System;
using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;
using Tetriblox.Services.Save;

namespace Tetriblox.Presentation.Game
{
    public class PlayerProfilePresenter : MonoBehaviour
    {
        public static void Create(Transform parent, ISaveService saveService, Font titleFont, Font bodyFont, Action onOpenStats)
        {
            GameObject container = new GameObject("ProfileOverlay", typeof(RectTransform), typeof(Image));
            container.transform.SetParent(parent, false);

            RectTransform rt = container.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            Image backdrop = container.GetComponent<Image>();
            backdrop.color = new Color(0.04f, 0.05f, 0.09f, 0.95f);

            PlayerProfilePresenter presenter = container.AddComponent<PlayerProfilePresenter>();
            presenter.Init(saveService, titleFont, bodyFont, onOpenStats);
        }

        private void Init(ISaveService saveService, Font titleFont, Font bodyFont, Action onOpenStats)
        {
            var saveData = saveService.CurrentSaveData;
            var progress = saveData.Progress;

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
            closeJuice.OnPressed = () => { Destroy(gameObject); };

            // Profile Title
            GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(transform, false);
            Text titleTxt = titleObj.GetComponent<Text>();
            titleTxt.text = "PLAYER PROFILE";
            titleTxt.font = titleFont;
            titleTxt.fontSize = 54;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0, 420);
            titleRt.sizeDelta = new Vector2(800, 80);

            // Level & XP Bar Card
            GameObject xpCard = new GameObject("XPCard", typeof(RectTransform), typeof(Image));
            xpCard.transform.SetParent(transform, false);
            RectTransform xpRt = xpCard.GetComponent<RectTransform>();
            xpRt.anchoredPosition = new Vector2(0, 220);
            xpRt.sizeDelta = new Vector2(800, 200);

            Image xpImg = xpCard.GetComponent<Image>();
            UIDesignSystem.StyleSecondaryCard(xpImg, true);
            xpImg.color = new Color(0.12f, 0.14f, 0.22f, 1f);

            // Level Text
            GameObject lvlObj = new GameObject("LevelText", typeof(RectTransform), typeof(Text));
            lvlObj.transform.SetParent(xpCard.transform, false);
            Text lvlTxt = lvlObj.GetComponent<Text>();
            lvlTxt.text = $"RANK {progress.PlayerLevel}";
            lvlTxt.font = titleFont;
            lvlTxt.fontSize = 36;
            lvlTxt.color = UIDesignSystem.TextAccentGoldColor;
            lvlTxt.alignment = TextAnchor.MiddleLeft;
            RectTransform lvlRt = lvlObj.GetComponent<RectTransform>();
            lvlRt.anchorMin = new Vector2(0, 0.5f);
            lvlRt.anchorMax = new Vector2(1, 1);
            lvlRt.sizeDelta = new Vector2(-80, -20);
            lvlRt.anchoredPosition = new Vector2(40, -10);

            // XP Value Label
            GameObject xpValObj = new GameObject("XPValueText", typeof(RectTransform), typeof(Text));
            xpValObj.transform.SetParent(xpCard.transform, false);
            Text xpValTxt = xpValObj.GetComponent<Text>();
            xpValTxt.text = $"{progress.PlayerXp} / {progress.XpNeededForNextLevel} XP";
            xpValTxt.font = bodyFont;
            xpValTxt.fontSize = 24;
            xpValTxt.color = Color.white;
            xpValTxt.alignment = TextAnchor.MiddleRight;
            RectTransform xpValRt = xpValObj.GetComponent<RectTransform>();
            xpValRt.anchorMin = new Vector2(0, 0.5f);
            xpValRt.anchorMax = new Vector2(1, 1);
            xpValRt.sizeDelta = new Vector2(-80, -20);
            xpValRt.anchoredPosition = new Vector2(-40, -10);

            // XP Bar Background
            GameObject barBg = new GameObject("XPBarBg", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(xpCard.transform, false);
            RectTransform barBgRt = barBg.GetComponent<RectTransform>();
            barBgRt.anchorMin = new Vector2(0.5f, 0);
            barBgRt.anchorMax = new Vector2(0.5f, 0);
            barBgRt.pivot = new Vector2(0.5f, 0);
            barBgRt.anchoredPosition = new Vector2(0, 30);
            barBgRt.sizeDelta = new Vector2(720, 30);
            Image barBgImg = barBg.GetComponent<Image>();
            UIDesignSystem.StyleSecondaryCard(barBgImg, false);
            barBgImg.color = new Color(0.08f, 0.09f, 0.14f, 1f);

            // XP Bar Fill
            GameObject barFill = new GameObject("XPBarFill", typeof(RectTransform), typeof(Image));
            barFill.transform.SetParent(barBg.transform, false);
            RectTransform barFillRt = barFill.GetComponent<RectTransform>();
            barFillRt.anchorMin = new Vector2(0, 0.5f);
            barFillRt.anchorMax = new Vector2(0, 0.5f);
            barFillRt.pivot = new Vector2(0, 0.5f);
            barFillRt.anchoredPosition = Vector2.zero;
            float fillPct = Mathf.Clamp01((float)progress.PlayerXp / progress.XpNeededForNextLevel);
            barFillRt.sizeDelta = new Vector2(720f * fillPct, 30);
            Image barFillImg = barFill.GetComponent<Image>();
            UIDesignSystem.StyleButton(barFillImg, new Color(0.1f, 0.8f, 1.0f)); // cyan fill

            // Dashboard card for favorite piece/booster
            GameObject dashboard = new GameObject("DashboardCard", typeof(RectTransform), typeof(Image));
            dashboard.transform.SetParent(transform, false);
            RectTransform dashRt = dashboard.GetComponent<RectTransform>();
            dashRt.anchoredPosition = new Vector2(0, -60);
            dashRt.sizeDelta = new Vector2(800, 240);

            Image dashImg = dashboard.GetComponent<Image>();
            UIDesignSystem.StyleSecondaryCard(dashImg, true);
            dashImg.color = new Color(0.12f, 0.14f, 0.22f, 1f);

            // Left segment: Favorite Booster
            GameObject favBooster = new GameObject("FavBooster", typeof(RectTransform), typeof(Text));
            favBooster.transform.SetParent(dashboard.transform, false);
            Text favBoosterTxt = favBooster.GetComponent<Text>();
            favBoosterTxt.text = "FAVORITE BOOSTER\nHammer";
            favBoosterTxt.font = bodyFont;
            favBoosterTxt.fontSize = 24;
            favBoosterTxt.color = Color.white;
            favBoosterTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform favBoosterRt = favBooster.GetComponent<RectTransform>();
            favBoosterRt.anchorMin = new Vector2(0, 0);
            favBoosterRt.anchorMax = new Vector2(0.5f, 1);
            favBoosterRt.sizeDelta = Vector2.zero;

            // Right segment: Favorite Piece
            GameObject favPiece = new GameObject("FavPiece", typeof(RectTransform), typeof(Text));
            favPiece.transform.SetParent(dashboard.transform, false);
            Text favPieceTxt = favPiece.GetComponent<Text>();
            favPieceTxt.text = "FAVORITE PIECE\nT-Tetromino";
            favPieceTxt.font = bodyFont;
            favPieceTxt.fontSize = 24;
            favPieceTxt.color = Color.white;
            favPieceTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform favPieceRt = favPiece.GetComponent<RectTransform>();
            favPieceRt.anchorMin = new Vector2(0.5f, 0);
            favPieceRt.anchorMax = new Vector2(1, 1);
            favPieceRt.sizeDelta = Vector2.zero;

            // Statistics Navigation Button
            GameObject statsBtn = new GameObject("StatsBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            statsBtn.transform.SetParent(transform, false);
            RectTransform statsBtnRt = statsBtn.GetComponent<RectTransform>();
            statsBtnRt.anchoredPosition = new Vector2(0, -250);
            statsBtnRt.sizeDelta = new Vector2(400, 90);

            Image statsImg = statsBtn.GetComponent<Image>();
            UIDesignSystem.StyleButton(statsImg, new Color(1.0f, 0.62f, 0.08f, 1.0f));

            GameObject statsTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            statsTxtObj.transform.SetParent(statsBtn.transform, false);
            Text statsTxt = statsTxtObj.GetComponent<Text>();
            statsTxt.text = "VIEW STATISTICS";
            statsTxt.font = titleFont;
            statsTxt.fontSize = 26;
            statsTxt.color = Color.white;
            statsTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform statsTxtRt = statsTxtObj.GetComponent<RectTransform>();
            statsTxtRt.anchorMin = Vector2.zero;
            statsTxtRt.anchorMax = Vector2.one;
            statsTxtRt.sizeDelta = Vector2.zero;

            statsBtn.GetComponent<Button>();
            TouchButtonJuice statsJuice = statsBtn.AddComponent<TouchButtonJuice>();
            statsJuice.OnPressed = () =>
            {
                Destroy(gameObject);
                onOpenStats?.Invoke();
            };

            UIAnimation.PopIn(xpRt, 0.3f);
            UIAnimation.PopIn(dashRt, 0.4f);
            UIAnimation.PopIn(statsBtnRt, 0.5f);
        }
    }
}
