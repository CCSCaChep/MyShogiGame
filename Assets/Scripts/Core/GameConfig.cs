/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using System;
using UnityEngine;

namespace Shogi.Core
{
    public enum GameMode { VsBot, LocalPvP }
    public enum BotDifficulty { Easy, Medium, Hard }
    public enum SidePreference { Sente, Gote, Random }

    /// <summary>
    /// Cấu hình phiên chơi dùng chung giữa MenuScene và SampleScene.
    /// </summary>
    public static class GameConfig
    {
        private const string VolumePrefKey = "SHOGI_MASTER_VOLUME_V1";
        private static readonly System.Random Rng = new System.Random();

        private static float cachedVolume = -1f;
        private static float lastNonZeroVolume = 0.8f;
        public static event Action<float> OnVolumeChanged;

        public static GameMode Mode { get; set; } = GameMode.VsBot;
        public static BotDifficulty Difficulty { get; set; } = BotDifficulty.Medium;
        public static SidePreference PlayerSidePref { get; set; } = SidePreference.Sente;
        public static float InitialTimeSeconds { get; set; } = 600f;
        public static float ByoyomiSeconds { get; set; } = 30f;
        public static bool LoadSavedMatchOnStart { get; set; } = false;

        public static float MasterVolume
        {
            get
            {
                if (cachedVolume < 0f)
                {
                    cachedVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePrefKey, 0.8f));
                    if (cachedVolume > 0.001f) lastNonZeroVolume = cachedVolume;
                }
                return cachedVolume;
            }
            set
            {
                cachedVolume = Mathf.Clamp01(value);
                if (cachedVolume > 0.001f) lastNonZeroVolume = cachedVolume;
                PlayerPrefs.SetFloat(VolumePrefKey, cachedVolume);
                PlayerPrefs.Save();
                OnVolumeChanged?.Invoke(cachedVolume);
            }
        }

        public static bool SoundEnabled
        {
            get => MasterVolume > 0.001f;
            set => MasterVolume = value ? (lastNonZeroVolume > 0.001f ? lastNonZeroVolume : 0.8f) : 0f;
        }

        public static PlayerSide ResolvePlayerSide(SidePreference preference) => preference switch
        {
            SidePreference.Sente => PlayerSide.Sente,
            SidePreference.Gote  => PlayerSide.Gote,
            _ => Rng.Next(2) == 0 ? PlayerSide.Sente : PlayerSide.Gote
        };
    }
}