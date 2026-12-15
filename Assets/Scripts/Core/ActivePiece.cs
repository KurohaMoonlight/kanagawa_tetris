using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KanagawaTetris.Core
{
    /// <summary>
    /// Controls the currently active falling tetromino: 7-bag spawning, DAS/ARR horizontal movement,
    /// SRS rotation with wall kicks, gravity, soft/hard drop, and lock delay.
    /// </summary>
    public class ActivePiece : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BoardManager board;
        [SerializeField] private GhostPiece ghostPiece;
        [SerializeField] private int sortingOrder = 2;

        [Header("Timing")]
        [SerializeField] private float stepInterval = 0.8f;
        [SerializeField] private float softDropInterval = 0.05f;
        [SerializeField] private float lockDelay = 0.5f;
        [SerializeField] private int maxLockResets = 15;

        [Header("DAS / ARR")]
        [SerializeField] private float dasDelay = 0.16f;
        [SerializeField] private float arrInterval = 0.035f;

        [Header("Flow")]
        [SerializeField] private bool autoSpawnOnStart = true;

        private readonly SpriteRenderer[] _cells = new SpriteRenderer[4];
        private readonly Vector2Int[] _cellBuffer = new Vector2Int[4];
        private readonly BagRandomizer _bag = new();

        private TetrominoType _currentType;
        private Vector2Int _position;
        private int _rotationIndex;
        private bool _hasActivePiece;
        private bool _isInputEnabled = true;

        private float _stepTimer;
        private float _lockTimer;
        private int _lockResets;

        private int _heldDir;
        private float _dasTimer;
        private float _arrTimer;
        private bool _lastActionWasRotation;

        public bool AutoSpawnOnStart
        {
            get => autoSpawnOnStart;
            set => autoSpawnOnStart = value;
        }

        public float StepInterval
        {
            get => stepInterval;
            set => stepInterval = Mathf.Max(0.05f, value);
        }

        public bool InputEnabled
        {
            get => _isInputEnabled;
            set => _isInputEnabled = value;
        }

        public TetrominoType CurrentType => _currentType;
        public Vector2Int CurrentPosition => _position;
        public int CurrentRotation => _rotationIndex;
        public bool HasActivePiece => _hasActivePiece;
        public bool LastLockWasHardDrop { get; private set; }
        public bool LastLockWasTSpin { get; private set; }

        public event Action<TetrominoType> OnPieceLocked;
        public event Action OnPieceHardDropped;
        public event Action OnPieceMoved;
        public event Action OnPieceRotated;
        public event Action OnPieceSoftDropped;
        public event Action OnTopOut;

        private void Awake()
        {
            if (board == null)
                board = FindFirstObjectByType<BoardManager>();
            if (ghostPiece == null)
                ghostPiece = FindFirstObjectByType<GhostPiece>();

            EnsureRenderers();
        }

        private void Start()
        {
            if (autoSpawnOnStart && !_hasActivePiece)
            {
                SpawnNextPiece();
            }
        }

        private void Update()
        {
            if (!_hasActivePiece || !_isInputEnabled)
                return;

            HandleHorizontalInput();
            HandleRotationInput();
            HandleDropInput();
            HandleGravityAndLock();
        }

        private void EnsureRenderers()
        {
            Material mat = board != null ? board.TileMaterial : null;
            for (int i = 0; i < 4; i++)
            {
                if (_cells[i] != null) continue;
                var go = new GameObject($"ActiveCell_{i}");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = sortingOrder;
                if (mat != null) sr.sharedMaterial = mat;
                _cells[i] = sr;
            }
        }

        public void PeekNext(IList<TetrominoType> results, int count)
        {
            _bag.PeekNext(results, count);
        }

        public void ResetBag()
        {
            _bag.Reset();
        }

        public bool SpawnNextPiece()
        {
            return SpawnPiece(_bag.Next());
        }

        public bool SpawnPiece(TetrominoType type)
        {
            EnsureRenderers();
            _currentType = type;
            _rotationIndex = 0;
            _position = new Vector2Int(4, 19);
            _stepTimer = 0f;
            _lockTimer = 0f;
            _lockResets = 0;
            _lastActionWasRotation = false;

            if (board == null || !board.IsValidPosition(_currentType, _position, _rotationIndex))
            {
                _hasActivePiece = false;
                SetRenderersVisible(false);
                if (ghostPiece != null) ghostPiece.SetVisible(false);
                OnTopOut?.Invoke();
                return false;
            }

            _hasActivePiece = true;
            RefreshVisuals();
            return true;
        }

        public bool TryMove(Vector2Int translation)
        {
            if (!_hasActivePiece || board == null)
                return false;

            Vector2Int target = _position + translation;
            if (!board.IsValidPosition(_currentType, target, _rotationIndex))
                return false;

            _position = target;
            _lastActionWasRotation = false;
            if (translation.y < 0)
            {
                _lockTimer = 0f;
            }
            else
            {
                ResetLockDelayIfGrounded();
            }

            RefreshVisuals();
            if (translation.x != 0)
                OnPieceMoved?.Invoke();
            return true;
        }

        public bool TryRotate(int direction)
        {
            if (!_hasActivePiece || board == null)
                return false;

            int oldRotation = _rotationIndex;
            int newRotation = TetrominoData.NormalizeRotation(_rotationIndex + direction);
            Vector2Int[] kicks = TetrominoData.GetWallKicks(_currentType, oldRotation, newRotation);

            for (int i = 0; i < kicks.Length; i++)
            {
                Vector2Int candidate = _position + kicks[i];
                if (board.IsValidPosition(_currentType, candidate, newRotation))
                {
                    _position = candidate;
                    _rotationIndex = newRotation;
                    _lastActionWasRotation = true;
                    ResetLockDelayIfGrounded();
                    RefreshVisuals();
                    OnPieceRotated?.Invoke();
                    return true;
                }
            }

            return false;
        }

        public void HardDrop()
        {
            if (!_hasActivePiece || board == null)
                return;

            while (board.IsValidPosition(_currentType, _position + Vector2Int.down, _rotationIndex))
            {
                _position += Vector2Int.down;
                _lastActionWasRotation = false;
            }

            OnPieceHardDropped?.Invoke();
            LockCurrentPiece(fromHardDrop: true);
        }

        private void HandleHorizontalInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            bool leftDown = kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame;
            bool rightDown = kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame;
            bool leftHeld = kb.leftArrowKey.isPressed || kb.aKey.isPressed;
            bool rightHeld = kb.rightArrowKey.isPressed || kb.dKey.isPressed;

            if (leftDown)
            {
                _heldDir = -1;
                _dasTimer = 0f;
                _arrTimer = 0f;
                TryMove(Vector2Int.left);
                return;
            }

            if (rightDown)
            {
                _heldDir = 1;
                _dasTimer = 0f;
                _arrTimer = 0f;
                TryMove(Vector2Int.right);
                return;
            }

            int activeDir = (leftHeld && !rightHeld) ? -1 : (rightHeld && !leftHeld) ? 1 : 0;
            if (activeDir == 0)
            {
                _heldDir = 0;
                _dasTimer = 0f;
                _arrTimer = 0f;
                return;
            }

            if (_heldDir != activeDir)
            {
                _heldDir = activeDir;
                _dasTimer = 0f;
                _arrTimer = 0f;
                TryMove(new Vector2Int(_heldDir, 0));
                return;
            }

            _dasTimer += Time.deltaTime;
            if (_dasTimer >= dasDelay)
            {
                _arrTimer += Time.deltaTime;
                while (_arrTimer >= arrInterval)
                {
                    _arrTimer -= arrInterval;
                    if (!TryMove(new Vector2Int(_heldDir, 0)))
                        break;
                }
            }
        }

        private void HandleRotationInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.upArrowKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
            {
                TryRotate(1);
            }
            else if (kb.zKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame)
            {
                TryRotate(-1);
            }
        }

        private void HandleDropInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.spaceKey.wasPressedThisFrame)
            {
                HardDrop();
            }
        }

        private void HandleGravityAndLock()
        {
            if (!_hasActivePiece || board == null)
                return;

            var kb = Keyboard.current;
            bool softDropping = kb != null && (kb.downArrowKey.isPressed || kb.sKey.isPressed);
            float activeInterval = softDropping ? Mathf.Min(stepInterval, softDropInterval) : stepInterval;

            bool isGrounded = !board.IsValidPosition(_currentType, _position + Vector2Int.down, _rotationIndex);

            if (isGrounded)
            {
                _lockTimer += Time.deltaTime;
                if (_lockTimer >= lockDelay)
                {
                    LockCurrentPiece();
                }
            }
            else
            {
                _lockTimer = 0f;
                _stepTimer += Time.deltaTime;
                if (_stepTimer >= activeInterval)
                {
                    _stepTimer = 0f;
                    if (TryMove(Vector2Int.down) && softDropping)
                    {
                        OnPieceSoftDropped?.Invoke();
                    }
                }
            }
        }

        private void ResetLockDelayIfGrounded()
        {
            if (board == null) return;
            bool isGrounded = !board.IsValidPosition(_currentType, _position + Vector2Int.down, _rotationIndex);
            if (isGrounded && _lockResets < maxLockResets)
            {
                _lockTimer = 0f;
                _lockResets++;
            }
        }

        private void LockCurrentPiece(bool fromHardDrop = false)
        {
            if (!_hasActivePiece || board == null)
                return;

            LastLockWasHardDrop = fromHardDrop;
            LastLockWasTSpin = CheckTSpin();

            TetrominoType lockedType = _currentType;
            board.LockPiece(_currentType, _position, _rotationIndex);
            _hasActivePiece = false;

            OnPieceLocked?.Invoke(lockedType);

            // If no external GameManager took over spawning, spawn the next piece automatically.
            if (autoSpawnOnStart && !_hasActivePiece)
            {
                SpawnNextPiece();
            }
        }

        private bool CheckTSpin()
        {
            if (_currentType != TetrominoType.T || !_lastActionWasRotation || board == null)
                return false;

            int occupiedCorners = 0;
            Vector2Int[] corners =
            {
                _position + new Vector2Int(-1, -1),
                _position + new Vector2Int(1, -1),
                _position + new Vector2Int(-1, 1),
                _position + new Vector2Int(1, 1)
            };

            for (int i = 0; i < corners.Length; i++)
            {
                if (board.IsCellOccupied(corners[i]))
                    occupiedCorners++;
            }

            return occupiedCorners >= 3;
        }

        private void RefreshVisuals()
        {
            if (board == null) return;

            Sprite sprite = board.GetSprite(_currentType);
            TetrominoData.GetCells(_currentType, _rotationIndex, _cellBuffer);

            for (int i = 0; i < 4; i++)
            {
                Vector2Int cell = _position + _cellBuffer[i];
                _cells[i].sprite = sprite;
                _cells[i].transform.localPosition = BoardManager.GridToLocalPosition(cell);
                _cells[i].enabled = cell.y >= 0 && cell.y < BoardManager.VisibleHeight;
            }

            if (ghostPiece != null)
            {
                ghostPiece.UpdateGhost(_currentType, _position, _rotationIndex);
            }
        }

        private void SetRenderersVisible(bool visible)
        {
            for (int i = 0; i < 4; i++)
            {
                if (_cells[i] != null)
                    _cells[i].enabled = visible;
            }
        }
    }
}
