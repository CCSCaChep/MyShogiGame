using System;
using UnityEngine;
using UnityEngine.UI;

namespace Shogi.UI
{
    /// <summary>
    /// Hộp thoại hỏi người chơi phong cấp hay giữ nguyên mặt quân (đặt cố định tại RightPanel).
    /// </summary>
    public class PromotionPopupUI : MonoBehaviour
    {
        [SerializeField] private GameObject popupRoot;
        [SerializeField] private Button promoteButton;
        [SerializeField] private Button keepButton;
        [SerializeField] private Image promotedIcon;
        [SerializeField] private Image normalIcon;

        private void Awake()
        {
            if (popupRoot == null) popupRoot = gameObject;

            if (promoteButton == null)
                Debug.LogWarning("[PromotionPopupUI] Chưa kéo Promote Button vào Inspector!");
            if (keepButton == null)
                Debug.LogWarning("[PromotionPopupUI] Chưa kéo Keep Button vào Inspector!");

            Hide();
        }

        public void Show(Sprite promotedSprite, Sprite normalSprite, Action<bool> onDecision)
        {
            if (promotedIcon != null) promotedIcon.sprite = promotedSprite;
            if (normalIcon != null) normalIcon.sprite = normalSprite;

            if (promoteButton != null)
            {
                promoteButton.onClick.RemoveAllListeners();
                promoteButton.onClick.AddListener(() =>
                {
                    Debug.Log("[PromotionPopupUI] Đã bấm nút PHONG CẤP!");
                    onDecision?.Invoke(true);
                });
            }

            if (keepButton != null)
            {
                keepButton.onClick.RemoveAllListeners();
                keepButton.onClick.AddListener(() =>
                {
                    Debug.Log("[PromotionPopupUI] Đã bấm nút GIỮ NGUYÊN!");
                    onDecision?.Invoke(false);
                });
            }

            popupRoot.SetActive(true);
        }

        public void Hide()
        {
            if (popupRoot != null) popupRoot.SetActive(false);
        }
    }
}