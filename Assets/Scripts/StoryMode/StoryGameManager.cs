using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;
using Shogi.Core;
using Shogi.View;

namespace Shogi.StoryMode
{
    public sealed class StoryGameManager : MonoBehaviour
    {
        [Header("Developer Options")]
        [SerializeField] private bool useDefaultSkinOnly = true;

        [Header("Core References")]
        [SerializeField] private BoardView boardView;
        [SerializeField] private BattleArenaController battleArena;
        [SerializeField] private string menuSceneName = "MenuScene";

        [Header("Top/Right HUD (Optional)")]
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button homeButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button statsButton;
        [SerializeField] private GameObject settingsPanel;

        [Header("Story UI Panels")]
        [SerializeField] private GameObject introStoryPanel;
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private GameObject statsPanel;
        [SerializeField] private GameObject postBattleChoicePanel;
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

        private StoryTurnPhase currentPhase = StoryTurnPhase.Main;
        private BoardPos mainPos = new BoardPos(4, 2);
        private BoardPos? selectedPos = null;
        private List<BoardPos> validMoves = new List<BoardPos>();

        private float trust = 0f;
        private int gold = 0;
        private int baseHearts = 3;
        private bool hasCapturedSenteKing = false;
        private bool isWaitingInput = false;
        private bool isInBattle = false;
        private bool isGameEnded = false;

        private PieceType lastDefeatedType;
        private BoardPos pendingBattleTargetPos;
        private PlayerSide pendingBattleTargetOwner;

        private void Start()
        {
            if (handOverButton != null) handOverButton.onClick.AddListener(OnChooseHandOver);
            if (keepInKomadaiButton != null) keepInKomadaiButton.onClick.AddListener(OnChooseKeepInKomadai);

            if (settingsButton != null) settingsButton.onClick.AddListener(ToggleSettingsPanel);
            if (homeButton != null) homeButton.onClick.AddListener(ReturnToMenuWithoutSaving);
            if (shopButton != null) shopButton.onClick.AddListener(ToggleShopPanel);
            if (statsButton != null) statsButton.onClick.AddListener(ToggleStatsPanel);

            if (introStoryPanel != null)
            {
                introStoryPanel.SetActive(true);
            }
            else
            {
                StartStoryBoard();
            }
        }

        private void Update()
        {
            if (!isInBattle && !isGameEnded && Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
            {
                EnterBattleMode(PieceType.Pawn, mainPos, PlayerSide.Gote);
            }
        }

        public void OnIntroStoryFinished()
        {
            if (introStoryPanel != null) introStoryPanel.SetActive(false);
            StartStoryBoard();
        }

        public void StartStoryBoard()
        {
            StopAllCoroutines();
            board.SetupStandardBoard();
            senteKomadai.Reset();
            goteKomadai.Reset();
            mainKomadai.Reset();

            mainPos = new BoardPos(4, 2);
            trust = 0f;
            gold = 0;
            hasCapturedSenteKing = false;
            isInBattle = false;
            isGameEnded = false;
            selectedPos = null;
            validMoves.Clear();

            boardView.CreateGrid(HandleTileClick);
            boardView.RenderBoard(board);
            boardView.ClearAllHighlights();

            currentPhase = StoryTurnPhase.Main;
            isWaitingInput = true;
            RefreshHUD();
            boardView.HighlightSelection(mainPos, GetMainKingLikeMoves(mainPos));
        }

        public bool IsUsingDefaultSkinOnly() => useDefaultSkinOnly;

        public void ToggleSettingsPanel()
        {
            if (settingsPanel != null) settingsPanel.SetActive(!settingsPanel.activeSelf);
        }

        public void ToggleShopPanel()
        {
            if (shopPanel != null) shopPanel.SetActive(!shopPanel.activeSelf);
            RefreshHUD();
        }

        public void ToggleStatsPanel()
        {
            if (statsPanel != null) statsPanel.SetActive(!statsPanel.activeSelf);
            RefreshHUD();
        }

        public void ReturnToMenuWithoutSaving()
        {
            StopAllCoroutines();
            SceneManager.LoadScene(menuSceneName);
        }

        private void HandleTileClick(BoardPos clicked)
        {
            if (isGameEnded || isInBattle || currentPhase != StoryTurnPhase.Main || !isWaitingInput)
                return;

            if (selectedPos.HasValue && validMoves.Contains(clicked))
            {
                BoardPos from = selectedPos.Value;
                ClearSelection();
                ExecuteMainMove(from, clicked);
                return;
            }

            if (selectedPos.HasValue)
            {
                ClearSelection();
                return;
            }

            if (clicked.Equals(mainPos))
            {
                selectedPos = mainPos;
                validMoves = GetMainKingLikeMoves(mainPos);
                boardView.HighlightSelection(mainPos, validMoves);
            }
        }

        private void ClearSelection()
        {
            selectedPos = null;
            validMoves.Clear();
            boardView.ClearAllHighlights();
        }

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
                EnterBattleMode(target.Type, to, target.Owner);
                return;
            }

            board.MovePiece(from, to);
            mainPos = to;
            boardView.RenderBoard(board);
            AdvanceTurnPhase();
        }

        public void EnterBattleMode(PieceType enemyType, BoardPos targetPos, PlayerSide targetOwner)
        {
            isWaitingInput = false;
            isInBattle = true;
            StopAllCoroutines();
            ClearSelection();

            pendingBattleTargetPos = targetPos;
            pendingBattleTargetOwner = targetOwner;

            if (battleArena == null)
            {
                Debug.LogWarning("[StoryMode] Chưa gắn BattleArenaController! Tạm coi như thắng.");
                OnBattleFinished(true, enemyType);
                return;
            }

            BattleConfigData cfg = battleConfigs.Find(c => c != null && c.bossType == enemyType);
            battleArena.StartBattle(enemyType, cfg, defaultWeapon, baseHearts, OnBattleFinished);
        }

        private void OnBattleFinished(bool won, PieceType defeatedType)
        {
            isInBattle = false;

            if (!won)
            {
                TriggerEnding(StoryEndingType.Ending4_StalemateDraw, "Ending 4: Bạn đã gục ngã trong giao tranh!");
                return;
            }

            lastDefeatedType = defeatedType;
            if (!pendingBattleTargetPos.Equals(mainPos))
            {
                board.SetPiece(pendingBattleTargetPos, null);
                board.MovePiece(mainPos, pendingBattleTargetPos);
                mainPos = pendingBattleTargetPos;
            }
            boardView.RenderBoard(board);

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
                        TriggerEnding(StoryEndingType.Ending3_UsurperVictory, "Ending 3: Kẻ Soán Ngôi");
                    else if (trust >= 0f)
                        TriggerEnding(StoryEndingType.Ending1_LoyalVictory, "Ending 1: Trung Thần");
                    else if (StoryBalanceTable.EvaluateTrustLevel(trust) <= TrustLevel.LevelMinus2_Hostile)
                        TriggerEnding(StoryEndingType.Ending2_RogueVictory, "Ending 2: Phản Đồ Độc Lập");
                    else
                        TriggerEnding(StoryEndingType.Ending1_LoyalVictory, "Ending 1: Trung Thần");
                    return;
                }
            }

            if (postBattleChoicePanel == null)
            {
                OnChooseHandOver();
                return;
            }

            PieceRewardInfo info = StoryBalanceTable.GetInfo(defeatedType);
            if (handOverLabel != null)
                handOverLabel.text = $"Giao cho Lãnh chúa (+{info.goldReward} Vàng, +{info.trustScore:0.0} Trust)";
            if (keepLabel != null)
                keepLabel.text = $"Giữ vào Komadai ({-1.5f * info.trustScore:0.0} Trust)";
            postBattleChoicePanel.SetActive(true);
        }

        private void OnChooseHandOver()
        {
            PieceRewardInfo info = StoryBalanceTable.GetInfo(lastDefeatedType);
            gold += info.goldReward;
            ModifyTrust(info.trustScore);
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
            if (isGameEnded || isInBattle) yield break;

            Piece mainPieceRef = board.GetPiece(mainPos);
            bool hideMainFromSente = (side == PlayerSide.Sente && mainPieceRef != null);
            if (hideMainFromSente) board.SetPiece(mainPos, null);

            Komadai ownHand = side == PlayerSide.Sente ? senteKomadai : goteKomadai;
            Komadai oppHand = side == PlayerSide.Sente ? goteKomadai : senteKomadai;
            BotMove? move = bot.ChooseMove(board, ownHand, oppHand, side, ruleValidator, BotDifficulty.Medium);

            if (hideMainFromSente) board.SetPiece(mainPos, mainPieceRef);

            if (move.HasValue)
            {
                BotMove m = move.Value;
                if (m.IsDrop)
                {
                    if (!m.To.Equals(mainPos))
                    {
                        ownHand.RemovePiece(m.PieceType);
                        board.SetPiece(m.To, PieceFactory.Create(m.PieceType, side));
                    }
                }
                else
                {
                    Piece movingPiece = board.GetPiece(m.From);
                    if (m.To.Equals(mainPos) && movingPiece != null && side == PlayerSide.Gote)
                    {
                        EnterBattleMode(movingPiece.Type, m.To, side);
                        yield break;
                    }

                    Piece target = board.GetPiece(m.To);
                    if (!m.To.Equals(mainPos))
                    {
                        board.MovePiece(m.From, m.To);
                        if (target != null) ownHand.AddPiece(target.Type);
                    }
                }
                boardView.RenderBoard(board);
            }

            AdvanceTurnPhase();
        }

        private void AdvanceTurnPhase()
        {
            if (isGameEnded || isInBattle) return;

            currentPhase = currentPhase switch
            {
                StoryTurnPhase.Main  => StoryTurnPhase.Gote,
                StoryTurnPhase.Gote  => StoryTurnPhase.Sente,
                _                    => StoryTurnPhase.Main
            };

            RefreshHUD();

            if (currentPhase == StoryTurnPhase.Main)
            {
                isWaitingInput = true;
                boardView.HighlightSelection(mainPos, GetMainKingLikeMoves(mainPos));
            }
            else
            {
                StartCoroutine(RunBotPhaseCoroutine(currentPhase == StoryTurnPhase.Sente ? PlayerSide.Sente : PlayerSide.Gote));
            }
        }

        private void ModifyTrust(float delta)
        {
            trust = Mathf.Clamp(trust + delta, -20f, 20f);
        }

        private void TriggerEnding(StoryEndingType type, string desc)
        {
            isGameEnded = true;
            isInBattle = false;
            isWaitingInput = false;
            StopAllCoroutines();

            if (endingPanel != null) endingPanel.SetActive(true);
            if (endingTitleText != null) endingTitleText.text = type.ToString();
            if (endingDescText != null) endingDescText.text = desc;
        }

        private void RefreshHUD()
        {
            if (turnText != null) turnText.text = $"Lượt: {currentPhase}";
            if (trustText != null) trustText.text = $"Trust: {trust:0.0} ({StoryBalanceTable.EvaluateTrustLevel(trust)})";
            if (goldText != null) goldText.text = $"Gold: {gold}";
            if (statsSummaryText != null)
            {
                statsSummaryText.text = $"Trust: {trust:0.0}\nGold: {gold}\nHP: {baseHearts}";
            }
        }
    }
}