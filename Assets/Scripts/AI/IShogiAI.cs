/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

namespace Shogi.Core
{
    public struct BotMove
    {
        public bool IsDrop;
        public BoardPos From;
        public BoardPos To;
        public PieceType PieceType;
        public bool Promote;

        public static BotMove Board(BoardPos from, BoardPos to, PieceType type, bool promote) =>
            new BotMove { IsDrop = false, From = from, To = to, PieceType = type, Promote = promote };

        public static BotMove Drop(BoardPos to, PieceType type) =>
            new BotMove { IsDrop = true, To = to, PieceType = type, Promote = false };
    }

    /// <summary>
    /// Hợp đồng chiến lược cho các bộ máy AI chơi cờ Shogi (Strategy Pattern).
    /// </summary>
    public interface IShogiAI
    {
        BotMove? ChooseMove(
            ShogiBoard liveBoard,
            Komadai liveBotHand,
            Komadai liveOppHand,
            PlayerSide botSide,
            RuleValidator validator,
            BotDifficulty difficulty);
    }
}