using System;

namespace Shogi.Core
{
    public enum PlayerSide
    {
        Sente, // Người chơi (dưới, đi hướng lên y+)
        Gote   // Đối thủ / Bot (trên, đi hướng xuống y-)
    }

    public enum PieceType
    {
        King,   // 0: Vua (王/玉)
        Rook,   // 1: Xe (飛)
        Bishop, // 2: Tượng (角)
        Gold,   // 3: Tướng Vàng (金)
        Silver, // 4: Tướng Bạc (銀)
        Knight, // 5: Mã (桂)
        Lance,  // 6: Thương (香)
        Pawn    // 7: Tốt (歩)
    }

    [Serializable]
    public struct BoardPos : IEquatable<BoardPos>
    {
        public int x; // Cột: 0 (trái - cột 9) -> 8 (phải - cột 1)
        public int y; // Hàng: 0 (dưới cùng - hàng 九) -> 8 (trên cùng - hàng 一)

        public BoardPos(int x, int y)
        {
            this.x = x;
            this.y = y;
        }

        public bool IsValid() => x >= 0 && x < 9 && y >= 0 && y < 9;
        public bool Equals(BoardPos other) => x == other.x && y == other.y;
        public override bool Equals(object obj) => obj is BoardPos other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(x, y);
        public override string ToString() => $"({x}, {y})";
    }
}