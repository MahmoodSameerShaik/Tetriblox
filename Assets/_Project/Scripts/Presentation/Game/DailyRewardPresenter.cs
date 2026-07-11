using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;
using Tetriblox.Puzzle.Economy;
using Tetriblox.Services.Save;

namespace Tetriblox.Presentation.Game
{
    public class DailyRewardPresenter : MonoBehaviour
    {
        public static void Create(Transform parent, DailyRewardManager manager, ISaveService saveService, Font titleFont, Font bodyFont)
        {
            GameObject container = new GameObject("DailyRewardOverlay", typeof(RectTransform), typeof(Image));
            container.transform.SetParent(parent, false);

            RectTransform rt = container.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            Image backdrop = container.GetComponent<Image>();
            backdrop.color = new Color(0.04f, 0.05f, 0.09f, 0.95f); // Premium dark transparent

            DailyRewardPresenter presenter = container.AddComponent<DailyRewardPresenter>();
            presenter.Init(manager, saveService, titleFont, bodyFont);

            UIAnimation.PopIn(rt, 0.22f);
        }

        private DailyRewardManager? _manager;
        private ISaveService? _saveService;
        private Font? _titleFont;
        private Font? _bodyFont;
        private GameObject? _gridContainer;
        private Button? _claimBtn;
        private Text? _claimBtnTxt;

        private void Init(DailyRewardManager manager, ISaveService saveService, Font titleFont, Font bodyFont)
        {
            _manager = manager;
            _saveService = saveService;
            _titleFont = titleFont;
            _bodyFont = bodyFont;

            CreateLayout();
            PopulateGrid();
            UpdateClaimButtonState();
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
            titleTxt.text = "DAILY REWARDS";
            titleTxt.font = _titleFont;
            titleTxt.fontSize = 54;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0, 480);
            titleRt.sizeDelta = new Vector2(800, 80);

            // Subtitle
            GameObject subObj = new GameObject("Subtitle", typeof(RectTransform), typeof(Text));
            subObj.transform.SetParent(transform, false);
            Text subTxt = subObj.GetComponent<Text>();
            subTxt.text = "Claim consecutive daily rewards to secure the Legendary chest!";
            subTxt.font = _bodyFont;
            subTxt.fontSize = 28;
            subTxt.color = new Color(0.6f, 0.65f, 0.75f);
            subTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform subRt = subObj.GetComponent<RectTransform>();
            subRt.anchoredPosition = new Vector2(0, 410);
            subRt.sizeDelta = new Vector2(800, 60);

            // Grid Container
            _gridContainer = new GameObject("GridContainer", typeof(RectTransform));
            _gridContainer.transform.SetParent(transform, false);
            RectTransform gridRt = _gridContainer.GetComponent<RectTransform>();
            gridRt.anchoredPosition = new Vector2(0, 60);
            gridRt.sizeDelta = new Vector2(900, 600);

            // Claim Button
            GameObject claimBtnObj = new GameObject("ClaimBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            claimBtnObj.transform.SetParent(transform, false);
            RectTransform claimRt = claimBtnObj.GetComponent<RectTransform>();
            claimRt.anchoredPosition = new Vector2(0, -320);
            claimRt.sizeDelta = new Vector2(460, 110);

            Image claimImg = claimBtnObj.GetComponent<Image>();
            UIDesignSystem.StyleButton(claimImg, new Color(0.13f, 0.77f, 0.37f, 1f));

            GameObject claimTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            claimTxtObj.transform.SetParent(claimBtnObj.transform, false);
            _claimBtnTxt = claimTxtObj.GetComponent<Text>();
            _claimBtnTxt.font = _titleFont;
            _claimBtnTxt.fontSize = 32;
            _claimBtnTxt.color = Color.white;
            _claimBtnTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform claimTxtRt = claimTxtObj.GetComponent<RectTransform>();
            claimTxtRt.anchorMin = Vector2.zero;
            claimTxtRt.anchorMax = Vector2.one;
            claimTxtRt.sizeDelta = Vector2.zero;

            _claimBtn = claimBtnObj.GetComponent<Button>();
            TouchButtonJuice claimJuice = claimBtnObj.AddComponent<TouchButtonJuice>();
            claimJuice.OnPressed = OnClaimClicked;

            UIAnimation.PopIn(gridRt, 0.4f);
            UIAnimation.PopIn(claimRt, 0.5f);
        }

        private void PopulateGrid()
        {
            if (_gridContainer == null || _manager == null || _saveService == null) return;

            // Clear existing children
            foreach (Transform child in _gridContainer.transform) Destroy(child.gameObject);

            var catalog = _manager.GetRewardCatalog();
            int currentStreak = _saveService.CurrentSaveData.Inventory.DailyLoginStreak;
            int nextRewardIndex = currentStreak % 7;

            // Set up positions: 3 in top row, 3 in bottom row, and Day 7 taking full width under them or similar grid layout.
            // Let's lay them out in a 4x2 grid style:
            // Row 1: Day 1, Day 2, Day 3, Day 4
            // Row 2: Day 5, Day 6, Day 7 (Double width)
            float cardW = 190f;
            float cardH = 260f;
            float spacingX = 25f;
            float spacingY = 30f;

            // Day 1 to 4 (Top row, y = 140)
            float startX4 = -1.5f * (cardW + spacingX);
            for (int i = 0; i < 4; i++)
            {
                CreateRewardCard(_gridContainer.transform, catalog[i], i, currentStreak, nextRewardIndex, 
                    new Vector2(startX4 + i * (cardW + spacingX), 140f), new Vector2(cardW, cardH));
            }

            // Day 5 to 6 (Bottom row, y = -140)
            float startX3 = -1f * (cardW + spacingX);
            CreateRewardCard(_gridContainer.transform, catalog[4], 4, currentStreak, nextRewardIndex, 
                new Vector2(startX3, -140f), new Vector2(cardW, cardH));
            CreateRewardCard(_gridContainer.transform, catalog[5], 5, currentStreak, nextRewardIndex, 
                new Vector2(startX3 + (cardW + spacingX), -140f), new Vector2(cardW, cardH));

            // Day 7 (Chest - larger card, y = -140)
            CreateRewardCard(_gridContainer.transform, catalog[6], 6, currentStreak, nextRewardIndex, 
                new Vector2(startX3 + 2 * (cardW + spacingX), -140f), new Vector2(cardW, cardH));
        }

        private void CreateRewardCard(Transform parent, DailyRewardConfig config, int index, int streak, int nextIndex, Vector2 pos, Vector2 size)
        {
            GameObject card = new GameObject($"DayCard_{config.Day}", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(parent, false);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = card.GetComponent<Image>();
            UIDesignSystem.StyleSecondaryCard(img, true);

            // Determine status
            bool claimed = index < nextIndex;
            bool isToday = index == nextIndex && _manager != null && _manager.CanClaimDailyReward();

            if (claimed)
            {
                img.color = new Color(0.08f, 0.18f, 0.12f, 1f); // transparent green highlight
            }
            else if (isToday)
            {
                img.color = new Color(0.18f, 0.14f, 0.08f, 1f); // transparent gold highlights
                card.AddComponent<ButtonPulse>(); // Breathing pulse for claimable today
            }
            else
            {
                img.color = new Color(0.12f, 0.14f, 0.22f, 1f);
            }

            // Day 7 Golden Outline Border Setup
            if (config.Day == 7)
            {
                img.color = new Color(1f, 0.8f, 0.2f, 1f); // Golden highlight outline card base
                
                GameObject borderInner = new GameObject("GoldBorderInner", typeof(RectTransform), typeof(Image));
                borderInner.transform.SetParent(card.transform, false);
                RectTransform biRt = borderInner.GetComponent<RectTransform>();
                biRt.anchorMin = Vector2.zero;
                biRt.anchorMax = Vector2.one;
                biRt.sizeDelta = new Vector2(-6, -6);
                Image biImg = borderInner.GetComponent<Image>();
                UIDesignSystem.StyleSecondaryCard(biImg, true);
                biImg.color = UIDesignSystem.SecondaryCardColor;
                
                card.AddComponent<ButtonPulse>(); // Day 7 always breathes
            }

            // Day Label
            GameObject dayLbl = new GameObject("DayLabel", typeof(RectTransform), typeof(Text));
            dayLbl.transform.SetParent(card.transform, false);
            Text dayTxt = dayLbl.GetComponent<Text>();
            dayTxt.text = config.Day == 7 ? "DAY 7 LEGENDARY" : $"DAY {config.Day}";
            dayTxt.font = _titleFont;
            dayTxt.fontSize = config.Day == 7 ? 20 : 24;
            dayTxt.color = config.Day == 7 ? UIDesignSystem.TextAccentGoldColor : (isToday ? UIDesignSystem.TextAccentGoldColor : Color.white);
            dayTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform dayRt = dayLbl.GetComponent<RectTransform>();
            dayRt.anchorMin = new Vector2(0.5f, 1f);
            dayRt.anchorMax = new Vector2(0.5f, 1f);
            dayRt.pivot = new Vector2(0.5f, 1f);
            dayRt.anchoredPosition = new Vector2(0, -20);
            dayRt.sizeDelta = new Vector2(size.x, 40);

            // Reward details Label
            GameObject rewardLbl = new GameObject("RewardLabel", typeof(RectTransform), typeof(Text));
            rewardLbl.transform.SetParent(card.transform, false);
            Text rewardTxt = rewardLbl.GetComponent<Text>();
            string itemDesc = config.RewardType;
            if (config.RewardType == "Booster") itemDesc = config.RewardId;
            rewardTxt.text = config.Day == 7 ? $"Legendary Chest\nx{config.Amount}" : $"{itemDesc}\nx{config.Amount}";
            rewardTxt.font = _bodyFont;
            rewardTxt.fontSize = config.Day == 7 ? 18 : 20;
            rewardTxt.color = config.Day == 7 ? UIDesignSystem.TextAccentGoldColor : new Color(0.7f, 0.73f, 0.82f, 1f);
            rewardTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform rewardRt = rewardLbl.GetComponent<RectTransform>();
            rewardRt.anchorMin = new Vector2(0.5f, 0f);
            rewardRt.anchorMax = new Vector2(0.5f, 0f);
            rewardRt.pivot = new Vector2(0.5f, 0f);
            rewardRt.anchoredPosition = new Vector2(0, 20);
            rewardRt.sizeDelta = new Vector2(size.x, 60);

            // Icon representation
            GameObject icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(card.transform, false);
            RectTransform iconRt = icon.GetComponent<RectTransform>();
            iconRt.anchoredPosition = new Vector2(0, 5);
            iconRt.sizeDelta = config.Day == 7 ? new Vector2(100, 100) : new Vector2(80, 80); // Bigger day 7 icon
            Image iconImg = icon.GetComponent<Image>();
            iconImg.sprite = UIDesignSystem.GetCircleSprite(64);
            iconImg.color = config.RewardType switch
            {
                "Coins" => new Color(1.0f, 0.77f, 0.2f),
                "Gems" => new Color(0.1f, 0.8f, 1.0f),
                "Chest" => new Color(0.95f, 0.62f, 0.08f), // Rich orange gold chest
                _ => new Color(0.8f, 0.3f, 0.3f) // booster red
            };

            // Animate reward icon
            ButtonPulse iconPulse = icon.AddComponent<ButtonPulse>();
            iconPulse.PulseAmplitude = config.Day == 7 ? 0.06f : 0.03f;
            iconPulse.PulseFrequency = config.Day == 7 ? 1.5f : 0.8f;

            // Checkmark overlay if claimed
            if (claimed)
            {
                GameObject check = new GameObject("Checkmark", typeof(RectTransform), typeof(Text));
                check.transform.SetParent(card.transform, false);
                Text cTxt = check.GetComponent<Text>();
                cTxt.text = "✓ CLAIMED";
                cTxt.font = _titleFont;
                cTxt.fontSize = 20;
                cTxt.color = new Color(0.2f, 0.8f, 0.4f);
                cTxt.alignment = TextAnchor.MiddleCenter;
                RectTransform checkRt = check.GetComponent<RectTransform>();
                checkRt.anchoredPosition = new Vector2(0, 5);
                checkRt.sizeDelta = new Vector2(size.x, 30);
            }
        }

        private void UpdateClaimButtonState()
        {
            if (_claimBtn == null || _claimBtnTxt == null || _manager == null) return;

            bool canClaim = _manager.CanClaimDailyReward();
            _claimBtn.interactable = canClaim;
            _claimBtnTxt.text = canClaim ? "CLAIM REWARD" : "CLAIMED TODAY";
            _claimBtn.GetComponent<Image>().color = canClaim ? new Color(0.13f, 0.77f, 0.37f, 1f) : new Color(0.18f, 0.20f, 0.28f, 1f);
        }

        private void OnClaimClicked()
        {
            if (_manager == null || _saveService == null || _claimBtn == null) return;

            if (_manager.ClaimDailyReward(out var claimedConfig))
            {
                UpdateClaimButtonState();
                PopulateGrid();

                // Slide notification
                string itemDesc = claimedConfig!.RewardType;
                if (claimedConfig.RewardType == "Booster") itemDesc = claimedConfig.RewardId;
                ToastNotificationQueue.Instance.ShowToast("DAILY REWARD CLAIMED", $"+{claimedConfig.Amount} {itemDesc} added to inventory!", new Color(0.13f, 0.77f, 0.37f, 1f));
            }
        }
    }
}
