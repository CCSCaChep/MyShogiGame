/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Shogi.Core;

namespace Shogi.UI
{
    /// <summary>
    /// Điều phối hộp thoại chọn Background, Skin bàn cờ và Skin quân cờ từ ThemeCatalog.
    /// </summary>
    public sealed class SkinPanelController : MonoBehaviour
    {
        [SerializeField] private ThemeCatalog catalog;
        [SerializeField] private Image menuBackgroundImage;

        [Header("Background Row")]
        [SerializeField] private Button bgPrevButton;
        [SerializeField] private Button bgNextButton;
        [SerializeField] private TextMeshProUGUI bgNameText;

        [Header("Board Skin Row")]
        [SerializeField] private Button boardPrevButton;
        [SerializeField] private Button boardNextButton;
        [SerializeField] private TextMeshProUGUI boardNameText;

        [Header("Piece Skin Row")]
        [SerializeField] private Button piecePrevButton;
        [SerializeField] private Button pieceNextButton;
        [SerializeField] private TextMeshProUGUI pieceNameText;

        private void Start()
        {
            if (bgPrevButton != null) bgPrevButton.onClick.AddListener(() => CycleBg(-1));
            if (bgNextButton != null) bgNextButton.onClick.AddListener(() => CycleBg(1));

            if (boardPrevButton != null) boardPrevButton.onClick.AddListener(() => CycleBoard(-1));
            if (boardNextButton != null) boardNextButton.onClick.AddListener(() => CycleBoard(1));

            if (piecePrevButton != null) piecePrevButton.onClick.AddListener(() => CyclePiece(-1));
            if (pieceNextButton != null) pieceNextButton.onClick.AddListener(() => CyclePiece(1));

            RefreshAll();
        }

        private void CycleBg(int delta)
        {
            int len = catalog != null && catalog.backgrounds != null ? catalog.backgrounds.Length : 0;
            if (len == 0) return;
            GameConfig.BackgroundIndex = (GameConfig.BackgroundIndex + delta + len) % len;
            RefreshAll();
        }

        private void CycleBoard(int delta)
        {
            int len = catalog != null && catalog.boardSkins != null ? catalog.boardSkins.Length : 0;
            if (len == 0) return;
            GameConfig.BoardSkinIndex = (GameConfig.BoardSkinIndex + delta + len) % len;
            RefreshAll();
        }

        private void CyclePiece(int delta)
        {
            int len = catalog != null && catalog.pieceSkins != null ? catalog.pieceSkins.Length : 0;
            if (len == 0) return;
            GameConfig.PieceSkinIndex = (GameConfig.PieceSkinIndex + delta + len) % len;
            RefreshAll();
        }

        private void RefreshAll()
        {
            if (catalog == null) return;

            if (catalog.backgrounds != null && catalog.backgrounds.Length > 0)
            {
                int i = Mathf.Clamp(GameConfig.BackgroundIndex, 0, catalog.backgrounds.Length - 1);
                var entry = catalog.backgrounds[i];
                if (bgNameText != null) bgNameText.text = entry.displayName;
                if (menuBackgroundImage != null)
                {
                    if (entry.menuBackground != null) menuBackgroundImage.sprite = entry.menuBackground;
                    menuBackgroundImage.color = entry.dimColor;
                }
            }

            if (catalog.boardSkins != null && catalog.boardSkins.Length > 0)
            {
                int i = Mathf.Clamp(GameConfig.BoardSkinIndex, 0, catalog.boardSkins.Length - 1);
                if (boardNameText != null) boardNameText.text = catalog.boardSkins[i].displayName;
            }

            if (catalog.pieceSkins != null && catalog.pieceSkins.Length > 0)
            {
                int i = Mathf.Clamp(GameConfig.PieceSkinIndex, 0, catalog.pieceSkins.Length - 1);
                if (pieceNameText != null) pieceNameText.text = catalog.pieceSkins[i].displayName;
            }
        }
    }
}