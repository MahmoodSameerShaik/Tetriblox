using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;
using Tetriblox.Puzzle.Challenges;
using Tetriblox.Services.Save;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Daily/Weekly challenge popup with a tab toggle rather than two separate screens - only
    /// one challenge is active per period so a single-card layout (mirroring
    /// MissionPresenter.CreateMissionCard) is enough, no list/scroll needed.
    /// </summary>
    public class ChallengesPresenter : MonoBehaviour
    {
        public static void Create(Transform parent, DailyChallengeManager dailyManager, WeeklyChallengeManager weeklyManager, Font titleFont, Font bodyFont)
        {
            GameObject container = new GameObject("ChallengesOverlay", typeof(RectTransform), typeof(Image));
            container.transform.SetParent(parent, false);

            RectTransform rt = container.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            Image backdrop = container.GetComponent<Image>();
            backdrop.color = new Color(0.04f, 0.05f, 0.09f, 0.95f);

            ChallengesPresenter presenter = container.AddComponent<ChallengesPresenter>();
            presenter.Init(dailyManager, weeklyManager, titleFont, bodyFont);

            UIAnimation.PopIn(rt, 0.22f);
        }

        private DailyChallengeManager? _dailyManager;
        private WeeklyChallengeManager? _weeklyManager;
        private Font _titleFont = null!;
        private Font _bodyFont = null!;
        private GameObject? _cardContainer;
        private Text? _dailyTabText;
        private Text? _weeklyTabText;
        private bool _showingDaily = true;

        private void Init(DailyChallengeManager dailyManager, WeeklyChallengeManager weeklyManager, Font titleFont, Font bodyFont)
        {
            _dailyManager = dailyManager;
            _weeklyManager = weeklyManager;
            _titleFont = titleFont;
            _bodyFont = bodyFont;

            // Catch a day/week rollover that happened while the app was open past midnight -
            // MissionManager only ever refreshes at boot, this is a small improvement over that.
            _dailyManager.RefreshIfNeeded();
            _weeklyManager.RefreshIfNeeded();

            CreateLayout();
            Populate();
        }

        private void CreateLayout()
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

            // Panel title
            GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(transform, false);
            Text titleTxt = titleObj.GetComponent<Text>();
            titleTxt.text = "🎯 CHALLENGES";
            titleTxt.font = _titleFont;
            titleTxt.fontSize = 54;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0, 420);
            titleRt.sizeDelta = new Vector2(800, 80);

            // Tab bar (Daily / Weekly)
            GameObject dailyTabObj = CreateTabButton("DailyTab", "DAILY", new Vector2(-140, 320), () => SwitchTab(true));
            _dailyTabText = dailyTabObj.GetComponentInChildren<Text>();

            GameObject weeklyTabObj = CreateTabButton("WeeklyTab", "WEEKLY", new Vector2(140, 320), () => SwitchTab(false));
            _weeklyTabText = weeklyTabObj.GetComponentInChildren<Text>();

            // Card placeholder container
            _cardContainer = new GameObject("CardContainer", typeof(RectTransform));
            _cardContainer.transform.SetParent(transform, false);
            RectTransform cardContainerRt = _cardContainer.GetComponent<RectTransform>();
            cardContainerRt.anchoredPosition = new Vector2(0, 60);
            cardContainerRt.sizeDelta = new Vector2(860, 400);

            UpdateTabVisuals();
        }

        private GameObject CreateTabButton(string name, string label, Vector2 pos, System.Action onClick)
        {
            GameObject tabObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            tabObj.transform.SetParent(transform, false);
            RectTransform tabRt = tabObj.GetComponent<RectTransform>();
            tabRt.anchoredPosition = pos;
            tabRt.sizeDelta = new Vector2(240, 70);

            UIDesignSystem.StyleSecondaryCard(tabObj.GetComponent<Image>(), false);

            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtObj.transform.SetParent(tabObj.transform, false);
            Text txt = txtObj.GetComponent<Text>();
            txt.text = label;
            txt.font = _titleFont;
            txt.fontSize = 26;
            txt.alignment = TextAnchor.MiddleCenter;
            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.sizeDelta = Vector2.zero;

            TouchButtonJuice juice = tabObj.AddComponent<TouchButtonJuice>();
            juice.OnPressed = () => onClick();

            return tabObj;
        }

        private void SwitchTab(bool showDaily)
        {
            if (_showingDaily == showDaily) return;
            _showingDaily = showDaily;
            UpdateTabVisuals();
            Populate();
        }

        private void UpdateTabVisuals()
        {
            Color activeColor = new Color(0.388f, 0.40f, 0.945f, 1f);
            Color inactiveColor = new Color(0.55f, 0.58f, 0.68f, 0.8f);
            if (_dailyTabText != null) _dailyTabText.color = _showingDaily ? activeColor : inactiveColor;
            if (_weeklyTabText != null) _weeklyTabText.color = _showingDaily ? inactiveColor : activeColor;
        }

        private void Populate()
        {
            if (_cardContainer == null) return;
            foreach (Transform child in _cardContainer.transform) Destroy(child.gameObject);

            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            var saveService = bootstrapper?.Container.Resolve<ISaveService>();
            if (saveService == null) return;

            var challenges = saveService.CurrentSaveData.Challenges;

            if (_showingDaily)
            {
                var def = _dailyManager?.GetActiveChallenge();
                CreateChallengeCard(def, challenges.DailyProgress, challenges.DailyCompleted, challenges.DailyRewardClaimed,
                    () => _dailyManager?.ClaimReward() ?? false);
            }
            else
            {
                var def = _weeklyManager?.GetActiveChallenge();
                CreateChallengeCard(def, challenges.WeeklyProgress, challenges.WeeklyCompleted, challenges.WeeklyRewardClaimed,
                    () => _weeklyManager?.ClaimReward() ?? false);
            }
        }

        private void CreateChallengeCard(ChallengeDefinition? def, int progress, bool completed, bool claimed, System.Func<bool> claimAction)
        {
            if (_cardContainer == null) return;

            GameObject card = new GameObject("ChallengeCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(_cardContainer.transform, false);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(860, 260);

            Image img = card.GetComponent<Image>();
            UIDesignSystem.StyleSecondaryCard(img, true);
            img.color = completed ? new Color(0.08f, 0.18f, 0.12f, 1f) : new Color(0.12f, 0.14f, 0.22f, 1f);

            if (def == null)
            {
                GameObject emptyTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                emptyTxtObj.transform.SetParent(card.transform, false);
                Text emptyTxt = emptyTxtObj.GetComponent<Text>();
                emptyTxt.text = "No challenge available right now - check back soon.";
                emptyTxt.font = _bodyFont;
                emptyTxt.fontSize = 24;
                emptyTxt.color = UIDesignSystem.TextSecondaryColor;
                emptyTxt.alignment = TextAnchor.MiddleCenter;
                RectTransform emptyRt = emptyTxtObj.GetComponent<RectTransform>();
                emptyRt.anchorMin = Vector2.zero;
                emptyRt.anchorMax = Vector2.one;
                emptyRt.sizeDelta = Vector2.zero;
                return;
            }

            // Description
            GameObject descObj = new GameObject("Desc", typeof(RectTransform), typeof(Text));
            descObj.transform.SetParent(card.transform, false);
            Text descTxt = descObj.GetComponent<Text>();
            descTxt.text = def.Description;
            descTxt.font = _titleFont;
            descTxt.fontSize = 30;
            descTxt.color = Color.white;
            descTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform descRt = descObj.GetComponent<RectTransform>();
            descRt.anchorMin = new Vector2(0f, 1f);
            descRt.anchorMax = new Vector2(1f, 1f);
            descRt.pivot = new Vector2(0.5f, 1f);
            descRt.anchoredPosition = new Vector2(0, -30);
            descRt.sizeDelta = new Vector2(-60, 60);

            // Reward text
            GameObject rewObj = new GameObject("Reward", typeof(RectTransform), typeof(Text));
            rewObj.transform.SetParent(card.transform, false);
            Text rewTxt = rewObj.GetComponent<Text>();
            rewTxt.text = FormatReward(def);
            rewTxt.font = _bodyFont;
            rewTxt.fontSize = 24;
            rewTxt.color = UIDesignSystem.TextAccentGoldColor;
            rewTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform rewRt = rewObj.GetComponent<RectTransform>();
            rewRt.anchorMin = new Vector2(0f, 1f);
            rewRt.anchorMax = new Vector2(1f, 1f);
            rewRt.pivot = new Vector2(0.5f, 1f);
            rewRt.anchoredPosition = new Vector2(0, -100);
            rewRt.sizeDelta = new Vector2(-60, 40);

            // Progress bar
            GameObject pBar = new GameObject("ProgressBarBg", typeof(RectTransform), typeof(Image));
            pBar.transform.SetParent(card.transform, false);
            RectTransform pBarRt = pBar.GetComponent<RectTransform>();
            pBarRt.anchorMin = new Vector2(0.5f, 0f);
            pBarRt.anchorMax = new Vector2(0.5f, 0f);
            pBarRt.pivot = new Vector2(0.5f, 0f);
            pBarRt.anchoredPosition = new Vector2(0, 90);
            pBarRt.sizeDelta = new Vector2(700, 26);
            pBar.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.14f, 1f);

            GameObject pFill = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
            pFill.transform.SetParent(pBar.transform, false);
            RectTransform pFillRt = pFill.GetComponent<RectTransform>();
            pFillRt.anchorMin = new Vector2(0, 0.5f);
            pFillRt.anchorMax = new Vector2(0, 0.5f);
            pFillRt.pivot = new Vector2(0, 0.5f);
            pFillRt.anchoredPosition = Vector2.zero;
            float fillPct = def.TargetValue > 0 ? Mathf.Clamp01((float)progress / def.TargetValue) : 0f;
            pFillRt.sizeDelta = new Vector2(700f * fillPct, 26);
            pFill.GetComponent<Image>().color = new Color(0.1f, 0.8f, 1.0f);

            GameObject pTxtObj = new GameObject("ProgressText", typeof(RectTransform), typeof(Text));
            pTxtObj.transform.SetParent(pBar.transform, false);
            Text pTxt = pTxtObj.GetComponent<Text>();
            pTxt.text = $"{progress}/{def.TargetValue}";
            pTxt.font = _bodyFont;
            pTxt.fontSize = 16;
            pTxt.color = Color.white;
            pTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform pTxtRt = pTxtObj.GetComponent<RectTransform>();
            pTxtRt.anchorMin = Vector2.zero;
            pTxtRt.anchorMax = Vector2.one;
            pTxtRt.sizeDelta = Vector2.zero;

            // Claim button
            GameObject claimBtn = new GameObject("ClaimBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            claimBtn.transform.SetParent(card.transform, false);
            RectTransform btnRt = claimBtn.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 0f);
            btnRt.anchorMax = new Vector2(0.5f, 0f);
            btnRt.pivot = new Vector2(0.5f, 0f);
            btnRt.anchoredPosition = new Vector2(0, 20);
            btnRt.sizeDelta = new Vector2(260, 60);

            Image btnImg = claimBtn.GetComponent<Image>();
            bool claimable = completed && !claimed;

            if (claimed)
            {
                UIDesignSystem.StyleSecondaryCard(btnImg, false);
                btnImg.color = new Color(0.18f, 0.20f, 0.28f, 0.5f);
            }
            else
            {
                UIDesignSystem.StyleButton(btnImg, claimable ? new Color(0.13f, 0.77f, 0.37f, 1f) : new Color(0.18f, 0.20f, 0.28f, 1f));
            }

            GameObject btnTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            btnTxtObj.transform.SetParent(claimBtn.transform, false);
            Text btnTxt = btnTxtObj.GetComponent<Text>();
            btnTxt.text = claimed ? "CLAIMED" : (claimable ? "CLAIM REWARD" : "IN PROGRESS");
            btnTxt.font = _titleFont;
            btnTxt.fontSize = 20;
            btnTxt.color = Color.white;
            btnTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform btnTxtRt = btnTxtObj.GetComponent<RectTransform>();
            btnTxtRt.anchorMin = Vector2.zero;
            btnTxtRt.anchorMax = Vector2.one;
            btnTxtRt.sizeDelta = Vector2.zero;

            var btn = claimBtn.GetComponent<Button>();
            btn.interactable = claimable;

            TouchButtonJuice juice = claimBtn.AddComponent<TouchButtonJuice>();
            juice.OnPressed = () =>
            {
                if (claimAction())
                {
                    Populate();
                    ToastNotificationQueue.Instance.ShowToast("CHALLENGE REWARD CLAIMED", FormatReward(def), new Color(0.13f, 0.77f, 0.37f, 1f));
                }
            };
        }

        private static string FormatReward(ChallengeDefinition def)
        {
            return def.RewardType switch
            {
                "Coins" => $"🪙 {def.RewardAmount} Coins",
                "Gems" => $"💎 {def.RewardAmount} Diamonds",
                "XP" => $"⭐ {def.RewardAmount} XP",
                "Booster" => $"🎁 {def.RewardAmount}x {def.RewardItemId} Booster",
                "Chest" => $"🎁 {def.RewardItemId} Chest",
                _ => def.RewardType
            };
        }
    }
}
