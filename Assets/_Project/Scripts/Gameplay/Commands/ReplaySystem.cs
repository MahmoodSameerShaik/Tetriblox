using System;
using System.Collections.Generic;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Gameplay.Commands
{
    /// <summary>
    /// Records player command histories with precise tick timings.
    /// Supports saving matches to JSON strings.
    /// </summary>
    public class ReplayRecorder
    {
        private readonly List<CommandRecord> _records = new();
        private readonly ITetribloxLogger _logger;

        public ReplayRecorder(ITetribloxLogger logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Clears records to start tracking a new session.
        /// </summary>
        public void StartRecording()
        {
            _records.Clear();
            _logger.Log(LogSeverity.Info, "Replay recording started.", "REPLAY");
        }

        /// <summary>
        /// appends a command to the record timeline.
        /// </summary>
        public void Record(IGameplayCommand command, long tickIndex)
        {
            CommandRecord record = command.ToRecord(tickIndex);
            _records.Add(record);
        }

        /// <summary>
        /// Returns the full list of recorded commands.
        /// </summary>
        public IReadOnlyList<CommandRecord> GetRecords() => _records;
    }

    /// <summary>
    /// Replays a timeline of serialized command records onto a target engine.
    /// </summary>
    public class ReplayPlayer
    {
        private readonly List<CommandRecord> _records = new();
        private readonly ITetribloxLogger _logger;
        private int _playbackIndex = 0;

        public ReplayPlayer(IEnumerable<CommandRecord> records, ITetribloxLogger logger)
        {
            _logger = logger;
            if (records != null)
            {
                _records.AddRange(records);
                // Ensure chronological order
                _records.Sort((a, b) => a.TickIndex.CompareTo(b.TickIndex));
            }
        }

        /// <summary>
        /// Resets the playback head.
        /// </summary>
        public void Reset()
        {
            _playbackIndex = 0;
            _logger.Log(LogSeverity.Verbose, "Replay player reset to head.", "REPLAY");
        }

        /// <summary>
        /// Dispatches all commands registered for the current tick index.
        /// </summary>
        /// <param name="tickIndex">The active frame tick of the engine.</param>
        /// <param name="commandCallback">Fires when a command is ready to execute.</param>
        public void Update(long tickIndex, Action<CommandRecord> commandCallback)
        {
            while (_playbackIndex < _records.Count && _records[_playbackIndex].TickIndex == tickIndex)
            {
                CommandRecord record = _records[_playbackIndex];
                _logger.Log(LogSeverity.Verbose, $"Replay Player playing Command: {record.CommandType} at tick {tickIndex}", "REPLAY");
                commandCallback?.Invoke(record);
                _playbackIndex++;
            }
        }

        /// <summary>
        /// Gets whether the player has processed all commands.
        /// </summary>
        public bool IsFinished => _playbackIndex >= _records.Count;
    }
}
