using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using DanielLochner.Assets.SimpleScrollSnap;
using UnityEngine;
using UnityEngine.UI;

namespace LUO.GameFramework
{
    public sealed class LuoMenuPrefabView : MonoBehaviour
    {
        public enum ViewPage { Hidden, Home, Chapters, Settings }

        [Header("Pages")]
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
        [SerializeField] private SimpleScrollSnap legacySnap;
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

        private LuoGameUI owner;
        private LuoGameServices services;
        private readonly List<LuoLevelDefinition> displayedLevels = new List<LuoLevelDefinition>();
        private readonly List<Button> displayedCardButtons = new List<Button>();
        private int selectedCardIndex = -1;
        private bool ignoreScrollCallback;
        private bool initialized;

        private void Awake() => ResolveReferences();

        private void ResolveReferences()
        {
            homePage ??= FindObject("HomePage");
            chaptersPage ??= FindObject("ChaptersPage");
            settingsPage ??= FindObject("SettingsPage");

            continueButton ??= FindButton("HomePage/ContinueButton");
            chaptersButton ??= FindButton("HomePage/ChaptersButton");
            atlasButton ??= FindButton("HomePage/AtlasButton");
            recordsButton ??= FindButton("HomePage/RecordsButton");
            settingsButton ??= FindButton("HomePage/SettingsButton");
            aboutButton ??= FindButton("HomePage/AboutButton");
            quitButton ??= FindButton("HomePage/QuitButton");
            homeContinueLabel ??= FindLabel(continueButton);
            homeChapterLabel ??= FindLabel(chaptersButton);
            homeAtlasLabel ??= FindLabel(atlasButton);
            homeRecordsLabel ??= FindLabel(recordsButton);
            homeSettingsLabel ??= FindLabel(settingsButton);
            homeAboutLabel ??= FindLabel(aboutButton);
            homeQuitLabel ??= FindLabel(quitButton);
            chapterBackButton ??= FindButton("ChaptersPage/LegacyLevelScroll/BackButton");
            categoryDropdown ??= FindComponent<Dropdown>("ChaptersPage/CategoryDropdown/Bool Toggle/Dropdown");
            chapterDropdown ??= FindComponent<Dropdown>("ChaptersPage/ChapterDropdown/Bool Toggle/Dropdown");
            legacySnap ??= FindComponent<SimpleScrollSnap>("ChaptersPage/LegacyLevelScroll/Scroll-Snap");
            cardTemplate ??= FindObject("ChaptersPage/Templates/LevelCardTemplate");
            previousCardButton ??= FindButton("ChaptersPage/LegacyLevelScroll/PreviousButton");
            nextCardButton ??= FindButton("ChaptersPage/LegacyLevelScroll/NextButton");
            cardCounter ??= FindText("ChaptersPage/ChapterTitle");
            detailChapter ??= FindText("ChaptersPage/LevelInfo/ChapterName");
            detailNumber ??= FindText("ChaptersPage/LevelInfo/LevelNumber");
            detailTitle ??= FindText("ChaptersPage/LevelInfo/LevelTitle");
            detailStatus ??= FindText("ChaptersPage/LevelInfo/LevelStatus");
            detailDescription ??= FindText("ChaptersPage/LevelInfo/LevelDescription");
            detailProgress ??= FindText("ChaptersPage/LevelInfo/LevelProgress");
            detailRequirements ??= FindText("ChaptersPage/LevelInfo/LevelRequirements");
            favoriteButton ??= FindButton("ChaptersPage/LevelInfo/FavoriteButton");
            detailFavoriteLabel ??= FindLabel(favoriteButton);
            levelSettingsButton ??= FindButton("ChaptersPage/LevelInfo/EntrySettingsButton");
            startLevelButton ??= FindButton("ChaptersPage/StartButton");
            chapterEmptyText ??= FindText("ChaptersPage/EmptyMessage");

            legacySettingsPanel ??= settingsPage != null ? settingsPage.GetComponent<LuoLegacySettingsPanel>() : null;
        }

        public void Initialize(LuoGameUI gameUI)
        {
            ResolveReferences();
            owner = gameUI;
            services = LuoGameServices.Instance;
            if (initialized) return;
            initialized = true;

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
            if (legacySnap != null) legacySnap.OnPanelSelected.AddListener(OnLegacyPanelSelected);
            legacySettingsPanel?.Initialize(gameUI);
            SetPage(ViewPage.Hidden);
        }

        public void SetPage(ViewPage viewPage)
        {
            if (homePage != null) homePage.SetActive(viewPage == ViewPage.Home);
            if (chaptersPage != null) chaptersPage.SetActive(viewPage == ViewPage.Chapters);
            if (settingsPage != null) settingsPage.SetActive(viewPage == ViewPage.Settings);
            if (viewPage != ViewPage.Hidden) gameObject.SetActive(true);
            else gameObject.SetActive(false);
            if (viewPage == ViewPage.Settings) legacySettingsPanel?.Refresh();
        }

        public void SetInputAllowed(bool allowed)
        {
            var group = GetComponent<CanvasGroup>();
            if (group == null) return;
            group.interactable = allowed;
            group.blocksRaycasts = allowed;
        }

        public void RefreshLegacySettings() => legacySettingsPanel?.Refresh();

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

            bool canContinue = services != null && !string.IsNullOrWhiteSpace(services.Progress?.LastLevelId) &&
                               services.Catalog?.FindLevel(services.Progress.LastLevelId) != null;
            if (continueButton != null) continueButton.interactable = canContinue;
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

            if (legacySnap != null)
                while (legacySnap.NumberOfPanels > 0) legacySnap.Remove(legacySnap.NumberOfPanels - 1);

            if (cardTemplate != null && legacySnap != null && legacySnap.Content != null)
            {
                bool active = cardTemplate.activeSelf;
                cardTemplate.SetActive(true);
                for (int index = 0; index < displayedLevels.Count; index++)
                {
                    int cardIndex = index;
                    var level = displayedLevels[index];
                    legacySnap.Add(cardTemplate, index);
                    var card = legacySnap.Content.GetChild(index).gameObject;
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
                    bool available = services.Catalog.IsPublishedAndUnlocked(level, services.Progress, out string reason, english) && !string.IsNullOrWhiteSpace(level.scenePath);
                    if (!available && string.IsNullOrWhiteSpace(reason) && level.status == LuoContentStatus.Published)
                        reason = english ? "Scene unavailable." : "关卡场景未配置。";
                    if (status != null) status.text = StatusLabel(level, reason, english);
                    var image = card.GetComponent<Image>();
                    if (image != null)
                    {
                        image.sprite = level.previewImage;
                        image.color = level.previewImage != null ? Color.white : new Color(0.035f, 0.065f, 0.085f, 1f);
                    }
                    displayedCardButtons.Add(button);
                }
                cardTemplate.SetActive(active);
            }

            int indexToSelect = displayedLevels.FindIndex(x => string.Equals(x.stableId, selectedLevelId, StringComparison.OrdinalIgnoreCase));
            if (indexToSelect < 0 && displayedLevels.Count > 0) indexToSelect = 0;
            selectedCardIndex = -1;
            if (indexToSelect >= 0) SelectCard(indexToSelect, selectLevel, english, true, false);
            else ShowNoSelection(english);

            if (cardCounter != null) cardCounter.text = chapter != null
                ? $"{chapter.displayNumber}  {chapter.GetName(english)}"
                : (english ? "Select a chapter" : "选择章节");

            if (favoriteButton != null)
            {
                favoriteButton.onClick.RemoveListener(ToggleFavorite);
                favoriteButton.onClick.AddListener(ToggleFavorite);
            }
        }

        private LuoLevelDefinition SelectedLevel => selectedCardIndex >= 0 && selectedCardIndex < displayedLevels.Count
            ? displayedLevels[selectedCardIndex] : null;

        private void SelectCard(int index, Action<string> selectLevel, bool english, bool animateScroll = true, bool sendSelection = true)
        {
            if (index < 0 || index >= displayedLevels.Count) { ShowNoSelection(english); return; }
            selectedCardIndex = index;
            var level = displayedLevels[index];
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
            if (level.status == LuoContentStatus.Unpublished) return english ? "UNPUBLISHED" : "未发布";
            if (level.status == LuoContentStatus.Development) return english ? "IN DEVELOPMENT" : "开发中";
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
            var image = button.targetGraphic as Image;
            if (image != null) image.color = selected ? new Color(0.16f, 0.49f, 0.47f, 0.92f) : new Color(0.07f, 0.13f, 0.18f, 0.86f);
            var colors = button.colors;
            colors.normalColor = selected ? new Color(0.16f, 0.49f, 0.47f, 0.92f) : new Color(0.07f, 0.13f, 0.18f, 0.86f);
            colors.highlightedColor = new Color(0.28f, 0.77f, 0.69f, 0.95f);
            colors.pressedColor = new Color(0.12f, 0.35f, 0.35f, 0.96f);
            button.colors = colors;
        }
    }
}
