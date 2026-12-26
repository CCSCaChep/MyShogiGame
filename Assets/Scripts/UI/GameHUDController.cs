/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;
using Shogi.Core;

namespace Shogi.UI
{
    /// <summary>
    /// Điều phối hiển thị HUD trong trận đấu cho cả chế độ 1v1 Bot và 2P Local.
    /// </summary>
    public sealed class GameHUDController : MonoBehaviour
    {
        private const float ConfirmDuration = 3f;

        [SerializeField] private GameManager gameManager;
        [SerializeField] private string menuSceneName = "MenuScene";

        [Header("Status Display (RightPanel)")]
        [SerializeField] private TextMeshProUGUI turnText;
        [SerializeField] private GameObject checkWarningObject;

        [Header("Result Panel & Banner (RightPanel)")]
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Image resultBannerImage;
        [SerializeField] private Sprite winBannerSprite;
        [SerializeField] private Sprite loseBannerSprite;
        [SerializeField] private Sprite drawBannerSprite;
        [SerializeField] private TextMeshProUGUI resultTitleText;
        [SerializeField] private TextMeshProUGUI resultReasonText;
        [SerializeField] private Button rematchButton;

        [Header("Control Buttons")]
        [SerializeField] private Button undoButton;
        [SerializeField] private Button resignButton;
        [SerializeField] private TextMeshProUGUI resignButtonText;
        [SerializeField] private Button backToMenuButton;
        [SerializeField] private TextMeshProUGUI backToMenuButtonText;
        [SerializeField] private Button muteButton;
        [SerializeField] private TextMeshProUGUI muteButtonText;
        [SerializeField] private Image muteIconImage;
        [SerializeField] private Sprite unmutedIconSprite;
        [SerializeField] private Sprite mutedIconSprite;

        [Header("Pre-Game Setup Panel (RightPanel)")]
        [SerializeField] private GameObject preGamePanel;
        [SerializeField] private TMP_Dropdown difficultyDropdown;
        [SerializeField] private Button startMatchButton;
        [SerializeField] private Button sideSenteButton;
        [SerializeField] private Button sideGoteButton;
        [SerializeField] private Button sideRandomButton;
        [SerializeField] private Color selectedSideTint = Color.white;
        [SerializeField] private Color unselectedSideTint = new Color(0.45f, 0.45f, 0.45f, 0.85f);

        private SidePreference selectedSidePref = SidePreference.Sente;
        private float resignConfirmTimer;
        private float menuConfirmTimer;

        private void OnEnable()
        {
            GameConfig.OnVolumeChanged += HandleVolumeChanged;
            if (gameManager == null) return;

            gameManager.OnGameStarted += HandleGameStarted;
            gameManager.OnTurnChanged += HandleTurnChanged;
            gameManager.OnCheckStateChanged += HandleCheckChanged;
            gameManager.OnGameOver += HandleGameOver;
            gameManager.OnStateChanged += HandleStateChanged;
        }

        private void OnDisable()
        {
            GameConfig.OnVolumeChanged -= HandleVolumeChanged;
            if (gameManager == null) return;

            gameManager.OnGameStarted -= HandleGameStarted;
            gameManager.OnTurnChanged -= HandleTurnChanged;
            gameManager.OnCheckStateChanged -= HandleCheckChanged;
            gameManager.OnGameOver -= HandleGameOver;
            gameManager.OnStateChanged -= HandleStateChanged;
        }

        private void Start()
        {
            selectedSidePref = GameConfig.PlayerSidePref;
            BindButtons();
            SyncPreGameControls();
            RefreshMuteVisual();
            ResetConfirmLabels();

            if (gameManager != null)
            {
                HandleStateChanged(gameManager.State);
                if (gameManager.State != GameState.PreGame)
                    HandleTurnChanged(gameManager.CurrentTurn);
            }
        }

        private void Update()
        {
            if (resignConfirmTimer > 0f)
            {
                resignConfirmTimer -= Time.deltaTime;
                if (resignConfirmTimer <= 0f && resignButtonText != null)
                    resignButtonText.text = "RESIGN";
            }

            if (menuConfirmTimer > 0f)
            {
                menuConfirmTimer -= Time.deltaTime;
                if (menuConfirmTimer <= 0f && backToMenuButtonText != null)
                    backToMenuButtonText.text = "HOME";
            }

            HandleKeyboardShortcuts();
        }

        private void HandleKeyboardShortcuts()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || gameManager == null) return;

            if (kb.zKey.wasPressedThisFrame) gameManager.UndoLastMove();
            if (kb.mKey.wasPressedThisFrame) OnToggleMute();
            if (kb.escapeKey.wasPressedThisFrame) gameManager.CancelSelection();
            if (kb.rKey.wasPressedThisFrame && gameManager.State == GameState.GameOver)
                gameManager.RestartGame();
        }

        private void BindButtons()
        {
            if (undoButton != null)
                undoButton.onClick.AddListener(() => { gameManager?.Audio?.PlayButton(); gameManager?.UndoLastMove(); });
            if (resignButton != null)
                resignButton.onClick.AddListener(OnClickResign);
            if (rematchButton != null)
                rematchButton.onClick.AddListener(() => { gameManager?.Audio?.PlayButton(); gameManager?.RestartGame(); });
            if (backToMenuButton != null)
                backToMenuButton.onClick.AddListener(OnClickBackToMenu);
            if (muteButton != null)
                muteButton.onClick.AddListener(OnToggleMute);
            if (startMatchButton != null)
                startMatchButton.onClick.AddListener(OnClickStartMatch);

            if (sideSenteButton != null)
                sideSenteButton.onClick.AddListener(() => SelectSide(SidePreference.Sente));
            if (sideGoteButton != null)
                sideGoteButton.onClick.AddListener(() => SelectSide(SidePreference.Gote));
            if (sideRandomButton != null)
                sideRandomButton.onClick.AddListener(() => SelectSide(SidePreference.Random));
        }

        private void SyncPreGameControls()
        {
            if (difficultyDropdown != null)
                difficultyDropdown.SetValueWithoutNotify((int)GameConfig.Difficulty);
            RefreshSideButtons();
        }

        private void SelectSide(SidePreference pref)
        {
            gameManager?.Audio?.PlayButton();
            selectedSidePref = pref;
            RefreshSideButtons();
        }

        private void RefreshSideButtons()
        {
            ApplySideButtonVisual(sideSenteButton, selectedSidePref == SidePreference.Sente);
            ApplySideButtonVisual(sideGoteButton, selectedSidePref == SidePreference.Gote);
            ApplySideButtonVisual(sideRandomButton, selectedSidePref == SidePreference.Random);
        }

        private void ApplySideButtonVisual(Button button, bool isSelected)
        {
            if (button == null) return;
            if (button.image != null)
                button.image.color = isSelected ? selectedSideTint : unselectedSideTint;

            Outline outline = button.GetComponent<Outline>();
            if (outline != null)
                outline.enabled = isSelected;
        }

        private void OnClickStartMatch()
        {
            gameManager?.Audio?.PlayButton();
            BotDifficulty difficulty = difficultyDropdown != null
                ? (BotDifficulty)difficultyDropdown.value
                : GameConfig.Difficulty;
            gameManager?.StartNewMatch(GameMode.VsBot, selectedSidePref, difficulty);
        }

        private void OnClickResign()
        {
            if (gameManager == null || gameManager.State == GameState.GameOver || gameManager.State == GameState.PreGame)
                return;

            gameManager.Audio?.PlayButton();
            if (resignConfirmTimer <= 0f)
            {
                resignConfirmTimer = ConfirmDuration;
                if (resignButtonText != null) resignButtonText.text = "CONFIRM?";
                return;
            }

            resignConfirmTimer = 0f;
            if (resignButtonText != null) resignButtonText.text = "RESIGN";
            gameManager.Resign();
        }

        private void OnClickBackToMenu()
        {
            gameManager?.Audio?.PlayButton();
            if (gameManager != null && gameManager.State == GameState.Playing && menuConfirmTimer <= 0f)
            {
                menuConfirmTimer = ConfirmDuration;
                if (backToMenuButtonText != null) backToMenuButtonText.text = "CONFIRM?";
                return;
            }

            menuConfirmTimer = 0f;
            gameManager?.PersistMatch();
            SceneManager.LoadScene(menuSceneName);
        }

        private void ResetConfirmLabels()
        {
            resignConfirmTimer = 0f;
            menuConfirmTimer = 0f;
            if (resignButtonText != null) resignButtonText.text = "RESIGN";
            if (backToMenuButtonText != null) backToMenuButtonText.text = "HOME";
        }

        private void OnToggleMute()
        {
            if (gameManager?.Audio != null) gameManager.Audio.ToggleMute();
            else GameConfig.SoundEnabled = !GameConfig.SoundEnabled;
            RefreshMuteVisual();
        }

        private void HandleVolumeChanged(float _) => RefreshMuteVisual();

        private void RefreshMuteVisual()
        {
            bool isEnabled = GameConfig.SoundEnabled;
            if (muteButtonText != null)
                muteButtonText.text = isEnabled ? "SOUND: ON" : "MUTED";

            if (muteIconImage != null)
            {
                Sprite target = isEnabled ? unmutedIconSprite : mutedIconSprite;
                if (target != null) muteIconImage.sprite = target;
            }
        }

        private void HandleGameStarted()
        {
            ResetConfirmLabels();
            if (resultPanel != null) resultPanel.SetActive(false);
            if (checkWarningObject != null) checkWarningObject.SetActive(false);
        }

        private void HandleTurnChanged(PlayerSide turn)
        {
            if (turnText == null || gameManager == null) return;
            if (gameManager.State == GameState.PreGame)
            {
                turnText.text = "NEW MATCH";
                return;
            }

            if (gameManager.IsVsBot)
                turnText.text = turn == gameManager.HumanSide ? $"TURN: YOU ({turn})" : "TURN: OPP...";
            else
                turnText.text = $"TURN: {turn.ToString().ToUpper()}";
        }

        private void HandleCheckChanged(PlayerSide? checkedSide)
        {
            if (checkWarningObject != null)
                checkWarningObject.SetActive(checkedSide.HasValue);
        }

        private void HandleStateChanged(GameState state)
        {
            if (preGamePanel != null) preGamePanel.SetActive(state == GameState.PreGame);
            if (resultPanel != null && state != GameState.GameOver) resultPanel.SetActive(false);

            if (state == GameState.PreGame)
            {
                if (checkWarningObject != null) checkWarningObject.SetActive(false);
                if (turnText != null) turnText.text = "NEW MATCH";
            }
        }

        private void HandleGameOver(PlayerSide? winner, string reason)
        {
            ResetConfirmLabels();
            if (checkWarningObject != null) checkWarningObject.SetActive(false);
            if (resultPanel != null) resultPanel.SetActive(true);

            if (!winner.HasValue)
            {
                if (resultBannerImage != null)
                {
                    if (drawBannerSprite != null)
                    {
                        resultBannerImage.sprite = drawBannerSprite;
                        resultBannerImage.color = Color.white;
                    }
                    else
                    {
                        resultBannerImage.sprite = null;
                        resultBannerImage.color = new Color(0.45f, 0.45f, 0.48f, 1f);
                    }
                }
                if (resultTitleText != null) resultTitleText.text = "DRAW!";
            }
            else
            {
                bool isWin = gameManager == null || !gameManager.IsVsBot || winner.Value == gameManager.HumanSide;
                if (resultBannerImage != null)
                {
                    Sprite chosen = isWin ? winBannerSprite : loseBannerSprite;
                    if (chosen != null)
                    {
                        resultBannerImage.sprite = chosen;
                        resultBannerImage.color = Color.white;
                    }
                }
                if (resultTitleText != null)
                    resultTitleText.text = (gameManager != null && gameManager.IsVsBot)
                        ? (isWin ? "VICTORY!" : "DEFEAT!")
                        : $"{winner.Value.ToString().ToUpper()} WINS!";
            }

            if (resultReasonText != null)
                resultReasonText.text = reason;
        }
    }
}