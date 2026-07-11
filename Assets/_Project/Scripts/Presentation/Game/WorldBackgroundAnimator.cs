using System.Collections.Generic;
using UnityEngine;
using Tetriblox.Presentation.Theme;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Spawns and animates lightweight background visual elements matching the active world theme.
    /// Runs procedural animations without external rendering package dependencies.
    /// </summary>
    public class WorldBackgroundAnimator : MonoBehaviour
    {
        private string _activeNodeStyle = "forest";
        private List<GameObject> _particles = new();
        private float _spawnTimer;
        private Camera? _mainCamera;

        private void Start()
        {
            _mainCamera = Camera.main;
        }

        public void ChangeTheme(string nodeStyle)
        {
            _activeNodeStyle = nodeStyle.ToLowerInvariant();
            
            // Clean up existing background particles
            foreach (var p in _particles)
            {
                if (p != null) Destroy(p);
            }
            _particles.Clear();
        }

        private void Update()
        {
            _spawnTimer += Time.deltaTime;
            float spawnInterval = _activeNodeStyle switch
            {
                "volcano" => 0.15f,
                "frozen" => 0.25f,
                "crystal" => 0.4f,
                _ => 0.6f // Forest/Ruins
            };

            if (_spawnTimer >= spawnInterval && _particles.Count < 50)
            {
                _spawnTimer = 0f;
                SpawnBackgroundParticle();
            }

            UpdateBackgroundParticles();
        }

        private void SpawnBackgroundParticle()
        {
            if (_mainCamera == null) return;

            // Generate spawn position just outside or within viewport bounds
            float viewportX = Random.Range(0f, 1f);
            float viewportY = _activeNodeStyle == "volcano" ? 0f : 1f; // spawn at bottom for volcano, top for others
            
            if (_activeNodeStyle == "crystal")
            {
                // Crystals spawn randomly anywhere
                viewportY = Random.Range(0.2f, 0.8f);
            }

            Vector3 worldPos = _mainCamera.ViewportToWorldPoint(new Vector3(viewportX, viewportY, 10f));
            worldPos.z = 5f; // place behind board elements

            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            obj.name = "BgParticle";
            Destroy(obj.GetComponent("MeshCollider")); // remove physics collider

            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            // Procedural texture for particles (soft circle)
            Texture2D tex = new Texture2D(16, 16);
            for (int x = 0; x < 16; x++)
            {
                for (int y = 0; y < 16; y++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 7.5f));
                    float alpha = Mathf.Clamp01(1.0f - (dist / 7.5f));
                    tex.SetPixel(x, y, new Color(1, 1, 1, alpha * alpha));
                }
            }
            tex.Apply();

            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.mainTexture = tex;
            
            Color pColor = _activeNodeStyle switch
            {
                "forest" => new Color(0.4f, 0.8f, 0.5f, 0.4f), // leaf green
                "crystal" => new Color(0.2f, 0.7f, 1.0f, 0.5f), // neon cyan
                "ruins" => new Color(0.7f, 0.6f, 0.5f, 0.3f), // dusty tan
                "frozen" => new Color(0.9f, 0.95f, 1.0f, 0.6f), // soft snow
                "volcano" => new Color(1.0f, 0.4f, 0.1f, 0.6f), // ash ember
                _ => new Color(1, 1, 1, 0.3f)
            };
            mat.color = pColor;
            renderer.material = mat;

            float size = Random.Range(0.15f, 0.35f);
            obj.transform.localScale = new Vector3(size, size, 1f);
            obj.transform.position = worldPos;

            _particles.Add(obj);
        }

        private void UpdateBackgroundParticles()
        {
            if (_mainCamera == null) return;

            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                GameObject obj = _particles[i];
                if (obj == null)
                {
                    _particles.RemoveAt(i);
                    continue;
                }

                // Apply movement vectors based on theme
                Vector3 pos = obj.transform.position;
                switch (_activeNodeStyle)
                {
                    case "volcano":
                        // Embers float upwards and sway
                        pos.y += Time.deltaTime * Random.Range(1.5f, 3.0f);
                        pos.x += Mathf.Sin(Time.time * 2f + pos.y) * Time.deltaTime * 0.5f;
                        break;
                    case "frozen":
                        // Snow falls down and sways
                        pos.y -= Time.deltaTime * Random.Range(0.8f, 1.8f);
                        pos.x += Mathf.Sin(Time.time * 1f + pos.y) * Time.deltaTime * 0.3f;
                        break;
                    case "crystal":
                        // Crystal sparkles slowly pulse size and fade
                        var renderer = obj.GetComponent<MeshRenderer>();
                        Color c = renderer.material.color;
                        c.a -= Time.deltaTime * 0.25f;
                        renderer.material.color = c;
                        if (c.a <= 0f)
                        {
                            Destroy(obj);
                            _particles.RemoveAt(i);
                            continue;
                        }
                        break;
                    default: // Forest / Ruins
                        // Leaf/dust drift downwards and left/right
                        pos.y -= Time.deltaTime * Random.Range(0.4f, 1.0f);
                        pos.x += Mathf.Cos(Time.time * 0.5f + pos.y) * Time.deltaTime * 0.2f;
                        break;
                }

                obj.transform.position = pos;

                // Check viewport bounds bounds checking
                Vector3 vp = _mainCamera.WorldToViewportPoint(pos);
                if (vp.y < -0.1f || vp.y > 1.1f || vp.x < -0.1f || vp.x > 1.1f)
                {
                    Destroy(obj);
                    _particles.RemoveAt(i);
                }
            }
        }

        private void OnDestroy()
        {
            foreach (var p in _particles)
            {
                if (p != null) Destroy(p);
            }
            _particles.Clear();
        }
    }
}
