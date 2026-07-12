using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using Tetriblox.Presentation.Theme;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Shared bottom navigation bar (Shop/Missions/Home/Themes/Settings). Previously this was
    /// built inline inside MainMenuPresenter's settings overlay only, so it was invisible unless
    /// Settings happened to be open; extracted here so every hub screen (Settings, World Map) can
    /// show the same persistent navigation.
    /// </summary>
    public static class BottomNavBar
    {
        public enum Tab { Shop, Missions, Home, Inventory, Settings, None }

        public static GameObject Create(Transform parent, Font bodyFont, Tab activeTab,
            UnityAction? onShop, UnityAction? onMissions, UnityAction? onHome,
            UnityAction? onInventory, UnityAction? onSettings)
        {
            GameObject tabBar = new GameObject("BottomNavBar", typeof(RectTransform), typeof(Image));
            tabBar.transform.SetParent(parent, false);
            Image tabBg = tabBar.GetComponent<Image>();
            UIDesignSystem.StyleSecondaryCard(tabBg);
            tabBg.color = new Color(0.08f, 0.09f, 0.16f, 1f);
            RectTransform tbRt = tabBar.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0.5f, 0f);
            tbRt.anchorMax = new Vector2(0.5f, 0f);
            tbRt.pivot = new Vector2(0.5f, 0f);
            tbRt.anchoredPosition = new Vector2(0, 40);
            tbRt.sizeDelta = new Vector2(1080, 160);

            CreateTab(tabBar.transform, "Shop", -360, onShop, bodyFont, activeTab == Tab.Shop);
            CreateTab(tabBar.transform, "Missions", -180, onMissions, bodyFont, activeTab == Tab.Missions);
            CreateTab(tabBar.transform, "Home", 0, onHome, bodyFont, activeTab == Tab.Home);
            CreateTab(tabBar.transform, "Inventory", 180, onInventory, bodyFont, activeTab == Tab.Inventory);
            CreateTab(tabBar.transform, "Settings", 360, onSettings, bodyFont, activeTab == Tab.Settings);

            return tabBar;
        }

        private static void CreateTab(Transform parent, string label, float xPos, UnityAction? action, Font font, bool isSelected)
        {
            GameObject tabObj = new GameObject(label, typeof(RectTransform), typeof(Button));
            tabObj.transform.SetParent(parent, false);
            RectTransform tabRt = tabObj.GetComponent<RectTransform>();
            tabRt.anchoredPosition = new Vector2(xPos, 0);
            tabRt.sizeDelta = new Vector2(160, 140);

            GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textObj.transform.SetParent(tabObj.transform, false);
            Text text = textObj.GetComponent<Text>();
            text.text = label;
            text.font = font;
            text.fontSize = 24;
            text.color = isSelected ? new Color(0.388f, 0.40f, 0.945f, 1f) : new Color(0.48f, 0.52f, 0.64f, 0.8f);
            text.alignment = TextAnchor.MiddleCenter;
            RectTransform textRt = textObj.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.sizeDelta = Vector2.zero;

            Button btn = tabObj.GetComponent<Button>();
            btn.interactable = action != null;
            if (action != null)
            {
                btn.onClick.AddListener(action);
            }
        }
    }
}
