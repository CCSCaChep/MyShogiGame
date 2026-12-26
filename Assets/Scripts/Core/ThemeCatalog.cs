/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using System;
using UnityEngine;

namespace Shogi.Core
{
    [Serializable]
    public sealed class BackgroundEntry
    {
        public string displayName = "Classic";
        public Sprite menuBackground;
        public Color dimColor = new Color(0.55f, 0.48f, 0.36f, 1f);
    }

    [Serializable]
    public sealed class BoardSkinEntry
    {
        public string displayName = "Kaya Wood";
        public Sprite boardSprite;
        public Color tint = Color.white;
    }

    [Serializable]
    public sealed class PieceSkinEntry
    {
        public string displayName = "Classic Kanji";
        [Tooltip("Đúng 8 sprite: 0:King, 1:Rook, 2:Bishop, 3:Gold, 4:Silver, 5:Knight, 6:Lance, 7:Pawn")]
        public Sprite[] normalSprites = new Sprite[8];
        public Sprite promotedRook;
        public Sprite promotedBishop;
        public Sprite promotedSilver;
        public Sprite promotedKnight;
        public Sprite promotedLance;
        public Sprite promotedPawn;
    }

    /// <summary>
    /// Kho lưu trữ tập trung Background, Skin bàn cờ và Skin quân cờ.
    /// Tạo asset qua: chuột phải Project -> Create -> Shogi -> Theme Catalog.
    /// </summary>
    [CreateAssetMenu(fileName = "GameThemeCatalog", menuName = "Shogi/Theme Catalog")]
    public sealed class ThemeCatalog : ScriptableObject
    {
        public BackgroundEntry[] backgrounds;
        public BoardSkinEntry[] boardSkins;
        public PieceSkinEntry[] pieceSkins;
    }
}