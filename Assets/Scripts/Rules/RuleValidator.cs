using System.Collections.Generic;

namespace Shogi.Core
{
    public class RuleValidator
    {
        private static readonly PieceType[] DroppableTypes =
        {
            PieceType.Rook, PieceType.Bishop, PieceType.Gold,
            PieceType.Silver, PieceType.Knight, PieceType.Lance, PieceType.Pawn
        };

        public static PlayerSide OpponentOf(PlayerSide side) =>
            (side == PlayerSide.Sente) ? PlayerSide.Gote : PlayerSide.Sente;

        /// <summary>
        /// Trả về danh sách nước đi hợp lệ (đã lọc các nước tự làm Vua phe mình bị chiếu).
        /// </summary>
        public List<BoardPos> GetLegalMoves(ShogiBoard board, BoardPos from)
        {
            Piece piece = board.GetPiece(from);
            if (piece == null) return new List<BoardPos>();

            var legalMoves = new List<BoardPos>();
            foreach (BoardPos to in piece.GetRawMoves(board, from))
            {
                if (!WouldLeaveKingInCheck(board, from, to, piece.Owner))
                    legalMoves.Add(to);
            }
            return legalMoves;
        }

        public List<BoardPos> GetLegalDropMoves(ShogiBoard board, PieceType type, PlayerSide side, Komadai komadai)
        {
            var drops = new List<BoardPos>();
            if (type == PieceType.King || komadai.GetCount(type) <= 0) return drops;

            for (int x = 0; x < 9; x++)
            {
                for (int y = 0; y < 9; y++)
                {
                    BoardPos pos = new BoardPos(x, y);
                    if (CanDrop(board, type, pos, side, komadai))
                        drops.Add(pos);
                }
            }
            return drops;
        }

        public bool CanDrop(ShogiBoard board, PieceType type, BoardPos to, PlayerSide side, Komadai komadai)
        {
            if (!CanDropBasic(board, type, to, side, komadai)) return false;

            // Luật Uchifuzume: cấm thả Tốt để chiếu hết ngay lập tức
            if (type == PieceType.Pawn && IsUchifuzume(board, to, side)) return false;

            return true;
        }

        private bool CanDropBasic(ShogiBoard board, PieceType type, BoardPos to, PlayerSide side, Komadai komadai)
        {
            if (type == PieceType.King || komadai.GetCount(type) <= 0) return false;
            if (!to.IsValid() || !board.IsEmpty(to)) return false;
            if (IsDeadEndSquare(type, to, side)) return false;
            if (type == PieceType.Pawn && HasUnpromotedPawnInColumn(board, to.x, side)) return false;
            if (WouldDropLeaveKingInCheck(board, type, to, side)) return false;

            return true;
        }

        public bool IsInCheck(ShogiBoard board, PlayerSide side)
        {
            BoardPos? kingPos = board.FindKing(side);
            if (!kingPos.HasValue) return false;

            PlayerSide enemy = OpponentOf(side);
            foreach (var (pos, piece) in board.GetPiecesOfSide(enemy))
            {
                if (piece.GetRawMoves(board, pos).Contains(kingPos.Value))
                    return true;
            }
            return false;
        }

        public bool WouldLeaveKingInCheck(ShogiBoard board, BoardPos from, BoardPos to, PlayerSide side)
        {
            Piece movingPiece = board.GetPiece(from);
            if (movingPiece == null) return false;

            Piece capturedPiece = board.GetPiece(to);
            board.SetPiece(to, movingPiece);
            board.SetPiece(from, null);

            bool inCheck = IsInCheck(board, side);

            board.SetPiece(from, movingPiece);
            board.SetPiece(to, capturedPiece);
            return inCheck;
        }

        public bool WouldDropLeaveKingInCheck(ShogiBoard board, PieceType type, BoardPos to, PlayerSide side)
        {
            Piece tempPiece = PieceFactory.Create(type, side);
            board.SetPiece(to, tempPiece);

            bool inCheck = IsInCheck(board, side);

            board.SetPiece(to, null);
            return inCheck;
        }

        public bool IsUchifuzume(ShogiBoard board, BoardPos pawnDropPos, PlayerSide attackerSide)
        {
            PlayerSide defender = OpponentOf(attackerSide);
            BoardPos? defenderKing = board.FindKing(defender);
            if (!defenderKing.HasValue) return false;

            int dir = (attackerSide == PlayerSide.Sente) ? 1 : -1;
            if (pawnDropPos.x != defenderKing.Value.x || pawnDropPos.y + dir != defenderKing.Value.y)
                return false;

            // Tốt chiếu ở khoảng cách 1 ô nên không thể thả quân để chắn; chỉ cần kiểm tra nước đi trên bàn
            Piece tempPawn = PieceFactory.Create(PieceType.Pawn, attackerSide);
            board.SetPiece(pawnDropPos, tempPawn);

            bool defenderCanEscape = HasAnyLegalBoardMove(board, defender);

            board.SetPiece(pawnDropPos, null);
            return !defenderCanEscape;
        }

        public bool HasAnyLegalBoardMove(ShogiBoard board, PlayerSide side)
        {
            foreach (var (pos, _) in board.GetPiecesOfSide(side))
            {
                if (GetLegalMoves(board, pos).Count > 0)
                    return true;
            }
            return false;
        }

        public bool HasAnyLegalDropMove(ShogiBoard board, PlayerSide side, Komadai komadai)
        {
            foreach (PieceType type in DroppableTypes)
            {
                if (komadai.GetCount(type) <= 0) continue;

                for (int x = 0; x < 9; x++)
                {
                    for (int y = 0; y < 9; y++)
                    {
                        if (CanDrop(board, type, new BoardPos(x, y), side, komadai))
                            return true;
                    }
                }
            }
            return false;
        }

        public bool HasAnyLegalAction(ShogiBoard board, PlayerSide side, Komadai komadai)
        {
            return HasAnyLegalBoardMove(board, side) || HasAnyLegalDropMove(board, side, komadai);
        }

        public bool IsCheckmate(ShogiBoard board, PlayerSide side, Komadai komadai)
        {
            return IsInCheck(board, side) && !HasAnyLegalAction(board, side, komadai);
        }

        public bool IsDeadEndSquare(PieceType type, BoardPos pos, PlayerSide side)
        {
            int lastRank = (side == PlayerSide.Sente) ? 8 : 0;
            int secondLastRank = (side == PlayerSide.Sente) ? 7 : 1;

            return type switch
            {
                PieceType.Pawn or PieceType.Lance => pos.y == lastRank,
                PieceType.Knight => pos.y == lastRank || pos.y == secondLastRank,
                _ => false
            };
        }

        public bool IsInPromotionZone(BoardPos pos, PlayerSide side)
        {
            return (side == PlayerSide.Sente) ? pos.y >= 6 : pos.y <= 2;
        }

        public bool CanPromoteMove(Piece piece, BoardPos from, BoardPos to)
        {
            if (piece == null || !piece.CanPromote || piece.IsPromoted) return false;
            return IsInPromotionZone(from, piece.Owner) || IsInPromotionZone(to, piece.Owner);
        }

        public bool MustPromoteMove(Piece piece, BoardPos from, BoardPos to)
        {
            return CanPromoteMove(piece, from, to) && IsDeadEndSquare(piece.Type, to, piece.Owner);
        }

        private bool HasUnpromotedPawnInColumn(ShogiBoard board, int columnX, PlayerSide side)
        {
            for (int y = 0; y < 9; y++)
            {
                Piece piece = board.GetPiece(new BoardPos(columnX, y));
                if (piece != null && piece.Owner == side && piece.Type == PieceType.Pawn && !piece.IsPromoted)
                    return true;
            }
            return false;
        }
    }
}