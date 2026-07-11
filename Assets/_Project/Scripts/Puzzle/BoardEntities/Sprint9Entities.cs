using System;
using System.Collections.Generic;
using Tetriblox.Gameplay.Board;
using Tetriblox.Puzzle.Obstacles;
using Tetriblox.Puzzle.Triggers;
using UnityEngine;

namespace Tetriblox.Puzzle.BoardEntities
{
    /// <summary>
    /// Teleports blocks entering or resting on it to a linked exit portal.
    /// </summary>
    public class PortalTile : BoardEntity
    {
        public override string TypeName => "PortalTile";
        public override bool IsBlocking() => false; // Pieces pass through portal entry/exits

        public override void OnPieceLocked(Gameplay.Board.Board board, Vector2I position, ref CellState cell, Vector2I[] blocks)
        {
            // If a block of the locked piece occupies the portal cell, teleport it
            foreach (var block in blocks)
            {
                if (block == position)
                {
                    Vector2I exitPos = FindExitPortal(board, cell.Group, position);
                    if (exitPos != position && board.IsWithinBounds(exitPos))
                    {
                        CellState exitCell = board.GetCell(exitPos);
                        if (!exitCell.IsOccupied)
                        {
                            // Teleport block attributes to exit, empty entry
                            exitCell.IsOccupied = true;
                            exitCell.VisualThemeIndex = cell.VisualThemeIndex;
                            board.SetCell(exitPos, exitCell);
                            
                            // Visual / Audio trigger
                            board.CellsToKeep.Add(exitPos); // Protect from line clears this turn
                        }
                    }
                    break;
                }
            }
        }

        private Vector2I FindExitPortal(Gameplay.Board.Board board, string groupName, Vector2I entryPos)
        {
            int w = board.Configuration.Width;
            int h = board.Configuration.Height;
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    Vector2I pos = new Vector2I(x, y);
                    if (pos == entryPos) continue;
                    CellState targetCell = board.GetCell(pos);
                    // Match same group, but look for the linked portal cell
                    if (targetCell.IsOccupied && targetCell.ObstacleType == "PortalTile" && targetCell.Group == groupName)
                    {
                        return pos; // Found paired exit portal!
                    }
                }
            }
            return entryPos;
        }
    }

    /// <summary>
    /// Slides resting blocks horizontally or vertically based on configured direction.
    /// </summary>
    public class ConveyorTile : BoardEntity
    {
        public override string TypeName => "ConveyorTile";
        public override bool IsBlocking() => false;

        public override void OnTurnFinished(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            // Only activate at interval frequency
            if (cell.Interval > 1 && (Time.frameCount % cell.Interval != 0)) return;

            // Check if there is a block resting directly on top of the conveyor
            Vector2I blockPos = position + Vector2I.up;
            if (!board.IsWithinBounds(blockPos)) return;

            CellState blockCell = board.GetCell(blockPos);
            // Slide normal blocks (ignore obstacles/blockers)
            if (blockCell.IsOccupied && string.IsNullOrEmpty(blockCell.ObstacleType))
            {
                Vector2I dir = cell.Direction.ToLower() switch
                {
                    "left" => new Vector2I(-1, 0),
                    "right" => new Vector2I(1, 0),
                    "down" => new Vector2I(0, -1),
                    "up" => new Vector2I(0, 1),
                    _ => Vector2I.zero
                };

                if (dir != Vector2I.zero)
                {
                    Vector2I targetPos = blockPos + dir;
                    if (board.IsWithinBounds(targetPos) && !board.GetCell(targetPos).IsOccupied)
                    {
                        board.SetCell(targetPos, blockCell);
                        board.SetCell(blockPos, CellState.Empty);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Switch pressure plate: toggles triggers when block sits on it.
    /// </summary>
    public class SwitchTile : BoardEntity
    {
        public override string TypeName => "SwitchTile";
        public override bool IsBlocking() => false;

        public override void OnTurnFinished(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            // If cell contains a normal block resting on it (occupied, but switch is not blocked)
            bool blockSittingOnSwitch = board.GetCell(position).IsOccupied && board.GetCell(position).VisualThemeIndex < 10;
            
            var bootstrapper = UnityEngine.Object.FindFirstObjectByType<Bootstrapper>();
            var triggerSystem = bootstrapper?.Container.Resolve<TriggerSystem>();
            if (triggerSystem != null)
            {
                triggerSystem.UpdateSwitchState(position, blockSittingOnSwitch);
            }
        }
    }

    /// <summary>
    /// Fires high energy laser beams in configured direction, vaporizing blocks.
    /// </summary>
    public class LaserTile : BoardEntity
    {
        public override string TypeName => "LaserTile";

        public override void OnTurnFinished(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            // Skip check if the laser mode is triggered-only
            if (cell.Mode.Equals("Triggered", StringComparison.OrdinalIgnoreCase)) return;

            // Pulse laser fires every N intervals
            if (cell.Mode.Equals("Pulse", StringComparison.OrdinalIgnoreCase) && cell.Interval > 0)
            {
                // Simple turn interval check
                var bootstrapper = UnityEngine.Object.FindFirstObjectByType<Bootstrapper>();
                var stateMachine = bootstrapper?.Container.Resolve<IGameStateMachine>();
                // Fire every N turns
                int turns = stateMachine != null ? 1 : 0; // fallback placeholder
                if (turns % cell.Interval != 0) return;
            }

            FireLaser(board, position, cell.Direction, cell.Speed); // Speed doubles as range limit here
        }

        public void FireLaser(Gameplay.Board.Board board, Vector2I emitterPos, string direction, int range)
        {
            Vector2I dir = direction.ToLower() switch
            {
                "left" => new Vector2I(-1, 0),
                "right" => new Vector2I(1, 0),
                "down" => new Vector2I(0, -1),
                "up" => new Vector2I(0, 1),
                _ => Vector2I.down // default downward laser
            };

            Vector2I current = emitterPos + dir;
            int steps = 0;
            int maxSteps = range > 0 ? range : 20;

            while (board.IsWithinBounds(current) && steps < maxSteps)
            {
                steps++;
                CellState target = board.GetCell(current);
                if (target.IsOccupied)
                {
                    if (target.ObstacleType == "SteelBlock")
                    {
                        // Steel block blocks the laser!
                        break;
                    }
                    
                    // Vaporize block
                    board.SetCell(current, CellState.Empty);
                }
                current += dir;
            }
        }
    }

    /// <summary>
    /// Slides downward under the influence of gravity if unsupported.
    /// </summary>
    public class CrateBlock : BoardEntity
    {
        public override string TypeName => "CrateBlock";

        public override void OnTurnFinished(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            Vector2I below = position + Vector2I.down;
            if (board.IsWithinBounds(below) && !board.GetCell(below).IsOccupied)
            {
                // Crate falls down!
                board.SetCell(below, cell);
                board.SetCell(position, CellState.Empty);
            }
        }
    }

    /// <summary>
    /// Explodes in a large radius, detonating adjacent TNT barrels.
    /// </summary>
    public class TntBlock : BoardEntity
    {
        public override string TypeName => "TntBlock";

        public override void OnCleared(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            // Empty TNT first to avoid infinite loop recursion
            cell = CellState.Empty;
            board.SetCell(position, CellState.Empty);

            // Explosive radius (3x3 default, or larger based on integrity HP)
            int radius = cell.Integrity > 1 ? cell.Integrity : 1;

            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (dx == 0 && dy == 0) continue;

                    Vector2I targetPos = position + new Vector2I(dx, dy);
                    if (board.IsWithinBounds(targetPos))
                    {
                        CellState targetCell = board.GetCell(targetPos);
                        if (targetCell.IsOccupied)
                        {
                            if (targetCell.ObstacleType == "SteelBlock") continue; // Steel blocks survive explosions

                            if (targetCell.ObstacleType == "TntBlock")
                            {
                                // Chain reaction explosion!
                                ObstacleRegistry.Get("TntBlock")?.OnCleared(board, targetPos, ref targetCell);
                            }
                            else if (!string.IsNullOrEmpty(targetCell.ObstacleType))
                            {
                                ObstacleRegistry.Get(targetCell.ObstacleType)?.OnCleared(board, targetPos, ref targetCell);
                            }
                            else
                            {
                                targetCell = CellState.Empty;
                            }
                            board.SetCell(targetPos, targetCell);
                        }
                    }
                }
            }
        }
    }
}
