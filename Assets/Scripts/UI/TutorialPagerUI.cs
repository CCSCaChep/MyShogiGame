/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Shogi.Core;

namespace Shogi.UI
{
    [Serializable]
    public sealed class TutorialPage
    {
        public string title;
        [TextArea(2, 4)] public string description;
        public Sprite normalIcon;
        public Sprite promotedIcon;
    }

    public sealed class TutorialPagerUI : MonoBehaviour
    {
        [SerializeField] private TutorialPage[] pages;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private TextMeshProUGUI pageNumberText;
        [SerializeField] private Image normalImage;
        [SerializeField] private Image promotedImage;
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;

        private readonly ISaveRepository saveRepository = new PlayerPrefsSaveRepository();
        private int currentIndex;

        private void Start()
        {
            if (prevButton != null) prevButton.onClick.AddListener(() => ShowPage(currentIndex - 1));
            if (nextButton != null) nextButton.onClick.AddListener(() => ShowPage(currentIndex + 1));
            ShowPage(0);
        }

        private void ShowPage(int index)
        {
            if (pages == null || pages.Length == 0) return;
            currentIndex = (index + pages.Length) % pages.Length;
            TutorialPage page = pages[currentIndex];

            if (titleText != null) titleText.text = page.title;
            if (descriptionText != null) descriptionText.text = page.description;
            if (pageNumberText != null) pageNumberText.text = $"{currentIndex + 1}/{pages.Length}";
            if (normalImage != null) { normalImage.sprite = page.normalIcon; normalImage.enabled = page.normalIcon != null; }
            if (promotedImage != null) { promotedImage.sprite = page.promotedIcon; promotedImage.enabled = page.promotedIcon != null; }

            if (currentIndex == pages.Length - 1)
                saveRepository.MarkTutorialCompleted();
        }
    }
}