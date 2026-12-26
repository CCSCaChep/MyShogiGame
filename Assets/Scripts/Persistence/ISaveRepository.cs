/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using System.Collections.Generic;

namespace Shogi.Core
{
    /// <summary>
    /// Abstraction lưu trữ ván cờ và thành tích nhằm tách biệt tầng nghiệp vụ khỏi PlayerPrefs (DIP).
    /// </summary>
    public interface ISaveRepository
    {
        bool HasSavedMatch();
        void ClearSavedMatch();
        void SaveMatch(
        ShogiBoard board, Komadai senteHand, Komadai goteHand,
        PlayerSide currentTurn, GameMode mode, BotDifficulty difficulty,
        PlayerSide humanSide, List<string> kifuLines, ClockSnapshot? clock = null);
        MatchSaveData LoadMatchData();
        void ApplyMatchData(MatchSaveData data, ShogiBoard board, Komadai senteHand, Komadai goteHand);
        void RecordCapture();
        void RecordPromotion();
        void RecordMatchResult(bool isVsBot, PlayerSide? winner, PlayerSide humanSide, BotDifficulty difficulty);
        string BuildAchievementSummary();
        void MarkTutorialCompleted();
        void ResetStats();
        bool IsStoryModeUnlocked();
        void RevertCapture();
        void RevertPromotion();
    }
}