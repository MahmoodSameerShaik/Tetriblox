using System;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Gameplay.Pieces
{
    /// <summary>
    /// Handles piece hold swaps and prevents multiple swaps per block turn.
    /// </summary>
    public class HoldManager
    {
        private readonly ITetribloxLogger _logger;

        /// <summary>
        /// Gets the currently held tetromino type, if any.
        /// </summary>
        public TetrominoType? HeldPiece { get; private set; }

        /// <summary>
        /// Gets whether the player is allowed to perform a swap on this turn.
        /// Swapping is locked until the current piece is locked on the board.
        /// </summary>
        public bool CanSwap { get; private set; }

        /// <summary>
        /// Fires when the held piece state changes.
        /// </summary>
        public event Action<TetrominoType?>? OnHoldChanged;

        /// <summary>
        /// Initializes a new instance of the <see cref="HoldManager"/> class.
        /// </summary>
        public HoldManager(ITetribloxLogger logger)
        {
            _logger = logger;
            Reset();
        }

        /// <summary>
        /// Resets the hold state, clearing any held pieces and allowing swaps.
        /// </summary>
        public void Reset()
        {
            HeldPiece = null;
            CanSwap = true;
            OnHoldChanged?.Invoke(null);
        }

        /// <summary>
        /// Attempts to swap the current active piece with the held piece.
        /// </summary>
        /// <param name="activeType">The current active piece type.</param>
        /// <param name="previousHeld">Outputs the previously held piece (or null if empty).</param>
        /// <returns>True if the swap succeeded, false if disallowed.</returns>
        public bool TrySwap(TetrominoType activeType, out TetrominoType? previousHeld)
        {
            previousHeld = null;
            if (!CanSwap)
            {
                _logger.Log(LogSeverity.Verbose, "Swap denied: already swapped this turn.", "HOLD_SYSTEM");
                return false;
            }

            previousHeld = HeldPiece;
            HeldPiece = activeType;
            CanSwap = false; // Locked until piece placement locks
            
            OnHoldChanged?.Invoke(HeldPiece);
            _logger.Log(LogSeverity.Info, $"Swapped {activeType} for {(previousHeld.HasValue ? previousHeld.ToString() : "Empty")}", "HOLD_SYSTEM");
            return true;
        }

        /// <summary>
        /// Unlocks hold swap permission. Called by the engine when a piece locks onto the board.
        /// </summary>
        public void ReleaseLock()
        {
            CanSwap = true;
        }

        /// <summary>
        /// Restores the hold state during an Undo rewind operation.
        /// </summary>
        public void RestoreState(TetrominoType? held, bool canSwap)
        {
            HeldPiece = held;
            CanSwap = canSwap;
            OnHoldChanged?.Invoke(HeldPiece);
        }
    }
}
