using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;
using Tetriblox.Puzzle.Economy;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Animates chest shake, lid burst particles, items flyout, and claim sequence.
    /// </summary>
    public class ChestOpeningSequence : MonoBehaviour
    {
        public static void Create(Transform parent, ChestOpeningResult result, Font titleFont, Font bodyFont, Action onClose)
        {
            GameObject container = new GameObject("ChestOpeningOverlay", typeof(RectTransform), typeof(Image));
            container.transform.SetParent(parent, false);

            RectTransform containerRt = container.GetComponent<RectTransform>();
            containerRt.anchorMin = Vector2.zero;
            containerRt.anchorMax = Vector2.one;
            containerRt.sizeDelta = Vector2.zero;

            Image backdrop = container.GetComponent<Image>();
            backdrop.color = new Color(0.02f, 0.03f, 0.06f, 0.9f); // Dark overlay

            ChestOpeningSequence seq = container.AddComponent<ChestOpeningSequence>();
            seq.StartSequence(result, titleFont, bodyFont, onClose);
        }

        private void StartSequence(ChestOpeningResult result, Font titleFont, Font bodyFont, Action onClose)
        {
            StartCoroutine(RunSequenceRoutine(result, titleFont, bodyFont, onClose));
        }

        private IEnumerator RunSequenceRoutine(ChestOpeningResult result, Font titleFont, Font bodyFont, Action onClose)
        {
            // 1. Create Chest Graphic (Procedural shape representing the chest)
            GameObject chestObj = new GameObject("ChestIcon", typeof(RectTransform), typeof(Image));
            chestObj.transform.SetParent(transform, false);
            RectTransform chestRt = chestObj.GetComponent<RectTransform>();
            chestRt.sizeDelta = new Vector2(260, 240);
            chestRt.anchoredPosition = new Vector2(0, 100);

            Image chestImg = chestObj.GetComponent<Image>();
            UIDesignSystem.StylePrimaryCard(chestImg, true);
            chestImg.color = result.ChestType switch
            {
                "Legendary" => new Color(0.6f, 0.1f, 0.7f), // Purple Gold
                "Gold" => new Color(0.9f, 0.65f, 0.08f), // Gold
                "Silver" => new Color(0.6f, 0.65f, 0.7f), // Silver
                _ => new Color(0.5f, 0.35f, 0.25f) // Bronze Brown
            };

            // Title Header "OPENING CHEST"
            GameObject headerObj = new GameObject("HeaderLabel", typeof(RectTransform), typeof(Text));
            headerObj.transform.SetParent(transform, false);
            Text headerTxt = headerObj.GetComponent<Text>();
            headerTxt.text = $"{result.ChestType.ToUpper()} CHEST";
            headerTxt.font = titleFont;
            headerTxt.fontSize = 44;
            headerTxt.color = Color.white;
            headerTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform headerRt = headerObj.GetComponent<RectTransform>();
            headerRt.sizeDelta = new Vector2(800, 80);
            headerRt.anchoredPosition = new Vector2(0, 320);

            // 2. Shake Animation Loop
            float elapsed = 0f;
            float duration = 1.2f;
            Vector2 initialPos = chestRt.anchoredPosition;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float shakeStrength = Mathf.Lerp(5f, 25f, elapsed / duration);
                float xOffset = UnityEngine.Random.Range(-shakeStrength, shakeStrength);
                float rotZ = UnityEngine.Random.Range(-shakeStrength * 0.5f, shakeStrength * 0.5f);
                chestRt.anchoredPosition = initialPos + new Vector2(xOffset, 0);
                chestRt.localRotation = Quaternion.Euler(0, 0, rotZ);
                yield return new WaitForSecondsRealtime(0.04f);
            }

            chestRt.anchoredPosition = initialPos;
            chestRt.localRotation = Quaternion.identity;

            // 3. Popping Burst (Lid opens scale pop)
            elapsed = 0f;
            duration = 0.2f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float scale = Mathf.Lerp(1.0f, 1.4f, elapsed / duration);
                chestRt.localScale = new Vector3(scale, scale, 1);
                yield return null;
            }

            // Create radial particles burst
            List<GameObject> particles = new List<GameObject>();
            for (int i = 0; i < 20; i++)
            {
                GameObject p = new GameObject("BurstParticle", typeof(RectTransform), typeof(Image));
                p.transform.SetParent(transform, false);
                p.GetComponent<Image>().sprite = UIDesignSystem.GetCircleSprite(16);
                p.GetComponent<Image>().color = new Color(1, 0.9f, 0.5f, 0.8f);
                RectTransform pRt = p.GetComponent<RectTransform>();
                pRt.sizeDelta = new Vector2(16, 16);
                pRt.anchoredPosition = initialPos;
                particles.Add(p);

                float angle = i * (Mathf.PI * 2f / 20f);
                float speed = UnityEngine.Random.Range(200f, 500f);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                p.AddComponent<RigidParticle>().Init(dir);
            }

            // Shrink chest out
            elapsed = 0f;
            duration = 0.15f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float scale = Mathf.Lerp(1.4f, 0f, elapsed / duration);
                chestRt.localScale = new Vector3(scale, scale, 1);
                yield return null;
            }
            Destroy(chestObj);

            // 4. Reveal Reward items
            GameObject cardsPanel = new GameObject("CardsPanel", typeof(RectTransform));
            cardsPanel.transform.SetParent(transform, false);
            RectTransform cardsRt = cardsPanel.GetComponent<RectTransform>();
            cardsRt.anchoredPosition = new Vector2(0, 40);
            cardsRt.sizeDelta = new Vector2(900, 300);

            // Construct list of item representations
            List<string> items = new List<string>();
            if (result.CoinsGranted > 0) items.Add($"Coins: {result.CoinsGranted}");
            if (result.GemsGranted > 0) items.Add($"Diamonds: {result.GemsGranted}");
            foreach (var bId in result.BoostersGranted) items.Add($"{bId} Booster");

            float cardWidth = 200f;
            float totalWidth = items.Count * cardWidth + (items.Count - 1) * 30f;
            float startX = -totalWidth * 0.5f + cardWidth * 0.5f;

            for (int i = 0; i < items.Count; i++)
            {
                GameObject card = new GameObject($"RewardCard_{i}", typeof(RectTransform), typeof(Image));
                card.transform.SetParent(cardsPanel.transform, false);
                RectTransform cardRt = card.GetComponent<RectTransform>();
                cardRt.sizeDelta = new Vector2(cardWidth, 260);
                cardRt.anchoredPosition = new Vector2(startX + i * (cardWidth + 30f), 0);
                cardRt.localScale = Vector3.zero;

                Image cImg = card.GetComponent<Image>();
                UIDesignSystem.StyleSecondaryCard(cImg, true);
                cImg.color = new Color(0.12f, 0.14f, 0.22f, 1f);

                // Text
                GameObject label = new GameObject("Text", typeof(RectTransform), typeof(Text));
                label.transform.SetParent(card.transform, false);
                Text labelTxt = label.GetComponent<Text>();
                labelTxt.text = items[i];
                labelTxt.font = bodyFont;
                labelTxt.fontSize = 24;
                labelTxt.color = Color.white;
                labelTxt.alignment = TextAnchor.MiddleCenter;
                RectTransform labelRt = label.GetComponent<RectTransform>();
                labelRt.anchorMin = Vector2.zero;
                labelRt.anchorMax = Vector2.one;
                labelRt.sizeDelta = new Vector2(-20, -20);

                // Pop in card sequentially
                UIAnimation.PopIn(cardRt, 0.3f);
                yield return new WaitForSecondsRealtime(0.2f);
            }

            // 5. Spawn Claim/Continue Button
            GameObject claimBtn = new GameObject("ClaimBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            claimBtn.transform.SetParent(transform, false);
            RectTransform btnRt = claimBtn.GetComponent<RectTransform>();
            btnRt.sizeDelta = new Vector2(360, 100);
            btnRt.anchoredPosition = new Vector2(0, -180);

            Image btnImg = claimBtn.GetComponent<Image>();
            UIDesignSystem.StyleButton(btnImg, new Color(0.13f, 0.77f, 0.37f, 1f));

            GameObject btnTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            btnTxtObj.transform.SetParent(claimBtn.transform, false);
            Text btnTxt = btnTxtObj.GetComponent<Text>();
            btnTxt.text = "CONTINUE";
            btnTxt.font = titleFont;
            btnTxt.fontSize = 32;
            btnTxt.color = Color.white;
            btnTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform btnTxtRt = btnTxtObj.GetComponent<RectTransform>();
            btnTxtRt.anchorMin = Vector2.zero;
            btnTxtRt.anchorMax = Vector2.one;
            btnTxtRt.sizeDelta = Vector2.zero;

            claimBtn.GetComponent<Button>();
            TouchButtonJuice juice = claimBtn.AddComponent<TouchButtonJuice>();
            juice.OnPressed = () =>
            {
                // Clean up particles
                foreach (var p in particles) if (p != null) Destroy(p);
                Destroy(gameObject);
                onClose?.Invoke();
            };

            UIAnimation.PopIn(btnRt, 0.3f);
        }
    }

    /// <summary>
    /// Helper to animate particles procedurally without Unity Physics dependencies.
    /// </summary>
    internal class RigidParticle : MonoBehaviour
    {
        private Vector2 _velocity;
        private Vector2 _gravity = new Vector2(0, -800f);
        private RectTransform? _rt;

        public void Init(Vector2 initialVelocity)
        {
            _velocity = initialVelocity;
            _rt = GetComponent<RectTransform>();
        }

        private void Update()
        {
            if (_rt == null) return;
            _velocity += _gravity * Time.unscaledDeltaTime;
            _rt.anchoredPosition += _velocity * Time.unscaledDeltaTime;
        }
    }
}
