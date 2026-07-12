using System;
using System.Collections.Generic;

namespace Tetriblox.Services
{
    [Serializable]
    public class LeaderboardEntry
    {
        public string PlayerId = string.Empty;
        public string DisplayName = string.Empty;
        public int Score;
        public string SubmittedAtIso = string.Empty;
    }

    /// <summary>
    /// Governs score submission/retrieval for named leaderboards (e.g. per-world story progress,
    /// weekly challenge, boss speed runs). The default implementation stores only the local
    /// player's own personal best per leaderboard id - honest single-player behavior rather than
    /// a fake global list, ready for a real backend to provide actual global rankings later.
    /// </summary>
    public interface ILeaderboardService
    {
        void SubmitScore(string leaderboardId, int score, Action<bool> onComplete);
        void GetTopScores(string leaderboardId, int count, Action<List<LeaderboardEntry>> onComplete);
        void GetPlayerRank(string leaderboardId, Action<int?> onComplete);
    }
}
