using System;

namespace Tetriblox.Gameplay.Commands
{
    /// <summary>
    /// Base interface for all player command inputs in the Gameplay layer.
    /// Supports deterministic replays and undo history.
    /// </summary>
    public interface IGameplayCommand
    {
        /// <summary>
        /// Gets the serialized command parameters.
        /// </summary>
        CommandRecord ToRecord(long tickIndex);
    }

    /// <summary>
    /// Lightweight serializable data record representing a player action.
    /// Consumed by the Replay system to recreate gameplay matches.
    /// </summary>
    [Serializable]
    public struct CommandRecord
    {
        public string CommandType;
        public long TickIndex;
        public int IntParam;
    }
}
