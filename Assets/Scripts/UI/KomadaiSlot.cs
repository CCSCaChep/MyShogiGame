using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Shogi.Core;

namespace Shogi.UI
{
    public class KomadaiSlot : MonoBehaviour
    {
        [SerializeField] private PieceType pieceType;
        [SerializeField] private Image activeIcon;          // Lớp quân sáng đè lên BaseIcon mờ
        [SerializeField] private Image selectedHighlight;   // [Tùy chọn] Viền vàng khi đang chọn thả
        [SerializeField] private TextMeshProUGUI countText;
        [SerializeField] private Button slotButton;

        public PieceType PieceType => pieceType;
        private int currentCount = 0;

        public void Init(Action<PieceType> onSlotClicked)
        {
            if (slotButton != null)
            {
                slotButton.onClick.RemoveAllListeners();
                slotButton.onClick.AddListener(() =>
                {
                    if (currentCount > 0) onSlotClicked?.Invoke(pieceType);
                });
            }
            UpdateCount(0);
            SetSelected(false);
        }

        public void UpdateCount(int count)
        {
            currentCount = count;

            if (activeIcon != null)
                activeIcon.gameObject.SetActive(count > 0);

            if (countText != null)
            {
                countText.gameObject.SetActive(count >= 2);
                if (count >= 2) countText.text = count.ToString();
            }

            if (count <= 0) SetSelected(false);
        }

        public void SetSelected(bool isSelected)
        {
            if (selectedHighlight != null)
                selectedHighlight.gameObject.SetActive(isSelected);
        }
    }
}