using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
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
        private void Start()
        {
            CreateUI();
        }

        private void CreateUI()
        {
            bool isPortrait = Screen.width < Screen.height;
            var bootstrapper = FindObjectOfType<Bootstrapper>();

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
            containerRt.sizeDelta = new Vector2(660, 680);

            // Trigger entrance scale for container
            UIAnimation.PopIn(containerRt, 0.5f);

            // Resolve Services
            var saveService = bootstrapper?.Container.Resolve<Services.Save.ISaveService>();
            var boosterShopManager = bootstrapper?.Container.Resolve<BoosterShopManager>();
            var dailyRewardManager = bootstrapper?.Container.Resolve<DailyRewardManager>();
            var missionManager = bootstrapper?.Container.Resolve<MissionManager>();
            var achievementManager = bootstrapper?.Container.Resolve<AchievementManager>();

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
                ShowSettingsPopup(canvasObj, titleFont, bodyFont, boosterShopManager, missionManager);
            }, bodyFont, 24);

            // 8. EXIT Button (Secondary Card Red Tint, y = -200)
            CreateFlexibleMenuButton(buttonsContainer.transform, "ExitButton", "EXIT GAME", new Color(0.24f, 0.16f, 0.20f, 1f), false, new Vector2(0, -200), new Vector2(560, 80), () =>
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

        private void ShowSettingsPopup(GameObject parentCanvas, Font titleFont, Font bodyFont, BoosterShopManager? boosterShopManager, MissionManager? missionManager)
        {
            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            var saveService = bootstrapper?.Container.Resolve<Services.Save.ISaveService>();
            var audioService = bootstrapper?.Container.Resolve<Services.IAudioService>();

            bool musicOn = saveService == null || saveService.CurrentSaveData.Settings.MusicVolume > 0.1f;
            bool soundOn = saveService == null || saveService.CurrentSaveData.Settings.SoundVolume > 0.1f;
            bool vibrationOn = saveService == null || saveService.CurrentSaveData.Settings.VibrationEnabled;
            bool powerSaverOn = saveService == null || saveService.CurrentSaveData.Settings.PowerSaverEnabled;

            GameObject sOverlay = new GameObject("SettingsOverlay", typeof(RectTransform), typeof(Image), typeof(Canvas), typeof(GraphicRaycaster));
            sOverlay.transform.SetParent(parentCanvas.transform, false);
            sOverlay.GetComponent<Image>().color = new Color(0.06f, 0.07f, 0.11f, 1.0f);

            Canvas overlayCanvas = sOverlay.GetComponent<Canvas>();
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = 100;

            RectTransform sRt = sOverlay.GetComponent<RectTransform>();
            sRt.anchorMin = Vector2.zero;
            sRt.anchorMax = Vector2.one;
            sRt.sizeDelta = Vector2.zero;

            GameObject backBtnObj = new GameObject("BackButton", typeof(RectTransform), typeof(Image), typeof(Button));
            backBtnObj.transform.SetParent(sOverlay.transform, false);
            RectTransform backRt = backBtnObj.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0f, 1f);
            backRt.anchorMax = new Vector2(0f, 1f);
            backRt.pivot = new Vector2(0.5f, 0.5f);
            backRt.anchoredPosition = new Vector2(100, -100);
            backRt.sizeDelta = new Vector2(80, 80);

            Image backImg = backBtnObj.GetComponent<Image>();
            UIDesignSystem.StyleSecondaryCard(backImg);
            backImg.sprite = GetSettingsIcon("Back");
            backImg.color = Color.white;
            backBtnObj.GetComponent<Button>().onClick.AddListener(() => Destroy(sOverlay));

            GameObject titleObj = new GameObject("TitleText", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(sOverlay.transform, false);
            Text titleText = titleObj.GetComponent<Text>();
            titleText.text = "General settings";
            titleText.font = titleFont;
            titleText.fontSize = 44;
            titleText.color = Color.white;
            titleText.alignment = TextAnchor.MiddleLeft;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(0f, 1f);
            titleRt.pivot = new Vector2(0f, 0.5f);
            titleRt.anchoredPosition = new Vector2(180, -100);
            titleRt.sizeDelta = new Vector2(600, 80);

            GameObject card1 = new GameObject("AudioCard", typeof(RectTransform), typeof(Image));
            card1.transform.SetParent(sOverlay.transform, false);
            UIDesignSystem.StylePrimaryCard(card1.GetComponent<Image>());
            RectTransform c1Rt = card1.GetComponent<RectTransform>();
            c1Rt.anchorMin = new Vector2(0.5f, 1f);
            c1Rt.anchorMax = new Vector2(0.5f, 1f);
            c1Rt.pivot = new Vector2(0.5f, 1f);
            c1Rt.anchoredPosition = new Vector2(0, -220);
            c1Rt.sizeDelta = new Vector2(960, 420);

            CreateSettingRow(card1.transform, "Music", "Music", "Music", musicOn, (val) =>
            {
                if (saveService != null) { saveService.CurrentSaveData.Settings.MusicVolume = val ? 1f : 0f; saveService.Save(); }
                if (audioService != null) audioService.SetMusicVolume(val ? 1f : 0f);
            }, 120, bodyFont);

            CreateSettingRow(card1.transform, "Sound", "Sounds", "Sound", soundOn, (val) =>
            {
                if (saveService != null) { saveService.CurrentSaveData.Settings.SoundVolume = val ? 1f : 0f; saveService.Save(); }
                if (audioService != null) audioService.SetSFXVolume(val ? 1f : 0f);
            }, 0, bodyFont);

            CreateSettingRow(card1.transform, "Vibration", "Vibrations", "Vibration", vibrationOn, (val) =>
            {
                if (saveService != null) { saveService.CurrentSaveData.Settings.VibrationEnabled = val; saveService.Save(); }
            }, -120, bodyFont);

            GameObject card2 = new GameObject("PowerCard", typeof(RectTransform), typeof(Image));
            card2.transform.SetParent(sOverlay.transform, false);
            UIDesignSystem.StylePrimaryCard(card2.GetComponent<Image>());
            RectTransform c2Rt = card2.GetComponent<RectTransform>();
            c2Rt.anchorMin = new Vector2(0.5f, 1f);
            c2Rt.anchorMax = new Vector2(0.5f, 1f);
            c2Rt.pivot = new Vector2(0.5f, 1f);
            c2Rt.anchoredPosition = new Vector2(0, -680);
            c2Rt.sizeDelta = new Vector2(960, 240);

            GameObject psTitleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            psTitleObj.transform.SetParent(card2.transform, false);
            Text psTitle = psTitleObj.GetComponent<Text>();
            psTitle.text = "Power Saver";
            psTitle.font = bodyFont;
            psTitle.fontSize = 32;
            psTitle.color = Color.white;
            psTitle.alignment = TextAnchor.MiddleLeft;
            RectTransform psTitleRt = psTitleObj.GetComponent<RectTransform>();
            psTitleRt.anchoredPosition = new Vector2(-220, 40);
            psTitleRt.sizeDelta = new Vector2(400, 50);

            GameObject psDescObj = new GameObject("Desc", typeof(RectTransform), typeof(Text));
            psDescObj.transform.SetParent(card2.transform, false);
            Text psDesc = psDescObj.GetComponent<Text>();
            psDesc.text = "Lowers your framerate so the battery lasts longer";
            psDesc.font = bodyFont;
            psDesc.fontSize = 22;
            psDesc.color = new Color(0.48f, 0.52f, 0.64f, 0.8f);
            psDesc.alignment = TextAnchor.MiddleLeft;
            RectTransform psDescRt = psDescObj.GetComponent<RectTransform>();
            psDescRt.anchoredPosition = new Vector2(-20, -40);
            psDescRt.sizeDelta = new Vector2(800, 80);

            CreateToggleSwitch(card2.transform, new Vector2(360, 0), powerSaverOn, (val) =>
            {
                if (saveService != null) { saveService.CurrentSaveData.Settings.PowerSaverEnabled = val; saveService.Save(); }
                Application.targetFrameRate = val ? 30 : 60;
            });

            GameObject card3 = new GameObject("StudioCard", typeof(RectTransform), typeof(Image));
            card3.transform.SetParent(sOverlay.transform, false);
            UIDesignSystem.StylePrimaryCard(card3.GetComponent<Image>());
            RectTransform c3Rt = card3.GetComponent<RectTransform>();
            c3Rt.anchorMin = new Vector2(0.5f, 1f);
            c3Rt.anchorMax = new Vector2(0.5f, 1f);
            c3Rt.pivot = new Vector2(0.5f, 1f);
            c3Rt.anchoredPosition = new Vector2(0, -960);
            c3Rt.sizeDelta = new Vector2(960, 140);

            GameObject infoIconObj = new GameObject("InfoIcon", typeof(RectTransform), typeof(Image));
            infoIconObj.transform.SetParent(card3.transform, false);
            Image infoIcon = infoIconObj.GetComponent<Image>();
            infoIcon.sprite = GetSettingsIcon("Info");
            infoIcon.color = Color.white;
            RectTransform infoIconRt = infoIconObj.GetComponent<RectTransform>();
            infoIconRt.anchoredPosition = new Vector2(-380, 0);
            infoIconRt.sizeDelta = new Vector2(64, 64);

            GameObject stTitleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            stTitleObj.transform.SetParent(card3.transform, false);
            Text stTitle = stTitleObj.GetComponent<Text>();
            stTitle.text = "Endlix Studio";
            stTitle.font = bodyFont;
            stTitle.fontSize = 32;
            stTitle.color = Color.white;
            stTitle.alignment = TextAnchor.MiddleLeft;
            RectTransform stTitleRt = stTitleObj.GetComponent<RectTransform>();
            stTitleRt.anchoredPosition = new Vector2(-150, 0);
            stTitleRt.sizeDelta = new Vector2(400, 60);

            GameObject versionObj = new GameObject("Version", typeof(RectTransform), typeof(Text));
            versionObj.transform.SetParent(card3.transform, false);
            Text versionText = versionObj.GetComponent<Text>();
            versionText.text = "v1.0.3";
            versionText.font = bodyFont;
            versionText.fontSize = 28;
            versionText.color = new Color(0.48f, 0.52f, 0.64f, 0.8f);
            versionText.alignment = TextAnchor.MiddleRight;
            RectTransform versionRt = versionObj.GetComponent<RectTransform>();
            versionRt.anchoredPosition = new Vector2(250, 0);
            versionRt.sizeDelta = new Vector2(300, 60);

            GameObject tabBar = new GameObject("TabBar", typeof(RectTransform), typeof(Image));
            tabBar.transform.SetParent(sOverlay.transform, false);
            Image tabBg = tabBar.GetComponent<Image>();
            UIDesignSystem.StyleSecondaryCard(tabBg);
            tabBg.color = new Color(0.08f, 0.09f, 0.16f, 1f);
            RectTransform tbRt = tabBar.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0.5f, 0f);
            tbRt.anchorMax = new Vector2(0.5f, 0f);
            tbRt.pivot = new Vector2(0.5f, 0f);
            tbRt.anchoredPosition = new Vector2(0, 40);
            tbRt.sizeDelta = new Vector2(1080, 160);

            CreateTabButton(tabBar.transform, "Shop", -360, "Shop", () =>
            {
                if (boosterShopManager != null && saveService != null)
                    ShopPresenter.Create(parentCanvas.transform, boosterShopManager, saveService, titleFont, bodyFont);
            }, bodyFont, false);
            CreateTabButton(tabBar.transform, "Missions", -180, "Missions", () =>
            {
                if (missionManager != null)
                    MissionPresenter.Create(parentCanvas.transform, missionManager, titleFont, bodyFont);
            }, bodyFont, false);
            CreateTabButton(tabBar.transform, "Home", 0, "Home", () => Destroy(sOverlay), bodyFont, false);
            CreateTabButton(tabBar.transform, "Themes", 180, "Themes", () => ShowToast(sOverlay, "Coming soon in Sprint 4!", bodyFont), bodyFont, false);
            CreateTabButton(tabBar.transform, "Settings", 360, "Settings", null, bodyFont, true);
        }

        private void CreateSettingRow(Transform parent, string iconName, string labelText, string rowName, bool isON, System.Action<bool> onToggle, float yPos, Font font)
        {
            GameObject rowObj = new GameObject($"Row_{rowName}", typeof(RectTransform));
            rowObj.transform.SetParent(parent, false);
            RectTransform rowRt = rowObj.GetComponent<RectTransform>();
            rowRt.anchoredPosition = new Vector2(0, yPos);
            rowRt.sizeDelta = new Vector2(960, 100);

            GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(rowObj.transform, false);
            Image iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = GetSettingsIcon(iconName);
            iconImg.color = Color.white;
            RectTransform iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchoredPosition = new Vector2(-380, 0);
            iconRt.sizeDelta = new Vector2(64, 64);

            GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textObj.transform.SetParent(rowObj.transform, false);
            Text text = textObj.GetComponent<Text>();
            text.text = labelText;
            text.font = font;
            text.fontSize = 32;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleLeft;
            RectTransform textRt = textObj.GetComponent<RectTransform>();
            textRt.anchoredPosition = new Vector2(-150, 0);
            textRt.sizeDelta = new Vector2(400, 60);

            CreateToggleSwitch(rowObj.transform, new Vector2(360, 0), isON, onToggle);
        }

        private GameObject CreateToggleSwitch(Transform parent, Vector2 pos, bool initialState, System.Action<bool> onToggle)
        {
            GameObject bgObj = new GameObject("ToggleBg", typeof(RectTransform), typeof(Image), typeof(Button));
            bgObj.transform.SetParent(parent, false);
            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchoredPosition = pos;
            bgRt.sizeDelta = new Vector2(110, 60);

            Image bgImage = bgObj.GetComponent<Image>();
            UIDesignSystem.StyleSecondaryCard(bgImage);

            GameObject handleObj = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleObj.transform.SetParent(bgObj.transform, false);
            RectTransform handleRt = handleObj.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(46, 46);
            handleRt.anchoredPosition = new Vector2(initialState ? 24 : -24, 0);

            Image handleImage = handleObj.GetComponent<Image>();
            UIDesignSystem.StylePrimaryCard(handleImage);
            handleImage.color = Color.white;

            bool isState = initialState;
            bgImage.color = isState ? new Color(0.388f, 0.40f, 0.945f, 1f) : new Color(0.18f, 0.20f, 0.28f, 1f);

            bgObj.GetComponent<Button>().onClick.AddListener(() =>
            {
                isState = !isState;
                onToggle(isState);
                
                bgImage.color = isState ? new Color(0.388f, 0.40f, 0.945f, 1f) : new Color(0.18f, 0.20f, 0.28f, 1f);
                StartCoroutine(AnimateToggleHandle(handleRt, isState ? 24f : -24f));
            });

            return bgObj;
        }

        private IEnumerator AnimateToggleHandle(RectTransform handleRt, float targetX)
        {
            float duration = 0.12f;
            float elapsed = 0f;
            Vector2 startPos = handleRt.anchoredPosition;
            Vector2 endPos = new Vector2(targetX, 0);
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                handleRt.anchoredPosition = Vector2.Lerp(startPos, endPos, elapsed / duration);
                yield return null;
            }
            handleRt.anchoredPosition = endPos;
        }

        private void CreateTabButton(Transform parent, string label, float xPos, string name, UnityEngine.Events.UnityAction? action, Font font, bool isSelected)
        {
            GameObject tabObj = new GameObject(name, typeof(RectTransform), typeof(Button));
            tabObj.transform.SetParent(parent, false);
            RectTransform tabRt = tabObj.GetComponent<RectTransform>();
            tabRt.anchoredPosition = new Vector2(xPos, 0);
            tabRt.sizeDelta = new Vector2(160, 140);

            GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textObj.transform.SetParent(tabObj.transform, false);
            Text text = textObj.GetComponent<Text>();
            text.text = label;
            text.font = font;
            text.fontSize = 24;
            text.color = isSelected ? new Color(0.388f, 0.40f, 0.945f, 1f) : new Color(0.48f, 0.52f, 0.64f, 0.8f);
            text.alignment = TextAnchor.MiddleCenter;
            RectTransform textRt = textObj.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.sizeDelta = Vector2.zero;

            if (action != null)
            {
                tabObj.GetComponent<Button>().onClick.AddListener(action);
            }
        }

        private void ShowToast(GameObject parentCanvas, string text, Font font)
        {
            GameObject toastObj = new GameObject("Toast", typeof(RectTransform), typeof(Image));
            toastObj.transform.SetParent(parentCanvas.transform, false);
            
            Image img = toastObj.GetComponent<Image>();
            UIDesignSystem.StylePrimaryCard(img);
            img.color = new Color(0.14f, 0.17f, 0.28f, 0.95f);

            RectTransform toastRt = toastObj.GetComponent<RectTransform>();
            toastRt.anchorMin = new Vector2(0.5f, 0.5f);
            toastRt.anchorMax = new Vector2(0.5f, 0.5f);
            toastRt.pivot = new Vector2(0.5f, 0.5f);
            toastRt.anchoredPosition = new Vector2(0, 0);
            toastRt.sizeDelta = new Vector2(600, 100);

            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtObj.transform.SetParent(toastObj.transform, false);
            Text txt = txtObj.GetComponent<Text>();
            txt.text = text;
            txt.font = font;
            txt.fontSize = 28;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.sizeDelta = Vector2.zero;

            Destroy(toastObj, 1.8f);
        }

        private Sprite GetSettingsIcon(string name)
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size);
            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                    tex.SetPixel(x, y, new Color(0, 0, 0, 0));

            Color color = new Color(0.388f, 0.40f, 0.945f, 1f);

            if (name == "Back")
            {
                for (int x = 20; x < 44; x++)
                {
                    int targetY1 = 32 + (x - 32);
                    int targetY2 = 32 - (x - 32);
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        tex.SetPixel(x, targetY1 + dy, Color.white);
                        tex.SetPixel(x, targetY2 + dy, Color.white);
                    }
                }
            }
            else if (name == "Music")
            {
                for (int x = 22; x <= 26; x++)
                    for (int y = 14; y <= 48; y++)
                        tex.SetPixel(x, y, color);

                for (int x = 12; x <= 22; x++)
                    for (int y = 14; y <= 22; y++)
                        if ((x - 17) * (x - 17) + (y - 18) * (y - 18) <= 25)
                            tex.SetPixel(x, y, color);

                for (int x = 26; x <= 38; x++)
                    for (int y = 42; y <= 48; y++)
                        tex.SetPixel(x, y, color);
            }
            else if (name == "Sound")
            {
                for (int x = 15; x <= 25; x++)
                    for (int y = 22; y <= 42; y++)
                        tex.SetPixel(x, y, color);

                for (int y = 14; y <= 50; y++)
                {
                    int w = Mathf.Abs(y - 32);
                    if (w <= 18)
                    {
                        for (int x = 25; x <= 25 + (18 - w); x++)
                            tex.SetPixel(x, y, color);
                    }
                }
                for (int x = 38; x <= 46; x++)
                {
                    for (int y = 20; y <= 44; y++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(25, 32));
                        if (d >= 18f && d <= 21f) tex.SetPixel(x, y, color);
                    }
                }
            }
            else if (name == "Vibration")
            {
                for (int x = 10; x <= 54; x++)
                {
                    float angle = (x - 32f) / 44f * 4f * Mathf.PI;
                    int y = 32 + Mathf.RoundToInt(8f * Mathf.Sin(angle));
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        tex.SetPixel(x, y + dy, color);
                    }
                }
            }
            else if (name == "Info")
            {
                for (int x = 0; x < size; x++)
                {
                    for (int y = 0; y < size; y++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(32, 32));
                        if (d >= 22f && d <= 25f) tex.SetPixel(x, y, color);
                    }
                }
                for (int x = 30; x <= 34; x++)
                    for (int y = 40; y <= 44; y++)
                        tex.SetPixel(x, y, color);
                for (int x = 30; x <= 34; x++)
                    for (int y = 20; y <= 34; y++)
                        tex.SetPixel(x, y, color);
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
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
