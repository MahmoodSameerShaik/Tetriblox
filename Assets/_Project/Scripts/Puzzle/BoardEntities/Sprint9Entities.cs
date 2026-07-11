using System;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;
using Tetriblox.Puzzle.Obstacles;

namespace Tetriblox.Puzzle.BoardEntities
{
    /// <summary>
    /// Event fired when a SwitchTile's activation state changes (a plain block is resting on it, or leaves).
    /// </summary>
    public class SwitchActivatedEvent : Infrastructure.Events.IEvent
    {
        public Vector2I Position { get; }
        public bool IsActive { get; }
        public SwitchActivatedEvent(Vector2I position, bool isActive)
        {
            Position = position;
            IsActive = isActive;
        }
    }

    /// <summary>
    /// Teleports a plain block resting on top of it to the cell above the linked exit portal
    /// (matched by <see cref="CellState.Group"/>). Solid like any other obstacle - pieces stack
    /// on top of it rather than passing through, since the board grid is single-layer and cannot
    /// represent an obstacle and a resting piece block occupying the same cell simultaneously.
    /// </summary>
    public class PortalTile : BoardEntity
    {
        public override string TypeName => "PortalTile";

        public override void OnTurnFinished(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            Vector2I restingPos = position + Vector2I.Up;
            if (!board.IsWithinBounds(restingPos)) return;

            CellState restingCell = board.GetCell(restingPos);
            if (!restingCell.IsOccupied || !string.IsNullOrEmpty(restingCell.ObstacleType)) return;

            Vector2I exitPortalPos = FindExitPortal(board, cell.Group, position);
            if (exitPortalPos == position) return; // No linked exit found

            Vector2I exitRestingPos = exitPortalPos + Vector2I.Up;
            if (!board.IsWithinBounds(exitRestingPos) || board.GetCell(exitRestingPos).IsOccupied) return;

            board.SetCell(exitRestingPos, restingCell);
            board.SetCell(restingPos, CellState.Empty);
            board.CellsToKeep.Add(exitRestingPos); // Protect from line clears this turn
        }

        private Vector2I FindExitPortal(Gameplay.Board.Board board, string? groupName, Vector2I entryPos)
        {
            if (string.IsNullOrEmpty(groupName)) return entryPos;

            int w = board.Configuration.Width;
            int h = board.Configuration.TotalHeight;
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    Vector2I pos = new Vector2I(x, y);
                    if (pos == entryPos) continue;
                    CellState targetCell = board.GetCell(pos);
                    if (targetCell.IsOccupied && targetCell.ObstacleType == "PortalTile" && targetCell.Group == groupName)
                    {
                        return pos;
                    }
                }
            }
            return entryPos;
        }
    }

    /// <summary>
    /// Slides a plain block resting on top of it one step per activation in the configured direction.
    /// </summary>
    public class ConveyorTile : BoardEntity
    {
        public override string TypeName => "ConveyorTile";

        public override void OnTurnFinished(Gameplay.Board.Board board, Vector2I position, ref CellState cell, int turnCount)
        {
            if (cell.Interval > 1 && turnCount % cell.Interval != 0) return;

            Vector2I restingPos = position + Vector2I.Up;
            if (!board.IsWithinBounds(restingPos)) return;

            CellState restingCell = board.GetCell(restingPos);
            if (!restingCell.IsOccupied || !string.IsNullOrEmpty(restingCell.ObstacleType)) return;

            Vector2I dir = DirectionToVector(cell.Direction);
            if (dir == Vector2I.Zero) return;

            Vector2I targetPos = restingPos + dir;
            if (board.IsWithinBounds(targetPos) && !board.GetCell(targetPos).IsOccupied)
            {
                board.SetCell(targetPos, restingCell);
                board.SetCell(restingPos, CellState.Empty);
            }
        }

        internal static Vector2I DirectionToVector(string? direction)
        {
            return (direction ?? string.Empty).ToLowerInvariant() switch
            {
                "left" => Vector2I.Left,
                "right" => Vector2I.Right,
                "down" => Vector2I.Down,
                "up" => Vector2I.Up,
                _ => Vector2I.Zero
            };
        }
    }

    /// <summary>
    /// Pressure-plate switch: reports whether a plain block is resting on top of it each turn via
    /// <see cref="Board.PendingSwitchStates"/> (board entities have no direct event bus access -
    /// the owning ObstacleManager drains this list and publishes <see cref="SwitchActivatedEvent"/>).
    /// </summary>
    public class SwitchTile : BoardEntity
    {
        public override string TypeName => "SwitchTile";

        public override void OnTurnFinished(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            Vector2I restingPos = position + Vector2I.Up;
            bool isActive = false;
            if (board.IsWithinBounds(restingPos))
            {
                CellState restingCell = board.GetCell(restingPos);
                isActive = restingCell.IsOccupied && string.IsNullOrEmpty(restingCell.ObstacleType);
            }
            board.PendingSwitchStates.Add((position, isActive));
        }
    }

    /// <summary>
    /// Fires a beam in the configured direction on activation, vaporizing blocks in its path.
    /// SteelBlock halts the beam. Mode: "Triggered" (never fires automatically), "Pulse" (fires every
    /// Interval turns), anything else (fires every turn / "Continuous"/"Rotating" treated as continuous
    /// for now - rotation behavior is presentation-phase work).
    /// </summary>
    public class LaserTile : BoardEntity
    {
        public override string TypeName => "LaserTile";

        public override void OnTurnFinished(Gameplay.Board.Board board, Vector2I position, ref CellState cell, int turnCount)
        {
            if (string.Equals(cell.Mode, "Triggered", StringComparison.OrdinalIgnoreCase)) return;

            if (string.Equals(cell.Mode, "Pulse", StringComparison.OrdinalIgnoreCase) && cell.Interval > 0)
            {
                if (turnCount % cell.Interval != 0) return;
            }

            FireLaser(board, position, cell.Direction, cell.Speed);
        }

        public void FireLaser(Gameplay.Board.Board board, Vector2I emitterPos, string? direction, int range)
        {
            Vector2I dir = ConveyorTile.DirectionToVector(direction);
            if (dir == Vector2I.Zero) dir = Vector2I.Down; // Default downward laser

            Vector2I current = emitterPos + dir;
            int steps = 0;
            int maxSteps = range > 0 ? range : 20;

            while (board.IsWithinBounds(current) && steps < maxSteps)
            {
                steps++;
                CellState target = board.GetCell(current);
                if (target.IsOccupied)
                {
                    if (target.ObstacleType == "SteelBlock") break; // Steel blocks the laser
                    board.SetCell(current, CellState.Empty);
                }
                current += dir;
            }
        }
    }

    /// <summary>
    /// Falls one cell downward per turn if the cell below is empty.
    /// </summary>
    public class CrateBlock : BoardEntity
    {
        public override string TypeName => "CrateBlock";

        public override void OnTurnFinished(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            Vector2I below = position + Vector2I.Down;
            if (board.IsWithinBounds(below) && !board.GetCell(below).IsOccupied)
            {
                board.SetCell(below, cell);
                board.SetCell(position, CellState.Empty);
            }
        }
    }

    /// <summary>
    /// Explodes in a square radius (from its own Integrity, minimum 1) when cleared, chain-reacting
    /// into other TNT blocks and delegating to each affected obstacle's own OnCleared. SteelBlock survives.
    /// </summary>
    public class TntBlock : BoardEntity
    {
        public override string TypeName => "TntBlock";

        public override void OnCleared(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            int radius = cell.Integrity > 1 ? cell.Integrity : 1;

            cell = CellState.Empty;
            board.SetCell(position, CellState.Empty);

            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (dx == 0 && dy == 0) continue;

                    Vector2I targetPos = position + new Vector2I(dx, dy);
                    if (!board.IsWithinBounds(targetPos)) continue;

                    CellState targetCell = board.GetCell(targetPos);
                    if (!targetCell.IsOccupied) continue;

                    if (targetCell.ObstacleType == "SteelBlock") continue; // Steel blocks survive explosions

                    if (!string.IsNullOrEmpty(targetCell.ObstacleType))
                    {
                        // Chain reaction: delegate to the affected obstacle's own OnCleared
                        // (handles nested TntBlock chain explosions the same way).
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
