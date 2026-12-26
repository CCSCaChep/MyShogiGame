/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

using System;
using System.Collections.Generic;

namespace Shogi.Core
{
    /// <summary>
    /// Cài đặt AI Shogi với 3 mức độ: Easy, Medium và Hard (Minimax Alpha-Beta).
    /// </summary>
    public sealed class ShogiBot : IShogiAI
    {
        private const int MaxSearchNodes = 25000;
        private const int CheckmateScore = 100000;

        private static readonly PieceType[] DroppableTypes =
        {
            PieceType.Rook, PieceType.Bishop, PieceType.Gold,
            PieceType.Silver, PieceType.Knight, PieceType.Lance, PieceType.Pawn
        };

        private readonly Random rng = new Random();
        private int nodesVisited;

        public BotMove? ChooseMove(
            ShogiBoard liveBoard,
            Komadai liveBotHand,
            Komadai liveOppHand,
            PlayerSide botSide,
            RuleValidator validator,
            BotDifficulty difficulty)
        {
            ShogiBoard simBoard = liveBoard.Clone();
            Komadai botHand = liveBotHand.Clone();
            Komadai oppHand = liveOppHand.Clone();

            List<BotMove> candidates = GenerateCandidateMoves(simBoard, botSide, botHand, validator);
            if (candidates.Count == 0) return null;

            return difficulty switch
            {
                BotDifficulty.Easy   => PickEasyMove(simBoard, candidates),
                BotDifficulty.Medium => PickBestMove(simBoard, botHand, oppHand, botSide, validator, depth: 1),
                BotDifficulty.Hard   => PickBestMove(simBoard, botHand, oppHand, botSide, validator, depth: 2),
                _ => candidates[rng.Next(candidates.Count)]
            };
        }

        private BotMove PickEasyMove(ShogiBoard board, List<BotMove> candidates)
        {
            var captures = new List<BotMove>();
            foreach (BotMove move in candidates)
            {
                if (!move.IsDrop && board.GetPiece(move.To) != null)
                    captures.Add(move);
            }

            if (captures.Count > 0 && rng.NextDouble() < 0.7)
                return captures[rng.Next(captures.Count)];

            return candidates[rng.Next(candidates.Count)];
        }

        private BotMove PickBestMove(
            ShogiBoard simBoard, Komadai botHand, Komadai oppHand,
            PlayerSide botSide, RuleValidator validator, int depth)
        {
            nodesVisited = 0;
            Komadai senteHand = botSide == PlayerSide.Sente ? botHand : oppHand;
            Komadai goteHand = botSide == PlayerSide.Sente ? oppHand : botHand;

            List<BotMove> moves = GenerateCandidateMoves(simBoard, botSide, botHand, validator);
            OrderMoves(simBoard, moves);

            int bestScore = int.MinValue;
            var bestMoves = new List<BotMove>();

            foreach (BotMove move in moves)
            {
                MoveCommand cmd = ApplySimulationMove(simBoard, botHand, botSide, move);
                int score = Minimax(simBoard, senteHand, goteHand, RuleValidator.OpponentOf(botSide), botSide, validator, depth - 1, int.MinValue, int.MaxValue);
                cmd.Undo(simBoard, senteHand, goteHand);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMoves.Clear();
                    bestMoves.Add(move);
                }
                else if (score == bestScore)
                {
                    bestMoves.Add(move);
                }
            }

            return bestMoves.Count > 0 ? bestMoves[rng.Next(bestMoves.Count)] : moves[0];
        }

        private int Minimax(
            ShogiBoard board, Komadai senteHand, Komadai goteHand,
            PlayerSide sideToMove, PlayerSide botSide, RuleValidator validator,
            int depth, int alpha, int beta)
        {
            nodesVisited++;
            if (depth <= 0 || nodesVisited >= MaxSearchNodes)
                return Evaluate(board, senteHand, goteHand, botSide, validator);

            Komadai activeHand = sideToMove == PlayerSide.Sente ? senteHand : goteHand;
            List<BotMove> moves = GenerateCandidateMoves(board, sideToMove, activeHand, validator);

            if (moves.Count == 0)
            {
                if (!validator.IsInCheck(board, sideToMove)) return 0;
                return sideToMove == botSide ? -(CheckmateScore + depth) : (CheckmateScore + depth);
            }

            OrderMoves(board, moves);
            bool maximizing = sideToMove == botSide;
            int best = maximizing ? int.MinValue : int.MaxValue;

            foreach (BotMove move in moves)
            {
                MoveCommand cmd = ApplySimulationMove(board, activeHand, sideToMove, move);
                int eval = Minimax(board, senteHand, goteHand, RuleValidator.OpponentOf(sideToMove), botSide, validator, depth - 1, alpha, beta);
                cmd.Undo(board, senteHand, goteHand);

                if (maximizing)
                {
                    if (eval > best) best = eval;
                    if (eval > alpha) alpha = eval;
                }
                else
                {
                    if (eval < best) best = eval;
                    if (eval < beta) beta = eval;
                }
                if (beta <= alpha) break;
            }
            return best;
        }

        private List<BotMove> GenerateCandidateMoves(
            ShogiBoard board, PlayerSide side, Komadai ownHand, RuleValidator validator)
        {
            var moves = new List<BotMove>();

            foreach (var (pos, piece) in board.GetPiecesOfSide(side))
            {
                foreach (BoardPos to in validator.GetLegalMoves(board, pos))
                {
                    if (validator.MustPromoteMove(piece, pos, to))
                    {
                        moves.Add(BotMove.Board(pos, to, piece.Type, true));
                    }
                    else if (validator.CanPromoteMove(piece, pos, to))
                    {
                        moves.Add(BotMove.Board(pos, to, piece.Type, true));
                        if (piece.Type == PieceType.Knight || piece.Type == PieceType.Silver)
                            moves.Add(BotMove.Board(pos, to, piece.Type, false));
                    }
                    else
                    {
                        moves.Add(BotMove.Board(pos, to, piece.Type, false));
                    }
                }
            }

            List<BoardPos> dropSquares = validator.IsInCheck(board, side)
                ? GetAllEmptySquares(board)
                : GetTacticalDropSquares(board, side);

            foreach (PieceType type in DroppableTypes)
            {
                if (ownHand.GetCount(type) <= 0) continue;
                foreach (BoardPos sq in dropSquares)
                {
                    if (validator.CanDrop(board, type, sq, side, ownHand))
                        moves.Add(BotMove.Drop(sq, type));
                }
            }

            return moves;
        }

        private MoveCommand ApplySimulationMove(ShogiBoard board, Komadai moverHand, PlayerSide side, BotMove move)
        {
            if (move.IsDrop)
            {
                moverHand.RemovePiece(move.PieceType);
                board.SetPiece(move.To, PieceFactory.Create(move.PieceType, side));
                return MoveCommand.CreateDrop(move.To, side, move.PieceType);
            }

            Piece moving = board.GetPiece(move.From);
            Piece captured = board.MovePiece(move.From, move.To);

            PlayerSide capOwner = PlayerSide.Sente;
            bool capPromoted = false;
            if (captured != null)
            {
                capOwner = captured.Owner;
                capPromoted = captured.IsPromoted;
                captured.ChangeOwner(side);
                moverHand.AddPiece(captured.Type);
            }

            if (move.Promote) moving.Promote();
            return MoveCommand.CreateBoardMove(move.From, move.To, side, moving.Type, move.Promote, captured, capOwner, capPromoted);
        }

        private List<BoardPos> GetAllEmptySquares(ShogiBoard board)
        {
            var list = new List<BoardPos>();
            for (int x = 0; x < 9; x++)
                for (int y = 0; y < 9; y++)
                    if (board.IsEmpty(new BoardPos(x, y)))
                        list.Add(new BoardPos(x, y));
            return list;
        }

        private List<BoardPos> GetTacticalDropSquares(ShogiBoard board, PlayerSide side)
        {
            var set = new HashSet<BoardPos>();
            PlayerSide enemy = RuleValidator.OpponentOf(side);
            AddSquaresAroundKing(board, enemy, 2, set);
            AddSquaresAroundKing(board, side, 1, set);

            int dir = side == PlayerSide.Sente ? 1 : -1;
            foreach (var (pos, piece) in board.GetPiecesOfSide(enemy))
            {
                if (piece.Type == PieceType.Pawn) continue;
                BoardPos front = new BoardPos(pos.x, pos.y - dir);
                if (front.IsValid() && board.IsEmpty(front)) set.Add(front);
            }
            return new List<BoardPos>(set);
        }

        private static void AddSquaresAroundKing(ShogiBoard board, PlayerSide kingSide, int radius, HashSet<BoardPos> target)
        {
            BoardPos? kingPos = board.FindKing(kingSide);
            if (!kingPos.HasValue) return;

            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    BoardPos p = new BoardPos(kingPos.Value.x + dx, kingPos.Value.y + dy);
                    if (p.IsValid() && board.IsEmpty(p)) target.Add(p);
                }
            }
        }

        private static void OrderMoves(ShogiBoard board, List<BotMove> moves)
        {
            moves.Sort((a, b) => GetHeuristic(board, b).CompareTo(GetHeuristic(board, a)));
        }

        private static int GetHeuristic(ShogiBoard board, BotMove move)
        {
            if (move.IsDrop) return 20;
            int score = move.Promote ? 350 : 0;
            Piece target = board.GetPiece(move.To);
            if (target != null) score += GetPieceValue(target.Type, target.IsPromoted) * 10;
            return score;
        }

        private static int Evaluate(ShogiBoard board, Komadai senteHand, Komadai goteHand, PlayerSide botSide, RuleValidator validator)
        {
            int score = 0;
            for (int x = 0; x < 9; x++)
            {
                for (int y = 0; y < 9; y++)
                {
                    Piece p = board.GetPiece(new BoardPos(x, y));
                    if (p == null) continue;
                    int val = GetPieceValue(p.Type, p.IsPromoted);
                    if (p.Type == PieceType.Pawn && !p.IsPromoted)
                        val += (p.Owner == PlayerSide.Sente ? y : (8 - y)) * 6;
                    score += p.Owner == botSide ? val : -val;
                }
            }

            Komadai botHand = botSide == PlayerSide.Sente ? senteHand : goteHand;
            Komadai oppHand = botSide == PlayerSide.Sente ? goteHand : senteHand;
            foreach (PieceType type in DroppableTypes)
            {
                int handVal = (int)(GetPieceValue(type, false) * 1.05f);
                score += (botHand.GetCount(type) - oppHand.GetCount(type)) * handVal;
            }

            if (validator.IsInCheck(board, RuleValidator.OpponentOf(botSide))) score += 45;
            if (validator.IsInCheck(board, botSide)) score -= 45;
            return score;
        }

        private static int GetPieceValue(PieceType type, bool isPromoted)
        {
            if (isPromoted)
            {
                return type switch
                {
                    PieceType.Rook   => 1300,
                    PieceType.Bishop => 1050,
                    PieceType.Silver => 600,
                    PieceType.Knight => 580,
                    PieceType.Lance  => 580,
                    PieceType.Pawn   => 550,
                    _ => 0
                };
            }
            return type switch
            {
                PieceType.King   => 20000,
                PieceType.Rook   => 1000,
                PieceType.Bishop => 800,
                PieceType.Gold   => 600,
                PieceType.Silver => 500,
                PieceType.Knight => 350,
                PieceType.Lance  => 300,
                PieceType.Pawn   => 100,
                _ => 0
            };
        }
    }
}