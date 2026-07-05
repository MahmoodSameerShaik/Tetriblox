namespace Tetriblox.Gameplay.Commands
{
    /// <summary>Command to slide active piece left.</summary>
    public class MoveLeftCommand : IGameplayCommand
    {
        public CommandRecord ToRecord(long tickIndex) => new() { CommandType = "MoveLeft", TickIndex = tickIndex };
    }

    /// <summary>Command to slide active piece right.</summary>
    public class MoveRightCommand : IGameplayCommand
    {
        public CommandRecord ToRecord(long tickIndex) => new() { CommandType = "MoveRight", TickIndex = tickIndex };
    }

    /// <summary>Command to rotate active piece. IntParam: 1 = CW, -1 = CCW.</summary>
    public class RotateCommand : IGameplayCommand
    {
        public int Direction { get; }

        public RotateCommand(int direction) => Direction = direction;

        public CommandRecord ToRecord(long tickIndex) => new() { CommandType = "Rotate", TickIndex = tickIndex, IntParam = Direction };
    }

    /// <summary>Command to nudge active piece down by one row.</summary>
    public class SoftDropCommand : IGameplayCommand
    {
        public CommandRecord ToRecord(long tickIndex) => new() { CommandType = "SoftDrop", TickIndex = tickIndex };
    }

    /// <summary>Command to instantly drop active piece to the floor and lock it.</summary>
    public class HardDropCommand : IGameplayCommand
    {
        public CommandRecord ToRecord(long tickIndex) => new() { CommandType = "HardDrop", TickIndex = tickIndex };
    }

    /// <summary>Command to swap active piece into hold storage.</summary>
    public class HoldCommand : IGameplayCommand
    {
        public CommandRecord ToRecord(long tickIndex) => new() { CommandType = "Hold", TickIndex = tickIndex };
    }
}
