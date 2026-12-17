using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using GameplayIngredients.Actions;
using GameplayIngredients.StateMachines;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.VFX;

namespace LUO.GameFramework
{
    public sealed class LuoMenuPrefabView : MonoBehaviour
    {
        public enum ViewPage { Hidden, Home, Chapters, Settings, Atlas, Records }

        private sealed class AccessibilityGraphicState
        {
            public Color color;
            public UnityEngine.UI.Outline outline;
            public bool hadOutline;
            public bool outlineEnabled;
            public Color outlineColor;
            public Vector2 outlineDistance;
            public bool outlineUsesGraphicAlpha;
            public bool addedOutline;
        }

        [Header("Pages")]
        [SerializeField] private StateMachine menuStateMachine;
        [SerializeField] private GameObject homePage;
        [SerializeField] private GameObject chaptersPage;
        [SerializeField] private GameObject settingsPage;

        [Header("Home actions")]
        [SerializeField] private Button continueButton;
        [SerializeField] private Button chaptersButton;
        [SerializeField] private Button atlasButton;
        [SerializeField] private Button recordsButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button aboutButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private TMP_Text homeContinueLabel;
        [SerializeField] private TMP_Text homeChapterLabel;
        [SerializeField] private TMP_Text homeAtlasLabel;
        [SerializeField] private TMP_Text homeRecordsLabel;
        [SerializeField] private TMP_Text homeSettingsLabel;
        [SerializeField] private TMP_Text homeAboutLabel;
        [SerializeField] private TMP_Text homeQuitLabel;
        [SerializeField] private TMP_Text homeResumeSummary;

        [Header("Chapter browser")]
        [SerializeField] private Button chapterBackButton;
        [SerializeField] private Dropdown categoryDropdown;
        [SerializeField] private Dropdown chapterDropdown;
        [SerializeField] private LuoLevelCardSnap legacySnap;
        [SerializeField] private GameObject cardTemplate;
        [SerializeField] private Button previousCardButton;
        [SerializeField] private Button nextCardButton;
        [SerializeField] private TMP_Text cardCounter;
        [SerializeField] private TMP_Text detailChapter;
        [SerializeField] private TMP_Text detailNumber;
        [SerializeField] private TMP_Text detailTitle;
        [SerializeField] private TMP_Text detailStatus;
        [SerializeField] private TMP_Text detailDescription;
        [SerializeField] private TMP_Text detailProgress;
        [SerializeField] private TMP_Text detailRequirements;
        [SerializeField] private TMP_Text detailFavoriteLabel;
        [SerializeField] private Button favoriteButton;
        [SerializeField] private Button levelSettingsButton;
        [SerializeField] private Button startLevelButton;
        [SerializeField] private TMP_Text chapterEmptyText;

        [Header("Settings page")]
        [SerializeField] private LuoLegacySettingsPanel legacySettingsPanel;

        [Header("Legacy utility pages")]
        [SerializeField] private LuoLegacyUtilityPanel utilityPanel;

        private LuoGameUI owner;
        private LuoGameServices services;
        private readonly List<LuoLevelDefinition> displayedLevels = new List<LuoLevelDefinition>();
        private readonly List<Button> displayedCardButtons = new List<Button>();
        private int selectedCardIndex = -1;
        private bool ignoreScrollCallback;
        private bool initialized;
        private ViewPage currentPage = ViewPage.Hidden;
        public LuoApprovedMenuView Approved => GetComponentInChildren<LuoApprovedMenuView>(true);
        internal LuoLegacyUtilityPanel UtilityData => utilityPanel;
        private bool? lastReduceMotion;
        private readonly Dictionary<UnityEngine.UI.Graphic, AccessibilityGraphicState> accessibilityGraphics =
            new Dictionary<UnityEngine.UI.Graphic, AccessibilityGraphicState>();
        private readonly Dictionary<VisualEffect, float> originalBackgroundVfxRates =
            new Dictionary<VisualEffect, float>();

        private void Awake() => ResolveReferences();

        private void ResolveReferences()
        {
            var legacyMenu = transform.Find("MainMenu");
            var utilityPages = transform.Find("UtilityPages");
            menuStateMachine ??= legacyMenu != null ? legacyMenu.GetComponent<StateMachine>() : null;
            homePage ??= legacyMenu != null ? legacyMenu.Find("Main")?.gameObject : null;
            chaptersPage ??= legacyMenu != null ? legacyMenu.Find("LevelScroll")?.gameObject : null;
            settingsPage ??= legacyMenu != null ? legacyMenu.Find("Options")?.gameObject : null;

            continueButton ??= FindButton("MainMenu/Main/ContinueButton");
            chaptersButton ??= FindButton("MainMenu/Main/ChaptersButton");
            atlasButton ??= FindButton("MainMenu/Main/AtlasButton");
            recordsButton ??= FindButton("MainMenu/Main/RecordsButton");
            settingsButton ??= FindButton("MainMenu/Main/SettingsButton");
            aboutButton ??= FindButton("MainMenu/Main/AboutButton");
            quitButton ??= FindButton("MainMenu/Main/QuitButton");
            homeContinueLabel ??= FindLabel(continueButton);
            homeChapterLabel ??= FindLabel(chaptersButton);
            homeAtlasLabel ??= FindLabel(atlasButton);
            homeRecordsLabel ??= FindLabel(recordsButton);
            homeSettingsLabel ??= FindLabel(settingsButton);
            homeAboutLabel ??= FindLabel(aboutButton);
            homeQuitLabel ??= FindLabel(quitButton);
            chapterBackButton ??= FindButton("MainMenu/LevelScroll/Button_Back");
            if (categoryDropdown == null)
                categoryDropdown = FindComponent<Dropdown>("MainMenu/LevelScroll/CategoryDropdown/Dropdown") ??
                                   FindComponent<Dropdown>("MainMenu/LevelScroll/CategoryDropdown/Bool Toggle/Dropdown");
            if (chapterDropdown == null)
                chapterDropdown = FindComponent<Dropdown>("MainMenu/LevelScroll/ChapterDropdown/Dropdown") ??
                                  FindComponent<Dropdown>("MainMenu/LevelScroll/ChapterDropdown/Bool Toggle/Dropdown");
            legacySnap ??= FindComponent<LuoLevelCardSnap>("MainMenu/LevelScroll/Scroll-Snap");
            if (cardTemplate == null)
                cardTemplate = FindObject("MainMenu/LevelScroll/Templates/LevelCardTemplate");
            previousCardButton ??= FindButton("MainMenu/LevelScroll/Scroll-Snap/Previous");
            nextCardButton ??= FindButton("MainMenu/LevelScroll/Scroll-Snap/Next");
            cardCounter ??= FindText("MainMenu/LevelScroll/ChapterTitle");
            detailChapter ??= FindText("MainMenu/LevelScroll/LevelInfo/ChapterName");
            detailNumber ??= FindText("MainMenu/LevelScroll/LevelInfo/LevelNumber");
            detailTitle ??= FindText("MainMenu/LevelScroll/LevelInfo/LevelTitle");
            detailStatus ??= FindText("MainMenu/LevelScroll/LevelInfo/LevelStatus");
            detailDescription ??= FindText("MainMenu/LevelScroll/LevelInfo/LevelDescription");
            detailProgress ??= FindText("MainMenu/LevelScroll/LevelInfo/LevelProgress");
            detailRequirements ??= FindText("MainMenu/LevelScroll/LevelInfo/LevelRequirements");
            favoriteButton ??= FindButton("MainMenu/LevelScroll/LevelInfo/FavoriteButton");
            detailFavoriteLabel ??= FindLabel(favoriteButton);
            levelSettingsButton ??= FindButton("MainMenu/LevelScroll/EntrySettingsButton");
            startLevelButton ??= FindButton("MainMenu/LevelScroll/StartButton");
            chapterEmptyText ??= FindText("MainMenu/LevelScroll/EmptyMessage");

            legacySettingsPanel ??= settingsPage != null ? settingsPage.GetComponent<LuoLegacySettingsPanel>() : null;
            utilityPanel ??= utilityPages != null ? utilityPages.GetComponent<LuoLegacyUtilityPanel>() : null;
        }

        public void Initialize(LuoGameUI gameUI)
        {
            ResolveReferences();
            owner = gameUI;
            services = LuoGameServices.Instance;
            if (initialized) return;
            initialized = true;

            // The approved view owns the visible controls. Keep the legacy objects and
            // their serialized references available for projects without the new view.
            if (Approved != null)
            {
                utilityPanel?.SetDataSource(gameUI, services);
                if (menuStateMachine != null) menuStateMachine.gameObject.SetActive(false);
                var utilities = transform.Find("UtilityPages");
                if (utilities != null) utilities.gameObject.SetActive(false);
                return;
            }

            AddClick(continueButton, () => owner?.MenuContinue());
            AddClick(chaptersButton, () => owner?.ShowChapterBrowser());
            AddClick(atlasButton, () => owner?.MenuOpenAtlas());
            AddClick(recordsButton, () => owner?.MenuOpenRecords());
            AddClick(settingsButton, () => owner?.MenuOpenSettings());
            AddClick(aboutButton, () => owner?.MenuOpenAbout());
            AddClick(quitButton, () => owner?.MenuQuit());
            AddClick(chapterBackButton, () => owner?.MenuBack());
            AddClick(previousCardButton, () => MoveCard(-1));
            AddClick(nextCardButton, () => MoveCard(1));
            AddClick(favoriteButton, ToggleFavorite);
            AddClick(levelSettingsButton, () =>
            {
                if (SelectedLevel != null) owner?.MenuOpenLevelSettings(SelectedLevel.stableId);
            });
            AddClick(startLevelButton, () =>
            {
                if (SelectedLevel != null) owner?.MenuStartLevel(SelectedLevel.stableId);
            });
            if (legacySnap != null) legacySnap.PanelSelected += OnLegacyPanelSelected;
            legacySettingsPanel?.Initialize(gameUI);
            utilityPanel?.Initialize(gameUI, services);
            SetPage(ViewPage.Hidden);
        }

        public void SetPage(ViewPage viewPage)
        {
            currentPage = viewPage;
            if (viewPage != ViewPage.Settings) legacySettingsPanel?.CancelActiveRebinds();
            if (viewPage == ViewPage.Hidden)
            {
                utilityPanel?.SetPage(LuoLegacyUtilityPanel.Page.Hidden);
                legacySnap?.SetReduceMotion(false);
                RestoreBackgroundVfxRates();
                lastReduceMotion = null;
                gameObject.SetActive(false);
                return;
            }

            if (!gameObject.activeSelf) gameObject.SetActive(true);
            utilityPanel?.SetPage(viewPage switch
            {
                ViewPage.Atlas => LuoLegacyUtilityPanel.Page.Atlas,
                ViewPage.Records => LuoLegacyUtilityPanel.Page.Records,
                _ => LuoLegacyUtilityPanel.Page.Hidden
            });

            if (viewPage == ViewPage.Atlas || viewPage == ViewPage.Records)
            {
                SetLegacyMenuState("Main");
                if (homePage != null) homePage.SetActive(false);
                if (chaptersPage != null) chaptersPage.SetActive(false);
                if (settingsPage != null) settingsPage.SetActive(false);
                return;
            }

            string stateName = viewPage switch
            {
                ViewPage.Home => "Main",
                ViewPage.Chapters => "LevelScroll",
                ViewPage.Settings => "Options",
                _ => string.Empty
            };
            if (menuStateMachine != null && !string.IsNullOrEmpty(stateName))
                SetLegacyMenuState(stateName);
            else
            {
                if (homePage != null) homePage.SetActive(viewPage == ViewPage.Home);
                if (chaptersPage != null) chaptersPage.SetActive(viewPage == ViewPage.Chapters);
                if (settingsPage != null) settingsPage.SetActive(viewPage == ViewPage.Settings);
            }
            if (viewPage == ViewPage.Settings) legacySettingsPanel?.Refresh();
        }

        public void SetInputAllowed(bool allowed)
        {
            var group = GetComponent<CanvasGroup>();
            if (group == null) return;
            group.interactable = allowed;
            group.blocksRaycasts = allowed;
        }

        public void ApplyAccessibilityPreferences()
        {
            if (currentPage == ViewPage.Hidden || !gameObject.activeInHierarchy) return;
            var settings = services?.Settings?.Global;
            bool reduceMotion = settings?.reduceMotion == true;
            legacySnap?.SetReduceMotion(reduceMotion);
            ApplyHighContrast(settings?.highContrast == true);

            if (reduceMotion)
                SlowBackgroundVfx();
            else if (lastReduceMotion == true)
                RestoreBackgroundVfxRates();
            lastReduceMotion = reduceMotion;
        }

        private void ApplyHighContrast(bool enabled)
        {
            var graphics = GetComponentsInChildren<UnityEngine.UI.Graphic>(true)
                .Where(graphic => graphic is TMP_Text || graphic is UnityEngine.UI.Text)
                .ToArray();
            foreach (var graphic in graphics)
            {
                if (graphic == null) continue;
                if (!accessibilityGraphics.TryGetValue(graphic, out var state))
                {
                    var outline = graphic.GetComponent<UnityEngine.UI.Outline>();
                    state = new AccessibilityGraphicState
                    {
                        color = graphic.color,
                        outline = outline,
                        hadOutline = outline != null,
                        outlineEnabled = outline != null && outline.enabled,
                        outlineColor = outline != null ? outline.effectColor : Color.clear,
                        outlineDistance = outline != null ? outline.effectDistance : Vector2.zero,
                        outlineUsesGraphicAlpha = outline != null && outline.useGraphicAlpha
                    };
                    accessibilityGraphics.Add(graphic, state);
                }

                if (!enabled || state.color.a <= 0.01f)
                {
                    graphic.color = state.color;
                    RestoreGraphicOutline(state);
                    continue;
                }

                graphic.color = new Color(1f, 1f, 1f, Mathf.Max(0.9f, state.color.a));
                if (state.outline == null)
                {
                    state.outline = graphic.GetComponent<UnityEngine.UI.Outline>();
                    if (state.outline == null)
                    {
                        state.outline = graphic.gameObject.AddComponent<UnityEngine.UI.Outline>();
                        state.addedOutline = true;
                    }
                }
                state.outline.enabled = true;
                state.outline.effectColor = new Color(0f, 0f, 0f, 1f);
                state.outline.effectDistance = new Vector2(1.4f, -1.4f);
                state.outline.useGraphicAlpha = false;
            }

            foreach (var staleGraphic in accessibilityGraphics.Keys.Where(graphic => graphic == null).ToArray())
                accessibilityGraphics.Remove(staleGraphic);
        }

        private static void RestoreGraphicOutline(AccessibilityGraphicState state)
        {
            if (state?.outline == null) return;
            if (!state.hadOutline && state.addedOutline)
            {
                state.outline.enabled = false;
                return;
            }
            state.outline.enabled = state.outlineEnabled;
            state.outline.effectColor = state.outlineColor;
            state.outline.effectDistance = state.outlineDistance;
            state.outline.useGraphicAlpha = state.outlineUsesGraphicAlpha;
        }

        private void SlowBackgroundVfx()
        {
            var effects = UnityEngine.Object.FindObjectsByType<VisualEffect>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var effect in effects)
            {
                if (effect == null || !effect.gameObject.scene.IsValid() || !effect.gameObject.scene.isLoaded) continue;
                if (!originalBackgroundVfxRates.TryGetValue(effect, out float originalRate))
                {
                    originalRate = effect.playRate;
                    originalBackgroundVfxRates.Add(effect, originalRate);
                }
                effect.playRate = originalRate * 0.25f;
            }
        }

        private void RestoreBackgroundVfxRates()
        {
            foreach (var entry in originalBackgroundVfxRates)
                if (entry.Key != null) entry.Key.playRate = entry.Value;
            originalBackgroundVfxRates.Clear();
        }

        private void OnDisable()
        {
            RestoreBackgroundVfxRates();
            lastReduceMotion = null;
        }

        public void RefreshLegacySettings() => legacySettingsPanel?.Refresh();
        public void CancelLegacyRebinds() => legacySettingsPanel?.CancelActiveRebinds();
        public bool HasLegacyUtilityPages => utilityPanel != null;

        private void SetLegacyMenuState(string stateName)
        {
            if (menuStateMachine == null || string.IsNullOrEmpty(stateName)) return;
            var action = menuStateMachine.GetComponents<SetStateAction>()
                .FirstOrDefault(candidate => candidate != null && candidate.StateMachine == menuStateMachine && candidate.state == stateName);
            if (action != null) action.Execute(gameObject);
            else menuStateMachine.SetState(stateName);
        }

        public void RefreshLegacyUtilityPage(ViewPage viewPage)
        {
            if (utilityPanel == null) return;
            utilityPanel.SetPage(viewPage == ViewPage.Atlas
                ? LuoLegacyUtilityPanel.Page.Atlas
                : viewPage == ViewPage.Records ? LuoLegacyUtilityPanel.Page.Records : LuoLegacyUtilityPanel.Page.Hidden);
        }

        public void RefreshHome(bool english)
        {
            services = LuoGameServices.Instance;
            SetLabel(homeContinueLabel, english ? "CONTINUE" : "继续游戏");
            SetLabel(homeChapterLabel, english ? "CHAPTER SELECT" : "章节选择");
            SetLabel(homeAtlasLabel, english ? "RENDER ATLAS" : "渲染图鉴");
            SetLabel(homeRecordsLabel, english ? "RECORDS" : "游戏记录");
            SetLabel(homeSettingsLabel, english ? "GAME SETTINGS" : "游戏设置");
            SetLabel(homeAboutLabel, english ? "ABOUT" : "关于 LUO");
            SetLabel(homeQuitLabel, english ? "QUIT" : "退出游戏");

            var lastLevel = services != null && services.Catalog != null && !string.IsNullOrWhiteSpace(services.Progress?.LastLevelId)
                ? services.Catalog.FindLevel(services.Progress.LastLevelId)
                : null;
            bool canContinue = lastLevel != null && services.Catalog.IsPublishedAndUnlocked(lastLevel, services.Progress, out _, english) &&
                               !string.IsNullOrWhiteSpace(lastLevel.scenePath);
            if (continueButton != null) continueButton.interactable = canContinue;
            if (homeResumeSummary != null)
                homeResumeSummary.text = lastLevel != null
                    ? (english ? "LAST LEVEL  " : "上次游玩  ") + lastLevel.GetName(english)
                    : string.Empty;
        }

        public void RefreshChapters(
            LuoGameServices gameServices,
            bool english,
            LuoCategoryDefinition[] categories,
            LuoChapterDefinition chapter,
            string selectedCategoryId,
            string selectedChapterId,
            string selectedLevelId,
            Action<string> selectCategory,
            Action<string> selectChapter,
            Action<string> selectLevel,
            Action<string> openLevelSettings,
            Action<string> startLevel)
        {
            services = gameServices;
            displayedLevels.Clear();
            displayedCardButtons.Clear();

            var orderedCategories = (categories ?? Array.Empty<LuoCategoryDefinition>()).Where(x => x != null).OrderBy(x => x.sortOrder).ToList();
            var selectedCategory = orderedCategories.FirstOrDefault(x => string.Equals(x.stableId, selectedCategoryId, StringComparison.OrdinalIgnoreCase));
            if (selectedCategory == null && orderedCategories.Count > 0) selectedCategory = orderedCategories[0];
            if (categoryDropdown != null)
            {
                categoryDropdown.ClearOptions();
                categoryDropdown.AddOptions(orderedCategories.Select(x => $"{x.displayNumber}  {x.GetName(english)}").ToList());
                int categoryIndex = Mathf.Max(0, orderedCategories.IndexOf(selectedCategory));
                categoryDropdown.SetValueWithoutNotify(categoryIndex);
                categoryDropdown.RefreshShownValue();
                categoryDropdown.onValueChanged.RemoveAllListeners();
                categoryDropdown.onValueChanged.AddListener(index =>
                {
                    if (index >= 0 && index < orderedCategories.Count) selectCategory?.Invoke(orderedCategories[index].stableId);
                });
            }

            var chapters = (selectedCategory?.chapters ?? Array.Empty<LuoChapterDefinition>())
                .Where(x => x != null).OrderBy(x => x.sortOrder).ToList();
            if (chapterDropdown != null)
            {
                chapterDropdown.ClearOptions();
                chapterDropdown.AddOptions(chapters.Select(x => $"{x.displayNumber}  {x.GetName(english)}").ToList());
                int chapterIndex = chapters.FindIndex(x => string.Equals(x.stableId, selectedChapterId, StringComparison.OrdinalIgnoreCase));
                if (chapterIndex < 0 && chapters.Count > 0) chapterIndex = 0;
                chapterDropdown.SetValueWithoutNotify(Mathf.Max(0, chapterIndex));
                chapterDropdown.RefreshShownValue();
                chapterDropdown.onValueChanged.RemoveAllListeners();
                chapterDropdown.onValueChanged.AddListener(index =>
                {
                    if (index >= 0 && index < chapters.Count) selectChapter?.Invoke(chapters[index].stableId);
                });
            }

            displayedLevels.AddRange((chapter?.levels ?? Array.Empty<LuoLevelDefinition>())
                .Where(x => x != null).OrderBy(x => x.sortOrder));
            if (chapterEmptyText != null)
            {
                chapterEmptyText.gameObject.SetActive(displayedLevels.Count == 0);
                chapterEmptyText.text = chapters.Count == 0
                    ? (english ? "No chapters in this category yet." : "该分类暂无章节。")
                    : (english ? "No levels in this chapter yet." : "该章节暂无关卡。");
            }

            ClearLegacyPanels();

            if (cardTemplate != null && legacySnap != null && legacySnap.Content != null)
            {
                for (int index = 0; index < displayedLevels.Count; index++)
                {
                    int cardIndex = index;
                    var level = displayedLevels[index];
                    legacySnap.Add(cardTemplate, index);
                    var card = legacySnap.Content.GetChild(index).gameObject;
                    if (!card.activeSelf) card.SetActive(true);
                    card.name = "Level_" + level.stableId;
                    var button = card.GetComponent<Button>();
                    if (button == null) button = card.AddComponent<Button>();
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(() => SelectCard(cardIndex, selectLevel, english));
                    var number = FindText(card.transform, "CardNumber");
                    var title = FindText(card.transform, "CardTitle");
                    var status = FindText(card.transform, "CardStatus");
                    if (number != null) number.text = level.displayNumber;
                    if (title != null) title.text = level.GetName(english);
                    bool hasPreview = level.previewImage != null;
                    var previewHint = FindText(card.transform, "PreviewFallbackText");
                    if (previewHint != null)
                    {
                        previewHint.text = english ? "Preview image not configured" : "预览图未配置";
                        previewHint.gameObject.SetActive(!hasPreview);
                    }
                    bool available = services.Catalog.IsPublishedAndUnlocked(level, services.Progress, out string reason, english) && !string.IsNullOrWhiteSpace(level.scenePath);
                    if (!available && string.IsNullOrWhiteSpace(reason) && level.status == LuoContentStatus.Published)
                        reason = english ? "Scene unavailable." : "关卡场景未配置。";
                    if (status != null) status.text = StatusLabel(level, reason, english);
                    var image = card.GetComponent<Image>();
                    if (image != null)
                    {
                        var templateImage = cardTemplate.GetComponent<Image>();
                        var legacyPreview = templateImage != null ? templateImage.sprite : null;
                        image.sprite = hasPreview ? level.previewImage : legacyPreview;
                        image.material = null;
                        image.color = Color.white;
                    }
                    displayedCardButtons.Add(button);
                }
            }

            int indexToSelect = displayedLevels.FindIndex(x => string.Equals(x.stableId, selectedLevelId, StringComparison.OrdinalIgnoreCase));
            if (indexToSelect < 0 && displayedLevels.Count > 0) indexToSelect = 0;
            selectedCardIndex = -1;
            if (indexToSelect >= 0) SelectCard(indexToSelect, selectLevel, english, true, false);
            else ShowNoSelection(english);

            if (favoriteButton != null)
            {
                favoriteButton.onClick.RemoveListener(ToggleFavorite);
                favoriteButton.onClick.AddListener(ToggleFavorite);
            }
        }

        private LuoLevelDefinition SelectedLevel => selectedCardIndex >= 0 && selectedCardIndex < displayedLevels.Count
            ? displayedLevels[selectedCardIndex] : null;

        private void ClearLegacyPanels()
        {
            if (legacySnap == null || legacySnap.Content == null) return;

            legacySnap.Clear();
            legacySnap.StartingPanel = 0;
        }

        private void SelectCard(int index, Action<string> selectLevel, bool english, bool animateScroll = true, bool sendSelection = true)
        {
            if (index < 0 || index >= displayedLevels.Count) { ShowNoSelection(english); return; }
            selectedCardIndex = index;
            var level = displayedLevels[index];
            if (cardCounter != null) cardCounter.text = $"{index + 1:00} / {displayedLevels.Count:00}";
            for (int cardIndex = 0; cardIndex < displayedCardButtons.Count; cardIndex++)
                SetButtonSelected(displayedCardButtons[cardIndex], cardIndex == index);
            if (sendSelection) selectLevel?.Invoke(level.stableId);
            UpdateSelectedLevel(level, english);
            if (previousCardButton != null) previousCardButton.interactable = index > 0;
            if (nextCardButton != null) nextCardButton.interactable = index < displayedLevels.Count - 1;
            if (animateScroll && legacySnap != null && legacySnap.NumberOfPanels > index)
            {
                ignoreScrollCallback = true;
                legacySnap.GoToPanel(index);
                ignoreScrollCallback = false;
            }
        }

        private void MoveCard(int amount)
        {
            if (displayedLevels.Count == 0) return;
            int target = Mathf.Clamp(selectedCardIndex + amount, 0, displayedLevels.Count - 1);
            if (target == selectedCardIndex) return;
            SelectCard(target, id => owner?.MenuSelectLevel(id), services?.Settings?.Global?.english == true);
        }

        private void OnLegacyPanelSelected(int index)
        {
            if (ignoreScrollCallback || index < 0 || index >= displayedLevels.Count || index == selectedCardIndex) return;
            SelectCard(index, id => owner?.MenuSelectLevel(id), services?.Settings?.Global?.english == true, false);
        }

        private void OnDestroy()
        {
            RestoreBackgroundVfxRates();
            if (legacySnap != null) legacySnap.PanelSelected -= OnLegacyPanelSelected;
        }

        private void UpdateSelectedLevel(LuoLevelDefinition level, bool english)
        {
            if (level == null || services?.Catalog == null)
            {
                ShowNoSelection(english);
                return;
            }
            var chapter = services.Catalog.FindChapter(owner?.SelectedChapterId);
            if (detailChapter != null) detailChapter.text = chapter != null ? $"{chapter.displayNumber}  {chapter.GetName(english)}" : string.Empty;
            if (detailNumber != null) detailNumber.text = level.displayNumber;
            if (detailTitle != null) detailTitle.text = level.GetName(english);
            bool available = services.Catalog.IsPublishedAndUnlocked(level, services.Progress, out string reason, english) && !string.IsNullOrWhiteSpace(level.scenePath);
            if (!available && string.IsNullOrWhiteSpace(reason) && level.status == LuoContentStatus.Published)
                reason = english ? "Scene unavailable." : "关卡场景未配置。";
            if (detailStatus != null) detailStatus.text = StatusLabel(level, reason, english);
            if (detailDescription != null) detailDescription.text = level.GetDescription(english);
            var record = services.Progress.GetLevel(level.stableId);
            string best = record != null && record.bestTimeSeconds >= 0f ? FormatDuration(record.bestTimeSeconds) : (english ? "No time yet" : "暂无成绩");
            if (detailProgress != null) detailProgress.text = $"{(english ? "Best" : "最佳成绩")}  {best}   ·   {(english ? "Attempts" : "尝试次数")}  {record?.attempts ?? 0}";
            string prerequisites = (level.prerequisiteIds ?? Array.Empty<string>()).Length == 0
                ? (english ? "No prerequisites" : "无前置条件")
                : (english ? "Requires " : "前置条件 ") + string.Join(", ", level.prerequisiteIds);
            if (detailRequirements != null) detailRequirements.text = prerequisites;
            bool favorite = services.Progress.IsFavorite(level.stableId);
            SetLabel(detailFavoriteLabel, favorite ? (english ? "SAVED" : "已收藏") : (english ? "SAVE" : "收藏关卡"));
            if (startLevelButton != null) startLevelButton.interactable = available;
            if (levelSettingsButton != null) levelSettingsButton.interactable = available;
        }

        private void ShowNoSelection(bool english)
        {
            if (detailChapter != null) detailChapter.text = string.Empty;
            if (detailNumber != null) detailNumber.text = string.Empty;
            if (detailTitle != null) detailTitle.text = english ? "Select a level" : "选择关卡";
            if (detailStatus != null) detailStatus.text = string.Empty;
            if (detailDescription != null) detailDescription.text = english ? "Level details will appear here." : "关卡介绍会显示在这里。";
            if (detailProgress != null) detailProgress.text = string.Empty;
            if (detailRequirements != null) detailRequirements.text = string.Empty;
            if (detailFavoriteLabel != null) detailFavoriteLabel.text = english ? "SAVE" : "收藏关卡";
            if (startLevelButton != null) startLevelButton.interactable = false;
            if (levelSettingsButton != null) levelSettingsButton.interactable = false;
            if (favoriteButton != null) favoriteButton.interactable = false;
            if (cardCounter != null) cardCounter.text = displayedLevels.Count == 0 ? "00 / 00" : $"00 / {displayedLevels.Count:00}";
            if (previousCardButton != null) previousCardButton.interactable = false;
            if (nextCardButton != null) nextCardButton.interactable = false;
        }

        private void ToggleFavorite()
        {
            if (SelectedLevel == null || services?.Progress == null) return;
            services.Progress.ToggleFavorite(SelectedLevel.stableId);
            UpdateSelectedLevel(SelectedLevel, services.Settings?.Global?.english == true);
        }

        private string StatusLabel(LuoLevelDefinition level, string reason, bool english)
        {
            if (level == null) return string.Empty;
            if (level.status == LuoContentStatus.Unpublished)
                return english ? "UNPUBLISHED · Not published yet." : "未发布 · 尚未发布。";
            if (level.status == LuoContentStatus.Development)
                return english ? "IN DEVELOPMENT · In development." : "开发中 · 内容仍在制作。";
            if (!string.IsNullOrWhiteSpace(reason)) return reason;
            if (services?.Progress.IsContentComplete(level.stableId) == true) return english ? "COMPLETED" : "已完成";
            var progress = services?.Progress.GetLevel(level.stableId);
            if (progress?.status == LuoProgressStatus.InProgress) return english ? "IN PROGRESS" : "进行中";
            return english ? "READY" : "可开始";
        }

        private static string FormatDuration(float seconds)
        {
            int minutes = Mathf.FloorToInt(Mathf.Max(0f, seconds) / 60f);
            return $"{minutes:00}:{Mathf.Max(0f, seconds) - minutes * 60f:00.000}";
        }

        private static void AddClick(Button button, Action action)
        {
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => action?.Invoke());
        }

        private static TMP_Text FindLabel(Button button) => button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
        private static void SetLabel(TMP_Text label, string value) { if (label != null) label.text = value ?? string.Empty; }

        private GameObject FindObject(string path) => transform.Find(path)?.gameObject;
        private Button FindButton(string path) => transform.Find(path)?.GetComponent<Button>();
        private RectTransform FindRect(string path) => transform.Find(path) as RectTransform;
        private TMP_Text FindText(string path) => transform.Find(path)?.GetComponent<TMP_Text>();
        private T FindComponent<T>(string path) where T : Component => transform.Find(path)?.GetComponent<T>();
        private static TMP_Text FindText(Transform root, string name) => root != null ? root.Find(name)?.GetComponent<TMP_Text>() : null;

        private static void SetButtonSelected(Button button, bool selected)
        {
            if (button == null) return;
            var outline = button.GetComponent<UnityEngine.UI.Outline>();
            if (outline != null)
            {
                outline.effectColor = selected ? new Color(0.25f, 0.88f, 0.78f, 1f) : Color.clear;
                outline.effectDistance = selected ? new Vector2(5f, -5f) : Vector2.zero;
            }
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.88f, 0.96f, 0.96f, 1f);
            colors.pressedColor = new Color(0.72f, 0.86f, 0.87f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;
        }
    }
}
