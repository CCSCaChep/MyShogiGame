/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using UnityEngine;
using UnityEngine.UI;
using Shogi.Core;

namespace Shogi.UI
{
    public sealed class InGameSettingsPopup : MonoBehaviour
    {
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Slider brightnessSlider;
        [SerializeField] private BrightnessOverlaySync brightnessOverlay;

        private void Start()
        {
            if (openButton != null) openButton.onClick.AddListener(() => SetOpen(true));
            if (closeButton != null) closeButton.onClick.AddListener(() => SetOpen(false));

            if (volumeSlider != null)
            {
                volumeSlider.SetValueWithoutNotify(GameConfig.MasterVolume);
                volumeSlider.onValueChanged.AddListener(v => GameConfig.MasterVolume = v);
            }

            if (brightnessSlider != null)
            {
                float savedDim = PlayerPrefs.GetFloat(BrightnessOverlaySync.PrefKey, 0f);
                brightnessSlider.SetValueWithoutNotify(savedDim);
                brightnessSlider.onValueChanged.AddListener(OnBrightnessChanged);
            }

            SetOpen(false);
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