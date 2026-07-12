using System;
using System.Collections;
using System.Collections.Generic;
using Tetriblox.Presentation.Animations;
using UnityEngine;
using UnityEngine.UI;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Manages particle effects and visual juice hooks across gameplay and menu screens.
    /// Works with external particle prefabs or generates procedural lightweight bursts if prefabs are absent.
    /// </summary>
    public class ParticleManager : MonoBehaviour
    {
        /// <summary>
        /// Accessibility: when true, every burst spawns roughly a third as many particles.
        /// Set once from PlayerSettings.ReducedParticles rather than threading a flag through
        /// every call site.
        /// </summary>
        public static bool ReducedParticles = false;

        [Header("Optional Particle Prefabs")]
        public GameObject? LandingPrefab;
        public GameObject? RotationPrefab;
        public GameObject? LineClearPrefab;
        public GameObject? ComboPrefab;
        public GameObject? StarsPrefab;
        public GameObject? VictoryPrefab;
        public GameObject? CoinsPrefab;
        public GameObject? UnlockPrefab;

        private static ParticleManager? _instance;
        public static ParticleManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<ParticleManager>();
                    if (_instance == null)
                    {
                        GameObject obj = new GameObject("ParticleManager");
                        _instance = obj.AddComponent<ParticleManager>();
                    }
                }
                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
        }

        #region Particle Hooks
        public void PlayLandingEffect(Vector3 worldPosition, Color blockColor)
        {
            if (LandingPrefab != null)
            {
                Instantiate(LandingPrefab, worldPosition, Quaternion.identity);
                return;
            }
            StartCoroutine(SpawnProceduralBurst(worldPosition, blockColor, count: 6, speed: 3.5f, size: 0.18f));
        }

        public void PlayRotationEffect(Vector3 worldPosition)
        {
            if (RotationPrefab != null)
            {
                Instantiate(RotationPrefab, worldPosition, Quaternion.identity);
                return;
            }
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(0.4f, 0.9f, 1f, 0.7f), count: 4, speed: 2.0f, size: 0.12f));
        }

        public void PlayLineClearEffect(Vector3 worldPosition, Color lineColor, int comboCount = 1)
        {
            if (LineClearPrefab != null)
            {
                Instantiate(LineClearPrefab, worldPosition, Quaternion.identity);
                return;
            }
            int count = Mathf.Min(24, 10 + comboCount * 4);
            StartCoroutine(SpawnProceduralBurst(worldPosition, lineColor, count: count, speed: 6.5f, size: 0.28f));
        }

        public void PlayComboEffect(Vector3 worldPosition, int combo)
        {
            if (ComboPrefab != null)
            {
                Instantiate(ComboPrefab, worldPosition, Quaternion.identity);
                return;
            }
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(1f, 0.85f, 0.2f, 1f), count: 12, speed: 5.0f, size: 0.25f));
        }

        public void PlayStarEffect(Vector3 worldPosition)
        {
            if (StarsPrefab != null)
            {
                Instantiate(StarsPrefab, worldPosition, Quaternion.identity);
                return;
            }
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(1f, 0.9f, 0.1f, 1f), count: 15, speed: 4.0f, size: 0.22f));
        }

        public void PlayVictoryEffect(Vector3 worldPosition)
        {
            if (VictoryPrefab != null)
            {
                Instantiate(VictoryPrefab, worldPosition, Quaternion.identity);
                return;
            }
            // Confetti multi-color burst
            Color[] colors = { Color.cyan, Color.yellow, Color.magenta, Color.green, new Color(1f, 0.5f, 0f) };
            for (int i = 0; i < colors.Length; i++)
            {
                StartCoroutine(SpawnProceduralBurst(worldPosition + UnityEngine.Random.insideUnitSphere * 0.5f, colors[i], count: 10, speed: 7f, size: 0.3f));
            }
        }

        public void PlayCoinEffect(Vector3 worldPosition)
        {
            if (CoinsPrefab != null)
            {
                Instantiate(CoinsPrefab, worldPosition, Quaternion.identity);
                return;
            }
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(1f, 0.75f, 0.15f, 1f), count: 8, speed: 4.5f, size: 0.2f));
        }

        public void PlayUnlockEffect(Vector3 worldPosition)
        {
            if (UnlockPrefab != null)
            {
                Instantiate(UnlockPrefab, worldPosition, Quaternion.identity);
                return;
            }
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(0.3f, 1f, 0.6f, 1f), count: 16, speed: 5.5f, size: 0.26f));
        }

        public void PlayIceBreakEffect(Vector3 worldPosition)
        {
            // Glacial cyan particle burst for shattered ice block cells
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(0.4f, 0.88f, 1f, 0.95f), count: 16, speed: 5.5f, size: 0.22f));
        }

        /// <summary>Fiery radial burst for TntBlock detonation.</summary>
        public void PlayExplosionEffect(Vector3 worldPosition)
        {
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(1f, 0.55f, 0.1f, 1f), count: 22, speed: 8f, size: 0.3f));
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(1f, 0.85f, 0.3f, 0.9f), count: 10, speed: 4f, size: 0.2f));
        }

        /// <summary>Grey/brown debris burst for a StoneBlock crumbling at 0 integrity.</summary>
        public void PlayStoneBreakEffect(Vector3 worldPosition)
        {
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(0.55f, 0.52f, 0.48f, 1f), count: 14, speed: 4.5f, size: 0.22f));
        }

        /// <summary>Bigger, brighter victory burst for clearing the entire board.</summary>
        public void PlayPerfectClearEffect(Vector3 worldPosition)
        {
            Color[] colors = { Color.white, new Color(0.6f, 0.9f, 1f), new Color(1f, 0.95f, 0.5f) };
            for (int i = 0; i < colors.Length; i++)
            {
                StartCoroutine(SpawnProceduralBurst(worldPosition + UnityEngine.Random.insideUnitSphere * 0.6f, colors[i], count: 16, speed: 8f, size: 0.32f));
            }
        }

        /// <summary>Sharp red impact burst when a boss core takes damage.</summary>
        public void PlayBossAttackEffect(Vector3 worldPosition)
        {
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(0.95f, 0.2f, 0.2f, 1f), count: 10, speed: 5f, size: 0.2f));
        }

        /// <summary>Large multi-color burst for a boss defeat - bigger than a regular explosion.</summary>
        public void PlayBossDefeatEffect(Vector3 worldPosition)
        {
            Color[] colors = { new Color(1f, 0.4f, 0.1f), new Color(1f, 0.85f, 0.2f), Color.white, new Color(0.9f, 0.2f, 0.9f) };
            for (int i = 0; i < colors.Length; i++)
            {
                StartCoroutine(SpawnProceduralBurst(worldPosition + UnityEngine.Random.insideUnitSphere * 0.7f, colors[i], count: 18, speed: 9f, size: 0.34f));
            }
        }

        // ── Sprint 12 Phase 3: rest of the Part 8 particle library ──────
        /// <summary>Slow-rising grey puffs, layered after an explosion for extra weight.</summary>
        public void PlaySmokeEffect(Vector3 worldPosition)
        {
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(0.5f, 0.5f, 0.52f, 0.55f), count: 8, speed: 1.5f, size: 0.3f));
        }

        /// <summary>Fast, hot upward sparks - Volcano boss idle/attack flavor.</summary>
        public void PlayFireEffect(Vector3 worldPosition)
        {
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(1f, 0.5f, 0.1f, 1f), count: 10, speed: 4f, size: 0.16f));
        }

        /// <summary>Gentle green drift - Forest Guardian boss idle/attack flavor.</summary>
        public void PlayLeavesEffect(Vector3 worldPosition)
        {
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(0.4f, 0.75f, 0.3f, 0.9f), count: 9, speed: 2.5f, size: 0.16f));
        }

        /// <summary>Cool blue droplets.</summary>
        public void PlayWaterEffect(Vector3 worldPosition)
        {
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(0.3f, 0.6f, 0.95f, 0.85f), count: 10, speed: 3.5f, size: 0.14f));
        }

        /// <summary>Shimmering purple-pink sparkle - collectible/reward flavor.</summary>
        public void PlayMagicEffect(Vector3 worldPosition)
        {
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(0.75f, 0.4f, 1f, 0.95f), count: 14, speed: 3.8f, size: 0.2f));
        }

        /// <summary>Swirling purple burst for a block entering/exiting a PortalTile.</summary>
        public void PlayPortalEffect(Vector3 worldPosition)
        {
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(0.6f, 0.2f, 0.85f, 0.95f), count: 14, speed: 4.5f, size: 0.2f));
        }

        /// <summary>Sharp red spark for a LaserTile's periodic ambient pulse.</summary>
        public void PlayLaserSparkEffect(Vector3 worldPosition)
        {
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(1f, 0.2f, 0.2f, 0.9f), count: 5, speed: 3f, size: 0.1f));
        }

        /// <summary>
        /// Spawns a floating "+score" text that rises from worldPosition and fades out.
        /// Called on line clear to show score reward feedback.
        /// </summary>
        public void PlayFloatingScore(Vector3 worldPosition, int value, Transform? canvasParent = null)
        {
            StartCoroutine(FloatingScoreRoutine(worldPosition, value, canvasParent));
        }

        /// <summary>
        /// Plays a soft dust puff on piece landing.
        /// </summary>
        public void PlayDustLand(Vector3 worldPosition, Color dustColor)
        {
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(dustColor.r, dustColor.g, dustColor.b, 0.4f),
                count: 8, speed: 2.2f, size: 0.14f));
        }

        /// <summary>
        /// Plays a sparkle ring for world map node glow reveal.
        /// </summary>
        public void PlayNodeGlow(Vector3 worldPosition)
        {
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(0.85f, 1f, 0.60f, 0.8f),
                count: 14, speed: 3.5f, size: 0.18f));
        }

        /// <summary>
        /// Plays slow ambient glowing orbs for the main menu or world map background.
        /// </summary>
        public void PlayMenuAmbient(Vector3 worldPosition)
        {
            StartCoroutine(SpawnProceduralBurst(worldPosition, new Color(0.55f, 0.85f, 1.0f, 0.35f),
                count: 5, speed: 1.2f, size: 0.22f));
        }
        #endregion

        #region Object Pooling
        // Every burst previously created N GameObjects (plus a container) and destroyed them
        // 0.6s later - real GC churn under frequent line-clear/combo play. Pooled particles are
        // deactivated and returned instead, reused by the next burst.
        private readonly Stack<GameObject> _particlePool = new();
        private const int MaxPooledParticles = 128;

        private GameObject RentParticle()
        {
            GameObject p;
            if (_particlePool.Count > 0)
            {
                p = _particlePool.Pop();
                p.SetActive(true);
            }
            else
            {
                p = new GameObject("PooledParticle");
                p.AddComponent<SpriteRenderer>();
            }
            return p;
        }

        private void ReturnParticle(GameObject p)
        {
            if (p == null) return;
            p.SetActive(false);
            p.transform.SetParent(transform, false);
            if (_particlePool.Count < MaxPooledParticles)
            {
                _particlePool.Push(p);
            }
            else
            {
                Destroy(p);
            }
        }

        /// <summary>Test/diagnostics-only: total pooled + currently-active particle GameObjects tracked by this manager.</summary>
        public int PooledParticleCount => _particlePool.Count;
        #endregion

        #region Procedural Juice Emitters
        private IEnumerator SpawnProceduralBurst(Vector3 center, Color color, int count, float speed, float size)
        {
            if (ReducedParticles) count = Mathf.Max(1, count / 3);

            GameObject[] particleObjs = new GameObject[count];
            SpriteRenderer[] particles = new SpriteRenderer[count];
            Vector3[] velocities = new Vector3[count];

            for (int i = 0; i < count; i++)
            {
                GameObject p = RentParticle();
                p.transform.SetParent(null, true);
                p.transform.position = center;
                p.transform.localScale = Vector3.one * size;

                SpriteRenderer sr = p.GetComponent<SpriteRenderer>();
                sr.sprite = CreateQuadSprite();
                sr.color = color;
                sr.sortingOrder = 100;
                particleObjs[i] = p;
                particles[i] = sr;

                float angle = UnityEngine.Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float spd = speed * UnityEngine.Random.Range(0.6f, 1.4f);
                velocities[i] = new Vector3(Mathf.Cos(angle) * spd, Mathf.Sin(angle) * spd, 0f);
            }

            float duration = 0.6f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;

                for (int i = 0; i < count; i++)
                {
                    if (particleObjs[i] != null)
                    {
                        particleObjs[i].transform.position += velocities[i] * Time.deltaTime;
                        // Add gravity drop to particles
                        velocities[i] += Vector3.down * 9.8f * Time.deltaTime;
                        // Scale and fade
                        float scale = Mathf.Lerp(size, 0f, UIAnimation.Evaluate(EasingType.EaseInCubic, t));
                        particleObjs[i].transform.localScale = Vector3.one * scale;
                        Color c = color;
                        c.a = Mathf.Lerp(color.a, 0f, t);
                        particles[i].color = c;
                    }
                }
                yield return null;
            }

            for (int i = 0; i < count; i++)
            {
                ReturnParticle(particleObjs[i]);
            }
        }

        private static Sprite? _quadSprite;
        private static Sprite CreateQuadSprite()
        {
            if (_quadSprite != null) return _quadSprite;
            Texture2D tex = new Texture2D(16, 16);
            for (int x = 0; x < 16; x++)
            {
                for (int y = 0; y < 16; y++)
                {
                    // Circle alpha falloff for smooth particles
                    float dx = x - 7.5f;
                    float dy = y - 7.5f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - dist / 7.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            _quadSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16);
            return _quadSprite;
        }

        private const string FloatingScorePoolKey = "FloatingScoreText";

        private static GameObject CreateFloatingScoreObject()
        {
            GameObject obj = new GameObject("FloatingScore");
            TextMesh tm = obj.AddComponent<TextMesh>();
            tm.fontSize = 18;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            MeshRenderer mr = obj.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 200;
            return obj;
        }

        private IEnumerator FloatingScoreRoutine(Vector3 worldPos, int value, Transform? canvasParent)
        {
            // World-space text label - rent a pooled instance instead of Instantiate/Destroy per call.
            GameObject obj = PoolManager.Instance.SpawnFromFactory(FloatingScorePoolKey, CreateFloatingScoreObject);
            obj.transform.SetParent(null, true); // detach from the pool manager's transform - this is world space, not UI
            obj.transform.position = worldPos;

            TextMesh tm = obj.GetComponent<TextMesh>();
            tm.text = value > 0 ? $"+{value}" : value.ToString();
            tm.color = new Color(1f, 0.9f, 0.2f, 1f);

            float duration = 1.1f;
            float elapsed = 0f;
            Vector3 startPos = worldPos;

            while (elapsed < duration)
            {
                if (obj == null) yield break;
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                obj.transform.position = startPos + Vector3.up * (t * 1.4f);
                Color c = tm.color;
                c.a = Mathf.Clamp01(1f - UIAnimation.Evaluate(EasingType.EaseInCubic, t));
                tm.color = c;
                yield return null;
            }

            if (obj != null) PoolManager.Instance.DespawnToFactory(FloatingScorePoolKey, obj);
        }
        #endregion
    }
}
