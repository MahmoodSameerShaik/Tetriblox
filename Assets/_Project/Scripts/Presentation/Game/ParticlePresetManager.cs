using UnityEngine;

namespace Tetriblox.Presentation.Game
{
    public enum EffectPreset
    {
        Explosion,
        Destroy,
        Magic,
        Ice,
        Fire,
        Gold,
        Coins,
        Stars,
        Reward,
        Combo,
        Objective
    }

    public class ParticlePresetManager : MonoBehaviour
    {
        public static ParticlePresetManager? Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
        }

        public void PlayPresetEffect(EffectPreset preset, Vector3 position, Color? tint = null)
        {
            Color defaultColor = tint ?? Color.white;
            int count = 15;
            float size = 1f;
            float speed = 5f;
            float gravity = 0.5f;

            switch (preset)
            {
                case EffectPreset.Explosion:
                    defaultColor = tint ?? new Color(1.0f, 0.45f, 0.1f, 1f); // Fire Orange
                    count = 45;
                    size = 1.8f;
                    speed = 10f;
                    gravity = 0.8f;
                    break;
                case EffectPreset.Destroy:
                    defaultColor = tint ?? new Color(0.8f, 0.8f, 0.8f, 0.9f); // Dust Grey
                    count = 20;
                    size = 1.1f;
                    speed = 4f;
                    gravity = 0.4f;
                    break;
                case EffectPreset.Magic:
                    defaultColor = tint ?? new Color(0.68f, 0.4f, 1.0f, 1f); // Magic Purple
                    count = 25;
                    size = 1.3f;
                    speed = 6f;
                    gravity = -0.2f; // float up
                    break;
                case EffectPreset.Ice:
                    defaultColor = tint ?? new Color(0.55f, 0.85f, 1.0f, 0.85f); // Ice Blue
                    count = 30;
                    size = 1.2f;
                    speed = 5f;
                    gravity = 0.6f;
                    break;
                case EffectPreset.Fire:
                    defaultColor = tint ?? new Color(1.0f, 0.25f, 0.15f, 1f); // Crimson Flame
                    count = 25;
                    size = 1.4f;
                    speed = 7f;
                    gravity = -0.4f; // rise up
                    break;
                case EffectPreset.Gold:
                    defaultColor = tint ?? new Color(1.0f, 0.85f, 0.15f, 1f); // Gold Spark
                    count = 20;
                    size = 1.0f;
                    speed = 5f;
                    gravity = 0.3f;
                    break;
                case EffectPreset.Coins:
                    defaultColor = tint ?? new Color(1.0f, 0.9f, 0.2f, 1f); // Coin Burst
                    count = 12;
                    size = 1.5f;
                    speed = 6f;
                    gravity = 0.9f;
                    break;
                case EffectPreset.Stars:
                    defaultColor = tint ?? new Color(1.0f, 0.98f, 0.6f, 1f); // Star Dust
                    count = 15;
                    size = 1.2f;
                    speed = 4f;
                    gravity = 0.1f;
                    break;
                case EffectPreset.Reward:
                    defaultColor = tint ?? new Color(0.35f, 0.95f, 0.6f, 1f); // Emerald Sparkle
                    count = 25;
                    size = 1.5f;
                    speed = 8f;
                    gravity = 0.2f;
                    break;
                case EffectPreset.Combo:
                    defaultColor = tint ?? new Color(1.0f, 0.3f, 0.8f, 1f); // Pink Flare
                    count = 35;
                    size = 1.6f;
                    speed = 9f;
                    gravity = 0.3f;
                    break;
                case EffectPreset.Objective:
                    defaultColor = tint ?? new Color(0.2f, 0.88f, 1.0f, 1f); // Cyan Ray
                    count = 30;
                    size = 1.4f;
                    speed = 6f;
                    gravity = 0.1f;
                    break;
            }

            CreateParticles(position, defaultColor, count, size, speed, gravity);
        }

        private const string PoolKey = "ParticlePreset";

        private static GameObject CreateParticleObject()
        {
            GameObject pObj = new GameObject("ProceduralParticles", typeof(ParticleSystem));
            var psr = pObj.GetComponent<ParticleSystemRenderer>();
            psr.material = new Material(Shader.Find("Sprites/Default"));
            return pObj;
        }

        private void CreateParticles(Vector3 position, Color color, int count, float size, float speed, float gravity)
        {
            GameObject pObj = PoolManager.Instance.SpawnFromFactory(PoolKey, CreateParticleObject);
            pObj.transform.SetParent(null, true); // world space, not UI - detach from the pool manager's transform
            pObj.transform.position = position;

            ParticleSystem ps = pObj.GetComponent<ParticleSystem>();
            ps.Clear();

            var main = ps.main;
            main.startColor = color;
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f * size, 0.28f * size);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.gravityModifier = gravity;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.burstCount = 1;
            emission.SetBurst(0, new ParticleSystem.Burst(0f, count));

            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 1f;
            limit.dampen = 0.15f;

            ps.Play();
            StartCoroutine(ReturnParticleAfterDelay(pObj, 1.2f));
        }

        private System.Collections.IEnumerator ReturnParticleAfterDelay(GameObject pObj, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (pObj != null)
            {
                PoolManager.Instance.DespawnToFactory(PoolKey, pObj);
            }
        }
    }
}
