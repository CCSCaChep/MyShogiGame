/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Shogi.Core;

namespace Shogi.UI
{
    /// <summary>
    /// Lắng nghe sự kiện lịch sử nước đi từ GameManager và hiển thị trong Scroll View.
    /// </summary>
    public sealed class KifuUI : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TextMeshProUGUI kifuText;
        [SerializeField] private ScrollRect scrollRect;

        private void Awake()
        {
            if (gameManager == null) Debug.LogWarning("[KifuUI] Missing GameManager reference.");
            if (kifuText == null) Debug.LogWarning("[KifuUI] Missing KifuText (Content) reference.");
            if (scrollRect == null) Debug.LogWarning("[KifuUI] Missing ScrollRect reference.");
        }

        private void OnEnable()
        {
            if (gameManager != null) gameManager.OnKifuUpdated += UpdateKifu;
        }

        private void OnDisable()
        {
            if (gameManager != null) gameManager.OnKifuUpdated -= UpdateKifu;
        }

        private void Start()
        {
            if (gameManager != null) UpdateKifu(gameManager.GetKifuLines());
        }

        private void UpdateKifu(List<string> lines)
        {
            if (kifuText == null) return;

            kifuText.text = (lines == null || lines.Count == 0)
                ? "No moves yet"
                : string.Join("\n", lines);

            LayoutRebuilder.ForceRebuildLayoutImmediate(kifuText.rectTransform);
            if (scrollRect != null && scrollRect.content != null)
            {
                Canvas.ForceUpdateCanvases();
                scrollRect.verticalNormalizedPosition = 0f;
            }
            if (scrollRect != null && scrollRect.content == null) Debug.LogWarning("[KifuUI] ScrollRect.content is unassigned.");
        }
    }
}