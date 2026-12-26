using System.Collections.Generic;

namespace Shogi.Core
{
    /// <summary>
    /// Lớp trừu tượng gốc đại diện cho mọi quân cờ Shogi.
    /// </summary>
    public abstract class Piece
    {
        public PlayerSide Owner { get; private set; }
        public PieceType Type { get; protected set; }
        public bool IsPromoted { get; private set; }

        /// <summary>
        /// Quân có thể phong cấp hay không (Vua và Tướng Vàng ghi đè thành false).
        /// </summary>
        public virtual bool CanPromote => true;

        /// <summary>
        /// Hướng tiến về phía đối thủ: Sente (+1), Gote (-1).
        /// </summary>
        protected int ForwardDir => Owner == PlayerSide.Sente ? 1 : -1;

        protected Piece(PieceType type, PlayerSide owner)
        {
            Type = type;
            Owner = owner;
            IsPromoted = false;
        }

        public void Promote()
        {
            if (CanPromote) IsPromoted = true;
        }

        public void Demote()
        {
            IsPromoted = false;
        }

        public void ChangeOwner(PlayerSide newOwner)
        {
            Owner = newOwner;
            IsPromoted = false; // Quân bị bắt luôn trở về mặt chưa phong cấp
        }

        /// <summary>
        /// Tính danh sách các ô đi cơ bản theo luật di chuyển của từng loại quân.
        /// </summary>
        public abstract List<BoardPos> GetRawMoves(ShogiBoard board, BoardPos currentPos);

        // --- CÁC HÀM HỖ TRỢ DÙNG CHUNG (TÁI SỬ DỤNG CHO CÁC LỚP CON) ---

        /// <summary>
        /// Thêm các nước đi từng bước (1 ô) theo danh sách độ lệch (dx, dy).
        /// </summary>
        protected void AddStepMoves(ShogiBoard board, BoardPos from, (int dx, int dy)[] offsets, List<BoardPos> moves)
        {
            foreach (var (dx, dy) in offsets)
            {
                BoardPos target = new BoardPos(from.x + dx, from.y + dy);
                if (target.IsValid() && !board.IsAlly(target, Owner))
                {
                    moves.Add(target);
                }
            }
        }

        /// <summary>
        /// Thêm các nước đi trượt nhiều ô (Xe, Tượng, Thương), dừng khi chạm biên hoặc chạm quân.
        /// </summary>
        protected void AddSlideMoves(ShogiBoard board, BoardPos from, (int dx, int dy)[] directions, List<BoardPos> moves)
        {
            foreach (var (dx, dy) in directions)
            {
                int nx = from.x + dx;
                int ny = from.y + dy;

                while (true)
                {
                    BoardPos target = new BoardPos(nx, ny);
                    if (!target.IsValid()) break;

                    if (board.IsEmpty(target))
                    {
                        moves.Add(target);
                    }
                    else
                    {
                        // Nếu là quân địch thì ăn được rồi dừng; nếu quân mình thì dừng ngay
                        if (board.IsEnemy(target, Owner))
                        {
                            moves.Add(target);
                        }
                        break;
                    }

                    nx += dx;
                    ny += dy;
                }
            }
        }

        /// <summary>
        /// Nước đi chuẩn của Tướng Vàng (dùng chung cho Gold và 4 quân phong cấp: Silver, Knight, Lance, Pawn).
        /// </summary>
        protected void AddGoldMoves(ShogiBoard board, BoardPos from, List<BoardPos> moves)
        {
            int dir = ForwardDir;
            (int, int)[] goldOffsets =
            {
                (0, dir), (-1, dir), (1, dir), // 3 ô phía trước
                (-1, 0),  (1, 0),              // Trái, phải
                (0, -dir)                      // 1 ô thẳng phía sau
            };
            AddStepMoves(board, from, goldOffsets, moves);
        }
    }
}