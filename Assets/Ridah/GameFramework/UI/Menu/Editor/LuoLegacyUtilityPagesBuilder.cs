using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace LUO.GameFramework.Editor
{
    public static class LuoLegacyUtilityPagesBuilder
    {
        private const string PrefabPath = "Assets/Ridah/GameFramework/UI/Menu/Prefabs/LegacyUtilityPages.prefab";
        private const string ShellPath = "Assets/Ridah/GameFramework/Resources/Menu/LuoMenuShell.prefab";
        private const string FrameworkFontPath = "Assets/Ridah/GameFramework/Resources/LuoFrameworkFont.asset";
        private static readonly Color Panel = new Color(0.015f, 0.035f, 0.05f, 0.44f);
        private static readonly Color Row = new Color(0.015f, 0.035f, 0.05f, 0.36f);
        private static readonly Color Accent = new Color(1f, 0.82f, 0.54f, 1f);
        private static readonly Color Soft = new Color(0.68f, 0.84f, 0.86f, 1f);

        [MenuItem("LUO/Menu/Create Legacy Utility Pages")]
        public static string BuildAndAttach()
        {
            if (EditorApplication.isPlaying)
                throw new System.InvalidOperationException("Exit Play Mode before creating utility page prefabs.");

            EnsureFolder("Assets/Ridah/GameFramework/UI/Menu/Prefabs");
            EnsurePrefab();
            AttachToShell();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Created the Inspector-editable legacy atlas/records pages and attached them to the Ridah menu shell.";
        }

        private static void EnsurePrefab()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FrameworkFontPath);
            if (font == null) throw new System.InvalidOperationException("Framework TMP font is missing: " + FrameworkFontPath);

            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
            {
                var existing = PrefabUtility.LoadPrefabContents(PrefabPath);
                try
                {
                    SetStretch(existing.GetComponent<RectTransform>());
                    UpgradeRecordsFilters(existing.transform, existing.GetComponent<LuoLegacyUtilityPanel>());
                    PrefabUtility.SaveAsPrefabAsset(existing, PrefabPath);
                }
                finally { PrefabUtility.UnloadPrefabContents(existing); }
                return;
            }

            var root = new GameObject("LegacyUtilityPages", typeof(RectTransform), typeof(LuoLegacyUtilityPanel));
            SetStretch(root.GetComponent<RectTransform>());
            try
            {
                var panel = root.GetComponent<LuoLegacyUtilityPanel>();
                var atlas = CreatePageRoot(root.transform, "AtlasPage", font, "渲染图鉴");
                var records = CreatePageRoot(root.transform, "RecordsPage", font, "游戏记录");
                BuildAtlasPage(atlas, panel, font);
                BuildRecordsPage(records, panel, font);
                atlas.gameObject.SetActive(false);
                records.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static RectTransform CreatePageRoot(Transform parent, string name, TMP_FontAsset font, string title)
        {
            var root = CreateRect(parent, name, Vector2.zero, Vector2.one);
            root.gameObject.SetActive(true);
            AddText(root, "PageTitle", title, 42f, new Vector2(0.04f, 0.91f), new Vector2(0.88f, 0.99f), TextAlignmentOptions.Left, Color.white, font);
            return root;
        }

        private static void BuildAtlasPage(RectTransform root, LuoLegacyUtilityPanel panel, TMP_FontAsset font)
        {
            var filters = new Button[4];
            string[] filterNames = { "全部", "最近", "收藏", "未完成" };
            for (int i = 0; i < filters.Length; i++)
                filters[i] = AddButton(root, "AtlasFilter_" + i, filterNames[i],
                    new Vector2(0.04f + i * 0.235f, 0.82f), new Vector2(0.265f + i * 0.235f, 0.90f), 26f, font);

            var search = AddSearchField(root, "AtlasSearch", "搜索编号、名称、英文名、缩写或别名", font,
                new Vector2(0.04f, 0.74f), new Vector2(0.50f, 0.80f));
            var categoryFilter = CloneLegacyDropdown(root, "AtlasCategoryFilter", new Vector2(0.52f, 0.74f), new Vector2(0.96f, 0.80f), "分类");
            var list = AddScrollList(root, "AtlasList", font, new Vector2(0.04f, 0.12f), new Vector2(0.49f, 0.72f));
            var details = AddPanel(root, "AtlasDetails", Panel, new Vector2(0.52f, 0.12f), new Vector2(0.96f, 0.72f));
            AddText(details, "Number", "05 / 05.01 / 05.01a", 20f, new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.98f), TextAlignmentOptions.Left, Accent, font);
            AddText(details, "Title", "技术条目名称", 32f, new Vector2(0.06f, 0.72f), new Vector2(0.70f, 0.87f), TextAlignmentOptions.Left, Color.white, font);
            AddText(details, "Status", "状态", 20f, new Vector2(0.06f, 0.62f), new Vector2(0.70f, 0.73f), TextAlignmentOptions.Left, new Color(0.47f, 0.90f, 0.77f), font);
            var description = AddArticleScroll(details, font);
            AddText(details, "Progress", "最佳成绩与尝试次数", 18f, new Vector2(0.06f, 0.26f), new Vector2(0.94f, 0.36f), TextAlignmentOptions.Left, Soft, font);
            var relatedContent = CloneLegacyDropdown(details, "RelatedContent", new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.25f), "关联内容");
            var illustrationRoot = new GameObject("Illustration", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            illustrationRoot.transform.SetParent(details, false);
            SetAnchors(illustrationRoot.GetComponent<RectTransform>(), new Vector2(0.74f, 0.64f), new Vector2(0.94f, 0.87f));
            illustrationRoot.GetComponent<Image>().preserveAspect = true;
            illustrationRoot.GetComponent<Image>().raycastTarget = false;
            illustrationRoot.GetComponent<Image>().enabled = false;
            AddButton(details, "FavoriteEntry", "收藏", new Vector2(0.06f, 0.02f), new Vector2(0.48f, 0.13f), 23f, font);
            AddButton(details, "OpenLevel", "定位到关卡", new Vector2(0.56f, 0.02f), new Vector2(0.94f, 0.13f), 23f, font);
            AddButton(root, "BackButton", "返回", new Vector2(0.02f, 0.015f), new Vector2(0.13f, 0.105f), 27f, font);

            var template = CreateRowTemplate(list.Content, "AtlasRowTemplate", font);
            template.SetActive(false);
            AssignObject(panel, "atlasPageRoot", root.gameObject);
            AssignObject(panel, "atlasBackButton", Find(root, "BackButton").GetComponent<Button>());
            AssignArray(panel, "atlasFilterButtons", filters);
            AssignObject(panel, "atlasCategoryDropdown", Find(categoryFilter.transform, "Dropdown").GetComponent<Dropdown>());
            AssignObject(panel, "atlasCategoryLabel", Find(categoryFilter.transform, "Label/Text").GetComponent<Text>());
            AssignObject(panel, "atlasSearchInput", search);
            AssignObject(panel, "atlasScrollRect", list.Scroll);
            AssignObject(panel, "atlasRowsRoot", list.Content);
            AssignObject(panel, "atlasRowTemplate", template);
            AssignObject(panel, "atlasEmptyText", AddText(list.Viewport, "EmptyMessage", "没有匹配的目录条目。", 22f,
                new Vector2(0.04f, 0.42f), new Vector2(0.96f, 0.58f), TextAlignmentOptions.Center, Soft, font));
            AssignObject(panel, "atlasDetailNumber", Find(details, "Number").GetComponent<TMP_Text>());
            AssignObject(panel, "atlasDetailTitle", Find(details, "Title").GetComponent<TMP_Text>());
            AssignObject(panel, "atlasDetailStatus", Find(details, "Status").GetComponent<TMP_Text>());
            AssignObject(panel, "atlasDetailDescription", description);
            AssignObject(panel, "atlasDetailProgress", Find(details, "Progress").GetComponent<TMP_Text>());
            AssignObject(panel, "atlasDetailImage", Find(details, "Illustration").GetComponent<Image>());
            AssignObject(panel, "atlasRelatedContentDropdown", Find(relatedContent.transform, "Dropdown").GetComponent<Dropdown>());
            AssignObject(panel, "atlasRelatedContentLabel", Find(relatedContent.transform, "Label/Text").GetComponent<Text>());
            AssignObject(panel, "atlasFavoriteButton", Find(details, "FavoriteEntry").GetComponent<Button>());
            AssignObject(panel, "atlasOpenButton", Find(details, "OpenLevel").GetComponent<Button>());
        }

        private static GameObject CloneLegacyDropdown(Transform parent, string name, Vector2 min, Vector2 max, string label)
        {
            var shell = AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath);
            var source = shell != null ? shell.transform.Find("MainMenu/LevelScroll/CategoryDropdown") : null;
            if (source == null) throw new System.InvalidOperationException("Legacy category dropdown template is missing from the menu shell.");
            var clone = Object.Instantiate(source.gameObject, parent, false);
            clone.name = name;
            SetAnchors(clone.GetComponent<RectTransform>(), min, max);
            var labelText = Find(clone.transform, "Label/Text").GetComponent<Text>();
            labelText.text = label;
            var dropdown = Find(clone.transform, "Dropdown").GetComponent<Dropdown>();
            var wrongOptionScript = dropdown.GetComponent<GameOptionsUtility.DropDownFullScreenMode>();
            if (wrongOptionScript != null) Object.DestroyImmediate(wrongOptionScript, true);
            return clone;
        }

        private static void BuildRecordsPage(RectTransform root, LuoLegacyUtilityPanel panel, TMP_FontAsset font)
        {
            var filters = new Button[3];
            string[] filterNames = { "最近", "全部记录", "收藏" };
            for (int i = 0; i < filters.Length; i++)
                filters[i] = AddButton(root, "RecordFilter_" + i, filterNames[i],
                    new Vector2(0.04f + i * 0.31f, 0.82f), new Vector2(0.335f + i * 0.31f, 0.90f), 26f, font);
            var summary = AddText(root, "RecordsSummary", "进度总览", 17f, new Vector2(0.04f, 0.735f), new Vector2(0.96f, 0.805f), TextAlignmentOptions.Left, Soft, font);
            summary.textWrappingMode = TextWrappingModes.Normal;
            var categoryFilter = CloneLegacyDropdown(root, "RecordCategoryFilter", new Vector2(0.04f, 0.665f), new Vector2(0.34f, 0.725f), "分类");
            var chapterFilter = CloneLegacyDropdown(root, "RecordChapterFilter", new Vector2(0.36f, 0.665f), new Vector2(0.66f, 0.725f), "章节");
            var statusFilter = CloneLegacyDropdown(root, "RecordStatusFilter", new Vector2(0.68f, 0.665f), new Vector2(0.96f, 0.725f), "状态");
            var list = AddScrollList(root, "RecordsList", font, new Vector2(0.04f, 0.12f), new Vector2(0.49f, 0.65f));
            var details = AddPanel(root, "RecordDetails", Panel, new Vector2(0.52f, 0.12f), new Vector2(0.96f, 0.65f));
            AddText(details, "Title", "关卡记录", 30f, new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.96f), TextAlignmentOptions.Left, Color.white, font);
            AddText(details, "Status", "状态", 20f, new Vector2(0.06f, 0.68f), new Vector2(0.94f, 0.80f), TextAlignmentOptions.Left, new Color(0.47f, 0.90f, 0.77f), font);
            AddText(details, "Best", "最佳成绩", 20f, new Vector2(0.06f, 0.54f), new Vector2(0.94f, 0.68f), TextAlignmentOptions.Left, Color.white, font);
            AddText(details, "Last", "上次用时与日期", 19f, new Vector2(0.06f, 0.37f), new Vector2(0.94f, 0.55f), TextAlignmentOptions.TopLeft, Color.white, font);
            AddText(details, "Attempts", "尝试次数", 19f, new Vector2(0.06f, 0.27f), new Vector2(0.94f, 0.37f), TextAlignmentOptions.Left, Soft, font);
            AddText(details, "Checkpoints", "检查点读取", 19f, new Vector2(0.06f, 0.17f), new Vector2(0.94f, 0.27f), TextAlignmentOptions.Left, Soft, font);
            AddButton(details, "OpenLevel", "返回关卡", new Vector2(0.56f, 0.02f), new Vector2(0.94f, 0.13f), 23f, font);
            AddButton(root, "BackButton", "返回", new Vector2(0.02f, 0.015f), new Vector2(0.13f, 0.105f), 27f, font);

            var template = CreateRowTemplate(list.Content, "RecordRowTemplate", font);
            template.SetActive(false);
            AssignObject(panel, "recordsPageRoot", root.gameObject);
            AssignObject(panel, "recordsBackButton", Find(root, "BackButton").GetComponent<Button>());
            AssignArray(panel, "recordFilterButtons", filters);
            AssignObject(panel, "recordsCategoryDropdown", Find(categoryFilter.transform, "Dropdown").GetComponent<Dropdown>());
            AssignObject(panel, "recordsCategoryLabel", Find(categoryFilter.transform, "Label/Text").GetComponent<Text>());
            AssignObject(panel, "recordsChapterDropdown", Find(chapterFilter.transform, "Dropdown").GetComponent<Dropdown>());
            AssignObject(panel, "recordsChapterLabel", Find(chapterFilter.transform, "Label/Text").GetComponent<Text>());
            AssignObject(panel, "recordsStatusDropdown", Find(statusFilter.transform, "Dropdown").GetComponent<Dropdown>());
            AssignObject(panel, "recordsStatusLabel", Find(statusFilter.transform, "Label/Text").GetComponent<Text>());
            AssignObject(panel, "recordsScrollRect", list.Scroll);
            AssignObject(panel, "recordsRowsRoot", list.Content);
            AssignObject(panel, "recordsRowTemplate", template);
            AssignObject(panel, "recordsSummaryText", summary);
            AssignObject(panel, "recordsEmptyText", AddText(list.Viewport, "EmptyMessage", "尚无记录。", 22f,
                new Vector2(0.04f, 0.42f), new Vector2(0.96f, 0.58f), TextAlignmentOptions.Center, Soft, font));
            AssignObject(panel, "recordsDetailTitle", Find(details, "Title").GetComponent<TMP_Text>());
            AssignObject(panel, "recordsDetailStatus", Find(details, "Status").GetComponent<TMP_Text>());
            AssignObject(panel, "recordsDetailBest", Find(details, "Best").GetComponent<TMP_Text>());
            AssignObject(panel, "recordsDetailLast", Find(details, "Last").GetComponent<TMP_Text>());
            AssignObject(panel, "recordsDetailAttempts", Find(details, "Attempts").GetComponent<TMP_Text>());
            AssignObject(panel, "recordsDetailCheckpoints", Find(details, "Checkpoints").GetComponent<TMP_Text>());
            AssignObject(panel, "recordsOpenButton", Find(details, "OpenLevel").GetComponent<Button>());
        }

        private static void UpgradeRecordsFilters(Transform root, LuoLegacyUtilityPanel panel)
        {
            if (root == null || panel == null) throw new System.InvalidOperationException("Legacy utility page prefab is missing its root component.");
            var records = root.Find("RecordsPage");
            if (records == null) throw new System.InvalidOperationException("Legacy records page is missing.");

            var category = EnsureRecordFilter(records, "RecordCategoryFilter", new Vector2(0.04f, 0.665f), new Vector2(0.34f, 0.725f), "分类");
            var chapter = EnsureRecordFilter(records, "RecordChapterFilter", new Vector2(0.36f, 0.665f), new Vector2(0.66f, 0.725f), "章节");
            var status = EnsureRecordFilter(records, "RecordStatusFilter", new Vector2(0.68f, 0.665f), new Vector2(0.96f, 0.725f), "状态");
            var list = records.Find("RecordsList") as RectTransform;
            var details = records.Find("RecordDetails") as RectTransform;
            var summary = records.Find("RecordsSummary")?.GetComponent<TMP_Text>();
            if (list == null || details == null || summary == null)
                throw new System.InvalidOperationException("Legacy records page layout references are incomplete.");

            SetAnchors(list, new Vector2(0.04f, 0.12f), new Vector2(0.49f, 0.65f));
            SetAnchors(details, new Vector2(0.52f, 0.12f), new Vector2(0.96f, 0.65f));
            SetAnchors((RectTransform)summary.transform, new Vector2(0.04f, 0.735f), new Vector2(0.96f, 0.805f));
            summary.fontSize = 17f;
            summary.textWrappingMode = TextWrappingModes.Normal;

            AssignObject(panel, "recordsCategoryDropdown", Find(category.transform, "Dropdown").GetComponent<Dropdown>());
            AssignObject(panel, "recordsCategoryLabel", Find(category.transform, "Label/Text").GetComponent<Text>());
            AssignObject(panel, "recordsChapterDropdown", Find(chapter.transform, "Dropdown").GetComponent<Dropdown>());
            AssignObject(panel, "recordsChapterLabel", Find(chapter.transform, "Label/Text").GetComponent<Text>());
            AssignObject(panel, "recordsStatusDropdown", Find(status.transform, "Dropdown").GetComponent<Dropdown>());
            AssignObject(panel, "recordsStatusLabel", Find(status.transform, "Label/Text").GetComponent<Text>());
        }

        private static GameObject EnsureRecordFilter(Transform records, string name, Vector2 min, Vector2 max, string label)
        {
            var existing = records.Find(name);
            if (existing == null) return CloneLegacyDropdown(records, name, min, max, label);
            SetAnchors(existing.GetComponent<RectTransform>(), min, max);
            Find(existing, "Label/Text").GetComponent<Text>().text = label;
            return existing.gameObject;
        }

        private static GameObject CreateRowTemplate(Transform parent, string name, TMP_FontAsset font)
        {
            var button = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            button.transform.SetParent(parent, false);
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0f, 82f);
            var image = button.GetComponent<Image>();
            image.color = Row;
            button.GetComponent<Button>().targetGraphic = image;
            var layout = button.GetComponent<LayoutElement>();
            layout.minHeight = 82f;
            layout.preferredHeight = 82f;
            AddText(button.transform, "Primary", "条目标题", 22f, new Vector2(0.04f, 0.48f), new Vector2(0.96f, 0.96f), TextAlignmentOptions.Left, Color.white, font);
            AddText(button.transform, "Secondary", "分类 / 章节 · 状态", 16f, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.50f), TextAlignmentOptions.Left, Soft, font);
            return button;
        }

        private static ScrollList AddScrollList(Transform parent, string name, TMP_FontAsset font, Vector2 min, Vector2 max)
        {
            var panel = AddPanel(parent, name, Panel, min, max);
            var scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 42f;

            var viewport = CreateRect(panel, "Viewport", Vector2.zero, Vector2.one);
            viewport.offsetMin = new Vector2(8f, 8f);
            viewport.offsetMax = new Vector2(-8f, -8f);
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0.001f);
            viewportImage.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = CreateRect(viewport, "Content", new Vector2(0f, 1f), new Vector2(1f, 1f));
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 0f);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.padding = new RectOffset(4, 4, 4, 4);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            return new ScrollList(scroll, viewport, content);
        }

        private static TMP_Text AddArticleScroll(Transform parent, TMP_FontAsset font)
        {
            var root = new GameObject("DescriptionScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            root.transform.SetParent(parent, false);
            SetAnchors(root.GetComponent<RectTransform>(), new Vector2(0.06f, 0.36f), new Vector2(0.94f, 0.61f));
            var background = root.GetComponent<Image>();
            background.color = new Color(1f, 1f, 1f, 0.001f);
            background.raycastTarget = false;

            var viewport = CreateRect(root.transform, "Viewport", Vector2.zero, Vector2.one);
            viewport.offsetMax = new Vector2(-18f, 0f);
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0.001f);
            viewportImage.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = CreateRect(viewport, "Content", new Vector2(0f, 1f), new Vector2(1f, 1f));
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(2, 2, 2, 2);
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var text = AddText(content, "Description", "技术说明与关联内容会显示在这里。", 21f,
                Vector2.zero, Vector2.one, TextAlignmentOptions.TopLeft, Color.white, font);
            var textRect = (RectTransform)text.transform;
            textRect.anchorMin = new Vector2(0f, 1f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.pivot = new Vector2(0.5f, 1f);
            textRect.anchoredPosition = Vector2.zero;
            textRect.sizeDelta = Vector2.zero;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;

            var scroll = root.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            scroll.viewport = viewport;
            scroll.content = content;
            var scrollbarRoot = new GameObject("VerticalScrollbar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Scrollbar));
            scrollbarRoot.transform.SetParent(root.transform, false);
            var scrollbarRect = scrollbarRoot.GetComponent<RectTransform>();
            SetAnchors(scrollbarRect, new Vector2(1f, 0f), Vector2.one);
            scrollbarRect.offsetMin = new Vector2(-14f, 4f);
            scrollbarRect.offsetMax = new Vector2(-2f, -4f);
            var scrollbarBackground = scrollbarRoot.GetComponent<Image>();
            scrollbarBackground.color = new Color(0.02f, 0.04f, 0.06f, 0.42f);
            scrollbarBackground.raycastTarget = true;
            var scrollbar = scrollbarRoot.GetComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.targetGraphic = scrollbarBackground;
            var handleRoot = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            handleRoot.transform.SetParent(scrollbarRoot.transform, false);
            var handleRect = handleRoot.GetComponent<RectTransform>();
            SetAnchors(handleRect, Vector2.zero, Vector2.one);
            handleRect.offsetMin = new Vector2(2f, 2f);
            handleRect.offsetMax = new Vector2(-2f, -2f);
            var handleImage = handleRoot.GetComponent<Image>();
            handleImage.color = new Color(0.82f, 0.91f, 0.94f, 0.72f);
            handleImage.raycastTarget = true;
            scrollbar.handleRect = handleRect;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            scroll.verticalScrollbarSpacing = 3f;
            return text;
        }

        private static TMP_InputField AddSearchField(Transform parent, string name, string placeholderText, TMP_FontAsset font, Vector2 min, Vector2 max)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TMP_InputField));
            root.transform.SetParent(parent, false);
            SetAnchors(root.GetComponent<RectTransform>(), min, max);
            var background = root.GetComponent<Image>();
            background.color = new Color(0.015f, 0.035f, 0.05f, 0.56f);
            background.raycastTarget = true;
            var input = root.GetComponent<TMP_InputField>();
            input.targetGraphic = background;

            var textArea = CreateRect(root.transform, "Text Area", Vector2.zero, Vector2.one);
            textArea.offsetMin = new Vector2(16f, 4f);
            textArea.offsetMax = new Vector2(-16f, -4f);
            textArea.gameObject.AddComponent<RectMask2D>();
            var placeholder = AddText(textArea, "Placeholder", placeholderText, 20f, Vector2.zero, Vector2.one,
                TextAlignmentOptions.MidlineLeft, new Color(0.70f, 0.79f, 0.81f, 0.78f), font);
            var text = AddText(textArea, "Text", string.Empty, 20f, Vector2.zero, Vector2.one,
                TextAlignmentOptions.MidlineLeft, Color.white, font);
            input.textViewport = textArea;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.characterLimit = 128;
            input.shouldHideMobileInput = true;
            return input;
        }

        private static Button AddButton(Transform parent, string name, string label, Vector2 min, Vector2 max, float fontSize, TMP_FontAsset font)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            root.transform.SetParent(parent, false);
            SetAnchors(root.GetComponent<RectTransform>(), min, max);
            var image = root.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.18f);
            image.raycastTarget = true;
            var button = root.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            AddText(root.transform, "Text", label, fontSize, Vector2.zero, Vector2.one, TextAlignmentOptions.Center, Color.white, font);
            return button;
        }

        private static RectTransform AddPanel(Transform parent, string name, Color color, Vector2 min, Vector2 max)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            root.transform.SetParent(parent, false);
            SetAnchors(root.GetComponent<RectTransform>(), min, max);
            var image = root.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return root.GetComponent<RectTransform>();
        }

        private static TMP_Text AddText(Transform parent, string name, string value, float size, Vector2 min, Vector2 max,
            TextAlignmentOptions alignment, Color color, TMP_FontAsset font)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            root.transform.SetParent(parent, false);
            SetAnchors(root.GetComponent<RectTransform>(), min, max);
            var text = root.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.font = font;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.enableAutoSizing = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.margin = new Vector4(8f, 3f, 8f, 3f);
            return text;
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            SetAnchors(root.GetComponent<RectTransform>(), min, max);
            return root.GetComponent<RectTransform>();
        }

        private static Transform Find(Transform root, string path)
        {
            var result = root.Find(path);
            if (result == null) throw new System.InvalidOperationException("Generated UI node is missing: " + path);
            return result;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void AssignObject(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null) throw new System.InvalidOperationException("Serialized field not found: " + field);
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignArray(UnityEngine.Object target, string field, UnityEngine.Object[] values)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null) throw new System.InvalidOperationException("Serialized field not found: " + field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AttachToShell()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (asset == null) throw new System.InvalidOperationException("Utility prefab could not be loaded: " + PrefabPath);
            var shell = PrefabUtility.LoadPrefabContents(ShellPath);
            try
            {
                var existing = shell.transform.Find("UtilityPages");
                if (existing == null)
                {
                    var instance = PrefabUtility.InstantiatePrefab(asset, shell.transform) as GameObject;
                    if (instance == null) throw new System.InvalidOperationException("Could not instantiate the legacy utility page prefab.");
                    instance.name = "UtilityPages";
                    existing = instance.transform;
                }
                SetStretch(existing.GetComponent<RectTransform>());
                var utility = existing.GetComponent<LuoLegacyUtilityPanel>();
                var view = shell.GetComponent<LuoMenuPrefabView>();
                if (utility == null || view == null) throw new System.InvalidOperationException("The shell or utility page view component is missing.");
                AssignObject(view, "utilityPanel", utility);
                PrefabUtility.SaveAsPrefabAsset(shell, ShellPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(shell); }
        }

        private static void SetStretch(RectTransform rect)
        {
            if (rect == null) throw new System.InvalidOperationException("Utility page root is missing its RectTransform.");
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.anchoredPosition3D = Vector3.zero;
            rect.localScale = Vector3.one;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            var folder = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }

        private sealed class ScrollList
        {
            public readonly ScrollRect Scroll;
            public readonly RectTransform Viewport;
            public readonly RectTransform Content;
            public ScrollList(ScrollRect scroll, RectTransform viewport, RectTransform content)
            { Scroll = scroll; Viewport = viewport; Content = content; }
        }
    }
}
