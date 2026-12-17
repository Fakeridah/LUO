using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LUO.GameFramework
{
    public sealed class LuoLegacyUtilityPanel : MonoBehaviour
    {
        public enum Page { Hidden, Atlas, Records }
        private enum AtlasFilter { All, Recent, Favorites, Unfinished }
        private enum RecordFilter { Recent, All, Favorites }
        private enum RecordStatusFilter { All, Completed, InProgress }

        [Header("Page roots")]
        [SerializeField] private GameObject atlasPageRoot;
        [SerializeField] private GameObject recordsPageRoot;

        [Header("Atlas controls")]
        [SerializeField] private Button atlasBackButton;
        [SerializeField] private Button[] atlasFilterButtons = Array.Empty<Button>();
        [SerializeField] private Dropdown atlasCategoryDropdown;
        [SerializeField] private Text atlasCategoryLabel;
        [SerializeField] private TMP_InputField atlasSearchInput;
        [SerializeField] private ScrollRect atlasScrollRect;
        [SerializeField] private RectTransform atlasRowsRoot;
        [SerializeField] private GameObject atlasRowTemplate;
        [SerializeField] private TMP_Text atlasEmptyText;
        [SerializeField] private TMP_Text atlasDetailNumber;
        [SerializeField] private TMP_Text atlasDetailTitle;
        [SerializeField] private TMP_Text atlasDetailStatus;
        [SerializeField] private TMP_Text atlasDetailDescription;
        [SerializeField] private TMP_Text atlasDetailProgress;
        [SerializeField] private Image atlasDetailImage;
        [SerializeField] private Dropdown atlasRelatedContentDropdown;
        [SerializeField] private Text atlasRelatedContentLabel;
        [SerializeField] private Button atlasFavoriteButton;
        [SerializeField] private Button atlasOpenButton;

        [Header("Records controls")]
        [SerializeField] private Button recordsBackButton;
        [SerializeField] private Button[] recordFilterButtons = Array.Empty<Button>();
        [SerializeField] private Dropdown recordsCategoryDropdown;
        [SerializeField] private Text recordsCategoryLabel;
        [SerializeField] private Dropdown recordsChapterDropdown;
        [SerializeField] private Text recordsChapterLabel;
        [SerializeField] private Dropdown recordsStatusDropdown;
        [SerializeField] private Text recordsStatusLabel;
        [SerializeField] private ScrollRect recordsScrollRect;
        [SerializeField] private RectTransform recordsRowsRoot;
        [SerializeField] private GameObject recordsRowTemplate;
        [SerializeField] private TMP_Text recordsSummaryText;
        [SerializeField] private TMP_Text recordsEmptyText;
        [SerializeField] private TMP_Text recordsDetailTitle;
        [SerializeField] private TMP_Text recordsDetailStatus;
        [SerializeField] private TMP_Text recordsDetailBest;
        [SerializeField] private TMP_Text recordsDetailLast;
        [SerializeField] private TMP_Text recordsDetailAttempts;
        [SerializeField] private TMP_Text recordsDetailCheckpoints;
        [SerializeField] private Button recordsOpenButton;

        private LuoGameUI owner;
        private LuoGameServices services;
        private readonly List<GameObject> atlasRowPool = new List<GameObject>();
        private readonly List<GameObject> recordsRowPool = new List<GameObject>();
        private Page activePage;
        private AtlasFilter atlasFilter;
        private RecordFilter recordFilter;
        private string atlasSearch = string.Empty;
        private string selectedAtlasLevelId;
        private string selectedAtlasEntryId;
        private string selectedAtlasCategoryId = string.Empty;
        private readonly List<AtlasRelatedTarget> atlasRelatedTargets = new List<AtlasRelatedTarget>();
        private int selectedAtlasRelatedIndex;
        private string selectedRecordLevelId;
        private string selectedRecordCategoryId = string.Empty;
        private string selectedRecordChapterId = string.Empty;
        private RecordStatusFilter recordStatusFilter;
        private float atlasScrollPosition = 1f;
        private float recordsScrollPosition = 1f;
        private bool initialized;

        internal void SetDataSource(LuoGameUI gameUI, LuoGameServices gameServices)
        {
            owner = gameUI;
            services = gameServices;
        }

        public void Initialize(LuoGameUI gameUI, LuoGameServices gameServices)
        {
            owner = gameUI;
            services = gameServices;
            if (initialized) return;
            initialized = true;

            if (atlasBackButton != null) atlasBackButton.onClick.AddListener(() => owner?.MenuBack());
            if (recordsBackButton != null) recordsBackButton.onClick.AddListener(() => owner?.MenuBack());
            BindAtlasFilters();
            BindRecordFilters();
            if (atlasCategoryDropdown != null) atlasCategoryDropdown.onValueChanged.AddListener(SetAtlasCategory);
            if (atlasRelatedContentDropdown != null) atlasRelatedContentDropdown.onValueChanged.AddListener(index => selectedAtlasRelatedIndex = index);
            if (atlasSearchInput != null) atlasSearchInput.onValueChanged.AddListener(SetAtlasSearch);
            if (atlasFavoriteButton != null) atlasFavoriteButton.onClick.AddListener(ToggleSelectedAtlasFavorite);
            if (atlasOpenButton != null) atlasOpenButton.onClick.AddListener(OpenSelectedAtlasLevel);
            if (recordsOpenButton != null) recordsOpenButton.onClick.AddListener(OpenSelectedRecordLevel);
            if (recordsCategoryDropdown != null)
            {
                recordsCategoryDropdown.onValueChanged.RemoveAllListeners();
                recordsCategoryDropdown.onValueChanged.AddListener(SetRecordCategory);
            }
            if (recordsChapterDropdown != null)
            {
                recordsChapterDropdown.onValueChanged.RemoveAllListeners();
                recordsChapterDropdown.onValueChanged.AddListener(SetRecordChapter);
            }
            if (recordsStatusDropdown != null)
            {
                recordsStatusDropdown.onValueChanged.RemoveAllListeners();
                recordsStatusDropdown.onValueChanged.AddListener(SetRecordStatus);
            }
        }

        public void SetPage(Page page)
        {
            activePage = page;
            if (atlasPageRoot != null) atlasPageRoot.SetActive(page == Page.Atlas);
            if (recordsPageRoot != null) recordsPageRoot.SetActive(page == Page.Records);
            services = LuoGameServices.Instance;

            if (page == Page.Atlas)
            {
                if (atlasSearchInput != null) atlasSearchInput.SetTextWithoutNotify(atlasSearch);
                RefreshAtlasCategories();
                RefreshAtlas();
            }
            else if (page == Page.Records) RefreshRecords();
        }

        private void BindAtlasFilters()
        {
            for (int i = 0; i < atlasFilterButtons.Length; i++)
            {
                int index = i;
                if (atlasFilterButtons[i] == null) continue;
                atlasFilterButtons[i].onClick.RemoveAllListeners();
                atlasFilterButtons[i].onClick.AddListener(() =>
                {
                    if (index >= 0 && index < Enum.GetValues(typeof(AtlasFilter)).Length)
                        atlasFilter = (AtlasFilter)index;
                    selectedAtlasLevelId = null;
                    selectedAtlasEntryId = null;
                    RefreshAtlas();
                });
            }
        }

        private void BindRecordFilters()
        {
            for (int i = 0; i < recordFilterButtons.Length; i++)
            {
                int index = i;
                if (recordFilterButtons[i] == null) continue;
                recordFilterButtons[i].onClick.RemoveAllListeners();
                recordFilterButtons[i].onClick.AddListener(() =>
                {
                    if (index >= 0 && index < Enum.GetValues(typeof(RecordFilter)).Length)
                        recordFilter = (RecordFilter)index;
                    recordsScrollPosition = 1f;
                    RefreshRecords();
                });
            }
        }

        private void SetRecordCategory(int index)
        {
            var categories = (services?.Catalog?.categories ?? Array.Empty<LuoCategoryDefinition>())
                .Where(category => category != null).OrderBy(category => category.sortOrder).ToList();
            selectedRecordCategoryId = index > 0 && index - 1 < categories.Count
                ? categories[index - 1].stableId : string.Empty;
            selectedRecordChapterId = string.Empty;
            recordsScrollPosition = 1f;
            RefreshRecords();
        }

        private void SetRecordChapter(int index)
        {
            var chapters = GetRecordChapters();
            selectedRecordChapterId = index > 0 && index - 1 < chapters.Count
                ? chapters[index - 1].stableId : string.Empty;
            recordsScrollPosition = 1f;
            RefreshRecords();
        }

        private void SetRecordStatus(int index)
        {
            if (index >= 0 && index < Enum.GetValues(typeof(RecordStatusFilter)).Length)
                recordStatusFilter = (RecordStatusFilter)index;
            recordsScrollPosition = 1f;
            RefreshRecords();
        }

        private List<LuoChapterDefinition> GetRecordChapters()
        {
            var categories = (services?.Catalog?.categories ?? Array.Empty<LuoCategoryDefinition>())
                .Where(category => category != null &&
                    (string.IsNullOrEmpty(selectedRecordCategoryId) || IdEquals(category.stableId, selectedRecordCategoryId)))
                .OrderBy(category => category.sortOrder);
            return categories.SelectMany(category => (category.chapters ?? Array.Empty<LuoChapterDefinition>())
                    .Where(chapter => chapter != null))
                .OrderBy(chapter => chapter.sortOrder)
                .ThenBy(chapter => chapter.stableId, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private void RefreshRecordFilters(bool english)
        {
            SetText(recordsCategoryLabel, english ? "CATEGORY" : "分类");
            SetText(recordsChapterLabel, english ? "CHAPTER" : "章节");
            SetText(recordsStatusLabel, english ? "STATUS" : "状态");

            var categories = (services?.Catalog?.categories ?? Array.Empty<LuoCategoryDefinition>())
                .Where(category => category != null).OrderBy(category => category.sortOrder).ToList();
            if (!categories.Any(category => IdEquals(category.stableId, selectedRecordCategoryId)))
                selectedRecordCategoryId = string.Empty;
            SetDropdownOptions(recordsCategoryDropdown,
                new[] { english ? "ALL CATEGORIES" : "全部分类" }.Concat(categories.Select(category => category.GetName(english))).ToList(),
                string.IsNullOrEmpty(selectedRecordCategoryId) ? 0 : categories.FindIndex(category => IdEquals(category.stableId, selectedRecordCategoryId)) + 1);

            var chapters = GetRecordChapters();
            if (!chapters.Any(chapter => IdEquals(chapter.stableId, selectedRecordChapterId)))
                selectedRecordChapterId = string.Empty;
            SetDropdownOptions(recordsChapterDropdown,
                new[] { english ? "ALL CHAPTERS" : "全部章节" }.Concat(chapters.Select(chapter => chapter.GetName(english))).ToList(),
                string.IsNullOrEmpty(selectedRecordChapterId) ? 0 : chapters.FindIndex(chapter => IdEquals(chapter.stableId, selectedRecordChapterId)) + 1);

            SetDropdownOptions(recordsStatusDropdown, english
                ? new List<string> { "ALL STATUSES", "COMPLETED", "IN PROGRESS" }
                : new List<string> { "全部状态", "已完成", "进行中" }, (int)recordStatusFilter);
        }

        private static void SetDropdownOptions(Dropdown dropdown, List<string> options, int selectedIndex)
        {
            if (dropdown == null) return;
            dropdown.ClearOptions();
            dropdown.AddOptions(options ?? new List<string>());
            dropdown.SetValueWithoutNotify(options == null || options.Count == 0 ? 0 : Mathf.Clamp(selectedIndex, 0, options.Count - 1));
            dropdown.RefreshShownValue();
        }

        private void SetAtlasSearch(string value)
        {
            atlasSearch = value ?? string.Empty;
            selectedAtlasLevelId = null;
            selectedAtlasEntryId = null;
            if (atlasScrollRect != null) atlasScrollPosition = atlasScrollRect.verticalNormalizedPosition;
            RefreshAtlas();
        }

        private void SetAtlasCategory(int index)
        {
            var categories = GetAtlasCategories();
            selectedAtlasCategoryId = index > 0 && index - 1 < categories.Count
                ? categories[index - 1].stableId
                : string.Empty;
            selectedAtlasLevelId = null;
            selectedAtlasEntryId = null;
            if (atlasScrollRect != null) atlasScrollPosition = 1f;
            RefreshAtlas();
        }

        private List<LuoAtlasCategoryDefinition> GetAtlasCategories()
        {
            var categories = new Dictionary<string, LuoAtlasCategoryDefinition>(StringComparer.OrdinalIgnoreCase);
            foreach (var category in services?.AtlasCatalog?.GetCategories() ?? Enumerable.Empty<LuoAtlasCategoryDefinition>())
                if (category != null && !string.IsNullOrWhiteSpace(category.stableId)) categories[category.stableId] = category;
            foreach (var category in services?.Catalog?.categories ?? Array.Empty<LuoCategoryDefinition>())
            {
                if (category == null || string.IsNullOrWhiteSpace(category.stableId) || categories.ContainsKey(category.stableId)) continue;
                categories.Add(category.stableId, new LuoAtlasCategoryDefinition
                {
                    stableId = category.stableId,
                    nameZh = category.nameZh,
                    nameEn = category.nameEn,
                    sortOrder = category.sortOrder
                });
            }
            return categories.Values.OrderBy(category => category.sortOrder)
                .ThenBy(category => category.stableId, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private void RefreshAtlasCategories()
        {
            bool english = services?.Settings?.Global?.english == true;
            SetText(atlasCategoryLabel, english ? "CATEGORY" : "分类");
            SetText(atlasRelatedContentLabel, english ? "RELATED CONTENT" : "关联内容");
            if (atlasCategoryDropdown == null) return;
            var categories = GetAtlasCategories();
            var options = new List<string> { english ? "ALL CATEGORIES" : "全部分类" };
            options.AddRange(categories.Select(category => category.GetName(english)));
            atlasCategoryDropdown.ClearOptions();
            atlasCategoryDropdown.AddOptions(options);
            int selectedIndex = string.IsNullOrEmpty(selectedAtlasCategoryId)
                ? 0
                : categories.FindIndex(category => IdEquals(category.stableId, selectedAtlasCategoryId)) + 1;
            if (selectedIndex < 0 || selectedIndex >= options.Count) selectedIndex = 0;
            if (selectedIndex == 0) selectedAtlasCategoryId = string.Empty;
            atlasCategoryDropdown.SetValueWithoutNotify(selectedIndex);
            atlasCategoryDropdown.RefreshShownValue();
        }

        private void RefreshAtlas()
        {
            if (activePage != Page.Atlas || services?.Catalog == null || atlasRowsRoot == null) return;
            bool english = services.Settings?.Global?.english == true;
            var rows = GetAtlasRows();
            IEnumerable<AtlasItem> query = rows;
            switch (atlasFilter)
            {
                case AtlasFilter.Recent:
                    query = query.Where(row => row.LastViewedTicks > 0).OrderByDescending(row => row.LastViewedTicks);
                    break;
                case AtlasFilter.Favorites:
                    query = query.Where(row => row.Entry != null
                        ? services.AtlasEntryState?.IsFavorite(row.Entry.entryId) == true
                        : services.Progress.IsFavorite(row.Level.stableId));
                    break;
                case AtlasFilter.Unfinished:
                    query = query.Where(row => row.Entry != null
                        ? services.AtlasEntryState?.IsRead(row.Entry.entryId) != true
                        : services.Progress.GetLevel(row.Level.stableId)?.status != LuoProgressStatus.Completed);
                    break;
            }
            if (!string.IsNullOrEmpty(selectedAtlasCategoryId))
                query = query.Where(row => IdEquals(row.CategoryId, selectedAtlasCategoryId));
            string search = atlasSearch.Trim();
            if (!string.IsNullOrEmpty(search))
                query = query.Where(row => Matches(row, search));

            var results = query.OrderBy(row => row.CategorySortOrder)
                .ThenBy(row => row.Number, StringComparer.OrdinalIgnoreCase).ToList();
            if (atlasFilter == AtlasFilter.Recent)
                results = results.OrderByDescending(row => row.LastViewedTicks).ToList();
            bool selectedExists = rows.Any(row => row.IsSelected(selectedAtlasLevelId, selectedAtlasEntryId));
            if (!selectedExists || (string.IsNullOrWhiteSpace(selectedAtlasEntryId) && string.IsNullOrWhiteSpace(selectedAtlasLevelId)))
            {
                selectedAtlasLevelId = results.FirstOrDefault()?.Level?.stableId;
                selectedAtlasEntryId = results.FirstOrDefault()?.Entry?.entryId;
            }

            SetFilterLabels(atlasFilterButtons, new[]
            {
                english ? "ALL" : "全部", english ? "RECENT" : "最近",
                english ? "SAVED" : "收藏", english ? "UNFINISHED" : "未完成"
            }, (int)atlasFilter);

            for (int i = 0; i < atlasRowPool.Count; i++) atlasRowPool[i].SetActive(false);
            for (int i = 0; i < results.Count; i++)
            {
                var row = results[i];
                var card = GetPooledRow(atlasRowPool, i, atlasRowTemplate, atlasRowsRoot, "AtlasRow_" + row.StableId);
                var labels = card.GetComponentsInChildren<TMP_Text>(true);
                bool favorite = row.Entry != null
                    ? services.AtlasEntryState?.IsFavorite(row.Entry.entryId) == true
                    : services.Progress.IsFavorite(row.Level.stableId);
                string saved = favorite ? "  ★" : string.Empty;
                if (labels.Length > 0) labels[0].text = $"{row.Number}  {row.GetName(english)}{saved}";
                if (labels.Length > 1) labels[1].text = $"{GetAtlasCategoryName(row, english)}{GetAtlasChapterSuffix(row, english)}  ·  {row.Status}";
                var button = card.GetComponent<Button>();
                if (button != null)
                {
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(() =>
                    {
                        if (row.Entry != null)
                        {
                            selectedAtlasEntryId = row.Entry.entryId;
                            selectedAtlasLevelId = null;
                            if (IsAtlasEntryUnlocked(row.Entry, out _, english)) services.AtlasEntryState?.MarkViewed(row.Entry.entryId);
                        }
                        else
                        {
                            selectedAtlasLevelId = row.Level.stableId;
                            selectedAtlasEntryId = null;
                        }
                        RefreshAtlas();
                    });
                }
                card.SetActive(true);
            }

            if (atlasEmptyText != null)
            {
                atlasEmptyText.text = english ? "No matching catalog entries." : "没有匹配的目录条目。";
                atlasEmptyText.gameObject.SetActive(results.Count == 0);
            }
            RefreshAtlasDetail(english);
            if (atlasScrollRect != null) atlasScrollRect.verticalNormalizedPosition = atlasScrollPosition;
        }

        private void RefreshAtlasDetail(bool english)
        {
            var item = GetAtlasRows().FirstOrDefault(row => row.IsSelected(selectedAtlasLevelId, selectedAtlasEntryId));
            atlasRelatedTargets.Clear();
            selectedAtlasRelatedIndex = 0;
            if (item == null)
            {
                SetText(atlasDetailNumber, string.Empty);
                SetText(atlasDetailTitle, english ? "Select an entry" : "选择一个条目");
                SetText(atlasDetailStatus, string.Empty);
                SetText(atlasDetailDescription, english ? "Entry details will appear here." : "技术条目详情会显示在这里。");
                SetText(atlasDetailProgress, string.Empty);
                if (atlasDetailImage != null) { atlasDetailImage.sprite = null; atlasDetailImage.enabled = false; }
                SetRelatedContentOptions(english);
                SetButtonLabel(atlasFavoriteButton, english ? "SAVE" : "收藏");
                SetButtonLabel(atlasOpenButton, english ? "OPEN RELATED" : "打开关联内容");
                if (atlasFavoriteButton != null) atlasFavoriteButton.interactable = false;
                if (atlasOpenButton != null) atlasOpenButton.interactable = false;
                return;
            }

            if (item.Entry != null)
            {
                var entry = item.Entry;
                bool unlocked = IsAtlasEntryUnlocked(entry, out string reason, english);
                var state = services.AtlasEntryState?.Get(entry.entryId);
                SetText(atlasDetailNumber, entry.indexNumber);
                SetText(atlasDetailTitle, entry.GetName(english));
                SetText(atlasDetailStatus, !unlocked ? (english ? "LOCKED · " : "未解锁 · ") + reason
                    : (state?.isRead == true ? (english ? "READ" : "已读") : (english ? "UNREAD" : "未读")) +
                      (state?.isFavorite == true ? (english ? "  ·  FAVORITE" : "  ·  已收藏") : string.Empty));
                SetText(atlasDetailDescription, unlocked ? FormatAtlasArticle(entry, english) : reason);
                SetText(atlasDetailProgress, $"{(english ? "Related items" : "关联内容")}: {(entry.relatedLevelIds?.Length ?? 0) + (entry.relatedEntryIds?.Length ?? 0)}    {(english ? "Last viewed" : "最近查看")}: {FormatDate(state?.lastViewedUtcTicks ?? 0L, english)}");
                SetButtonLabel(atlasOpenButton, english ? "OPEN RELATED" : "打开关联内容");
                if (atlasDetailImage != null)
                {
                    atlasDetailImage.sprite = entry.illustration;
                    atlasDetailImage.enabled = entry.illustration != null;
                }
                if (atlasFavoriteButton != null)
                {
                    SetButtonLabel(atlasFavoriteButton, state?.isFavorite == true ? (english ? "SAVED ★" : "已收藏 ★") : (english ? "SAVE" : "收藏"));
                    atlasFavoriteButton.interactable = unlocked;
                }
                foreach (string levelId in entry.relatedLevelIds ?? Array.Empty<string>())
                {
                    var level = services.Catalog.FindLevel(levelId);
                    if (level != null) atlasRelatedTargets.Add(new AtlasRelatedTarget(levelId, null, $"{level.displayNumber}  {level.GetName(english)}"));
                }
                foreach (string entryId in entry.relatedEntryIds ?? Array.Empty<string>())
                {
                    var related = services.AtlasCatalog?.FindEntry(entryId);
                    if (related != null) atlasRelatedTargets.Add(new AtlasRelatedTarget(null, entryId, $"{related.indexNumber}  {related.GetName(english)}"));
                }
            }
            else
            {
                var level = item.Level;
                SetText(atlasDetailNumber, $"{item.CategoryNumber}  /  {item.ChapterNumber}  /  {level.displayNumber}");
                SetText(atlasDetailTitle, level.GetName(english));
                SetText(atlasDetailStatus, ProgressStatus(level, english));
                string description = level.GetDescription(english);
                string notes = level.GetTechnicalNotes(english);
                SetText(atlasDetailDescription, string.IsNullOrWhiteSpace(notes) ? description : description + "\n\n" + notes);
                var record = services.Progress.GetLevel(level.stableId);
                SetText(atlasDetailProgress, $"{(english ? "Best" : "最佳成绩")}: {FormatDuration(record?.bestTimeSeconds ?? -1f)}    {(english ? "Attempts" : "尝试次数")}: {record?.attempts ?? 0}");
                SetButtonLabel(atlasOpenButton, english ? "OPEN LEVEL" : "打开关卡");
                if (atlasDetailImage != null)
                {
                    atlasDetailImage.sprite = level.previewImage;
                    atlasDetailImage.enabled = level.previewImage != null;
                }
                if (atlasFavoriteButton != null)
                {
                    SetButtonLabel(atlasFavoriteButton, services.Progress.IsFavorite(level.stableId) ? (english ? "SAVED ★" : "已收藏 ★") : (english ? "SAVE" : "收藏"));
                    atlasFavoriteButton.interactable = true;
                }
                atlasRelatedTargets.Add(new AtlasRelatedTarget(level.stableId, null, $"{level.displayNumber}  {level.GetName(english)}"));
            }
            SetRelatedContentOptions(english);
            if (atlasOpenButton != null) atlasOpenButton.interactable = atlasRelatedTargets.Count > 0 &&
                (item.Entry == null || IsAtlasEntryUnlocked(item.Entry, out _, english));
        }

        private void OpenSelectedAtlasLevel()
        {
            if (atlasRelatedTargets.Count == 0) return;
            int index = Mathf.Clamp(selectedAtlasRelatedIndex, 0, atlasRelatedTargets.Count - 1);
            var target = atlasRelatedTargets[index];
            if (!string.IsNullOrWhiteSpace(target.levelId)) owner?.MenuNavigateToLevel(target.levelId);
            else if (!string.IsNullOrWhiteSpace(target.entryId))
            {
                selectedAtlasEntryId = target.entryId;
                selectedAtlasLevelId = null;
                services.AtlasEntryState?.MarkViewed(target.entryId);
                RefreshAtlas();
            }
        }

        private void ToggleSelectedAtlasFavorite()
        {
            if (!string.IsNullOrWhiteSpace(selectedAtlasEntryId)) services?.AtlasEntryState?.ToggleFavorite(selectedAtlasEntryId);
            else if (!string.IsNullOrWhiteSpace(selectedAtlasLevelId)) services?.Progress?.ToggleFavorite(selectedAtlasLevelId);
            RefreshAtlas();
        }

        private void SetRelatedContentOptions(bool english)
        {
            if (atlasRelatedContentDropdown == null) return;
            var labels = atlasRelatedTargets.Count > 0
                ? atlasRelatedTargets.Select(target => target.label).ToList()
                : new List<string> { english ? "No related content" : "暂无关联内容" };
            atlasRelatedContentDropdown.ClearOptions();
            atlasRelatedContentDropdown.AddOptions(labels);
            atlasRelatedContentDropdown.SetValueWithoutNotify(0);
            atlasRelatedContentDropdown.RefreshShownValue();
            atlasRelatedContentDropdown.interactable = atlasRelatedTargets.Count > 1;
        }

        internal bool IsAtlasEntryUnlocked(LuoAtlasEntry entry, out string reason, bool english)
        {
            reason = string.Empty;
            if (entry == null || !entry.visible)
            {
                reason = english ? "This entry is unavailable." : "该词条暂不可用。";
                return false;
            }
            foreach (string prerequisiteId in entry.prerequisiteLevelIds ?? Array.Empty<string>())
            {
                if (services?.Progress?.IsContentComplete(prerequisiteId) == true) continue;
                reason = english ? $"Complete prerequisite {prerequisiteId} first." : $"请先完成前置内容 {prerequisiteId}。";
                return false;
            }
            return true;
        }

        internal static string FormatAtlasArticle(LuoAtlasEntry entry, bool english)
        {
            var sections = new List<string>();
            AddArticleSection(sections, entry.GetSummary(english));
            AddArticleSection(sections, (english ? "Principle\n" : "原理\n") + entry.GetPrinciple(english));
            AddArticleSection(sections, (english ? "Key parameters\n" : "关键参数\n") + entry.GetKeyParameters(english));
            AddArticleSection(sections, (english ? "References\n" : "参考资料\n") + entry.GetReferences(english));
            if (entry.relatedTerms != null && entry.relatedTerms.Length > 0)
                AddArticleSection(sections, (english ? "Related terms\n" : "相关术语\n") + string.Join(" · ", entry.relatedTerms));
            return string.Join("\n\n", sections);
        }

        private static void AddArticleSection(List<string> sections, string text)
        {
            if (!string.IsNullOrWhiteSpace(text)) sections.Add(text.Trim());
        }

        private static void SetButtonLabel(Button button, string label)
        {
            var text = button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
            if (text != null) text.text = label ?? string.Empty;
        }

        private void RefreshRecords()
        {
            if (activePage != Page.Records || services?.Catalog == null || services.Progress == null || recordsRowsRoot == null) return;
            bool english = services.Settings?.Global?.english == true;
            RefreshRecordFilters(english);
            var allRecords = services.Progress.AllLevels
                .Where(record => record != null && !IsCatalogGroupingId(record.levelId)).ToList();
            IEnumerable<LuoLevelProgress> query = allRecords;
            switch (recordFilter)
            {
                case RecordFilter.Recent:
                    query = services.Progress.Recent.Select(services.Progress.GetLevel)
                        .Where(record => record != null && !IsCatalogGroupingId(record.levelId));
                    break;
                case RecordFilter.Favorites:
                    query = services.Progress.Favorites
                        .Select(id => services.Progress.GetLevel(id) ?? new LuoLevelProgress { levelId = id })
                        .Where(record => services.Catalog.FindLevel(record.levelId) != null);
                    break;
                default:
                    query = allRecords;
                    break;
            }
            query = query.Where(PassesRecordFilters);
            var results = query.OrderByDescending(record => record.lastPlayedUtcTicks).ToList();
            if (results.All(record => !IdEquals(record.levelId, selectedRecordLevelId)))
                selectedRecordLevelId = results.FirstOrDefault()?.levelId;

            SetFilterLabels(recordFilterButtons, new[]
            {
                english ? "RECENT" : "最近", english ? "ALL RECORDS" : "全部记录", english ? "FAVORITES" : "收藏"
            }, (int)recordFilter);
            int completed = allRecords.Count(record => record.status == LuoProgressStatus.Completed);
            int favoriteCount = services.Progress.Favorites.Count;
            if (recordsSummaryText != null)
                recordsSummaryText.text = BuildRecordsSummary(english, allRecords.Count, completed, favoriteCount);

            for (int i = 0; i < recordsRowPool.Count; i++) recordsRowPool[i].SetActive(false);
            for (int i = 0; i < results.Count; i++)
            {
                var record = results[i];
                var level = services.Catalog.FindLevel(record.levelId);
                bool hasRecord = services.Progress.GetLevel(record.levelId) != null;
                var card = GetPooledRow(recordsRowPool, i, recordsRowTemplate, recordsRowsRoot, "RecordRow_" + record.levelId);
                var labels = card.GetComponentsInChildren<TMP_Text>(true);
                string name = level != null ? $"{level.displayNumber}  {level.GetName(english)}" : record.levelId;
                string status = !hasRecord
                    ? (english ? "FAVORITE · NO RECORD" : "已收藏 · 尚无记录")
                    : record.status == LuoProgressStatus.Completed
                        ? (english ? "COMPLETED" : "已完成") : (english ? "IN PROGRESS" : "进行中");
                string best = hasRecord && record.bestTimeSeconds >= 0f ? FormatDuration(record.bestTimeSeconds) : (english ? "No time" : "暂无成绩");
                if (labels.Length > 0) labels[0].text = $"{name}  ·  {status}";
                if (labels.Length > 1)
                    labels[1].text = $"{(english ? "Best" : "最佳成绩")} {best}  ·  {(english ? "Attempts" : "尝试次数")} {(hasRecord ? record.attempts : 0)}  ·  {(english ? "Checkpoint loads" : "检查点读取")} {(hasRecord ? record.checkpointUses : 0)}";
                var button = card.GetComponent<Button>();
                if (button != null)
                {
                    button.interactable = true;
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(() =>
                    {
                        selectedRecordLevelId = record.levelId;
                        RefreshRecords();
                    });
                }
                card.SetActive(true);
            }

            if (recordsEmptyText != null)
            {
                recordsEmptyText.text = recordFilter == RecordFilter.Favorites
                    ? (english ? "No saved favorites." : "还没有收藏的关卡。")
                    : (english ? "No saved records yet." : "尚无记录。浏览目录不会自动记为完成。");
                recordsEmptyText.gameObject.SetActive(results.Count == 0);
            }
            RefreshRecordDetail(english);
            if (recordsScrollRect != null) recordsScrollRect.verticalNormalizedPosition = recordsScrollPosition;
        }

        private bool PassesRecordFilters(LuoLevelProgress record)
        {
            if (record == null) return false;
            var storedRecord = services.Progress.GetLevel(record.levelId);
            if (recordStatusFilter == RecordStatusFilter.Completed &&
                (storedRecord == null || storedRecord.status != LuoProgressStatus.Completed)) return false;
            if (recordStatusFilter == RecordStatusFilter.InProgress &&
                (storedRecord == null || storedRecord.status != LuoProgressStatus.InProgress)) return false;
            if (string.IsNullOrEmpty(selectedRecordCategoryId) && string.IsNullOrEmpty(selectedRecordChapterId)) return true;

            foreach (var category in services.Catalog.categories ?? Array.Empty<LuoCategoryDefinition>())
            {
                if (category == null || (!string.IsNullOrEmpty(selectedRecordCategoryId) && !IdEquals(category.stableId, selectedRecordCategoryId))) continue;
                foreach (var chapter in category.chapters ?? Array.Empty<LuoChapterDefinition>())
                {
                    if (chapter == null || (!string.IsNullOrEmpty(selectedRecordChapterId) && !IdEquals(chapter.stableId, selectedRecordChapterId))) continue;
                    if ((chapter.levels ?? Array.Empty<LuoLevelDefinition>()).Any(level => level != null && IdEquals(level.stableId, record.levelId)))
                        return true;
                }
            }
            return false;
        }

        private bool IsCatalogGroupingId(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            foreach (var category in services?.Catalog?.categories ?? Array.Empty<LuoCategoryDefinition>())
            {
                if (category == null) continue;
                if (IdEquals(category.stableId, id)) return true;
                if ((category.chapters ?? Array.Empty<LuoChapterDefinition>()).Any(chapter => chapter != null && IdEquals(chapter.stableId, id)))
                    return true;
            }
            return false;
        }

        private string BuildRecordsSummary(bool english, int savedRecordCount, int completedRecordCount, int favoriteCount)
        {
            var eligibleLevels = services.Catalog.GetLevels()
                .Where(level => level != null && level.status == LuoContentStatus.Published && level.saveCompletion).ToList();
            int completedEligible = eligibleLevels.Count(level => services.Progress.IsContentComplete(level.stableId));
            int categoryTotal = 0;
            int categoryComplete = 0;
            int chapterTotal = 0;
            int chapterComplete = 0;
            foreach (var category in services.Catalog.categories ?? Array.Empty<LuoCategoryDefinition>())
            {
                if (category == null) continue;
                var categoryIds = (category.chapters ?? Array.Empty<LuoChapterDefinition>())
                    .Where(chapter => chapter != null)
                    .SelectMany(chapter => chapter.levels ?? Array.Empty<LuoLevelDefinition>())
                    .Where(level => level != null && level.status == LuoContentStatus.Published && level.saveCompletion)
                    .Select(level => level.stableId).ToList();
                if (categoryIds.Count > 0)
                {
                    categoryTotal++;
                    if (categoryIds.All(services.Progress.IsContentComplete)) categoryComplete++;
                }
                foreach (var chapter in category.chapters ?? Array.Empty<LuoChapterDefinition>())
                {
                    if (chapter == null) continue;
                    var chapterIds = (chapter.levels ?? Array.Empty<LuoLevelDefinition>())
                        .Where(level => level != null && level.status == LuoContentStatus.Published && level.saveCompletion)
                        .Select(level => level.stableId).ToList();
                    if (chapterIds.Count == 0) continue;
                    chapterTotal++;
                    if (chapterIds.All(services.Progress.IsContentComplete)) chapterComplete++;
                }
            }

            string latest = "—";
            string latestId = services.Progress.Recent.FirstOrDefault(id => services.Progress.GetLevel(id) != null);
            var latestRecord = services.Progress.GetLevel(latestId);
            if (latestRecord != null)
            {
                var latestLevel = services.Catalog.FindLevel(latestRecord.levelId);
                latest = (latestLevel != null ? latestLevel.GetName(english) : latestRecord.levelId) + "  " + FormatDate(latestRecord.lastPlayedUtcTicks, english);
            }
            return english
                ? $"Completed {completedEligible}/{eligibleLevels.Count}  ·  Categories {categoryComplete}/{categoryTotal}  ·  Chapters {chapterComplete}/{chapterTotal}  ·  Favorites {favoriteCount}  ·  Recent {services.Progress.Recent.Count}/50\nRecords {savedRecordCount}  ·  Completed records {completedRecordCount}  ·  Latest {latest}"
                : $"已完成关卡 {completedEligible}/{eligibleLevels.Count}  ·  分类 {categoryComplete}/{categoryTotal}  ·  章节 {chapterComplete}/{chapterTotal}  ·  收藏 {favoriteCount}  ·  最近列表 {services.Progress.Recent.Count}/50\n全部记录 {savedRecordCount}  ·  已完成记录 {completedRecordCount}  ·  最近游玩 {latest}";
        }

        private void RefreshRecordDetail(bool english)
        {
            var record = services.Progress.GetLevel(selectedRecordLevelId);
            var level = services.Catalog.FindLevel(selectedRecordLevelId);
            if (record == null && (level == null || !services.Progress.IsFavorite(selectedRecordLevelId)))
            {
                SetText(recordsDetailTitle, english ? "Select a record" : "选择一条记录");
                SetText(recordsDetailStatus, string.Empty);
                SetText(recordsDetailBest, string.Empty);
                SetText(recordsDetailLast, string.Empty);
                SetText(recordsDetailAttempts, string.Empty);
                SetText(recordsDetailCheckpoints, string.Empty);
                if (recordsOpenButton != null) recordsOpenButton.interactable = false;
                return;
            }

            string title = level != null ? $"{level.displayNumber}  {level.GetName(english)}" : record.levelId;
            string status = record == null
                ? (english ? "FAVORITE · NO RECORD" : "已收藏 · 尚无记录")
                : record.status == LuoProgressStatus.Completed
                    ? (english ? "COMPLETED" : "已完成") : (english ? "IN PROGRESS" : "进行中");
            SetText(recordsDetailTitle, title);
            SetText(recordsDetailStatus, status);
            SetText(recordsDetailBest, $"{(english ? "Best time" : "最佳成绩")}  {FormatDuration(record?.bestTimeSeconds ?? -1f)}");
            SetText(recordsDetailLast, record == null
                ? $"{(english ? "Last time" : "上次用时")}  —\n{(english ? "Last played" : "最近游玩")}  —"
                : $"{(english ? "Last time" : "上次用时")}  {FormatDuration(record.lastTimeSeconds)}\n{(english ? "Last played" : "最近游玩")}  {FormatDate(record.lastPlayedUtcTicks, english)}");
            SetText(recordsDetailAttempts, $"{(english ? "Attempts" : "尝试次数")}  {(record?.attempts ?? 0)}");
            SetText(recordsDetailCheckpoints, $"{(english ? "Checkpoint loads" : "检查点读取")}  {(record?.checkpointUses ?? 0)}");
            if (recordsOpenButton != null) recordsOpenButton.interactable = level != null;
        }

        private void OpenSelectedRecordLevel()
        {
            if (string.IsNullOrWhiteSpace(selectedRecordLevelId) || services?.Catalog?.FindLevel(selectedRecordLevelId) == null) return;
            owner?.MenuNavigateToLevel(selectedRecordLevelId);
        }

        private List<CatalogRow> GetCatalogRows()
        {
            var result = new List<CatalogRow>();
            foreach (var category in (services?.Catalog?.categories ?? Array.Empty<LuoCategoryDefinition>()).Where(item => item != null).OrderBy(item => item.sortOrder))
                foreach (var chapter in (category.chapters ?? Array.Empty<LuoChapterDefinition>()).Where(item => item != null).OrderBy(item => item.sortOrder))
                    foreach (var level in (chapter.levels ?? Array.Empty<LuoLevelDefinition>()).Where(item => item != null).OrderBy(item => item.sortOrder))
                        result.Add(new CatalogRow(category, chapter, level));
            return result;
        }

        internal List<AtlasItem> GetAtlasRows()
        {
            var result = new List<AtlasItem>();
            foreach (var row in GetCatalogRows())
            {
                result.Add(new AtlasItem(row.category.stableId, row.category.sortOrder, row.category.displayNumber,
                    row.category.GetName(false), row.chapter.stableId, row.chapter.displayNumber, row.chapter.GetName(false),
                    row.level.displayNumber, row.level.stableId, row.level, null,
                    services.Progress.GetLevel(row.level.stableId)?.lastPlayedUtcTicks ?? 0L,
                    ProgressStatus(row.level, services.Settings?.Global?.english == true)));
            }
            foreach (var entry in services?.AtlasCatalog?.GetEntries() ?? Enumerable.Empty<LuoAtlasEntry>())
            {
                var category = services.AtlasCatalog.FindCategory(entry.categoryId);
                bool english = services.Settings?.Global?.english == true;
                bool unlocked = IsAtlasEntryUnlocked(entry, out string reason, english);
                string status = !unlocked ? (english ? "LOCKED · " : "未解锁 · ") + reason
                    : services.AtlasEntryState?.IsRead(entry.entryId) == true ? (english ? "READ" : "已读") : (english ? "UNREAD" : "未读");
                result.Add(new AtlasItem(entry.categoryId, category?.sortOrder ?? int.MaxValue, string.Empty,
                    category?.GetName(false) ?? entry.categoryId, string.Empty, string.Empty, string.Empty,
                    entry.indexNumber, entry.entryId, null, entry,
                    services.AtlasEntryState?.GetLastViewedUtcTicks(entry.entryId) ?? 0L, status));
            }
            return result;
        }

        internal bool Matches(AtlasItem item, string search)
        {
            if (item == null) return false;
            if (item.Level != null)
                return Matches(item.Level, search) || Matches(services.Catalog.FindChapter(item.ChapterId), search) ||
                       Matches((services.Catalog.categories ?? Array.Empty<LuoCategoryDefinition>()).FirstOrDefault(category => IdEquals(category.stableId, item.CategoryId)), search);
            var entry = item.Entry;
            var category = services.AtlasCatalog?.FindCategory(entry.categoryId);
            return entry != null &&
                   (Contains(entry.entryId, search) || Contains(entry.indexNumber, search) || Contains(entry.nameZh, search) ||
                    Contains(entry.nameEn, search) || Contains(entry.abbreviation, search) ||
                    (entry.searchAliases ?? Array.Empty<string>()).Any(value => Contains(value, search)) ||
                    (entry.relatedTerms ?? Array.Empty<string>()).Any(value => Contains(value, search)) ||
                    Contains(category?.nameZh, search) || Contains(category?.nameEn, search));
        }

        internal string GetAtlasCategoryName(AtlasItem item, bool english)
        {
            if (item.Entry != null) return services.AtlasCatalog?.FindCategory(item.Entry.categoryId)?.GetName(english) ?? item.CategoryName;
            var category = (services.Catalog.categories ?? Array.Empty<LuoCategoryDefinition>())
                .FirstOrDefault(candidate => IdEquals(candidate.stableId, item.CategoryId));
            return category != null ? category.GetName(english) : item.CategoryName;
        }

        private string GetAtlasChapterSuffix(AtlasItem item, bool english)
        {
            if (item.Entry != null) return string.Empty;
            var chapter = services.Catalog.FindChapter(item.ChapterId);
            return chapter != null ? " / " + chapter.GetName(english) : string.Empty;
        }

        private static bool Matches(LuoAtlasCategoryDefinition category, string search) => category != null &&
            (Contains(category.stableId, search) || Contains(category.nameZh, search) || Contains(category.nameEn, search));

        internal sealed class AtlasItem
        {
            public readonly string CategoryId;
            public readonly int CategorySortOrder;
            public readonly string CategoryNumber;
            public readonly string CategoryName;
            public readonly string ChapterId;
            public readonly string ChapterNumber;
            public readonly string ChapterName;
            public readonly string Number;
            public readonly string StableId;
            public readonly LuoLevelDefinition Level;
            public readonly LuoAtlasEntry Entry;
            public readonly long LastViewedTicks;
            public readonly string Status;

            public AtlasItem(string categoryId, int categorySortOrder, string categoryNumber, string categoryName,
                string chapterId, string chapterNumber, string chapterName, string number, string stableId,
                LuoLevelDefinition level, LuoAtlasEntry entry, long lastViewedTicks, string status)
            {
                CategoryId = categoryId;
                CategorySortOrder = categorySortOrder;
                CategoryNumber = categoryNumber;
                CategoryName = categoryName;
                ChapterId = chapterId;
                ChapterNumber = chapterNumber;
                ChapterName = chapterName;
                Number = number;
                StableId = stableId;
                Level = level;
                Entry = entry;
                LastViewedTicks = lastViewedTicks;
                Status = status;
            }

            public string GetName(bool english) => Entry != null ? Entry.GetName(english) : Level.GetName(english);
            public bool IsSelected(string levelId, string entryId) => Entry != null
                ? IdEquals(Entry.entryId, entryId)
                : Level != null && IdEquals(Level.stableId, levelId);
        }

        private sealed class AtlasRelatedTarget
        {
            public readonly string levelId;
            public readonly string entryId;
            public readonly string label;

            public AtlasRelatedTarget(string levelId, string entryId, string label)
            {
                this.levelId = levelId;
                this.entryId = entryId;
                this.label = label;
            }
        }

        private GameObject GetPooledRow(List<GameObject> pool, int index, GameObject template, RectTransform parent, string rowName)
        {
            if (template == null) throw new InvalidOperationException("Legacy utility row template is not assigned in the Inspector.");
            while (pool.Count <= index)
            {
                var row = Instantiate(template, parent, false);
                row.name = "Pooled_" + pool.Count;
                row.SetActive(false);
                pool.Add(row);
            }
            var result = pool[index];
            result.name = rowName;
            if (result.transform is RectTransform rect) rect.SetAsLastSibling();
            return result;
        }

        private static void SetFilterLabels(Button[] buttons, string[] labels, int selectedIndex)
        {
            if (buttons == null) return;
            for (int i = 0; i < buttons.Length; i++)
            {
                var button = buttons[i];
                if (button == null) continue;
                var label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null && i < labels.Length) label.text = labels[i];
                var colors = button.colors;
                colors.normalColor = i == selectedIndex ? new Color(0.42f, 0.76f, 0.71f, 0.7f) : new Color(1f, 1f, 1f, 0.2f);
                button.colors = colors;
            }
        }

        private string ProgressStatus(LuoLevelDefinition level, bool english)
        {
            if (level.status == LuoContentStatus.Unpublished) return english ? "Unpublished" : "未发布";
            if (level.status == LuoContentStatus.Development) return english ? "In development" : "开发中";
            services.Catalog.IsPublishedAndUnlocked(level, services.Progress, out string reason, english);
            if (!string.IsNullOrWhiteSpace(reason)) return reason;
            if (services.Progress.IsContentComplete(level.stableId)) return english ? "Completed" : "已完成";
            return services.Progress.GetLevel(level.stableId)?.status == LuoProgressStatus.InProgress
                ? (english ? "In progress" : "进行中") : (english ? "Unplayed" : "未游玩");
        }

        private static bool Matches(LuoCatalogInfo item, string search) => item != null &&
            (Contains(item.stableId, search) || Contains(item.displayNumber, search) || Contains(item.nameZh, search) || Contains(item.nameEn, search));

        private static bool Matches(LuoLevelDefinition level, string search) => level != null &&
            (Matches((LuoCatalogInfo)level, search) || (level.searchAliases ?? Array.Empty<string>()).Any(value => Contains(value, search)) ||
             (level.legacyCompletionNames ?? Array.Empty<string>()).Any(value => Contains(value, search)));

        private static bool Contains(string value, string search) => !string.IsNullOrWhiteSpace(value) && value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        private static bool IdEquals(string first, string second) => !string.IsNullOrWhiteSpace(first) && string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
        private static void SetText(TMP_Text label, string value) { if (label != null) label.text = value ?? string.Empty; }
        private static void SetText(Text label, string value) { if (label != null) label.text = value ?? string.Empty; }

        private static string FormatDuration(float seconds)
        {
            if (seconds < 0f) return "—";
            int minutes = Mathf.FloorToInt(seconds / 60f);
            return $"{minutes:00}:{seconds - minutes * 60f:00.000}";
        }

        private static string FormatDate(long ticks, bool english)
        {
            if (ticks <= 0) return "—";
            try
            {
                var date = new DateTime(ticks, DateTimeKind.Utc).ToLocalTime();
                return date.ToString(english ? "yyyy-MM-dd HH:mm" : "yyyy年M月d日 HH:mm");
            }
            catch { return "—"; }
        }

        private void LateUpdate()
        {
            if (atlasScrollRect != null && activePage == Page.Atlas) atlasScrollPosition = atlasScrollRect.verticalNormalizedPosition;
            if (recordsScrollRect != null && activePage == Page.Records) recordsScrollPosition = recordsScrollRect.verticalNormalizedPosition;
        }

        private sealed class CatalogRow
        {
            public readonly LuoCategoryDefinition category;
            public readonly LuoChapterDefinition chapter;
            public readonly LuoLevelDefinition level;
            public CatalogRow(LuoCategoryDefinition category, LuoChapterDefinition chapter, LuoLevelDefinition level)
            { this.category = category; this.chapter = chapter; this.level = level; }
        }
    }
}
