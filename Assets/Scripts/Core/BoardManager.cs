using System.Collections.Generic;
using UnityEngine;

namespace KanagawaTetris.Core
{
    /// <summary>
    /// Manages the 10x20 visible Tetris playfield (+4 buffer rows above) and locked tile renderers.
    /// </summary>
    public class BoardManager : MonoBehaviour
    {
        public const int Width = 10;
        public const int VisibleHeight = 20;
        public const int BufferHeight = 4;
        public const int TotalHeight = VisibleHeight + BufferHeight;

        [Header("Tile Rendering")]
        [SerializeField] private SpriteRenderer tilePrefab;
        [SerializeField] private Transform lockedTilesParent;
        [SerializeField] private TetrominoSpriteEntry[] tileSprites;
        [SerializeField] private Sprite ghostSprite;
        [SerializeField] private Sprite garbageSprite;

        private readonly SpriteRenderer[,] _grid = new SpriteRenderer[Width, TotalHeight];
        private readonly Dictionary<TetrominoType, Sprite> _spriteLookup = new();
        private readonly Vector2Int[] _cellBuffer = new Vector2Int[4];

        public Sprite GhostSprite => ghostSprite;
        public Sprite GarbageSprite => garbageSprite;
        public Material TileMaterial => tilePrefab != null ? tilePrefab.sharedMaterial : null;

        private void Awake()
        {
            BuildSpriteLookup();
            if (lockedTilesParent == null)
            {
                var container = new GameObject("LockedTiles");
                container.transform.SetParent(transform, false);
                lockedTilesParent = container.transform;
            }
        }

        private void BuildSpriteLookup()
        {
            _spriteLookup.Clear();
            if (tileSprites == null) return;
            foreach (var entry in tileSprites)
            {
                if (entry.sprite != null)
                    _spriteLookup[entry.type] = entry.sprite;
            }
        }

        public Sprite GetSprite(TetrominoType type)
        {
            if (_spriteLookup.Count == 0)
                BuildSpriteLookup();
            return _spriteLookup.TryGetValue(type, out var sprite) ? sprite : null;
        }

        /// <summary>
        /// Converts grid coordinates (0..9, 0..19+) into local world space aligned with GridCells.
        /// </summary>
        public static Vector3 GridToLocalPosition(Vector2Int cell)
        {
            return new Vector3(cell.x - 4.5f, cell.y - 9.5f, 0f);
        }

        public static bool IsInsideBounds(Vector2Int cell)
        {
            return cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < TotalHeight;
        }

        public bool IsCellOccupied(Vector2Int cell)
        {
            if (!IsInsideBounds(cell))
                return true;
            return _grid[cell.x, cell.y] != null;
        }

        public bool IsValidPosition(TetrominoType type, Vector2Int origin, int rotationIndex)
        {
            TetrominoData.GetCells(type, rotationIndex, _cellBuffer);
            for (int i = 0; i < 4; i++)
            {
                Vector2Int pos = origin + _cellBuffer[i];
                if (!IsInsideBounds(pos) || _grid[pos.x, pos.y] != null)
                    return false;
            }
            return true;
        }

        public void LockPiece(TetrominoType type, Vector2Int origin, int rotationIndex)
        {
            Sprite sprite = GetSprite(type);
            TetrominoData.GetCells(type, rotationIndex, _cellBuffer);

            for (int i = 0; i < 4; i++)
            {
                Vector2Int pos = origin + _cellBuffer[i];
                if (!IsInsideBounds(pos) || _grid[pos.x, pos.y] != null)
                    continue;

                SetCell(pos, sprite);
            }
        }

        public void SetCell(Vector2Int pos, Sprite sprite)
        {
            if (!IsInsideBounds(pos) || tilePrefab == null)
                return;

            if (_grid[pos.x, pos.y] != null)
            {
                _grid[pos.x, pos.y].sprite = sprite;
                return;
            }

            var tile = Instantiate(tilePrefab, lockedTilesParent);
            tile.name = $"Tile_{pos.x}_{pos.y}";
            tile.transform.localPosition = GridToLocalPosition(pos);
            tile.sprite = sprite;
            tile.enabled = pos.y < VisibleHeight;
            _grid[pos.x, pos.y] = tile;
        }

        public void ClearBoard()
        {
            for (int y = 0; y < TotalHeight; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (_grid[x, y] != null)
                    {
                        Destroy(_grid[x, y].gameObject);
                        _grid[x, y] = null;
                    }
                }
            }
        }

        public bool IsLineFull(int row)
        {
            if (row < 0 || row >= TotalHeight)
                return false;

            for (int x = 0; x < Width; x++)
            {
                if (_grid[x, row] == null)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Clears all full rows and compacts remaining rows downward in a single pass.
        /// Returns the number of cleared lines (0..4+).
        /// </summary>
        public int ClearFullLines(List<int> clearedRows = null)
        {
            clearedRows?.Clear();
            int clearedCount = 0;
            int writeRow = 0;

            for (int readRow = 0; readRow < TotalHeight; readRow++)
            {
                if (IsLineFull(readRow))
                {
                    clearedRows?.Add(readRow);
                    clearedCount++;
                    for (int x = 0; x < Width; x++)
                    {
                        Destroy(_grid[x, readRow].gameObject);
                        _grid[x, readRow] = null;
                    }
                }
                else
                {
                    if (writeRow != readRow)
                    {
                        for (int x = 0; x < Width; x++)
                        {
                            SpriteRenderer tile = _grid[x, readRow];
                            _grid[x, writeRow] = tile;
                            _grid[x, readRow] = null;

                            if (tile != null)
                            {
                                tile.transform.localPosition = GridToLocalPosition(new Vector2Int(x, writeRow));
                                tile.name = $"Tile_{x}_{writeRow}";
                                tile.enabled = writeRow < VisibleHeight;
                            }
                        }
                    }
                    writeRow++;
                }
            }

            return clearedCount;
        }
    }
}
