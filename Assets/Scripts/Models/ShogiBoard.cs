using System.Collections.Generic;

namespace Shogi.Core
{
    public class ShogiBoard
    {
        private readonly Piece[,] grid = new Piece[9, 9];

        public Piece GetPiece(BoardPos pos) => pos.IsValid() ? grid[pos.x, pos.y] : null;

        public void SetPiece(BoardPos pos, Piece piece)
        {
            if (pos.IsValid()) grid[pos.x, pos.y] = piece;
        }

        public bool IsEmpty(BoardPos pos) => GetPiece(pos) == null;
        public bool IsAlly(BoardPos pos, PlayerSide side) => GetPiece(pos)?.Owner == side;

        public bool IsEnemy(BoardPos pos, PlayerSide side)
        {
            Piece p = GetPiece(pos);
            return p != null && p.Owner != side;
        }

        public Piece MovePiece(BoardPos from, BoardPos to)
        {
            Piece movingPiece = GetPiece(from);
            Piece capturedPiece = GetPiece(to);

            SetPiece(to, movingPiece);
            SetPiece(from, null);
            return capturedPiece;
        }

        public BoardPos? FindKing(PlayerSide side)
        {
            for (int x = 0; x < 9; x++)
            {
                for (int y = 0; y < 9; y++)
                {
                    Piece piece = grid[x, y];
                    if (piece != null && piece.Owner == side && piece.Type == PieceType.King)
                        return new BoardPos(x, y);
                }
            }
            return null;
        }

        public List<(BoardPos pos, Piece piece)> GetPiecesOfSide(PlayerSide side)
        {
            var result = new List<(BoardPos, Piece)>();
            for (int x = 0; x < 9; x++)
            {
                for (int y = 0; y < 9; y++)
                {
                    Piece piece = grid[x, y];
                    if (piece != null && piece.Owner == side)
                        result.Add((new BoardPos(x, y), piece));
                }
            }
            return result;
        }

        public void Clear()
        {
            for (int x = 0; x < 9; x++)
                for (int y = 0; y < 9; y++)
                    grid[x, y] = null;
        }

        public void SetupStandardBoard()
        {
            Clear();

            SetupBackRank(0, PlayerSide.Sente);
            SetupBackRank(8, PlayerSide.Gote);

            // Hàng 2 (y=1): Sente có Tượng ở cột 8 (x=1), Xe ở cột 2 (x=7)
            SetPiece(new BoardPos(1, 1), PieceFactory.Create(PieceType.Bishop, PlayerSide.Sente));
            SetPiece(new BoardPos(7, 1), PieceFactory.Create(PieceType.Rook, PlayerSide.Sente));

            // Hàng 8 (y=7): Gote có Xe ở cột 8 (x=1), Tượng ở cột 2 (x=7)
            SetPiece(new BoardPos(1, 7), PieceFactory.Create(PieceType.Rook, PlayerSide.Gote));
            SetPiece(new BoardPos(7, 7), PieceFactory.Create(PieceType.Bishop, PlayerSide.Gote));

            // 18 quân Tốt ở hàng y=2 và y=6
            for (int x = 0; x < 9; x++)
            {
                SetPiece(new BoardPos(x, 2), PieceFactory.Create(PieceType.Pawn, PlayerSide.Sente));
                SetPiece(new BoardPos(x, 6), PieceFactory.Create(PieceType.Pawn, PlayerSide.Gote));
            }
        }

        private void SetupBackRank(int y, PlayerSide side)
        {
            PieceType[] backRank =
            {
                PieceType.Lance, PieceType.Knight, PieceType.Silver, PieceType.Gold,
                PieceType.King,
                PieceType.Gold, PieceType.Silver, PieceType.Knight, PieceType.Lance
            };

            for (int x = 0; x < 9; x++)
            {
                SetPiece(new BoardPos(x, y), PieceFactory.Create(backRank[x], side));
            }
        }
        public ShogiBoard Clone()
        {
            var copy = new ShogiBoard();
            for (int x = 0; x < 9; x++)
            {
                for (int y = 0; y < 9; y++)
                {
                    Piece p = grid[x, y];
                    if (p == null) continue;

                    Piece clonedPiece = PieceFactory.Create(p.Type, p.Owner);
                    if (p.IsPromoted) clonedPiece.Promote();
                    copy.grid[x, y] = clonedPiece;
                }
            }
            return copy;
        }
    }
}