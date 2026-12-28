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
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("Scene Names")]
        [SerializeField] private string gameplaySceneName = "SampleScene";
        [SerializeField] private string storySceneName = "StoryShogiScene";

        [Header("Main Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button local2PButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private TextMeshProUGUI continueButtonText;
        [SerializeField] private Color continueEnabledColor = Color.white;
        [SerializeField] private Color continueDisabledColor = new Color(0.55f, 0.50f, 0.45f, 0.65f);
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button achievementButton;
        [SerializeField] private Button extraButton;
        [SerializeField] private Button aboutUsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button secretGameButton;

        [Header("New Game Confirmation Popup")]
        [SerializeField] private GameObject confirmNewGamePanel;
        [SerializeField] private Button confirmStartNewButton;
        [SerializeField] private Button confirmCancelButton;
        [SerializeField] private TextMeshProUGUI confirmMessageText;

        [Header("Reset Confirmation Popup")]
        [SerializeField] private GameObject confirmResetPanel;
        [SerializeField] private Button confirmResetYesButton;
        [SerializeField] private Button confirmResetCancelButton;
        [SerializeField] private TextMeshProUGUI confirmResetMessageText;

        [Header("Modal Backdrop & Sub Panels")]
        [SerializeField] private GameObject modalBackdrop;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject skinPanel;
        [SerializeField] private GameObject achievementPanel;
        [SerializeField] private GameObject extraPanel;
        [SerializeField] private GameObject aboutUsPanel;
        [SerializeField] private TextMeshProUGUI achievementText;

        [Header("Sub Panel Buttons")]
        [SerializeField] private Button openSkinButton;
        [SerializeField] private Button closeSkinButton;
        [SerializeField] private Button closeSettingsButton;
        [SerializeField] private Button closeAchievementButton;
        [SerializeField] private Button closeExtraButton;
        [SerializeField] private Button closeAboutUsButton;
        [SerializeField] private Button resetRecordsButton;
        [SerializeField] private Button resetGameButton;

        [Header("Settings Controls")]
        [SerializeField] private Slider bgmSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TextMeshProUGUI bgmValueText;
        [SerializeField] private TextMeshProUGUI sfxValueText;
        [SerializeField] private Slider brightnessSlider;
        [SerializeField] private TextMeshProUGUI brightnessValueText;
        [SerializeField] private Image brightnessOverlay;

        private readonly ISaveRepository saveRepository = new PlayerPrefsSaveRepository();
        private GameMode pendingNewGameMode = GameMode.VsBot;
        private bool pendingResetAll = false;

        private void Start()
        {
            BindButtons();
            InitializeSettingsControls();
            RefreshContinueButtonState();
            RefreshSecretButton();
            CloseAllSubPanels();
        }

        private void BindButtons()
        {
            if (playButton != null) playButton.onClick.AddListener(() => TryStartNewMatch(GameMode.VsBot));
            if (local2PButton != null) local2PButton.onClick.AddListener(() => TryStartNewMatch(GameMode.LocalPvP));
            if (continueButton != null) continueButton.onClick.AddListener(OnClickContinue);

            if (confirmStartNewButton != null) confirmStartNewButton.onClick.AddListener(OnConfirmStartNewGame);
            if (confirmCancelButton != null) confirmCancelButton.onClick.AddListener(CloseAllSubPanels);

            if (confirmResetYesButton != null) confirmResetYesButton.onClick.AddListener(ExecuteConfirmedReset);
            if (confirmResetCancelButton != null) confirmResetCancelButton.onClick.AddListener(CloseAllSubPanels);

            if (settingsButton != null) settingsButton.onClick.AddListener(() => TogglePanel(settingsPanel));
            if (openSkinButton != null) openSkinButton.onClick.AddListener(() => TogglePanel(skinPanel));
            if (achievementButton != null) achievementButton.onClick.AddListener(OnClickAchievement);
            if (extraButton != null) extraButton.onClick.AddListener(() => TogglePanel(extraPanel));
            if (aboutUsButton != null) aboutUsButton.onClick.AddListener(() => TogglePanel(aboutUsPanel));
            if (quitButton != null) quitButton.onClick.AddListener(() => Application.Quit());
            if (secretGameButton != null) secretGameButton.onClick.AddListener(OnClickOpenStoryMode);

            if (resetRecordsButton != null) resetRecordsButton.onClick.AddListener(() => OpenResetConfirm(resetAll: false));
            if (resetGameButton != null) resetGameButton.onClick.AddListener(() => OpenResetConfirm(resetAll: true));

            if (closeSettingsButton != null) closeSettingsButton.onClick.AddListener(CloseAllSubPanels);
            if (closeSkinButton != null) closeSkinButton.onClick.AddListener(() => TogglePanel(settingsPanel));
            if (closeAchievementButton != null) closeAchievementButton.onClick.AddListener(CloseAllSubPanels);
            if (closeExtraButton != null) closeExtraButton.onClick.AddListener(CloseAllSubPanels);
            if (closeAboutUsButton != null) closeAboutUsButton.onClick.AddListener(CloseAllSubPanels);
        }

        private void InitializeSettingsControls()
        {
            if (bgmSlider != null)
            {
                bgmSlider.SetValueWithoutNotify(GameConfig.BgmVolume);
                RefreshPercentText(bgmValueText, GameConfig.BgmVolume, muteAtZero: true);
                bgmSlider.onValueChanged.AddListener(val =>
                {
                    GameConfig.BgmVolume = val;
                    RefreshPercentText(bgmValueText, val, muteAtZero: true);
                });
            }

            if (sfxSlider != null)
            {
                sfxSlider.SetValueWithoutNotify(GameConfig.SfxVolume);
                RefreshPercentText(sfxValueText, GameConfig.SfxVolume, muteAtZero: true);
                sfxSlider.onValueChanged.AddListener(val =>
                {
                    GameConfig.SfxVolume = val;
                    RefreshPercentText(sfxValueText, val, muteAtZero: true);
                });
            }

            if (brightnessSlider != null)
            {
                float savedDim = PlayerPrefs.GetFloat(BrightnessOverlaySync.PrefKey, 0f);
                brightnessSlider.SetValueWithoutNotify(savedDim);
                ApplyBrightness(savedDim);
                brightnessSlider.onValueChanged.AddListener(ApplyBrightness);
            }
        }

        private void RefreshContinueButtonState()
        {
            bool hasSave = saveRepository.HasSavedMatch();
            if (continueButton != null)
                continueButton.interactable = hasSave;

            if (continueButtonText != null)
                continueButtonText.color = hasSave ? continueEnabledColor : continueDisabledColor;
        }

        private void RefreshPercentText(TextMeshProUGUI targetText, float value, bool muteAtZero)
        {
            if (targetText == null) return;
            int percent = Mathf.RoundToInt(Mathf.Clamp01(value) * 100f);
            targetText.text = (muteAtZero && percent <= 0) ? "MUTED" : $"{percent}%";
        }

        private void ApplyBrightness(float dimValue)
        {
            dimValue = Mathf.Clamp01(dimValue);
            PlayerPrefs.SetFloat(BrightnessOverlaySync.PrefKey, dimValue);
            PlayerPrefs.Save();

            RefreshPercentText(brightnessValueText, dimValue, muteAtZero: false);

            if (brightnessOverlay != null)
                brightnessOverlay.color = new Color(0f, 0f, 0f, dimValue * 0.6f);
        }

        private void TryStartNewMatch(GameMode mode)
        {
            pendingNewGameMode = mode;

            if (saveRepository.HasSavedMatch() && confirmNewGamePanel != null)
            {
                if (confirmMessageText != null)
                    confirmMessageText.text = "A saved match exists.\nStarting a new game will erase your saved progress.";

                TogglePanel(confirmNewGamePanel);
                return;
            }

            StartNewGameImmediate(mode);
        }

        private void OnConfirmStartNewGame()
        {
            saveRepository.ClearSavedMatch();
            StartNewGameImmediate(pendingNewGameMode);
        }

        private void StartNewGameImmediate(GameMode mode)
        {
            GameConfig.Mode = mode;
            GameConfig.LoadSavedMatchOnStart = false;
            SceneManager.LoadScene(gameplaySceneName);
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

        private void OpenResetConfirm(bool resetAll)
        {
            pendingResetAll = resetAll;

            if (confirmResetPanel == null)
            {
                ExecuteConfirmedReset();
                return;
            }

            if (confirmResetMessageText != null)
            {
                confirmResetMessageText.text = resetAll
                    ? "Reset ALL game data, settings & achievements?\nThis action cannot be undone."
                    : "Reset all achievements & records?\nThis action cannot be undone.";
            }

            TogglePanel(confirmResetPanel);
        }

        private void ExecuteConfirmedReset()
        {
            if (pendingResetAll)
            {
                PlayerPrefs.DeleteAll();
                PlayerPrefs.Save();
            }
            else
            {
                saveRepository.ResetStats();
            }

            RefreshContinueButtonState();
            RefreshSecretButton();
            if (achievementText != null)
                achievementText.text = saveRepository.BuildAchievementSummary();

            CloseAllSubPanels();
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

            Transform panelParent = target.transform.parent;
            if (panelParent != null && modalBackdrop != null && panelParent != modalBackdrop.transform.parent)
                panelParent.SetAsLastSibling();

            target.SetActive(true);
            target.transform.SetAsLastSibling();

            if (brightnessOverlay != null)
                brightnessOverlay.transform.SetAsLastSibling();
        }

        private void CloseAllSubPanels()
        {
            if (modalBackdrop != null) modalBackdrop.SetActive(false);
            if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(false);
            if (confirmResetPanel != null) confirmResetPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (skinPanel != null) skinPanel.SetActive(false);
            if (achievementPanel != null) achievementPanel.SetActive(false);
            if (extraPanel != null) extraPanel.SetActive(false);
            if (aboutUsPanel != null) aboutUsPanel.SetActive(false);
        }
    }
}