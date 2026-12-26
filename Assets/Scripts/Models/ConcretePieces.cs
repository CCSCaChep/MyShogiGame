using System.Collections.Generic;

namespace Shogi.Core
{
    public sealed class King : Piece
    {
        public override bool CanPromote => false;

        public King(PlayerSide owner) : base(PieceType.King, owner) { }

        public override List<BoardPos> GetRawMoves(ShogiBoard board, BoardPos pos)
        {
            var moves = new List<BoardPos>();
            (int, int)[] offsets =
            {
                (-1,  1), (0,  1), (1,  1),
                (-1,  0),          (1,  0),
                (-1, -1), (0, -1), (1, -1)
            };
            AddStepMoves(board, pos, offsets, moves);
            return moves;
        }
    }

    public sealed class Rook : Piece
    {
        public Rook(PlayerSide owner) : base(PieceType.Rook, owner) { }

        public override List<BoardPos> GetRawMoves(ShogiBoard board, BoardPos pos)
        {
            var moves = new List<BoardPos>();
            (int, int)[] orthoDirs = { (0, 1), (0, -1), (1, 0), (-1, 0) };
            AddSlideMoves(board, pos, orthoDirs, moves);

            // Phong cấp (Long Vương - 龍): thêm 1 ô theo 4 hướng chéo
            if (IsPromoted)
            {
                (int, int)[] diagSteps = { (1, 1), (1, -1), (-1, 1), (-1, -1) };
                AddStepMoves(board, pos, diagSteps, moves);
            }
            return moves;
        }
    }

    public sealed class Bishop : Piece
    {
        public Bishop(PlayerSide owner) : base(PieceType.Bishop, owner) { }

        public override List<BoardPos> GetRawMoves(ShogiBoard board, BoardPos pos)
        {
            var moves = new List<BoardPos>();
            (int, int)[] diagDirs = { (1, 1), (1, -1), (-1, 1), (-1, -1) };
            AddSlideMoves(board, pos, diagDirs, moves);

            // Phong cấp (Long Mã - 馬): thêm 1 ô theo 4 hướng thẳng
            if (IsPromoted)
            {
                (int, int)[] orthoSteps = { (0, 1), (0, -1), (1, 0), (-1, 0) };
                AddStepMoves(board, pos, orthoSteps, moves);
            }
            return moves;
        }
    }

    public sealed class Gold : Piece
    {
        public override bool CanPromote => false;

        public Gold(PlayerSide owner) : base(PieceType.Gold, owner) { }

        public override List<BoardPos> GetRawMoves(ShogiBoard board, BoardPos pos)
        {
            var moves = new List<BoardPos>();
            AddGoldMoves(board, pos, moves);
            return moves;
        }
    }

    public sealed class Silver : Piece
    {
        public Silver(PlayerSide owner) : base(PieceType.Silver, owner) { }

        public override List<BoardPos> GetRawMoves(ShogiBoard board, BoardPos pos)
        {
            var moves = new List<BoardPos>();
            if (IsPromoted)
            {
                AddGoldMoves(board, pos, moves);
                return moves;
            }

            int dir = ForwardDir;
            (int, int)[] offsets =
            {
                (0, dir), (-1, dir), (1, dir), // 3 ô phía trước
                (-1, -dir), (1, -dir)          // 2 ô chéo phía sau
            };
            AddStepMoves(board, pos, offsets, moves);
            return moves;
        }
    }

    public sealed class Knight : Piece
    {
        public Knight(PlayerSide owner) : base(PieceType.Knight, owner) { }

        public override List<BoardPos> GetRawMoves(ShogiBoard board, BoardPos pos)
        {
            var moves = new List<BoardPos>();
            if (IsPromoted)
            {
                AddGoldMoves(board, pos, moves);
                return moves;
            }

            int dir = ForwardDir;
            // Mã Shogi nhảy chữ L về phía trước (vượt qua quân cản)
            (int, int)[] offsets = { (-1, 2 * dir), (1, 2 * dir) };
            AddStepMoves(board, pos, offsets, moves);
            return moves;
        }
    }

    public sealed class Lance : Piece
    {
        public Lance(PlayerSide owner) : base(PieceType.Lance, owner) { }

        public override List<BoardPos> GetRawMoves(ShogiBoard board, BoardPos pos)
        {
            var moves = new List<BoardPos>();
            if (IsPromoted)
            {
                AddGoldMoves(board, pos, moves);
                return moves;
            }

            (int, int)[] forwardDir = { (0, ForwardDir) };
            AddSlideMoves(board, pos, forwardDir, moves);
            return moves;
        }
    }

    public sealed class Pawn : Piece
    {
        public Pawn(PlayerSide owner) : base(PieceType.Pawn, owner) { }

        public override List<BoardPos> GetRawMoves(ShogiBoard board, BoardPos pos)
        {
            var moves = new List<BoardPos>();
            if (IsPromoted)
            {
                AddGoldMoves(board, pos, moves);
                return moves;
            }

            (int, int)[] offsets = { (0, ForwardDir) };
            AddStepMoves(board, pos, offsets, moves);
            return moves;
        }
    }
}