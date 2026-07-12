using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;
using Tetriblox.Gameplay.Pieces;
using Tetriblox.Infrastructure.DI;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Puzzle.Bosses;
using Tetriblox.Puzzle.Obstacles;
using Tetriblox.Puzzle.Triggers;
using Tetriblox.Services;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Procedurally renders the 2D grid board cells, falling tetromino blocks,
    /// and the ghost placement guide.
    /// </summary>
    public class GridPresenter : MonoBehaviour
    {
        private GameEngine? _engine;
        private IEventBus? _eventBus;
        private IAudioService? _audioService;
        
        [Header("Cell Settings")]
        public float CellSize = 1.5f;
        public float CellSpacing = 0.0f;

        // Visual matrices
        private SpriteRenderer[,]? _gridRenderers;
        private SpriteRenderer[]? _activePieceRenderers;
        private SpriteRenderer[]? _ghostPieceRenderers;

        // Assets (procedurally generated once and shared across every GridPresenter
        // instance/scene reload - Sprint 12 Phase 2 perf pass. They're identical regardless of
        // which board/level is loaded, so regenerating them per instance was pure waste.
        private static Sprite? _blockSprite;
        private static Sprite? _iceBlockSprite;
        private static Sprite? _crackedSpriteLight;
        private static Sprite? _crackedSpriteHeavy;
        private static Sprite? _starGlowSprite;
        private static Sprite? _emptySprite;
        private static Sprite? _emptySpriteBL;
        private static Sprite? _emptySpriteBR;
        private static Sprite? _emptySpriteTL;
        private static Sprite? _emptySpriteTR;

        // Tracks each cell's obstacle type as of the last visual update, so transitions (e.g. a
        // TntBlock cell going from occupied to empty) can be detected the same way the existing
        // ice-shatter check compares sprite identity - generalized to a dictionary since new
        // obstacle types share a sprite/tint rather than each having a unique one.
        private readonly Dictionary<Vector2I, string?> _lastObstacleType = new();

        // Occupied/empty transitions, tracked separately from _lastObstacleType (which can't
        // distinguish "was a plain block" from "was empty" - both store null) - used to detect a
        // block entering/exiting a PortalTile (see PortalTile.OnTurnFinished: it moves the
        // resting block directly above the portal cell, never touching the portal cell itself).
        private readonly Dictionary<Vector2I, bool> _lastOccupied = new();

        // Animation Helpers
        private float _spawnScaleFactor = 1f;
        private float _rotationOffset = 0f;
        private TetrominoType? _lastActiveType;
        private int _lastActivePosY;
        private RotationState _lastActiveRotation;

        // Sprint 12: subtle per-world tint applied to normal (non-obstacle) blocks so each
        // world's board has a slight atmospheric identity without overriding the piece-type
        // colors players rely on to recognize shapes at a glance.
        private Tetriblox.Presentation.Theme.WorldTheme? _worldTheme;

        private void Start()
        {
            // Resolve gameplay engine from container
            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            if (bootstrapper != null)
            {
                _engine = bootstrapper.Container.Resolve<GameEngine>();
                _eventBus = bootstrapper.Container.Resolve<IEventBus>();
                _audioService = bootstrapper.Container.Resolve<IAudioService>();

                var saveService = bootstrapper.Container.Resolve<Tetriblox.Services.Save.ISaveService>();
                int currentWorld = saveService?.CurrentSaveData.Progress.CurrentWorld ?? 1;
                _worldTheme = Tetriblox.Presentation.Theme.WorldThemeRegistry.GetTheme(currentWorld);

                BuildGameplayBackground();
                InitializeGrid();
                
                // Bind cell changes to redraw updates
                _engine.Board.OnCellChanged += UpdateCellVisual;
                StartCoroutine(SpawnLaserAmbientSparks());

                // Redraw all cells to show prepopulated board blockers (prevents invisible starting obstacles)
                var config = _engine.Board.Configuration;
                for (int x = 0; x < config.Width; x++)
                {
                    for (int y = 0; y < config.Height; y++)
                    {
                        UpdateCellVisual(new Vector2I(x, y), _engine.Board.GetCell(new Vector2I(x, y)));
                    }
                }
                
                // Bind active piece alterations
                _engine.OnTickIncremented += OnTickIncrementedHandler;

                if (_eventBus != null)
                {
                    _eventBus.Subscribe<PieceLockedEvent>(OnPieceLockedJuice);
                    _eventBus.Subscribe<LineClearedEvent>(OnLinesClearedJuice);
                    _eventBus.Subscribe<DestroyObstacleObjectiveEvent>(OnObstacleDestroyedJuice);
                    _eventBus.Subscribe<VictoryEvent>(OnVictoryJuice);
                    _eventBus.Subscribe<BossHpChangedEvent>(OnBossHpChangedJuice);
                    _eventBus.Subscribe<BossDefeatedEvent>(OnBossDefeatedJuice);
                    _eventBus.Subscribe<CollectiblePickedEvent>(OnCollectiblePickedJuice);
                }
            }
        }

        private void OnTickIncrementedHandler(long tick)
        {
            UpdatePieceVisuals();
        }

        private void OnPieceLockedJuice(PieceLockedEvent evt)
        {
            _audioService?.PlayDrop();
            Vector3 worldPos = GetWorldPosition(evt.LockPosition);
            ParticleManager.Instance.PlayLandingEffect(worldPos, GetColorForPiece(evt.PieceType));
            ParticleManager.Instance.PlayDustLand(worldPos, GetColorForPiece(evt.PieceType));
            StartCoroutine(UIAnimation.ShakeRect(transform, 0.12f, 0.08f));
        }

        private void OnLinesClearedJuice(LineClearedEvent evt)
        {
            _audioService?.PlayClear();
            if (evt.RowIndices != null && evt.RowIndices.Count > 0)
            {
                int middleRow = evt.RowIndices[evt.RowIndices.Count / 2];
                Vector3 centerPos = GetWorldPosition(new Vector2I(_engine?.Board.Configuration.Width / 2 ?? 5, middleRow));
                ParticleManager.Instance.PlayLineClearEffect(centerPos, Color.cyan, evt.RowIndices.Count);

                // Back-to-back clears (ComboCount from GameEngine's consecutive-lock tracking) get
                // their own celebration burst, distinct from the per-clear line-clear burst above.
                if (evt.ComboCount > 1)
                {
                    ParticleManager.Instance.PlayComboEffect(centerPos + Vector3.up * 0.4f, evt.ComboCount);
                }

                if (Camera.main != null)
                {
                    StartCoroutine(UIAnimation.ShakeRect(Camera.main.transform, 0.28f, evt.RowIndices.Count * 0.15f));
                }

                int scoreEarned = evt.RowIndices.Count * 150;
                string popupText = $"+{scoreEarned}";
                if (evt.RowIndices.Count > 1) popupText += $" ({evt.RowIndices.Count}x COMBO!)";
                SpawnFloatingPopup(popupText, centerPos + Vector3.up * 0.8f, evt.RowIndices.Count > 1 ? Color.yellow : Color.cyan);
            }
        }

        private void OnObstacleDestroyedJuice(DestroyObstacleObjectiveEvent evt)
        {
            Vector3 worldPos = GetWorldPosition(evt.Position);
            if (evt.ObstacleType == "StarBlock")
            {
                ParticleManager.Instance.PlayStarEffect(worldPos);
            }
            else if (evt.ObstacleType == "StoneBlock")
            {
                ParticleManager.Instance.PlayStoneBreakEffect(worldPos);
            }
        }

        private void OnVictoryJuice(VictoryEvent evt)
        {
            if (_engine == null) return;
            Vector3 boardCenter = GetWorldPosition(new Vector2I(_engine.Board.Configuration.Width / 2, _engine.Board.Configuration.Height / 2));
            if (_engine.Board.IsFullyEmpty())
            {
                ParticleManager.Instance.PlayPerfectClearEffect(boardCenter);
            }
            else
            {
                ParticleManager.Instance.PlayVictoryEffect(boardCenter);
            }
        }

        // BossHpChangedEvent also fires once at boss spawn (CurrentHp == MaxHp) - only treat an
        // actual decrease as a hit worth celebrating.
        private int _lastBossHp = -1;
        private static readonly Vector2I BossCorePosition = new(4, 19); // Matches BossManager's fixed spawn position (Sprint 9).

        private void OnBossHpChangedJuice(BossHpChangedEvent evt)
        {
            if (_lastBossHp >= 0 && evt.CurrentHp < _lastBossHp)
            {
                Vector3 pos = GetWorldPosition(BossCorePosition);
                ParticleManager.Instance.PlayBossAttackEffect(pos);

                // Per-boss-type flavor layered on top of the generic hit burst.
                switch (evt.BossType)
                {
                    case "Volcano": ParticleManager.Instance.PlayFireEffect(pos); break;
                    case "ForestGuardian": ParticleManager.Instance.PlayLeavesEffect(pos); break;
                    case "IceTitan": ParticleManager.Instance.PlayIceBreakEffect(pos); break;
                    case "Machine": ParticleManager.Instance.PlaySmokeEffect(pos); break;
                }
            }
            _lastBossHp = evt.CurrentHp;
        }

        private void OnCollectiblePickedJuice(CollectiblePickedEvent evt)
        {
            // CollectiblePickedEvent doesn't carry a board position (only the collectible id) -
            // board center is a reasonable quick approximation rather than plumbing a position
            // through Board.PendingCollectiblePickups/ObstacleManager for this.
            if (_engine == null) return;
            Vector3 center = GetWorldPosition(new Vector2I(_engine.Board.Configuration.Width / 2, _engine.Board.Configuration.Height / 2));
            ParticleManager.Instance.PlayMagicEffect(center);
        }

        private void OnBossDefeatedJuice(BossDefeatedEvent evt)
        {
            ParticleManager.Instance.PlayBossDefeatEffect(GetWorldPosition(BossCorePosition));
            CameraEffectsService.Instance?.PlayImpact(0.5f, 0.35f);
            _lastBossHp = -1;
        }

        // Pooled the same way ParticleManager pools its particles (Sprint 12 Phase 2 perf pass) -
        // this fires on every line clear, so it was creating/destroying a GameObject that
        // frequently.
        private readonly Stack<GameObject> _popupPool = new();
        private const int MaxPooledPopups = 16;

        private GameObject RentPopup()
        {
            if (_popupPool.Count > 0)
            {
                GameObject p = _popupPool.Pop();
                p.SetActive(true);
                return p;
            }

            GameObject popupObj = new GameObject("FloatingPopup", typeof(Canvas), typeof(Text));
            Canvas canvas = popupObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 500;

            RectTransform rt = popupObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(4f, 1.5f);

            Text txt = popupObj.GetComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 42;
            txt.alignment = TextAnchor.MiddleCenter;

            return popupObj;
        }

        private void ReturnPopup(GameObject popupObj)
        {
            if (popupObj == null) return;
            popupObj.SetActive(false);
            popupObj.transform.SetParent(transform, false);
            if (_popupPool.Count < MaxPooledPopups)
            {
                _popupPool.Push(popupObj);
            }
            else
            {
                Destroy(popupObj);
            }
        }

        private void SpawnFloatingPopup(string text, Vector3 startPos, Color color)
        {
            GameObject popupObj = RentPopup();
            popupObj.transform.SetParent(null, true);
            popupObj.transform.position = startPos;
            popupObj.transform.localScale = Vector3.one * 0.6f;

            Text txt = popupObj.GetComponent<Text>();
            txt.text = text;
            txt.color = color;

            StartCoroutine(AnimateFloatingPopup(popupObj, startPos));
        }

        private IEnumerator AnimateFloatingPopup(GameObject popupObj, Vector3 startPos)
        {
            float duration = 0.8f;
            float elapsed = 0f;
            Transform t = popupObj.transform;
            Text txt = popupObj.GetComponent<Text>();
            Color initialColor = txt.color;

            while (elapsed < duration)
            {
                if (popupObj == null) yield break;
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;

                t.position = startPos + Vector3.up * Mathf.Lerp(0f, 2.0f, UIAnimation.Evaluate(EasingType.EaseOutCubic, progress));
                t.localScale = Vector3.Lerp(Vector3.one * 0.6f, Vector3.one * 1.1f, UIAnimation.Evaluate(EasingType.EaseOutBack, Mathf.Min(1f, progress * 2f)));

                Color c = initialColor;
                if (progress > 0.5f)
                {
                    c.a = Mathf.Lerp(1f, 0f, (progress - 0.5f) * 2f);
                    txt.color = c;
                }
                yield return null;
            }

            ReturnPopup(popupObj);
        }

        /// <summary>
        /// World-space equivalent of WorldMapPresenter.BuildBackground (sky gradient, near/far
        /// silhouettes, fog band) - the Gameplay screen never had a themed background at all
        /// before Sprint 12. Uses SpriteRenderers (not UI Images) since the grid itself renders
        /// in world space via an orthographic camera, not a ScreenSpaceOverlay canvas.
        /// </summary>
        private void BuildGameplayBackground()
        {
            if (_worldTheme == null) return;

            GameObject bgRoot = new GameObject("GameplayBackground");
            bgRoot.transform.SetParent(transform, false);

            // Sky gradient - a tall vertical-gradient strip stretched wide, well behind the grid.
            GameObject skyObj = new GameObject("SkyGradient", typeof(SpriteRenderer));
            skyObj.transform.SetParent(bgRoot.transform, false);
            skyObj.transform.localPosition = new Vector3(0f, 0f, 1f);
            SpriteRenderer skySr = skyObj.GetComponent<SpriteRenderer>();
            Texture2D skyTex = UIDesignSystem.MakeGradientTexture(_worldTheme.SkyBottom, _worldTheme.SkyTop, 2, 64);
            skySr.sprite = Sprite.Create(skyTex, new Rect(0, 0, 2, 64), new Vector2(0.5f, 0.5f), 1f);
            skySr.sortingOrder = -10;
            skyObj.transform.localScale = new Vector3(50f, 1f, 1f);

            // Near/far silhouettes, same soft-top-edge technique as WorldMapPresenter's.
            CreateWorldSilhouette(bgRoot.transform, _worldTheme.SilhouetteFarColor, height: 9f, yPos: -3f, sortingOrder: -8, driftSpeed: 0.06f);
            CreateWorldSilhouette(bgRoot.transform, _worldTheme.SilhouetteNearColor, height: 6f, yPos: -7f, sortingOrder: -7, driftSpeed: 0.15f);

            // Fog band - a translucent horizontal strip.
            GameObject fogObj = new GameObject("FogBand", typeof(SpriteRenderer));
            fogObj.transform.SetParent(bgRoot.transform, false);
            fogObj.transform.localPosition = new Vector3(0f, 1f, 0.5f);
            SpriteRenderer fogSr = fogObj.GetComponent<SpriteRenderer>();
            Texture2D fogTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Color fogColor = _worldTheme.FogColor;
            fogColor.a = _worldTheme.FogAlpha;
            for (int x = 0; x < 2; x++) for (int y = 0; y < 2; y++) fogTex.SetPixel(x, y, fogColor);
            fogTex.Apply();
            fogSr.sprite = Sprite.Create(fogTex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 1f);
            fogSr.sortingOrder = -6;
            fogObj.transform.localScale = new Vector3(50f, 4f, 1f);

            // Ambient lighting tint - a faint full-screen wash of the world's atmosphere color,
            // sitting just behind the grid so each world reads with a subtly different "mood"
            // (Part 10 theme override) without touching the block sprites themselves.
            GameObject lightObj = new GameObject("AmbientLightTint", typeof(SpriteRenderer));
            lightObj.transform.SetParent(bgRoot.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0f, 0.2f);
            SpriteRenderer lightSr = lightObj.GetComponent<SpriteRenderer>();
            Texture2D lightTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Color lightColor = _worldTheme.AmbientParticleColor;
            lightColor.a = 0.08f;
            for (int x = 0; x < 2; x++) for (int y = 0; y < 2; y++) lightTex.SetPixel(x, y, lightColor);
            lightTex.Apply();
            lightSr.sprite = Sprite.Create(lightTex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 1f);
            lightSr.sortingOrder = -3;
            lightObj.transform.localScale = new Vector3(50f, 30f, 1f);

            // A few slow ambient particles drifting behind the board, reusing ParticleManager's
            // existing world-space burst rather than building a bespoke drift system.
            StartCoroutine(SpawnAmbientBackgroundParticles());
        }

        private void CreateWorldSilhouette(Transform parent, Color color, float height, float yPos, int sortingOrder, float driftSpeed = 0f)
        {
            GameObject obj = new GameObject("Silhouette", typeof(SpriteRenderer));
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = new Vector3(0f, yPos, 0.8f);

            int texHeight = 64;
            Texture2D tex = new Texture2D(2, texHeight, TextureFormat.RGBA32, false);
            for (int y = 0; y < texHeight; y++)
            {
                float edgeFade = Mathf.Clamp01((float)y / 12f); // soft top edge
                for (int x = 0; x < 2; x++) tex.SetPixel(x, y, new Color(color.r, color.g, color.b, edgeFade * color.a));
            }
            tex.Apply();

            float pixelsPerUnit = texHeight / height; // sprite is exactly `height` world units tall at scale 1
            SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 2, texHeight), new Vector2(0.5f, 0f), pixelsPerUnit);
            sr.sortingOrder = sortingOrder;

            // Stretch to a generous fixed world-unit width (100) regardless of aspect ratio -
            // base sprite width at scale 1 is (2 / pixelsPerUnit) world units.
            float baseWidth = 2f / pixelsPerUnit;
            obj.transform.localScale = new Vector3(100f / baseWidth, 1f, 1f);

            // Classic parallax: layers drift horizontally at different speeds for a sense of
            // depth. The camera itself never moves in this game, so depth comes from the
            // background layers moving independently rather than from camera-follow.
            if (driftSpeed != 0f) StartCoroutine(DriftHorizontally(obj.transform, driftSpeed));
        }

        private IEnumerator DriftHorizontally(Transform target, float speed)
        {
            while (target != null)
            {
                target.localPosition += new Vector3(speed * Time.deltaTime, 0f, 0f);
                if (Mathf.Abs(target.localPosition.x) > 15f)
                {
                    target.localPosition = new Vector3(-Mathf.Sign(target.localPosition.x) * 15f, target.localPosition.y, target.localPosition.z);
                }
                yield return null;
            }
        }

        private IEnumerator SpawnAmbientBackgroundParticles()
        {
            while (this != null && enabled)
            {
                float x = UnityEngine.Random.Range(-9f, 9f);
                float y = UnityEngine.Random.Range(-6f, 6f);
                ParticleManager.Instance.PlayMenuAmbient(new Vector3(x, y, 2f));
                yield return new WaitForSeconds(UnityEngine.Random.Range(2.5f, 5f));
            }
        }

        /// <summary>
        /// LaserTile's real activation timing lives in the deterministic Puzzle-layer simulation
        /// (interval/turn-count based) with no Presentation-facing event - rather than plumbing
        /// one through for this, a periodic scan-and-spark gives lasers visual life without
        /// claiming to be perfectly synced to the exact beam-fire turn.
        /// </summary>
        private IEnumerator SpawnLaserAmbientSparks()
        {
            while (this != null && enabled && _engine != null)
            {
                yield return new WaitForSeconds(1.5f);
                if (_engine == null) yield break;

                var config = _engine.Board.Configuration;
                for (int x = 0; x < config.Width; x++)
                {
                    for (int y = 0; y < config.Height; y++)
                    {
                        var cell = _engine.Board.GetCell(new Vector2I(x, y));
                        if (cell.ObstacleType == "LaserTile")
                        {
                            ParticleManager.Instance.PlayLaserSparkEffect(GetWorldPosition(new Vector2I(x, y)));
                        }
                    }
                }
            }
        }

        private void InitializeGrid()
        {
            if (_engine == null) return;

            GenerateProceduralSprites();

            var config = _engine.Board.Configuration;
            _gridRenderers = new SpriteRenderer[config.Width, config.Height];

            // 1. Instantiate Board Grid Cells (Visible Region)
            float startX = -(config.Width * (CellSize + CellSpacing)) * 0.5f + (CellSize * 0.5f);
            float startY = -(config.Height * (CellSize + CellSpacing)) * 0.5f + (CellSize * 0.5f);

            for (int x = 0; x < config.Width; x++)
            {
                for (int y = 0; y < config.Height; y++)
                {
                    GameObject cellObj = new GameObject($"Cell_{x}_{y}");
                    cellObj.transform.SetParent(transform);
                    cellObj.transform.localPosition = new Vector3(
                        startX + x * (CellSize + CellSpacing),
                        startY + y * (CellSize + CellSpacing),
                        0
                    );
                    cellObj.transform.localScale = new Vector3(CellSize, CellSize, 1f);

                    SpriteRenderer sr = cellObj.AddComponent<SpriteRenderer>();
                    if (x == 0 && y == 0) sr.sprite = _emptySpriteBL;
                    else if (x == config.Width - 1 && y == 0) sr.sprite = _emptySpriteBR;
                    else if (x == 0 && y == config.Height - 1) sr.sprite = _emptySpriteTL;
                    else if (x == config.Width - 1 && y == config.Height - 1) sr.sprite = _emptySpriteTR;
                    else sr.sprite = _emptySprite;

                    sr.color = Color.white; // Let the texture define the color and transparency!
                    sr.sortingOrder = 10;
                    _gridRenderers[x, y] = sr;
                }
            }

            // 2. Setup Active Piece Visuals (4 blocks under standard rules)
            _activePieceRenderers = new SpriteRenderer[4];
            GameObject activeParent = new GameObject("ActivePieceVisual");
            activeParent.transform.SetParent(transform);
            activeParent.transform.localPosition = Vector3.zero;

            for (int i = 0; i < 4; i++)
            {
                GameObject blockObj = new GameObject($"ActiveBlock_{i}");
                blockObj.transform.SetParent(activeParent.transform);
                blockObj.transform.localScale = new Vector3(CellSize, CellSize, 1f);
                SpriteRenderer sr = blockObj.AddComponent<SpriteRenderer>();
                sr.sprite = _blockSprite;
                sr.sortingOrder = 12; // Render in front of grid and ghost
                sr.enabled = false;
                _activePieceRenderers[i] = sr;
            }

            // 3. Setup Ghost Piece Visuals (4 blocks with transparency)
            _ghostPieceRenderers = new SpriteRenderer[4];
            GameObject ghostParent = new GameObject("GhostPieceVisual");
            ghostParent.transform.SetParent(transform);
            ghostParent.transform.localPosition = Vector3.zero;

            for (int i = 0; i < 4; i++)
            {
                GameObject blockObj = new GameObject($"GhostBlock_{i}");
                blockObj.transform.SetParent(ghostParent.transform);
                blockObj.transform.localScale = new Vector3(CellSize, CellSize, 1f);
                SpriteRenderer sr = blockObj.AddComponent<SpriteRenderer>();
                sr.sprite = _blockSprite;
                sr.color = new Color(1, 1, 1, 0.25f); // 25% transparent white guide
                sr.sortingOrder = 11; // Render behind active but in front of grid cells
                sr.enabled = false;
                _ghostPieceRenderers[i] = sr;
            }
        }

        private void GenerateProceduralSprites()
        {
            if (_blockSprite != null) return; // Already built by an earlier instance - shared static assets.

            int size = 64; // Higher resolution for smoother round corners
            Texture2D blockTex = new Texture2D(size, size);

            // Clear to transparent
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    blockTex.SetPixel(x, y, new Color(0, 0, 0, 0));
                }
            }

            // Beautiful occupied block: rounded corners, linear gradient, inner highlight, bottom shadow, glossy diagonal
            float blockR = 14f;
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    bool isOutside = false;
                    if (x < blockR && y > size - 1 - blockR) {
                        float dx = x - blockR;
                        float dy = y - (size - 1 - blockR);
                        if (dx * dx + dy * dy > blockR * blockR) isOutside = true;
                    }
                    else if (x > size - 1 - blockR && y > size - 1 - blockR) {
                        float dx = x - (size - 1 - blockR);
                        float dy = y - (size - 1 - blockR);
                        if (dx * dx + dy * dy > blockR * blockR) isOutside = true;
                    }
                    else if (x < blockR && y < blockR) {
                        float dx = x - blockR;
                        float dy = y - blockR;
                        if (dx * dx + dy * dy > blockR * blockR) isOutside = true;
                    }
                    else if (x > size - 1 - blockR && y < blockR) {
                        float dx = x - (size - 1 - blockR);
                        float dy = y - blockR;
                        if (dx * dx + dy * dy > blockR * blockR) isOutside = true;
                    }

                    if (!isOutside)
                    {
                        // Base color (white, to be tinted by active color)
                        Color c = Color.white;
                        
                        // 1. Smooth linear top-to-bottom gradient
                        float verticalFactor = (float)y / size;
                        c = Color.Lerp(new Color(0.82f, 0.82f, 0.82f, 1f), Color.white, verticalFactor);

                        // 2. Inner highlights
                        if (y > size - 5 && x >= 4 && x <= size - 5)
                            c = Color.Lerp(c, Color.white, 0.55f); // Top bevel edge
                        else if (x < 5 && y >= 4 && y <= size - 5)
                            c = Color.Lerp(c, Color.white, 0.3f);  // Left bevel edge
                        
                        // 3. Inner shadow on bottom/right
                        if (y < 5)
                            c = Color.Lerp(c, new Color(0.25f, 0.25f, 0.25f, 1f), (5 - y) / 5f * 0.35f);
                        else if (x > size - 5)
                            c = Color.Lerp(c, new Color(0.35f, 0.35f, 0.35f, 1f), (x - (size - 5)) / 5f * 0.25f);

                        // 4. Glossy diagonal stripe
                        float diagonal = x + y;
                        if (diagonal > size * 1.1f && diagonal < size * 1.3f)
                        {
                            float dist = Mathf.Abs(diagonal - size * 1.2f) / (size * 0.1f);
                            float gloss = Mathf.Clamp01(1f - dist) * 0.3f;
                            c = Color.Lerp(c, Color.white, gloss);
                        }

                        blockTex.SetPixel(x, y, c);
                    }
                }
            }
            blockTex.Apply();
            _blockSprite = Sprite.Create(blockTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _iceBlockSprite = CreateIceBlockSprite(size);
            _crackedSpriteLight = CreateCrackedBlockSprite(size, blockTex, severity: 0.4f);
            _crackedSpriteHeavy = CreateCrackedBlockSprite(size, blockTex, severity: 1f);
            _starGlowSprite = CreateGlowRingSprite(size);

            // Generate the five empty sprites (sharp center, rounded corners for outer grid bounds)
            float cornerRadius = 24f; // Large rounded corners for the outer container boundary
            _emptySprite   = CreateEmptyCellSprite(size, false, false, false, false, 0f);
            _emptySpriteBL = CreateEmptyCellSprite(size, true, false, false, false, cornerRadius);
            _emptySpriteBR = CreateEmptyCellSprite(size, false, true, false, false, cornerRadius);
            _emptySpriteTL = CreateEmptyCellSprite(size, false, false, true, false, cornerRadius);
            _emptySpriteTR = CreateEmptyCellSprite(size, false, false, false, true, cornerRadius);
        }

        private Sprite CreateIceBlockSprite(int size)
        {
            Texture2D iceTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float blockR = 12f; // Rounded corner radius

            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    // Check rounded corners
                    bool isOutside = false;
                    if (x < blockR && y > size - 1 - blockR) {
                        float dx = x - blockR;
                        float dy = y - (size - 1 - blockR);
                        if (dx * dx + dy * dy > blockR * blockR) isOutside = true;
                    }
                    else if (x > size - 1 - blockR && y > size - 1 - blockR) {
                        float dx = x - (size - 1 - blockR);
                        float dy = y - (size - 1 - blockR);
                        if (dx * dx + dy * dy > blockR * blockR) isOutside = true;
                    }
                    else if (x < blockR && y < blockR) {
                        float dx = x - blockR;
                        float dy = y - blockR;
                        if (dx * dx + dy * dy > blockR * blockR) isOutside = true;
                    }
                    else if (x > size - 1 - blockR && y < blockR) {
                        float dx = x - (size - 1 - blockR);
                        float dy = y - blockR;
                        if (dx * dx + dy * dy > blockR * blockR) isOutside = true;
                    }

                    if (isOutside)
                    {
                        iceTex.SetPixel(x, y, new Color(0, 0, 0, 0));
                    }
                    else
                    {
                        // Generate crystalline ice gradient & facets
                        float cx = size * 0.5f;
                        float cy = size * 0.5f;
                        float dx = x - cx;
                        float dy = y - cy;
                        float distFromCenter = Mathf.Sqrt(dx * dx + dy * dy);
                        float maxDist = size * 0.707f;
                        float normDist = distFromCenter / maxDist;

                        // Deep glacial blue at the edges, bright glowing cyan-white in center
                        Color baseIceColor = Color.Lerp(new Color(0.25f, 0.75f, 1f, 1f), new Color(0.04f, 0.28f, 0.65f, 1f), normDist);

                        // Highlight the borders for glowing chiseled ice look
                        float borderDist = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                        if (borderDist < 4f)
                        {
                            // Glowing white ice rim
                            baseIceColor = Color.Lerp(baseIceColor, new Color(0.9f, 0.98f, 1.0f, 1f), 0.9f);
                        }
                        else if (borderDist < 9f)
                        {
                            // Bright cyan inner rim
                            baseIceColor = Color.Lerp(baseIceColor, new Color(0.45f, 0.9f, 1.0f, 1f), 0.75f);
                        }

                        // Facets: Let's create diagonal cuts using mathematical waves
                        float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                        float facetWave = Mathf.Sin(angle * 6f * Mathf.Deg2Rad); // 6 facets
                        if (Mathf.Abs(facetWave) < 0.12f && borderDist >= 8f && borderDist <= size - 8f)
                        {
                            if (facetWave > 0f)
                            {
                                baseIceColor = Color.Lerp(baseIceColor, Color.white, 0.45f); // Ice facet highlight
                            }
                            else
                            {
                                baseIceColor = Color.Lerp(baseIceColor, new Color(0.01f, 0.15f, 0.4f), 0.35f); // Ice facet shadow
                            }
                        }

                        // Add small sparkles / glints matching user reference image
                        float sparkleDist1 = Mathf.Abs(x - (size * 0.25f)) + Mathf.Abs(y - (size * 0.25f));
                        float sparkleDist2 = Mathf.Abs(x - (size * 0.75f)) + Mathf.Abs(y - (size * 0.6f));
                        if (sparkleDist1 < 4f)
                        {
                            baseIceColor = Color.Lerp(baseIceColor, Color.white, (4f - sparkleDist1) / 4f);
                        }
                        if (sparkleDist2 < 4f)
                        {
                            baseIceColor = Color.Lerp(baseIceColor, Color.white, (4f - sparkleDist2) / 4f);
                        }

                        iceTex.SetPixel(x, y, baseIceColor);
                    }
                }
            }

            iceTex.Apply();
            return Sprite.Create(iceTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>
        /// Damage-state variant of the base block sprite: same gradient/bevel/gloss look, with
        /// jagged crack strokes darkened over it. Used for StoneBlock as its Integrity drops,
        /// reinforcing the damage the game logic already tracks per cell.
        /// </summary>
        private Sprite CreateCrackedBlockSprite(int size, Texture2D baseTex, float severity)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels(baseTex.GetPixels());

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            Vector2[] crackEnds =
            {
                new Vector2(size * 0.2f, size * 0.15f),
                new Vector2(size * 0.8f, size * 0.78f),
                new Vector2(size * 0.78f, size * 0.18f),
            };
            int strokeCount = severity >= 1f ? 3 : 2;
            Color crackColor = new Color(0.08f, 0.08f, 0.08f, 0.85f * severity);

            for (int i = 0; i < strokeCount; i++)
            {
                DrawLineOnTexture(tex, center, crackEnds[i], crackColor, thickness: 1.6f);
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>Draws a thin anti-aliased line onto an already-opaque texture, skipping fully transparent pixels so the stroke stays clipped to the rounded block shape beneath it.</summary>
        private static void DrawLineOnTexture(Texture2D tex, Vector2 a, Vector2 b, Color strokeColor, float thickness)
        {
            int size = tex.width;
            Vector2 ab = b - a;
            float abLenSq = Mathf.Max(0.0001f, ab.sqrMagnitude);

            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    Color existing = tex.GetPixel(x, y);
                    if (existing.a <= 0.01f) continue;

                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / abLenSq);
                    Vector2 closest = a + ab * t;
                    float dist = Vector2.Distance(p, closest);

                    if (dist <= thickness)
                    {
                        float strength = Mathf.Clamp01(1f - dist / thickness) * strokeColor.a;
                        Color blended = Color.Lerp(existing, new Color(strokeColor.r, strokeColor.g, strokeColor.b, existing.a), strength);
                        tex.SetPixel(x, y, blended);
                    }
                }
            }
        }

        /// <summary>Soft radial glow ring, shown behind StarBlock cells as a gentle "special" highlight.</summary>
        private Sprite CreateGlowRingSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float ringRadius = size * 0.42f;
            float ringWidth = size * 0.14f;

            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float ringDist = Mathf.Abs(dist - ringRadius);
                    float alpha = Mathf.Clamp01(1f - ringDist / ringWidth);
                    tex.SetPixel(x, y, new Color(1f, 0.92f, 0.4f, alpha * 0.85f));
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private Sprite CreateEmptyCellSprite(int size, bool roundBL, bool roundBR, bool roundTL, bool roundTR, float emptyR)
        {
            Texture2D emptyTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            // Clear to transparent first
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    emptyTex.SetPixel(x, y, new Color(0, 0, 0, 0));
                }
            }

            float dotR = 1.2f; // Smaller radius for thin dot indicators
            float dotRSq = dotR * dotR;

            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    bool isOutside = false;

                    // Container boundary corner clipping
                    if (roundTL && x < emptyR && y > size - 1 - emptyR) {
                        float dx = x - emptyR;
                        float dy = y - (size - 1 - emptyR);
                        if (dx * dx + dy * dy > emptyR * emptyR) isOutside = true;
                    }
                    else if (roundTR && x > size - 1 - emptyR && y > size - 1 - emptyR) {
                        float dx = x - (size - 1 - emptyR);
                        float dy = y - (size - 1 - emptyR);
                        if (dx * dx + dy * dy > emptyR * emptyR) isOutside = true;
                    }
                    else if (roundBL && x < emptyR && y < emptyR) {
                        float dx = x - emptyR;
                        float dy = y - emptyR;
                        if (dx * dx + dy * dy > emptyR * emptyR) isOutside = true;
                    }
                    else if (roundBR && x > size - 1 - emptyR && y < emptyR) {
                        float dx = x - (size - 1 - emptyR);
                        float dy = y - emptyR;
                        if (dx * dx + dy * dy > emptyR * emptyR) isOutside = true;
                    }

                    if (isOutside)
                    {
                        emptyTex.SetPixel(x, y, new Color(0, 0, 0, 0));
                    }
                    else
                    {
                        // Check if pixel falls inside any of the 4 corner quarter-dots
                        bool isDot = false;
                        
                        // Bottom-Left corner
                        float dBL = x * x + y * y;
                        if (dBL <= dotRSq) isDot = true;

                        // Bottom-Right corner
                        float dBR = (size - 1 - x) * (size - 1 - x) + y * y;
                        if (dBR <= dotRSq) isDot = true;

                        // Top-Left corner
                        float dTL = x * x + (size - 1 - y) * (size - 1 - y);
                        if (dTL <= dotRSq) isDot = true;

                        // Top-Right corner
                        float dTR = (size - 1 - x) * (size - 1 - x) + (size - 1 - y) * (size - 1 - y);
                        if (dTR <= dotRSq) isDot = true;

                        // Base color: solid dark navy
                        Color c = new Color(0.04f, 0.05f, 0.10f, 1.0f);
                        if (isDot)
                        {
                            c = new Color(1f, 1f, 1f, 0.05f); // Gentle, extremely faint white dot (5% alpha)
                        }
                        emptyTex.SetPixel(x, y, c);
                    }
                }
            }
            emptyTex.Apply();
            return Sprite.Create(emptyTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        public void UpdateCellDimensions()
        {
            if (_gridRenderers == null || _engine == null) return;

            var config = _engine.Board.Configuration;
            float startX = -(config.Width * (CellSize + CellSpacing)) * 0.5f + (CellSize * 0.5f);
            float startY = -(config.Height * (CellSize + CellSpacing)) * 0.5f + (CellSize * 0.5f);

            for (int x = 0; x < config.Width; x++)
            {
                for (int y = 0; y < config.Height; y++)
                {
                    SpriteRenderer sr = _gridRenderers[x, y];
                    if (sr != null)
                    {
                        sr.transform.localPosition = new Vector3(
                            startX + x * (CellSize + CellSpacing),
                            startY + y * (CellSize + CellSpacing),
                            0
                        );
                        sr.transform.localScale = new Vector3(CellSize, CellSize, 1f);
                    }
                }
            }

            if (_activePieceRenderers != null)
            {
                foreach (var r in _activePieceRenderers)
                {
                    if (r != null) r.transform.localScale = new Vector3(CellSize, CellSize, 1f);
                }
            }
            if (_ghostPieceRenderers != null)
            {
                foreach (var r in _ghostPieceRenderers)
                {
                    if (r != null) r.transform.localScale = new Vector3(CellSize, CellSize, 1f);
                }
            }
        }

        private IEnumerator JuiceShatterAnimation(Transform cellTransform)
        {
            float duration = 0.25f;
            float elapsed = 0f;
            Vector3 originalScale = Vector3.one;

            while (elapsed < duration)
            {
                if (cellTransform == null) yield break;
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;
                // Pop up to 1.35x scale, then spring back to 1.0x
                float scaleVal = 1f + Mathf.Sin(progress * Mathf.PI) * 0.35f;
                cellTransform.localScale = originalScale * scaleVal;
                yield return null;
            }

            if (cellTransform != null) cellTransform.localScale = originalScale;
        }

        private void UpdateCellVisual(Vector2I pos, CellState state)
        {
            if (_gridRenderers == null || _engine == null) return;
            
            // Render only visible cells
            if (pos.Y >= _engine.Board.Configuration.Height) return;

            SpriteRenderer sr = _gridRenderers[pos.X, pos.Y];

            // Detect if this cell was an IceBlock and just shattered
            bool wasIce = (sr.sprite == _iceBlockSprite);
            bool isCurrentlyIce = (state.IsOccupied && state.ObstacleType == "IceBlock");
            if (wasIce && !isCurrentlyIce)
            {
                // Trigger glacial shatter burst particles
                ParticleManager.Instance.PlayIceBreakEffect(GetWorldPosition(pos));
                // Play feedback sound and animate underlying block reveal
                _audioService?.PlayDrop();
                StartCoroutine(JuiceShatterAnimation(sr.transform));
            }

            // TNT detonation: the primary blast cell empties itself before clearing its 3x3
            // radius (see TntBlock.OnCleared) - a cell that was TntBlock and is now unoccupied
            // just detonated.
            _lastObstacleType.TryGetValue(pos, out string? previousObstacleType);
            if (previousObstacleType == "TntBlock" && !state.IsOccupied)
            {
                ParticleManager.Instance.PlayExplosionEffect(GetWorldPosition(pos));
                ParticleManager.Instance.PlaySmokeEffect(GetWorldPosition(pos));
            }

            // Portal teleport: the moved block is always at position+Up relative to the portal
            // cell itself (see PortalTile.OnTurnFinished) - a pure occupied<->empty flip directly
            // above a PortalTile is a teleport in or out.
            _lastOccupied.TryGetValue(pos, out bool wasOccupied);
            if (wasOccupied != state.IsOccupied)
            {
                Vector2I belowPos = pos + Vector2I.Down;
                if (_engine.Board.IsWithinBounds(belowPos) && _engine.Board.GetCell(belowPos).ObstacleType == "PortalTile")
                {
                    ParticleManager.Instance.PlayPortalEffect(GetWorldPosition(pos));
                }
            }
            _lastOccupied[pos] = state.IsOccupied;
            _lastObstacleType[pos] = state.IsOccupied ? state.ObstacleType : null;

            if (state.IsOccupied)
            {
                if (state.ObstacleType == "IceBlock")
                {
                    sr.sprite = _iceBlockSprite != null ? _iceBlockSprite : _blockSprite;
                }
                else if (state.ObstacleType == "StoneBlock" && state.Integrity <= 1 && _crackedSpriteHeavy != null)
                {
                    sr.sprite = _crackedSpriteHeavy;
                }
                else if (state.ObstacleType == "StoneBlock" && state.Integrity == 2 && _crackedSpriteLight != null)
                {
                    sr.sprite = _crackedSpriteLight;
                }
                else
                {
                    sr.sprite = _blockSprite;
                }

                // Soft glow ring behind StarBlock cells - lazily created the same way the
                // obstacle emoji TextOverlay child is, so non-star cells pay no extra cost.
                UpdateStarGlow(sr, state.ObstacleType == "StarBlock");

                if (!string.IsNullOrEmpty(state.ObstacleType))
                {
                    // Tint obstacles using distinct premium colors
                    sr.color = state.ObstacleType switch
                    {
                        "StarBlock" => new Color(1.00f, 0.82f, 0.10f, 1f),   // Bright Gold
                        "IceBlock" => state.Integrity > 1 ? Color.white : new Color(1f, 1f, 1f, 0.65f), // Crystal ice colors, semi-transparent when damaged
                        "LockedBlock" => new Color(0.85f, 0.65f, 0.10f, 1f), // Padlock Gold
                        "KeyBlock" => new Color(1.00f, 0.88f, 0.20f, 1f),    // Key Yellow
                        "SteelBlock" => new Color(0.45f, 0.48f, 0.55f, 1f),  // Metallic Grey
                        "WoodBlock" => new Color(0.62f, 0.42f, 0.20f, 1f),   // Wood Brown
                        "StoneBlock" => state.Integrity switch
                        {
                            3 => new Color(0.38f, 0.38f, 0.38f, 1f),         // Dense Dark Stone
                            2 => new Color(0.55f, 0.55f, 0.55f, 0.9f),       // Medium Stone (Cracked)
                            _ => new Color(0.72f, 0.72f, 0.72f, 0.8f)        // Light Stone (Crumbling)
                        },
                        "PortalTile" => new Color(0.55f, 0.15f, 0.75f, 1f),  // Portal Purple
                        "ConveyorTile" => new Color(0.85f, 0.55f, 0.10f, 1f), // Conveyor Amber
                        "SwitchTile" => new Color(0.15f, 0.65f, 0.70f, 1f),  // Switch Teal
                        "LaserTile" => new Color(0.85f, 0.15f, 0.15f, 1f),   // Laser Red
                        "CrateBlock" => new Color(0.70f, 0.55f, 0.30f, 1f),  // Crate Tan
                        "TntBlock" => new Color(0.90f, 0.25f, 0.10f, 1f),    // TNT Orange-Red
                        _ => Color.gray
                    };
                }
                else
                {
                    sr.color = GetColorForTheme(state.VisualThemeIndex - 1);
                }

                // Dynamic 3D Text Overlay for Obstacles
                Transform overlayTextTransform = sr.transform.Find("TextOverlay");
                TextMesh? tm = null;
                if (overlayTextTransform != null)
                {
                    tm = overlayTextTransform.GetComponent<TextMesh>();
                }
                
                if (!string.IsNullOrEmpty(state.ObstacleType))
                {
                    if (tm == null)
                    {
                        GameObject overlayObj = new GameObject("TextOverlay", typeof(TextMesh));
                        overlayObj.transform.SetParent(sr.transform, false);
                        overlayObj.transform.localPosition = Vector3.zero;
                        tm = overlayObj.GetComponent<TextMesh>();
                        tm.alignment = TextAlignment.Center;
                        tm.anchor = TextAnchor.MiddleCenter;
                        tm.fontSize = 24;
                        tm.characterSize = 0.12f;
                        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                        overlayObj.GetComponent<MeshRenderer>().material = tm.font.material;
                    }
                    
                    tm.text = state.ObstacleType switch
                    {
                        "StarBlock" => "★",
                        "LockedBlock" => "🔒",
                        "KeyBlock" => "🔑",
                        "WoodBlock" => "🪵",
                        "IceBlock" => "", // Custom crystal sprite needs no emoji text overlays
                        "StoneBlock" => state.Integrity switch
                        {
                            3 => "🪨",
                            2 => "⁑",
                            _ => "⁂"
                        },
                        "PortalTile" => "🌀",
                        "ConveyorTile" => "➡",
                        "SwitchTile" => "🔘",
                        "LaserTile" => "⚡",
                        "CrateBlock" => "📦",
                        "TntBlock" => "🧨",
                        _ => ""
                    };

                    tm.color = state.ObstacleType switch
                    {
                        "StarBlock" => new Color(1f, 0.9f, 0f),
                        "KeyBlock" => new Color(1f, 0.95f, 0.2f),
                        "IceBlock" => Color.clear,
                        _ => Color.white
                    };
                }
                else
                {
                    if (tm != null) tm.text = "";
                }
            }
            else
            {
                Transform overlayTextTransform = sr.transform.Find("TextOverlay");
                if (overlayTextTransform != null)
                {
                    TextMesh tm = overlayTextTransform.GetComponent<TextMesh>();
                    if (tm != null) tm.text = "";
                }
                UpdateStarGlow(sr, false);
                int width = _engine.Board.Configuration.Width;
                int height = _engine.Board.Configuration.Height;
                if (pos.X == 0 && pos.Y == 0) sr.sprite = _emptySpriteBL;
                else if (pos.X == width - 1 && pos.Y == 0) sr.sprite = _emptySpriteBR;
                else if (pos.X == 0 && pos.Y == height - 1) sr.sprite = _emptySpriteTL;
                else if (pos.X == width - 1 && pos.Y == height - 1) sr.sprite = _emptySpriteTR;
                else sr.sprite = _emptySprite;

                sr.color = Color.white;
            }
        }

        /// <summary>Shows/hides a lazily-created glow-ring child renderer behind a StarBlock cell.</summary>
        private void UpdateStarGlow(SpriteRenderer cellRenderer, bool shouldShow)
        {
            if (_starGlowSprite == null) return;

            Transform glowTransform = cellRenderer.transform.Find("StarGlow");
            if (!shouldShow)
            {
                if (glowTransform != null) glowTransform.gameObject.SetActive(false);
                return;
            }

            if (glowTransform == null)
            {
                GameObject glowObj = new GameObject("StarGlow", typeof(SpriteRenderer));
                glowObj.transform.SetParent(cellRenderer.transform, false);
                glowObj.transform.localPosition = new Vector3(0f, 0f, 0.1f); // Behind the block sprite
                glowObj.transform.localScale = Vector3.one * 1.3f;
                SpriteRenderer glowSr = glowObj.GetComponent<SpriteRenderer>();
                glowSr.sprite = _starGlowSprite;
                glowSr.sortingOrder = cellRenderer.sortingOrder - 1;
                glowTransform = glowObj.transform;
            }

            glowTransform.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            UpdatePieceVisuals();
            UpdateHintVisuals();
        }

        private void UpdatePieceVisuals()
        {
            if (_engine?.ActivePiece == null || _activePieceRenderers == null || _ghostPieceRenderers == null) return;

            ActivePiece active = _engine.ActivePiece;
            Vector2I[] blocks = active.GetBoardBlocks();
            Color pieceColor = GetColorForPiece(active.Type);

            // Trigger Spawn Pop Animation
            if (_lastActiveType == null || _lastActiveType != active.Type || active.Position.Y > _lastActivePosY + 3)
            {
                _lastActiveType = active.Type;
                _lastActiveRotation = active.Rotation;
                _lastActivePosY = active.Position.Y;
                StartCoroutine(AnimateActiveSpawnScale());
            }

            // Trigger Rotation Spin Animation
            if (_lastActiveRotation != active.Rotation)
            {
                float angle = (active.Rotation > _lastActiveRotation) ? -90f : 90f;
                // Handle wrap around
                if (active.Rotation == RotationState.Spawn && _lastActiveRotation == RotationState.CounterClockwise) angle = -90f;
                else if (active.Rotation == RotationState.CounterClockwise && _lastActiveRotation == RotationState.Spawn) angle = 90f;

                _lastActiveRotation = active.Rotation;
                StopCoroutine("AnimateActiveRotationSpin");
                StartCoroutine(AnimateActiveRotationSpin(angle));
            }
            _lastActivePosY = active.Position.Y;

            // 1. Smoothly position Active piece blocks
            for (int i = 0; i < 4; i++)
            {
                if (i < blocks.Length)
                {
                    Vector2I pos = blocks[i];
                    if (pos.Y < _engine.Board.Configuration.Height) // Draw only visible
                    {
                        Vector3 targetPos = GetWorldPosition(pos);
                        if (!_activePieceRenderers[i].enabled || Vector3.Distance(_activePieceRenderers[i].transform.localPosition, targetPos) > CellSize * 3.0f)
                        {
                            _activePieceRenderers[i].transform.localPosition = targetPos;
                        }
                        else
                        {
                            _activePieceRenderers[i].transform.localPosition = Vector3.Lerp(_activePieceRenderers[i].transform.localPosition, targetPos, Time.deltaTime * 38f);
                        }

                        // Apply spawn scale pop and rotation offsets
                        _activePieceRenderers[i].transform.localScale = new Vector3(CellSize * _spawnScaleFactor, CellSize * _spawnScaleFactor, 1f);
                        _activePieceRenderers[i].transform.localRotation = Quaternion.Euler(0, 0, _rotationOffset);

                        _activePieceRenderers[i].color = pieceColor;
                        _activePieceRenderers[i].enabled = true;
                    }
                    else
                    {
                        _activePieceRenderers[i].enabled = false;
                    }
                }
                else
                {
                    _activePieceRenderers[i].enabled = false;
                }
            }

            // 2. Position Ghost piece blocks with gentle opacity pulse (between 6% and 12% for subtle guiding)
            Vector2I ghostOrigin = _engine.CalculateGhostPosition();
            Vector2I[] ghostBlocks = active.GetBoardBlocksAt(ghostOrigin, active.Rotation);
            float ghostAlpha = Mathf.Lerp(0.06f, 0.12f, (Mathf.Sin(Time.time * 3f) + 1f) * 0.5f);

            for (int i = 0; i < 4; i++)
            {
                if (i < ghostBlocks.Length)
                {
                    Vector2I pos = ghostBlocks[i];
                    if (pos.Y < _engine.Board.Configuration.Height)
                    {
                        _ghostPieceRenderers[i].transform.localPosition = GetWorldPosition(pos);
                        _ghostPieceRenderers[i].transform.localScale = new Vector3(CellSize, CellSize, 1f);
                        _ghostPieceRenderers[i].color = new Color(pieceColor.r, pieceColor.g, pieceColor.b, ghostAlpha);
                        _ghostPieceRenderers[i].enabled = true;
                    }
                    else
                    {
                        _ghostPieceRenderers[i].enabled = false;
                    }
                }
                else
                {
                    _ghostPieceRenderers[i].enabled = false;
                }
            }
        }

        private Vector3 GetWorldPosition(Vector2I pos)
        {
            if (_engine == null) return Vector3.zero;

            var config = _engine.Board.Configuration;
            float startX = -(config.Width * (CellSize + CellSpacing)) * 0.5f + (CellSize * 0.5f);
            float startY = -(config.Height * (CellSize + CellSpacing)) * 0.5f + (CellSize * 0.5f);

            return new Vector3(
                startX + pos.X * (CellSize + CellSpacing),
                startY + pos.Y * (CellSize + CellSpacing),
                0
            );
        }

        /// <summary>
        /// Accessibility: "None"/"Protanopia"/"Deuteranopia"/"Tritanopia", set once from
        /// PlayerSettings.ColorBlindMode rather than threading it through every call site.
        /// </summary>
        public static string ColorBlindMode = "None";

        public static Color GetColorForPiece(TetrominoType type)
        {
            if (ColorBlindMode != "None")
            {
                // A single Okabe-Ito-inspired colorblind-safe palette applied for any mode -
                // distinguishable under protanopia/deuteranopia/tritanopia alike, rather than
                // three separate remaps that would need per-type playtesting to validate.
                return type switch
                {
                    TetrominoType.I => new Color(0.337f, 0.706f, 0.914f), // Sky Blue
                    TetrominoType.O => new Color(0.941f, 0.894f, 0.259f), // Yellow
                    TetrominoType.T => new Color(0.800f, 0.475f, 0.655f), // Reddish Purple
                    TetrominoType.S => new Color(0.000f, 0.620f, 0.451f), // Bluish Green
                    TetrominoType.Z => new Color(0.835f, 0.369f, 0.000f), // Vermillion
                    TetrominoType.J => new Color(0.000f, 0.447f, 0.698f), // Blue
                    TetrominoType.L => new Color(0.902f, 0.624f, 0.000f), // Orange
                    _ => Color.white
                };
            }

            return type switch
            {
                TetrominoType.I => new Color(0.22f, 0.74f, 0.97f), // Sky Blue
                TetrominoType.O => new Color(0.99f, 0.88f, 0.28f), // Sunny Yellow
                TetrominoType.T => new Color(0.91f, 0.47f, 0.98f), // Pink/Magenta
                TetrominoType.S => new Color(0.29f, 0.87f, 0.50f), // Mint Green
                TetrominoType.Z => new Color(0.97f, 0.44f, 0.44f), // Crimson Red
                TetrominoType.J => new Color(0.38f, 0.65f, 0.98f), // Vibrant Blue
                TetrominoType.L => new Color(0.98f, 0.57f, 0.24f), // Peach Orange
                _ => Color.white
            };
        }

        private Color GetColorForTheme(int index)
        {
            Color pieceColor = (index < 0 || index >= 7) ? Color.gray : GetColorForPiece((TetrominoType)index);
            if (_worldTheme == null) return pieceColor;

            // Subtle blend only - piece-type color identity (I=cyan, O=yellow, etc.) stays
            // recognizable, the world's ambient accent just tints it slightly.
            return Color.Lerp(pieceColor, _worldTheme.AmbientParticleColor, 0.15f);
        }

        private IEnumerator AnimateActiveSpawnScale()
        {
            float duration = 0.22f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float pct = elapsed / duration;
                _spawnScaleFactor = Mathf.Lerp(0.3f, 1.0f, UIAnimation.Evaluate(EasingType.EaseOutBack, pct));
                yield return null;
            }
            _spawnScaleFactor = 1f;
        }

        private IEnumerator AnimateActiveRotationSpin(float startAngle)
        {
            float duration = 0.22f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float pct = elapsed / duration;
                _rotationOffset = Mathf.Lerp(startAngle, 0f, UIAnimation.Evaluate(EasingType.EaseOutBack, pct));
                yield return null;
            }
            _rotationOffset = 0f;
        }

        private IEnumerator AnimateCellSquash(int x, int y)
        {
            if (_gridRenderers == null || x < 0 || x >= _gridRenderers.GetLength(0) || y < 0 || y >= _gridRenderers.GetLength(1)) yield break;
            SpriteRenderer cellRenderer = _gridRenderers[x, y];
            if (cellRenderer == null) yield break;

            Transform t = cellRenderer.transform;
            float duration = 0.25f;
            float elapsed = 0f;
            Vector3 originalScale = Vector3.one;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float pct = elapsed / duration;
                
                // Squash down vertically, expand horizontally using a damped sine wave
                float scaleY = 1f - 0.22f * Mathf.Sin(pct * Mathf.PI) * (1f - pct);
                float scaleX = 1f + 0.18f * Mathf.Sin(pct * Mathf.PI) * (1f - pct);
                
                t.localScale = new Vector3(scaleX, scaleY, 1f);
                yield return null;
            }
            t.localScale = originalScale;
        }

        private void OnDestroy()
        {
            if (_engine != null)
            {
                _engine.Board.OnCellChanged -= UpdateCellVisual;
                _engine.OnTickIncremented -= OnTickIncrementedHandler;
            }

            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<PieceLockedEvent>(OnPieceLockedJuice);
                _eventBus.Unsubscribe<LineClearedEvent>(OnLinesClearedJuice);
                _eventBus.Unsubscribe<DestroyObstacleObjectiveEvent>(OnObstacleDestroyedJuice);
                _eventBus.Unsubscribe<VictoryEvent>(OnVictoryJuice);
                _eventBus.Unsubscribe<BossHpChangedEvent>(OnBossHpChangedJuice);
                _eventBus.Unsubscribe<BossDefeatedEvent>(OnBossDefeatedJuice);
                _eventBus.Unsubscribe<CollectiblePickedEvent>(OnCollectiblePickedJuice);
            }
        }

        // Sprint 6 Visual Hint Fields and Methods
        private bool _isHintActive;
        private float _hintFadeTimer;
        private SpriteRenderer[]? _hintPieceRenderers;
        private GameObject? _hintArrowIndicator;
        private Vector2I _hintPosition;
        private RotationState _hintRotation;
        private TetrominoType _hintType;

        public void ShowVisualHint(TetrominoType type, RotationState rotation, int xPos)
        {
            if (_engine == null) return;
            
            _hintType = type;
            _hintRotation = rotation;
            _hintPosition = _engine.CalculateLandingPosition(type, rotation, xPos);
            _isHintActive = true;
            _hintFadeTimer = 2.0f; // 2 seconds fade out!

            if (_hintPieceRenderers == null)
            {
                _hintPieceRenderers = new SpriteRenderer[4];
                for (int i = 0; i < 4; i++)
                {
                    GameObject child = new GameObject($"HintPieceBlock_{i}");
                    child.transform.SetParent(transform, false);
                    _hintPieceRenderers[i] = child.AddComponent<SpriteRenderer>();
                    _hintPieceRenderers[i].sprite = _blockSprite;
                    _hintPieceRenderers[i].sortingOrder = 5;
                }
            }

            if (_hintArrowIndicator == null)
            {
                _hintArrowIndicator = new GameObject("HintArrow", typeof(SpriteRenderer));
                _hintArrowIndicator.transform.SetParent(transform, false);
                var sr = _hintArrowIndicator.GetComponent<SpriteRenderer>();
                
                Texture2D tex = new Texture2D(32, 64, TextureFormat.RGBA32, false);
                for (int x = 0; x < 32; x++)
                {
                    for (int y = 0; y < 64; y++)
                      {
                        bool isShaft = x >= 12 && x <= 20 && y >= 24;
                        bool isArrowHead = y < 24 && x >= (12 - y / 2) && x <= (20 + y / 2);
                        if (isShaft || isArrowHead)
                        {
                            tex.SetPixel(x, y, Color.yellow);
                        }
                        else
                        {
                            tex.SetPixel(x, y, new Color(0, 0, 0, 0));
                        }
                    }
                }
                tex.Apply();
                sr.sprite = Sprite.Create(tex, new Rect(0, 0, 32, 64), new Vector2(0.5f, 0f), 32);
                sr.sortingOrder = 10;
            }

            Vector3 worldPos = GetWorldPosition(_hintPosition);
            ParticlePresetManager.Instance?.PlayPresetEffect(EffectPreset.Gold, worldPos);
        }

        private void UpdateHintVisuals()
        {
            if (!_isHintActive)
            {
                if (_hintPieceRenderers != null)
                {
                    foreach (var r in _hintPieceRenderers) r.enabled = false;
                }
                if (_hintArrowIndicator != null) _hintArrowIndicator.SetActive(false);
                return;
            }

            _hintFadeTimer -= Time.deltaTime;
            if (_hintFadeTimer <= 0f)
            {
                _isHintActive = false;
                return;
            }

            float alpha = Mathf.Clamp01(_hintFadeTimer / 2.0f) * 0.75f;
            Color goldColor = new Color(1.0f, 0.85f, 0.2f, alpha);

            Vector2I[] relativeBlocks = TetrominoData.GetBlocks(_hintType, _hintRotation);
            for (int i = 0; i < 4; i++)
            {
                if (i < relativeBlocks.Length && _hintPieceRenderers != null)
                {
                    Vector2I localPos = relativeBlocks[i];
                    Vector2I globalPos = _hintPosition + localPos;

                    _hintPieceRenderers[i].transform.localPosition = GetWorldPosition(globalPos);
                    _hintPieceRenderers[i].transform.localScale = new Vector3(CellSize * 1.05f, CellSize * 1.05f, 1f);
                    _hintPieceRenderers[i].color = goldColor;
                    _hintPieceRenderers[i].enabled = true;
                }
                else if (_hintPieceRenderers != null)
                {
                    _hintPieceRenderers[i].enabled = false;
                }
            }

            if (_hintArrowIndicator != null)
            {
                Vector3 targetWorld = GetWorldPosition(_hintPosition);
                float bounce = Mathf.Sin(Time.time * 8f) * 0.4f + 1.2f;
                _hintArrowIndicator.transform.localPosition = targetWorld + new Vector3(0, bounce, 0);
                _hintArrowIndicator.GetComponent<SpriteRenderer>().color = new Color(1f, 0.95f, 0.2f, alpha);
                _hintArrowIndicator.SetActive(true);
            }
        }
    }
}
