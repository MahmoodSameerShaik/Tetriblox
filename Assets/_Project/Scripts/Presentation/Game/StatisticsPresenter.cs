using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;
using Tetriblox.Services.Save;

namespace Tetriblox.Presentation.Game
{
    public class StatisticsPresenter : MonoBehaviour
    {
        public static void Create(Transform parent, ISaveService saveService, Font titleFont, Font bodyFont)
        {
            GameObject container = new GameObject("StatsOverlay", typeof(RectTransform), typeof(Image));
            container.transform.SetParent(parent, false);

            RectTransform rt = container.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            Image backdrop = container.GetComponent<Image>();
            backdrop.color = new Color(0.04f, 0.05f, 0.09f, 0.95f);

            StatisticsPresenter presenter = container.AddComponent<StatisticsPresenter>();
            presenter.Init(saveService, titleFont, bodyFont);

            UIAnimation.PopIn(rt, 0.22f);
        }

        private void Init(ISaveService saveService, Font titleFont, Font bodyFont)
        {
            var saveData = saveService.CurrentSaveData;
            var stats = saveData.Statistics;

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
            closeJuice.OnPressed = () => { Destroy(gameObject); };

            // Panel Title
            GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(transform, false);
            Text titleTxt = titleObj.GetComponent<Text>();
            titleTxt.text = "GAME STATISTICS";
            titleTxt.font = titleFont;
            titleTxt.fontSize = 54;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0, 420);
            titleRt.sizeDelta = new Vector2(800, 80);

            if (stats.GamesPlayed == 0)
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
                emptyTxt.text = "Play more games to collect statistics.";
                emptyTxt.font = bodyFont;
                emptyTxt.fontSize = 22;
                emptyTxt.color = UIDesignSystem.TextSecondaryColor;
                emptyTxt.alignment = TextAnchor.MiddleCenter;

                RectTransform esTxtRt = emptyTxtObj.GetComponent<RectTransform>();
                esTxtRt.anchorMin = Vector2.zero;
                esTxtRt.anchorMax = Vector2.one;
                esTxtRt.sizeDelta = Vector2.zero;
            }

            // Container for stats items
            GameObject listObj = new GameObject("StatsList", typeof(RectTransform), typeof(GridLayoutGroup));
            listObj.transform.SetParent(transform, false);
            RectTransform listRt = listObj.GetComponent<RectTransform>();
            listRt.anchoredPosition = new Vector2(0, -60);
            listRt.sizeDelta = new Vector2(900, 840);

            GridLayoutGroup layout = listObj.GetComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(400, 100);
            layout.spacing = new Vector2(40, 20);
            layout.childAlignment = TextAnchor.MiddleCenter;

            // Sprint 11: derived stats computed here rather than stored redundantly - see
            // PlayerStatisticsTracker's doc comment for why.
            var completedLevels = saveData.Progress.CompletedLevels;
            string avgStarsStr = completedLevels.Count > 0 ? completedLevels.Average(r => r.StarsEarned).ToString("F1") : "—";

            string favBooster = "—";
            int maxBoosterUsed = 0;
            foreach (var b in saveData.Inventory.Boosters)
            {
                if (b.Used > maxBoosterUsed) { maxBoosterUsed = b.Used; favBooster = b.BoosterId; }
            }

            string favWorld = "—";
            if (completedLevels.Count > 0)
            {
                var worldCounts = new Dictionary<string, int>();
                foreach (var r in completedLevels)
                {
                    string[] parts = r.LevelId.Split('_');
                    if (parts.Length < 2) continue;
                    worldCounts.TryGetValue(parts[1], out int c);
                    worldCounts[parts[1]] = c + 1;
                }
                if (worldCounts.Count > 0)
                {
                    favWorld = $"World {worldCounts.OrderByDescending(kv => kv.Value).First().Key}";
                }
            }

            string fastestStr = stats.FastestLevelCompletionSeconds >= 0f ? FormatTime(stats.FastestLevelCompletionSeconds) : "—";

            // Sprint 15: staggered per-cell reveal (each card pops in slightly after the last)
            // instead of the whole grid appearing at once - same technique as the Victory overlay's
            // staggered star reveal.
            int cellIndex = 0;
            CreateStatCell(listObj.transform, "LEVELS WON", stats.TotalLevelsWon.ToString(), bodyFont, cellIndex++);
            CreateStatCell(listObj.transform, "TOTAL ATTEMPTS", stats.GamesPlayed.ToString(), bodyFont, cellIndex++);
            CreateStatCell(listObj.transform, "LINES CLEARED", stats.TotalLinesCleared.ToString(), bodyFont, cellIndex++);
            CreateStatCell(listObj.transform, "BLOCKS PLACED", stats.TotalBlocksPlaced.ToString(), bodyFont, cellIndex++);
            CreateStatCell(listObj.transform, "BOOSTERS USED", (stats.BombsUsed + stats.HammerUsed + stats.HintsUsed + stats.UndoUsed).ToString(), bodyFont, cellIndex++);
            CreateStatCell(listObj.transform, "TOTAL PLAY TIME", FormatTime(stats.TotalPlayTime), bodyFont, cellIndex++);
            CreateStatCell(listObj.transform, "LONGEST COMBO", stats.HighestCombo.ToString(), bodyFont, cellIndex++);
            CreateStatCell(listObj.transform, "PERFECT WINS", stats.PerfectWins.ToString(), bodyFont, cellIndex++);
            CreateStatCell(listObj.transform, "BOSS WINS", stats.BossWins.ToString(), bodyFont, cellIndex++);
            CreateStatCell(listObj.transform, "PERFECT CLEARS", stats.PerfectClears.ToString(), bodyFont, cellIndex++);
            CreateStatCell(listObj.transform, "FASTEST CLEAR", fastestStr, bodyFont, cellIndex++);
            CreateStatCell(listObj.transform, "AVERAGE STARS", avgStarsStr, bodyFont, cellIndex++);
            CreateStatCell(listObj.transform, "FAVORITE BOOSTER", favBooster, bodyFont, cellIndex++);
            CreateStatCell(listObj.transform, "FAVORITE WORLD", favWorld, bodyFont, cellIndex++);
        }

        private void CreateStatCell(Transform parent, string title, string val, Font font, int index)
        {
            GameObject cell = new GameObject($"Cell_{title}", typeof(RectTransform), typeof(Image));
            cell.transform.SetParent(parent, false);
            Image img = cell.GetComponent<Image>();
            UIDesignSystem.StyleSecondaryCard(img, false);
            img.color = new Color(0.12f, 0.14f, 0.22f, 1f);

            GameObject textObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textObj.transform.SetParent(cell.transform, false);
            Text txt = textObj.GetComponent<Text>();
            txt.text = $"{title}\n<color=#ffffff>{val}</color>";
            txt.font = font;
            txt.fontSize = 20;
            txt.color = new Color(0.7f, 0.73f, 0.82f, 1f);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.lineSpacing = 1.2f;

            RectTransform txtRt = textObj.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.sizeDelta = Vector2.zero;

            cell.transform.localScale = Vector3.zero;
            StartCoroutine(StaggeredCellPopIn(cell.transform, index * 0.035f));
        }

        private System.Collections.IEnumerator StaggeredCellPopIn(Transform target, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            UIAnimation.PopIn(target, 0.25f);
        }

        private string FormatTime(float rawSeconds)
        {
            int t = Mathf.RoundToInt(rawSeconds);
            int hrs = t / 3600;
            int mins = (t % 3600) / 60;
            int secs = t % 60;

            if (hrs > 0)
                return $"{hrs}h {mins}m {secs}s";
            if (mins > 0)
                return $"{mins}m {secs}s";
            return $"{secs}s";
        }
    }
}
