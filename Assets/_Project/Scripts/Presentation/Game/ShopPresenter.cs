using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;
using Tetriblox.Puzzle.Economy;
using Tetriblox.Services.Save;

namespace Tetriblox.Presentation.Game
{
    public class ShopPresenter : MonoBehaviour
    {
        public static void Create(Transform parent, BoosterShopManager manager, ISaveService saveService, Font titleFont, Font bodyFont)
        {
            // Reuse an already-built instance under this same parent instead of destroying and
            // rebuilding the whole card hierarchy every open - the scene's own Transform hierarchy
            // is the cache (naturally resets to nothing when the parent scene reloads).
            Transform? existing = parent.Find("ShopOverlay");
            if (existing != null)
            {
                ShopPresenter? existingPresenter = existing.GetComponent<ShopPresenter>();
                if (existingPresenter != null)
                {
                    existing.gameObject.SetActive(true);
                    existingPresenter.UpdateCurrencyDisplays();
                    UIAnimation.PopIn(existing.GetComponent<RectTransform>(), 0.22f);
                    return;
                }
            }

            GameObject container = new GameObject("ShopOverlay", typeof(RectTransform), typeof(Image));
            container.transform.SetParent(parent, false);

            RectTransform rt = container.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            Image backdrop = container.GetComponent<Image>();
            backdrop.color = new Color(0.04f, 0.05f, 0.09f, 0.96f); // Glassmorphism backdrop

            ShopPresenter presenter = container.AddComponent<ShopPresenter>();
            presenter.Init(manager, saveService, titleFont, bodyFont);

            UIAnimation.PopIn(rt, 0.22f);
        }

        private BoosterShopManager? _manager;
        private ISaveService? _saveService;
        private Font _titleFont = null!;
        private Font _bodyFont = null!;

        private Text? _coinsText;
        private Text? _gemsText;
        private Transform? _contentContainer;

        private void Init(BoosterShopManager manager, ISaveService saveService, Font titleFont, Font bodyFont)
        {
            _manager = manager;
            _saveService = saveService;
            _titleFont = titleFont;
            _bodyFont = bodyFont;

            CreateHeader();
            CreateScrollView();
            PopulateCategories();
        }

        private void CreateHeader()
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
            closeTxt.font = _titleFont;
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

            // Shop title
            GameObject shopTitle = new GameObject("ShopTitle", typeof(RectTransform), typeof(Text));
            shopTitle.transform.SetParent(transform, false);
            Text titleTxt = shopTitle.GetComponent<Text>();
            titleTxt.text = "SHOP";
            titleTxt.font = _titleFont;
            titleTxt.fontSize = 54;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAnchor.MiddleLeft;
            RectTransform titleRt = shopTitle.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0, 1);
            titleRt.anchorMax = new Vector2(0, 1);
            titleRt.pivot = new Vector2(0, 1);
            titleRt.anchoredPosition = new Vector2(60, -40);
            titleRt.sizeDelta = new Vector2(300, 80);

            // Currency Panel (Top right)
            GameObject curPanel = new GameObject("CurrenciesBar", typeof(RectTransform));
            curPanel.transform.SetParent(transform, false);
            RectTransform curRt = curPanel.GetComponent<RectTransform>();
            curRt.anchorMin = new Vector2(1, 1);
            curRt.anchorMax = new Vector2(1, 1);
            curRt.pivot = new Vector2(1, 0.5f);
            curRt.anchoredPosition = new Vector2(-150, -80);
            curRt.sizeDelta = new Vector2(400, 60);

            // Coins Display
            GameObject coinsObj = new GameObject("CoinsDisplay", typeof(RectTransform), typeof(Image));
            coinsObj.transform.SetParent(curPanel.transform, false);
            RectTransform coinsRt = coinsObj.GetComponent<RectTransform>();
            coinsRt.anchoredPosition = new Vector2(-110, 0);
            coinsRt.sizeDelta = new Vector2(180, 50);
            UIDesignSystem.StyleSecondaryCard(coinsObj.GetComponent<Image>(), false);
            coinsObj.GetComponent<Image>().color = new Color(0.1f, 0.12f, 0.18f, 0.9f);

            GameObject coinsLbl = new GameObject("Label", typeof(RectTransform), typeof(Text));
            coinsLbl.transform.SetParent(coinsObj.transform, false);
            _coinsText = coinsLbl.GetComponent<Text>();
            _coinsText.font = _titleFont;
            _coinsText.fontSize = 22;
            _coinsText.color = new Color(1f, 0.77f, 0.2f);
            _coinsText.alignment = TextAnchor.MiddleCenter;
            RectTransform coinsLblRt = coinsLbl.GetComponent<RectTransform>();
            coinsLblRt.anchorMin = Vector2.zero;
            coinsLblRt.anchorMax = Vector2.one;
            coinsLblRt.sizeDelta = Vector2.zero;

            // Gems Display
            GameObject gemsObj = new GameObject("GemsDisplay", typeof(RectTransform), typeof(Image));
            gemsObj.transform.SetParent(curPanel.transform, false);
            RectTransform gemsRt = gemsObj.GetComponent<RectTransform>();
            gemsRt.anchoredPosition = new Vector2(90, 0);
            gemsRt.sizeDelta = new Vector2(180, 50);
            UIDesignSystem.StyleSecondaryCard(gemsObj.GetComponent<Image>(), false);
            gemsObj.GetComponent<Image>().color = new Color(0.1f, 0.12f, 0.18f, 0.9f);

            GameObject gemsLbl = new GameObject("Label", typeof(RectTransform), typeof(Text));
            gemsLbl.transform.SetParent(gemsObj.transform, false);
            _gemsText = gemsLbl.GetComponent<Text>();
            _gemsText.font = _titleFont;
            _gemsText.fontSize = 22;
            _gemsText.color = new Color(0.1f, 0.8f, 1f);
            _gemsText.alignment = TextAnchor.MiddleCenter;
            RectTransform gemsLblRt = gemsLbl.GetComponent<RectTransform>();
            gemsLblRt.anchorMin = Vector2.zero;
            gemsLblRt.anchorMax = Vector2.one;
            gemsLblRt.sizeDelta = Vector2.zero;

            UpdateCurrencyDisplays();
        }

        private void UpdateCurrencyDisplays()
        {
            if (_saveService == null) return;
            var data = _saveService.CurrentSaveData;

            if (_coinsText != null) _coinsText.text = $"🪙 {data.Inventory.Coins}";
            if (_gemsText != null) _gemsText.text = $"💎 {data.Inventory.Gems}";
        }

        private void CreateScrollView()
        {
            GameObject scrollObj = new GameObject("ShopScrollView", typeof(RectTransform), typeof(ScrollRect));
            scrollObj.transform.SetParent(transform, false);
            RectTransform scrollRt = scrollObj.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0, 0);
            scrollRt.anchorMax = new Vector2(1, 1);
            scrollRt.pivot = new Vector2(0.5f, 0.5f);
            scrollRt.sizeDelta = new Vector2(-120, -320);
            scrollRt.anchoredPosition = new Vector2(0, -80);

            ScrollRect scroll = scrollObj.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;

            // Viewport
            GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Mask), typeof(Image));
            viewport.transform.SetParent(scrollObj.transform, false);
            RectTransform viewRt = viewport.GetComponent<RectTransform>();
            viewRt.anchorMin = Vector2.zero;
            viewRt.anchorMax = Vector2.one;
            viewRt.sizeDelta = Vector2.zero;
            viewport.GetComponent<Image>().color = new Color(0, 0, 0, 0.01f); // transparent mask

            // Content
            GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0, 1);
            contentRt.anchorMax = new Vector2(1, 1);
            contentRt.pivot = new Vector2(0.5f, 1);
            contentRt.sizeDelta = new Vector2(0, 0);
            contentRt.anchoredPosition = Vector2.zero;

            VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 40f;
            layout.padding = new RectOffset(20, 20, 20, 20);
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewRt;
            scroll.content = contentRt;

            _contentContainer = content.transform;
        }

        private void PopulateCategories()
        {
            if (_contentContainer == null || _manager == null) return;

            // Category 1: Boosters
            CreateBoosterCategory();

            // Category 2: Coins Bundles (Diamonds -> Coins)
            CreateCoinCategory();

            // Category 3: Diamonds Bundles (USD -> Diamonds)
            CreateDiamondsCategory();
        }

        private void CreateBoosterCategory()
        {
            if (_contentContainer == null || _manager == null) return;

            var title = CreateSectionHeader("BOOSTERS");
            title.transform.SetParent(_contentContainer, false);

            GameObject grid = CreateGridContainer(3);
            grid.transform.SetParent(_contentContainer, false);

            foreach (var price in _manager.GetBoosterPrices())
            {
                CreateShopCard(grid.transform, price.BoosterId, $"{price.BoosterId} Booster", $"🪙 {_manager.GetDisplayCoinCost(price.BoosterId)}", () =>
                {
                    if (_manager.BuyBooster(price.BoosterId))
                    {
                        UpdateCurrencyDisplays();
                        ToastNotificationQueue.Instance.ShowToast("PURCHASE SUCCESSFUL", $"Purchased 1 {price.BoosterId} Booster!", new Color(0.13f, 0.77f, 0.37f, 1f));
                    }
                    else
                    {
                        ToastNotificationQueue.Instance.ShowToast("PURCHASE FAILED", "Insufficient Coins!", new Color(0.8f, 0.2f, 0.2f, 1f));
                    }
                });
            }
        }

        private void CreateCoinCategory()
        {
            if (_contentContainer == null || _manager == null) return;

            var title = CreateSectionHeader("COIN PACKS");
            title.transform.SetParent(_contentContainer, false);

            GameObject grid = CreateGridContainer(3);
            grid.transform.SetParent(_contentContainer, false);

            foreach (var pack in _manager.GetCoinBundles())
            {
                CreateShopCard(grid.transform, pack.BundleId, pack.DisplayName, $"💎 {pack.GemCost}", () =>
                {
                    if (_manager.BuyCoinsPack(pack.BundleId))
                    {
                        UpdateCurrencyDisplays();
                        ToastNotificationQueue.Instance.ShowToast("PURCHASE SUCCESSFUL", $"+{pack.CoinsAmount} Coins claimed!", new Color(0.13f, 0.77f, 0.37f, 1f));
                    }
                    else
                    {
                        ToastNotificationQueue.Instance.ShowToast("PURCHASE FAILED", "Insufficient Diamonds!", new Color(0.8f, 0.2f, 0.2f, 1f));
                    }
                });
            }
        }

        private void CreateDiamondsCategory()
        {
            if (_contentContainer == null || _manager == null) return;

            var title = CreateSectionHeader("DIAMOND PACKS");
            title.transform.SetParent(_contentContainer, false);

            GameObject grid = CreateGridContainer(3);
            grid.transform.SetParent(_contentContainer, false);

            foreach (var pack in _manager.GetGemBundles())
            {
                CreateShopCard(grid.transform, pack.BundleId, pack.DisplayName, $"${pack.PriceUSD:0.00}", () =>
                {
                    if (_manager.BuyGemsPack(pack.BundleId))
                    {
                        UpdateCurrencyDisplays();
                        ToastNotificationQueue.Instance.ShowToast("PURCHASE SUCCESSFUL", $"+{pack.GemsAmount} Diamonds claimed!", new Color(0.13f, 0.77f, 0.37f, 1f));
                    }
                });
            }
        }

        private GameObject CreateSectionHeader(string name)
        {
            GameObject header = new GameObject($"Header_{name}", typeof(RectTransform), typeof(Text));
            Text t = header.GetComponent<Text>();
            t.text = name;
            t.font = _titleFont;
            t.fontSize = 28;
            t.color = UIDesignSystem.TextAccentCyanColor;
            t.alignment = TextAnchor.MiddleLeft;

            RectTransform rt = header.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(800, 50);
            return header;
        }

        private GameObject CreateGridContainer(int cellCount)
        {
            GameObject grid = new GameObject("Grid", typeof(RectTransform), typeof(GridLayoutGroup));
            GridLayoutGroup layout = grid.GetComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(280, 240);
            layout.spacing = new Vector2(25, 25);
            layout.startCorner = GridLayoutGroup.Corner.UpperLeft;
            layout.startAxis = GridLayoutGroup.Axis.Horizontal;
            layout.childAlignment = TextAnchor.UpperLeft;

            RectTransform rt = grid.GetComponent<RectTransform>();
            // compute row height
            int rows = Mathf.CeilToInt((float)cellCount / 3f);
            rt.sizeDelta = new Vector2(900, rows * 240f + (rows - 1) * 25f);
            return grid;
        }

        private void CreateShopCard(Transform parent, string id, string title, string costText, Action onBuy)
        {
            GameObject card = new GameObject($"ShopCard_{id}", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(parent, false);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(280, 240);

            Image img = card.GetComponent<Image>();
            UIDesignSystem.StyleSecondaryCard(img, true);
            img.color = new Color(0.12f, 0.14f, 0.22f, 1f);

            // Title Label
            GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(card.transform, false);
            Text titleTxt = titleObj.GetComponent<Text>();
            titleTxt.text = title;
            titleTxt.font = _titleFont;
            titleTxt.fontSize = 20;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1);
            titleRt.anchorMax = new Vector2(0.5f, 1);
            titleRt.pivot = new Vector2(0.5f, 1);
            titleRt.anchoredPosition = new Vector2(0, -15);
            titleRt.sizeDelta = new Vector2(260, 40);

            // Buy Button
            GameObject buyBtn = new GameObject("BuyBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            buyBtn.transform.SetParent(card.transform, false);
            RectTransform btnRt = buyBtn.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 0);
            btnRt.anchorMax = new Vector2(0.5f, 0);
            btnRt.pivot = new Vector2(0.5f, 0);
            btnRt.anchoredPosition = new Vector2(0, 15);
            btnRt.sizeDelta = new Vector2(240, 60);

            Image btnImg = buyBtn.GetComponent<Image>();
            UIDesignSystem.StyleButton(btnImg, new Color(0.13f, 0.67f, 0.77f, 1f)); // cyan button

            GameObject btnTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            btnTxtObj.transform.SetParent(buyBtn.transform, false);
            Text btnTxt = btnTxtObj.GetComponent<Text>();
            btnTxt.text = costText;
            btnTxt.font = _titleFont;
            btnTxt.fontSize = 22;
            btnTxt.color = Color.white;
            btnTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform btnTxtRt = btnTxtObj.GetComponent<RectTransform>();
            btnTxtRt.anchorMin = Vector2.zero;
            btnTxtRt.anchorMax = Vector2.one;
            btnTxtRt.sizeDelta = Vector2.zero;

            buyBtn.GetComponent<Button>();
            TouchButtonJuice juice = buyBtn.AddComponent<TouchButtonJuice>();
            juice.OnPressed = onBuy;
        }
    }
}
