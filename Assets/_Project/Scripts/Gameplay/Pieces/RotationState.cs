namespace Tetriblox.Gameplay.Pieces
{
    /// <summary>
    /// Represents the four rotation orientations of a piece on the board.
    /// Maps to integer indices 0 (0 deg), 1 (90 deg CW), 2 (180 deg), 3 (270 deg CW).
    /// </summary>
    public enum RotationState
    {
        Spawn = 0,      // 0
        Clockwise = 1,  // R90
        Double = 2,     // R180
        CounterClockwise = 3 // R270
    }
}
