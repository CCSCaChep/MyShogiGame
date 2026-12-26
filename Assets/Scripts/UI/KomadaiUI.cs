using System;
using System.Collections.Generic;
using UnityEngine;
using Shogi.Core;

namespace Shogi.UI
{
    /// <summary>
    /// Quản lý 7 ô KomadaiSlot của một bên và đồng bộ tự động qua event từ lớp Komadai.
    /// </summary>
    public class KomadaiUI : MonoBehaviour
    {
        [SerializeField] private PlayerSide owner;
        [SerializeField] private KomadaiSlot[] slots;

        private readonly Dictionary<PieceType, KomadaiSlot> slotMap = new Dictionary<PieceType, KomadaiSlot>();
        private Komadai boundKomadai;

        public void Bind(Komadai komadai, Action<PlayerSide, PieceType> onSlotClicked)
        {
            // Gỡ đăng ký cũ (nếu có) để tránh gọi trùng sự kiện
            if (boundKomadai != null)
                boundKomadai.OnPieceCountChanged -= HandlePieceCountChanged;

            boundKomadai = komadai;
            slotMap.Clear();

            // Tự tìm các ô con nếu chưa kéo tay vào mảng Slots
            if (slots == null || slots.Length == 0)
                slots = GetComponentsInChildren<KomadaiSlot>(true);

            foreach (KomadaiSlot slot in slots)
            {
                if (slot == null) continue;
                slotMap[slot.PieceType] = slot;
                slot.Init(type => onSlotClicked?.Invoke(owner, type));
                slot.UpdateCount(boundKomadai.GetCount(slot.PieceType));
            }

            boundKomadai.OnPieceCountChanged += HandlePieceCountChanged;
        }

        private void OnDestroy()
        {
            if (boundKomadai != null)
                boundKomadai.OnPieceCountChanged -= HandlePieceCountChanged;
        }

        private void HandlePieceCountChanged(PieceType type, int newCount)
        {
            if (slotMap.TryGetValue(type, out KomadaiSlot slot))
                slot.UpdateCount(newCount);
        }

        public void SetSelectedSlot(PieceType type)
        {
            foreach (var pair in slotMap)
                pair.Value.SetSelected(pair.Key == type);
        }

        public void ClearSelection()
        {
            foreach (KomadaiSlot slot in slotMap.Values)
                slot.SetSelected(false);
        }
    }
}