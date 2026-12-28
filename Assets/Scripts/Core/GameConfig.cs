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
    /// Cấu hình phiên chơi dùng chung giữa các Scene (MenuScene, SampleScene, StoryShogiScene).
    /// </summary>
    public static class GameConfig
    {
        private const string VolumePrefKey = "SHOGI_MASTER_VOLUME_V1";
        private const string BgPrefKey = "SHOGI_BG_INDEX_V1";
        private const string BoardSkinPrefKey = "SHOGI_BOARD_SKIN_V1";
        private const string PieceSkinPrefKey = "SHOGI_PIECE_SKIN_V1";
        private const string BgmVolumePrefKey = "SHOGI_BGM_VOLUME_V1";
        private const string SfxVolumePrefKey = "SHOGI_SFX_VOLUME_V1";

        private static readonly System.Random Rng = new System.Random();

        private static float cachedVolume = -1f;
        private static float cachedBgmVolume = -1f;
        private static float cachedSfxVolume = -1f;
        private static float lastNonZeroVolume = 1f;

        public static event Action<float> OnVolumeChanged;
        public static event Action OnThemeChanged;

        public static GameMode Mode { get; set; } = GameMode.VsBot;
        public static BotDifficulty Difficulty { get; set; } = BotDifficulty.Medium;
        public static SidePreference PlayerSidePref { get; set; } = SidePreference.Sente;
        public static float InitialTimeSeconds { get; set; } = 600f;
        public static float ByoyomiSeconds { get; set; } = 30f;
        public static bool LoadSavedMatchOnStart { get; set; } = false;

        public static float BgmVolume
        {
            get
            {
                if (cachedBgmVolume < 0f)
                    cachedBgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(BgmVolumePrefKey, 0.8f));
                return cachedBgmVolume;
            }
            set
            {
                cachedBgmVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(BgmVolumePrefKey, cachedBgmVolume);
                PlayerPrefs.Save();
                OnVolumeChanged?.Invoke(cachedBgmVolume);
            }
        }

        public static float SfxVolume
        {
            get
            {
                if (cachedSfxVolume < 0f)
                    cachedSfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumePrefKey, 0.8f));
                return cachedSfxVolume;
            }
            set
            {
                cachedSfxVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(SfxVolumePrefKey, cachedSfxVolume);
                PlayerPrefs.Save();
                OnVolumeChanged?.Invoke(cachedSfxVolume);
            }
        }

        public static int BackgroundIndex
        {
            get => PlayerPrefs.GetInt(BgPrefKey, 0);
            set { PlayerPrefs.SetInt(BgPrefKey, Mathf.Max(0, value)); PlayerPrefs.Save(); OnThemeChanged?.Invoke(); }
        }

        public static int BoardSkinIndex
        {
            get => PlayerPrefs.GetInt(BoardSkinPrefKey, 0);
            set { PlayerPrefs.SetInt(BoardSkinPrefKey, Mathf.Max(0, value)); PlayerPrefs.Save(); OnThemeChanged?.Invoke(); }
        }

        public static int PieceSkinIndex
        {
            get => PlayerPrefs.GetInt(PieceSkinPrefKey, 0);
            set { PlayerPrefs.SetInt(PieceSkinPrefKey, Mathf.Max(0, value)); PlayerPrefs.Save(); OnThemeChanged?.Invoke(); }
        }

        public static float MasterVolume
        {
            get
            {
                if (cachedVolume < 0f)
                {
                    cachedVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePrefKey, 1f));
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
            get => SfxVolume > 0.001f || BgmVolume > 0.001f;
            set
            {
                float target = value ? (lastNonZeroVolume > 0.001f ? lastNonZeroVolume : 0.8f) : 0f;
                BgmVolume = target;
                SfxVolume = target;
            }
        }

        public static PlayerSide ResolvePlayerSide(SidePreference preference) => preference switch
        {
            SidePreference.Sente => PlayerSide.Sente,
            SidePreference.Gote  => PlayerSide.Gote,
            _ => Rng.Next(2) == 0 ? PlayerSide.Sente : PlayerSide.Gote
        };
    }
}