/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

namespace Shogi.Core
{
    /// <summary>
    /// Đóng gói một nước di chuyển hoặc thả quân Shogi để hỗ trợ Undo và ghi Kifu.
    /// </summary>
    public sealed class MoveCommand : ICommand
    {
        public BoardPos? From { get; }
        public BoardPos To { get; }
        public PlayerSide Mover { get; }
        public PieceType MovedPieceType { get; }
        public bool IsDrop { get; }
        public bool Promoted { get; }

        public Piece CapturedPiece { get; }
        public PlayerSide CapturedOriginalOwner { get; }
        public bool CapturedWasPromoted { get; }

        private MoveCommand(
            BoardPos? from,
            BoardPos to,
            PlayerSide mover,
            PieceType movedPieceType,
            bool isDrop,
            bool promoted,
            Piece capturedPiece,
            PlayerSide capturedOriginalOwner,
            bool capturedWasPromoted)
        {
            From = from;
            To = to;
            Mover = mover;
            MovedPieceType = movedPieceType;
            IsDrop = isDrop;
            Promoted = promoted;
            CapturedPiece = capturedPiece;
            CapturedOriginalOwner = capturedOriginalOwner;
            CapturedWasPromoted = capturedWasPromoted;
        }

        public static MoveCommand CreateBoardMove(
            BoardPos from, BoardPos to, PlayerSide mover, PieceType movedPieceType,
            bool promoted, Piece capturedPiece, PlayerSide capturedOriginalOwner, bool capturedWasPromoted)
        {
            return new MoveCommand(
                from, to, mover, movedPieceType, false, promoted,
                capturedPiece, capturedOriginalOwner, capturedWasPromoted);
        }

        public static MoveCommand CreateDrop(BoardPos to, PlayerSide mover, PieceType droppedType)
        {
            return new MoveCommand(null, to, mover, droppedType, true, false, null, mover, false);
        }

        public void Undo(ShogiBoard board, Komadai senteHand, Komadai goteHand)
        {
            Komadai moverHand = Mover == PlayerSide.Sente ? senteHand : goteHand;

            if (IsDrop)
            {
                board.SetPiece(To, null);
                moverHand.AddPiece(MovedPieceType);
                return;
            }

            Piece movedPiece = board.GetPiece(To);
            if (movedPiece != null && Promoted) movedPiece.Demote();
            board.SetPiece(From.Value, movedPiece);

            if (CapturedPiece != null)
            {
                moverHand.RemovePiece(CapturedPiece.Type);
                CapturedPiece.ChangeOwner(CapturedOriginalOwner);
                if (CapturedWasPromoted) CapturedPiece.Promote();
                board.SetPiece(To, CapturedPiece);
            }
            else
            {
                board.SetPiece(To, null);
            }
        }

        public string ToKifuString(int moveNumber)
        {
            string sideTag = Mover == PlayerSide.Sente ? "S" : "G";
            int toFile = 9 - To.x;
            int toRank = 9 - To.y;

            if (IsDrop)
                return $"{moveNumber}. [{sideTag}] {MovedPieceType}*{toFile}{toRank}";

            int fromFile = 9 - From.Value.x;
            int fromRank = 9 - From.Value.y;
            return $"{moveNumber}. [{sideTag}] {MovedPieceType} {fromFile}{fromRank}-{toFile}{toRank}{(Promoted ? "+" : "")}";
        }
    }
}