using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;
using Tetriblox.Services;
using Tetriblox.Puzzle.Boosters;

namespace Tetriblox.Presentation.Game
{
    public class InventoryPresenter : MonoBehaviour
    {
        private static readonly string[] BoosterIds = { "Undo", "Hammer", "Bomb", "Shuffle", "Freeze", "Hint" };
        private readonly Dictionary<string, Text> _boosterCountLabels = new();
        private bool _isShowingEmptyState;

        public static void Create(Transform parent, IInventoryService inventoryService, Font titleFont, Font bodyFont)
        {
            // Reuse an already-built instance under this same parent instead of destroying and
            // rebuilding the whole panel every open.
            Transform? existing = parent.Find("InventoryOverlay");
            if (existing != null)
            {
                InventoryPresenter? existingPresenter = existing.GetComponent<InventoryPresenter>();
                if (existingPresenter != null)
                {
                    existing.gameObject.SetActive(true);
                    existingPresenter.RefreshOrRebuild(inventoryService, titleFont, bodyFont);
                    UIAnimation.PopIn(existing.GetComponent<RectTransform>(), 0.22f);
                    return;
                }
            }

            GameObject container = new GameObject("InventoryOverlay", typeof(RectTransform), typeof(Image));
            container.transform.SetParent(parent, false);

            RectTransform rt = container.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            Image backdrop = container.GetComponent<Image>();
            backdrop.color = new Color(0.04f, 0.05f, 0.09f, 0.95f);

            InventoryPresenter presenter = container.AddComponent<InventoryPresenter>();
            presenter.Init(inventoryService, titleFont, bodyFont);

            UIAnimation.PopIn(rt, 0.22f);
        }

        /// <summary>On reopen: just refresh booster count labels in place unless the empty/populated
        /// state changed (a structural difference the cached labels can't represent), in which case
        /// falls back to a full rebuild.</summary>
        private void RefreshOrRebuild(IInventoryService inventoryService, Font titleFont, Font bodyFont)
        {
            int totalBoostersOwned = 0;
            foreach (var bId in BoosterIds) totalBoostersOwned += inventoryService.GetBoosterCount(bId);
            bool shouldShowEmptyState = totalBoostersOwned == 0;

            if (shouldShowEmptyState != _isShowingEmptyState || _boosterCountLabels.Count == 0)
            {
                foreach (Transform child in transform)
                {
                    Destroy(child.gameObject);
                }
                _boosterCountLabels.Clear();
                Init(inventoryService, titleFont, bodyFont);
                return;
            }

            foreach (var bId in BoosterIds)
            {
                if (_boosterCountLabels.TryGetValue(bId, out Text label) && label != null)
                {
                    label.text = $"{bId}\n({inventoryService.GetBoosterCount(bId)} Owned)";
                }
            }
        }

        private void Init(IInventoryService inventoryService, Font titleFont, Font bodyFont)
        {
            // Close Button
            GameObject closeBtnObj = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            closeBtnObj.transform.SetParent(transform, false);
            RectTransform closeRt = closeBtnObj.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1, 1);
            closeRt.anchorMax = new Vector2(1, 1);
            closeRt.pivot = new Vector2(1, 1);
            closeRt.sizeDelta = new Vector2(80, 80);
            closeRt.anchoredPosition = new Vector2(-40, -40);

            Image closeImg = closeBtnObj.GetComponent<Image>();
            UIDesignSystem.StyleSecondaryCard(closeImg, false);
            closeImg.color = new Color(0.25f, 0.15f, 0.15f, 1f);

            GameObject closeTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            closeTxtObj.transform.SetParent(closeBtnObj.transform, false);
            Text closeTxt = closeTxtObj.GetComponent<Text>();
            closeTxt.text = "✕";
            closeTxt.font = titleFont;
            closeTxt.fontSize = 28;
            closeTxt.color = Color.white;
            closeTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform cTxtRt = closeTxtObj.GetComponent<RectTransform>();
            cTxtRt.anchorMin = Vector2.zero;
            cTxtRt.anchorMax = Vector2.one;
            cTxtRt.sizeDelta = Vector2.zero;

            closeBtnObj.GetComponent<Button>();
            TouchButtonJuice closeJuice = closeBtnObj.AddComponent<TouchButtonJuice>();
            closeJuice.OnPressed = () => { UIAnimation.RunNextFrame(this, () => gameObject.SetActive(false)); };

            // Panel Title
            GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(transform, false);
            Text titleTxt = titleObj.GetComponent<Text>();
            titleTxt.text = "INVENTORY";
            titleTxt.font = titleFont;
            titleTxt.fontSize = 54;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0, 420);
            titleRt.sizeDelta = new Vector2(800, 80);

            // Count owned boosters
            int totalBoostersOwned = 0;
            string[] boosters = BoosterIds;
            foreach (var bId in boosters)
            {
                totalBoostersOwned += inventoryService.GetBoosterCount(bId);
            }
            _isShowingEmptyState = totalBoostersOwned == 0;

            if (totalBoostersOwned == 0)
            {
                GameObject emptyState = new GameObject("EmptyState", typeof(RectTransform), typeof(Image));
                emptyState.transform.SetParent(transform, false);
                RectTransform esRt = emptyState.GetComponent<RectTransform>();
                esRt.anchoredPosition = new Vector2(0, 310);
                esRt.sizeDelta = new Vector2(860, 80);
                Image esImg = emptyState.GetComponent<Image>();
                UIDesignSystem.StyleSecondaryCard(esImg, true);
                esImg.color = new Color(0.12f, 0.14f, 0.22f, 0.6f);

                GameObject emptyTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                emptyTxtObj.transform.SetParent(emptyState.transform, false);
                Text emptyTxt = emptyTxtObj.GetComponent<Text>();
                emptyTxt.text = "No boosters owned.";
                emptyTxt.font = bodyFont;
                emptyTxt.fontSize = 22;
                emptyTxt.color = UIDesignSystem.TextSecondaryColor;
                emptyTxt.alignment = TextAnchor.MiddleCenter;

                RectTransform esTxtRt = emptyTxtObj.GetComponent<RectTransform>();
                esTxtRt.anchorMin = Vector2.zero;
                esTxtRt.anchorMax = Vector2.one;
                esTxtRt.sizeDelta = Vector2.zero;
            }

            // Container for item list
            GameObject listObj = new GameObject("ItemsList", typeof(RectTransform), typeof(GridLayoutGroup));
            listObj.transform.SetParent(transform, false);
            RectTransform listRt = listObj.GetComponent<RectTransform>();
            listRt.anchoredPosition = new Vector2(0, -60);
            listRt.sizeDelta = new Vector2(900, 500);

            GridLayoutGroup layout = listObj.GetComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(260, 210);
            layout.spacing = new Vector2(40, 30);
            layout.childAlignment = TextAnchor.MiddleCenter;

            // List items
            foreach (var bId in boosters)
            {
                int count = inventoryService.GetBoosterCount(bId);

                GameObject card = new GameObject($"Card_{bId}", typeof(RectTransform), typeof(Image));
                card.transform.SetParent(listObj.transform, false);
                Image cardImg = card.GetComponent<Image>();
                UIDesignSystem.StyleSecondaryCard(cardImg, true);
                cardImg.color = new Color(0.12f, 0.14f, 0.22f, 1f);

                // Label
                GameObject label = new GameObject("Text", typeof(RectTransform), typeof(Text));
                label.transform.SetParent(card.transform, false);
                Text labelTxt = label.GetComponent<Text>();
                labelTxt.text = $"{bId}\n({count} Owned)";
                labelTxt.font = bodyFont;
                labelTxt.fontSize = 24;
                labelTxt.color = Color.white;
                labelTxt.alignment = TextAnchor.MiddleCenter;
                RectTransform labelRt = label.GetComponent<RectTransform>();
                labelRt.anchorMin = Vector2.zero;
                labelRt.anchorMax = Vector2.one;
                labelRt.sizeDelta = new Vector2(-20, -20);

                _boosterCountLabels[bId] = labelTxt;
            }

            UIAnimation.PopIn(listRt, 0.4f);
        }
    }
}
