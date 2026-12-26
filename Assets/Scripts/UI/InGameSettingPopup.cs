/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Shogi.Core;

namespace Shogi.UI
{
    /// <summary>
    /// Điều phối bảng cài đặt BGM, SFX và Độ sáng ngay trong trận đấu (SampleScene).
    /// </summary>
    public sealed class InGameSettingPopup : MonoBehaviour
    {
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;

        [Header("Audio Sliders")]
        [SerializeField] private Slider bgmSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TextMeshProUGUI bgmValueText;
        [SerializeField] private TextMeshProUGUI sfxValueText;

        [Header("Brightness")]
        [SerializeField] private Slider brightnessSlider;
        [SerializeField] private BrightnessOverlaySync brightnessOverlay;

        private void Start()
        {
            if (openButton != null) openButton.onClick.AddListener(() => SetOpen(true));
            if (closeButton != null) closeButton.onClick.AddListener(() => SetOpen(false));

            if (bgmSlider != null)
            {
                bgmSlider.SetValueWithoutNotify(GameConfig.BgmVolume);
                RefreshPercentText(bgmValueText, GameConfig.BgmVolume);
                bgmSlider.onValueChanged.AddListener(v =>
                {
                    GameConfig.BgmVolume = v;
                    RefreshPercentText(bgmValueText, v);
                });
            }

            if (sfxSlider != null)
            {
                sfxSlider.SetValueWithoutNotify(GameConfig.SfxVolume);
                RefreshPercentText(sfxValueText, GameConfig.SfxVolume);
                sfxSlider.onValueChanged.AddListener(v =>
                {
                    GameConfig.SfxVolume = v;
                    RefreshPercentText(sfxValueText, v);
                });
            }

            if (brightnessSlider != null)
            {
                float savedDim = PlayerPrefs.GetFloat(BrightnessOverlaySync.PrefKey, 0f);
                brightnessSlider.SetValueWithoutNotify(savedDim);
                brightnessSlider.onValueChanged.AddListener(OnBrightnessChanged);
            }

            SetOpen(false);
        }

        private void RefreshPercentText(TextMeshProUGUI targetText, float value)
        {
            if (targetText == null) return;
            int percent = Mathf.RoundToInt(Mathf.Clamp01(value) * 100f);
            targetText.text = percent <= 0 ? "MUTED" : $"{percent}%";
        }

        private void OnBrightnessChanged(float val)
        {
            val = Mathf.Clamp01(val);
            PlayerPrefs.SetFloat(BrightnessOverlaySync.PrefKey, val);
            PlayerPrefs.Save();
            brightnessOverlay?.Apply(val);
        }

        private void SetOpen(bool isOpen)
        {
            if (settingsPanel == null) return;
            settingsPanel.SetActive(isOpen);
            if (isOpen) settingsPanel.transform.SetAsLastSibling();
        }
    }
}