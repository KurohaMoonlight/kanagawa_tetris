using System.Collections;
using System.Collections.Generic;
using KanagawaTetris.Core;
using UnityEngine;

namespace KanagawaTetris.FX
{
    /// <summary>
    /// Handles Kanagawa visual effects: 4-frame line clear sweep, ambient drifting sakura petals,
    /// and sunago/kintsugi/aqua burst particles on hard drop and line clears.
    /// </summary>
    public class KanagawaFXController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private ActivePiece activePiece;

        [Header("Sprites")]
        [SerializeField] private Sprite[] lineClearFrames; // 4 frames from line_clear_4frames_320x48
        [SerializeField] private Sprite[] particleSprites; // 0: sunago_spark, 1: sakura_petal, 2: aqua_droplet, 3: kintsugi_shard

        [Header("Line Clear")]
        [SerializeField] private float lineClearFrameDuration = 0.06f;
        [SerializeField] private int lineClearSortingOrder = 4;
        [SerializeField] private Vector3 lineClearScale = new Vector3(1f, 1f, 1f);

        [Header("Ambient Sakura")]
        [SerializeField] private int ambientPetalCount = 16;
        [SerializeField] private int particleSortingOrder = 3;

        private struct AmbientPetal
        {
            public SpriteRenderer renderer;
            public Vector3 velocity;
            public float swayPhase;
            public float swaySpeed;
            public float spinSpeed;
        }

        private AmbientPetal[] _ambientPetals;

        private void Awake()
        {
            if (gameManager == null)
                gameManager = FindFirstObjectByType<GameManager>();
            if (activePiece == null)
                activePiece = FindFirstObjectByType<ActivePiece>();
        }

        private void OnEnable()
        {
            if (gameManager != null)
                gameManager.OnLinesCleared += HandleLinesCleared;
            if (activePiece != null)
                activePiece.OnPieceHardDropped += HandleHardDropped;
        }

        private void OnDisable()
        {
            if (gameManager != null)
                gameManager.OnLinesCleared -= HandleLinesCleared;
            if (activePiece != null)
                activePiece.OnPieceHardDropped -= HandleHardDropped;
        }

        private void Start()
        {
            InitAmbientPetals();
        }

        private void Update()
        {
            UpdateAmbientPetals();
        }

        private void InitAmbientPetals()
        {
            if (particleSprites == null || particleSprites.Length <= 1 || particleSprites[1] == null)
                return;

            Sprite petalSprite = particleSprites[1]; // sakura_petal
            _ambientPetals = new AmbientPetal[ambientPetalCount];

            for (int i = 0; i < ambientPetalCount; i++)
            {
                var go = new GameObject($"AmbientSakura_{i}");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = petalSprite;
                sr.sortingOrder = -5; // Between background (-10) and board (-2)
                sr.color = new Color(1f, 1f, 1f, Random.Range(0.35f, 0.75f));

                float scale = Random.Range(0.35f, 0.7f);
                go.transform.localScale = new Vector3(scale, scale, 1f);
                go.transform.position = new Vector3(Random.Range(-20f, 20f), Random.Range(-12f, 12f), 0f);

                _ambientPetals[i] = new AmbientPetal
                {
                    renderer = sr,
                    velocity = new Vector3(Random.Range(-1.1f, -0.3f), Random.Range(-1.4f, -0.6f), 0f),
                    swayPhase = Random.Range(0f, Mathf.PI * 2f),
                    swaySpeed = Random.Range(1.2f, 2.5f),
                    spinSpeed = Random.Range(-60f, 60f)
                };
            }
        }

        private void UpdateAmbientPetals()
        {
            if (_ambientPetals == null) return;

            float dt = Time.deltaTime;
            for (int i = 0; i < _ambientPetals.Length; i++)
            {
                ref var petal = ref _ambientPetals[i];
                if (petal.renderer == null) continue;

                petal.swayPhase += petal.swaySpeed * dt;
                Vector3 pos = petal.renderer.transform.position;
                pos += petal.velocity * dt;
                pos.x += Mathf.Sin(petal.swayPhase) * 0.4f * dt;

                if (pos.y < -13f || pos.x < -22f)
                {
                    pos.y = 13f;
                    pos.x = Random.Range(-16f, 22f);
                }

                petal.renderer.transform.position = pos;
                petal.renderer.transform.Rotate(0f, 0f, petal.spinSpeed * dt);
            }
        }

        private void HandleHardDropped()
        {
            if (activePiece == null) return;
            Vector3 worldPos = BoardManager.GridToLocalPosition(activePiece.CurrentPosition);
            SpawnBurst(worldPos, 0, 5, 1.4f, 3.2f, 0.35f); // sunago_spark
            SpawnBurst(worldPos, 2, 3, 1.2f, 2.6f, 0.35f); // aqua_droplet
        }

        private void HandleLinesCleared(IReadOnlyList<int> clearedRows)
        {
            if (clearedRows == null) return;

            bool isTetris = clearedRows.Count >= 4;
            for (int i = 0; i < clearedRows.Count; i++)
            {
                int row = clearedRows[i];
                Vector3 rowCenter = new Vector3(0f, row - 9.5f, 0f);
                StartCoroutine(PlayLineClearSequence(rowCenter));

                SpawnBurst(rowCenter, 0, isTetris ? 10 : 6, 4.5f, 4.2f, 0.45f); // sunago_spark
                if (isTetris)
                {
                    SpawnBurst(rowCenter, 3, 8, 4.8f, 5.2f, 0.6f); // kintsugi_shard
                }
            }
        }

        private IEnumerator PlayLineClearSequence(Vector3 center)
        {
            if (lineClearFrames == null || lineClearFrames.Length == 0)
                yield break;

            var go = new GameObject("LineClearFX");
            go.transform.SetParent(transform, false);
            go.transform.position = center;
            go.transform.localScale = lineClearScale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = lineClearSortingOrder;

            for (int i = 0; i < lineClearFrames.Length; i++)
            {
                sr.sprite = lineClearFrames[i];
                yield return new WaitForSeconds(lineClearFrameDuration);
            }

            Destroy(go);
        }

        private void SpawnBurst(Vector3 center, int spriteIndex, int count, float spreadX, float speed, float lifetime)
        {
            if (particleSprites == null || spriteIndex < 0 || spriteIndex >= particleSprites.Length)
                return;

            Sprite sprite = particleSprites[spriteIndex];
            if (sprite == null) return;

            for (int i = 0; i < count; i++)
            {
                Vector3 offset = new Vector3(Random.Range(-spreadX, spreadX), Random.Range(-0.25f, 0.25f), 0f);
                Vector2 dir = new Vector2(Random.Range(-1f, 1f), Random.Range(0.2f, 1.2f)).normalized;
                StartCoroutine(AnimateBurstParticle(sprite, center + offset, dir * Random.Range(speed * 0.5f, speed), lifetime));
            }
        }

        private IEnumerator AnimateBurstParticle(Sprite sprite, Vector3 startPos, Vector2 velocity, float lifetime)
        {
            var go = new GameObject("BurstParticle");
            go.transform.SetParent(transform, false);
            go.transform.position = startPos;
            float scale = Random.Range(0.45f, 0.85f);
            go.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = particleSortingOrder;

            float elapsed = 0f;
            while (elapsed < lifetime)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                velocity.y -= 6f * dt;
                go.transform.position += (Vector3)(velocity * dt);
                go.transform.Rotate(0f, 0f, 180f * dt);

                float alpha = 1f - (elapsed / lifetime);
                sr.color = new Color(1f, 1f, 1f, alpha);
                yield return null;
            }

            Destroy(go);
        }
    }
}
