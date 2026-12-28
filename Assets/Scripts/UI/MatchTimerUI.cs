using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Shogi.Core;

namespace Shogi.UI
{
    public class MatchTimerUI : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;

        [Header("Sente (Dưới)")]
        [SerializeField] private TextMeshProUGUI senteTimeText;
        [SerializeField] private Image senteTimerFrame;
        [SerializeField] private SpriteFrameAnimator senteHourglassAnim;

        [Header("Gote (Trên)")]
        [SerializeField] private TextMeshProUGUI goteTimeText;
        [SerializeField] private Image goteTimerFrame;
        [SerializeField] private SpriteFrameAnimator goteHourglassAnim;

        [Header("UI_TimerBox Sprites (Tùy chọn)")]
        [SerializeField] private Sprite activeFrameSprite;
        [SerializeField] private Sprite inactiveFrameSprite;

        [Header("Màu chữ")]
        [SerializeField] private Color normalTextColor = Color.white;
        [SerializeField] private Color lowTimeColor = new Color(1f, 0.35f, 0.35f);
        [SerializeField] private float lowTimeThreshold = 30f;

        private float senteRemaining;
        private float goteRemaining;
        private float senteByoyomiLeft;
        private float goteByoyomiLeft;
        private bool senteInByoyomi;
        private bool goteInByoyomi;
        private bool suppressNextReset = false;

        public ClockSnapshot GetClockSnapshot()
        {
            return new ClockSnapshot
            {
                SenteRemaining = senteRemaining,
                GoteRemaining = goteRemaining,
                SenteByoyomiLeft = senteByoyomiLeft,
                GoteByoyomiLeft = goteByoyomiLeft,
                SenteInByoyomi = senteInByoyomi,
                GoteInByoyomi = goteInByoyomi
            };
        }

        public void RestoreClockSnapshot(ClockSnapshot snap, PlayerSide activeSide, float elapsedSeconds)
        {
            senteRemaining = snap.SenteRemaining;
            goteRemaining = snap.GoteRemaining;
            senteByoyomiLeft = snap.SenteByoyomiLeft;
            goteByoyomiLeft = snap.GoteByoyomiLeft;
            senteInByoyomi = snap.SenteInByoyomi;
            goteInByoyomi = snap.GoteInByoyomi;

            if (elapsedSeconds > 0f)
            {
                if (activeSide == PlayerSide.Sente)
                    ApplyOfflineElapsed(ref senteRemaining, ref senteByoyomiLeft, ref senteInByoyomi, elapsedSeconds);
                else
                    ApplyOfflineElapsed(ref goteRemaining, ref goteByoyomiLeft, ref goteInByoyomi, elapsedSeconds);
            }

            HandleTurnChanged(activeSide);
            suppressNextReset = true;
        }

        private static void ApplyOfflineElapsed(ref float mainTime, ref float byoLeft, ref bool inByo, float elapsed)
        {
            if (!inByo)
            {
                mainTime -= elapsed;
                if (mainTime <= 0f)
                {
                    float overflow = -mainTime;
                    mainTime = 0f;
                    if (GameConfig.ByoyomiSeconds > 0f)
                    {
                        inByo = true;
                        byoLeft = Mathf.Max(0f, GameConfig.ByoyomiSeconds - overflow);
                    }
                }
            }
            else
            {
                byoLeft = Mathf.Max(0f, byoLeft - elapsed);
            }
        }

        private void OnEnable()
        {
            if (gameManager == null) return;
            gameManager.OnGameStarted += ResetTimers;
            gameManager.OnTurnChanged += HandleTurnChanged;
        }

        private void OnDisable()
        {
            if (gameManager == null) return;
            gameManager.OnGameStarted -= ResetTimers;
            gameManager.OnTurnChanged -= HandleTurnChanged;
        }

        private void Start()
        {
            if (gameManager == null) return;
            ResetTimers();
            HandleTurnChanged(gameManager.CurrentTurn);
        }

        private void ResetTimers()
        {
            if (suppressNextReset) { suppressNextReset = false; RefreshDisplay(); return; }
            senteRemaining = GameConfig.InitialTimeSeconds;
            goteRemaining = GameConfig.InitialTimeSeconds;
            senteByoyomiLeft = GameConfig.ByoyomiSeconds;
            goteByoyomiLeft = GameConfig.ByoyomiSeconds;
            senteInByoyomi = false;
            goteInByoyomi = false;
            RefreshDisplay();
        }

        private void Update()
        {
            if (gameManager == null) return;
            bool isClockRunning = gameManager.State == GameState.Playing || gameManager.State == GameState.WaitingForPromotion;
            if (!isClockRunning)
            {
                senteHourglassAnim?.SetPlaying(false);
                goteHourglassAnim?.SetPlaying(false);
                return;
            }

            bool isSente = gameManager.CurrentTurn == PlayerSide.Sente;
            senteHourglassAnim?.SetPlaying(isSente);
            goteHourglassAnim?.SetPlaying(!isSente);

            if (isSente)
                TickSide(PlayerSide.Sente, ref senteRemaining, ref senteByoyomiLeft, ref senteInByoyomi);
            else
                TickSide(PlayerSide.Gote, ref goteRemaining, ref goteByoyomiLeft, ref goteInByoyomi);

            RefreshDisplay();
        }

        private void TickSide(PlayerSide side, ref float mainTime, ref float byoyomiLeft, ref bool inByoyomi)
        {
            if (!inByoyomi)
            {
                mainTime = Mathf.Max(0f, mainTime - Time.deltaTime);
                if (mainTime <= 0f)
                {
                    if (GameConfig.ByoyomiSeconds > 0f)
                    {
                        inByoyomi = true;
                        byoyomiLeft = GameConfig.ByoyomiSeconds;
                    }
                    else
                    {
                        RefreshDisplay();
                        gameManager.TriggerTimeout(side);
                    }
                }
            }
            else
            {
                byoyomiLeft = Mathf.Max(0f, byoyomiLeft - Time.deltaTime);
                if (byoyomiLeft <= 0f)
                {
                    RefreshDisplay();
                    gameManager.TriggerTimeout(side);
                }
            }
        }

        private void HandleTurnChanged(PlayerSide activeSide)
        {
            if (activeSide == PlayerSide.Sente && senteInByoyomi)
                senteByoyomiLeft = GameConfig.ByoyomiSeconds;
            else if (activeSide == PlayerSide.Gote && goteInByoyomi)
                goteByoyomiLeft = GameConfig.ByoyomiSeconds;

            SetFrameActive(senteTimerFrame, activeSide == PlayerSide.Sente);
            SetFrameActive(goteTimerFrame, activeSide == PlayerSide.Gote);
            senteHourglassAnim?.SetPlaying(activeSide == PlayerSide.Sente);
            goteHourglassAnim?.SetPlaying(activeSide == PlayerSide.Gote);
            RefreshDisplay();
        }

        private void SetFrameActive(Image frame, bool isActive)
        {
            if (frame == null) return;
            if (activeFrameSprite != null && inactiveFrameSprite != null)
                frame.sprite = isActive ? activeFrameSprite : inactiveFrameSprite;
            else
                frame.color = isActive ? new Color(1f, 0.85f, 0.35f) : new Color(0.55f, 0.55f, 0.55f);
        }

        private void RefreshDisplay()
        {
            UpdateText(senteTimeText, senteRemaining, senteByoyomiLeft, senteInByoyomi);
            UpdateText(goteTimeText, goteRemaining, goteByoyomiLeft, goteInByoyomi);
        }

        private void UpdateText(TextMeshProUGUI textUI, float mainSec, float byoSec, bool inByo)
        {
            if (textUI == null) return;
            if (inByo)
            {
                int secs = Mathf.CeilToInt(byoSec);
                textUI.text = $"B:{secs:00}";
                textUI.color = lowTimeColor;
            }
            else
            {
                int total = Mathf.CeilToInt(mainSec);
                textUI.text = $"{total / 60:00}:{total % 60:00}";
                textUI.color = mainSec <= lowTimeThreshold ? lowTimeColor : normalTextColor;
            }
        }
    }
}