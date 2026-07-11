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

        public override void OnCleared(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            // Shatter the ice layer, keeping the underlying block occupied!
            cell.ObstacleType = null;
            cell.Integrity = 0;
            
            // Assign a visual color theme index (1 to 7) to reveal a colored block
            cell.VisualThemeIndex = (position.X + position.Y) % 7 + 1;
            
            // Instruct the board to keep this cell occupied during current line clears
            board.CellsToKeep.Add(position);
        }

        public override void OnLineClearedAdjacent(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            cell.Integrity--;
            if (cell.Integrity <= 0)
            {
                // Melt the ice layer, revealing the underlying block
                cell.ObstacleType = null;
                cell.VisualThemeIndex = (position.X + position.Y) % 7 + 1;
            }
        }
    }

    /// <summary>
    /// Padlocked block. Indestructible until unlocked by clearing a KeyBlock.
    /// </summary>
    public class LockedBlock : Obstacle
    {
        public override string TypeName => "LockedBlock";
        
        public override void OnCleared(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            // Indestructible under normal clears until unlocked
        }
    }

    /// <summary>
    /// Key block that unlocks all LockedBlocks on the board when cleared.
    /// </summary>
    public class KeyBlock : Obstacle
    {
        public override string TypeName => "KeyBlock";

        public override void OnCleared(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            base.OnCleared(board, position, ref cell);
            cell = CellState.Empty;
            board.SetCell(position, CellState.Empty);

            int w = board.Configuration.Width;
            int h = board.Configuration.Height;
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    Vector2I targetPos = new Vector2I(x, y);
                    CellState targetCell = board.GetCell(targetPos);
                    if (targetCell.IsOccupied && targetCell.ObstacleType == "LockedBlock")
                    {
                        // Unlock: convert to normal block by removing obstacle type
                        targetCell.ObstacleType = null;
                        board.SetCell(targetPos, targetCell);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Wood block that breaks on a single adjacent clear.
    /// </summary>
    public class WoodBlock : Obstacle
    {
        public override string TypeName => "WoodBlock";

        public override void OnLineClearedAdjacent(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            cell = CellState.Empty;
        }
    }

    /// <summary>
    /// Stone block with 3 HP. Integrity drops on adjacent clears, crumble at 0.
    /// </summary>
    public class StoneBlock : Obstacle
    {
        public override string TypeName => "StoneBlock";

        public override void OnCleared(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            // Direct clears do not destroy stone block; must hit adjacent lines
        }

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
    /// Dynamic registry maintaining references to board entity behavior archetypes.
    /// </summary>
    public static class ObstacleRegistry
    {
        private static readonly Dictionary<string, BoardEntity> Registry = new()
        {
            ["SteelBlock"] = new SteelBlock(),
            ["IceBlock"] = new IceBlock(),
            ["LockedBlock"] = new LockedBlock(),
            ["StarBlock"] = new StarBlock(),
            ["BombBlock"] = new BombBlock(),
            ["WoodBlock"] = new WoodBlock(),
            ["StoneBlock"] = new StoneBlock(),
            ["KeyBlock"] = new KeyBlock(),

            // Sprint 9 Advanced Entities
            ["PortalTile"] = new Tetriblox.Puzzle.BoardEntities.PortalTile(),
            ["ConveyorTile"] = new Tetriblox.Puzzle.BoardEntities.ConveyorTile(),
            ["SwitchTile"] = new Tetriblox.Puzzle.BoardEntities.SwitchTile(),
            ["LaserTile"] = new Tetriblox.Puzzle.BoardEntities.LaserTile(),
            ["CrateBlock"] = new Tetriblox.Puzzle.BoardEntities.CrateBlock(),
            ["TntBlock"] = new Tetriblox.Puzzle.BoardEntities.TntBlock()
        };

        /// <summary>
        /// Retrieves the behavior class instance associated with the type name.
        /// </summary>
        public static BoardEntity? Get(string typeName)
        {
            if (Registry.TryGetValue(typeName, out var obs)) return obs;
            return null;
        }
    }
}
