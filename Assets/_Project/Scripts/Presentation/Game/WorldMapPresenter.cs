using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Tetriblox.Infrastructure.State;
using Tetriblox.Services.Save;
using Tetriblox.Presentation.Theme;
using Tetriblox.Presentation.Animations;
using Tetriblox.Puzzle.Economy;
using Tetriblox.Puzzle.Levels;
using Tetriblox.Puzzle.Missions;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Premium World Map presenter.
    /// Theme-driven background, decorated level nodes with shadow/glow/platform stacks,
    /// winding snake path, auto-scroll to current level, and unlock animation sequence.
    /// Preserves all save/navigation/admin logic from previous sprints.
    /// </summary>
    public class WorldMapPresenter : MonoBehaviour
    {
        private ISaveService? _saveService;
        private IGameStateMachine? _stateMachine;

        public static string SelectedLevelId = "level_1_01";

        // UI references updated each frame
        private Text? _keysText;
        private Text? _timerText;
        private Text? _chestButtonText;
        private GameObject? _canvasObj;
        private Font _titleFont = null!;
        private Font _bodyFont = null!;
        private GameObject? _detailPopupObj;
        private ScrollRect? _scrollRect;

        // Level node containers for unlock animation
        private readonly Dictionary<int, RectTransform> _nodeContainers = new();
        private readonly Dictionary<int, Image> _pathSegments = new();

        // World theme
        private WorldTheme? _theme;

        // Content panel dimensions
        private const float ContentWidth = 760f;
        private const float NodeSpacingY = 190f;

        private void Start()
        {
            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            if (bootstrapper != null)
            {
                _saveService = bootstrapper.Container.Resolve<ISaveService>();
                _stateMachine = bootstrapper.Container.Resolve<IGameStateMachine>();
                _saveService.UpdateKeyRegeneration();
            }

            int world = _saveService?.CurrentSaveData.Progress.CurrentWorld ?? 1;
            _theme = WorldThemeRegistry.GetTheme(world);

            var animator = gameObject.GetComponent<WorldBackgroundAnimator>();
            if (animator == null) animator = gameObject.AddComponent<WorldBackgroundAnimator>();
            if (_theme != null) animator.ChangeTheme(_theme.NodeStyle);

            CreateUI();
            CheckForUnlockAnimation();
        }

        private void Update()
        {
            if (_saveService != null && Time.frameCount % 30 == 0)
            {
                _saveService.UpdateKeyRegeneration();
                UpdateHeaderUI();
            }
        }

        // ─────────────────────────────────────────────────────
        // MAIN UI CONSTRUCTION
        // ─────────────────────────────────────────────────────

        private void CreateUI()
        {
            if (_saveService == null || _theme == null) return;

            bool isPortrait = Screen.width < Screen.height;
            float virtualWidth  = isPortrait ? 1080f : 1920f;
            float virtualHeight = isPortrait ? 1920f : 1080f;

            _titleFont = GetBestFont("Fonts/Outfit-Bold", "LegacyRuntime.ttf");
            _bodyFont  = GetBestFont("Fonts/Outfit-Regular", "LegacyRuntime.ttf");

            // EventSystem
            if (UnityEngine.EventSystems.EventSystem.current == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            // Root canvas
            GameObject canvasObj = new GameObject("WorldMapCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(virtualWidth, virtualHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();
            _canvasObj = canvasObj;

            // ── Background layers ──────────────────────────
            BuildBackground(canvasObj.transform, virtualWidth, virtualHeight);

            // ── Header ────────────────────────────────────
            BuildHeader(canvasObj.transform, isPortrait);

            // ── Scroll area with winding path + nodes ──────
            BuildScrollArea(canvasObj.transform, isPortrait, virtualWidth, virtualHeight);

            // ── Global bottom navigation (same bar shown in Settings) ──
            BuildBottomNav(canvasObj.transform);

            // ── Auto scroll to current level ───────────────
            StartCoroutine(AutoScrollToCurrentLevel());

            // Sprint 14: respect notches/Dynamic Island/gesture-nav insets. Wraps everything built
            // above (background/header/scroll area/bottom nav); popups later parented directly
            // under _canvasObj.transform intentionally bypass this (full-screen modal backdrops).
            SafeAreaController.WrapExistingChildren(canvasObj.transform);
        }

        private void BuildBottomNav(Transform parent)
        {
            if (_titleFont == null || _bodyFont == null) return;

            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            var boosterShopManager = bootstrapper?.Container.Resolve<BoosterShopManager>();
            var missionManager = bootstrapper?.Container.Resolve<MissionManager>();
            var inventoryService = bootstrapper?.Container.Resolve<Tetriblox.Puzzle.Boosters.IInventoryService>();
            Font titleFont = _titleFont;
            Font bodyFont = _bodyFont;

            BottomNavBar.Create(parent, bodyFont, BottomNavBar.Tab.None,
                onShop: () =>
                {
                    if (boosterShopManager != null && _saveService != null)
                        ShopPresenter.Create(parent, boosterShopManager, _saveService, titleFont, bodyFont);
                },
                onMissions: () =>
                {
                    if (missionManager != null)
                        MissionPresenter.Create(parent, missionManager, titleFont, bodyFont);
                },
                onHome: () =>
                {
                    if (_stateMachine != null) _stateMachine.TransitionTo<MainMenuState>();
                    SceneTransition.LoadScene("MainMenu");
                },
                onInventory: () =>
                {
                    if (inventoryService != null)
                        InventoryPresenter.Create(parent, inventoryService, titleFont, bodyFont);
                },
                onSettings: () => SettingsPresenter.Create(parent, boosterShopManager, missionManager, titleFont, bodyFont));
        }

        private void OpenNextChest(Transform parent)
        {
            if (_saveService == null || _titleFont == null || _bodyFont == null) return;
            var saveData = _saveService.CurrentSaveData;

            if (saveData.Inventory.OwnedChests.Count == 0)
            {
                if (_chestButtonText != null)
                {
                    string original = _chestButtonText.text;
                    _chestButtonText.text = "NO CHESTS";
                    _chestButtonText.color = Color.red;
                    StartCoroutine(RestoreChestButtonText(original));
                }
                return;
            }

            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            var chestManager = bootstrapper?.Container.Resolve<Tetriblox.Puzzle.Economy.ChestManager>();
            if (chestManager == null) return;

            string chestType = saveData.Inventory.OwnedChests[0];
            var result = chestManager.OpenChest(chestType);
            if (result != null)
            {
                ChestOpeningSequence.Create(parent, result, _titleFont, _bodyFont, onClose: () => UpdateHeaderUI());
            }
        }

        private IEnumerator RestoreChestButtonText(string original)
        {
            yield return new WaitForSeconds(1.2f);
            if (_chestButtonText != null)
            {
                _chestButtonText.color = new Color(1f, 0.85f, 0.3f, 1f);
            }
            UpdateHeaderUI();
        }

        // ─────────────────────────────────────────────────────
        // BACKGROUND LAYERS
        // ─────────────────────────────────────────────────────

        private void BuildBackground(Transform parent, float w, float h)
        {
            if (_theme == null) return;

            // Layer 1: Sky gradient (full screen)
            GameObject skyObj = new GameObject("SkyGradient", typeof(RectTransform), typeof(Image));
            skyObj.transform.SetParent(parent, false);
            Image skyImg = skyObj.GetComponent<Image>();
            skyImg.sprite = UIDesignSystem.MakeGradientSprite(_theme.SkyBottom, _theme.SkyTop);
            skyImg.type = Image.Type.Simple;
            skyImg.color = Color.white;
            SetFullScreen(skyObj.GetComponent<RectTransform>());

            // Layer 2: Far silhouette (horizon suggestion)
            CreateSilhouette(parent, w, h * 0.28f, _theme.SilhouetteFarColor, -h * 0.2f);
            // Layer 3: Near silhouette (ground)
            CreateSilhouette(parent, w, h * 0.18f, _theme.SilhouetteNearColor, -h * 0.36f);

            // Layer 4: Fog band (horizontal strip)
            GameObject fogObj = new GameObject("FogBand", typeof(RectTransform), typeof(Image));
            fogObj.transform.SetParent(parent, false);
            Image fogImg = fogObj.GetComponent<Image>();
            Color fogColor = _theme.FogColor;
            fogColor.a = _theme.FogAlpha;
            fogImg.color = fogColor;
            RectTransform fogRt = fogObj.GetComponent<RectTransform>();
            fogRt.anchorMin = new Vector2(0f, 0.25f);
            fogRt.anchorMax = new Vector2(1f, 0.48f);
            fogRt.sizeDelta = Vector2.zero;

            // Layer 5: Floating ambient particles
            for (int i = 0; i < 18; i++)
                CreateAmbientParticle(parent, w, h);
        }

        private void CreateSilhouette(Transform parent, float w, float height, Color color, float anchoredY)
        {
            // Simple flat-topped trapezoid: a rectangle clipped at the top-left/right corners
            // Represented as a solid rounded-bottom rectangle Image
            GameObject obj = new GameObject("Silhouette", typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            Image img = obj.GetComponent<Image>();
            img.color = color;

            // Generate a simple silhouette texture: solid bottom half, jagged-edge top
            Texture2D tex = new Texture2D(4, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
            {
                float edgeFade = Mathf.Clamp01((float)y / 12f); // soft top edge
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, edgeFade));
            }
            tex.Apply();
            img.sprite = Sprite.Create(tex, new Rect(0, 0, 4, 64), new Vector2(0.5f, 0f));
            img.type = Image.Type.Simple;

            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot     = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, anchoredY + height * 0.5f);
            rt.sizeDelta = new Vector2(0f, height);
        }

        private void CreateAmbientParticle(Transform parent, float w, float h)
        {
            if (_theme == null) return;
            GameObject pObj = new GameObject("AmbientParticle", typeof(RectTransform), typeof(Image));
            pObj.transform.SetParent(parent, false);

            float size = UnityEngine.Random.Range(3f, 8f);
            Image img = pObj.GetComponent<Image>();
            img.sprite = UIDesignSystem.GetCircleSprite(32);
            img.color = _theme.AmbientParticleColor;

            RectTransform rt = pObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size, size);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(
                UnityEngine.Random.Range(-w * 0.45f, w * 0.45f),
                UnityEngine.Random.Range(-h * 0.48f, h * 0.48f)
            );

            FloatingParticle fp = pObj.AddComponent<FloatingParticle>();
            fp.Init(_theme.AmbientParticleColor, w, h);
        }

        // ─────────────────────────────────────────────────────
        // HEADER
        // ─────────────────────────────────────────────────────

        private void BuildHeader(Transform parent, bool isPortrait)
        {
            if (_theme == null || _saveService == null) return;
            var saveData = _saveService.CurrentSaveData;
            int world = saveData.Progress.CurrentWorld;

            GameObject headerObj = new GameObject("HeaderBar", typeof(RectTransform), typeof(Image));
            headerObj.transform.SetParent(parent, false);
            RectTransform headerRt = headerObj.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot     = new Vector2(0.5f, 1f);
            headerRt.anchoredPosition = Vector2.zero;
            headerRt.sizeDelta = new Vector2(0f, 120f);

            Image headerImg = headerObj.GetComponent<Image>();
            headerImg.color = new Color(_theme.SkyTop.r, _theme.SkyTop.g, _theme.SkyTop.b, 0.92f);

            // World name stacked vertically in the center
            GameObject worldLbl = new GameObject("WorldName", typeof(RectTransform), typeof(Text));
            worldLbl.transform.SetParent(headerObj.transform, false);
            Text worldTxt = worldLbl.GetComponent<Text>();
            worldTxt.text = $"{_theme.WorldSubtitle}\n{_theme.WorldName}";
            worldTxt.font = _titleFont;
            worldTxt.fontSize = 20;
            worldTxt.color = Color.white;
            worldTxt.alignment = TextAnchor.MiddleCenter;
            worldTxt.lineSpacing = 1.1f;
            RectTransform worldRt = worldLbl.GetComponent<RectTransform>();
            worldRt.anchorMin = new Vector2(0.5f, 0.5f);
            worldRt.anchorMax = new Vector2(0.5f, 0.5f);
            worldRt.sizeDelta = new Vector2(300f, 70f);
            worldRt.anchoredPosition = new Vector2(0, 15);

            // Sprint 15: world-completion badge. WorldCompletionRecord was already written on boss
            // victory (GameController.cs) but never read/displayed anywhere - this is the first
            // consumer of that data.
            string currentWorldId = $"world_{world}";
            var worldCompletion = saveData.Progress.CompletedWorlds.Find(w => w.WorldId == currentWorldId);
            if (worldCompletion != null && worldCompletion.Completed)
            {
                GameObject badgeObj = new GameObject("WorldCompleteBadge", typeof(RectTransform), typeof(Text));
                badgeObj.transform.SetParent(headerObj.transform, false);
                Text badgeTxt = badgeObj.GetComponent<Text>();
                badgeTxt.text = worldCompletion.BossDefeated ? "👑 WORLD CONQUERED" : "✓ WORLD COMPLETE";
                badgeTxt.font = _bodyFont;
                badgeTxt.fontSize = 16;
                badgeTxt.color = worldCompletion.BossDefeated ? new Color(1f, 0.85f, 0.2f, 1f) : new Color(0.5f, 0.9f, 0.6f, 1f);
                badgeTxt.alignment = TextAnchor.MiddleCenter;
                RectTransform badgeRt = badgeObj.GetComponent<RectTransform>();
                badgeRt.anchorMin = new Vector2(0.5f, 0.5f);
                badgeRt.anchorMax = new Vector2(0.5f, 0.5f);
                badgeRt.anchoredPosition = new Vector2(0, -40);
                badgeRt.sizeDelta = new Vector2(300f, 24f);
            }

            // ── Left World Arrow (next to world name) ──
            if (world > 1)
            {
                GameObject prevWorldObj = new GameObject("PrevWorldBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                prevWorldObj.transform.SetParent(headerObj.transform, false);
                RectTransform prevWorldRt = prevWorldObj.GetComponent<RectTransform>();
                prevWorldRt.anchorMin = new Vector2(0.5f, 0.5f);
                prevWorldRt.anchorMax = new Vector2(0.5f, 0.5f);
                prevWorldRt.pivot = new Vector2(0.5f, 0.5f);
                prevWorldRt.anchoredPosition = new Vector2(-180f, 0f);
                prevWorldRt.sizeDelta = new Vector2(50f, 50f);
                UIDesignSystem.StyleGhostButton(prevWorldObj.GetComponent<Image>(), Color.white);

                GameObject prevTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                prevTxtObj.transform.SetParent(prevWorldObj.transform, false);
                Text prevTxt = prevTxtObj.GetComponent<Text>();
                prevTxt.text = "◀";
                prevTxt.font = _titleFont;
                prevTxt.fontSize = 24;
                prevTxt.color = Color.white;
                prevTxt.alignment = TextAnchor.MiddleCenter;
                SetFullScreen(prevTxtObj.GetComponent<RectTransform>());

                prevWorldObj.AddComponent<TouchButtonJuice>().OnPressed = () =>
                {
                    saveData.Progress.CurrentWorld = world - 1;
                    _saveService.Save();
                    SceneTransition.LoadScene("WorldMap");
                };
            }

            // ── Right World Arrow (next to world name) ──
            int totalWorldCount = FindFirstObjectByType<Bootstrapper>()?.Container.Resolve<WorldLoader>()?.WorldCount ?? world;
            if (world < totalWorldCount)
            {
                int maxUnlockedWorld = saveData.Progress.MaxUnlockedWorld;
                bool isNextWorldLocked = (world + 1) > maxUnlockedWorld;

                GameObject nextWorldObj = new GameObject("NextWorldBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                nextWorldObj.transform.SetParent(headerObj.transform, false);
                RectTransform nextWorldRt = nextWorldObj.GetComponent<RectTransform>();
                nextWorldRt.anchorMin = new Vector2(0.5f, 0.5f);
                nextWorldRt.anchorMax = new Vector2(0.5f, 0.5f);
                nextWorldRt.pivot = new Vector2(0.5f, 0.5f);
                nextWorldRt.anchoredPosition = new Vector2(180f, 0f);
                nextWorldRt.sizeDelta = new Vector2(50f, 50f);
                UIDesignSystem.StyleGhostButton(nextWorldObj.GetComponent<Image>(), isNextWorldLocked ? Color.gray : Color.white);

                GameObject nextTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                nextTxtObj.transform.SetParent(nextWorldObj.transform, false);
                Text nextTxt = nextTxtObj.GetComponent<Text>();
                nextTxt.text = isNextWorldLocked ? "🔒" : "▶";
                nextTxt.font = _titleFont;
                nextTxt.fontSize = 20;
                nextTxt.color = isNextWorldLocked ? Color.gray : Color.white;
                nextTxt.alignment = TextAnchor.MiddleCenter;
                SetFullScreen(nextTxtObj.GetComponent<RectTransform>());

                if (!isNextWorldLocked)
                {
                    nextWorldObj.AddComponent<TouchButtonJuice>().OnPressed = () =>
                    {
                        saveData.Progress.CurrentWorld = world + 1;
                        _saveService.Save();
                        SceneTransition.LoadScene("WorldMap");
                    };
                }
            }

            // ── Home/Back Button (left) ─────────────────────
            GameObject homeObj = new GameObject("HomeButton", typeof(RectTransform), typeof(Image), typeof(Button));
            homeObj.transform.SetParent(headerObj.transform, false);
            RectTransform homeRt = homeObj.GetComponent<RectTransform>();
            homeRt.anchorMin = new Vector2(0f, 0.5f);
            homeRt.anchorMax = new Vector2(0f, 0.5f);
            homeRt.pivot     = new Vector2(0f, 0.5f);
            homeRt.anchoredPosition = new Vector2(25f, 0f);
            homeRt.sizeDelta = new Vector2(140f, 54f);
            UIDesignSystem.StyleGhostButton(homeObj.GetComponent<Image>(), Color.white);

            GameObject homeTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            homeTxtObj.transform.SetParent(homeObj.transform, false);
            Text homeTxt = homeTxtObj.GetComponent<Text>();
            homeTxt.text = "◀ HOME";
            homeTxt.font = _titleFont;
            homeTxt.fontSize = 18;
            homeTxt.color = Color.white;
            homeTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform homeTxtRt = homeTxtObj.GetComponent<RectTransform>();
            homeTxtRt.anchorMin = Vector2.zero;
            homeTxtRt.anchorMax = Vector2.one;
            homeTxtRt.sizeDelta = Vector2.zero;

            TouchButtonJuice homeJuice = homeObj.AddComponent<TouchButtonJuice>();
            homeJuice.OnPressed = () =>
            {
                if (_stateMachine != null)
                {
                    _stateMachine.TransitionTo<MainMenuState>();
                }
                SceneTransition.LoadScene("MainMenu");
            };

            // Keys & Timer Container (right-center)
            GameObject keysContainer = new GameObject("KeysContainer", typeof(RectTransform));
            keysContainer.transform.SetParent(headerObj.transform, false);
            RectTransform containerRt = keysContainer.GetComponent<RectTransform>();
            containerRt.anchorMin = new Vector2(1f, 0.5f);
            containerRt.anchorMax = new Vector2(1f, 0.5f);
            containerRt.pivot     = new Vector2(1f, 0.5f);
            containerRt.anchoredPosition = new Vector2(-200f, 0f);
            containerRt.sizeDelta = new Vector2(220f, 90f);

            // Keys text (top child of container)
            GameObject keysObj = new GameObject("KeysText", typeof(RectTransform), typeof(Text));
            keysObj.transform.SetParent(keysContainer.transform, false);
            _keysText = keysObj.GetComponent<Text>();
            _keysText.font = _bodyFont;
            _keysText.fontSize = 20;
            _keysText.color = new Color(1f, 0.85f, 0.3f, 1f);
            _keysText.alignment = TextAnchor.MiddleRight;
            RectTransform keysRt = keysObj.GetComponent<RectTransform>();
            keysRt.anchorMin = new Vector2(0f, 1f);
            keysRt.anchorMax = new Vector2(1f, 1f);
            keysRt.pivot     = new Vector2(0.5f, 1f);
            keysRt.anchoredPosition = new Vector2(0f, -10f);
            keysRt.sizeDelta = new Vector2(0f, 35f);

            // Timer text (bottom child of container)
            GameObject timerObj = new GameObject("TimerText", typeof(RectTransform), typeof(Text));
            timerObj.transform.SetParent(keysContainer.transform, false);
            _timerText = timerObj.GetComponent<Text>();
            _timerText.font = _bodyFont;
            _timerText.fontSize = 16;
            _timerText.color = new Color(0.7f, 0.7f, 0.75f, 1f);
            _timerText.alignment = TextAnchor.MiddleRight;
            RectTransform timerRt = timerObj.GetComponent<RectTransform>();
            timerRt.anchorMin = new Vector2(0f, 0f);
            timerRt.anchorMax = new Vector2(1f, 0f);
            timerRt.pivot     = new Vector2(0.5f, 0f);
            timerRt.anchoredPosition = new Vector2(0f, 10f);
            timerRt.sizeDelta = new Vector2(0f, 30f);

            // Chest button (left of Keys) - opens the next unopened chest via ChestManager, which
            // was granted through RewardService.GrantReward(RewardType.Chest, ...) on boss/victory
            // drops but previously had no way to actually be opened anywhere in the UI.
            GameObject chestObj = new GameObject("ChestButton", typeof(RectTransform), typeof(Image), typeof(Button));
            chestObj.transform.SetParent(headerObj.transform, false);
            RectTransform chestRt = chestObj.GetComponent<RectTransform>();
            chestRt.anchorMin = new Vector2(1f, 0.5f);
            chestRt.anchorMax = new Vector2(1f, 0.5f);
            chestRt.pivot     = new Vector2(1f, 0.5f);
            chestRt.anchoredPosition = new Vector2(-430f, 0f);
            chestRt.sizeDelta = new Vector2(180f, 80f);
            UIDesignSystem.StyleGhostButton(chestObj.GetComponent<Image>(), new Color(1f, 0.82f, 0.2f, 1f));

            GameObject chestTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            chestTxtObj.transform.SetParent(chestObj.transform, false);
            _chestButtonText = chestTxtObj.GetComponent<Text>();
            _chestButtonText.font = _bodyFont;
            _chestButtonText.fontSize = 20;
            _chestButtonText.color = new Color(1f, 0.85f, 0.3f, 1f);
            _chestButtonText.alignment = TextAnchor.MiddleCenter;
            RectTransform chestTxtRt = chestTxtObj.GetComponent<RectTransform>();
            chestTxtRt.anchorMin = Vector2.zero;
            chestTxtRt.anchorMax = Vector2.one;
            chestTxtRt.sizeDelta = Vector2.zero;

            TouchButtonJuice chestJuice = chestObj.AddComponent<TouchButtonJuice>();
            chestJuice.OnPressed = () => OpenNextChest(parent);

            // Admin button (right) - dev/QA only, never built in release builds.
            if (Debug.isDebugBuild)
            {
                GameObject adminObj = new GameObject("AdminButton", typeof(RectTransform), typeof(Image), typeof(Button));
                adminObj.transform.SetParent(headerObj.transform, false);
                RectTransform adminRt = adminObj.GetComponent<RectTransform>();
                adminRt.anchorMin = new Vector2(1f, 0.5f);
                adminRt.anchorMax = new Vector2(1f, 0.5f);
                adminRt.pivot     = new Vector2(1f, 0.5f);
                adminRt.anchoredPosition = new Vector2(-25f, 0f);
                adminRt.sizeDelta = new Vector2(140f, 54f);
                UIDesignSystem.StyleGhostButton(adminObj.GetComponent<Image>(), Color.white);

                GameObject adminTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                adminTxtObj.transform.SetParent(adminObj.transform, false);
                Text adminTxt = adminTxtObj.GetComponent<Text>();
                adminTxt.text = "ADMIN";
                adminTxt.font = _bodyFont;
                adminTxt.fontSize = 20;
                adminTxt.color = new Color(0.7f, 0.7f, 0.8f, 1f);
                adminTxt.alignment = TextAnchor.MiddleCenter;
                RectTransform adminTxtRt = adminTxtObj.GetComponent<RectTransform>();
                adminTxtRt.anchorMin = Vector2.zero;
                adminTxtRt.anchorMax = Vector2.one;
                adminTxtRt.sizeDelta = Vector2.zero;
                adminObj.GetComponent<Button>().onClick.AddListener(AdminToggle);
            }

            UpdateHeaderUI();
        }

        // ─────────────────────────────────────────────────────
        // SCROLL AREA: WINDING PATH + NODES
        // ─────────────────────────────────────────────────────

        private void BuildScrollArea(Transform parent, bool isPortrait, float vw, float vh)
        {
            if (_saveService == null || _theme == null) return;

            int world = _saveService.CurrentSaveData.Progress.CurrentWorld;
            int levelOffset = (world - 1) * 25;
            int maxUnlocked = _saveService.CurrentSaveData.Progress.MaxUnlockedLevel - levelOffset;
            maxUnlocked = Mathf.Clamp(maxUnlocked, 1, 25);
            const int levelCount = 25;

            // Scroll rect container
            GameObject scrollObj = new GameObject("MapScrollRect", typeof(RectTransform), typeof(ScrollRect));
            scrollObj.transform.SetParent(parent, false);
            ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
            _scrollRect = sr;
            RectTransform scrollRt = scrollObj.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0f, 0f);
            scrollRt.anchorMax = new Vector2(1f, 1f);
            scrollRt.offsetMin = new Vector2(0f, 0f);
            scrollRt.offsetMax = new Vector2(0f, -120f);

            // Viewport
            GameObject vpObj = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            vpObj.transform.SetParent(scrollObj.transform, false);
            Image vpImg = vpObj.GetComponent<Image>();
            vpImg.color = Color.white;
            vpObj.GetComponent<Mask>().showMaskGraphic = false;
            RectTransform vpRt = vpObj.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.sizeDelta = Vector2.zero;

            // Content container (stretches to full screen width, scrolls vertically)
            float contentHeight = levelCount * NodeSpacingY + 300f;
            GameObject contentObj = new GameObject("Content", typeof(RectTransform));
            contentObj.transform.SetParent(vpObj.transform, false);
            RectTransform contentRt = contentObj.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot     = new Vector2(0.5f, 1f);
            contentRt.sizeDelta = new Vector2(0f, contentHeight);
            contentRt.anchoredPosition = Vector2.zero;

            // ── Multi-stop vertical sky gradient inside the ScrollRect content ──
            GameObject contentSkyObj = new GameObject("ContentSky", typeof(RectTransform), typeof(Image));
            contentSkyObj.transform.SetParent(contentRt, false);
            Image contentSkyImg = contentSkyObj.GetComponent<Image>();
            
            // Sub-zone colors matching Forest -> Swamp -> Mountains
            Color forestColor = new Color(0.04f, 0.12f, 0.08f, 1f);
            Color swampColor = new Color(0.08f, 0.06f, 0.15f, 1f);
            Color mountainColor = new Color(0.03f, 0.05f, 0.10f, 1f);
            contentSkyImg.sprite = UIDesignSystem.Make3StopGradientSprite(forestColor, swampColor, mountainColor);
            contentSkyImg.type = Image.Type.Simple;
            
            RectTransform contentSkyRt = contentSkyObj.GetComponent<RectTransform>();
            contentSkyRt.anchorMin = Vector2.zero;
            contentSkyRt.anchorMax = Vector2.one;
            contentSkyRt.sizeDelta = Vector2.zero;
            contentSkyRt.anchoredPosition = Vector2.zero;

            sr.viewport  = vpRt;
            sr.content   = contentRt;
            sr.horizontal = false;
            sr.vertical  = true;
            sr.verticalNormalizedPosition = 1f;

            // Precompute node positions
            Vector2[] nodePositions = ComputeNodePositions(levelCount);

            // Draw path segments
            DrawPath(contentRt, nodePositions, maxUnlocked, levelCount);

            // Draw cloud obscuration layers
            DrawClouds(contentRt, nodePositions);

            // Draw nodes (bottom-to-top for correct sibling order)
            for (int i = 1; i <= levelCount; i++)
            {
                DrawNode(contentRt, i, levelCount, maxUnlocked, nodePositions[i - 1]);
            }

            // Stagger node pop-in
            StartCoroutine(StaggerNodeEntrance(levelCount));
        }

        private Vector2[] ComputeNodePositions(int count)
        {
            if (_saveService == null) return new Vector2[count];
            int world = _saveService.CurrentSaveData.Progress.CurrentWorld;

            Vector2[] positions = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float defaultX = Mathf.Sin(i * 0.68f) * 210f;
                float defaultY = -(i * NodeSpacingY) - 100f;

                string levelId = $"level_{world}_{(i + 1):D2}";
                TextAsset? asset = Resources.Load<TextAsset>($"Levels/world_{world}/{levelId}");
                if (asset != null)
                {
                    try
                    {
                        var def = JsonUtility.FromJson<LevelDefinition>(asset.text);
                        float px = def.MapX >= 0 ? def.MapX : defaultX;
                        float py = def.MapY >= 0 ? def.MapY : defaultY;
                        positions[i] = new Vector2(px, py);
                        continue;
                    }
                    catch { /* fall through to default */ }
                }
                positions[i] = new Vector2(defaultX, defaultY);
            }
            return positions;
        }

        private void DrawPath(RectTransform contentRt, Vector2[] positions, int maxUnlocked, int count)
        {
            if (_theme == null) return;

            for (int i = 1; i < count; i++)
            {
                Vector2 from = positions[i - 1];
                Vector2 to   = positions[i];
                Vector2 mid  = (from + to) * 0.5f;
                float dist   = Vector2.Distance(from, to);
                float angle  = Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg - 90f;

                bool completed = i < maxUnlocked;
                Color segColor = completed ? _theme.PathCompletedColor : _theme.PathLockedColor;

                // Glow underlay (wide, low opacity)
                GameObject glowObj = new GameObject($"PathGlow_{i}", typeof(RectTransform), typeof(Image));
                glowObj.transform.SetParent(contentRt, false);
                Image glowImg = glowObj.GetComponent<Image>();
                Color glowColor = segColor;
                glowColor.a = completed ? 0.22f : 0.08f;
                glowImg.color = glowColor;
                SetSegmentTransform(glowObj.GetComponent<RectTransform>(), mid, dist, 32f, angle);

                // Gentle "flowing" breathing pulse on completed paths - a cheap stand-in for an
                // animated flow-along-the-path effect, giving the map a sense of life.
                if (completed) StartCoroutine(PulsePathGlow(glowImg, glowColor.a));

                // Main segment line
                GameObject segObj = new GameObject($"PathSeg_{i}", typeof(RectTransform), typeof(Image));
                segObj.transform.SetParent(contentRt, false);
                Image segImg = segObj.GetComponent<Image>();
                segImg.color = segColor;
                SetSegmentTransform(segObj.GetComponent<RectTransform>(), mid, dist, 14f, angle);

                // Store for unlock animation
                _pathSegments[i] = segImg;
            }
        }

        private IEnumerator PulsePathGlow(Image glowImg, float baseAlpha)
        {
            float phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            while (glowImg != null)
            {
                float pulse = (Mathf.Sin(Time.time * 1.5f + phase) + 1f) * 0.5f; // 0..1
                Color c = glowImg.color;
                c.a = Mathf.Lerp(baseAlpha, baseAlpha * 1.8f, pulse);
                glowImg.color = c;
                yield return null;
            }
        }

        private void SetSegmentTransform(RectTransform rt, Vector2 position, float length, float width, float angle)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot     = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(width, length);
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void DrawClouds(RectTransform contentRt, Vector2[] positions)
        {
            // Place 3 semi-transparent cloud groups between distant nodes
            int[][] groups = new int[][] { new[]{7,9}, new[]{14,16}, new[]{21,23} };
            float[] alphas = new float[] { 0.20f, 0.26f, 0.32f };

            for (int g = 0; g < groups.Length; g++)
            {
                if (groups[g][0] >= positions.Length || groups[g][1] >= positions.Length) continue;
                Vector2 midPos = (positions[groups[g][0]] + positions[groups[g][1]]) * 0.5f;

                for (int c = 0; c < 3; c++)
                {
                    GameObject cloudObj = new GameObject($"Cloud_{g}_{c}", typeof(RectTransform), typeof(Image));
                    cloudObj.transform.SetParent(contentRt, false);
                    Image cloudImg = cloudObj.GetComponent<Image>();
                    cloudImg.color = new Color(1f, 1f, 1f, alphas[g]);

                    RectTransform cloudRt = cloudObj.GetComponent<RectTransform>();
                    cloudRt.anchorMin = new Vector2(0.5f, 1f);
                    cloudRt.anchorMax = new Vector2(0.5f, 1f);
                    cloudRt.pivot     = new Vector2(0.5f, 0.5f);
                    float offsetX = (c - 1) * 120f;
                    float offsetY = (c % 2 == 0 ? -30f : 10f);
                    cloudRt.anchoredPosition = midPos + new Vector2(offsetX, offsetY);
                    cloudRt.sizeDelta = new Vector2(180f + c * 40f, 60f + c * 10f);
                    cloudImg.sprite = UIDesignSystem.GetCircleSprite();
                    cloudImg.color = new Color(_theme!.FogColor.r, _theme.FogColor.g, _theme.FogColor.b, alphas[g] * 0.35f);
                }
            }
        }

        private void DrawNode(RectTransform contentRt, int index, int total, int maxUnlocked, Vector2 pos)
        {
            if (_theme == null || _saveService == null) return;

            int world = _saveService.CurrentSaveData.Progress.CurrentWorld;
            bool isLocked    = index > maxUnlocked;
            bool isCompleted = index < maxUnlocked;
            bool isCurrent   = index == maxUnlocked;
            bool isBoss      = (index == 25);

            string levelId = $"level_{world}_{index:D2}";
            int starsEarned = 0;
            var record = _saveService.CurrentSaveData.Progress.CompletedLevels.Find(r => r.LevelId == levelId);
            if (record != null) starsEarned = record.StarsEarned;

            float nodeSize  = isBoss ? 140f : (isCurrent ? 120f : 100f);

            // ── Container ────────────────────────────────────
            GameObject container = new GameObject($"NodeContainer_{index}", typeof(RectTransform));
            container.transform.SetParent(contentRt, false);
            RectTransform containerRt = container.GetComponent<RectTransform>();
            containerRt.anchorMin = new Vector2(0.5f, 1f);
            containerRt.anchorMax = new Vector2(0.5f, 1f);
            containerRt.pivot     = new Vector2(0.5f, 0.5f);
            containerRt.anchoredPosition = pos;
            containerRt.sizeDelta = new Vector2(nodeSize + 60f, nodeSize + 80f);
            _nodeContainers[index] = containerRt;

            // ── Shadow blob ──────────────────────────────────
            GameObject shadowObj = new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            shadowObj.transform.SetParent(container.transform, false);
            UIDesignSystem.StyleShadowBlob(shadowObj.GetComponent<Image>());
            RectTransform shadowRt = shadowObj.GetComponent<RectTransform>();
            shadowRt.anchorMin = new Vector2(0.5f, 0.5f);
            shadowRt.anchorMax = new Vector2(0.5f, 0.5f);
            shadowRt.pivot     = new Vector2(0.5f, 0.5f);
            shadowRt.anchoredPosition = new Vector2(4f, -nodeSize * 0.52f);
            shadowRt.sizeDelta = new Vector2(nodeSize * 1.0f, nodeSize * 0.36f);

            // ── Glow ring ────────────────────────────────────
            if (!isLocked)
            {
                GameObject glowRing = new GameObject("GlowRing", typeof(RectTransform), typeof(Image));
                glowRing.transform.SetParent(container.transform, false);
                Image glowImg = glowRing.GetComponent<Image>();
                glowImg.sprite = UIDesignSystem.GetCircleSprite(128);
                Color gc = isCurrent ? _theme.NodeCurrentColor : (isBoss ? _theme.NodeBossColor : _theme.NodeGlowColor);
                gc.a = isCurrent ? 0.35f : 0.15f;
                glowImg.color = gc;
                RectTransform glowRt = glowRing.GetComponent<RectTransform>();
                glowRt.anchorMin = new Vector2(0.5f, 0.5f);
                glowRt.anchorMax = new Vector2(0.5f, 0.5f);
                glowRt.pivot     = new Vector2(0.5f, 0.5f);
                glowRt.anchoredPosition = Vector2.zero;
                glowRt.sizeDelta = new Vector2(nodeSize * 1.55f, nodeSize * 1.55f);

                if (isCurrent)
                    glowRing.AddComponent<RoadmapNodePulse>();
            }

            // ── Platform base ────────────────────────────────
            GameObject platform = new GameObject("Platform", typeof(RectTransform), typeof(Image));
            platform.transform.SetParent(container.transform, false);
            Image platImg = platform.GetComponent<Image>();
            Color platColor = isLocked
                ? new Color(0.12f, 0.14f, 0.18f, 1f)
                : new Color(_theme.SkyBottom.r * 0.5f, _theme.SkyBottom.g * 0.5f, _theme.SkyBottom.b * 0.5f, 0.8f);
            UIDesignSystem.StyleButton(platImg, platColor);
            RectTransform platRt = platform.GetComponent<RectTransform>();
            platRt.anchorMin = new Vector2(0.5f, 0.5f);
            platRt.anchorMax = new Vector2(0.5f, 0.5f);
            platRt.pivot     = new Vector2(0.5f, 0.5f);
            platRt.anchoredPosition = new Vector2(0f, -nodeSize * 0.46f);
            platRt.sizeDelta = new Vector2(nodeSize * 0.85f, nodeSize * 0.22f);

            // ── Main node sprite ─────────────────────────────
            GameObject nodeObj = new GameObject($"Node_{index}", typeof(RectTransform), typeof(Image));
            nodeObj.transform.SetParent(container.transform, false);
            Image nodeImg = nodeObj.GetComponent<Image>();

            if (isBoss)
                UIDesignSystem.StyleBossNode(nodeImg);
            else if (isLocked)
                UIDesignSystem.StyleLockedNode(nodeImg);
            else if (isCurrent)
                UIDesignSystem.StyleCurrentNode(nodeImg, _theme.NodeCurrentColor);
            else
                UIDesignSystem.StyleUnlockedNode(nodeImg, _theme.NodeGlowColor);

            RectTransform nodeRt = nodeObj.GetComponent<RectTransform>();
            nodeRt.anchorMin = new Vector2(0.5f, 0.5f);
            nodeRt.anchorMax = new Vector2(0.5f, 0.5f);
            nodeRt.pivot     = new Vector2(0.5f, 0.5f);
            nodeRt.anchoredPosition = Vector2.zero;
            nodeRt.sizeDelta = new Vector2(nodeSize, nodeSize);

            // ── State overlay (number / lock / skull / crown) ─
            GameObject overlayObj = new GameObject("Overlay", typeof(RectTransform), typeof(Text));
            overlayObj.transform.SetParent(nodeObj.transform, false);
            Text overlayTxt = overlayObj.GetComponent<Text>();
            if (isBoss)       overlayTxt.text = "♛";
            else if (isLocked) overlayTxt.text = "🔒";
            else               overlayTxt.text = index.ToString();
            overlayTxt.font  = _titleFont;
            overlayTxt.fontSize = isBoss ? 48 : (isLocked ? 36 : 34);
            overlayTxt.color = isLocked ? new Color(0.4f, 0.44f, 0.5f, 1f) : Color.white;
            overlayTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform overlayRt = overlayObj.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.sizeDelta = Vector2.zero;

            // ── Touch interaction ────────────────────────────
            TouchButtonJuice juice = container.AddComponent<TouchButtonJuice>();
            string capLevelId = levelId;
            bool canPlay = !isLocked;
            juice.OnPressed = () => { if (canPlay) OnLevelNodeClicked(capLevelId); };

            // ── Star row / label below platform ─────────────
            DrawNodeLabel(container.transform, index, isCurrent, isBoss, isLocked, starsEarned, nodeSize);

            // ── Boss animated halo ───────────────────────────
            if (isBoss && !isLocked)
                nodeObj.AddComponent<RoadmapNodePulse>();
        }

        private void DrawNodeLabel(Transform parent, int index, bool isCurrent, bool isBoss,
                                   bool isLocked, int stars, float nodeSize)
        {
            if (_theme == null) return;

            float yOff = -nodeSize * 0.52f - 28f;

            if (isBoss && !isLocked)
            {
                AddLabel(parent, "BOSS", _titleFont, 22, new Color(1f, 0.82f, 0.10f, 1f), new Vector2(0f, yOff));
            }
            else if (isCurrent)
            {
                AddLabel(parent, "▶  PLAY", _titleFont, 24, _theme.StarColor, new Vector2(0f, yOff));
            }
            else if (!isLocked)
            {
                string starsStr = "";
                for (int s = 0; s < 3; s++) starsStr += (s < stars) ? "★" : "☆";
                AddLabel(parent, starsStr, _titleFont, 30, _theme.StarColor, new Vector2(0f, yOff));
            }
        }

        private void AddLabel(Transform parent, string text, Font? font, int fontSize, Color color, Vector2 offset)
        {
            GameObject lbl = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lbl.transform.SetParent(parent, false);
            Text t = lbl.GetComponent<Text>();
            t.text = text;
            t.font = font!;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            RectTransform rt = lbl.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot     = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = offset;
            rt.sizeDelta = new Vector2(220f, 40f);
        }

        // ─────────────────────────────────────────────────────
        // AUTO SCROLL + STAGGER ENTRANCE
        // ─────────────────────────────────────────────────────

        private IEnumerator AutoScrollToCurrentLevel()
        {
            yield return null; // let layout compute

            if (_scrollRect == null || _saveService == null) yield break;
            int maxUnlocked = _saveService.CurrentSaveData.Progress.MaxUnlockedLevel;
            int levelCount = 25;

            // Compute normalized target scroll position
            // Content starts at top (position 1) and nodes go downward
            float levelFraction = (float)(maxUnlocked - 1) / (levelCount - 1);
            float targetNorm = Mathf.Clamp01(1f - levelFraction + 0.06f);

            // Slight content scale zoom-out entrance
            if (_scrollRect.content != null)
            {
                _scrollRect.content.localScale = Vector3.one * 1.06f;
                StartCoroutine(UIAnimation.TweenScale(_scrollRect.content, Vector3.one * 1.06f, Vector3.one, 0.8f, EasingType.EaseOutCubic));
            }

            // Animate scroll position
            float duration = 1.2f;
            float elapsed  = 0f;
            float startPos = 1f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = UIAnimation.Evaluate(EasingType.EaseOutCubic, elapsed / duration);
                if (_scrollRect != null)
                    _scrollRect.verticalNormalizedPosition = Mathf.Lerp(startPos, targetNorm, t);
                yield return null;
            }
            if (_scrollRect != null)
                _scrollRect.verticalNormalizedPosition = targetNorm;
        }

        private IEnumerator StaggerNodeEntrance(int count)
        {
            yield return new WaitForSeconds(0.2f);
            for (int i = 1; i <= count; i++)
            {
                if (_nodeContainers.TryGetValue(i, out RectTransform rt))
                {
                    UIAnimation.PopIn(rt, 0.3f, 0.5f);
                }
                yield return new WaitForSeconds(0.04f);
            }
        }

        // ─────────────────────────────────────────────────────
        // UNLOCK ANIMATION (triggered when returning from a won level)
        // ─────────────────────────────────────────────────────

        private void CheckForUnlockAnimation()
        {
            if (_saveService == null) return;
            int current = _saveService.CurrentSaveData.Progress.MaxUnlockedLevel;
            int prev = PlayerPrefs.GetInt("PrevMaxLevel", current);

            if (current > prev)
            {
                PlayerPrefs.SetInt("PrevMaxLevel", current);
                StartCoroutine(PlayUnlockAnimation(prev, current));
            }
            else
            {
                PlayerPrefs.SetInt("PrevMaxLevel", current);
            }
        }

        private IEnumerator PlayUnlockAnimation(int prevLevel, int newLevel)
        {
            yield return new WaitForSeconds(1.0f); // let map fully load and scroll

            // 1. Stars appear one by one on completed node
            if (_nodeContainers.TryGetValue(prevLevel, out RectTransform prevRt))
            {
                yield return StartCoroutine(AnimateStarReveal(prevRt));
                if (_theme != null) UIParticleBurst.Spawn(prevRt, _theme.StarColor);
            }

            // 2. Light up the path segment leading to new level
            if (_pathSegments.TryGetValue(prevLevel, out Image pathSeg) && _theme != null)
            {
                yield return StartCoroutine(AnimatePathLight(pathSeg, _theme.PathCompletedColor));
            }

            // 3. New node pops in with oversized bounce
            if (_nodeContainers.TryGetValue(newLevel, out RectTransform newRt))
            {
                newRt.localScale = Vector3.zero;
                yield return StartCoroutine(UIAnimation.TweenScale(newRt, Vector3.zero, Vector3.one * 1.15f, 0.35f, EasingType.EaseOutBack));
                yield return StartCoroutine(UIAnimation.TweenScale(newRt, Vector3.one * 1.15f, Vector3.one, 0.2f, EasingType.EaseOutCubic));
                if (_theme != null) UIParticleBurst.Spawn(newRt, _theme.NodeGlowColor);
            }

            // 4. "STAGE UNLOCKED" flash banner above new node
            if (newRt != null)
            {
                StartCoroutine(ShowUnlockBanner(newLevel));
            }

            // 5. Scroll to new node
            yield return new WaitForSeconds(0.3f);
            yield return StartCoroutine(AutoScrollToCurrentLevel());
        }

        private IEnumerator AnimateStarReveal(RectTransform nodeContainer)
        {
            // Find star label child
            Text? starText = nodeContainer.GetComponentInChildren<Text>();
            if (starText == null) yield break;

            string full = starText.text;
            starText.text = "";
            yield return new WaitForSeconds(0.1f);

            for (int i = 0; i < full.Length; i++)
            {
                starText.text = full.Substring(0, i + 1);
                UIAnimation.PopIn(starText.transform, 0.25f, 0.3f);
                yield return new WaitForSeconds(0.35f);
            }
        }

        private IEnumerator AnimatePathLight(Image seg, Color targetColor)
        {
            if (_theme == null) yield break;
            Color lockedColor = _theme.PathLockedColor;
            float duration = 0.5f;
            float elapsed  = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = UIAnimation.Evaluate(EasingType.EaseOutCubic, elapsed / duration);
                if (seg != null) seg.color = Color.Lerp(lockedColor, targetColor, t);
                yield return null;
            }
            if (seg != null) seg.color = targetColor;
        }

        private IEnumerator ShowUnlockBanner(int levelIndex)
        {
            if (_canvasObj == null || !_nodeContainers.TryGetValue(levelIndex, out RectTransform nodeRt)) yield break;

            // Create a temporary text banner
            GameObject bannerObj = new GameObject("UnlockBanner", typeof(RectTransform), typeof(Text));
            bannerObj.transform.SetParent(_canvasObj.transform, false);
            Text banner = bannerObj.GetComponent<Text>();
            banner.text = $"STAGE {levelIndex:D3} UNLOCKED!";
            banner.font = _titleFont;
            banner.fontSize = 44;
            banner.color = new Color(1f, 0.88f, 0.25f, 0f);
            banner.alignment = TextAnchor.MiddleCenter;

            RectTransform bannerRt = bannerObj.GetComponent<RectTransform>();
            bannerRt.anchorMin = new Vector2(0.5f, 0.5f);
            bannerRt.anchorMax = new Vector2(0.5f, 0.5f);
            bannerRt.sizeDelta = new Vector2(700f, 80f);
            bannerRt.anchoredPosition = new Vector2(0f, 80f);

            CanvasGroup cg = bannerObj.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            UIAnimation.PopIn(bannerRt, 0.4f, 0.6f);
            yield return StartCoroutine(UIAnimation.TweenAlpha(cg, 0f, 1f, 0.4f, EasingType.EaseOutCubic));
            yield return new WaitForSeconds(1.8f);
            yield return StartCoroutine(UIAnimation.TweenAlpha(cg, 1f, 0f, 0.5f, EasingType.EaseInOutQuad));
            Destroy(bannerObj);
        }

        // ─────────────────────────────────────────────────────
        // LEVEL POPUP (PREMIUM)
        // ─────────────────────────────────────────────────────

        private void OnLevelNodeClicked(string levelId)
        {
            ShowLevelDetailPopup(levelId);
        }

        private void ShowLevelDetailPopup(string levelId)
        {
            if (_canvasObj == null || _saveService == null) return;

            if (_detailPopupObj != null) Destroy(_detailPopupObj);

            var saveData = _saveService.CurrentSaveData;
            int starsEarned = 0;
            int highScore   = 0;
            var record = saveData.Progress.CompletedLevels.Find(r => r.LevelId == levelId);
            if (record != null) { starsEarned = record.StarsEarned; highScore = record.HighScore; }

            // levelId is shaped "level_{world}_{index:D2}" - the trailing segment is the
            // per-world stage index also shown on the map node (see DrawNode's `index`).
            string[] levelIdParts = levelId.Split('_');
            int.TryParse(levelIdParts.Length > 0 ? levelIdParts[^1] : string.Empty, out int stageIdx);

            // ── Dim backdrop ─────────────────────────────────
            GameObject dimObj = new GameObject("PopupDim", typeof(RectTransform), typeof(Image));
            dimObj.transform.SetParent(_canvasObj.transform, false);
            Image dimImg = dimObj.GetComponent<Image>();
            dimImg.color = new Color(0f, 0f, 0f, 0f);
            SetFullScreen(dimObj.GetComponent<RectTransform>());

            // Dim fade in
            CanvasGroup dimCg = dimObj.AddComponent<CanvasGroup>();
            dimCg.alpha = 0f;
            StartCoroutine(UIAnimation.TweenAlpha(dimCg, 0f, 0.6f, 0.25f, EasingType.EaseInOutQuad));

            // Click backdrop to close
            Button dimBtn = dimObj.AddComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(() => ClosePopup(dimObj));

            // ── Popup card ───────────────────────────────────
            _detailPopupObj = new GameObject("LevelDetailPopup", typeof(RectTransform), typeof(Image));
            _detailPopupObj.transform.SetParent(_canvasObj.transform, false);
            RectTransform popRt = _detailPopupObj.GetComponent<RectTransform>();
            popRt.anchorMin = new Vector2(0.5f, 0.5f);
            popRt.anchorMax = new Vector2(0.5f, 0.5f);
            popRt.pivot     = new Vector2(0.5f, 0.5f);
            popRt.anchoredPosition = Vector2.zero;
            popRt.sizeDelta = new Vector2(700f, 640f);

            Image popImg = _detailPopupObj.GetComponent<Image>();
            UIDesignSystem.StylePrimaryCard(popImg, true);
            popImg.color = new Color(0.09f, 0.10f, 0.17f, 0.98f);

            // Entrance animation
            CanvasGroup popCg = _detailPopupObj.AddComponent<CanvasGroup>();
            popCg.alpha = 0f;
            StartCoroutine(UIAnimation.TweenAlpha(popCg, 0f, 1f, 0.3f, EasingType.EaseOutCubic));
            UIAnimation.PopIn(popRt, 0.35f, 0.4f);

            // ── Stage title ──────────────────────────────────
            AddPopupText(_detailPopupObj.transform,
                $"STAGE  {stageIdx:D3}",
                _titleFont, 46, new Color(0.38f, 0.82f, 1.0f, 1f),
                new Vector2(0f, 268f), new Vector2(580f, 62f));

            // World subtitle
            AddPopupText(_detailPopupObj.transform,
                _theme != null ? _theme.WorldName : "World 1",
                _bodyFont, 22, new Color(0.55f, 0.60f, 0.75f, 1f),
                new Vector2(0f, 220f), new Vector2(580f, 38f));

            // ── Stars (staggered) ────────────────────────────
            string starsStr = "";
            for (int s = 0; s < 3; s++) starsStr += (s < starsEarned) ? "★" : "☆";
            AddPopupText(_detailPopupObj.transform,
                starsStr, _titleFont, 52, new Color(1f, 0.82f, 0.10f, 1f),
                new Vector2(0f, 156f), new Vector2(320f, 66f));

            // ── Objectives ───────────────────────────────────
            string objStr = GetObjectivesText(levelId);
            AddPopupText(_detailPopupObj.transform,
                objStr, _bodyFont, 23, new Color(0.88f, 0.91f, 0.98f, 0.92f),
                new Vector2(0f, 46f), new Vector2(580f, 140f),
                TextAnchor.UpperCenter);

            // ── Best score ───────────────────────────────────
            if (highScore > 0)
            {
                AddPopupText(_detailPopupObj.transform,
                    $"Best  {highScore:N0}", _bodyFont, 22, new Color(0.60f, 0.65f, 0.80f, 1f),
                    new Vector2(0f, -68f), new Vector2(360f, 36f));
            }

            // ── Key cost ─────────────────────────────────────
            int keys = saveData.Inventory.Keys;
            AddPopupText(_detailPopupObj.transform,
                $"🗝  1 Key  ·  You have  {keys} / 10",
                _bodyFont, 21, new Color(1f, 0.85f, 0.30f, 0.9f),
                new Vector2(0f, -110f), new Vector2(500f, 36f));

            // ── PLAY button ──────────────────────────────────
            GameObject playObj = new GameObject("PlayBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            playObj.transform.SetParent(_detailPopupObj.transform, false);
            RectTransform playRt = playObj.GetComponent<RectTransform>();
            playRt.anchorMin = new Vector2(0.5f, 0f);
            playRt.anchorMax = new Vector2(0.5f, 0f);
            playRt.pivot     = new Vector2(0.5f, 0.5f);
            playRt.anchoredPosition = new Vector2(0f, 76f);
            playRt.sizeDelta = new Vector2(380f, 92f);
            UIDesignSystem.StyleButton(playObj.GetComponent<Image>(), new Color(0.13f, 0.77f, 0.37f, 1f));
            playObj.AddComponent<ButtonPulse>();

            AddPopupText(playObj.transform,
                "PLAY STAGE", _titleFont, 34, Color.white,
                Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, true);

            TouchButtonJuice playJuice = playObj.AddComponent<TouchButtonJuice>();
            playJuice.OnPressed = () =>
            {
                if (saveData.Inventory.Keys > 0)
                {
                    saveData.Inventory.Keys--;
                    _saveService.Save();
                    SelectedLevelId = levelId;
                    if (_stateMachine != null)
                        _stateMachine.TransitionTo<GameplayState>();
                    // Sprint 14: the heaviest scene transition in the app (loading a full level's
                    // board/theme/audio) - async with a progress bar instead of a synchronous
                    // SceneManager.LoadScene blocking the main thread during the fade-to-black.
                    LoadingManager.LoadSceneAsync("Gameplay");
                }
                else
                {
                    // Flash "no keys" state
                    var playTxt = playObj.GetComponentInChildren<Text>();
                    if (playTxt != null) { playTxt.text = "NO KEYS"; playTxt.color = Color.red; }
                }
            };

            // ── Close button ─────────────────────────────────
            GameObject closeObj = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            closeObj.transform.SetParent(_detailPopupObj.transform, false);
            RectTransform closeRt = closeObj.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot     = new Vector2(0.5f, 0.5f);
            closeRt.anchoredPosition = new Vector2(-44f, -44f);
            closeRt.sizeDelta = new Vector2(64f, 64f);
            UIDesignSystem.StyleGhostButton(closeObj.GetComponent<Image>(), Color.white);

            AddPopupText(closeObj.transform, "✖", _bodyFont, 28, Color.white,
                Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, true);

            TouchButtonJuice closeJuice = closeObj.AddComponent<TouchButtonJuice>();
            closeJuice.OnPressed = () => ClosePopup(dimObj);
        }

        private void ClosePopup(GameObject dimObj)
        {
            if (_detailPopupObj != null)
            {
                CanvasGroup popCg = _detailPopupObj.GetComponent<CanvasGroup>();
                if (popCg != null)
                    StartCoroutine(UIAnimation.TweenAlpha(popCg, 1f, 0f, 0.2f, EasingType.EaseInOutQuad,
                        () => { if (_detailPopupObj != null) Destroy(_detailPopupObj); }));
                else
                    Destroy(_detailPopupObj);
            }
            if (dimObj != null)
            {
                CanvasGroup dimCg = dimObj.GetComponent<CanvasGroup>();
                if (dimCg != null)
                    StartCoroutine(UIAnimation.TweenAlpha(dimCg, 0.6f, 0f, 0.2f, EasingType.EaseInOutQuad,
                        () => { if (dimObj != null) Destroy(dimObj); }));
                else
                    Destroy(dimObj);
            }
        }

        private void AddPopupText(Transform parent, string text, Font? font, int fontSize, Color color,
            Vector2 anchoredPos, Vector2 sizeDelta,
            TextAnchor alignment = TextAnchor.MiddleCenter, bool fillParent = false)
        {
            GameObject obj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            Text t = obj.GetComponent<Text>();
            t.text = text;
            t.font = font!;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = alignment;
            t.lineSpacing = 1.25f;
            RectTransform rt = obj.GetComponent<RectTransform>();
            if (fillParent)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
                rt.anchoredPosition = Vector2.zero;
            }
            else
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot     = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = anchoredPos;
                rt.sizeDelta = sizeDelta;
            }
        }

        private string GetObjectivesText(string levelId)
        {
            string result = "OBJECTIVES\n";
            string worldId = "world_1";
            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            if (bootstrapper != null)
            {
                var wl = bootstrapper.Container.Resolve<WorldLoader>();
                var world = wl?.FindWorldForLevel(levelId);
                if (world != null)
                {
                    worldId = world.WorldId;
                }
            }

            TextAsset? asset = Resources.Load<TextAsset>($"Levels/{worldId}/{levelId}");
            if (asset != null)
            {
                try
                {
                    var def = JsonUtility.FromJson<LevelDefinition>(asset.text);
                    if (def?.Objectives != null && def.Objectives.Count > 0)
                    {
                        foreach (var obj in def.Objectives)
                        {
                            if (obj.Type == "ClearLines")         result += $"✓  Clear {obj.TargetValue} Lines\n";
                            else if (obj.Type == "DestroyObstacle") result += $"✓  Destroy {obj.TargetValue} Obstacles\n";
                            else if (obj.Type == "ClearBoard")    result += $"✓  Clear the Entire Board\n";
                            else                                   result += $"✓  Complete Objective ({obj.TargetValue})\n";
                        }
                        return result.TrimEnd();
                    }
                }
                catch { /* ignore */ }
            }
            return result + "✓  Solve the Puzzle";
        }

        // ─────────────────────────────────────────────────────
        // UTILITY
        // ─────────────────────────────────────────────────────

        private void UpdateHeaderUI()
        {
            if (_saveService == null || _keysText == null || _timerText == null) return;
            var saveData = _saveService.CurrentSaveData;
            int keys = saveData.Inventory.Keys;
            _keysText.text = $"Keys  {keys}/10";

            if (_chestButtonText != null)
            {
                int chestCount = saveData.Inventory.OwnedChests.Count;
                _chestButtonText.text = chestCount > 0 ? $"🎁 Open x{chestCount}" : "🎁 Empty";
            }

            if (keys < 10 && !string.IsNullOrEmpty(saveData.Progress.LastKeyRegenTime))
            {
                if (DateTime.TryParse(saveData.Progress.LastKeyRegenTime, null,
                    System.Globalization.DateTimeStyles.RoundtripKind, out DateTime lastRegen))
                {
                    double remaining = 15.0 - (DateTime.UtcNow - lastRegen).TotalMinutes;
                    if (remaining < 0) remaining = 0;
                    int min = (int)remaining;
                    int sec = (int)((remaining - min) * 60);
                    _timerText.text = $"Next Key  {min:D2}:{sec:D2}";
                    return;
                }
            }
            _timerText.text = keys >= 10 ? "Keys Full" : "";
        }

        private void AdminToggle()
        {
            if (_saveService == null) return;
            var saveData = _saveService.CurrentSaveData;

            var worldLoader = FindFirstObjectByType<Bootstrapper>()?.Container.Resolve<WorldLoader>();
            var allWorlds = worldLoader?.GetAllWorlds().ToList() ?? new List<WorldDefinition>();
            int totalWorlds = allWorlds.Count > 0 ? allWorlds.Count : 5;
            int totalLevels = allWorlds.Count > 0 ? allWorlds.Sum(w => w.LevelIds.Count) : 125;

            saveData.Progress.MaxUnlockedLevel = totalLevels;
            saveData.Progress.MaxUnlockedWorld = totalWorlds;
            saveData.Inventory.Keys = 10;
            _saveService.Save();
            Debug.Log($"[ADMIN] Unlocked all {totalLevels} levels, all {totalWorlds} worlds, and refilled keys.");
            SceneTransition.LoadScene("WorldMap");
        }

        private static void SetFullScreen(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
        }

        private Font GetBestFont(string customPath, string fallbackBuiltin)
        {
            Font? f = Resources.Load<Font>(customPath);
            if (f != null) return f;
            f = (Font)Resources.GetBuiltinResource(typeof(Font), fallbackBuiltin);
            if (f != null) return f;
            f = (Font)Resources.GetBuiltinResource(typeof(Font), "Arial.ttf");
            if (f != null) return f;
            f = (Font)Resources.GetBuiltinResource(typeof(Font), "LegacyRuntime.ttf");
            if (f != null) return f;
            Font[] all = Resources.FindObjectsOfTypeAll<Font>();
            if (all != null) foreach (var ff in all) if (ff != null) return ff;
            f = Font.CreateDynamicFontFromOSFont("Arial", 16);
            if (f != null) return f;
            string[] osNames = Font.GetOSInstalledFontNames();
            if (osNames?.Length > 0) { f = Font.CreateDynamicFontFromOSFont(osNames[0], 16); if (f != null) return f; }
            return new Font();
        }
    }

    // ─────────────────────────────────────────────────────
    // HELPER MONOBEHAVIOURS
    // ─────────────────────────────────────────────────────

    /// <summary>
    /// Gentle breathing glow pulse for the current-level node and boss nodes.
    /// </summary>
    public class RoadmapNodePulse : MonoBehaviour
    {
        private Vector3 _baseScale = Vector3.one;
        private float _timeOffset;

        private void Start()
        {
            _baseScale = transform.localScale;
            _timeOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            float wave = Mathf.Sin((Time.time + _timeOffset) * 3.2f);
            transform.localScale = _baseScale * (1f + wave * 0.07f);
        }
    }
}
