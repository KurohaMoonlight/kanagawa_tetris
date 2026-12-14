using UnityEngine;

namespace KanagawaTetris.Core
{
    /// <summary>
    /// Renders the landing preview ("ghost") of the currently falling tetromino.
    /// </summary>
    public class GhostPiece : MonoBehaviour
    {
        [SerializeField] private BoardManager board;
        [SerializeField] private int sortingOrder = 0;
        [SerializeField, Range(0.1f, 1f)] private float ghostAlpha = 0.65f;

        private readonly SpriteRenderer[] _cells = new SpriteRenderer[4];
        private readonly Vector2Int[] _cellBuffer = new Vector2Int[4];

        private void Awake()
        {
            if (board == null)
                board = FindFirstObjectByType<BoardManager>();

            EnsureRenderers();
        }

        private void EnsureRenderers()
        {
            Sprite sprite = board != null ? board.GhostSprite : null;
            Material mat = board != null ? board.TileMaterial : null;
            for (int i = 0; i < 4; i++)
            {
                if (_cells[i] != null) continue;
                var go = new GameObject($"GhostCell_{i}");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = sortingOrder;
                sr.color = new Color(1f, 1f, 1f, ghostAlpha);
                if (mat != null) sr.sharedMaterial = mat;
                _cells[i] = sr;
            }
        }

        public void UpdateGhost(TetrominoType type, Vector2Int origin, int rotationIndex)
        {
            if (board == null) return;
            EnsureRenderers();

            Vector2Int dropPos = origin;
            while (board.IsValidPosition(type, dropPos + Vector2Int.down, rotationIndex))
            {
                dropPos += Vector2Int.down;
            }

            TetrominoData.GetCells(type, rotationIndex, _cellBuffer);
            Sprite sprite = board.GhostSprite;

            for (int i = 0; i < 4; i++)
            {
                Vector2Int cell = dropPos + _cellBuffer[i];
                _cells[i].sprite = sprite;
                _cells[i].transform.localPosition = BoardManager.GridToLocalPosition(cell);
                _cells[i].enabled = cell.y >= 0 && cell.y < BoardManager.VisibleHeight;
            }
        }

        public void SetVisible(bool visible)
        {
            for (int i = 0; i < 4; i++)
            {
                if (_cells[i] != null)
                    _cells[i].enabled = visible;
            }
        }
    }
}
