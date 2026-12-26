/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using System.Collections.Generic;
using System.Text;

namespace Shogi.Core
{
    /// <summary>
    /// Theo dõi chữ ký thế cờ để phát hiện luật hòa lặp 4 lần (Sennichite) và đồng bộ Undo.
    /// </summary>
    public sealed class RepetitionTracker
    {
        private static readonly PieceType[] HandOrder =
        {
            PieceType.Rook, PieceType.Bishop, PieceType.Gold,
            PieceType.Silver, PieceType.Knight, PieceType.Lance, PieceType.Pawn
        };

        private readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        private readonly Stack<string> keyHistory = new Stack<string>();

        public void Reset()
        {
            counts.Clear();
            keyHistory.Clear();
        }

        public int Record(ShogiBoard board, Komadai senteHand, Komadai goteHand, PlayerSide sideToMove)
        {
            string key = BuildPositionKey(board, senteHand, goteHand, sideToMove);
            keyHistory.Push(key);
            int nextCount = counts.TryGetValue(key, out int existing) ? existing + 1 : 1;
            counts[key] = nextCount;
            return nextCount;
        }

        public void UndoLast()
        {
            if (keyHistory.Count <= 1) return;
            string removed = keyHistory.Pop();
            if (!counts.TryGetValue(removed, out int existing)) return;

            if (existing <= 1) counts.Remove(removed);
            else counts[removed] = existing - 1;
        }

        private static string BuildPositionKey(ShogiBoard board, Komadai senteHand, Komadai goteHand, PlayerSide turn)
        {
            var sb = new StringBuilder(128);
            sb.Append(turn == PlayerSide.Sente ? 'S' : 'G').Append('|');

            for (int y = 0; y < 9; y++)
            {
                for (int x = 0; x < 9; x++)
                {
                    Piece piece = board.GetPiece(new BoardPos(x, y));
                    if (piece == null)
                    {
                        sb.Append('.');
                    }
                    else
                    {
                        sb.Append(piece.Owner == PlayerSide.Sente ? 's' : 'g')
                          .Append((int)piece.Type)
                          .Append(piece.IsPromoted ? '+' : '-');
                    }
                }
            }

            sb.Append('|');
            foreach (PieceType t in HandOrder) sb.Append(senteHand.GetCount(t)).Append(',');
            sb.Append('|');
            foreach (PieceType t in HandOrder) sb.Append(goteHand.GetCount(t)).Append(',');
            return sb.ToString();
        }
    }
}