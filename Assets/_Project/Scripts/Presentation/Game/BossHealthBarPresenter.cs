using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Infrastructure.DI;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Presentation.Animations;
using Tetriblox.Puzzle.Bosses;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Procedural boss HP bar (no art assets, matching the rest of this project's UI style).
    /// Shown only while a level has an active boss; subscribes directly to
    /// BossHpChangedEvent/BossDefeatedEvent rather than polling BossManager each frame.
    /// Sprint 12 Phase 2 adds a per-BossType icon, idle/hit/defeat animation, and a short
    /// dialogue popup on spawn/defeat - all procedural, no new art.
    /// </summary>
    public class BossHealthBarPresenter : MonoBehaviour
    {
        private IEventBus? _eventBus;
        private GameObject? _barRoot;
        private Image? _fillImage;
        private Image? _iconImage;
        private Text? _label;
        private CanvasGroup? _canvasGroup;
        private Font _font = null!;

        private int _lastHp = -1;
        private bool _isAlive;
        private Coroutine? _idleBobRoutine;

        private static readonly System.Collections.Generic.Dictionary<string, string> BossFlavorSpawn = new()
        {
            { "ForestGuardian", "The Forest Guardian rises to stop you!" },
            { "IceTitan", "The Ice Titan awakens!" },
            { "Volcano", "The Volcano stirs with fury!" },
            { "Machine", "The Machine powers up!" },
        };

        private void Start()
        {
            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            if (bootstrapper == null) return;

            _eventBus = bootstrapper.Container.Resolve<IEventBus>();
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
            _canvasGroup = _barRoot.AddComponent<CanvasGroup>();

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
            _label.font = _font;
            _label.fontSize = 20;
            _label.color = Color.white;
            _label.alignment = TextAnchor.MiddleCenter;

            // Boss icon, floating just above the bar.
            GameObject iconObj = new GameObject("BossIcon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(_barRoot.transform, false);
            RectTransform iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 1f);
            iconRt.anchorMax = new Vector2(0.5f, 1f);
            iconRt.pivot = new Vector2(0.5f, 0f);
            iconRt.anchoredPosition = new Vector2(0f, 10f);
            iconRt.sizeDelta = new Vector2(56f, 56f);
            _iconImage = iconObj.GetComponent<Image>();
            _iconImage.color = Color.white;

            _barRoot.SetActive(false);
        }

        private void OnBossHpChanged(BossHpChangedEvent evt)
        {
            if (_barRoot == null || _fillImage == null || _label == null) return;

            bool justSpawned = !_isAlive;
            bool tookDamage = _isAlive && _lastHp >= 0 && evt.CurrentHp < _lastHp;

            float hpPercent = evt.MaxHp > 0 ? (float)evt.CurrentHp / evt.MaxHp : 0f;
            _barRoot.SetActive(true);
            _fillImage.fillAmount = hpPercent;
            _label.text = $"BOSS  {evt.CurrentHp} / {evt.MaxHp}";

            // Cheap "expression" proxy in place of real facial animation: the icon reddens and
            // brightens as HP drops, standing in for an increasingly angry/desperate boss.
            if (_iconImage != null)
            {
                float anger = 1f - hpPercent;
                _iconImage.color = Color.Lerp(Color.white, new Color(1.4f, 0.55f, 0.45f, 1f), anger * 0.7f);
            }

            if (justSpawned)
            {
                _isAlive = true;
                if (_canvasGroup != null) _canvasGroup.alpha = 1f;
                _barRoot.transform.localScale = Vector3.one;
                if (_iconImage != null) _iconImage.sprite = GetBossIcon(evt.BossType);

                if (BossFlavorSpawn.TryGetValue(evt.BossType, out string spawnLine))
                {
                    ShowDialoguePopup(spawnLine, new Color(1f, 0.85f, 0.3f, 1f));
                }

                if (_idleBobRoutine != null) StopCoroutine(_idleBobRoutine);
                _idleBobRoutine = StartCoroutine(IdleBob());
            }
            else if (tookDamage)
            {
                StartCoroutine(UIAnimation.ShakeRect(_barRoot.transform, 0.25f, 6f));
                StartCoroutine(HitFlash());
            }

            _lastHp = evt.CurrentHp;
        }

        private void OnBossDefeated(BossDefeatedEvent evt)
        {
            if (_barRoot == null) return;
            _isAlive = false;
            _lastHp = -1;
            if (_idleBobRoutine != null) { StopCoroutine(_idleBobRoutine); _idleBobRoutine = null; }

            ShowDialoguePopup("Boss defeated!", new Color(0.4f, 1f, 0.5f, 1f));
            StartCoroutine(DefeatSequence());
        }

        private IEnumerator DefeatSequence()
        {
            if (_barRoot == null || _canvasGroup == null) yield break;

            yield return UIAnimation.TweenScale(_barRoot.transform, Vector3.one, Vector3.one * 1.15f, 0.15f, EasingType.EaseOutBack);
            yield return StartCoroutine(UIAnimation.TweenAlpha(_canvasGroup, 1f, 0f, 0.5f, EasingType.EaseInOutQuad));

            if (_barRoot != null) _barRoot.SetActive(false);
        }

        private IEnumerator HitFlash()
        {
            if (_fillImage == null) yield break;
            Color original = _fillImage.color;
            _fillImage.color = Color.white;
            yield return new WaitForSeconds(0.08f);
            if (_fillImage != null) _fillImage.color = original;
        }

        private IEnumerator IdleBob()
        {
            if (_iconImage == null) yield break;
            RectTransform iconRt = _iconImage.rectTransform;
            Vector2 basePos = iconRt.anchoredPosition;

            while (_isAlive && iconRt != null)
            {
                float y = basePos.y + Mathf.Sin(Time.time * 2.5f) * 4f;
                iconRt.anchoredPosition = new Vector2(basePos.x, y);
                yield return null;
            }

            if (iconRt != null) iconRt.anchoredPosition = basePos;
        }

        private void ShowDialoguePopup(string text, Color color)
        {
            if (_barRoot == null || _font == null) return;

            GameObject bubbleObj = new GameObject("BossDialogue", typeof(RectTransform), typeof(Image));
            bubbleObj.transform.SetParent(_barRoot.transform.parent, false);
            RectTransform bubbleRt = bubbleObj.GetComponent<RectTransform>();
            bubbleRt.anchorMin = new Vector2(0.5f, 1f);
            bubbleRt.anchorMax = new Vector2(0.5f, 1f);
            bubbleRt.pivot = new Vector2(0.5f, 1f);
            bubbleRt.anchoredPosition = new Vector2(0f, -90f);
            bubbleRt.sizeDelta = new Vector2(560f, 56f);
            Image bubbleImg = bubbleObj.GetComponent<Image>();
            bubbleImg.color = new Color(0.08f, 0.09f, 0.14f, 0.92f);

            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtObj.transform.SetParent(bubbleObj.transform, false);
            Text txt = txtObj.GetComponent<Text>();
            txt.text = text;
            txt.font = _font;
            txt.fontSize = 22;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.sizeDelta = Vector2.zero;

            CanvasGroup cg = bubbleObj.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            StartCoroutine(DialoguePopupRoutine(bubbleObj, cg));
        }

        private IEnumerator DialoguePopupRoutine(GameObject bubbleObj, CanvasGroup cg)
        {
            yield return StartCoroutine(UIAnimation.TweenAlpha(cg, 0f, 1f, 0.25f, EasingType.EaseOutCubic));
            yield return new WaitForSeconds(1.6f);
            yield return StartCoroutine(UIAnimation.TweenAlpha(cg, 1f, 0f, 0.4f, EasingType.EaseInOutQuad));
            if (bubbleObj != null) Destroy(bubbleObj);
        }

        /// <summary>Simple procedural silhouette per BossType, matching GetSettingsIcon's pixel-loop technique.</summary>
        private Sprite GetBossIcon(string bossType)
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size);
            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                    tex.SetPixel(x, y, new Color(0, 0, 0, 0));

            Color color = bossType switch
            {
                "ForestGuardian" => new Color(0.25f, 0.75f, 0.35f, 1f),
                "IceTitan" => new Color(0.4f, 0.85f, 1f, 1f),
                "Volcano" => new Color(0.95f, 0.35f, 0.15f, 1f),
                "Machine" => new Color(0.6f, 0.6f, 0.68f, 1f),
                _ => Color.white
            };

            if (bossType == "ForestGuardian")
            {
                // Leaf: a rotated diamond with a soft point at top.
                for (int x = 0; x < size; x++)
                    for (int y = 0; y < size; y++)
                    {
                        float dx = Mathf.Abs(x - 32) / 20f;
                        float dy = Mathf.Abs(y - 32) / 26f;
                        if (dx + dy <= 1f) tex.SetPixel(x, y, color);
                    }
            }
            else if (bossType == "IceTitan")
            {
                // Crystal: diamond silhouette.
                for (int x = 0; x < size; x++)
                    for (int y = 0; y < size; y++)
                    {
                        float dx = Mathf.Abs(x - 32) / 22f;
                        float dy = Mathf.Abs(y - 32) / 22f;
                        if (dx + dy <= 1f) tex.SetPixel(x, y, color);
                    }
            }
            else if (bossType == "Volcano")
            {
                // Mountain/triangle with a glowing tip.
                for (int y = 8; y < 50; y++)
                {
                    int halfWidth = Mathf.RoundToInt(Mathf.Lerp(2, 26, (float)(y - 8) / 42f));
                    for (int x = 32 - halfWidth; x <= 32 + halfWidth; x++)
                    {
                        if (x >= 0 && x < size) tex.SetPixel(x, size - 1 - y, color);
                    }
                }
            }
            else if (bossType == "Machine")
            {
                // Gear: ring with teeth.
                for (int x = 0; x < size; x++)
                {
                    for (int y = 0; y < size; y++)
                    {
                        float dist = Vector2.Distance(new Vector2(x, y), new Vector2(32, 32));
                        bool inRing = dist >= 14f && dist <= 22f;
                        float angle = Mathf.Atan2(y - 32, x - 32) * Mathf.Rad2Deg;
                        bool onTooth = dist >= 22f && dist <= 27f && Mathf.Abs(Mathf.Repeat(angle, 45f) - 22.5f) < 10f;
                        if (inRing || onTooth) tex.SetPixel(x, y, color);
                    }
                }
            }
            else
            {
                for (int x = 0; x < size; x++)
                    for (int y = 0; y < size; y++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(32, 32));
                        if (d <= 24f) tex.SetPixel(x, y, color);
                    }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private void OnDestroy()
        {
            if (_eventBus == null) return;
            _eventBus.Unsubscribe<BossHpChangedEvent>(OnBossHpChanged);
            _eventBus.Unsubscribe<BossDefeatedEvent>(OnBossDefeated);
        }
    }
}
