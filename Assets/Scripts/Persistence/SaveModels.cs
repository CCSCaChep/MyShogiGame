/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using System;
using System.Collections.Generic;

namespace Shogi.Core
{
    [Serializable]
    public sealed class SavedPieceEntry
    {
        public int x;
        public int y;
        public int type;
        public int owner;
        public bool isPromoted;
    }

    [Serializable]
    public sealed class MatchSaveData
    {
        public int mode;
        public int difficulty;
        public int humanSide;
        public int currentTurn;
        public List<SavedPieceEntry> pieces = new List<SavedPieceEntry>();
        public List<int> senteHandCounts = new List<int>();
        public List<int> goteHandCounts = new List<int>();
        public List<string> kifuLines = new List<string>();

        public bool hasClockData;
        public float senteRemaining;
        public float goteRemaining;
        public float senteByoyomiLeft;
        public float goteByoyomiLeft;
        public bool senteInByoyomi;
        public bool goteInByoyomi;
        public long savedUtcTicks;
    }

    [Serializable]
    public sealed class AchievementStats
    {
        public int wins;
        public int losses;
        public int draws;
        public int captures;
        public int promotions;
        public bool beatHardBot;
        public bool hasReadTutorial;

        public bool IsStoryModeUnlocked => hasReadTutorial && wins >= 1;
    }

    [Serializable]
    public sealed class UnlockedAchievementsData
    {
        public bool readTutorial;
        public bool firstWin;
        public bool promote100;
        public bool win10;
    }

    public struct ClockSnapshot
    {
        public float SenteRemaining;
        public float GoteRemaining;
        public float SenteByoyomiLeft;
        public float GoteByoyomiLeft;
        public bool SenteInByoyomi;
        public bool GoteInByoyomi;
    }
}