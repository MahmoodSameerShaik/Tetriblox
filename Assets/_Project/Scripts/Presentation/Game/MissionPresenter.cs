using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Tetriblox.Presentation.Animations;
using Tetriblox.Presentation.Theme;
using Tetriblox.Puzzle.Missions;
using Tetriblox.Services.Save;

namespace Tetriblox.Presentation.Game
{
    public class MissionPresenter : MonoBehaviour
    {
        public static void Create(Transform parent, MissionManager manager, Font titleFont, Font bodyFont)
        {
            // Reuse an already-built instance under this same parent instead of destroying and
            // rebuilding the whole panel every open.
            Transform? existing = parent.Find("MissionsOverlay");
            if (existing != null)
            {
                MissionPresenter? existingPresenter = existing.GetComponent<MissionPresenter>();
                if (existingPresenter != null)
                {
                    existing.gameObject.SetActive(true);
                    existingPresenter.PopulateMissions();
                    UIAnimation.PopIn(existing.GetComponent<RectTransform>(), 0.22f);
                    return;
                }
            }

            GameObject container = new GameObject("MissionsOverlay", typeof(RectTransform), typeof(Image));
            container.transform.SetParent(parent, false);

            RectTransform rt = container.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            Image backdrop = container.GetComponent<Image>();
            backdrop.color = new Color(0.04f, 0.05f, 0.09f, 0.95f);

            MissionPresenter presenter = container.AddComponent<MissionPresenter>();
            presenter.Init(manager, titleFont, bodyFont);

            UIAnimation.PopIn(rt, 0.22f);
        }

        private MissionManager? _manager;
        private Font _titleFont = null!;
        private Font _bodyFont = null!;
        private GameObject? _listContainer;
        private GameObject? _emptyStateObj;

        // Sprint 14: keyed by mission id so PopulateMissions() only destroys/rebuilds the cards
        // whose progress/completion/claim state actually changed, instead of tearing down and
        // recreating every card on every refresh (which previously ran on every claim).
        private readonly Dictionary<string, GameObject> _missionCards = new();
        private readonly Dictionary<string, (int progress, bool completed, bool claimed)> _missionCardSnapshot = new();

        private void Init(MissionManager manager, Font titleFont, Font bodyFont)
        {
            _manager = manager;
            _titleFont = titleFont;
            _bodyFont = bodyFont;

            CreateLayout();
            PopulateMissions();
        }

        private void CreateLayout()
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

            // Panel Title
            GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(transform, false);
            Text titleTxt = titleObj.GetComponent<Text>();
            titleTxt.text = "DAILY MISSIONS";
            titleTxt.font = _titleFont;
            titleTxt.fontSize = 54;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0, 420);
            titleRt.sizeDelta = new Vector2(800, 80);

            // Scroll Area Content
            _listContainer = new GameObject("MissionsList", typeof(RectTransform), typeof(VerticalLayoutGroup));
            _listContainer.transform.SetParent(transform, false);
            RectTransform listRt = _listContainer.GetComponent<RectTransform>();
            listRt.anchoredPosition = new Vector2(0, -60);
            listRt.sizeDelta = new Vector2(860, 600);

            VerticalLayoutGroup layout = _listContainer.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 30f;
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;

            UIAnimation.PopIn(listRt, 0.4f);
        }

        private void PopulateMissions()
        {
            if (_listContainer == null || _manager == null) return;

            // Fetch active missions from save data
            Bootstrapper bootstrapper = FindFirstObjectByType<Bootstrapper>();
            var saveService = bootstrapper?.Container.Resolve<Services.Save.ISaveService>();
            if (saveService == null) return;

            var activeList = saveService.CurrentSaveData.Inventory.ActiveMissions;

            if (activeList == null || activeList.Count == 0)
            {
                foreach (var card in _missionCards.Values) Destroy(card);
                _missionCards.Clear();
                _missionCardSnapshot.Clear();

                if (_emptyStateObj == null)
                {
                    _emptyStateObj = new GameObject("EmptyState", typeof(RectTransform), typeof(Image));
                    RectTransform esRt = _emptyStateObj.GetComponent<RectTransform>();
                    esRt.sizeDelta = new Vector2(860, 160);
                    Image esImg = _emptyStateObj.GetComponent<Image>();
                    UIDesignSystem.StyleSecondaryCard(esImg, true);
                    esImg.color = new Color(0.12f, 0.14f, 0.22f, 0.6f);

                    GameObject emptyTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                    emptyTxtObj.transform.SetParent(_emptyStateObj.transform, false);
                    Text emptyTxt = emptyTxtObj.GetComponent<Text>();
                    emptyTxt.text = "Come back tomorrow for new missions.";
                    emptyTxt.font = _bodyFont;
                    emptyTxt.fontSize = 22;
                    emptyTxt.color = UIDesignSystem.TextSecondaryColor;
                    emptyTxt.alignment = TextAnchor.MiddleCenter;

                    RectTransform esTxtRt = emptyTxtObj.GetComponent<RectTransform>();
                    esTxtRt.anchorMin = Vector2.zero;
                    esTxtRt.anchorMax = Vector2.one;
                    esTxtRt.sizeDelta = Vector2.zero;
                }
                _emptyStateObj.transform.SetParent(_listContainer.transform, false);
                _emptyStateObj.SetActive(true);
                return;
            }

            if (_emptyStateObj != null) _emptyStateObj.SetActive(false);

            // Drop cards for missions no longer active (e.g. the daily rotation replaced them)
            var activeIds = new HashSet<string>();
            foreach (var rec in activeList) activeIds.Add(rec.MissionId);
            var staleIds = new List<string>();
            foreach (var id in _missionCards.Keys)
            {
                if (!activeIds.Contains(id)) staleIds.Add(id);
            }
            foreach (var id in staleIds)
            {
                Destroy(_missionCards[id]);
                _missionCards.Remove(id);
                _missionCardSnapshot.Remove(id);
            }

            foreach (var rec in activeList)
            {
                var def = _manager.GetDefinition(rec.MissionId);
                if (def == null) continue;

                var snapshot = (rec.CurrentProgress, rec.Completed, rec.RewardClaimed);
                if (_missionCardSnapshot.TryGetValue(rec.MissionId, out var existingSnapshot) && existingSnapshot.Equals(snapshot))
                {
                    continue; // unchanged since last refresh - leave the existing card alone
                }

                int siblingIndex = -1;
                if (_missionCards.TryGetValue(rec.MissionId, out GameObject existingCard))
                {
                    siblingIndex = existingCard.transform.GetSiblingIndex();
                    Destroy(existingCard);
                }

                GameObject newCard = CreateMissionCard(_listContainer.transform, rec, def);
                if (siblingIndex >= 0) newCard.transform.SetSiblingIndex(siblingIndex);
                _missionCards[rec.MissionId] = newCard;
                _missionCardSnapshot[rec.MissionId] = snapshot;
            }
        }

        private GameObject CreateMissionCard(Transform parent, PlayerMissionRecord rec, MissionDefinition def)
        {
            GameObject card = new GameObject($"Card_{def.MissionId}", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(parent, false);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(860, 160);

            Image img = card.GetComponent<Image>();
            UIDesignSystem.StyleSecondaryCard(img, true);
            img.color = rec.Completed ? new Color(0.08f, 0.18f, 0.12f, 1f) : new Color(0.12f, 0.14f, 0.22f, 1f);

            // Description text
            GameObject descObj = new GameObject("Desc", typeof(RectTransform), typeof(Text));
            descObj.transform.SetParent(card.transform, false);
            Text descTxt = descObj.GetComponent<Text>();
            descTxt.text = def.Description;
            descTxt.font = _titleFont;
            descTxt.fontSize = 26;
            descTxt.color = Color.white;
            descTxt.alignment = TextAnchor.MiddleLeft;
            RectTransform descRt = descObj.GetComponent<RectTransform>();
            descRt.anchorMin = new Vector2(0, 0.5f);
            descRt.anchorMax = new Vector2(1, 1);
            descRt.pivot = new Vector2(0.5f, 0.5f);
            descRt.anchoredPosition = new Vector2(40, -10);
            descRt.sizeDelta = new Vector2(-460, -20);

            // Reward description
            GameObject rewObj = new GameObject("Reward", typeof(RectTransform), typeof(Text));
            rewObj.transform.SetParent(card.transform, false);
            Text rewTxt = rewObj.GetComponent<Text>();
            rewTxt.text = $"🪙 {def.RewardCoins}  +  {def.RewardXp} XP";
            rewTxt.font = _bodyFont;
            rewTxt.fontSize = 20;
            rewTxt.color = UIDesignSystem.TextAccentGoldColor;
            rewTxt.alignment = TextAnchor.MiddleLeft;
            RectTransform rewRt = rewObj.GetComponent<RectTransform>();
            rewRt.anchorMin = new Vector2(0, 0);
            rewRt.anchorMax = new Vector2(1, 0.5f);
            rewRt.pivot = new Vector2(0.5f, 0.5f);
            rewRt.anchoredPosition = new Vector2(40, 15);
            rewRt.sizeDelta = new Vector2(-460, -20);

            // Progress bar backdrop
            GameObject pBar = new GameObject("ProgressBarBg", typeof(RectTransform), typeof(Image));
            pBar.transform.SetParent(card.transform, false);
            RectTransform pBarRt = pBar.GetComponent<RectTransform>();
            pBarRt.anchorMin = new Vector2(1, 0.5f);
            pBarRt.anchorMax = new Vector2(1, 0.5f);
            pBarRt.pivot = new Vector2(1, 0.5f);
            pBarRt.anchoredPosition = new Vector2(-260, 0);
            pBarRt.sizeDelta = new Vector2(180, 20);
            pBar.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.14f, 1f);

            // Progress bar fill
            GameObject pFill = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
            pFill.transform.SetParent(pBar.transform, false);
            RectTransform pFillRt = pFill.GetComponent<RectTransform>();
            pFillRt.anchorMin = new Vector2(0, 0.5f);
            pFillRt.anchorMax = new Vector2(0, 0.5f);
            pFillRt.pivot = new Vector2(0, 0.5f);
            pFillRt.anchoredPosition = Vector2.zero;
            float fillPct = Mathf.Clamp01((float)rec.CurrentProgress / def.TargetValue);
            pFillRt.sizeDelta = new Vector2(180f * fillPct, 20);
            pFill.GetComponent<Image>().color = new Color(0.1f, 0.8f, 1.0f);

            // Progress text inside bar
            GameObject pTxtObj = new GameObject("ProgressText", typeof(RectTransform), typeof(Text));
            pTxtObj.transform.SetParent(pBar.transform, false);
            Text pTxt = pTxtObj.GetComponent<Text>();
            pTxt.text = $"{rec.CurrentProgress}/{def.TargetValue}";
            pTxt.font = _bodyFont;
            pTxt.fontSize = 14;
            pTxt.color = Color.white;
            pTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform pTxtRt = pTxtObj.GetComponent<RectTransform>();
            pTxtRt.anchorMin = Vector2.zero;
            pTxtRt.anchorMax = Vector2.one;
            pTxtRt.sizeDelta = Vector2.zero;

            // Claim / Completed button
            GameObject claimBtn = new GameObject("ClaimBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            claimBtn.transform.SetParent(card.transform, false);
            RectTransform btnRt = claimBtn.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(1, 0.5f);
            btnRt.anchorMax = new Vector2(1, 0.5f);
            btnRt.pivot = new Vector2(1, 0.5f);
            btnRt.anchoredPosition = new Vector2(-40, 0);
            btnRt.sizeDelta = new Vector2(180, 80);

            Image btnImg = claimBtn.GetComponent<Image>();
            bool claimable = rec.Completed && !rec.RewardClaimed;

            if (rec.RewardClaimed)
            {
                UIDesignSystem.StyleSecondaryCard(btnImg, false);
                btnImg.color = new Color(0.18f, 0.20f, 0.28f, 0.5f);
            }
            else
            {
                UIDesignSystem.StyleButton(btnImg, claimable ? new Color(0.13f, 0.77f, 0.37f, 1f) : new Color(0.18f, 0.20f, 0.28f, 1f));
            }

            GameObject btnTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            btnTxtObj.transform.SetParent(claimBtn.transform, false);
            Text btnTxt = btnTxtObj.GetComponent<Text>();
            btnTxt.text = rec.RewardClaimed ? "CLAIMED" : (claimable ? "CLAIM" : "IN PROGRESS");
            btnTxt.font = _titleFont;
            btnTxt.fontSize = 18;
            btnTxt.color = Color.white;
            btnTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform btnTxtRt = btnTxtObj.GetComponent<RectTransform>();
            btnTxtRt.anchorMin = Vector2.zero;
            btnTxtRt.anchorMax = Vector2.one;
            btnTxtRt.sizeDelta = Vector2.zero;

            var btn = claimBtn.GetComponent<Button>();
            btn.interactable = claimable;

            TouchButtonJuice juice = claimBtn.AddComponent<TouchButtonJuice>();
            juice.OnPressed = () =>
            {
                if (_manager != null && _manager.ClaimMissionReward(def.MissionId))
                {
                    PopulateMissions();
                    ToastNotificationQueue.Instance.ShowToast("MISSION REWARD CLAIMED", $"+{def.RewardCoins} Coins claimed!", new Color(0.13f, 0.77f, 0.37f, 1f));
                }
            };

            return card;
        }
    }
}
