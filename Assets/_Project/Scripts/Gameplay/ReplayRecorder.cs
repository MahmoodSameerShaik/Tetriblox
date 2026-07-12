using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Gameplay
{
    [Serializable]
    public class ReplayInputEvent
    {
        public string CommandType = string.Empty;
        public int TargetX;
        public int TargetY;
        public float Timestamp;
    }

    [Serializable]
    public class ReplayRecord
    {
        public string LevelId = string.Empty;
        public int RandomSeed;
        public List<ReplayInputEvent> Inputs = new();
    }

    /// <summary>
    /// Records and plays back gameplay inputs for puzzle level replays.
    /// </summary>
    public class ReplayRecorder
    {
        private readonly ITetribloxLogger _logger;
        private ReplayRecord _currentRecord = new();
        private float _startTime;
        private bool _isRecording;

        public bool IsRecording => _isRecording;
        public ReplayRecord CurrentRecord => _currentRecord;

        public ReplayRecorder(ITetribloxLogger logger)
        {
            _logger = logger;
        }

        public void StartRecording(string levelId, int seed)
        {
            _currentRecord = new ReplayRecord
            {
                LevelId = levelId,
                RandomSeed = seed
            };
            _startTime = Time.time;
            _isRecording = true;
            _logger.Log(LogSeverity.Info, $"Started recording replay for Level: {levelId}, Seed: {seed}", "REPLAY");
        }

        public void RecordCommand(string commandType, int targetX = 0, int targetY = 0)
        {
            if (!_isRecording) return;

            var inputEvent = new ReplayInputEvent
            {
                CommandType = commandType,
                TargetX = targetX,
                TargetY = targetY,
                Timestamp = Time.time - _startTime
            };
            _currentRecord.Inputs.Add(inputEvent);
        }

        public void StopRecording()
        {
            _isRecording = false;
            _logger.Log(LogSeverity.Info, $"Stopped recording replay. Recorded {_currentRecord.Inputs.Count} inputs.", "REPLAY");
        }

        public string SerializeReplay()
        {
            // pretty-print off: same valid JSON format/schema, meaningfully smaller on disk for
            // longer levels - LoadFromFile/JsonUtility.FromJson round-trips identically either way.
            return JsonUtility.ToJson(_currentRecord, false);
        }

        public void SaveToFile(string filePath)
        {
            try
            {
                string json = SerializeReplay();
                File.WriteAllText(filePath, json);
                _logger.Log(LogSeverity.Info, $"Replay saved to: {filePath}", "REPLAY");
            }
            catch (Exception ex)
            {
                _logger.LogException(ex, "Failed to save replay file.", "REPLAY");
            }
        }

        public static ReplayRecord? LoadFromFile(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    string json = File.ReadAllText(filePath);
                    return JsonUtility.FromJson<ReplayRecord>(json);
                }
            }
            catch
            {
                // Return null if load failed
            }
            return null;
        }
    }
}
