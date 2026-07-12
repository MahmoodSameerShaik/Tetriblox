using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.State;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;
using Tetriblox.Puzzle.Economy;
using Tetriblox.Puzzle.Missions;
using Tetriblox.Services;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Governs main menu screen layout rendering, animated decorations, and transitions to the World Map.
    /// Uses Canvas-based Unity UI exclusively.
    /// </summary>
    public class MainMenuPresenter : MonoBehaviour
    {
        // Sprint 14: previously nothing refreshed the currency/level/XP readout while the menu
        // stayed open (e.g. buy something in the Shop popup, close it - the bar behind it was
        // stale until a full scene reload). Subscribe to the events that already fire on change
        // and update just this Text in place instead of rebuilding the menu.
        private Text? _infoText;
        private Services.Save.ISaveService? _saveService;
        private IEventBus? _eventBus;

        private void Start()
        {
            CreateUI();
        }

        private void OnDestroy()
        {
            if (_eventBus == null) return;
            _eventBus.Unsubscribe<RewardGrantedEvent>(OnCurrencyRelevantEvent);
            _eventBus.Unsubscribe<ShopPurchaseCompletedEvent>(OnCurrencyRelevantEvent);
        }

        private void OnCurrencyRelevantEvent(RewardGrantedEvent evt) => RefreshCurrencyDisplay();
        private void OnCurrencyRelevantEvent(ShopPurchaseCompletedEvent evt) => RefreshCurrencyDisplay();

        private void RefreshCurrencyDisplay()
        {
            if (_infoText == null || _saveService == null) return;
            var progress = _saveService.CurrentSaveData.Progress;
            var inventory = _saveService.CurrentSaveData.Inventory;
            _infoText.text = $"🪙 Coins: {inventory.Coins}      💎 Diamonds: {inventory.Gems}      ★ Level: {progress.PlayerLevel}      XP: {progress.PlayerXp} / {progress.XpNeededForNextLevel}";
        }

        private void CreateUI()
        {
            bool isPortrait = Screen.width < Screen.height;
            var bootstrapper = FindFirstObjectByType<Bootstrapper>();

            if (UnityEngine.EventSystems.EventSystem.current == null)
            {
                GameObject eventSystemObj = new GameObject("EventSystem");
                eventSystemObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventSystemObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            GameObject canvasObj = new GameObject("MainMenuCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = isPortrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            Font titleFont = GetBestFont("Fonts/Outfit-Bold", "LegacyRuntime.ttf");
            Font bodyFont = GetBestFont("Fonts/Outfit-Regular", "LegacyRuntime.ttf");

            // ── Premium gradient background (World 1 theme) ──────────────────
            WorldTheme menuTheme = WorldThemeRegistry.GetTheme(1);

            // Gradient sky layer (behind everything)
            GameObject gradientObj = new GameObject("SkyGradient", typeof(RectTransform), typeof(Image));
            gradientObj.transform.SetParent(canvasObj.transform, false);
            Image gradientImg = gradientObj.GetComponent<Image>();
            gradientImg.sprite = UIDesignSystem.MakeGradientSprite(menuTheme.SkyBottom, menuTheme.SkyTop);
            gradientImg.type = Image.Type.Simple;
            gradientImg.color = Color.white;
            RectTransform gradientRt = gradientObj.GetComponent<RectTransform>();
            gradientRt.anchorMin = Vector2.zero;
            gradientRt.anchorMax = Vector2.one;
            gradientRt.sizeDelta = Vector2.zero;

            // Flat dark overlay for readability (above gradient)
            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(canvasObj.transform, false);
            Image bg = bgObj.GetComponent<Image>();
            bg.color = new Color(0.03f, 0.04f, 0.08f, 0.55f);
            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.sizeDelta = Vector2.zero;

            // Ambient floating particles
            float vw = isPortrait ? 1080f : 1920f;
            float vh = isPortrait ? 1920f : 1080f;
            for (int i = 0; i < 16; i++)
            {
                GameObject pObj = new GameObject($"AmbientP_{i}", typeof(RectTransform), typeof(Image));
                pObj.transform.SetParent(canvasObj.transform, false);
                float pSize = UnityEngine.Random.Range(3f, 9f);
                Image pImg = pObj.GetComponent<Image>();
                pImg.sprite = UIDesignSystem.GetCircleSprite(32);
                RectTransform pRt = pObj.GetComponent<RectTransform>();
                pRt.sizeDelta = new Vector2(pSize, pSize);
                pRt.anchorMin = new Vector2(0.5f, 0.5f);
                pRt.anchorMax = new Vector2(0.5f, 0.5f);
                pRt.anchoredPosition = new Vector2(
                    UnityEngine.Random.Range(-vw * 0.45f, vw * 0.45f),
                    UnityEngine.Random.Range(-vh * 0.45f, vh * 0.45f));
                FloatingParticle fp = pObj.AddComponent<FloatingParticle>();
                fp.Init(menuTheme.AmbientParticleColor, vw, vh);
            }

            // Decorative background card behind logo
            GameObject logoCardObj = new GameObject("LogoBackdrop", typeof(RectTransform), typeof(Image));
            logoCardObj.transform.SetParent(canvasObj.transform, false);
            RectTransform logoCardRt = logoCardObj.GetComponent<RectTransform>();
            logoCardRt.anchoredPosition = new Vector2(0, isPortrait ? 320 : 180);
            logoCardRt.sizeDelta = new Vector2(920, 260);
            Image logoCardImg = logoCardObj.GetComponent<Image>();
            UIDesignSystem.StylePrimaryCard(logoCardImg, true);
            logoCardImg.color = new Color(0.12f, 0.13f, 0.19f, 0.6f);

            // Brand title "TETRIBLOX" in vibrant orange
            GameObject titleObj = new GameObject("BrandTitle", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(logoCardObj.transform, false);
            Text titleText = titleObj.GetComponent<Text>();
            titleText.text = "TETRIBLOX";
            titleText.font = titleFont;
            titleText.fontSize = isPortrait ? 104 : 126;
            titleText.color = new Color(1.0f, 0.62f, 0.08f, 1.0f); // Bright Tetriblox Orange
            titleText.alignment = TextAnchor.MiddleCenter;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchorMin = Vector2.zero;
            titleRt.anchorMax = Vector2.one;
            titleRt.sizeDelta = Vector2.zero;

            // Trigger PopIn animation and attach breathing pulse
            UIAnimation.PopIn(logoCardRt, 0.4f);
            logoCardObj.AddComponent<MainMenuLogoPulse>();

            // Container for buttons
            GameObject buttonsContainer = new GameObject("ButtonsContainer", typeof(RectTransform));
            buttonsContainer.transform.SetParent(canvasObj.transform, false);
            RectTransform containerRt = buttonsContainer.GetComponent<RectTransform>();
            containerRt.anchoredPosition = new Vector2(0, isPortrait ? -160 : -40);
            containerRt.sizeDelta = new Vector2(660, 780);

            // Trigger entrance scale for container
            UIAnimation.PopIn(containerRt, 0.5f);

            // Resolve Services
            var saveService = bootstrapper?.Container.Resolve<Services.Save.ISaveService>();
            _saveService = saveService;
            var eventBus = bootstrapper?.Container.Resolve<IEventBus>();
            _eventBus = eventBus;
            if (eventBus != null)
            {
                eventBus.Subscribe<RewardGrantedEvent>(OnCurrencyRelevantEvent);
                eventBus.Subscribe<ShopPurchaseCompletedEvent>(OnCurrencyRelevantEvent);
            }
            var boosterShopManager = bootstrapper?.Container.Resolve<BoosterShopManager>();
            var dailyRewardManager = bootstrapper?.Container.Resolve<DailyRewardManager>();
            var missionManager = bootstrapper?.Container.Resolve<MissionManager>();
            var achievementManager = bootstrapper?.Container.Resolve<AchievementManager>();
            var dailyChallengeManager = bootstrapper?.Container.Resolve<Tetriblox.Puzzle.Challenges.DailyChallengeManager>();
            var weeklyChallengeManager = bootstrapper?.Container.Resolve<Tetriblox.Puzzle.Challenges.WeeklyChallengeManager>();

            // ── Premium top player info bar (Coins, Diamonds, Level, XP) ──
            if (saveService != null)
            {
                var progress = saveService.CurrentSaveData.Progress;
                var inventory = saveService.CurrentSaveData.Inventory;

                GameObject infoBarObj = new GameObject("PlayerInfoBar", typeof(RectTransform), typeof(Image));
                infoBarObj.transform.SetParent(canvasObj.transform, false);
                RectTransform infoBarRt = infoBarObj.GetComponent<RectTransform>();
                infoBarRt.anchorMin = new Vector2(0.5f, 0.5f);
                infoBarRt.anchorMax = new Vector2(0.5f, 0.5f);
                infoBarRt.pivot = new Vector2(0.5f, 0.5f);
                infoBarRt.anchoredPosition = new Vector2(0, isPortrait ? 520 : 380); // Placed at top with no overlap
                infoBarRt.sizeDelta = new Vector2(isPortrait ? 920 : 1100, 64);
                
                Image infoBarImg = infoBarObj.GetComponent<Image>();
                UIDesignSystem.StylePrimaryCard(infoBarImg, true);
                infoBarImg.color = new Color(0.08f, 0.09f, 0.17f, 0.85f);

                GameObject infoTxtObj = new GameObject("InfoText", typeof(RectTransform), typeof(Text));
                infoTxtObj.transform.SetParent(infoBarObj.transform, false);
                Text infoTxt = infoTxtObj.GetComponent<Text>();
                infoTxt.text = $"🪙 Coins: {inventory.Coins}      💎 Diamonds: {inventory.Gems}      ★ Level: {progress.PlayerLevel}      XP: {progress.PlayerXp} / {progress.XpNeededForNextLevel}";
                infoTxt.font = bodyFont;
                infoTxt.fontSize = 22;
                infoTxt.color = Color.white;
                infoTxt.alignment = TextAnchor.MiddleCenter;
                
                RectTransform infoTxtRt = infoTxtObj.GetComponent<RectTransform>();
                infoTxtRt.anchorMin = Vector2.zero;
                infoTxtRt.anchorMax = Vector2.one;
                infoTxtRt.sizeDelta = Vector2.zero;

                _infoText = infoTxt;

                UIAnimation.PopIn(infoBarRt, 0.35f);
            }

            // 1. PLAY JOURNEY Button (Glossy Green, Large, y = 260)
            GameObject playBtn = CreateFlexibleMenuButton(buttonsContainer.transform, "PlayButton", "★  START JOURNEY  ★", new Color(0.13f, 0.77f, 0.37f, 1f), true, new Vector2(0, 260), new Vector2(560, 120), () =>
            {
                OnPlayClicked();
            }, titleFont, 36);
            if (playBtn != null) playBtn.AddComponent<ButtonPulse>();

            // 2. SHOP (x = -145, y = 140)
            CreateFlexibleMenuButton(buttonsContainer.transform, "ShopButton", "🛒 SHOP", new Color(0.18f, 0.20f, 0.28f, 1f), false, new Vector2(-145, 140), new Vector2(270, 90), () =>
            {
                if (boosterShopManager != null && saveService != null)
                    ShopPresenter.Create(canvasObj.transform, boosterShopManager, saveService, titleFont, bodyFont);
            }, bodyFont, 24);

            // 3. DAILY REWARDS (x = 145, y = 140)
            CreateFlexibleMenuButton(buttonsContainer.transform, "DailyRewardButton", "🎁 DAILY REWARD", new Color(0.18f, 0.20f, 0.28f, 1f), false, new Vector2(145, 140), new Vector2(270, 90), () =>
            {
                if (dailyRewardManager != null && saveService != null)
                    DailyRewardPresenter.Create(canvasObj.transform, dailyRewardManager, saveService, titleFont, bodyFont);
            }, bodyFont, 24);

            // 4. ACHIEVEMENTS (x = -145, y = 30)
            CreateFlexibleMenuButton(buttonsContainer.transform, "AchievementsButton", "🏆 ACHIEVEMENTS", new Color(0.18f, 0.20f, 0.28f, 1f), false, new Vector2(-145, 30), new Vector2(270, 90), () =>
            {
                if (achievementManager != null)
                    AchievementsPresenter.Create(canvasObj.transform, achievementManager, titleFont, bodyFont);
            }, bodyFont, 24);

            // 5. MISSIONS (x = 145, y = 30)
            CreateFlexibleMenuButton(buttonsContainer.transform, "MissionsButton", "📋 MISSIONS", new Color(0.18f, 0.20f, 0.28f, 1f), false, new Vector2(145, 30), new Vector2(270, 90), () =>
            {
                if (missionManager != null)
                    MissionPresenter.Create(canvasObj.transform, missionManager, titleFont, bodyFont);
            }, bodyFont, 24);

            // 6. PROFILE (x = -145, y = -80)
            CreateFlexibleMenuButton(buttonsContainer.transform, "ProfileButton", "👤 PROFILE", new Color(0.18f, 0.20f, 0.28f, 1f), false, new Vector2(-145, -80), new Vector2(270, 90), () =>
            {
                if (saveService != null)
                    PlayerProfilePresenter.Create(canvasObj.transform, saveService, titleFont, bodyFont, () =>
                    {
                        StatisticsPresenter.Create(canvasObj.transform, saveService, titleFont, bodyFont);
                    });
            }, bodyFont, 24);

            // 7. SETTINGS (x = 145, y = -80)
            CreateFlexibleMenuButton(buttonsContainer.transform, "SettingsButton", "SETTINGS", new Color(0.18f, 0.20f, 0.28f, 1f), false, new Vector2(145, -80), new Vector2(270, 90), () =>
            {
                SettingsPresenter.Create(canvasObj.transform, boosterShopManager, missionManager, titleFont, bodyFont);
            }, bodyFont, 24);

            // 8. CHALLENGES (full width, y = -200)
            CreateFlexibleMenuButton(buttonsContainer.transform, "ChallengesButton", "🎯 CHALLENGES", new Color(0.18f, 0.20f, 0.28f, 1f), false, new Vector2(0, -200), new Vector2(560, 80), () =>
            {
                if (dailyChallengeManager != null && weeklyChallengeManager != null)
                    ChallengesPresenter.Create(canvasObj.transform, dailyChallengeManager, weeklyChallengeManager, titleFont, bodyFont);
            }, bodyFont, 24);

            // 9. EXIT Button (Secondary Card Red Tint, y = -300)
            CreateFlexibleMenuButton(buttonsContainer.transform, "ExitButton", "EXIT GAME", new Color(0.24f, 0.16f, 0.20f, 1f), false, new Vector2(0, -300), new Vector2(560, 80), () =>
            {
                Application.Quit();
            }, bodyFont, 24);

            // Footer credits / version
            GameObject footerObj = new GameObject("FooterText", typeof(RectTransform), typeof(Text));
            footerObj.transform.SetParent(canvasObj.transform, false);
            Text footerText = footerObj.GetComponent<Text>();
            footerText.text = "ADVANCED AGENTIC CODING • SPRINT 3 PRODUCTION POLISH";
            footerText.font = bodyFont;
            footerText.fontSize = 22;
            footerText.color = new Color(0.48f, 0.52f, 0.64f, 0.8f);
            footerText.alignment = TextAnchor.MiddleCenter;
            RectTransform footerRt = footerObj.GetComponent<RectTransform>();
            footerRt.anchorMin = new Vector2(0.5f, 0f);
            footerRt.anchorMax = new Vector2(0.5f, 0f);
            footerRt.pivot = new Vector2(0.5f, 0.5f);
            footerRt.anchoredPosition = new Vector2(0, 50);
            footerRt.sizeDelta = new Vector2(900, 40);

            // Sprint 14: respect notches/Dynamic Island/gesture-nav insets. Wraps everything built
            // above; anything created later (e.g. Shop/Mission popups parented directly under
            // canvasObj.transform) intentionally bypasses this, since those are full-screen modal
            // backdrops rather than edge-sensitive content.
            SafeAreaController.WrapExistingChildren(canvasObj.transform);
        }

        private GameObject CreateMenuButton(Transform parent, string name, string label, Color color, bool isPrimary, float yPos, float height, UnityEngine.Events.UnityAction action, Font font, int fontSize)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(parent, false);

            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(560, height);
            rt.anchoredPosition = new Vector2(0, yPos);

            Image img = btnObj.GetComponent<Image>();
            if (isPrimary)
                UIDesignSystem.StyleButton(img, color);
            else
            {
                UIDesignSystem.StyleSecondaryCard(img, false);
                img.color = color;
            }

            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtObj.transform.SetParent(btnObj.transform, false);
            Text txt = txtObj.GetComponent<Text>();
            txt.text = label;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.sizeDelta = Vector2.zero;

            btnObj.GetComponent<Button>();
            TouchButtonJuice juice = btnObj.AddComponent<TouchButtonJuice>();
            juice.OnPressed = () => { action?.Invoke(); };
            return btnObj;
        }

        private GameObject CreateFlexibleMenuButton(Transform parent, string name, string label, Color color, bool isPrimary, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction action, Font font, int fontSize)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(parent, false);

            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            Image img = btnObj.GetComponent<Image>();
            if (isPrimary)
                UIDesignSystem.StyleButton(img, color);
            else
            {
                UIDesignSystem.StyleSecondaryCard(img, false);
                img.color = color;
            }

            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtObj.transform.SetParent(btnObj.transform, false);
            Text txt = txtObj.GetComponent<Text>();
            txt.text = label;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.sizeDelta = Vector2.zero;

            btnObj.GetComponent<Button>();
            TouchButtonJuice juice = btnObj.AddComponent<TouchButtonJuice>();
            juice.OnPressed = () => { action?.Invoke(); };
            return btnObj;
        }

        private void OnPlayClicked()
        {
            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            if (bootstrapper != null)
            {
                var fsm = bootstrapper.Container.Resolve<IGameStateMachine>();
                fsm.TransitionTo<WorldMapState>();
            }
            SceneTransition.LoadScene("WorldMap");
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
    /// Helper component for subtle logo breathing animation on the main menu screen.
    /// </summary>
    public class MainMenuLogoPulse : MonoBehaviour
    {
        private Vector3 _baseScale = Vector3.one;

        private void Start()
        {
            _baseScale = transform.localScale;
        }

        private void Update()
        {
            float wave = Mathf.Sin(Time.time * 2.8f);
            float scale = 1.0f + wave * 0.04f;
            transform.localScale = _baseScale * scale;
        }
    }
}
