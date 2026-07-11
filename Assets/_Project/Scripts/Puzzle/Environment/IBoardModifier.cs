using Tetriblox.Gameplay.Board;
using Tetriblox.Gameplay;
using UnityEngine;

namespace Tetriblox.Puzzle.Environment
{
    /// <summary>
    /// Lifecycle interface for environmental puzzle mechanics and custom board overrides.
    /// </summary>
    public interface IBoardModifier
    {
        string ModifierType { get; }
        void OnLevelStart(Gameplay.Board.Board board, GameEngine engine);
        void OnTurnStart(Gameplay.Board.Board board, GameEngine engine);
        void OnTurnEnd(Gameplay.Board.Board board, GameEngine engine);
        void Update(Gameplay.Board.Board board, GameEngine engine);
        void OnPieceSpawn(Gameplay.Board.Board board, GameEngine engine);
    }
}
