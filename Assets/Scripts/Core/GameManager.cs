using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KanagawaTetris.Core
{
    public enum GameState
    {
        Ready,
        Playing,
        Paused,
        GameOver
    }

    /// <summary>
    /// Coordinates game rules: line-clear scoring, level progression, Hold, Next Queue,
    /// pause/resume, and game over.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BoardManager board;
        [SerializeField] private ActivePiece activePiece;
        [SerializeField] private GhostPiece ghostPiece;

        [Header("Progression")]
        [SerializeField] private int linesPerLevel = 10;
        [SerializeField] private float baseStepInterval = 0.8f;
        [SerializeField] private float minStepInterval = 0.08f;
        [SerializeField] private float levelSpeedMultiplier = 0.85f;
        [SerializeField] private int nextQueueCount = 3;
        [SerializeField] private bool startInReadyState = true;

        private readonly List<int> _clearedRowsBuffer = new(4);
        private readonly List<TetrominoType> _nextQueueBuffer = new(3);

        private TetrominoType? _holdType;
        private bool _canHold = true;
        private int _comboCount;

        public int Score { get; private set; }
        public int Lines { get; private set; }
        public int Level { get; private set; } = 1;
        public int ComboCount => _comboCount;
        public GameState State { get; private set; } = GameState.Ready;
        public TetrominoType? HoldType => _holdType;
        public bool CanHold => _canHold;
        public IReadOnlyList<TetrominoType> NextQueue => _nextQueueBuffer;

        public event Action<int, int, int> OnStatsChanged;
        public event Action<GameState> OnStateChanged;
        public event Action<IReadOnlyList<int>> OnLinesCleared;
        public event Action<int, int, bool> OnLineClearScored;
        public event Action<int> OnLevelUp;
        public event Action OnPieceHeld;
        public event Action OnTSpin;
        public event Action<TetrominoType?, bool> OnHoldChanged;
        public event Action<IReadOnlyList<TetrominoType>> OnNextQueueChanged;

        private void Awake()
        {
            if (board == null)
                board = FindFirstObjectByType<BoardManager>();
            if (activePiece == null)
                activePiece = FindFirstObjectByType<ActivePiece>();
            if (ghostPiece == null)
                ghostPiece = FindFirstObjectByType<GhostPiece>();

            if (activePiece != null)
            {
                activePiece.AutoSpawnOnStart = false;
            }
        }

        private void OnEnable()
        {
            if (activePiece != null)
            {
                activePiece.OnPieceLocked += HandlePieceLocked;
                activePiece.OnTopOut += HandleTopOut;
            }
        }

        private void OnDisable()
        {
            if (activePiece != null)
            {
                activePiece.OnPieceLocked -= HandlePieceLocked;
                activePiece.OnTopOut -= HandleTopOut;
            }
        }

        private void Start()
        {
            if (startInReadyState)
            {
                PrepareReadyState();
            }
            else
            {
                RestartGame();
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (State == GameState.Ready)
            {
                if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                    RestartGame();
                return;
            }

            if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)
            {
                if (State != GameState.GameOver)
                    TogglePause();
                return;
            }

            if (State == GameState.GameOver)
            {
                if (kb.rKey.wasPressedThisFrame)
                    RestartGame();
                return;
            }

            if (State == GameState.Playing && (kb.cKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame))
            {
                HoldCurrentPiece();
            }
        }

        public void PrepareReadyState()
        {
            Score = 0;
            Lines = 0;
            Level = 1;
            _holdType = null;
            _canHold = true;
            _comboCount = 0;
            _nextQueueBuffer.Clear();

            if (board != null)
                board.ClearBoard();
            if (activePiece != null)
                activePiece.InputEnabled = false;
            if (ghostPiece != null)
                ghostPiece.SetVisible(false);

            SetState(GameState.Ready);
            OnStatsChanged?.Invoke(Score, Lines, Level);
            OnHoldChanged?.Invoke(_holdType, _canHold);
            OnNextQueueChanged?.Invoke(_nextQueueBuffer);
        }

        public void StartGame()
        {
            if (State == GameState.Paused)
            {
                SetPaused(false);
                return;
            }
            RestartGame();
        }

        public void RestartGame()
        {
            Score = 0;
            Lines = 0;
            Level = 1;
            _holdType = null;
            _canHold = true;
            _comboCount = 0;

            if (board != null)
                board.ClearBoard();

            if (activePiece != null)
            {
                activePiece.ResetBag();
                activePiece.StepInterval = CalculateStepInterval(Level);
                activePiece.InputEnabled = true;
            }

            if (ghostPiece != null)
                ghostPiece.SetVisible(true);

            SetState(GameState.Playing);
            OnStatsChanged?.Invoke(Score, Lines, Level);
            OnHoldChanged?.Invoke(_holdType, _canHold);

            if (activePiece != null)
            {
                activePiece.SpawnNextPiece();
                RefreshNextQueue();
            }
        }

        public void TogglePause()
        {
            if (State == GameState.GameOver || State == GameState.Ready) return;
            SetPaused(State == GameState.Playing);
        }

        public void SetPaused(bool paused)
        {
            if (State == GameState.GameOver || State == GameState.Ready) return;

            SetState(paused ? GameState.Paused : GameState.Playing);
            if (activePiece != null)
                activePiece.InputEnabled = !paused;
        }

        public bool HoldCurrentPiece()
        {
            if (State != GameState.Playing || !_canHold || activePiece == null || !activePiece.HasActivePiece)
                return false;

            TetrominoType current = activePiece.CurrentType;
            _canHold = false;

            if (_holdType.HasValue)
            {
                TetrominoType swapped = _holdType.Value;
                _holdType = current;
                activePiece.SpawnPiece(swapped);
            }
            else
            {
                _holdType = current;
                activePiece.SpawnNextPiece();
                RefreshNextQueue();
            }

            OnHoldChanged?.Invoke(_holdType, _canHold);
            OnPieceHeld?.Invoke();
            return true;
        }

        private void HandlePieceLocked(TetrominoType lockedType)
        {
            if (State != GameState.Playing || board == null)
                return;

            bool isTSpin = activePiece != null && activePiece.LastLockWasTSpin;
            if (isTSpin)
            {
                OnTSpin?.Invoke();
            }

            int cleared = board.ClearFullLines(_clearedRowsBuffer);
            if (cleared > 0)
            {
                _comboCount++;
                ApplyLineClearScoring(cleared);
                OnLinesCleared?.Invoke(_clearedRowsBuffer);
                OnLineClearScored?.Invoke(cleared, _comboCount, isTSpin);
            }
            else
            {
                _comboCount = 0;
            }

            _canHold = true;
            OnHoldChanged?.Invoke(_holdType, _canHold);

            if (activePiece != null)
            {
                activePiece.SpawnNextPiece();
                RefreshNextQueue();
            }
        }

        private void HandleTopOut()
        {
            if (activePiece != null)
                activePiece.InputEnabled = false;
            if (ghostPiece != null)
                ghostPiece.SetVisible(false);

            SetState(GameState.GameOver);
        }

        private void RefreshNextQueue()
        {
            if (activePiece == null) return;
            activePiece.PeekNext(_nextQueueBuffer, nextQueueCount);
            OnNextQueueChanged?.Invoke(_nextQueueBuffer);
        }

        private void ApplyLineClearScoring(int clearedCount)
        {
            int basePoints = clearedCount switch
            {
                1 => 100,
                2 => 300,
                3 => 500,
                4 => 800,
                _ => 800 + (clearedCount - 4) * 200
            };

            int prevLevel = Level;
            Score += basePoints * Level;
            Lines += clearedCount;
            Level = 1 + (Lines / Mathf.Max(1, linesPerLevel));

            if (activePiece != null)
                activePiece.StepInterval = CalculateStepInterval(Level);

            OnStatsChanged?.Invoke(Score, Lines, Level);
            if (Level > prevLevel)
            {
                OnLevelUp?.Invoke(Level);
            }
        }

        private float CalculateStepInterval(int level)
        {
            return Mathf.Max(minStepInterval, baseStepInterval * Mathf.Pow(levelSpeedMultiplier, level - 1));
        }

        private void SetState(GameState newState)
        {
            if (State == newState) return;
            State = newState;
            OnStateChanged?.Invoke(State);
        }
    }
}
