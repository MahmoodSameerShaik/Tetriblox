using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;
using Tetriblox.Puzzle.Missions;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.DI;

namespace Tetriblox.Presentation.Game
{
    public class ToastNotificationQueue : MonoBehaviour
    {
        private static ToastNotificationQueue? _instance;
        public static ToastNotificationQueue Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("ToastNotificationQueue");
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<ToastNotificationQueue>();
                }
                return _instance;
            }
        }

        private readonly Queue<ToastData> _queue = new();
        private bool _isShowing = false;
        private Canvas? _toastCanvas;
        private Font? _titleFont;
        private Font? _bodyFont;

        private struct ToastData
        {
            public string Title;
            public string Message;
            public Color HeaderColor;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            _titleFont = Resources.Load<Font>("Fonts/Outfit-Bold");
            if (_titleFont == null) _titleFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            _bodyFont = Resources.Load<Font>("Fonts/Outfit-Regular");
            if (_bodyFont == null) _bodyFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            CreateCanvas();
        }

        private void Start()
        {
            StartCoroutine(SubscribeToEventsDelayed());
        }

        private IEnumerator SubscribeToEventsDelayed()
        {
            // Wait for bootstrapper to be fully configured
            yield return new WaitForSecondsRealtime(0.2f);
            Bootstrapper bootstrapper = FindFirstObjectByType<Bootstrapper>();
            if (bootstrapper != null && bootstrapper.Container != null)
            {
                var eventBus = bootstrapper.Container.Resolve<IEventBus>();
                eventBus.Subscribe<AchievementUnlockedEvent>(OnAchievementUnlocked);
                eventBus.Subscribe<MissionCompletedEvent>(OnMissionCompleted);
            }
        }

        private void OnAchievementUnlocked(AchievementUnlockedEvent evt)
        {
            ShowToast("ACHIEVEMENT UNLOCKED!", $"{evt.Definition.Title} (+{evt.Definition.RewardCoins} Coins)", new Color(1.0f, 0.62f, 0.08f, 1.0f));
        }

        private void OnMissionCompleted(MissionCompletedEvent evt)
        {
            ShowToast("DAILY MISSION COMPLETE!", $"{evt.Definition.Description} (+{evt.Definition.RewardCoins} Coins)", new Color(0.13f, 0.77f, 0.37f, 1.0f));
        }

        private void CreateCanvas()
        {
            GameObject canvasObj = new GameObject("ToastCanvas");
            canvasObj.transform.SetParent(transform, false);
            _toastCanvas = canvasObj.AddComponent<Canvas>();
            _toastCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _toastCanvas.sortingOrder = 9999; // Draw above everything

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
        }

        public void ShowToast(string title, string message, Color? headerColor = null)
        {
            _queue.Enqueue(new ToastData
            {
                Title = title,
                Message = message,
                HeaderColor = headerColor ?? new Color(1.0f, 0.62f, 0.08f, 1.0f) // default orange
            });

            if (!_isShowing)
            {
                StartCoroutine(ProcessQueueRoutine());
            }
        }

        private IEnumerator ProcessQueueRoutine()
        {
            _isShowing = true;

            while (_queue.Count > 0)
            {
                ToastData data = _queue.Dequeue();
                yield return StartCoroutine(ShowToastRoutine(data));
            }

            _isShowing = false;
        }

        private const string PoolKey = "ToastCard";

        private GameObject CreateToastCard()
        {
            GameObject toastObj = new GameObject("ToastNotificationCard", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));

            RectTransform rt = toastObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(900, 160);

            Image img = toastObj.GetComponent<Image>();
            UIDesignSystem.StylePrimaryCard(img, true);

            // Color highlight stripe on the left
            GameObject stripe = new GameObject("Stripe", typeof(RectTransform), typeof(Image));
            stripe.transform.SetParent(toastObj.transform, false);
            RectTransform stripeRt = stripe.GetComponent<RectTransform>();
            stripeRt.anchorMin = new Vector2(0, 0);
            stripeRt.anchorMax = new Vector2(0, 1);
            stripeRt.pivot = new Vector2(0, 0.5f);
            stripeRt.sizeDelta = new Vector2(16, 0);
            stripeRt.anchoredPosition = Vector2.zero;

            // Title label
            GameObject titleObj = new GameObject("TitleText", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(toastObj.transform, false);
            Text titleTxt = titleObj.GetComponent<Text>();
            titleTxt.font = _titleFont!;
            titleTxt.fontSize = 32;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAnchor.MiddleLeft;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0, 0.5f);
            titleRt.anchorMax = new Vector2(1, 1);
            titleRt.sizeDelta = new Vector2(-60, -20);
            titleRt.anchoredPosition = new Vector2(40, -10);

            // Message label
            GameObject msgObj = new GameObject("MessageText", typeof(RectTransform), typeof(Text));
            msgObj.transform.SetParent(toastObj.transform, false);
            Text msgTxt = msgObj.GetComponent<Text>();
            msgTxt.font = _bodyFont!;
            msgTxt.fontSize = 24;
            msgTxt.color = new Color(0.7f, 0.73f, 0.82f, 1f);
            msgTxt.alignment = TextAnchor.MiddleLeft;
            RectTransform msgRt = msgObj.GetComponent<RectTransform>();
            msgRt.anchorMin = new Vector2(0, 0);
            msgRt.anchorMax = new Vector2(1, 0.5f);
            msgRt.sizeDelta = new Vector2(-60, -20);
            msgRt.anchoredPosition = new Vector2(40, 10);

            return toastObj;
        }

        private IEnumerator ShowToastRoutine(ToastData data)
        {
            if (_toastCanvas == null) yield break;

            // Rent a pooled card instead of building one from scratch every toast.
            GameObject toastObj = PoolManager.Instance.SpawnFromFactory(PoolKey, CreateToastCard, _toastCanvas.transform);

            RectTransform rt = toastObj.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0, 180); // Start off-screen above

            toastObj.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.14f, 0.95f); // Glass dark color
            toastObj.transform.Find("Stripe").GetComponent<Image>().color = data.HeaderColor;
            toastObj.transform.Find("TitleText").GetComponent<Text>().text = data.Title;
            toastObj.transform.Find("MessageText").GetComponent<Text>().text = data.Message;

            CanvasGroup group = toastObj.GetComponent<CanvasGroup>();
            group.alpha = 1f; // reset in case this instance faded out on its previous use

            // Slide in animation (0 to -100 offset)
            float elapsed = 0f;
            float duration = 0.4f;
            Vector2 startPos = new Vector2(0, 180);
            Vector2 endPos = new Vector2(0, -60);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                t = Mathf.Sin(t * Mathf.PI * 0.5f); // Ease Out
                rt.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
                yield return null;
            }
            rt.anchoredPosition = endPos;

            // Wait on-screen
            yield return new WaitForSecondsRealtime(2.5f);

            // Slide out & fade animation
            elapsed = 0f;
            duration = 0.3f;
            Vector2 exitPos = new Vector2(0, 200);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                t = t * t; // Ease In
                rt.anchoredPosition = Vector2.Lerp(endPos, exitPos, t);
                group.alpha = 1f - t;
                yield return null;
            }

            PoolManager.Instance.DespawnToFactory(PoolKey, toastObj);
        }
    }
}
