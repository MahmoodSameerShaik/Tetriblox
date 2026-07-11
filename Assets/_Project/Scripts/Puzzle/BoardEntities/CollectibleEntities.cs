using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;
using Tetriblox.Puzzle.Obstacles;

namespace Tetriblox.Puzzle.BoardEntities
{
    /// <summary>
    /// A pickup tile. Reuses CellState.Group to carry which CollectibleDefinition.Id this cell
    /// represents (the same field is already reused for portal/switch linking on other entity
    /// types) - one stateless registry instance can represent every collectible this way.
    /// Solid like any other obstacle (see PortalTile/ConveyorTile/SwitchTile's comments on why
    /// the single-layer board grid can't represent a non-blocking entity safely); reports pickups
    /// via Board.PendingCollectiblePickups since board entities have no direct event bus access.
    /// </summary>
    public class CollectibleTile : BoardEntity
    {
        public override string TypeName => "CollectibleTile";

        public override void OnTurnFinished(Gameplay.Board.Board board, Vector2I position, ref CellState cell)
        {
            Vector2I restingPos = position + Vector2I.Up;
            if (!board.IsWithinBounds(restingPos)) return;

            CellState restingCell = board.GetCell(restingPos);
            if (!restingCell.IsOccupied || !string.IsNullOrEmpty(restingCell.ObstacleType)) return;

            // Picked up: report it, clear the resting block and this tile.
            if (!string.IsNullOrEmpty(cell.Group))
            {
                board.PendingCollectiblePickups.Add(cell.Group);
            }
            board.SetCell(restingPos, CellState.Empty);
            cell = CellState.Empty;
        }
    }
}
