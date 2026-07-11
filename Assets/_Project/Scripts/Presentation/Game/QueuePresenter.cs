using System.Collections.Generic;
using UnityEngine;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Pieces;
using Tetriblox.Infrastructure.DI;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Displays the next 3 pieces in the piece queue in a vertical HUD preview.
    /// </summary>
    public class QueuePresenter : MonoBehaviour
    {
        private GameEngine? _engine;
        private SpriteRenderer[]? _blockRenderers; // 3 pieces * 4 blocks = 12 renderers
        private Sprite? _blockSprite;
        private readonly List<TetrominoType> _lastPreviewed = new();

        [Header("Preview Settings")]
        public float CellSize = 0.6f;
        public float CellSpacing = 0.03f;
        public float PieceSpacingY = 3.0f; // vertical distance between previews

        private void Start()
        {
            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            if (bootstrapper != null)
            {
                _engine = bootstrapper.Container.Resolve<GameEngine>();
                InitializePreview();
            }
        }

        private void InitializePreview()
        {
            GenerateProceduralSprite();

            _blockRenderers = new SpriteRenderer[8];
            for (int i = 0; i < 8; i++)
            {
                GameObject blockObj = new GameObject($"QueueBlock_{i}");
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

        private void Update()
        {
            if (_engine?.PieceProvider == null || _blockRenderers == null) return;

            // Peek at the upcoming 2 pieces
            IReadOnlyList<TetrominoType> queue = _engine.PieceProvider.PeekQueue(2);
            if (queue.Count < 2) return;

            // Check if queue matches the last previewed sequence
            bool changed = _lastPreviewed.Count != queue.Count;
            if (!changed)
            {
                for (int i = 0; i < queue.Count; i++)
                {
                    if (_lastPreviewed[i] != queue[i])
                    {
                        changed = true;
                        break;
                    }
                }
            }

            if (!changed) return; // Only redraw if sequence changed

            _lastPreviewed.Clear();
            _lastPreviewed.AddRange(queue);

            // Draw the 2 pieces vertically
            for (int pIndex = 0; pIndex < 2; pIndex++)
            {
                TetrominoType type = queue[pIndex];
                Vector2I[] relativeBlocks = TetrominoData.GetBlocks(type, RotationState.Spawn);
                Color pieceColor = GridPresenter.GetColorForPiece(type);

                // Compute center of bounding box to align nicely
                float sumX = 0, sumY = 0;
                foreach (var b in relativeBlocks)
                {
                    sumX += b.X;
                    sumY += b.Y;
                }
                float centerX = sumX / relativeBlocks.Length;
                float centerY = sumY / relativeBlocks.Length;

                float pieceOffsetY = -pIndex * PieceSpacingY;

                for (int bIndex = 0; bIndex < 4; bIndex++)
                {
                    int rendererIdx = pIndex * 4 + bIndex;
                    if (bIndex < relativeBlocks.Length)
                    {
                        Vector2I b = relativeBlocks[bIndex];
                        float xPos = (b.X - centerX) * (CellSize + CellSpacing);
                        float yPos = pieceOffsetY + (b.Y - centerY) * (CellSize + CellSpacing);

                        _blockRenderers[rendererIdx].transform.localPosition = new Vector3(xPos, yPos, 0);
                        _blockRenderers[rendererIdx].transform.localScale = new Vector3(CellSize, CellSize, 1f);
                        _blockRenderers[rendererIdx].color = pieceColor;
                        _blockRenderers[rendererIdx].enabled = true;
                    }
                    else
                    {
                        _blockRenderers[rendererIdx].enabled = false;
                    }
                }
            }
        }
    }
}
