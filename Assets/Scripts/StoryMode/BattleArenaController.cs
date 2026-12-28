using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Shogi.Core;

namespace Shogi.StoryMode
{
    public sealed class BattleArenaController : MonoBehaviour
    {
        private class ArenaEnemy
        {
            public int id;
            public PieceType type;
            public bool isPromoted;
            public Vector2Int gridPos;
        }

        [Header("UI Panels & 7x7 Grid")]
        [SerializeField] private GameObject battleCanvasRoot;
        [SerializeField] private Transform gridContainer;
        [SerializeField] private GameObject cellPrefab;
        [SerializeField] private TextMeshProUGUI[] comboSlots = new TextMeshProUGUI[3];
        [SerializeField] private TextMeshProUGUI heartsText;
        [SerializeField] private TextMeshProUGUI waveText;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI killCountText;

        [Header("Timings")]
        [SerializeField] private float playerCooldown = 2.5f;
        [SerializeField] private float enemyCooldown = 3.0f;
        [SerializeField] private float enemyStepDelay = 0.25f;
        [SerializeField] private float enemySpeedTilesPerSec = 6.0f;

        [Header("Tile Visuals (Edge / Even / Odd)")]
        [SerializeField] private Sprite tileEdgeSprite;
        [SerializeField] private Sprite tileEvenSprite;
        [SerializeField] private Sprite tileOddSprite;
        [SerializeField] private Color tileEdgeColor = new Color(0.55f, 0.42f, 0.28f);
        [SerializeField] private Color tileEvenColor = new Color(0.86f, 0.75f, 0.56f);
        [SerializeField] private Color tileOddColor = new Color(0.76f, 0.64f, 0.45f);
        [SerializeField] private Color tileOutOfBoundsColor = new Color(0.18f, 0.14f, 0.10f);

        [Header("Entity Colors")]
        [SerializeField] private Color mainColor = new Color(0.20f, 0.75f, 0.45f);
        [SerializeField] private Color enemyColor = new Color(0.82f, 0.25f, 0.22f);
        [SerializeField] private Color promotedEnemyColor = new Color(0.95f, 0.55f, 0.15f);

        private const int ViewSize = 7;
        private const int ViewHalf = 3;

        private readonly Image[,] viewCells = new Image[ViewSize, ViewSize];
        private readonly TextMeshProUGUI[,] viewLabels = new TextMeshProUGUI[ViewSize, ViewSize];

        private readonly List<ComboDirection> queuedCombos = new List<ComboDirection>(3);
        private readonly List<ArenaEnemy> enemies = new List<ArenaEnemy>();

        private WeaponData activeWeapon;
        private PieceType activeBossType;
        private int mapSize = 9;
        private int safeRadius = 2;
        private int maxAlive = 6;
        private int[] targetsPerWave = { 5, 7 };

        private int currentWave = 0;
        private int killsThisWave = 0;
        private int totalKills = 0;
        private int nextEnemyId = 1;

        private Vector2Int mainPos;
        private int currentHearts = 3;
        private int maxHearts = 3;

        private bool isBattleActive = false;
        private bool isPlayerTurnPhase = true;
        private bool isExecutingTurn = false;
        private bool isMainActivelyMoving = false;
        private float currentTimer = 0f;

        private Action<bool, PieceType> onBattleFinished;

        private void Awake()
        {
            Build7x7ViewGrid();
            if (battleCanvasRoot != null)
                battleCanvasRoot.SetActive(false);
        }

        private void Build7x7ViewGrid()
        {
            if (gridContainer == null || cellPrefab == null) return;
            foreach (Transform child in gridContainer) Destroy(child.gameObject);

            for (int y = ViewSize - 1; y >= 0; y--)
            {
                for (int x = 0; x < ViewSize; x++)
                {
                    GameObject cell = Instantiate(cellPrefab, gridContainer);
                    viewCells[x, y] = cell.GetComponent<Image>();
                    viewLabels[x, y] = cell.GetComponentInChildren<TextMeshProUGUI>();
                }
            }
        }

        public void StartBattle(PieceType bossType, BattleConfigData config, WeaponData weapon, int baseHearts, Action<bool, PieceType> callback)
        {
            activeBossType = bossType;
            activeWeapon = weapon;
            onBattleFinished = callback;

            PieceRewardInfo info = StoryBalanceTable.GetInfo(bossType);
            mapSize = config != null ? config.mapSize : info.defaultMapSize;
            safeRadius = config != null ? config.safeRadius : info.defaultSafeRadius;
            maxAlive = config != null ? config.maxAlive : info.defaultMaxAlive;
            targetsPerWave = (config != null && config.targetsPerWave != null && config.targetsPerWave.Length > 0)
                ? config.targetsPerWave : info.defaultTargets;
            enemySpeedTilesPerSec = config != null ? config.enemySpeedTilesPerSec : 6.0f;

            maxHearts = baseHearts + (weapon != null ? weapon.bonusMaxHearts : 0);
            currentHearts = maxHearts;
            currentWave = 0;
            killsThisWave = 0;
            totalKills = 0;
            nextEnemyId = 1;
            enemies.Clear();
            queuedCombos.Clear();

            mainPos = new Vector2Int(mapSize / 2, mapSize / 2);

            if (battleCanvasRoot != null) battleCanvasRoot.SetActive(true);

            SpawnEnemiesToMinimum();
            isBattleActive = true;
            isPlayerTurnPhase = true;
            isExecutingTurn = false;
            currentTimer = playerCooldown;

            RefreshAllUI();
            Render7x7Window();
        }

        private void Update()
        {
            if (!isBattleActive || isExecutingTurn) return;

            if (isPlayerTurnPhase)
            {
                HandleComboInput();
                currentTimer -= Time.deltaTime;
                if (currentTimer <= 0f)
                {
                    StartCoroutine(ExecutePlayerComboCoroutine());
                }
            }
            else
            {
                currentTimer -= Time.deltaTime;
                if (currentTimer <= 0f)
                {
                    StartCoroutine(ExecuteEnemyWaveCoroutine());
                }
            }

            if (timerText != null)
                timerText.text = $"{Mathf.Max(0f, currentTimer):0.0}s";
        }

        private void HandleComboInput()
        {
            if (queuedCombos.Count >= 3 || Keyboard.current == null) return;
            var kb = Keyboard.current;

            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
                AddCombo(ComboDirection.Up);
            else if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)
                AddCombo(ComboDirection.Down);
            else if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)
                AddCombo(ComboDirection.Left);
            else if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                AddCombo(ComboDirection.Right);
            else if (kb.spaceKey.wasPressedThisFrame)
                AddCombo(ComboDirection.WaitOrStrike);
        }

        private void AddCombo(ComboDirection dir)
        {
            queuedCombos.Add(dir);
            RefreshComboUI();
        }

        private IEnumerator ExecutePlayerComboCoroutine()
        {
            isExecutingTurn = true;
            isMainActivelyMoving = true;

            for (int i = 0; i < queuedCombos.Count; i++)
            {
                ComboDirection cmd = queuedCombos[i];
                Vector2Int delta = cmd switch
                {
                    ComboDirection.Up    => Vector2Int.up,
                    ComboDirection.Down  => Vector2Int.down,
                    ComboDirection.Left  => Vector2Int.left,
                    ComboDirection.Right => Vector2Int.right,
                    _                    => Vector2Int.zero
                };

                Vector2Int nextPos = mainPos + delta;
                if (IsInsideMap(nextPos))
                {
                    mainPos = nextPos;
                    ResolveMainAttackCollision(delta);
                }

                Render7x7Window();
                RefreshAllUI();

                if (!isBattleActive) yield break;
                yield return new WaitForSeconds(0.18f);
            }

            isMainActivelyMoving = false;
            queuedCombos.Clear();
            RefreshComboUI();

            isPlayerTurnPhase = false;
            currentTimer = enemyCooldown;
            isExecutingTurn = false;
        }

        private void ResolveMainAttackCollision(Vector2Int moveDir)
        {
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                ArenaEnemy e = enemies[i];
                if (e.gridPos != mainPos) continue;

                if (activeWeapon != null && activeWeapon.onlyBlockVertical && moveDir.x != 0)
                {
                    TakeDamage(1);
                    continue;
                }

                if (isMainActivelyMoving)
                {
                    RemoveEnemyAt(i, countAsKill: true);
                }
            }
        }

        private void RemoveEnemyAt(int index, bool countAsKill)
        {
            int removedId = enemies[index].id;
            enemies.RemoveAt(index);

            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i].id > removedId)
                    enemies[i].id -= 1;
            }
            nextEnemyId = Mathf.Max(1, enemies.Count + 1);

            if (countAsKill)
            {
                killsThisWave++;
                totalKills++;
                CheckWaveProgression();
            }
        }

        private IEnumerator ExecuteEnemyWaveCoroutine()
        {
            isExecutingTurn = true;
            enemies.Sort((a, b) => a.id.CompareTo(b.id));

            float stepDuration = 1f / Mathf.Max(1f, enemySpeedTilesPerSec);

            foreach (ArenaEnemy enemy in new List<ArenaEnemy>(enemies))
            {
                if (!enemies.Contains(enemy)) continue;

                if (!enemy.isPromoted && IsNonRetreatingPiece(enemy.type) && enemy.gridPos.y < mainPos.y)
                {
                    enemy.isPromoted = true;
                    StepEnemyTowardMain(enemy, asGold: true);
                    Render7x7Window();
                    yield return new WaitForSeconds(stepDuration * 0.5f);
                    if (!isBattleActive) yield break;
                }

                StepEnemyTowardMain(enemy, asGold: false);

                int idx = enemies.IndexOf(enemy);
                if (idx >= 0)
                {
                    bool outOfView = Mathf.Abs(enemy.gridPos.x - mainPos.x) > ViewHalf ||
                                     Mathf.Abs(enemy.gridPos.y - mainPos.y) > ViewHalf;
                    if (outOfView)
                        RemoveEnemyAt(idx, countAsKill: false);
                }

                Render7x7Window();

                if (!isBattleActive) yield break;
                yield return new WaitForSeconds(enemyStepDelay);
            }

            SpawnEnemiesToMinimum();
            Render7x7Window();
            RefreshAllUI();

            isPlayerTurnPhase = true;
            currentTimer = playerCooldown;
            isExecutingTurn = false;
        }

        private void StepEnemyTowardMain(ArenaEnemy enemy, bool asGold)
        {
            Vector2Int diff = mainPos - enemy.gridPos;
            Vector2Int step = Vector2Int.zero;

            if (asGold || enemy.type == PieceType.Gold || enemy.isPromoted)
            {
                step = new Vector2Int(Math.Clamp(diff.x, -1, 1), Math.Clamp(diff.y, -1, 1));
            }
            else if (enemy.type == PieceType.Knight)
            {
                int dx = diff.x >= 0 ? 1 : -1;
                step = new Vector2Int(dx, -2);
            }
            else if (enemy.type == PieceType.Lance || enemy.type == PieceType.Pawn)
            {
                step = new Vector2Int(0, -1);
            }
            else
            {
                step = new Vector2Int(Math.Clamp(diff.x, -1, 1), Math.Clamp(diff.y, -1, 1));
            }

            Vector2Int target = enemy.gridPos + step;
            if (!IsInsideMap(target)) return;
            if (enemies.Exists(other => other != enemy && other.gridPos == target)) return;

            enemy.gridPos = target;

            if (enemy.gridPos == mainPos)
            {
                TakeDamage(1);
            }
        }

        private void TakeDamage(int amount)
        {
            currentHearts -= amount;
            RefreshAllUI();

            if (currentHearts <= 0)
            {
                FinishBattle(false);
            }
        }

        private void CheckWaveProgression()
        {
            int target = targetsPerWave[Mathf.Clamp(currentWave, 0, targetsPerWave.Length - 1)];
            if (killsThisWave >= target)
            {
                killsThisWave = 0;
                currentWave++;
                if (currentWave >= targetsPerWave.Length)
                {
                    FinishBattle(true);
                }
            }
        }

        private void FinishBattle(bool won)
        {
            isBattleActive = false;
            StopAllCoroutines();
            if (battleCanvasRoot != null) battleCanvasRoot.SetActive(false);
            onBattleFinished?.Invoke(won, activeBossType);
        }

        private void SpawnEnemiesToMinimum()
        {
            int minAlive = Mathf.Max(2, totalKills - (totalKills / 2));
            int desired = Mathf.Clamp(minAlive, 2, maxAlive);

            int guard = 0;
            while (enemies.Count < desired && guard < 100)
            {
                guard++;
                Vector2Int pos = new Vector2Int(UnityEngine.Random.Range(0, mapSize), UnityEngine.Random.Range(0, mapSize));
                int dist = Mathf.Max(Mathf.Abs(pos.x - mainPos.x), Mathf.Abs(pos.y - mainPos.y));
                if (dist < safeRadius) continue;
                if (enemies.Exists(e => e.gridPos == pos)) continue;

                enemies.Add(new ArenaEnemy
                {
                    id = nextEnemyId++,
                    type = activeBossType,
                    isPromoted = false,
                    gridPos = pos
                });
            }
        }

        private void Render7x7Window()
        {
            for (int vy = 0; vy < ViewSize; vy++)
            {
                for (int vx = 0; vx < ViewSize; vx++)
                {
                    Image img = viewCells[vx, vy];
                    TextMeshProUGUI lbl = viewLabels[vx, vy];
                    if (img == null) continue;

                    int mx = mainPos.x + (vx - ViewHalf);
                    int my = mainPos.y + (vy - ViewHalf);
                    Vector2Int mapCoord = new Vector2Int(mx, my);

                    if (!IsInsideMap(mapCoord))
                    {
                        img.sprite = null;
                        img.color = tileOutOfBoundsColor;
                        if (lbl != null) lbl.text = "";
                        continue;
                    }

                    if (mapCoord == mainPos)
                    {
                        img.sprite = null;
                        img.color = mainColor;
                        if (lbl != null) lbl.text = "歩";
                        continue;
                    }

                    ArenaEnemy enemy = enemies.Find(e => e.gridPos == mapCoord);
                    if (enemy != null)
                    {
                        img.sprite = null;
                        img.color = enemy.isPromoted ? promotedEnemyColor : enemyColor;
                        if (lbl != null) lbl.text = GetShortKanji(enemy.type, enemy.isPromoted);
                    }
                    else
                    {
                        bool isEdge = (mx == 0 || mx == mapSize - 1 || my == 0 || my == mapSize - 1);
                        bool isEven = ((mx + my) % 2 == 0);

                        if (isEdge)
                        {
                            img.sprite = tileEdgeSprite;
                            img.color = tileEdgeSprite != null ? Color.white : tileEdgeColor;
                        }
                        else if (isEven)
                        {
                            img.sprite = tileEvenSprite;
                            img.color = tileEvenSprite != null ? Color.white : tileEvenColor;
                        }
                        else
                        {
                            img.sprite = tileOddSprite;
                            img.color = tileOddSprite != null ? Color.white : tileOddColor;
                        }

                        if (lbl != null) lbl.text = "";
                    }
                }
            }
        }

        private void RefreshAllUI()
        {
            RefreshComboUI();
            if (heartsText != null) heartsText.text = $"HP: {currentHearts}/{maxHearts}";
            int target = targetsPerWave[Mathf.Clamp(currentWave, 0, targetsPerWave.Length - 1)];
            if (waveText != null) waveText.text = $"Wave {currentWave + 1}/{targetsPerWave.Length}";
            if (killCountText != null) killCountText.text = $"Kills: {killsThisWave}/{target}";
        }

        private void RefreshComboUI()
        {
            for (int i = 0; i < comboSlots.Length; i++)
            {
                if (comboSlots[i] == null) continue;
                comboSlots[i].text = i < queuedCombos.Count ? GetComboArrow(queuedCombos[i]) : "-";
            }
        }

        private static bool IsNonRetreatingPiece(PieceType t) =>
            t == PieceType.Pawn || t == PieceType.Lance || t == PieceType.Knight;

        private bool IsInsideMap(Vector2Int p) => p.x >= 0 && p.x < mapSize && p.y >= 0 && p.y < mapSize;

        private static string GetComboArrow(ComboDirection d) => d switch
        {
            ComboDirection.Up => "↑",
            ComboDirection.Down => "↓",
            ComboDirection.Left => "←",
            ComboDirection.Right => "→",
            _ => "★"
        };

        private static string GetShortKanji(PieceType t, bool promoted)
        {
            if (promoted) return "と";
            return t switch
            {
                PieceType.King   => "王",
                PieceType.Rook   => "飛",
                PieceType.Bishop => "角",
                PieceType.Gold   => "金",
                PieceType.Silver => "銀",
                PieceType.Knight => "桂",
                PieceType.Lance  => "香",
                _                => "歩"
            };
        }
    }
}