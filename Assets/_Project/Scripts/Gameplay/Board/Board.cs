using System;
using System.Collections.Generic;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Gameplay.Board
{
    /// <summary>
    /// Represents the resizable 2D gameplay board matrix.
    /// Handles block locks, boundary collision checks, and line-clearing operations.
    /// </summary>
    public class Board
    {
        private readonly ITetribloxLogger _logger;
        private CellState[,] _grid;

        /// <summary>
        /// Gets the configuration detailing active board boundaries.
        /// </summary>
        public BoardConfiguration Configuration { get; private set; }

        /// <summary>
        /// Fires when grid cells change values.
        /// </summary>
        public event Action<Vector2I, CellState>? OnCellChanged;

        /// <summary>
        /// Specific cell coordinates to retain during the current line clearing phase (e.g., ice-shattered blocks).
        /// </summary>
        public HashSet<Vector2I> CellsToKeep { get; } = new();

        /// <summary>
        /// Switch activation state changes reported by stateless board entities (e.g. SwitchTile) during
        /// a turn dispatch. Drained and published as events by the owning manager, which holds the event bus
        /// that board entities themselves don't have access to.
        /// </summary>
        public List<(Vector2I Position, bool Active)> PendingSwitchStates { get; } = new();

        /// <summary>
        /// Collectible pickups reported by CollectibleTile during a turn dispatch. Same
        /// drain-and-publish pattern as PendingSwitchStates.
        /// </summary>
        public List<string> PendingCollectiblePickups { get; } = new();

        /// <summary>
        /// Initializes a new instance of the <see cref="Board"/> class.
        /// </summary>
        /// <param name="config">The grid dimension configuration.</param>
        /// <param name="logger">Logger dependency.</param>
        public Board(BoardConfiguration config, ITetribloxLogger logger)
        {
            _logger = logger;
            Resize(config);
        }

        /// <summary>
        /// Resizes the board grid dimensions and clears all cells.
        /// </summary>
        public void Resize(BoardConfiguration config)
        {
            Configuration = config;
            _grid = new CellState[config.Width, config.TotalHeight];
            ClearAll();
        }

        /// <summary>
        /// Clears all cells on the board.
        /// </summary>
        public void ClearAll()
        {
            for (int x = 0; x < Configuration.Width; x++)
            {
                for (int y = 0; y < Configuration.TotalHeight; y++)
                {
                    _grid[x, y] = CellState.Empty;
                    OnCellChanged?.Invoke(new Vector2I(x, y), CellState.Empty);
                }
            }
        }

        /// <summary>
        /// Checks if the given position is within visible and hidden board boundaries.
        /// </summary>
        public bool IsWithinBounds(Vector2I pos)
        {
            return pos.X >= 0 && pos.X < Configuration.Width &&
                   pos.Y >= 0 && pos.Y < Configuration.TotalHeight;
        }

        /// <summary>
        /// Verifies whether a coordinate is within bounds and unoccupied.
        /// </summary>
        public bool IsCellEmpty(Vector2I pos)
        {
            if (!IsWithinBounds(pos)) return false;
            return !_grid[pos.X, pos.Y].IsOccupied;
        }

        /// <summary>
        /// True if every cell in the visible play area (Width x Height, excluding hidden spawn
        /// rows) is unoccupied - used to detect a "Perfect Clear".
        /// </summary>
        public bool IsFullyEmpty()
        {
            for (int x = 0; x < Configuration.Width; x++)
            {
                for (int y = 0; y < Configuration.Height; y++)
                {
                    if (_grid[x, y].IsOccupied) return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Gets the state of the cell at the specified coordinate.
        /// </summary>
        public CellState GetCell(Vector2I pos)
        {
            if (!IsWithinBounds(pos)) return CellState.Empty;
            return _grid[pos.X, pos.Y];
        }

        /// <summary>
        /// Overwrites a cell on the board.
        /// </summary>
        public void SetCell(Vector2I pos, CellState state)
        {
            if (!IsWithinBounds(pos)) return;
            _grid[pos.X, pos.Y] = state;
            OnCellChanged?.Invoke(pos, state);
        }

        /// <summary>
        /// Validates if a set of piece block coordinates placed at a position offset collides with borders or locked cells.
        /// </summary>
        public bool CheckCollision(Vector2I[] relativeBlocks, Vector2I offset)
        {
            foreach (var block in relativeBlocks)
            {
                Vector2I checkPos = block + offset;
                if (!IsWithinBounds(checkPos))
                {
                    return true; // Wall/Floor collision
                }
                if (_grid[checkPos.X, checkPos.Y].IsOccupied)
                {
                    return true; // Locked block collision
                }
            }
            return false;
        }

        /// <summary>
        /// Scans all visible rows and returns a list of rows that are fully occupied (excluding indestructible stubs).
        /// </summary>
        public List<int> GetFullRows()
        {
            List<int> fullRows = new();
            for (int y = 0; y < Configuration.Height; y++)
            {
                if (IsRowFull(y))
                {
                    fullRows.Add(y);
                }
            }
            return fullRows;
        }

        /// <summary>
        /// Shifts remaining rows down, skipping the cleared indices, and filling the top with empty rows.
        /// </summary>
        public void ClearLines(List<int> clearedRows)
        {
            if (clearedRows == null || clearedRows.Count == 0) return;

            _logger.Log(LogSeverity.Info, $"Clearing {clearedRows.Count} line(s) from board.", "BOARD");

            // Filter out rows that have kept cells so they don't cause shifts
            List<int> rowsToShift = new();
            foreach (int y in clearedRows)
            {
                bool hasKeptCells = false;
                for (int x = 0; x < Configuration.Width; x++)
                {
                    if (CellsToKeep.Contains(new Vector2I(x, y)))
                    {
                        hasKeptCells = true;
                        break;
                    }
                }

                if (hasKeptCells)
                {
                    // Clear other cells in this row but do NOT shift rows above it
                    for (int x = 0; x < Configuration.Width; x++)
                    {
                        Vector2I pos = new Vector2I(x, y);
                        if (!CellsToKeep.Contains(pos))
                        {
                            _grid[x, y] = CellState.Empty;
                            OnCellChanged?.Invoke(pos, CellState.Empty);
                        }
                    }
                }
                else
                {
                    rowsToShift.Add(y);
                }
            }

            // Perform shifts row by row from bottom to top for shifting rows
            if (rowsToShift.Count > 0)
            {
                int shifts = 0;
                for (int y = 0; y < Configuration.TotalHeight; y++)
                {
                    while (rowsToShift.Contains(y + shifts) && (y + shifts) < Configuration.TotalHeight)
                    {
                        shifts++;
                    }

                    if (shifts > 0 && y + shifts < Configuration.TotalHeight)
                    {
                        CopyRow(y + shifts, y);
                    }
                }

                // Fill top rows with empty cells
                for (int y = Configuration.TotalHeight - shifts; y < Configuration.TotalHeight; y++)
                {
                    FillRowEmpty(y);
                }
            }

            CellsToKeep.Clear();
        }

        private bool IsRowFull(int y)
        {
            for (int x = 0; x < Configuration.Width; x++)
            {
                if (!_grid[x, y].IsOccupied)
                {
                    return false;
                }
                
                // If a cell is occupied by a SteelBlock, does it prevent clearing? 
                // Let's say if all are occupied, but contains SteelBlock, standard design dictates 
                // that steel blocks cannot be cleared by line clears. So the row is full, but the steel blocks remain.
                // Wait! To make steel blocks indestructible and prevent line clears, we can say if there is a SteelBlock,
                // the row cannot be cleared (returns false). Let's implement this: SteelBlocks make the row un-clearable via lines.
                // This is a brilliant puzzle design!
                if (_grid[x, y].ObstacleType == "SteelBlock")
                {
                    return false;
                }
            }
            return true;
        }

        private void CopyRow(int sourceY, int destY)
        {
            for (int x = 0; x < Configuration.Width; x++)
            {
                CellState state = _grid[x, sourceY];
                _grid[x, destY] = state;
                OnCellChanged?.Invoke(new Vector2I(x, destY), state);
            }
        }

        private void FillRowEmpty(int y)
        {
            for (int x = 0; x < Configuration.Width; x++)
            {
                _grid[x, y] = CellState.Empty;
                OnCellChanged?.Invoke(new Vector2I(x, y), CellState.Empty);
            }
        }
    }
}
