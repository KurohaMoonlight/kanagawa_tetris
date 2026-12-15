using System.Collections.Generic;
using KanagawaTetris.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KanagawaTetris.UI
{
    /// <summary>
    /// Displays Score, Lines, Level, Hold slot, Next Queue, Pause/Restart controls,
    /// and the Ready/Paused/GameOver overlay using the Kanagawa UI sprites.
    /// </summary>
    public class TetrisHUD : MonoBehaviour
    {
        [Header("Core")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TetrominoSpriteEntry[] pieceShapeSprites;

        [Header("Stats Text")]
        [SerializeField] private Text scoreText;
        [SerializeField] private Text levelText;
        [SerializeField] private Text linesText;

        [Header("Hold & Next Previews")]
        [SerializeField] private Image holdPreviewImage;
        [SerializeField] private Image[] nextPreviewImages;

        [Header("HUD Buttons")]
        [SerializeField] private Button pauseButton;

        [Header("Overlay")]
        [SerializeField] private GameObject overlayRoot;
        [SerializeField] private Text overlayTitleText;
        [SerializeField] private Text overlaySubtitleText;
        [SerializeField] private Button primaryActionButton;
        [SerializeField] private Text primaryActionText;
        [SerializeField] private Button restartButton;

        private readonly Dictionary<TetrominoType, Sprite> _shapeLookup = new();

        private void Awake()
        {
            if (gameManager == null)
                gameManager = FindFirstObjectByType<GameManager>();

            BuildShapeLookup();
            EnsureButtonSFX(pauseButton);
            EnsureButtonSFX(primaryActionButton);
            EnsureButtonSFX(restartButton);
        }

        private static void EnsureButtonSFX(Button button)
        {
            if (button != null && button.GetComponent<UIButtonSFX>() == null)
                button.gameObject.AddComponent<UIButtonSFX>();
        }

        private void OnEnable()
        {
            if (gameManager != null)
            {
                gameManager.OnStatsChanged += HandleStatsChanged;
                gameManager.OnStateChanged += HandleStateChanged;
                gameManager.OnHoldChanged += HandleHoldChanged;
                gameManager.OnNextQueueChanged += HandleNextQueueChanged;
            }

            if (pauseButton != null)
                pauseButton.onClick.AddListener(HandlePauseClicked);
            if (primaryActionButton != null)
                primaryActionButton.onClick.AddListener(HandlePrimaryActionClicked);
            if (restartButton != null)
                restartButton.onClick.AddListener(HandleRestartClicked);
        }

        private void OnDisable()
        {
            if (gameManager != null)
            {
                gameManager.OnStatsChanged -= HandleStatsChanged;
                gameManager.OnStateChanged -= HandleStateChanged;
                gameManager.OnHoldChanged -= HandleHoldChanged;
                gameManager.OnNextQueueChanged -= HandleNextQueueChanged;
            }

            if (pauseButton != null)
                pauseButton.onClick.RemoveListener(HandlePauseClicked);
            if (primaryActionButton != null)
                primaryActionButton.onClick.RemoveListener(HandlePrimaryActionClicked);
            if (restartButton != null)
                restartButton.onClick.RemoveListener(HandleRestartClicked);
        }

        private void Start()
        {
            if (gameManager != null)
            {
                HandleStatsChanged(gameManager.Score, gameManager.Lines, gameManager.Level);
                HandleHoldChanged(gameManager.HoldType, gameManager.CanHold);
                HandleNextQueueChanged(gameManager.NextQueue);
                HandleStateChanged(gameManager.State);
            }
        }

        private void BuildShapeLookup()
        {
            _shapeLookup.Clear();
            if (pieceShapeSprites == null) return;
            foreach (var entry in pieceShapeSprites)
            {
                if (entry.sprite != null)
                    _shapeLookup[entry.type] = entry.sprite;
            }
        }

        private Sprite GetShapeSprite(TetrominoType type)
        {
            if (_shapeLookup.Count == 0)
                BuildShapeLookup();
            return _shapeLookup.TryGetValue(type, out var sprite) ? sprite : null;
        }

        private void HandleStatsChanged(int score, int lines, int level)
        {
            if (scoreText != null) scoreText.text = score.ToString("N0");
            if (levelText != null) levelText.text = level.ToString();
            if (linesText != null) linesText.text = lines.ToString();
        }

        private void HandleHoldChanged(TetrominoType? holdType, bool canHold)
        {
            if (holdPreviewImage == null) return;

            if (holdType.HasValue)
            {
                holdPreviewImage.sprite = GetShapeSprite(holdType.Value);
                holdPreviewImage.enabled = holdPreviewImage.sprite != null;
                holdPreviewImage.color = canHold
                    ? Color.white
                    : new Color(1f, 1f, 1f, 0.45f);
            }
            else
            {
                holdPreviewImage.sprite = null;
                holdPreviewImage.enabled = false;
            }
        }

        private void HandleNextQueueChanged(IReadOnlyList<TetrominoType> queue)
        {
            if (nextPreviewImages == null) return;

            for (int i = 0; i < nextPreviewImages.Length; i++)
            {
                var img = nextPreviewImages[i];
                if (img == null) continue;

                if (queue != null && i < queue.Count)
                {
                    img.sprite = GetShapeSprite(queue[i]);
                    img.enabled = img.sprite != null;
                }
                else
                {
                    img.sprite = null;
                    img.enabled = false;
                }
            }
        }

        private void HandleStateChanged(GameState state)
        {
            if (pauseButton != null)
                pauseButton.interactable = state == GameState.Playing || state == GameState.Paused;

            if (overlayRoot == null) return;

            bool showOverlay = state != GameState.Playing;
            overlayRoot.SetActive(showOverlay);

            if (!showOverlay) return;

            switch (state)
            {
                case GameState.Ready:
                    if (overlayTitleText != null) overlayTitleText.text = "KANAGAWA TETRIS";
                    if (overlaySubtitleText != null) overlaySubtitleText.text = "Press Start or Enter";
                    if (primaryActionButton != null) primaryActionButton.gameObject.SetActive(true);
                    if (primaryActionText != null) primaryActionText.text = "START";
                    if (restartButton != null) restartButton.gameObject.SetActive(false);
                    break;

                case GameState.Paused:
                    if (overlayTitleText != null) overlayTitleText.text = "PAUSED";
                    if (overlaySubtitleText != null && gameManager != null)
                        overlaySubtitleText.text = $"Score: {gameManager.Score:N0}  |  Lines: {gameManager.Lines}";
                    if (primaryActionButton != null) primaryActionButton.gameObject.SetActive(true);
                    if (primaryActionText != null) primaryActionText.text = "RESUME";
                    if (restartButton != null) restartButton.gameObject.SetActive(true);
                    break;

                case GameState.GameOver:
                    if (overlayTitleText != null) overlayTitleText.text = "GAME OVER";
                    if (overlaySubtitleText != null && gameManager != null)
                        overlaySubtitleText.text = $"Final Score: {gameManager.Score:N0}\nLevel {gameManager.Level}  •  Lines {gameManager.Lines}";
                    if (primaryActionButton != null) primaryActionButton.gameObject.SetActive(false);
                    if (restartButton != null) restartButton.gameObject.SetActive(true);
                    break;
            }
        }

        private void HandlePauseClicked()
        {
            if (gameManager != null)
                gameManager.TogglePause();
        }

        private void HandlePrimaryActionClicked()
        {
            if (gameManager != null)
                gameManager.StartGame();
        }

        private void HandleRestartClicked()
        {
            if (gameManager != null)
                gameManager.RestartGame();
        }
    }
}
