/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Shogi.View;
using Shogi.UI;

namespace Shogi.Core
{
    public enum GameState { PreGame, Playing, WaitingForPromotion, GameOver }

    /// <summary>
    /// Điều phối vòng đời trận đấu (Facade), hỗ trợ 1v1 Bot, 2P Local và xoay bàn cờ tự động.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        [Header("Views & UI")]
        [SerializeField] private BoardView boardView;
        [SerializeField] private KomadaiUI senteKomadaiUI;
        [SerializeField] private KomadaiUI goteKomadaiUI;
        [SerializeField] private PromotionPopupUI promotionPopupUI;
        [SerializeField] private MatchTimerUI matchTimerUI;

        [Header("Audio & Bot")]
        [SerializeField] private SoundManager soundManager;
        [SerializeField] private bool startImmediately = true;
        [SerializeField] private float botThinkingDelay = 0.45f;

        public event Action OnGameStarted;
        public event Action<PlayerSide> OnTurnChanged;
        public event Action<PlayerSide?> OnCheckStateChanged;
        public event Action<PlayerSide?, string> OnGameOver;
        public event Action<List<string>> OnKifuUpdated;
        public event Action<GameState> OnStateChanged;

        public GameState State { get; private set; } = GameState.PreGame;
        public PlayerSide CurrentTurn { get; private set; } = PlayerSide.Sente;
        public GameMode CurrentMode { get; private set; } = GameMode.VsBot;
        public BotDifficulty CurrentDifficulty { get; private set; } = BotDifficulty.Medium;
        public PlayerSide HumanSide { get; private set; } = PlayerSide.Sente;
        public bool IsVsBot => CurrentMode == GameMode.VsBot;
        public IAudioService Audio => soundManager;

        private readonly ShogiBoard board = new ShogiBoard();
        private readonly RuleValidator ruleValidator = new RuleValidator();
        private readonly RepetitionTracker repetitionTracker = new RepetitionTracker();
        private readonly IShogiAI botAI = new ShogiBot();
        private readonly ISaveRepository saveRepository = new PlayerPrefsSaveRepository();
        private readonly Komadai senteKomadai = new Komadai(PlayerSide.Sente);
        private readonly Komadai goteKomadai = new Komadai(PlayerSide.Gote);
        private readonly Stack<MoveCommand> moveHistory = new Stack<MoveCommand>();
        private readonly List<string> loadedKifuPrefix = new List<string>();

        private BoardPos? selectedBoardPos;
        private PieceType? selectedDropType;
        private List<BoardPos> currentValidTargets = new List<BoardPos>();

        private PendingPromotion pendingPromotion;
        private Coroutine botCoroutine;

        private sealed class PendingPromotion
        {
            public BoardPos From;
            public BoardPos To;
            public Piece Piece;
            public Piece Captured;
            public PlayerSide CapturedOriginalOwner;
            public bool CapturedWasPromoted;
        }

        private void Start()
        {
            boardView.CreateGrid(HandleTileClick);
            senteKomadaiUI?.Bind(senteKomadai, HandleKomadaiClick);
            goteKomadaiUI?.Bind(goteKomadai, HandleKomadaiClick);

            if (GameConfig.LoadSavedMatchOnStart && saveRepository.HasSavedMatch())
            {
                GameConfig.LoadSavedMatchOnStart = false;
                if (LoadSavedMatch()) return;
            }

            GameConfig.LoadSavedMatchOnStart = false;
            if (GameConfig.Mode == GameMode.LocalPvP)
            {
                StartNewMatch(GameMode.LocalPvP, SidePreference.Sente, GameConfig.Difficulty);
            }
            else if (startImmediately)
            {
                StartNewMatch(GameMode.VsBot, GameConfig.PlayerSidePref, GameConfig.Difficulty);
            }
            else
            {
                PreparePreGameBoard();
            }
        }

        public void StartNewMatch(GameMode mode, SidePreference sidePref, BotDifficulty difficulty)
        {
            GameConfig.Mode = mode;
            GameConfig.PlayerSidePref = sidePref;
            GameConfig.Difficulty = difficulty;

            CurrentMode = mode;
            CurrentDifficulty = difficulty;
            HumanSide = GameConfig.ResolvePlayerSide(sidePref);
            RestartGame();
        }

        [ContextMenu("Restart Game")]
        public void RestartGame()
        {
            ResetRuntimeState();
            saveRepository.ClearSavedMatch();
            board.SetupStandardBoard();
            CurrentTurn = PlayerSide.Sente;
            repetitionTracker.Record(board, senteKomadai, goteKomadai, CurrentTurn);

            SetState(GameState.Playing);
            boardView.SetCheckHighlight(null);
            boardView.SetLastMoveHighlight(null, null);
            UpdateBoardOrientation();
            boardView.RenderBoard(board);

            OnGameStarted?.Invoke();
            OnCheckStateChanged?.Invoke(null);
            OnTurnChanged?.Invoke(CurrentTurn);
            NotifyKifuUpdated();
            TryScheduleBotTurn();
        }

        [ContextMenu("Undo Last Move")]
        public void UndoLastMove()
        {
            if (State == GameState.WaitingForPromotion || State == GameState.PreGame || moveHistory.Count == 0)
                return;
            if (IsVsBot && CurrentTurn == HumanSide && moveHistory.Count == 1 && moveHistory.Peek().Mover != HumanSide)
                return;

            StopBotTurn();
            ClearSelection();

            PerformSingleUndo();
            if (IsVsBot && CurrentTurn != HumanSide && moveHistory.Count > 0)
                PerformSingleUndo();

            SetState(GameState.Playing);
            UpdateBoardOrientation();
            boardView.RenderBoard(board);
            UpdateBoardStatusMarkers();
            OnTurnChanged?.Invoke(CurrentTurn);
            NotifyKifuUpdated();

            if (moveHistory.Count == 0 && loadedKifuPrefix.Count == 0)
                saveRepository.ClearSavedMatch();
            else
                PersistMatch();
        }

        [ContextMenu("Resign Current Turn")]
        public void Resign()
        {
            if (State == GameState.GameOver || State == GameState.PreGame) return;
            StopBotTurn();
            ClearSelection();
            pendingPromotion = null;
            promotionPopupUI?.Hide();

            PlayerSide resigner = (IsVsBot && CurrentTurn != HumanSide) ? HumanSide : CurrentTurn;
            EndGame(RuleValidator.OpponentOf(resigner), $"{resigner} resigned");
        }

        public void TriggerTimeout(PlayerSide timedOutSide)
        {
            if (State == GameState.GameOver || State == GameState.PreGame) return;
            StopBotTurn();
            ClearSelection();
            pendingPromotion = null;
            promotionPopupUI?.Hide();

            EndGame(RuleValidator.OpponentOf(timedOutSide), $"{timedOutSide} timed out");
        }

        public void CancelSelection() => ClearSelection();

        public void PersistMatch()
        {
            if (State != GameState.Playing && State != GameState.WaitingForPromotion) return;
            ClockSnapshot? clock = matchTimerUI != null ? matchTimerUI.GetClockSnapshot() : null;
            saveRepository.SaveMatch(
                board, senteKomadai, goteKomadai, CurrentTurn,
                CurrentMode, CurrentDifficulty, HumanSide, GetKifuLines(), clock);
        }

        public List<string> GetKifuLines()
        {
            var lines = new List<string>(loadedKifuPrefix);
            MoveCommand[] ordered = moveHistory.ToArray();
            Array.Reverse(ordered);

            int offset = loadedKifuPrefix.Count;
            for (int i = 0; i < ordered.Length; i++)
                lines.Add(ordered[i].ToKifuString(offset + i + 1));
            return lines;
        }

        private void PreparePreGameBoard()
        {
            ResetRuntimeState();
            board.SetupStandardBoard();
            boardView.SetCheckHighlight(null);
            boardView.SetLastMoveHighlight(null, null);
            boardView.SetFlipped(false);
            boardView.RenderBoard(board);
            SetState(GameState.PreGame);
            NotifyKifuUpdated();
        }

        private bool LoadSavedMatch()
        {
            MatchSaveData data = saveRepository.LoadMatchData();
            if (data == null) return false;

            ResetRuntimeState();
            if (data.kifuLines != null) loadedKifuPrefix.AddRange(data.kifuLines);

            CurrentMode = (GameMode)data.mode;
            CurrentDifficulty = (BotDifficulty)data.difficulty;
            HumanSide = (PlayerSide)data.humanSide;
            CurrentTurn = (PlayerSide)data.currentTurn;

            saveRepository.ApplyMatchData(data, board, senteKomadai, goteKomadai);
            repetitionTracker.Record(board, senteKomadai, goteKomadai, CurrentTurn);

            SetState(GameState.Playing);
            UpdateBoardOrientation();
            boardView.RenderBoard(board);
            UpdateBoardStatusMarkers();

            if (data.hasClockData && matchTimerUI != null)
            {
                float elapsed = 0f;
                if (data.savedUtcTicks > 0)
                    elapsed = (float)(DateTime.UtcNow - new DateTime(data.savedUtcTicks, DateTimeKind.Utc)).TotalSeconds;

                var snap = new ClockSnapshot
                {
                    SenteRemaining = data.senteRemaining,
                    GoteRemaining = data.goteRemaining,
                    SenteByoyomiLeft = data.senteByoyomiLeft,
                    GoteByoyomiLeft = data.goteByoyomiLeft,
                    SenteInByoyomi = data.senteInByoyomi,
                    GoteInByoyomi = data.goteInByoyomi
                };
                matchTimerUI.RestoreClockSnapshot(snap, CurrentTurn, elapsed);
            }

            OnGameStarted?.Invoke();
            OnTurnChanged?.Invoke(CurrentTurn);
            NotifyKifuUpdated();
            TryScheduleBotTurn();
            return true;
        }

        private void ResetRuntimeState()
        {
            StopBotTurn();
            ClearSelection();
            pendingPromotion = null;
            promotionPopupUI?.Hide();
            moveHistory.Clear();
            loadedKifuPrefix.Clear();
            repetitionTracker.Reset();
            senteKomadai.Reset();
            goteKomadai.Reset();
        }

        private void PerformSingleUndo()
        {
            repetitionTracker.UndoLast();
            MoveCommand lastMove = moveHistory.Pop();

            bool moverWasHuman = !IsVsBot || lastMove.Mover == HumanSide;
            if (moverWasHuman)
            {
                if (lastMove.CapturedPiece != null) saveRepository.RevertCapture();
                if (lastMove.Promoted) saveRepository.RevertPromotion();
            }

            lastMove.Undo(board, senteKomadai, goteKomadai);
            CurrentTurn = lastMove.Mover;
        }

        private void UpdateBoardOrientation()
        {
            bool shouldFlip = IsVsBot
                ? (HumanSide == PlayerSide.Gote)
                : (CurrentTurn == PlayerSide.Gote);
            boardView.SetFlipped(shouldFlip);
        }

        private bool IsHumanTurn() => !IsVsBot || CurrentTurn == HumanSide;

        private void HandleTileClick(BoardPos clickedPos)
        {
            if (State != GameState.Playing || !IsHumanTurn()) return;

            if (selectedDropType.HasValue)
            {
                if (currentValidTargets.Contains(clickedPos))
                {
                    PieceType dropType = selectedDropType.Value;
                    ClearSelection();
                    ExecuteDrop(dropType, clickedPos);
                    return;
                }
                TrySelectOwnPieceOrClear(clickedPos);
                return;
            }

            if (selectedBoardPos.HasValue)
            {
                if (currentValidTargets.Contains(clickedPos))
                {
                    BoardPos fromPos = selectedBoardPos.Value;
                    ClearSelection();
                    ExecuteMove(fromPos, clickedPos);
                    return;
                }
                if (clickedPos.Equals(selectedBoardPos.Value))
                {
                    ClearSelection();
                    return;
                }
            }

            TrySelectOwnPieceOrClear(clickedPos);
        }

        private void TrySelectOwnPieceOrClear(BoardPos pos)
        {
            Piece piece = board.GetPiece(pos);
            if (piece != null && piece.Owner == CurrentTurn) SelectBoardPiece(pos);
            else ClearSelection();
        }

        private void HandleKomadaiClick(PlayerSide clickedSide, PieceType pieceType)
        {
            if (State != GameState.Playing || !IsHumanTurn() || clickedSide != CurrentTurn) return;

            Komadai activeHand = GetKomadai(CurrentTurn);
            if (activeHand.GetCount(pieceType) <= 0) return;

            if (selectedDropType.HasValue && selectedDropType.Value == pieceType)
            {
                ClearSelection();
                return;
            }

            ClearSelection();
            selectedDropType = pieceType;
            currentValidTargets = ruleValidator.GetLegalDropMoves(board, pieceType, CurrentTurn, activeHand);
            boardView.HighlightDrops(currentValidTargets);
            GetKomadaiUI(CurrentTurn)?.SetSelectedSlot(pieceType);
        }

        private void SelectBoardPiece(BoardPos pos)
        {
            ClearSelection();
            selectedBoardPos = pos;
            currentValidTargets = ruleValidator.GetLegalMoves(board, pos);

            var quietMoves = new List<BoardPos>();
            var captureMoves = new List<BoardPos>();
            foreach (BoardPos target in currentValidTargets)
            {
                if (board.IsEmpty(target)) quietMoves.Add(target);
                else captureMoves.Add(target);
            }
            boardView.HighlightSelection(pos, quietMoves, captureMoves);
        }

        private void ExecuteMove(BoardPos from, BoardPos to, bool? forcedPromotion = null)
        {
            Piece movingPiece = board.GetPiece(from);
            Piece captured = board.MovePiece(from, to);

            PlayerSide capOwner = PlayerSide.Sente;
            bool capPromoted = false;
            if (captured != null)
            {
                capOwner = captured.Owner;
                capPromoted = captured.IsPromoted;

                if (captured != null)
                {
                    if (captured.Type == PieceType.King)
                    {
                        // Luật Shogi không cho phép ăn Vua trực tiếp (trận đấu luôn kết thúc bằng Checkmate).
                        board.SetPiece(from, movingPiece);
                        board.SetPiece(to, captured);
                        return;
                    }

                    capOwner = captured.Owner;
                    capPromoted = captured.IsPromoted;
                    captured.ChangeOwner(CurrentTurn);
                    GetKomadai(CurrentTurn).AddPiece(captured.Type);
                }

                captured.ChangeOwner(CurrentTurn);
                GetKomadai(CurrentTurn).AddPiece(captured.Type);
            }

            boardView.SetCheckHighlight(null);

            if (ruleValidator.MustPromoteMove(movingPiece, from, to))
            {
                movingPiece.Promote();
                FinalizeMove(MoveCommand.CreateBoardMove(from, to, CurrentTurn, movingPiece.Type, true, captured, capOwner, capPromoted), captured != null, true);
                return;
            }

            if (ruleValidator.CanPromoteMove(movingPiece, from, to))
            {
                if (forcedPromotion.HasValue)
                {
                    if (forcedPromotion.Value) movingPiece.Promote();
                    FinalizeMove(MoveCommand.CreateBoardMove(from, to, CurrentTurn, movingPiece.Type, forcedPromotion.Value, captured, capOwner, capPromoted), captured != null, forcedPromotion.Value);
                    return;
                }

                if (promotionPopupUI != null)
                {
                    pendingPromotion = new PendingPromotion
                    {
                        From = from, To = to, Piece = movingPiece,
                        Captured = captured, CapturedOriginalOwner = capOwner, CapturedWasPromoted = capPromoted
                    };
                    SetState(GameState.WaitingForPromotion);
                    boardView.RenderBoard(board);
                    promotionPopupUI.Show(
                        boardView.GetPieceSprite(movingPiece.Type, true),
                        boardView.GetPieceSprite(movingPiece.Type, false),
                        HandlePromotionDecision);
                    return;
                }
            }

            FinalizeMove(MoveCommand.CreateBoardMove(from, to, CurrentTurn, movingPiece.Type, false, captured, capOwner, capPromoted), captured != null, false);
        }

        private void HandlePromotionDecision(bool shouldPromote)
        {
            if (State != GameState.WaitingForPromotion || pendingPromotion == null) return;

            PendingPromotion p = pendingPromotion;
            pendingPromotion = null;
            if (shouldPromote) p.Piece.Promote();

            promotionPopupUI?.Hide();
            SetState(GameState.Playing);
            FinalizeMove(
                MoveCommand.CreateBoardMove(p.From, p.To, CurrentTurn, p.Piece.Type, shouldPromote, p.Captured, p.CapturedOriginalOwner, p.CapturedWasPromoted),
                p.Captured != null,
                shouldPromote);
        }

        private void ExecuteDrop(PieceType type, BoardPos to)
        {
            if (!GetKomadai(CurrentTurn).RemovePiece(type)) return;
            board.SetPiece(to, PieceFactory.Create(type, CurrentTurn));
            boardView.SetCheckHighlight(null);
            FinalizeMove(MoveCommand.CreateDrop(to, CurrentTurn, type), false, false);
        }

        private void FinalizeMove(MoveCommand command, bool didCapture, bool didPromote)
        {
            bool moverWasHuman = !IsVsBot || command.Mover == HumanSide;
            if (moverWasHuman)
            {
                if (didCapture) saveRepository.RecordCapture();
                if (didPromote) saveRepository.RecordPromotion();
            }

            moveHistory.Push(command);
            Debug.Log($"[KIFU] {command.ToKifuString(loadedKifuPrefix.Count + moveHistory.Count)}");

            CurrentTurn = RuleValidator.OpponentOf(CurrentTurn);
            int repetitionCount = repetitionTracker.Record(board, senteKomadai, goteKomadai, CurrentTurn);

            UpdateBoardOrientation();
            boardView.RenderBoard(board);
            boardView.SetLastMoveHighlight(command.From, command.To);
            NotifyKifuUpdated();

            bool inCheck = ruleValidator.IsInCheck(board, CurrentTurn);
            boardView.SetCheckHighlight(inCheck ? board.FindKing(CurrentTurn) : null);
            OnCheckStateChanged?.Invoke(inCheck ? CurrentTurn : null);

            if (inCheck) Audio?.PlayCheck();
            else if (didPromote) Audio?.PlayPromote();
            else if (didCapture) Audio?.PlayCapture();
            else Audio?.PlayMove();

            if (!ruleValidator.HasAnyLegalAction(board, CurrentTurn, GetKomadai(CurrentTurn)))
            {
                EndGame(RuleValidator.OpponentOf(CurrentTurn), inCheck ? "Checkmate" : "No legal moves");
                return;
            }

            if (repetitionCount >= 4)
            {
                EndGame(null, "Draw (Repetition)");
                return;
            }

            PersistMatch();
            OnTurnChanged?.Invoke(CurrentTurn);
            TryScheduleBotTurn();
        }

        private void TryScheduleBotTurn()
        {
            if (!IsVsBot || CurrentTurn == HumanSide || State != GameState.Playing) return;
            StopBotTurn();
            botCoroutine = StartCoroutine(BotTurnCoroutine());
        }

        private void StopBotTurn()
        {
            if (botCoroutine == null) return;
            StopCoroutine(botCoroutine);
            botCoroutine = null;
        }

        private IEnumerator BotTurnCoroutine()
        {
            yield return new WaitForSeconds(botThinkingDelay);
            if (State != GameState.Playing || !IsVsBot || CurrentTurn == HumanSide)
            {
                botCoroutine = null;
                yield break;
            }

            BotMove? chosen = botAI.ChooseMove(
                board, GetKomadai(CurrentTurn), GetKomadai(RuleValidator.OpponentOf(CurrentTurn)),
                CurrentTurn, ruleValidator, CurrentDifficulty);
            botCoroutine = null;

            if (!chosen.HasValue)
            {
                bool inCheck = ruleValidator.IsInCheck(board, CurrentTurn);
                EndGame(RuleValidator.OpponentOf(CurrentTurn), inCheck ? "Checkmate" : "No legal moves");
                yield break;
            }

            BotMove move = chosen.Value;
            if (move.IsDrop) ExecuteDrop(move.PieceType, move.To);
            else ExecuteMove(move.From, move.To, move.Promote);
        }

        private void UpdateBoardStatusMarkers()
        {
            bool inCheck = ruleValidator.IsInCheck(board, CurrentTurn);
            boardView.SetCheckHighlight(inCheck ? board.FindKing(CurrentTurn) : null);
            OnCheckStateChanged?.Invoke(inCheck ? CurrentTurn : null);

            if (moveHistory.Count > 0)
            {
                MoveCommand top = moveHistory.Peek();
                boardView.SetLastMoveHighlight(top.From, top.To);
            }
            else
            {
                boardView.SetLastMoveHighlight(null, null);
            }
        }

        private void EndGame(PlayerSide? winner, string reason)
        {
            StopBotTurn();
            saveRepository.ClearSavedMatch();
            saveRepository.RecordMatchResult(IsVsBot, winner, HumanSide, CurrentDifficulty);
            SetState(GameState.GameOver);

            if (winner.HasValue)
            {
                if (!IsVsBot || winner.Value == HumanSide) Audio?.PlayWin();
                else Audio?.PlayLose();
            }
            OnGameOver?.Invoke(winner, reason);
        }

        private void SetState(GameState newState)
        {
            State = newState;
            OnStateChanged?.Invoke(newState);
        }

        private void NotifyKifuUpdated() => OnKifuUpdated?.Invoke(GetKifuLines());
        private Komadai GetKomadai(PlayerSide side) => side == PlayerSide.Sente ? senteKomadai : goteKomadai;
        private KomadaiUI GetKomadaiUI(PlayerSide side) => side == PlayerSide.Sente ? senteKomadaiUI : goteKomadaiUI;

        private void ClearSelection()
        {
            selectedBoardPos = null;
            selectedDropType = null;
            currentValidTargets.Clear();
            boardView.ClearAllHighlights();
            senteKomadaiUI?.ClearSelection();
            goteKomadaiUI?.ClearSelection();
        }
    }
}