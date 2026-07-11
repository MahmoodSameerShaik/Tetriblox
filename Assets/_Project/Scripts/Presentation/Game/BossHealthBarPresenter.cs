using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Infrastructure.DI;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Puzzle.Bosses;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Minimal procedural boss HP bar (no art assets, matching the rest of this project's UI
    /// style). Shown only while a level has an active boss; subscribes directly to
    /// BossHpChangedEvent/BossDefeatedEvent rather than polling BossManager each frame.
    /// </summary>
    public class BossHealthBarPresenter : MonoBehaviour
    {
        private IEventBus? _eventBus;
        private GameObject? _barRoot;
        private Image? _fillImage;
        private Text? _label;

        private void Start()
        {
            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            if (bootstrapper == null) return;

            _eventBus = bootstrapper.Container.Resolve<IEventBus>();
            BuildUi();

            _eventBus.Subscribe<BossHpChangedEvent>(OnBossHpChanged);
            _eventBus.Subscribe<BossDefeatedEvent>(OnBossDefeated);
        }

        private void BuildUi()
        {
            GameObject canvasObj = new GameObject("BossHealthBarCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            _barRoot = new GameObject("BossHealthBar", typeof(RectTransform), typeof(Image));
            _barRoot.transform.SetParent(canvasObj.transform, false);
            RectTransform rootRt = _barRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 1f);
            rootRt.anchorMax = new Vector2(0.5f, 1f);
            rootRt.pivot = new Vector2(0.5f, 1f);
            rootRt.anchoredPosition = new Vector2(0f, -40f);
            rootRt.sizeDelta = new Vector2(500f, 36f);
            _barRoot.GetComponent<Image>().color = new Color(0.1f, 0.1f, 0.12f, 0.85f);

            GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(_barRoot.transform, false);
            RectTransform fillRt = fillObj.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.sizeDelta = new Vector2(-6f, -6f);
            fillRt.anchoredPosition = Vector2.zero;
            _fillImage = fillObj.GetComponent<Image>();
            _fillImage.color = new Color(0.85f, 0.15f, 0.15f, 1f);
            _fillImage.type = Image.Type.Filled;
            _fillImage.fillMethod = Image.FillMethod.Horizontal;
            _fillImage.fillAmount = 1f;

            GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelObj.transform.SetParent(_barRoot.transform, false);
            RectTransform labelRt = labelObj.GetComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.sizeDelta = Vector2.zero;
            _label = labelObj.GetComponent<Text>();
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _label.fontSize = 20;
            _label.color = Color.white;
            _label.alignment = TextAnchor.MiddleCenter;

            _barRoot.SetActive(false);
        }

        private void OnBossHpChanged(BossHpChangedEvent evt)
        {
            if (_barRoot == null || _fillImage == null || _label == null) return;

            _barRoot.SetActive(true);
            _fillImage.fillAmount = evt.MaxHp > 0 ? (float)evt.CurrentHp / evt.MaxHp : 0f;
            _label.text = $"BOSS  {evt.CurrentHp} / {evt.MaxHp}";
        }

        private void OnBossDefeated(BossDefeatedEvent evt)
        {
            if (_barRoot != null) _barRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_eventBus == null) return;
            _eventBus.Unsubscribe<BossHpChangedEvent>(OnBossHpChanged);
            _eventBus.Unsubscribe<BossDefeatedEvent>(OnBossDefeated);
        }
    }
}
