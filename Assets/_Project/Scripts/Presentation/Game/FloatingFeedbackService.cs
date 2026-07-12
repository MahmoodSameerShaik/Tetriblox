using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Tetriblox.Presentation.Game
{
    public interface IFloatingFeedbackService
    {
        void CreateFloatingText(Vector3 worldPos, string text, Color color, float scale = 1.0f);
        void CreateFloatingScore(Vector3 worldPos, int value);
        void CreateFloatingCoins(Vector3 worldPos, int coins);
        void CreateFloatingPraise(Vector3 worldPos, string praiseType);
    }

    public class FloatingFeedbackService : MonoBehaviour, IFloatingFeedbackService
    {
        public static FloatingFeedbackService? Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
        }

        private const string PoolKey = "FloatingText";

        private static GameObject CreateTextObject()
        {
            GameObject textObj = new GameObject("FloatingText", typeof(RectTransform), typeof(Text));
            Shadow shadow = textObj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.7f);
            shadow.effectDistance = new Vector2(2, -2);
            return textObj;
        }

        public void CreateFloatingText(Vector3 worldPos, string text, Color color, float scale = 1.0f)
        {
            var canvas = GameObject.Find("Canvas");
            if (canvas == null) return;

            GameObject textObj = PoolManager.Instance.SpawnFromFactory(PoolKey, CreateTextObject, canvas.transform);
            textObj.transform.localScale = Vector3.one;

            Vector2 screenPos;
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                screenPos = mainCam.WorldToScreenPoint(worldPos);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvas.GetComponent<RectTransform>(),
                    screenPos,
                    canvas.GetComponent<Canvas>().worldCamera,
                    out Vector2 localPoint
                );
                textObj.GetComponent<RectTransform>().anchoredPosition = localPoint;
            }
            else
            {
                textObj.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            }

            Text t = textObj.GetComponent<Text>();
            t.text = text;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = Mathf.RoundToInt(30 * scale);
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;

            StartCoroutine(AnimateText(textObj, t));
        }

        public void CreateFloatingScore(Vector3 worldPos, int value)
        {
            CreateFloatingText(worldPos, $"+{value}", new Color(1.0f, 0.85f, 0.2f, 1f), 1.2f);
        }

        public void CreateFloatingCoins(Vector3 worldPos, int coins)
        {
            CreateFloatingText(worldPos, $"+{coins} Coins", new Color(1.0f, 0.82f, 0.1f, 1f), 1.1f);
        }

        public void CreateFloatingPraise(Vector3 worldPos, string praiseType)
        {
            Color praiseColor = praiseType.Contains("Combo") ? new Color(1.0f, 0.35f, 0.8f, 1f) : new Color(0.1f, 0.95f, 1.0f, 1f);
            CreateFloatingText(worldPos, praiseType, praiseColor, 1.3f);
        }

        private IEnumerator AnimateText(GameObject obj, Text text)
        {
            float duration = 1.0f;
            float elapsed = 0f;
            RectTransform rt = obj.GetComponent<RectTransform>();
            Vector2 startPos = rt.anchoredPosition;
            Color startColor = text.color;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float pct = elapsed / duration;

                rt.anchoredPosition = startPos + new Vector2(0, pct * 180f);
                text.color = new Color(startColor.r, startColor.g, startColor.b, 1f - pct);
                rt.localScale = Vector3.one * Mathf.Lerp(0.85f, 1.25f, pct);
                yield return null;
            }
            PoolManager.Instance.DespawnToFactory(PoolKey, obj);
        }
    }
}
