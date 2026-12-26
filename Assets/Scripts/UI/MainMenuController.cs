/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Shogi.Core;

namespace Shogi.UI
{
    /// <summary>
    /// Điều phối Menu chính 8 nút, hộp thoại Modal, chỉnh độ sáng, Reset Records và cổng mở khóa Story Mode.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        private const float ConfirmTimeoutSeconds = 3f;
        private const string BrightnessPrefKey = "SHOGI_BRIGHTNESS_DIM";

        [SerializeField] private string gameplaySceneName = "SampleScene";
        [SerializeField] private string storySceneName = "StoryShogiScene";

        [Header("Main Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private TextMeshProUGUI playButtonText;
        [SerializeField] private bool confirmPlayOnlyWhenSaved = false;
        [SerializeField] private Button local2PButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button achievementButton;
        [SerializeField] private Button extraButton;
        [SerializeField] private Button aboutUsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button secretGameButton;

        [Header("Modal Backdrop & Sub Panels")]
        [SerializeField] private GameObject modalBackdrop;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject achievementPanel;
        [SerializeField] private GameObject extraPanel;
        [SerializeField] private GameObject aboutUsPanel;
        [SerializeField] private TextMeshProUGUI achievementText;
        [SerializeField] private Button closeSettingsButton;
        [SerializeField] private Button closeAchievementButton;
        [SerializeField] private Button closeExtraButton;
        [SerializeField] private Button closeAboutUsButton;
        [SerializeField] private Button resetRecordsButton;

        [Header("Settings Controls")]
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TextMeshProUGUI volumeValueText;
        [SerializeField] private Toggle soundToggle;
        [SerializeField] private TMP_Dropdown difficultyDropdown;
        [SerializeField] private TMP_Dropdown sideDropdown;
        [SerializeField] private Slider brightnessSlider;
        [SerializeField] private Image brightnessOverlay;

        private readonly ISaveRepository saveRepository = new PlayerPrefsSaveRepository();
        private float playConfirmTimer;

        private void Start()
        {
            BindButtons();
            InitializeSettingsControls();
            ResetPlayLabel();
            RefreshSecretButton();
            CloseAllSubPanels();
        }

        private void Update()
        {
            if (playConfirmTimer <= 0f) return;
            playConfirmTimer -= Time.unscaledDeltaTime;
            if (playConfirmTimer <= 0f) ResetPlayLabel();
        }

        private void BindButtons()
        {
            if (playButton != null) playButton.onClick.AddListener(OnClickPlayNew);
            if (local2PButton != null) local2PButton.onClick.AddListener(OnClickPlayLocal2P);
            if (continueButton != null)
            {
                continueButton.interactable = saveRepository.HasSavedMatch();
                continueButton.onClick.AddListener(OnClickContinue);
            }

            if (settingsButton != null) settingsButton.onClick.AddListener(() => TogglePanel(settingsPanel));
            if (achievementButton != null) achievementButton.onClick.AddListener(OnClickAchievement);
            if (extraButton != null) extraButton.onClick.AddListener(() => TogglePanel(extraPanel));
            if (aboutUsButton != null) aboutUsButton.onClick.AddListener(() => TogglePanel(aboutUsPanel));
            if (quitButton != null) quitButton.onClick.AddListener(() => Application.Quit());
            if (secretGameButton != null) secretGameButton.onClick.AddListener(OnClickOpenStoryMode);
            if (resetRecordsButton != null) resetRecordsButton.onClick.AddListener(OnClickResetRecords);

            if (closeSettingsButton != null) closeSettingsButton.onClick.AddListener(CloseAllSubPanels);
            if (closeAchievementButton != null) closeAchievementButton.onClick.AddListener(CloseAllSubPanels);
            if (closeExtraButton != null) closeExtraButton.onClick.AddListener(CloseAllSubPanels);
            if (closeAboutUsButton != null) closeAboutUsButton.onClick.AddListener(CloseAllSubPanels);
        }

        private void InitializeSettingsControls()
        {
            if (volumeSlider != null)
            {
                volumeSlider.SetValueWithoutNotify(GameConfig.MasterVolume);
                volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
                RefreshVolumeText(GameConfig.MasterVolume);
            }
            if (soundToggle != null)
            {
                soundToggle.SetIsOnWithoutNotify(GameConfig.SoundEnabled);
                soundToggle.onValueChanged.AddListener(OnToggleSound);
            }
            if (difficultyDropdown != null)
            {
                difficultyDropdown.SetValueWithoutNotify((int)GameConfig.Difficulty);
                difficultyDropdown.onValueChanged.AddListener(val => GameConfig.Difficulty = (BotDifficulty)val);
            }
            if (sideDropdown != null)
            {
                sideDropdown.SetValueWithoutNotify((int)GameConfig.PlayerSidePref);
                sideDropdown.onValueChanged.AddListener(val => GameConfig.PlayerSidePref = (SidePreference)val);
            }
            if (brightnessSlider != null)
            {
                float savedDim = PlayerPrefs.GetFloat(BrightnessPrefKey, 0f);
                brightnessSlider.SetValueWithoutNotify(savedDim);
                ApplyBrightness(savedDim);
                brightnessSlider.onValueChanged.AddListener(ApplyBrightness);
            }
        }

        private void ApplyBrightness(float dimValue)
        {
            dimValue = Mathf.Clamp01(dimValue);
            PlayerPrefs.SetFloat(BrightnessPrefKey, dimValue);
            PlayerPrefs.Save();

            if (brightnessOverlay != null)
                brightnessOverlay.color = new Color(0f, 0f, 0f, dimValue * 0.6f);
        }

        private void OnVolumeChanged(float value)
        {
            GameConfig.MasterVolume = value;
            RefreshVolumeText(value);
            if (soundToggle != null) soundToggle.SetIsOnWithoutNotify(GameConfig.SoundEnabled);
        }

        private void OnToggleSound(bool enabled)
        {
            GameConfig.SoundEnabled = enabled;
            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(GameConfig.MasterVolume);
            RefreshVolumeText(GameConfig.MasterVolume);
        }

        private void RefreshVolumeText(float volume)
        {
            if (volumeValueText == null) return;
            int percent = Mathf.RoundToInt(volume * 100f);
            volumeValueText.text = percent <= 0 ? "MUTED" : $"{percent}%";
        }

        private void OnClickPlayNew()
        {
            bool shouldConfirm = !confirmPlayOnlyWhenSaved || saveRepository.HasSavedMatch();
            if (shouldConfirm && playConfirmTimer <= 0f)
            {
                playConfirmTimer = ConfirmTimeoutSeconds;
                if (playButtonText != null) playButtonText.text = "NEW GAME?";
                return;
            }

            playConfirmTimer = 0f;
            GameConfig.Mode = GameMode.VsBot;
            GameConfig.LoadSavedMatchOnStart = false;
            SceneManager.LoadScene(gameplaySceneName);
        }

        private void OnClickPlayLocal2P()
        {
            GameConfig.Mode = GameMode.LocalPvP;
            GameConfig.LoadSavedMatchOnStart = false;
            SceneManager.LoadScene(gameplaySceneName);
        }

        private void ResetPlayLabel()
        {
            playConfirmTimer = 0f;
            if (playButtonText != null) playButtonText.text = "PLAY";
        }

        private void OnClickContinue()
        {
            if (!saveRepository.HasSavedMatch()) return;
            GameConfig.LoadSavedMatchOnStart = true;
            SceneManager.LoadScene(gameplaySceneName);
        }

        private void OnClickAchievement()
        {
            if (achievementText != null)
                achievementText.text = saveRepository.BuildAchievementSummary();
            RefreshSecretButton();
            TogglePanel(achievementPanel);
        }

        private void OnClickResetRecords()
        {
            saveRepository.ResetStats();
            if (achievementText != null)
                achievementText.text = saveRepository.BuildAchievementSummary();
            RefreshSecretButton();
        }

        private void RefreshSecretButton()
        {
            if (secretGameButton != null)
                secretGameButton.gameObject.SetActive(saveRepository.IsStoryModeUnlocked());
        }

        private void OnClickOpenStoryMode()
        {
            if (!saveRepository.IsStoryModeUnlocked()) return;
            SceneManager.LoadScene(storySceneName);
        }

        private void TogglePanel(GameObject target)
        {
            if (target == null) return;
            bool nextActive = !target.activeSelf;
            CloseAllSubPanels();
            if (!nextActive) return;

            if (modalBackdrop != null)
            {
                modalBackdrop.SetActive(true);
                modalBackdrop.transform.SetAsLastSibling();
            }
            target.SetActive(true);
            target.transform.SetAsLastSibling();
        }

        private void CloseAllSubPanels()
        {
            if (modalBackdrop != null) modalBackdrop.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (achievementPanel != null) achievementPanel.SetActive(false);
            if (extraPanel != null) extraPanel.SetActive(false);
            if (aboutUsPanel != null) aboutUsPanel.SetActive(false);
        }
    }
}