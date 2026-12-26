/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using System.Collections.Generic;
using UnityEngine;
using Shogi.Core;

namespace Shogi.View
{
    /// <summary>
    /// Quản lý hiển thị lưới 9x9, quân cờ, overlay trạng thái và xoay góc nhìn bàn cờ.
    /// </summary>
    public class BoardView : MonoBehaviour
    {
        [Header("Prefabs")]
        [SerializeField] private TileView tilePrefab;
        [SerializeField] private SpriteRenderer piecePrefab;

        [Header("Sprites Mặt Thường (0:King, 1:Rook, 2:Bishop, 3:Gold, 4:Silver, 5:Knight, 6:Lance, 7:Pawn)")]
        [SerializeField] private Sprite[] normalSprites;

        [Header("Sprites Mặt Phong Cấp (6 quân)")]
        [SerializeField] private Sprite promotedRook;
        [SerializeField] private Sprite promotedBishop;
        [SerializeField] private Sprite promotedSilver;
        [SerializeField] private Sprite promotedKnight;
        [SerializeField] private Sprite promotedLance;
        [SerializeField] private Sprite promotedPawn;

        [Header("Overlays")]
        [SerializeField] private Sprite selectOverlay;
        [SerializeField] private Sprite validMoveOverlay;
        [SerializeField] private Sprite slayPieceOverlay;
        [SerializeField] private Sprite checkOverlay;
        [SerializeField] private Sprite lastMoveOverlay;

        [Header("Theme Catalog (Skin Bàn cờ & Quân cờ)")]
        [SerializeField] private ThemeCatalog themeCatalog;
        [SerializeField] private SpriteRenderer boardBackgroundRenderer; // Kéo object nền bàn cờ vào đây
        private ShogiBoard lastRenderedBoard;

        private readonly TileView[,] tiles = new TileView[9, 9];
        private readonly SpriteRenderer[,] pieceViews = new SpriteRenderer[9, 9];
        private SpriteRenderer checkMarker;
        private SpriteRenderer lastMoveFromMarker;
        private SpriteRenderer lastMoveToMarker;

        private bool isFlipped;
        private BoardPos? lastCheckKingPos;
        private BoardPos? lastMoveFromPos;
        private BoardPos? lastMoveToPos;
        private void OnEnable()
        {
            GameConfig.OnThemeChanged += HandleThemeChanged;
        }

        private void OnDisable()
        {
            GameConfig.OnThemeChanged -= HandleThemeChanged;
        }

        private void Start()
        {
            ApplyCurrentTheme();
        }                

        private void HandleThemeChanged()
        {
            ApplyCurrentTheme();
            if (lastRenderedBoard != null)
                RenderBoard(lastRenderedBoard);
        }

        public void ApplyCurrentTheme()
        {
            if (themeCatalog == null) return;

            // 1. Đổi Skin bàn cờ
            if (boardBackgroundRenderer != null && themeCatalog.boardSkins != null && themeCatalog.boardSkins.Length > 0)
           {
                int boardIdx = Mathf.Clamp(GameConfig.BoardSkinIndex, 0, themeCatalog.boardSkins.Length - 1);
                BoardSkinEntry boardEntry = themeCatalog.boardSkins[boardIdx];
                if (boardEntry.boardSprite != null) boardBackgroundRenderer.sprite = boardEntry.boardSprite;
                boardBackgroundRenderer.color = boardEntry.tint;
            }
        }

        public void CreateGrid(System.Action<BoardPos> onTileClicked)
        {
            for (int x = 0; x < 9; x++)
            {
                for (int y = 0; y < 9; y++)
                {
                    Vector3 worldPos = GridToWorld(new BoardPos(x, y));
                    TileView tile = Instantiate(tilePrefab, worldPos, Quaternion.identity, transform);
                    tile.name = $"Tile_{x}_{y}";
                    tile.Init(new BoardPos(x, y), onTileClicked);
                    tiles[x, y] = tile;
                }
            }

            checkMarker = CreateMarker("CheckMarker", checkOverlay, sortingOrder: 1);
            lastMoveFromMarker = CreateMarker("LastMoveFrom", lastMoveOverlay, sortingOrder: 1);
            lastMoveToMarker = CreateMarker("LastMoveTo", lastMoveOverlay, sortingOrder: 1);
        }

        private SpriteRenderer CreateMarker(string objName, Sprite sprite, int sortingOrder)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.enabled = false;
            return sr;
        }

        public void SetFlipped(bool flipped)
        {
            if (isFlipped == flipped) return;
            isFlipped = flipped;

            for (int x = 0; x < 9; x++)
            {
                for (int y = 0; y < 9; y++)
                {
                    if (tiles[x, y] != null)
                        tiles[x, y].transform.position = GridToWorld(new BoardPos(x, y));
                }
            }

            UpdateCheckMarkerPosition();
            UpdateLastMoveMarkerPositions();
        }

        public void RenderBoard(ShogiBoard board)
        {
            lastRenderedBoard = board;
            for (int x = 0; x < 9; x++)
            {
                for (int y = 0; y < 9; y++)
                {
                    if (pieceViews[x, y] != null) Destroy(pieceViews[x, y].gameObject);

                    Piece piece = board.GetPiece(new BoardPos(x, y));
                    if (piece == null) continue;

                    SpriteRenderer sr = Instantiate(piecePrefab, GridToWorld(new BoardPos(x, y)), Quaternion.identity, transform);
                    sr.sprite = GetPieceSprite(piece.Type, piece.IsPromoted);

                    bool faceDown = isFlipped
                        ? piece.Owner == PlayerSide.Sente
                        : piece.Owner == PlayerSide.Gote;
                    sr.transform.rotation = faceDown ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity;
                    pieceViews[x, y] = sr;
                }
            }
        }

        public void SetCheckHighlight(BoardPos? kingPos)
        {
            lastCheckKingPos = kingPos;
            UpdateCheckMarkerPosition();
        }

        public void SetLastMoveHighlight(BoardPos? from, BoardPos? to)
        {
            lastMoveFromPos = from;
            lastMoveToPos = to;
            UpdateLastMoveMarkerPositions();
        }

        private void UpdateCheckMarkerPosition()
        {
            if (checkMarker == null) return;
            bool show = lastCheckKingPos.HasValue && checkOverlay != null;
            checkMarker.enabled = show;
            if (show) checkMarker.transform.position = GridToWorld(lastCheckKingPos.Value);
        }

        private void UpdateLastMoveMarkerPositions()
        {
            if (lastMoveFromMarker != null)
            {
                bool showFrom = lastMoveFromPos.HasValue && lastMoveOverlay != null;
                lastMoveFromMarker.enabled = showFrom;
                if (showFrom) lastMoveFromMarker.transform.position = GridToWorld(lastMoveFromPos.Value);
            }
            if (lastMoveToMarker != null)
            {
                bool showTo = lastMoveToPos.HasValue && lastMoveOverlay != null;
                lastMoveToMarker.enabled = showTo;
                if (showTo) lastMoveToMarker.transform.position = GridToWorld(lastMoveToPos.Value);
            }
        }

        public Sprite GetPieceSprite(PieceType type, bool isPromoted)
        {
            PieceSkinEntry activeSkin = null;
            if (themeCatalog != null && themeCatalog.pieceSkins != null && themeCatalog.pieceSkins.Length > 0)
            {
                int pieceIdx = Mathf.Clamp(GameConfig.PieceSkinIndex, 0, themeCatalog.pieceSkins.Length - 1);
                activeSkin = themeCatalog.pieceSkins[pieceIdx];
            }

            if (isPromoted)
            {
                Sprite promoted = type switch
                {
                    PieceType.Rook   => activeSkin != null && activeSkin.promotedRook != null ? activeSkin.promotedRook : promotedRook,
                    PieceType.Bishop => activeSkin != null && activeSkin.promotedBishop != null ? activeSkin.promotedBishop : promotedBishop,
                    PieceType.Silver => activeSkin != null && activeSkin.promotedSilver != null ? activeSkin.promotedSilver : promotedSilver,
                    PieceType.Knight => activeSkin != null && activeSkin.promotedKnight != null ? activeSkin.promotedKnight : promotedKnight,
                    PieceType.Lance  => activeSkin != null && activeSkin.promotedLance != null ? activeSkin.promotedLance : promotedLance,
                    PieceType.Pawn   => activeSkin != null && activeSkin.promotedPawn != null ? activeSkin.promotedPawn : promotedPawn,
                    _ => null
                };
                if (promoted != null) return promoted;
            }

            int index = (int)type;
            if (activeSkin != null && activeSkin.normalSprites != null && index >= 0 && index < activeSkin.normalSprites.Length && activeSkin.normalSprites[index] != null)
                return activeSkin.normalSprites[index];

            if (normalSprites != null && index >= 0 && index < normalSprites.Length)
                return normalSprites[index];

            return null;
        }

        public void HighlightSelection(BoardPos selected, List<BoardPos> validMoves)
        {
            HighlightSelection(selected, validMoves, null);
        }

        public void HighlightSelection(BoardPos selected, List<BoardPos> quietMoves, List<BoardPos> captureMoves)
        {
            ClearAllHighlights();
            tiles[selected.x, selected.y].SetOverlay(selectOverlay);

            if (quietMoves != null)
            {
                foreach (BoardPos pos in quietMoves)
                    tiles[pos.x, pos.y].SetOverlay(validMoveOverlay);
            }

            if (captureMoves != null)
            {
                Sprite capSprite = slayPieceOverlay != null ? slayPieceOverlay : validMoveOverlay;
                foreach (BoardPos pos in captureMoves)
                    tiles[pos.x, pos.y].SetOverlay(capSprite);
            }
        }

        public void HighlightDrops(List<BoardPos> validDrops)
        {
            ClearAllHighlights();
            foreach (BoardPos pos in validDrops)
                tiles[pos.x, pos.y].SetOverlay(validMoveOverlay);
        }

        public void ClearAllHighlights()
        {
            for (int x = 0; x < 9; x++)
                for (int y = 0; y < 9; y++)
                    tiles[x, y].ClearOverlay();
        }

        private Vector3 GridToWorld(BoardPos pos)
        {
            int displayX = isFlipped ? (8 - pos.x) : pos.x;
            int displayY = isFlipped ? (8 - pos.y) : pos.y;
            return new Vector3(displayX - 4f, displayY - 4f, 0f);
        }
    }
}