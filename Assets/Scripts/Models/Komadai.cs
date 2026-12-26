using System;
using System.Collections.Generic;

namespace Shogi.Core
{
    /// <summary>
    /// Quản lý kho quân đã bắt (Mochigoma) của một bên (thuần C#, không phụ thuộc Unity).
    /// </summary>
    public class Komadai
    {
        public PlayerSide Owner { get; }
        private readonly Dictionary<PieceType, int> hand = new Dictionary<PieceType, int>();

        // Observer Pattern: phát sự kiện (Loại quân, Số lượng mới) mỗi khi kho quân thay đổi
        public event Action<PieceType, int> OnPieceCountChanged;

        private static readonly PieceType[] CapturableTypes =
        {
            PieceType.Rook, PieceType.Bishop, PieceType.Gold,
            PieceType.Silver, PieceType.Knight, PieceType.Lance, PieceType.Pawn
        };

        public Komadai(PlayerSide owner)
        {
            Owner = owner;
            Reset();
        }

        public void Reset()
        {
            foreach (PieceType type in CapturableTypes)
            {
                hand[type] = 0;
                OnPieceCountChanged?.Invoke(type, 0);
            }
        }

        public int GetCount(PieceType type)
        {
            return hand.TryGetValue(type, out int count) ? count : 0;
        }

        public void AddPiece(PieceType type)
        {
            if (type == PieceType.King) return; // Vua không nằm trên khay Komadai

            hand[type] = GetCount(type) + 1;
            OnPieceCountChanged?.Invoke(type, hand[type]);
        }

        public bool RemovePiece(PieceType type)
        {
            int current = GetCount(type);
            if (current <= 0) return false;

            hand[type] = current - 1;
            OnPieceCountChanged?.Invoke(type, hand[type]);
            return true;
        }
        public Komadai Clone()
        {
            var copy = new Komadai(Owner);
            foreach (PieceType type in CapturableTypes)
            {
                int count = GetCount(type);
                for (int i = 0; i < count; i++)
                    copy.AddPiece(type);
            }
            return copy;
        }
    }
}