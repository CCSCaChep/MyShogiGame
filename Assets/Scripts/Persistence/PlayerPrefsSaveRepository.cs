/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Shogi.UI;

namespace Shogi.Core
{
    /// <summary>
    /// Triển khai ISaveRepository bằng PlayerPrefs và JsonUtility.
    /// Lưu tách biệt Stats (có thể Reset) và Achievements (không bị mất khi Reset).
    /// </summary>
    public sealed class PlayerPrefsSaveRepository : ISaveRepository
    {
        private const string MatchSaveKey = "SHOGI_SAVED_MATCH_V1";
        private const string StatsKey = "SHOGI_STATS_V1";
        private const string AchievementsKey = "SHOGI_ACHIEVEMENTS_V1";

        private static readonly PieceType[] HandOrder =
        {
            PieceType.Rook, PieceType.Bishop, PieceType.Gold,
            PieceType.Silver, PieceType.Knight, PieceType.Lance, PieceType.Pawn
        };

        public bool HasSavedMatch() => PlayerPrefs.HasKey(MatchSaveKey);

        public void ClearSavedMatch()
        {
            if (!PlayerPrefs.HasKey(MatchSaveKey)) return;
            PlayerPrefs.DeleteKey(MatchSaveKey);
            PlayerPrefs.Save();
        }

        public void SaveMatch(
            ShogiBoard board, Komadai senteHand, Komadai goteHand,
            PlayerSide currentTurn, GameMode mode, BotDifficulty difficulty,
            PlayerSide humanSide, List<string> kifuLines, ClockSnapshot? clock = null)
        {
            var data = new MatchSaveData
            {
                mode = (int)mode,
                difficulty = (int)difficulty,
                humanSide = (int)humanSide,
                currentTurn = (int)currentTurn,
                kifuLines = kifuLines != null ? new List<string>(kifuLines) : new List<string>()
            };

            for (int x = 0; x < 9; x++)
            {
                for (int y = 0; y < 9; y++)
                {
                    Piece piece = board.GetPiece(new BoardPos(x, y));
                    if (piece == null) continue;
                    data.pieces.Add(new SavedPieceEntry
                    {
                        x = x, y = y,
                        type = (int)piece.Type,
                        owner = (int)piece.Owner,
                        isPromoted = piece.IsPromoted
                    });
                }
            }

            foreach (PieceType t in HandOrder)
            {
                data.senteHandCounts.Add(senteHand.GetCount(t));
                data.goteHandCounts.Add(goteHand.GetCount(t));
            }
            if (clock.HasValue)
            {
                data.hasClockData = true;
                data.senteRemaining = clock.Value.SenteRemaining;
                data.goteRemaining = clock.Value.GoteRemaining;
                data.senteByoyomiLeft = clock.Value.SenteByoyomiLeft;
                data.goteByoyomiLeft = clock.Value.GoteByoyomiLeft;
                data.senteInByoyomi = clock.Value.SenteInByoyomi;
                data.goteInByoyomi = clock.Value.GoteInByoyomi;
                data.savedUtcTicks = System.DateTime.UtcNow.Ticks;
            }
            PlayerPrefs.SetString(MatchSaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public MatchSaveData LoadMatchData()
        {
            if (!HasSavedMatch()) return null;
            string json = PlayerPrefs.GetString(MatchSaveKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return null;

            try { return JsonUtility.FromJson<MatchSaveData>(json); }
            catch { return null; }
        }

        public void ApplyMatchData(MatchSaveData data, ShogiBoard board, Komadai senteHand, Komadai goteHand)
        {
            board.Clear();
            senteHand.Reset();
            goteHand.Reset();

            if (data.pieces != null)
            {
                foreach (SavedPieceEntry entry in data.pieces)
                {
                    Piece piece = PieceFactory.Create((PieceType)entry.type, (PlayerSide)entry.owner);
                    if (entry.isPromoted) piece.Promote();
                    board.SetPiece(new BoardPos(entry.x, entry.y), piece);
                }
            }

            for (int i = 0; i < HandOrder.Length; i++)
            {
                if (data.senteHandCounts != null && i < data.senteHandCounts.Count)
                    for (int c = 0; c < data.senteHandCounts[i]; c++) senteHand.AddPiece(HandOrder[i]);
                if (data.goteHandCounts != null && i < data.goteHandCounts.Count)
                    for (int c = 0; c < data.goteHandCounts[i]; c++) goteHand.AddPiece(HandOrder[i]);
            }
        }

        public void RecordCapture()
        {
            AchievementStats stats = LoadStats();
            stats.captures++;
            SaveStats(stats);
        }

        public void RecordPromotion()
        {
            AchievementStats stats = LoadStats();
            stats.promotions++;
            SaveStats(stats);
            CheckAndUnlockAchievements(stats);
        }

        public void RecordMatchResult(bool isVsBot, PlayerSide? winner, PlayerSide humanSide, BotDifficulty difficulty)
        {
            AchievementStats stats = LoadStats();
            if (!winner.HasValue) stats.draws++;
            else if (!isVsBot || winner.Value == humanSide)
            {
                stats.wins++;
                if (isVsBot && difficulty == BotDifficulty.Hard) stats.beatHardBot = true;
            }
            else stats.losses++;
            SaveStats(stats);
            CheckAndUnlockAchievements(stats);
        }

        public void MarkTutorialCompleted()
        {
            AchievementStats stats = LoadStats();
            stats.hasReadTutorial = true;
            SaveStats(stats);
            CheckAndUnlockAchievements(stats);
        }

        public string BuildAchievementSummary()
        {
            AchievementStats s = LoadStats();
            UnlockedAchievementsData a = LoadAchievements();

            var sb = new StringBuilder();
            sb.AppendLine($"W: {s.wins} | L: {s.losses} | D: {s.draws}");
            sb.AppendLine($"Captures: {s.captures} | Promotions: {s.promotions}");
            sb.AppendLine();
            sb.AppendLine($"{(a.readTutorial ? "[OK]" : "[--]")} Scholar (Read Tutorial)");
            sb.AppendLine($"{(a.firstWin ? "[OK]" : "[--]")} First Victory (Win 1 Match)");
            sb.AppendLine($"{(a.promote100 ? "[OK]" : "[--]")} Grand Promoter (100 Promotions: {Mathf.Min(s.promotions, 100)}/100)");
            sb.AppendLine($"{(a.win10 ? "[OK]" : "[--]")} Shogi Veteran (Win 10 Matches: {Mathf.Min(s.wins, 10)}/10)");

            string secretLine = IsStoryModeUnlocked()
                ? "<color=#F2C94C>[OK]</color> SECRET MODE UNLOCKED!"
                : $"<color=#8A8A8A>[--]</color> Read Tutorial & Win 1 Match";
            sb.AppendLine();
            sb.AppendLine(secretLine);
            return sb.ToString();
        }

        public void ResetStats()
        {
            // Chỉ xóa thống kê W/L/D/Captures/Promotions — KHÔNG xóa Achievements đã mở khóa
            PlayerPrefs.DeleteKey(StatsKey);
            PlayerPrefs.Save();
        }

        public bool IsStoryModeUnlocked()
        {
            UnlockedAchievementsData a = LoadAchievements();
            return a.readTutorial && a.firstWin;
        }

        public void RevertCapture()
        {
            AchievementStats stats = LoadStats();
            if (stats.captures > 0) stats.captures--;
            SaveStats(stats);
        }

        public void RevertPromotion()
        {
            AchievementStats stats = LoadStats();
            if (stats.promotions > 0) stats.promotions--;
            SaveStats(stats);
        }

        private void CheckAndUnlockAchievements(AchievementStats stats)
        {
            UnlockedAchievementsData a = LoadAchievements();
            bool changed = false;

            if (!a.readTutorial && stats.hasReadTutorial)
            {
                a.readTutorial = true;
                changed = true;
                AchievementToastManager.Instance?.Show("ACHIEVEMENT UNLOCKED!", "Scholar: Finished the Tutorial");
            }
            if (!a.firstWin && stats.wins >= 1)
            {
                a.firstWin = true;
                changed = true;
                AchievementToastManager.Instance?.Show("ACHIEVEMENT UNLOCKED!", "First Victory: Won 1 Match");
            }
            if (!a.promote100 && stats.promotions >= 100)
            {
                a.promote100 = true;
                changed = true;
                AchievementToastManager.Instance?.Show("ACHIEVEMENT UNLOCKED!", "Grand Promoter: 100 Promotions");
            }
            if (!a.win10 && stats.wins >= 10)
            {
                a.win10 = true;
                changed = true;
                AchievementToastManager.Instance?.Show("ACHIEVEMENT UNLOCKED!", "Shogi Veteran: Won 10 Matches");
            }

            if (changed)
            {
                PlayerPrefs.SetString(AchievementsKey, JsonUtility.ToJson(a));
                PlayerPrefs.Save();
            }
        }

        private static AchievementStats LoadStats()
        {
            string json = PlayerPrefs.GetString(StatsKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return new AchievementStats();
            try { return JsonUtility.FromJson<AchievementStats>(json) ?? new AchievementStats(); }
            catch { return new AchievementStats(); }
        }

        private static void SaveStats(AchievementStats stats)
        {
            PlayerPrefs.SetString(StatsKey, JsonUtility.ToJson(stats));
            PlayerPrefs.Save();
        }

        private static UnlockedAchievementsData LoadAchievements()
        {
            string json = PlayerPrefs.GetString(AchievementsKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return new UnlockedAchievementsData();
            try { return JsonUtility.FromJson<UnlockedAchievementsData>(json) ?? new UnlockedAchievementsData(); }
            catch { return new UnlockedAchievementsData(); }
        }
    }
}