using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Shogi.Core;
using Shogi.View;

namespace Shogi.StoryMode
{
    public sealed class StoryGameManager : MonoBehaviour
    {
        [Header("Developer Options")]
        [Tooltip("Bật để khóa skin mặc định trong Story Mode")]
        [SerializeField] private bool useDefaultSkinOnly = true;

        [Header("Core References")]
        [SerializeField] private BoardView boardView;
        [SerializeField] private BattleArenaController battleArena;

        [Header("Story UI Panels")]
        [SerializeField] private GameObject introStoryPanel;       // Cảnh cốt truyện mở đầu (không thể cắt)
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private GameObject statsPanel;
        [SerializeField] private GameObject postBattleChoicePanel; // Popup Giao cho Lãnh chúa / Giữ lại
        [SerializeField] private GameObject endingPanel;

        [Header("HUD Text")]
        [SerializeField] private TextMeshProUGUI turnText;
        [SerializeField] private TextMeshProUGUI trustText;
        [SerializeField] private TextMeshProUGUI goldText;
        [SerializeField] private TextMeshProUGUI statsSummaryText;
        [SerializeField] private TextMeshProUGUI endingTitleText;
        [SerializeField] private TextMeshProUGUI endingDescText;

        [Header("Post-Battle Choice Buttons")]
        [SerializeField] private Button handOverButton;
        [SerializeField] private Button keepInKomadaiButton;
        [SerializeField] private TextMeshProUGUI handOverLabel;
        [SerializeField] private TextMeshProUGUI keepLabel;

        [Header("Weapons & Battle Configs")]
        [SerializeField] private WeaponData defaultWeapon;
        [SerializeField] private List<BattleConfigData> battleConfigs = new List<BattleConfigData>();

        private readonly ShogiBoard board = new ShogiBoard();
        private readonly RuleValidator ruleValidator = new RuleValidator();
        private readonly ShogiBot bot = new ShogiBot();
        private readonly Komadai senteKomadai = new Komadai(PlayerSide.Sente);
        private readonly Komadai goteKomadai = new Komadai(PlayerSide.Gote);
        private readonly Komadai mainKomadai = new Komadai(PlayerSide.Sente);

        private StoryTurnPhase currentPhase = StoryTurnPhase.Sente;
        private BoardPos mainPos = new BoardPos(4, 2); // Thay quân Tốt giữa bàn cờ
        private BoardPos? selectedPos = null;
        private List<BoardPos> validMoves = new List<BoardPos>();

        private float trust = 0f;
        private int gold = 0;
        private int baseHearts = 3;
        private bool hasCapturedSenteKing = false;
        private int consecutiveStalemateRounds = 0;
        private bool isWaitingInput = false;
        private bool isGameEnded = false;

        private PieceType lastDefeatedType;
        private BoardPos pendingBattleTargetPos;
        private PlayerSide pendingBattleTargetOwner;

        private void Start()
        {
            if (handOverButton != null) handOverButton.onClick.AddListener(OnChooseHandOver);
            if (keepInKomadaiButton != null) keepInKomadaiButton.onClick.AddListener(OnChooseKeepInKomadai);

            if (introStoryPanel != null)
            {
                introStoryPanel.SetActive(true);
            }
            else
            {
                StartStoryBoard();
            }
        }

        /// <summary>Gắn vào nút "Tiếp tục" ở cuối cảnh cốt truyện mở đầu.</summary>
        public void OnIntroStoryFinished()
        {
            if (introStoryPanel != null) introStoryPanel.SetActive(false);
            StartStoryBoard();
        }

        public void StartStoryBoard()
        {
            board.SetupStandardBoard();
            senteKomadai.Reset();
            goteKomadai.Reset();
            mainKomadai.Reset();

            mainPos = new BoardPos(4, 2); // Đứng thay vị trí Tốt giữa bàn cờ Sente
            trust = 0f;
            gold = 0;
            hasCapturedSenteKing = false;
            consecutiveStalemateRounds = 0;
            isGameEnded = false;

            boardView.CreateGrid(HandleTileClick);
            boardView.RenderBoard(board);

            currentPhase = StoryTurnPhase.Sente;
            RefreshHUD();
            StartCoroutine(RunBotPhaseCoroutine(PlayerSide.Sente));
        }

        public bool IsUsingDefaultSkinOnly() => useDefaultSkinOnly;

        public void ToggleShopPanel()
        {
            if (shopPanel != null) shopPanel.SetActive(!shopPanel.activeSelf);
        }

        public void ToggleStatsPanel()
        {
            if (statsPanel == null) return;
            bool next = !statsPanel.activeSelf;
            statsPanel.SetActive(next);
            if (next && statsSummaryText != null)
            {
                statsSummaryText.text =
                    $"Tín nhiệm (Trust): {trust:0.0} ({StoryBalanceTable.EvaluateTrustLevel(trust)})\n" +
                    $"Vàng: {gold}\n" +
                    $"Máu tối đa: {baseHearts}\n" +
                    $"Vũ khí: {(defaultWeapon != null ? defaultWeapon.weaponName : "Kiếm gỗ")}";
            }
        }

        private void HandleTileClick(BoardPos clicked)
        {
            if (isGameEnded || currentPhase != StoryTurnPhase.Main || !isWaitingInput) return;

            if (selectedPos.HasValue && validMoves.Contains(clicked))
            {
                BoardPos from = selectedPos.Value;
                selectedPos = null;
                validMoves.Clear();
                boardView.ClearAllHighlights();

                ExecuteMainMove(from, clicked);
                return;
            }

            if (clicked.Equals(mainPos))
            {
                selectedPos = mainPos;
                validMoves = GetMainKingLikeMoves(mainPos);
                boardView.HighlightSelection(mainPos, validMoves);
            }
        }

        /// <summary>Main di chuyển 1 ô mọi hướng như quân Vua.</summary>
        private List<BoardPos> GetMainKingLikeMoves(BoardPos pos)
        {
            var result = new List<BoardPos>();
            TrustLevel lvl = StoryBalanceTable.EvaluateTrustLevel(trust);
            bool canAttackSente = (lvl <= TrustLevel.LevelMinus2_Hostile);

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    BoardPos next = new BoardPos(pos.x + dx, pos.y + dy);
                    if (!next.IsValid()) continue;

                    Piece target = board.GetPiece(next);
                    if (target == null || target.Owner == PlayerSide.Gote || canAttackSente)
                        result.Add(next);
                }
            }
            return result;
        }

        private void ExecuteMainMove(BoardPos from, BoardPos to)
        {
            Piece target = board.GetPiece(to);
            if (target != null)
            {
                // Kích hoạt Battle Mode khi Main ăn quân địch (hoặc quân Sente khi Trust <= -2)
                isWaitingInput = false;
                pendingBattleTargetPos = to;
                pendingBattleTargetOwner = target.Owner;
                BattleConfigData cfg = battleConfigs.Find(c => c != null && c.bossType == target.Type);
                battleArena.StartBattle(target.Type, cfg, defaultWeapon, baseHearts, OnBattleFinished);
                return;
            }

            board.MovePiece(from, to);
            mainPos = to;
            boardView.RenderBoard(board);
            AdvanceTurnPhase();
        }

        private void OnBattleFinished(bool won, PieceType defeatedType)
        {
            if (!won)
            {
                // Thua Battle Mode -> kết thúc nhánh
                TriggerEnding(StoryEndingType.Ending4_StalemateDraw, "Bạn đã gục ngã trong giao tranh!");
                return;
            }

            lastDefeatedType = defeatedType;
            Piece captured = board.GetPiece(pendingBattleTargetPos);
            board.SetPiece(pendingBattleTargetPos, null);
            board.MovePiece(mainPos, pendingBattleTargetPos);
            mainPos = pendingBattleTargetPos;
            boardView.RenderBoard(board);

            // Kiểm tra điều kiện Ending khi ăn Vua
            if (defeatedType == PieceType.King)
            {
                if (pendingBattleTargetOwner == PlayerSide.Sente)
                {
                    hasCapturedSenteKing = true;
                    ModifyTrust(-20f);
                }
                else
                {
                    if (hasCapturedSenteKing)
                        TriggerEnding(StoryEndingType.Ending3_UsurperVictory, "Ending 3: Kẻ Soán Ngôi — Ăn Vua Gote sau khi đã ăn Vua Sente.");
                    else if (trust >= 0f)
                        TriggerEnding(StoryEndingType.Ending1_LoyalVictory, "Ending 1: Trung Thần — Ăn Vua Gote khi Tín nhiệm >= 0.");
                    else if (StoryBalanceTable.EvaluateTrustLevel(trust) <= TrustLevel.LevelMinus2_Hostile)
                        TriggerEnding(StoryEndingType.Ending2_RogueVictory, "Ending 2: Phản Đồ Độc Lập — Ăn Vua Gote khi Tín nhiệm ở mức -2 trở xuống.");
                    else
                        TriggerEnding(StoryEndingType.Ending1_LoyalVictory, "Chiến thắng!");
                    return;
                }
            }

            // Hiện lựa chọn Hậu chiến
            PieceRewardInfo info = StoryBalanceTable.GetInfo(defeatedType);
            if (handOverLabel != null)
                handOverLabel.text = $"Giao cho Lãnh chúa (+{info.goldReward} Vàng, +{info.trustScore:0.0} Trust)";
            if (keepLabel != null)
                keepLabel.text = $"Giữ vào Komadai ({-1.5f * info.trustScore:0.0} Trust)";
            if (postBattleChoicePanel != null)
                postBattleChoicePanel.SetActive(true);
        }

        private void OnChooseHandOver()
        {
            PieceRewardInfo info = StoryBalanceTable.GetInfo(lastDefeatedType);
            gold += info.goldReward;
            ModifyTrust(info.trustScore);

            // Từ Bạc trở xuống 90% bị loại khỏi bàn cờ; từ Vàng trở lên đưa vào Komadai của Sente
            bool isGoldOrHigher = lastDefeatedType == PieceType.Gold ||
                                  lastDefeatedType == PieceType.Bishop ||
                                  lastDefeatedType == PieceType.Rook;
            if (isGoldOrHigher || UnityEngine.Random.value > 0.9f)
                senteKomadai.AddPiece(lastDefeatedType);

            ClosePostBattleChoice();
        }

        private void OnChooseKeepInKomadai()
        {
            PieceRewardInfo info = StoryBalanceTable.GetInfo(lastDefeatedType);
            ModifyTrust(-1.5f * info.trustScore);
            mainKomadai.AddPiece(lastDefeatedType);
            ClosePostBattleChoice();
        }

        private void ClosePostBattleChoice()
        {
            if (postBattleChoicePanel != null) postBattleChoicePanel.SetActive(false);
            RefreshHUD();
            AdvanceTurnPhase();
        }

        private IEnumerator RunBotPhaseCoroutine(PlayerSide side)
        {
            yield return new WaitForSeconds(0.45f);
            if (isGameEnded) yield break;

            // Độ thông minh Bot giảm nhẹ khi Main giữ nhiều quân trong Komadai
            BotDifficulty diff = mainKomadai.GetCount(PieceType.Pawn) + mainKomadai.GetCount(PieceType.Rook) >= 3
                ? BotDifficulty.Easy
                : BotDifficulty.Medium;

            Komadai ownHand = side == PlayerSide.Sente ? senteKomadai : goteKomadai;
            Komadai oppHand = side == PlayerSide.Sente ? goteKomadai : senteKomadai;
            BotMove? move = bot.ChooseMove(board, ownHand, oppHand, side, ruleValidator, diff);

            if (!move.HasValue)
            {
                consecutiveStalemateRounds++;
                if (consecutiveStalemateRounds >= 3)
                {
                    TriggerEnding(StoryEndingType.Ending4_StalemateDraw, "Ending 4: Hòa — Một bên hết nước đi hợp lệ 3 lần liên tiếp.");
                    yield break;
                }
            }
            else
            {
                consecutiveStalemateRounds = 0;
                BotMove m = move.Value;
                if (m.IsDrop)
                {
                    ownHand.RemovePiece(m.PieceType);
                    board.SetPiece(m.To, PieceFactory.Create(m.PieceType, side));
                }
                else
                {
                    Piece target = board.GetPiece(m.To);
                    if (m.To.Equals(mainPos))
                    {
                        // Bị địch tấn công -> vào Battle Mode
                        pendingBattleTargetPos = m.To;
                        pendingBattleTargetOwner = side;
                        BattleConfigData cfg = battleConfigs.Find(c => c != null && c.bossType == board.GetPiece(m.From)?.Type);
                        battleArena.StartBattle(board.GetPiece(m.From).Type, cfg, defaultWeapon, baseHearts, OnBattleFinished);
                        yield break;
                    }

                    board.MovePiece(m.From, m.To);
                    if (target != null) ownHand.AddPiece(target.Type);
                }
                boardView.RenderBoard(board);
            }

            AdvanceTurnPhase();
        }

        private void AdvanceTurnPhase()
        {
            if (isGameEnded) return;

            currentPhase = currentPhase switch
            {
                StoryTurnPhase.Sente => StoryTurnPhase.Main,
                StoryTurnPhase.Main  => StoryTurnPhase.Gote,
                _                    => StoryTurnPhase.Sente
            };

            RefreshHUD();

            if (currentPhase == StoryTurnPhase.Main)
                isWaitingInput = true;
            else
                StartCoroutine(RunBotPhaseCoroutine(currentPhase == StoryTurnPhase.Sente ? PlayerSide.Sente : PlayerSide.Gote));
        }

        private void ModifyTrust(float delta)
        {
            trust = Mathf.Clamp(trust + delta, -20f, 20f);
        }

        private void TriggerEnding(StoryEndingType type, string desc)
        {
            isGameEnded = true;
            StopAllCoroutines();
            if (endingPanel != null) endingPanel.SetActive(true);
            if (endingTitleText != null) endingTitleText.text = type.ToString();
            if (endingDescText != null) endingDescText.text = desc;
        }

        private void RefreshHUD()
        {
            if (turnText != null) turnText.text = $"Lượt: {currentPhase}";
            if (trustText != null) trustText.text = $"Trust: {trust:0.0} ({StoryBalanceTable.EvaluateTrustLevel(trust)})";
            if (goldText != null) goldText.text = $"Vàng: {gold}";
        }
    }
}