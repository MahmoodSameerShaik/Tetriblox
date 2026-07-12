using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Presentation.Theme;
using Tetriblox.Puzzle.Economy;
using Tetriblox.Puzzle.Missions;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// General settings overlay (audio toggles + bottom nav). Extracted from MainMenuPresenter
    /// so any screen (Main Menu, World Map) can open the same settings popup via the shared
    /// BottomNavBar's Settings tab, following the same static Create()/instance Init() pattern
    /// already used by ShopPresenter/MissionPresenter.
    /// </summary>
    public class SettingsPresenter : MonoBehaviour
    {
        public static void Create(Transform parent, BoosterShopManager? boosterShopManager, MissionManager? missionManager, Font titleFont, Font bodyFont)
        {
            GameObject overlay = new GameObject("SettingsOverlay", typeof(RectTransform), typeof(Image), typeof(Canvas), typeof(GraphicRaycaster));
            overlay.transform.SetParent(parent, false);
            overlay.GetComponent<Image>().color = new Color(0.06f, 0.07f, 0.11f, 1.0f);

            Canvas overlayCanvas = overlay.GetComponent<Canvas>();
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = 100;

            RectTransform rt = overlay.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            SettingsPresenter presenter = overlay.AddComponent<SettingsPresenter>();
            presenter.Init(parent, boosterShopManager, missionManager, titleFont, bodyFont);

            Tetriblox.Presentation.Animations.UIAnimation.PopIn(rt, 0.22f);
        }

        private void Init(Transform parent, BoosterShopManager? boosterShopManager, MissionManager? missionManager, Font titleFont, Font bodyFont)
        {
            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            var saveService = bootstrapper?.Container.Resolve<Services.Save.ISaveService>();
            var audioService = bootstrapper?.Container.Resolve<Services.IAudioService>();

            bool musicOn = saveService == null || saveService.CurrentSaveData.Settings.MusicVolume > 0.1f;
            bool soundOn = saveService == null || saveService.CurrentSaveData.Settings.SoundVolume > 0.1f;
            bool vibrationOn = saveService == null || saveService.CurrentSaveData.Settings.VibrationEnabled;

            GameObject backBtnObj = new GameObject("BackButton", typeof(RectTransform), typeof(Image), typeof(Button));
            backBtnObj.transform.SetParent(transform, false);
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
            backBtnObj.GetComponent<Button>().onClick.AddListener(() => Destroy(gameObject));

            GameObject titleObj = new GameObject("TitleText", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(transform, false);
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
            card1.transform.SetParent(transform, false);
            UIDesignSystem.StylePrimaryCard(card1.GetComponent<Image>());
            RectTransform c1Rt = card1.GetComponent<RectTransform>();
            c1Rt.anchorMin = new Vector2(0.5f, 0.5f);
            c1Rt.anchorMax = new Vector2(0.5f, 0.5f);
            c1Rt.pivot = new Vector2(0.5f, 0.5f);
            c1Rt.anchoredPosition = new Vector2(0, 60);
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

            // ── Accessibility card (Sprint 12) ──────────────────────────
            GameObject card2 = new GameObject("AccessibilityCard", typeof(RectTransform), typeof(Image));
            card2.transform.SetParent(transform, false);
            UIDesignSystem.StylePrimaryCard(card2.GetComponent<Image>());
            RectTransform c2Rt = card2.GetComponent<RectTransform>();
            c2Rt.anchorMin = new Vector2(0.5f, 0.5f);
            c2Rt.anchorMax = new Vector2(0.5f, 0.5f);
            c2Rt.pivot = new Vector2(0.5f, 0.5f);
            c2Rt.anchoredPosition = new Vector2(0, -390);
            c2Rt.sizeDelta = new Vector2(960, 440);

            var settings = saveService?.CurrentSaveData.Settings;

            CreateSettingRow(card2.transform, "Vibration", "Reduced Motion", "ReducedMotion", settings?.ReducedMotion ?? false, (val) =>
            {
                if (saveService != null && settings != null) { settings.ReducedMotion = val; saveService.Save(); }
                Tetriblox.Presentation.Animations.UIAnimation.ReducedMotion = val;
            }, 160, bodyFont);

            CreateSettingRow(card2.transform, "Sparkle", "Reduced Particles", "ReducedParticles", settings?.ReducedParticles ?? false, (val) =>
            {
                if (saveService != null && settings != null) { settings.ReducedParticles = val; saveService.Save(); }
                ParticleManager.ReducedParticles = val;
            }, 80, bodyFont);

            CreateSettingRow(card2.transform, "Music", "Large Text", "LargeText", settings?.LargeTextMode ?? false, (val) =>
            {
                if (saveService != null && settings != null) { settings.LargeTextMode = val; saveService.Save(); }
            }, 0, bodyFont);

            CreateSettingRow(card2.transform, "Contrast", "High Contrast", "HighContrast", settings?.HighContrastMode ?? false, (val) =>
            {
                if (saveService != null && settings != null) { settings.HighContrastMode = val; saveService.Save(); }
                UIDesignSystem.HighContrastMode = val;
            }, -80, bodyFont);

            CreateColorBlindRow(card2.transform, settings, saveService, bodyFont, -160);

            // ── Sprint 15: Graphics/Language/Haptics/Notifications + How to Play/Credits ──
            // Scrollable (unlike the two fixed-position cards above) so this section's row count
            // isn't constrained by the remaining screen space below AccessibilityCard.
            var localizationService = bootstrapper?.Container.Resolve<Services.ILocalizationService>();
            CreateMoreCard(titleFont, bodyFont, saveService, settings, localizationService, parent);

            // Subtle version footer - no studio branding, just above the nav bar.
            GameObject versionObj = new GameObject("Version", typeof(RectTransform), typeof(Text));
            versionObj.transform.SetParent(transform, false);
            Text versionText = versionObj.GetComponent<Text>();
            versionText.text = "v1.0.3";
            versionText.font = bodyFont;
            versionText.fontSize = 22;
            versionText.color = new Color(0.40f, 0.44f, 0.56f, 0.6f);
            versionText.alignment = TextAnchor.MiddleCenter;
            RectTransform versionRt = versionObj.GetComponent<RectTransform>();
            versionRt.anchorMin = new Vector2(0.5f, 0f);
            versionRt.anchorMax = new Vector2(0.5f, 0f);
            versionRt.pivot = new Vector2(0.5f, 0f);
            versionRt.anchoredPosition = new Vector2(0, 230);
            versionRt.sizeDelta = new Vector2(300, 40);

            BottomNavBar.Create(transform, bodyFont, BottomNavBar.Tab.Settings,
                onShop: () =>
                {
                    if (boosterShopManager != null && saveService != null)
                        ShopPresenter.Create(parent, boosterShopManager, saveService, titleFont, bodyFont);
                },
                onMissions: () =>
                {
                    if (missionManager != null)
                        MissionPresenter.Create(parent, missionManager, titleFont, bodyFont);
                },
                onHome: () => Destroy(gameObject),
                onInventory: () =>
                {
                    var inventoryService = bootstrapper?.Container.Resolve<Tetriblox.Puzzle.Boosters.IInventoryService>();
                    if (inventoryService != null)
                        InventoryPresenter.Create(parent, inventoryService, titleFont, bodyFont);
                },
                onSettings: null);
        }

        private void CreateSettingRow(Transform parent, string iconName, string labelText, string rowName, bool isON, System.Action<bool> onToggle, float yPos, Font font)
        {
            GameObject rowObj = new GameObject($"Row_{rowName}", typeof(RectTransform), typeof(LayoutElement));
            rowObj.transform.SetParent(parent, false);
            RectTransform rowRt = rowObj.GetComponent<RectTransform>();
            rowRt.anchoredPosition = new Vector2(0, yPos);
            rowRt.sizeDelta = new Vector2(960, 100);
            // Inert unless an ancestor has a LayoutGroup (e.g. the new scrollable "MoreCard") - the
            // existing fixed-position cards above don't, so this doesn't change their behavior.
            rowObj.GetComponent<LayoutElement>().preferredHeight = 100;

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

        private static readonly string[] ColorBlindModes = { "None", "Protanopia", "Deuteranopia", "Tritanopia" };

        /// <summary>Color Blind Mode has 4 states, not 2 - a cycle button instead of a toggle switch.</summary>
        private void CreateColorBlindRow(Transform parent, Services.Save.PlayerSettings? settings, Services.Save.ISaveService? saveService, Font font, float yPos)
        {
            GameObject rowObj = new GameObject("Row_ColorBlindMode", typeof(RectTransform));
            rowObj.transform.SetParent(parent, false);
            RectTransform rowRt = rowObj.GetComponent<RectTransform>();
            rowRt.anchoredPosition = new Vector2(0, yPos);
            rowRt.sizeDelta = new Vector2(960, 100);

            GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textObj.transform.SetParent(rowObj.transform, false);
            Text text = textObj.GetComponent<Text>();
            text.text = "Color Blind Mode";
            text.font = font;
            text.fontSize = 32;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleLeft;
            RectTransform textRt = textObj.GetComponent<RectTransform>();
            textRt.anchoredPosition = new Vector2(-260, 0);
            textRt.sizeDelta = new Vector2(400, 60);

            GameObject cycleBtn = new GameObject("CycleBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            cycleBtn.transform.SetParent(rowObj.transform, false);
            RectTransform btnRt = cycleBtn.GetComponent<RectTransform>();
            btnRt.anchoredPosition = new Vector2(280, 0);
            btnRt.sizeDelta = new Vector2(280, 60);
            UIDesignSystem.StyleSecondaryCard(cycleBtn.GetComponent<Image>());

            GameObject valueTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            valueTxtObj.transform.SetParent(cycleBtn.transform, false);
            Text valueTxt = valueTxtObj.GetComponent<Text>();
            valueTxt.text = settings?.ColorBlindMode ?? "None";
            valueTxt.font = font;
            valueTxt.fontSize = 24;
            valueTxt.color = Color.white;
            valueTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform valueTxtRt = valueTxtObj.GetComponent<RectTransform>();
            valueTxtRt.anchorMin = Vector2.zero;
            valueTxtRt.anchorMax = Vector2.one;
            valueTxtRt.sizeDelta = Vector2.zero;

            cycleBtn.GetComponent<Button>().onClick.AddListener(() =>
            {
                int currentIndex = System.Array.IndexOf(ColorBlindModes, settings?.ColorBlindMode ?? "None");
                string nextMode = ColorBlindModes[(Mathf.Max(0, currentIndex) + 1) % ColorBlindModes.Length];
                if (saveService != null && settings != null) { settings.ColorBlindMode = nextMode; saveService.Save(); }
                GridPresenter.ColorBlindMode = nextMode;
                valueTxt.text = nextMode;
            });
        }

        private static readonly string[] SupportedLanguages = { "en", "es" };
        private static readonly QualityPreset[] QualityPresets = { QualityPreset.Low, QualityPreset.Medium, QualityPreset.High, QualityPreset.Ultra };

        /// <summary>Sprint 15: scrollable card holding Graphics/Language/Haptics/Notifications plus
        /// How to Play / Credits navigation - kept separate from the two fixed-position cards above
        /// so growing this list never risks overlapping them or running off-screen.</summary>
        private void CreateMoreCard(Font titleFont, Font bodyFont, Services.Save.ISaveService? saveService, Services.Save.PlayerSettings? settings, Services.ILocalizationService? localizationService, Transform overlayParent)
        {
            GameObject card3 = new GameObject("MoreCard", typeof(RectTransform), typeof(Image));
            card3.transform.SetParent(transform, false);
            UIDesignSystem.StylePrimaryCard(card3.GetComponent<Image>());
            RectTransform c3Rt = card3.GetComponent<RectTransform>();
            c3Rt.anchorMin = new Vector2(0.5f, 0.5f);
            c3Rt.anchorMax = new Vector2(0.5f, 0.5f);
            c3Rt.pivot = new Vector2(0.5f, 0.5f);
            c3Rt.anchoredPosition = new Vector2(0, -680);
            c3Rt.sizeDelta = new Vector2(960, 320);

            GameObject scrollObj = new GameObject("MoreScrollView", typeof(RectTransform), typeof(ScrollRect));
            scrollObj.transform.SetParent(card3.transform, false);
            RectTransform scrollRt = scrollObj.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.sizeDelta = new Vector2(-40, -30);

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

            VerticalLayoutGroup vlayout = content.GetComponent<VerticalLayoutGroup>();
            vlayout.spacing = 6f;
            vlayout.padding = new RectOffset(8, 8, 8, 8);
            vlayout.childForceExpandHeight = false;
            vlayout.childForceExpandWidth = true;

            ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewRt;
            scroll.content = contentRt;

            bool hapticsOn = settings?.HapticsEnabled ?? true;
            bool notificationsOn = settings?.NotificationsEnabled ?? true;
            var hapticsService = FindFirstObjectByType<Bootstrapper>()?.Container.Resolve<Services.IHapticsService>();
            var notificationService = FindFirstObjectByType<Bootstrapper>()?.Container.Resolve<Services.INotificationService>();

            CreateSettingRow(content.transform, "Vibration", "Haptics", "Haptics", hapticsOn, (val) =>
            {
                if (saveService != null && settings != null) { settings.HapticsEnabled = val; saveService.Save(); }
                hapticsService?.SetEnabled(val);
            }, 0, bodyFont);

            CreateSettingRow(content.transform, "Sound", "Notifications", "Notifications", notificationsOn, (val) =>
            {
                if (saveService != null && settings != null) { settings.NotificationsEnabled = val; saveService.Save(); }
                notificationService?.SetEnabled(val);
            }, 0, bodyFont);

            CreateCycleRow(content.transform, "Graphics", QualityManager.CurrentPreset.ToString(), bodyFont, () =>
            {
                int currentIndex = System.Array.IndexOf(QualityPresets, QualityManager.CurrentPreset);
                QualityPreset next = QualityPresets[(Mathf.Max(0, currentIndex) + 1) % QualityPresets.Length];
                QualityManager.Apply(next);
                return next.ToString();
            });

            CreateCycleRow(content.transform, "Language", localizationService?.CurrentLanguage ?? (settings?.Language ?? "en"), bodyFont, () =>
            {
                string current = localizationService?.CurrentLanguage ?? (settings?.Language ?? "en");
                int currentIndex = System.Array.IndexOf(SupportedLanguages, current);
                string next = SupportedLanguages[(Mathf.Max(0, currentIndex) + 1) % SupportedLanguages.Length];
                localizationService?.SetLanguage(next);
                if (saveService != null && settings != null) { settings.Language = next; saveService.Save(); }
                return next;
            });

            CreateNavigationRow(content.transform, "How to Play", titleFont, bodyFont, () => HowToPlayPresenter.Create(overlayParent, titleFont, bodyFont));
            CreateNavigationRow(content.transform, "Credits", titleFont, bodyFont, () => CreditsPresenter.Create(overlayParent, titleFont, bodyFont));

            var remoteConfig = FindFirstObjectByType<Bootstrapper>()?.Container.Resolve<Services.RemoteConfigManager>();
            CreateNavigationRow(content.transform, "Privacy Policy", titleFont, bodyFont, () =>
                LegalPresenter.Create(overlayParent, "Privacy Policy", remoteConfig?.PrivacyPolicyUrl ?? "", titleFont, bodyFont));
            CreateNavigationRow(content.transform, "Terms of Service", titleFont, bodyFont, () =>
                LegalPresenter.Create(overlayParent, "Terms of Service", remoteConfig?.TermsOfServiceUrl ?? "", titleFont, bodyFont));
        }

        /// <summary>Generic N-state cycle row (Graphics/Language) - same visual shape as
        /// CreateColorBlindRow but parameterized instead of hardcoded to color-blind modes.</summary>
        private void CreateCycleRow(Transform parent, string labelText, string initialValue, Font font, System.Func<string> onCycle)
        {
            GameObject rowObj = new GameObject($"Row_{labelText}", typeof(RectTransform), typeof(LayoutElement));
            rowObj.transform.SetParent(parent, false);
            rowObj.GetComponent<LayoutElement>().preferredHeight = 90;
            RectTransform rowRt = rowObj.GetComponent<RectTransform>();
            rowRt.sizeDelta = new Vector2(900, 90);

            GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textObj.transform.SetParent(rowObj.transform, false);
            Text text = textObj.GetComponent<Text>();
            text.text = labelText;
            text.font = font;
            text.fontSize = 30;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleLeft;
            RectTransform textRt = textObj.GetComponent<RectTransform>();
            textRt.anchoredPosition = new Vector2(-250, 0);
            textRt.sizeDelta = new Vector2(380, 60);

            GameObject cycleBtn = new GameObject("CycleBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            cycleBtn.transform.SetParent(rowObj.transform, false);
            RectTransform btnRt = cycleBtn.GetComponent<RectTransform>();
            btnRt.anchoredPosition = new Vector2(260, 0);
            btnRt.sizeDelta = new Vector2(260, 56);
            UIDesignSystem.StyleSecondaryCard(cycleBtn.GetComponent<Image>());

            GameObject valueTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            valueTxtObj.transform.SetParent(cycleBtn.transform, false);
            Text valueTxt = valueTxtObj.GetComponent<Text>();
            valueTxt.text = initialValue;
            valueTxt.font = font;
            valueTxt.fontSize = 22;
            valueTxt.color = Color.white;
            valueTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform valueTxtRt = valueTxtObj.GetComponent<RectTransform>();
            valueTxtRt.anchorMin = Vector2.zero;
            valueTxtRt.anchorMax = Vector2.one;
            valueTxtRt.sizeDelta = Vector2.zero;

            cycleBtn.GetComponent<Button>().onClick.AddListener(() =>
            {
                valueTxt.text = onCycle();
            });
        }

        /// <summary>Simple "row with a chevron" navigation entry (How to Play / Credits).</summary>
        private void CreateNavigationRow(Transform parent, string labelText, Font titleFont, Font bodyFont, System.Action onPressed)
        {
            GameObject rowObj = new GameObject($"Row_{labelText}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            rowObj.transform.SetParent(parent, false);
            rowObj.GetComponent<LayoutElement>().preferredHeight = 90;
            RectTransform rowRt = rowObj.GetComponent<RectTransform>();
            rowRt.sizeDelta = new Vector2(900, 90);
            UIDesignSystem.StyleSecondaryCard(rowObj.GetComponent<Image>(), false);
            rowObj.GetComponent<Image>().color = new Color(0.14f, 0.16f, 0.24f, 0.7f);

            GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textObj.transform.SetParent(rowObj.transform, false);
            Text text = textObj.GetComponent<Text>();
            text.text = labelText;
            text.font = titleFont;
            text.fontSize = 28;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleLeft;
            RectTransform textRt = textObj.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.anchoredPosition = new Vector2(40, 0);
            textRt.sizeDelta = new Vector2(-80, 0);

            GameObject chevronObj = new GameObject("Chevron", typeof(RectTransform), typeof(Text));
            chevronObj.transform.SetParent(rowObj.transform, false);
            Text chevronTxt = chevronObj.GetComponent<Text>();
            chevronTxt.text = "›";
            chevronTxt.font = titleFont;
            chevronTxt.fontSize = 32;
            chevronTxt.color = new Color(0.6f, 0.63f, 0.72f, 1f);
            chevronTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform chevronRt = chevronObj.GetComponent<RectTransform>();
            chevronRt.anchorMin = new Vector2(1, 0.5f);
            chevronRt.anchorMax = new Vector2(1, 0.5f);
            chevronRt.pivot = new Vector2(1, 0.5f);
            chevronRt.anchoredPosition = new Vector2(-30, 0);
            chevronRt.sizeDelta = new Vector2(40, 60);

            TouchButtonJuice juice = rowObj.AddComponent<TouchButtonJuice>();
            juice.OnPressed = onPressed;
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
            else if (name == "Sparkle")
            {
                DrawSparkle(tex, 32, 32, 20, color);
                DrawSparkle(tex, 16, 46, 8, color);
                DrawSparkle(tex, 48, 16, 8, color);
            }
            else if (name == "Contrast")
            {
                for (int x = 0; x < size; x++)
                {
                    for (int y = 0; y < size; y++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(32, 32));
                        if (d > 26f) continue;
                        tex.SetPixel(x, y, x < 32 ? new Color(0.08f, 0.08f, 0.1f, 1f) : Color.white);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>Simple 4-point sparkle/star shape, used to build the "Sparkle" settings icon.</summary>
        private static void DrawSparkle(Texture2D tex, int cx, int cy, int radius, Color color)
        {
            for (int x = Mathf.Max(0, cx - radius); x < Mathf.Min(tex.width, cx + radius); x++)
            {
                for (int y = Mathf.Max(0, cy - radius); y < Mathf.Min(tex.height, cy + radius); y++)
                {
                    int dx = Mathf.Abs(x - cx);
                    int dy = Mathf.Abs(y - cy);
                    // Diamond/star silhouette: thin along the axes, tapering to points.
                    if (dx + dy <= radius && (dx <= 1 || dy <= 1 || dx + dy <= radius * 0.4f))
                    {
                        tex.SetPixel(x, y, color);
                    }
                }
            }
        }
    }
}
