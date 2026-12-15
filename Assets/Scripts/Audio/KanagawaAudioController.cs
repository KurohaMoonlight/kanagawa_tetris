using KanagawaTetris.Core;
using UnityEngine;

namespace KanagawaTetris.Audio
{
    /// <summary>
    /// Plays Kanagawa-themed SFX for tetromino movement, drops, locks, holds, T-spins,
    /// line clears, combos, level-ups, game over, and UI interactions.
    /// </summary>
    public class KanagawaAudioController : MonoBehaviour
    {
        public static KanagawaAudioController Instance { get; private set; }

        [Header("References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private ActivePiece activePiece;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource uiSource;

        [Header("Volume")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.85f;
        [SerializeField, Range(0f, 1f)] private float uiVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] private float moveVolumeScale = 0.55f;
        [SerializeField, Range(0f, 1f)] private float softDropVolumeScale = 0.45f;

        [Header("Gameplay SFX")]
        [SerializeField] private AudioClip moveClip;
        [SerializeField] private AudioClip rotateClip;
        [SerializeField] private AudioClip softDropClip;
        [SerializeField] private AudioClip hardDropClip;
        [SerializeField] private AudioClip lockClip;
        [SerializeField] private AudioClip holdClip;
        [SerializeField] private AudioClip tspinClip;
        [SerializeField] private AudioClip levelUpClip;
        [SerializeField] private AudioClip gameOverClip;

        [Header("Line Clear SFX")]
        [SerializeField] private AudioClip lineClear1Clip;
        [SerializeField] private AudioClip lineClear2Clip;
        [SerializeField] private AudioClip lineClear3Clip;
        [SerializeField] private AudioClip tetris4Clip;

        [Header("Combo SFX (1..5+)")]
        [SerializeField] private AudioClip[] comboClips = new AudioClip[5];

        [Header("UI SFX")]
        [SerializeField] private AudioClip uiHoverClip;
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField] private AudioClip pauseClip;

        private GameState _previousState = GameState.Ready;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (gameManager == null)
                gameManager = FindFirstObjectByType<GameManager>();
            if (activePiece == null)
                activePiece = FindFirstObjectByType<ActivePiece>();

            sfxSource = EnsureAudioSource(sfxSource, "SFXSource");
            uiSource = EnsureAudioSource(uiSource, "UISource");
        }

        private void OnEnable()
        {
            if (gameManager != null)
            {
                _previousState = gameManager.State;
                gameManager.OnStateChanged += HandleStateChanged;
                gameManager.OnLineClearScored += HandleLineClearScored;
                gameManager.OnLevelUp += HandleLevelUp;
                gameManager.OnPieceHeld += HandlePieceHeld;
                gameManager.OnTSpin += HandleTSpin;
            }

            if (activePiece != null)
            {
                activePiece.OnPieceMoved += HandlePieceMoved;
                activePiece.OnPieceRotated += HandlePieceRotated;
                activePiece.OnPieceSoftDropped += HandlePieceSoftDropped;
                activePiece.OnPieceHardDropped += HandlePieceHardDropped;
                activePiece.OnPieceLocked += HandlePieceLocked;
            }
        }

        private void OnDisable()
        {
            if (gameManager != null)
            {
                gameManager.OnStateChanged -= HandleStateChanged;
                gameManager.OnLineClearScored -= HandleLineClearScored;
                gameManager.OnLevelUp -= HandleLevelUp;
                gameManager.OnPieceHeld -= HandlePieceHeld;
                gameManager.OnTSpin -= HandleTSpin;
            }

            if (activePiece != null)
            {
                activePiece.OnPieceMoved -= HandlePieceMoved;
                activePiece.OnPieceRotated -= HandlePieceRotated;
                activePiece.OnPieceSoftDropped -= HandlePieceSoftDropped;
                activePiece.OnPieceHardDropped -= HandlePieceHardDropped;
                activePiece.OnPieceLocked -= HandlePieceLocked;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void PlayUIHover()
        {
            PlayUI(uiHoverClip, 0.7f);
        }

        public void PlayUIClick()
        {
            PlayUI(uiClickClip, 1f);
        }

        private AudioSource EnsureAudioSource(AudioSource existing, string childName)
        {
            if (existing != null)
            {
                existing.playOnAwake = false;
                existing.spatialBlend = 0f;
                return existing;
            }

            var child = transform.Find(childName);
            GameObject go = child != null ? child.gameObject : new GameObject(childName);
            if (child == null)
                go.transform.SetParent(transform, false);

            var source = go.GetComponent<AudioSource>();
            if (source == null)
                source = go.AddComponent<AudioSource>();

            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        private void PlaySfx(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
        }

        private void PlayUI(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null || uiSource == null) return;
            uiSource.PlayOneShot(clip, uiVolume * volumeScale);
        }

        private void HandlePieceMoved() => PlaySfx(moveClip, moveVolumeScale);
        private void HandlePieceRotated() => PlaySfx(rotateClip);
        private void HandlePieceSoftDropped() => PlaySfx(softDropClip, softDropVolumeScale);
        private void HandlePieceHardDropped() => PlaySfx(hardDropClip);
        private void HandlePieceHeld() => PlaySfx(holdClip);
        private void HandleTSpin() => PlaySfx(tspinClip);
        private void HandleLevelUp(int newLevel) => PlaySfx(levelUpClip);

        private void HandlePieceLocked(TetrominoType _)
        {
            if (activePiece != null && activePiece.LastLockWasHardDrop)
                return;

            PlaySfx(lockClip);
        }

        private void HandleLineClearScored(int clearedCount, int comboCount, bool isTSpin)
        {
            AudioClip clearClip = clearedCount switch
            {
                1 => lineClear1Clip,
                2 => lineClear2Clip,
                3 => lineClear3Clip,
                _ => tetris4Clip
            };
            PlaySfx(clearClip);

            if (comboCount >= 2 && comboClips != null && comboClips.Length > 0)
            {
                int comboIndex = Mathf.Clamp(comboCount - 2, 0, comboClips.Length - 1);
                PlaySfx(comboClips[comboIndex], 0.9f);
            }
        }

        private void HandleStateChanged(GameState newState)
        {
            if (newState == GameState.Paused || (_previousState == GameState.Paused && newState == GameState.Playing))
            {
                PlayUI(pauseClip);
            }
            else if (newState == GameState.GameOver)
            {
                PlaySfx(gameOverClip);
            }

            _previousState = newState;
        }
    }
}
