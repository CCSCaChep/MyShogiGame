/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

namespace Shogi.Core
{
    /// <summary>
    /// Giao diện lệnh theo Command Pattern hỗ trợ hoàn tác và xuất ký hiệu Kifu.
    /// </summary>
    public interface ICommand
    {
        void Undo(ShogiBoard board, Komadai senteHand, Komadai goteHand);
        string ToKifuString(int moveNumber);
    }
}