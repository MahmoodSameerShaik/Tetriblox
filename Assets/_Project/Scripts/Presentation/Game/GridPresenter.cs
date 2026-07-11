using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;
using Tetriblox.Gameplay.Pieces;
using Tetriblox.Infrastructure.DI;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Services;
using Tetriblox.Presentation.Animations;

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

        // Assets (procedurally generated if null)
        private Sprite? _blockSprite;
        private Sprite? _iceBlockSprite;
        private Sprite? _emptySprite;
        private Sprite? _emptySpriteBL;
        private Sprite? _emptySpriteBR;
        private Sprite? _emptySpriteTL;
        private Sprite? _emptySpriteTR;

        // Animation Helpers
        private float _spawnScaleFactor = 1f;
        private float _rotationOffset = 0f;
        private TetrominoType? _lastActiveType;
        private int _lastActivePosY;
        private RotationState _lastActiveRotation;

        private void Start()
        {
            // Resolve gameplay engine from container
            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            if (bootstrapper != null)
            {
                _engine = bootstrapper.Container.Resolve<GameEngine>();
                _eventBus = bootstrapper.Container.Resolve<IEventBus>();
                _audioService = bootstrapper.Container.Resolve<IAudioService>();

                InitializeGrid();
                
                // Bind cell changes to redraw updates
                _engine.Board.OnCellChanged += UpdateCellVisual;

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

        private void SpawnFloatingPopup(string text, Vector3 startPos, Color color)
        {
            GameObject popupObj = new GameObject("FloatingPopup");
            popupObj.transform.position = startPos;
            
            Canvas canvas = popupObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 500;
            
            RectTransform rt = popupObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(4f, 1.5f);
            rt.localScale = Vector3.one * 0.6f;

            Text txt = popupObj.AddComponent<Text>();
            txt.text = text;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 42;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;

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

            if (popupObj != null) Destroy(popupObj);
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
            int size = 64; // Higher resolution for smoother round corners
            Texture2D blockTex = new Texture2D(size, size);
            float r = 12f; // corner radius in pixels
            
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

            if (state.IsOccupied)
            {
                if (state.ObstacleType == "IceBlock")
                {
                    sr.sprite = _iceBlockSprite != null ? _iceBlockSprite : _blockSprite;
                }
                else
                {
                    sr.sprite = _blockSprite;
                }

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
                TextMesh tm = null;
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

        public static Color GetColorForPiece(TetrominoType type)
        {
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
            if (index < 0 || index >= 7) return Color.gray;
            return GetColorForPiece((TetrominoType)index);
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
