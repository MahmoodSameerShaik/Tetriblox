using System.Collections.Generic;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;

namespace Tetriblox.Puzzle.Obstacles
{
    /// <summary>
    /// Indestructible metal block. Ignores normal line clears.
    /// </summary>
    public class SteelBlock : Obstacle
    {
        public override string TypeName => "SteelBlock";

        public override void OnCleared(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            // Indestructible under normal line clears. Stays in place.
        }
    }

    /// <summary>
    /// Ice layer block that cracks and melts. Decrements integrity when adjacent rows are cleared.
    /// </summary>
    public class IceBlock : Obstacle
    {
        public override string TypeName => "IceBlock";

        public override void OnLineClearedAdjacent(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            cell.Integrity--;
            if (cell.Integrity <= 0)
            {
                cell = CellState.Empty;
            }
        }
    }

    /// <summary>
    /// Padlocked block that unlocks when adjacent lines are cleared.
    /// </summary>
    public class LockedBlock : Obstacle
    {
        public override string TypeName => "LockedBlock";

        public override void OnLineClearedAdjacent(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            // Crack the lock
            cell.Integrity--;
            if (cell.Integrity <= 0)
            {
                // Becomes a normal block after unlocking, or vanishes
                cell = CellState.Empty;
            }
        }
    }

    /// <summary>
    /// Collectible puzzle block that must be cleared to fulfill objectives.
    /// </summary>
    public class StarBlock : Obstacle
    {
        public override string TypeName => "StarBlock";

        public override void OnCleared(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            base.OnCleared(board, position, ref cell);
            // Objective trackers will detect this event in ObjectiveManager
        }
    }

    /// <summary>
    /// Detonates in a 3x3 radius when cleared.
    /// </summary>
    public class BombBlock : Obstacle
    {
        public override string TypeName => "BombBlock";

        public override void OnCleared(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            // Detonate: empty this cell first to prevent infinite recursion loop
            cell = CellState.Empty;
            board.SetCell(position, CellState.Empty);

            // Clear surrounding 3x3 cells
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;

                    Vector2I targetPos = position + new Vector2I(dx, dy);
                    if (board.IsWithinBounds(targetPos))
                    {
                        CellState targetCell = board.GetCell(targetPos);
                        if (targetCell.IsOccupied)
                        {
                            // If it's an obstacle, trigger its own OnCleared
                            if (!string.IsNullOrEmpty(targetCell.ObstacleType))
                            {
                                Obstacle? obs = ObstacleRegistry.Get(targetCell.ObstacleType);
                                if (obs != null)
                                {
                                    obs.OnCleared(board, targetPos, ref targetCell);
                                }
                                else
                                {
                                    targetCell = CellState.Empty;
                                }
                            }
                            else
                            {
                                // Normal block is vaporized
                                targetCell = CellState.Empty;
                            }
                            board.SetCell(targetPos, targetCell);
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Dynamic registry maintaining references to obstacle behavior archetypes.
    /// </summary>
    public static class ObstacleRegistry
    {
        private static readonly Dictionary<string, Obstacle> Registry = new()
        {
            ["SteelBlock"] = new SteelBlock(),
            ["IceBlock"] = new IceBlock(),
            ["LockedBlock"] = new LockedBlock(),
            ["StarBlock"] = new StarBlock(),
            ["BombBlock"] = new BombBlock()
        };

        /// <summary>
        /// Retrieves the behavior class instance associated with the type name.
        /// </summary>
        public static Obstacle? Get(string typeName)
        {
            if (Registry.TryGetValue(typeName, out var obs)) return obs;
            return null;
        }
    }
}
