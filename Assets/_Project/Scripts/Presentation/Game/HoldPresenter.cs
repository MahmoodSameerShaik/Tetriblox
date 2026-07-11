using UnityEngine;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Pieces;
using Tetriblox.Infrastructure.DI;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Displays the currently held tetromino in the hold HUD preview.
    /// </summary>
    public class HoldPresenter : MonoBehaviour
    {
        private GameEngine? _engine;
        private SpriteRenderer[]? _blockRenderers;
        private Sprite? _blockSprite;

        [Header("Preview Settings")]
        public float CellSize = 0.6f;
        public float CellSpacing = 0.03f;

        private void Start()
        {
            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            if (bootstrapper != null)
            {
                _engine = bootstrapper.Container.Resolve<GameEngine>();
                InitializePreview();
                _engine.HoldManager.OnHoldChanged += UpdateHoldVisual;
            }
        }

        private void InitializePreview()
        {
            GenerateProceduralSprite();

            _blockRenderers = new SpriteRenderer[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject blockObj = new GameObject($"HoldBlock_{i}");
                blockObj.transform.SetParent(transform);
                SpriteRenderer sr = blockObj.AddComponent<SpriteRenderer>();
                sr.sprite = _blockSprite;
                sr.sortingOrder = 10;
                sr.enabled = false;
                _blockRenderers[i] = sr;
            }
        }

        private void GenerateProceduralSprite()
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

            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    bool isOutside = false;
                    
                    // Top-Left corner
                    if (x < r && y > size - 1 - r) {
                        float dx = x - r;
                        float dy = y - (size - 1 - r);
                        if (dx * dx + dy * dy > r * r) isOutside = true;
                    }
                    // Top-Right corner
                    else if (x > size - 1 - r && y > size - 1 - r) {
                        float dx = x - (size - 1 - r);
                        float dy = y - (size - 1 - r);
                        if (dx * dx + dy * dy > r * r) isOutside = true;
                    }
                    // Bottom-Left corner
                    else if (x < r && y < r) {
                        float dx = x - r;
                        float dy = y - r;
                        if (dx * dx + dy * dy > r * r) isOutside = true;
                    }
                    // Bottom-Right corner
                    else if (x > size - 1 - r && y < r) {
                        float dx = x - (size - 1 - r);
                        float dy = y - r;
                        if (dx * dx + dy * dy > r * r) isOutside = true;
                    }

                    if (!isOutside)
                    {
                        Color c = Color.white;
                        
                        // Add elegant 3D bevel / gloss effect
                        if (y > size - 6)
                        {
                            c = Color.Lerp(c, Color.white, 0.4f); // Top highlight
                        }
                        else if (x < 5)
                        {
                            c = Color.Lerp(c, Color.white, 0.2f); // Left highlight
                        }
                        else if (y < 6)
                        {
                            c = Color.Lerp(c, Color.black, 0.3f); // Bottom shadow
                        }
                        else if (x > size - 6)
                        {
                            c = Color.Lerp(c, Color.black, 0.2f); // Right shadow
                        }
                        else
                        {
                            float distFromCenter = Vector2.Distance(new Vector2(x, y), new Vector2(size/2f, size/2f)) / (size/2f);
                            c = Color.Lerp(c, new Color(0.9f, 0.9f, 0.9f, 1f), distFromCenter * 0.15f);
                        }

                        blockTex.SetPixel(x, y, c);
                    }
                }
            }
            blockTex.Apply();
            _blockSprite = Sprite.Create(blockTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private void UpdateHoldVisual(TetrominoType? held)
        {
            if (_blockRenderers == null) return;

            if (!held.HasValue)
            {
                // Deactivate hold block presenters if empty
                foreach (var sr in _blockRenderers)
                {
                    sr.enabled = false;
                }
                return;
            }

            TetrominoType type = held.Value;
            Vector2I[] relativeBlocks = TetrominoData.GetBlocks(type, RotationState.Spawn);
            Color pieceColor = GridPresenter.GetColorForPiece(type);

            float sumX = 0, sumY = 0;
            foreach (var b in relativeBlocks)
            {
                sumX += b.X;
                sumY += b.Y;
            }
            float centerX = sumX / relativeBlocks.Length;
            float centerY = sumY / relativeBlocks.Length;

            for (int i = 0; i < 4; i++)
            {
                if (i < relativeBlocks.Length)
                {
                    Vector2I b = relativeBlocks[i];
                    float xPos = (b.X - centerX) * (CellSize + CellSpacing);
                    float yPos = (b.Y - centerY) * (CellSize + CellSpacing);

                    _blockRenderers[i].transform.localPosition = new Vector3(xPos, yPos, 0);
                    _blockRenderers[i].transform.localScale = new Vector3(CellSize, CellSize, 1f);
                    _blockRenderers[i].color = pieceColor;
                    _blockRenderers[i].enabled = true;
                }
                else
                {
                    _blockRenderers[i].enabled = false;
                }
            }
        }

        private void OnDestroy()
        {
            if (_engine != null)
            {
                _engine.HoldManager.OnHoldChanged -= UpdateHoldVisual;
            }
        }
    }
}
