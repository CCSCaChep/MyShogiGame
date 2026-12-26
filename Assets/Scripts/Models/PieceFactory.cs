using System;

namespace Shogi.Core
{
    public static class PieceFactory
    {
        public static Piece Create(PieceType type, PlayerSide owner)
        {
            return type switch
            {
                PieceType.King   => new King(owner),
                PieceType.Rook   => new Rook(owner),
                PieceType.Bishop => new Bishop(owner),
                PieceType.Gold   => new Gold(owner),
                PieceType.Silver => new Silver(owner),
                PieceType.Knight => new Knight(owner),
                PieceType.Lance  => new Lance(owner),
                PieceType.Pawn   => new Pawn(owner),
                _ => throw new ArgumentOutOfRangeException(nameof(type), $"Loại quân không hợp lệ: {type}")
            };
        }
    }
}