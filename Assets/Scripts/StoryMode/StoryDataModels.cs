using System;
using System.Collections.Generic;
using UnityEngine;
using Shogi.Core;

namespace Shogi.StoryMode
{
    public enum StoryTurnPhase
    {
        Sente,
        Main,
        Gote
    }

    public enum TrustLevel
    {
        Level1_Allied = 1,       // > 10
        Level0_Neutral = 0,      // -8 đến 10
        LevelMinus1_Suspicious = -1, // < -8
        LevelMinus2_Hostile = -2,    // < -16
        LevelMinus3_Betrayed = -3    // == -20
    }

    public enum StoryEndingType
    {
        None,
        Ending1_LoyalVictory,     // Ăn Vua Gote khi Trust >= 0
        Ending2_RogueVictory,     // Ăn Vua Gote khi Trust <= mức -2
        Ending3_UsurperVictory,   // Ăn Vua Gote sau khi đã ăn Vua Sente
        Ending4_StalemateDraw     // 1 bên hết nước đi hợp lệ 3 lần liên tiếp trong vòng lặp 3 lượt
    }

    public enum ComboDirection
    {
        Up,
        Down,
        Left,
        Right,
        WaitOrStrike
    }

    [CreateAssetMenu(fileName = "NewWeaponData", menuName = "Shogi Story/Weapon Data")]
    public class WeaponData : ScriptableObject
    {
        public string weaponName = "Kiếm Gỗ";
        public Sprite icon;
        [TextArea(2, 4)]
        public string usageText = "Khi Main đang chủ động di chuyển mà va chạm địch -> Main ăn địch. Đứng yên bị đâm -> mất 1 tim.";
        public List<string> validCombos = new List<string> { "WASD / Mũi tên", "Space (Chờ/Chém)" };

        [Tooltip("Bật nếu vũ khí chỉ chặn/tấn công theo hướng dọc (bị đâm ngang vẫn mất máu)")]
        public bool onlyBlockVertical = false;
        public int bonusMaxHearts = 0;
    }

    [CreateAssetMenu(fileName = "NewBattleConfig", menuName = "Shogi Story/Battle Config Data")]
    public class BattleConfigData : ScriptableObject
    {
        public PieceType bossType = PieceType.Pawn;
        public int mapSize = 9;
        public int safeRadius = 2;
        public int maxAlive = 6;
        public int[] targetsPerWave = { 5, 7 };
        public float enemySpeedTilesPerSec = 6f;
        public AudioClip battleBGM;
    }

    [Serializable]
    public struct PieceRewardInfo
    {
        public float trustScore;   // b
        public int goldReward;     // a = b * 10
        public int defaultMapSize;
        public int defaultSafeRadius;
        public int defaultMaxAlive;
        public int[] defaultTargets;
    }

    public static class StoryBalanceTable
    {
        public static PieceRewardInfo GetInfo(PieceType type) => type switch
        {
            PieceType.Pawn   => new PieceRewardInfo { trustScore = 1.0f,  goldReward = 10,  defaultMapSize = 9,  defaultSafeRadius = 2, defaultMaxAlive = 6,  defaultTargets = new[] { 5, 7 } },
            PieceType.Lance  => new PieceRewardInfo { trustScore = 2.5f,  goldReward = 25,  defaultMapSize = 9,  defaultSafeRadius = 2, defaultMaxAlive = 7,  defaultTargets = new[] { 6, 8 } },
            PieceType.Knight => new PieceRewardInfo { trustScore = 3.0f,  goldReward = 30,  defaultMapSize = 9,  defaultSafeRadius = 2, defaultMaxAlive = 7,  defaultTargets = new[] { 6, 9 } },
            PieceType.Silver => new PieceRewardInfo { trustScore = 3.5f,  goldReward = 35,  defaultMapSize = 11, defaultSafeRadius = 2, defaultMaxAlive = 8,  defaultTargets = new[] { 7, 10 } },
            PieceType.Gold   => new PieceRewardInfo { trustScore = 5.0f,  goldReward = 50,  defaultMapSize = 11, defaultSafeRadius = 3, defaultMaxAlive = 8,  defaultTargets = new[] { 6, 8, 10 } },
            PieceType.Bishop => new PieceRewardInfo { trustScore = 7.0f,  goldReward = 70,  defaultMapSize = 11, defaultSafeRadius = 3, defaultMaxAlive = 9,  defaultTargets = new[] { 7, 9, 12 } },
            PieceType.Rook   => new PieceRewardInfo { trustScore = 8.0f,  goldReward = 80,  defaultMapSize = 13, defaultSafeRadius = 3, defaultMaxAlive = 10, defaultTargets = new[] { 8, 10, 12 } },
            PieceType.King   => new PieceRewardInfo { trustScore = 20.0f, goldReward = 200, defaultMapSize = 15, defaultSafeRadius = 3, defaultMaxAlive = 12, defaultTargets = new[] { 8, 10, 12, 15 } },
            _                => new PieceRewardInfo { trustScore = 1.0f,  goldReward = 10,  defaultMapSize = 9,  defaultSafeRadius = 2, defaultMaxAlive = 6,  defaultTargets = new[] { 5, 7 } }
        };

        public static TrustLevel EvaluateTrustLevel(float trust)
        {
            if (trust > 10f) return TrustLevel.Level1_Allied;
            if (trust >= -8f) return TrustLevel.Level0_Neutral;
            if (trust > -16f) return TrustLevel.LevelMinus1_Suspicious;
            if (trust > -20f) return TrustLevel.LevelMinus2_Hostile;
            return TrustLevel.LevelMinus3_Betrayed;
        }
    }
}