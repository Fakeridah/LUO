using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LUO.GameFramework
{
    public sealed class LuoApprovedMenuView : MonoBehaviour, IPointerClickHandler
    {
        public static readonly Color Orange = new Color(1f, 0.51f, 0f);
        public static readonly Color HomeOrange = new Color(1f, 0.42f, 0f);
        public static readonly Color White = new Color(.97f, .97f, .96f);
        public static readonly Color Disabled = new Color(.54f, .54f, .54f);
        public static readonly Color AccessibleDisabled = new Color(.82f, .82f, .82f);
        public static readonly Vector2 DesignSize = new Vector2(1672, 941);
        private const float SelectionUnderlineHeight = 3f;
        private const float SelectionUnderlineExtension = 8f;
        private const float PopupScrollPerTick = 108f;
        [SerializeField] private TMP_FontAsset homeBoldFont;
        [SerializeField] private TMP_FontAsset regularFont;
        public TMP_FontAsset HomeBoldFont => homeBoldFont;
        public TMP_FontAsset RegularFont => regularFont;
        public void SetHomeBoldFont(TMP_FontAsset font) => homeBoldFont = font;
        public void SetRegularFont(TMP_FontAsset font) => regularFont = font;

        public static void SetTextFont(TMP_Text text, TMP_FontAsset font)
        {
            if (text == null || font == null) return;
            if (text.font != font) text.font = font;
            if (text.fontSharedMaterial != font.material) text.fontSharedMaterial = font.material;
        }

        private RectTransform stage, home, secondary, list, viewport, tabRoot, footer, modal, popupList, popupViewport, focusDash;
        private RectTransform categoryContent, previewRoot, catalogHeaders;
        private ScrollRect categoryScroll;
        private GameObject categoryBrowser;
        private bool catalogBrowser;
        private int lastCatalogTab = -1;
        private RectTransform template;
        private ScrollRect scroll;
        private TMP_Text heading, code, previewTitle, previewBody, previewNote;
        private RawImage artwork;
        private LuoPreviewComparison comparison;
        private Image previewImage;
        private TMP_Text placeholderLabel;
        private LuoPreviewCarousel carousel;
        private GameObject homeArt, previewCorners, searchRoot;
        private LuoMenuArtworkBleed artworkBleed;
        private TMP_InputField search;
        private readonly List<LuoApprovedMenuItem> homes = new List<LuoApprovedMenuItem>();
        private readonly List<LuoApprovedMenuItem> tabs = new List<LuoApprovedMenuItem>();
        private readonly List<LuoApprovedMenuItem> rows = new List<LuoApprovedMenuItem>();
        private readonly List<LuoApprovedMenuItem> actions = new List<LuoApprovedMenuItem>();
        private readonly List<LuoApprovedMenuItem> popupRows = new List<LuoApprovedMenuItem>();
        private readonly Dictionary<LuoApprovedMenuItem, (int region, int index)> positions =
            new Dictionary<LuoApprovedMenuItem, (int, int)>();
        private readonly Dictionary<string, (int region, int index, float scroll)> pagePositions =
            new Dictionary<string, (int, int, float)>();
        private float? pendingScroll;
        private string pageKey;
        private int region, index, activeTab;
        private int homeIndex = 1, previousRegion, previousIndex;
        private bool homeVisible, reduceMotion, blocked;
        private Color normalTabRule, normalFooterRule, normalSearchRule, normalRowRule, normalBody;
        private Graphic clickBackdrop;
        private bool choiceOverlay;
        public bool HighContrast { get; private set; }
        public bool ReducedMotion => reduceMotion;
        private Action<string> searchChanged;
        private Action<int> tabChanged;
        private LuoMenuItemData previewFallback;
        private LuoMenuItemData pinnedPreview;
        private string confirmationMessage;
        private Vector2 lastPointerPosition;

        private void Awake() => Resolve();

        private void Resolve()
        {
            if (stage != null) return;
            // Use one font family for complete strings, including text in inactive templates.
            foreach (var text in GetComponentsInChildren<TMP_Text>(true)) SetTextFont(text, regularFont);
            stage = (RectTransform)transform.Find("Stage");
            home = (RectTransform)stage.Find("Home");
            secondary = (RectTransform)stage.Find("Secondary");
            homeArt = stage.Find("HomeArtwork").gameObject;
            artworkBleed = transform.Find("ArtworkBleed")?.GetComponent<LuoMenuArtworkBleed>();
            heading = secondary.Find("Heading").GetComponent<TMP_Text>();
            code = secondary.Find("Code").GetComponent<TMP_Text>();
            tabRoot = (RectTransform)secondary.Find("Tabs");
            var categoryRoot = secondary.Find("CategoryBrowser");
            categoryBrowser = categoryRoot != null ? categoryRoot.gameObject : null;
            categoryScroll = categoryRoot != null ? categoryRoot.GetComponent<ScrollRect>() : null;
            categoryContent = categoryScroll != null ? categoryScroll.content : null;
            catalogHeaders = secondary.Find("CatalogHeaders") as RectTransform;
            previewRoot = (RectTransform)secondary.Find("Preview");
            viewport = (RectTransform)secondary.Find("List");
            scroll = viewport.GetComponent<ScrollRect>();
            list = (RectTransform)viewport.Find("Viewport/Content");
            focusDash = (RectTransform)secondary.Find("FocusDash");
            footer = (RectTransform)secondary.Find("Footer");
            artwork = secondary.Find("Preview/Artwork").GetComponent<RawImage>();
            comparison = secondary.Find("Preview/Comparison")?.GetComponent<LuoPreviewComparison>();
            previewImage = secondary.Find("Preview/Image").GetComponent<Image>();
            placeholderLabel = secondary.Find("Preview/PlaceholderLabel").GetComponent<TMP_Text>();
            carousel = secondary.Find("Preview/Carousel").GetComponent<LuoPreviewCarousel>();
            previewCorners = secondary.Find("Preview/Corners").gameObject;
            previewTitle = secondary.Find("Preview/Title").GetComponent<TMP_Text>();
            previewBody = secondary.Find("Preview/Body/Content").GetComponent<TMP_Text>();
            previewNote = secondary.Find("Preview/Note").GetComponent<TMP_Text>();
            previewTitle.rectTransform.localScale = Vector3.one;
            previewBody.characterSpacing = 0;
            searchRoot = secondary.Find("Search").gameObject;
            search = searchRoot.GetComponentInChildren<TMP_InputField>(true);
            modal = (RectTransform)stage.Find("Overlay");
            clickBackdrop = transform.Find("BlackBackground").GetComponent<Graphic>();
            popupViewport = (RectTransform)modal.Find("List");
            popupList = (RectTransform)popupViewport.Find("Content");
            template = (RectTransform)stage.Find("ItemTemplate");
            normalTabRule = secondary.Find("TabRule").GetComponent<Graphic>().color;
            normalFooterRule = secondary.Find("FooterRule").GetComponent<Graphic>().color;
            normalSearchRule = secondary.Find("Search/FieldRule").GetComponent<Graphic>().color;
            normalRowRule = template.Find("Rule").GetComponent<Graphic>().color;
            normalBody = previewBody.color;
            FitStage();
        }

        public void SetHighContrast(bool enabled)
        {
            Resolve();
            if (HighContrast == enabled) return;
            HighContrast = enabled;
            Color line = new Color(1, 1, 1, .65f);
            secondary.Find("TabRule").GetComponent<Graphic>().color = enabled ? line : normalTabRule;
            secondary.Find("FooterRule").GetComponent<Graphic>().color = enabled ? line : normalFooterRule;
            secondary.Find("Search/FieldRule").GetComponent<Graphic>().color = enabled ? line : normalSearchRule;
            previewBody.color = enabled ? White : normalBody;
            foreach (var item in rows)
                item.Rule.GetComponent<Graphic>().color = enabled ? line : normalRowRule;
        }

        public static void Place(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
        }

        private void FitStage()
        {
            if (stage == null || !(transform is RectTransform parent)) return;
            float scale = Mathf.Min(parent.rect.width / DesignSize.x, parent.rect.height / DesignSize.y);
            if (scale <= 0) return;
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(.5f, .5f);
            stage.sizeDelta = DesignSize;
            stage.anchoredPosition = Vector2.zero;
            stage.localScale = Vector3.one * scale;
            if (artworkBleed != null) artworkBleed.RefreshGeometry();
        }

        private void OnRectTransformDimensionsChange() => FitStage();
        public void SetBlocked(bool value)
        {
            blocked = value;
            var group = GetComponent<CanvasGroup>();
            if (group != null) { group.interactable = !value; group.blocksRaycasts = !value; }
        }
        public bool OverlayOpen => modal != null && modal.gameObject.activeSelf;

        private void Begin(string key, bool isHome, bool reduced)
        {
            Resolve();
            bool changed = pageKey != key;
            if (changed)
            {
                ClosePreviewFocus();
                comparison?.Reset();
                CloseOverlay();
                if (!homeVisible && !string.IsNullOrEmpty(pageKey))
                    pagePositions[pageKey] = (region, index, scroll.verticalNormalizedPosition);
                pendingScroll = null;
                if (!isHome)
                {
                    if (pagePositions.TryGetValue(key, out var saved))
                    {
                        region = saved.region;
                        index = saved.index;
                        pendingScroll = saved.scroll;
                    }
                    else
                    {
                        region = 2;
                        index = 0;
                        pendingScroll = 1;
                    }
                }
                else { region = 0; index = homeIndex; }
                if (Mouse.current != null) lastPointerPosition = Mouse.current.position.ReadValue();
                scroll.StopMovement();
            }
            pageKey = key;
            homeVisible = isHome;
            reduceMotion = reduced;
            home.gameObject.SetActive(isHome);
            homeArt.SetActive(isHome);
            if (artworkBleed != null) artworkBleed.gameObject.SetActive(isHome);
            secondary.gameObject.SetActive(!isHome);
            CloseOverlay();
            positions.Clear();
        }

        public void ShowHome(string[] labels, Action<int> activate, bool canContinue, bool reduced, bool english)
        {
            if (!canContinue && homeIndex == 0) homeIndex = 1;
            Begin("home", true, reduced);
            string[] stageLabels = english ? new[] { "Vertex", "Mesh", "Raster", "Normals", "Depth", "Lighting", "Refraction", "Present" }
                : new[] { "顶点", "网格", "光栅化", "法线", "深度", "光照", "折射", "呈现" };
            for (int i = 0; i < stageLabels.Length; i++)
            {
                var label = home.Find("StageName" + i).GetComponent<TMP_Text>();
                SetTextFont(label, regularFont);
                label.text = stageLabels[i];
                label.fontSize = 20;
                label.characterSpacing = 0;
            }
            home.Find("StageName2").GetComponent<TMP_Text>().color = HomeOrange;
            home.Find("BrandPixel").GetComponent<Graphic>().color = HomeOrange;
            Ensure(homes, home, 7);
            for (int i = 0; i < homes.Count; i++)
            {
                int n = i;
                var data = new LuoMenuItemData { label = labels[i], enabled = i != 0 || canContinue, activate = () => activate(n) };
                homes[i].Bind(this, data);
                Simple(homes[i], 73, 195 + i * 57.5f, 360, 57.5f, true);
                positions[homes[i]] = (0, i);
            }
            RefreshFocus();
        }

        public void ShowSecondary(string key, string title, string pageCode, string[] tabNames, int selectedTab,
            Action<int> onTab, IList<LuoMenuItemData> items, IList<LuoMenuItemData> footerActions,
            LuoMenuItemData fallback, bool reduced, string searchValue = null, Action<string> onSearch = null, LuoMenuItemData pinned = null,
            string searchPlaceholder = null, string[] catalogHeaderNames = null)
        {
            bool tabNavigation = region == 1 && pageKey != key && pageKey != null &&
                (pageKey.StartsWith("settings-", StringComparison.Ordinal) && key.StartsWith("settings-", StringComparison.Ordinal) ||
                 pageKey.StartsWith("atlas-", StringComparison.Ordinal) && key.StartsWith("atlas-", StringComparison.Ordinal) ||
                 pageKey.StartsWith("records-", StringComparison.Ordinal) && key.StartsWith("records-", StringComparison.Ordinal));
            Begin(key, false, reduced);
            catalogBrowser = catalogHeaderNames != null && categoryBrowser != null && catalogHeaders != null;
            tabRoot.gameObject.SetActive(!catalogBrowser);
            if (categoryBrowser != null) categoryBrowser.SetActive(catalogBrowser);
            if (catalogHeaders != null) catalogHeaders.gameObject.SetActive(catalogBrowser);
            if (catalogBrowser)
            {
                for (int n = 0; n < 3; n++)
                    catalogHeaders.GetChild(n).GetComponent<TMP_Text>().text = catalogHeaderNames[n];
                Place(previewRoot, 1050, 244, 746, 560);
                previewRoot.localScale = Vector3.one * .75f;
            }
            else
            {
                lastCatalogTab = -1;
                Place(previewRoot, 859, 237, 746, 560);
                previewRoot.localScale = Vector3.one;
            }
            if (tabNavigation) { region = 1; index = selectedTab; }
            heading.text = title;
            code.text = pageCode;
            activeTab = selectedTab;
            tabChanged = onTab;
            previewFallback = fallback;
            pinnedPreview = pinned;
            int tabCount = tabNames?.Length ?? 0;
            float[] referenceTabStarts = { -2f, 272f, 529f, 786f, 1017f, 1272f };
            var tabParent = catalogBrowser ? categoryContent : tabRoot;
            Ensure(tabs, tabParent, tabCount);
            for (int i = 0; i < tabs.Count; i++)
            {
                if (tabs[i].transform.parent != tabParent) tabs[i].transform.SetParent(tabParent, false);
                bool visible = i < tabCount;
                tabs[i].gameObject.SetActive(visible);
                if (!visible) continue;
                int n = i;
                tabs[i].Bind(this, new LuoMenuItemData { label = tabNames[i], activate = () => onTab?.Invoke(n) });
                if (catalogBrowser)
                {
                    Simple(tabs[i], 0, i * 48, 355, 48, false);
                    tabs[i].Label.overflowMode = TextOverflowModes.Ellipsis;
                    SetTextFont(tabs[i].Label, regularFont);
                    tabs[i].Label.fontSize = 24;
                    Place(tabs[i].Label.rectTransform, 12, 0, 335, 46);
                    tabs[i].Rule.SetActive(i == selectedTab);
                    if (i == selectedTab) PlaceSelectionUnderline(tabs[i], 44);
                    positions[tabs[i]] = (1, i);
                    continue;
                }
                bool referenceSpacing = tabCount <= referenceTabStarts.Length;
                float width = 1544f / Mathf.Max(1, tabCount);
                float start = referenceSpacing ? referenceTabStarts[i] : i * width;
                float available = referenceSpacing ? (i + 1 < tabCount ? referenceTabStarts[i + 1] - start : 1544 - start) : width;
                Simple(tabs[i], start, 0, available, 68, false);
                var tabLabel = tabs[i].Label;
                tabLabel.overflowMode = TextOverflowModes.Overflow;
                SetTextFont(tabLabel, regularFont);
                tabLabel.fontSize = 30;
                tabLabel.fontStyle = FontStyles.Normal;
                tabLabel.characterSpacing = 0;
                tabLabel.rectTransform.localScale = Vector3.one;
                tabs[i].Label.color = i == selectedTab ? Orange : White;
                tabs[i].Rule.SetActive(i == selectedTab);
                if (i == selectedTab) PlaceSelectionUnderline(tabs[i], 66);
                positions[tabs[i]] = (1, i);
            }
            if (catalogBrowser)
            {
                categoryContent.sizeDelta = new Vector2(355, Mathf.Max(514, tabCount * 48));
                if (lastCatalogTab != selectedTab)
                {
                    float range = Mathf.Max(0, tabCount * 48 - 514);
                    float offset = categoryContent.anchoredPosition.y;
                    if (selectedTab * 48 < offset) offset = selectedTab * 48;
                    else if ((selectedTab + 1) * 48 > offset + 514) offset = (selectedTab + 1) * 48 - 514;
                    categoryScroll.StopMovement();
                    categoryScroll.verticalNormalizedPosition = range > 0 ? 1 - Mathf.Clamp01(offset / range) : 1;
                    lastCatalogTab = selectedTab;
                }
            }
            bool hasSearch = onSearch != null;
            searchRoot.SetActive(hasSearch);
            if (hasSearch)
            {
                if (search.placeholder is TMP_Text placeholder) placeholder.text = searchPlaceholder ?? string.Empty;
                searchChanged = null;
                search.SetTextWithoutNotify(searchValue ?? string.Empty);
                searchChanged = onSearch;
                search.onValueChanged.RemoveListener(SearchChanged);
                search.onValueChanged.AddListener(SearchChanged);
            }
            float listWidth = catalogBrowser ? 550 : 704;
            Place(viewport, catalogBrowser ? 463 : 75, hasSearch ? 306 : 244, listWidth, hasSearch ? 450 : 514);
            Place((RectTransform)viewport.Find("Viewport"), 0, 0, listWidth, hasSearch ? 450 : 514);
            if (hasSearch)
            {
                Place((RectTransform)searchRoot.transform, catalogBrowser ? 463 : 75, 238, listWidth, 56);
                Place((RectTransform)searchRoot.transform.Find("FieldBackground"), 0, 0, listWidth, 54);
                Place((RectTransform)searchRoot.transform.Find("FieldRule"), 0, 53, listWidth, 1.5f);
                Place((RectTransform)searchRoot.transform.Find("TextArea"), 14, 0, listWidth - 29, 54);
                foreach (string name in new[] { "Text", "Placeholder" })
                    Place((RectTransform)searchRoot.transform.Find("TextArea/" + name), 0, 0, listWidth - 29, 54);
            }
            Ensure(rows, list, items.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                bool visible = i < items.Count;
                rows[i].gameObject.SetActive(visible);
                if (!visible) continue;
                rows[i].Bind(this, items[i]);
                Place((RectTransform)rows[i].transform, 0, ListTop(i), listWidth, ListTop(i + 1) - ListTop(i));
                SetRowVisual(rows[i], items[i], i);
                positions[rows[i]] = (2, i);
            }
            list.sizeDelta = new Vector2(listWidth, ListTop(Mathf.Max(1, items.Count)));
            Ensure(actions, footer, footerActions.Count);
            float footerX = 0;
            for (int i = 0; i < actions.Count; i++)
            {
                bool visible = i < footerActions.Count;
                actions[i].gameObject.SetActive(visible);
                if (!visible) continue;
                actions[i].Bind(this, footerActions[i]);
                var data = footerActions[i];
                SetTextFont(actions[i].Label, regularFont);
                actions[i].Label.fontSize = data.accent ? 28 : 22;
                actions[i].Label.characterSpacing = 0;
                actions[i].Label.rectTransform.localScale = Vector3.one;
                float textWidth = Mathf.Ceil(actions[i].Label.GetPreferredValues(data.label).x) + 4;
                float keyWidth = data.keyHint == "Enter" ? 58 : data.keyHint == "ESC" ? 60 : data.keyHint != null ? 36 : 0;
                float gap = data.keyHint == "R" ? 23 : 14;
                float width = textWidth + (keyWidth > 0 ? keyWidth + gap : 0);
                bool rightAligned = i > 0 && i == footerActions.Count - 1;
                float x = rightAligned ? 1546 - width : footerX;
                Simple(actions[i], x, 0, width, 62, false);
                FooterVisual(actions[i], data, width, keyWidth, gap, rightAligned);
                if (!rightAligned) footerX = i == 0 ? Mathf.Max(179, x + width + 24) : x + width + 36;
                positions[actions[i]] = (3, i);
            }
            if (region == 1 && tabCount == 0) region = 2;
            index = Mathf.Clamp(index, 0, Mathf.Max(0, (region == 1 ? tabCount : region == 3 ? footerActions.Count : items.Count) - 1));
            if (pendingScroll.HasValue)
            {
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition = pendingScroll.Value;
                pendingScroll = null;
            }
            RefreshFocus();
        }

        private void SearchChanged(string value) => searchChanged?.Invoke(value);

        private static void PlaceSelectionUnderline(LuoApprovedMenuItem item, float y)
        {
            var label = item.Label;
            var rect = (RectTransform)item.transform;
            label.ForceMeshUpdate();
            float left = float.PositiveInfinity, right = float.NegativeInfinity;
            for (int c = 0; c < label.textInfo.characterCount; c++)
            {
                var glyph = label.textInfo.characterInfo[c];
                if (!glyph.isVisible) continue;
                var a = rect.InverseTransformPoint(label.transform.TransformPoint(glyph.bottomLeft));
                var b = rect.InverseTransformPoint(label.transform.TransformPoint(glyph.topRight));
                left = Mathf.Min(left, a.x - rect.rect.xMin);
                right = Mathf.Max(right, b.x - rect.rect.xMin);
            }
            if (float.IsInfinity(left) || right <= left) { item.Rule.SetActive(false); return; }
            float extension = Mathf.Max(0, Mathf.Min(SelectionUnderlineExtension, Mathf.Min(left, rect.rect.width - right)));
            float height = SelectionUnderlineHeight;
            var canvas = label.canvas;
            if (canvas != null && canvas.renderMode != RenderMode.WorldSpace)
            {
                var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                var top = RectTransformUtility.WorldToScreenPoint(camera,
                    rect.TransformPoint(new Vector3(rect.rect.xMin, rect.rect.yMax - y, 0)));
                var bottom = RectTransformUtility.WorldToScreenPoint(camera,
                    rect.TransformPoint(new Vector3(rect.rect.xMin, rect.rect.yMax - y - height, 0)));
                float topPixel = Mathf.Round(top.y);
                float pixelHeight = Mathf.Max(1, Mathf.Floor(Mathf.Abs(top.y - bottom.y) + .501f));
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, new Vector2(top.x, topPixel), camera, out var localTop) &&
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, new Vector2(top.x, topPixel - pixelHeight), camera, out var localBottom) &&
                    localTop.y > localBottom.y)
                {
                    y = rect.rect.yMax - localTop.y;
                    height = localTop.y - localBottom.y;
                }
            }
            Place((RectTransform)item.Rule.transform, left - extension, y, right - left + extension * 2, height);
            item.Rule.GetComponent<Graphic>().color = Orange;
        }
        public void ResetCatalogLevels()
        {
            Resolve();
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1;
            if (region == 2) index = 0;
        }
        public void RevealCatalogLevel(int row)
        {
            if (!catalogBrowser || row < 0) return;
            float height = viewport.rect.height;
            float range = Mathf.Max(0, list.sizeDelta.y - height);
            if (range <= 0) return;
            float offset = (1 - scroll.verticalNormalizedPosition) * range;
            if (row * 48 < offset) offset = row * 48;
            else if ((row + 1) * 48 > offset + height) offset = (row + 1) * 48 - height;
            scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01(offset / range);
        }
        private void Ensure(List<LuoApprovedMenuItem> pool, RectTransform parent, int count)
        {
            while (pool.Count < count)
            {
                var item = Instantiate(template, parent, false).GetComponent<LuoApprovedMenuItem>();
                item.gameObject.SetActive(true);
                pool.Add(item);
            }
        }

        private static void Simple(LuoApprovedMenuItem item, float x, float y, float w, float h, bool isHome)
        {
            Place((RectTransform)item.transform, x, y, w, h);
            var label = item.Label.rectTransform;
            Place(label, 0, 0, w, h);
            item.Label.alignment = TextAlignmentOptions.MidlineLeft;
            item.Value.gameObject.SetActive(false);
            item.Left.SetActive(false); item.Right.SetActive(false);
            item.Track.SetActive(false); item.Rule.SetActive(false); item.Dash.SetActive(false);
            Place((RectTransform)item.Rule.transform, 0, h - 2, w, 3);
            if (isHome) item.Trail.SetActive(false);
        }

        // The first seven rows follow the approved reference's measured separators and text centers.
        private static readonly float[] RowEdges = { 0, 75, 148, 224, 295, 367, 438, 511 };
        private static readonly float[] RowCenters = { 36, 110, 185, 258, 329, 400, 472 };
        private static float RowTop(int i) => i <= 7 ? RowEdges[i] : 511 + (i - 7) * 73;
        private static float RowCenter(int i) => i < 7 ? RowCenters[i] : RowTop(i) + 36;
        private float ListTop(int i) => catalogBrowser ? i * 48 : RowTop(i);
        private float ListCenter(int i) => catalogBrowser ? i * 48 + 24 : RowCenter(i);

        private void SetRowVisual(LuoApprovedMenuItem item, LuoMenuItemData data, int rowIndex)
        {
            if (catalogBrowser)
            {
                Place(item.Label.rectTransform, 12, 0, 425, 46);
                item.Label.alignment = TextAlignmentOptions.MidlineLeft;
                item.Label.overflowMode = TextOverflowModes.Ellipsis;
                Place(item.Value.rectTransform, 440, 0, 105, 46);
                item.Value.alignment = TextAlignmentOptions.MidlineRight;
                item.Left.SetActive(false); item.Right.SetActive(false); item.Track.SetActive(false);
                item.Rule.SetActive(true);
                item.Rule.GetComponent<Graphic>().color = HighContrast ? new Color(1, 1, 1, .65f) : normalRowRule;
                Place((RectTransform)item.Rule.transform, 0, 47, 550, 1);
                return;
            }
            item.Label.overflowMode = TextOverflowModes.Overflow;
            float center = RowCenter(rowIndex) - RowTop(rowIndex);
            float textTop = center - 36;
            Place(item.Label.rectTransform, 28, textTop, 380, 72);
            item.Label.alignment = TextAlignmentOptions.MidlineLeft;
            Place(item.Value.rectTransform, 430, textTop, 260, 72);
            item.Value.alignment = TextAlignmentOptions.Center;
            item.Rule.SetActive(true);
            item.Rule.GetComponent<Graphic>().color = HighContrast ? new Color(1, 1, 1, .65f) : normalRowRule;
            Place((RectTransform)item.Rule.transform, 0, RowTop(rowIndex + 1) - RowTop(rowIndex) - .75f, 704, 1.5f);
            Place((RectTransform)item.Left.transform, 429.5f, 24 + textTop, 34, 26);
            Place((RectTransform)item.Right.transform, 660.25f, 24 + textTop, 34, 26);
            Place((RectTransform)item.Track.transform, 405, 35 + textTop, 208, 2);
            if (data.slider != null)
            {
                Place(item.Value.rectTransform, 622, textTop, 82, 72);
                item.Value.alignment = TextAlignmentOptions.MidlineRight;
                item.Value.text = data.format != null ? data.format(data.fraction) : Mathf.RoundToInt(data.fraction * 100) + "%";
                var knob = (RectTransform)item.Track.transform.Find("Knob");
                knob.anchorMin = knob.anchorMax = new Vector2(data.fraction, .5f);
            }
        }

        private static void FooterVisual(LuoApprovedMenuItem item, LuoMenuItemData data, float width, float keyWidth, float gap, bool rightAligned)
        {
            item.Label.fontSize = data.accent ? 28 : 22;
            if (keyWidth <= 0) return;
            item.Keycap.gameObject.SetActive(true);
            float keyX = rightAligned ? width - keyWidth : 0;
            Place(item.Keycap, keyX, 16, keyWidth, 30);
            bool enter = data.keyHint == "Enter";
            item.KeyText.gameObject.SetActive(!enter);
            item.KeyReturn.SetActive(enter);
            item.KeyText.text = enter ? string.Empty : data.keyHint;
            var label = item.Label.rectTransform;
            float offset = data.keyHint == "ESC" ? 1 : 0;
            if (rightAligned) Place(label, 0, -2, width - keyWidth - gap, 62);
            else Place(label, keyWidth + gap + offset, -2, width - keyWidth - gap - offset, 62);
            item.Label.alignment = rightAligned ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
        }

        public void PointerFocus(LuoApprovedMenuItem item)
        {
            if (blocked || !positions.TryGetValue(item, out var position)) return;
            if (modal != null && modal.gameObject.activeSelf && position.region != 4) return;
            if (region == 5) comparison?.SetKeyboardFocus(false);
            if (region == position.region && index == position.index) return;
            region = position.region; index = position.index;
            if (region == 0) homeIndex = index;
            RefreshFocus();
        }

        public void PointerEnter(LuoApprovedMenuItem item, Vector2 position)
        {
            if ((position - lastPointerPosition).sqrMagnitude < 2.25f) return;
            lastPointerPosition = position;
            PointerFocus(item);
        }

        private void RefreshFocus()
        {
            foreach (var pair in positions)
            {
                var item = pair.Key;
                bool focused = (pair.Value.region == region || region == 5 && pair.Value.region == 2) && pair.Value.index == index;
                item.Highlight(focused, homeVisible && pair.Value.region == 0, pair.Value.region == 2,
                    pair.Value.region == 3, pair.Value.region == 4);
                if (catalogBrowser && (pair.Value.region == 1 || pair.Value.region == 2))
                {
                    item.Label.fontSize = 24;
                    item.Value.fontSize = 19;
                }
                if (pair.Value.region == 1 && pair.Value.index == activeTab)
                {
                    item.Label.color = Orange;
                    item.Rule.GetComponent<Graphic>().color = Orange;
                    item.Rule.SetActive(true);
                }
                if (item.Data != null && item.Data.accent && !item.Data.muted && !focused) item.Label.color = Orange;
                if (homeVisible && pair.Value.region == 0)
                {
                    int n = pair.Value.index;
                    float y = 195 + n * 57.5f + (n > homeIndex ? 54 : 0);
                    float height = n == homeIndex ? 114 : 57.5f;
                    var rect = (RectTransform)item.transform;
                    var target = new Vector2(73, -y);
                    float t = reduceMotion ? 1 : 1 - Mathf.Exp(-Time.unscaledDeltaTime * 24);
                    rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, target, t);
                    rect.sizeDelta = new Vector2(360, Mathf.Lerp(rect.sizeDelta.y, height, t));
                    Place((RectTransform)item.Label.transform, 0, 0, 350, rect.sizeDelta.y);
                    if (focused)
                    {
                        float preferred = item.Label.GetPreferredValues(item.Label.text).x;
                        if (preferred > 300) item.Label.fontSize *= 300 / preferred;
                    }
                    if (item.Trail.activeSelf)
                    {
                        float end = Mathf.Min(345, item.Label.preferredWidth * item.Label.rectTransform.localScale.x + 8);
                        Place((RectTransform)item.Trail.transform, end, rect.sizeDelta.y * .5f - 30.5f, 64, 64);
                    }
                }
            }
            var selected = Current();
            if (!homeVisible && pinnedPreview != null) DisplayPreview(pinnedPreview);
            else if (!homeVisible && (region == 2 || region == 5) && selected != null) DisplayPreview(selected.Data);
            else if (!homeVisible && (rows.Count == 0 || !rows[0].gameObject.activeSelf)) DisplayPreview(previewFallback);
            UpdateFocusDash();
        }

        private void UpdateFocusDash()
        {
            if (focusDash == null) return;
            int row = index;
            if (catalogBrowser && region != 2 && region != 5)
                row = rows.FindIndex(r => r.gameObject.activeSelf && r.Data?.accent == true);
            bool show = !homeVisible && (catalogBrowser || region == 2 || region == 5) &&
                row >= 0 && row < rows.Count && rows[row].gameObject.activeSelf;
            float localY = show ? ListCenter(row) - list.anchoredPosition.y : 0;
            show = show && localY >= 0 && localY <= viewport.rect.height;
            focusDash.gameObject.SetActive(show);
            if (show) Place(focusDash, catalogBrowser ? 444 : 56, -viewport.anchoredPosition.y + localY - 1.5f, catalogBrowser ? 12 : 28, 3);
        }

        private void LateUpdate() => UpdateFocusDash();

        private void DisplayPreview(LuoMenuItemData data)
        {
            if (data == null || (string.IsNullOrEmpty(data.title) && string.IsNullOrEmpty(data.description))) data = previewFallback;
            previewTitle.text = data?.title ?? data?.label ?? string.Empty;
            previewBody.text = data?.description ?? string.Empty;
            SetTextFont(previewTitle, regularFont);
            previewTitle.rectTransform.localScale = Vector3.one;
            SetTextFont(previewBody, regularFont);
            previewBody.characterSpacing = 0;
            bool hasImage = data?.image != null;
            bool placeholder = !hasImage && data?.usePlaceholder == true;
            previewImage.sprite = hasImage ? data.image : null;
            previewImage.gameObject.SetActive(hasImage);
            placeholderLabel.text = placeholder ? data.placeholderLabel : string.Empty;
            placeholderLabel.gameObject.SetActive(placeholder && !string.IsNullOrEmpty(data.placeholderLabel));
            carousel.Bind(data?.previewPrevious, data?.previewNext, data?.previewIndex ?? 0, data?.previewCount ?? 0);
            bool showComparison = !hasImage && data?.compareTaa == true && comparison != null;
            if (comparison != null) comparison.gameObject.SetActive(showComparison);
            artwork.gameObject.SetActive(!hasImage && data?.artwork == true && !showComparison);
            previewCorners.SetActive(hasImage || placeholder || data?.artwork == true);
            previewNote.text = data?.artwork == true && !hasImage && !showComparison ? "效果示意" : string.Empty;
            float top = hasImage || placeholder || data?.artwork == true ? 456 : 10;
            Place((RectTransform)previewTitle.transform, 5, top, 736, 48);
            var bodyRoot = (RectTransform)previewBody.transform.parent;
            Place(bodyRoot, 5, top + 48, 736, Mathf.Max(48, 530 - top));
            LayoutRebuilder.ForceRebuildLayoutImmediate(previewBody.rectTransform);
        }

        private LuoApprovedMenuItem Current()
        {
            var pool = region == 0 ? homes : region == 1 ? tabs : region == 2 || region == 5 ? rows : region == 3 ? actions : popupRows;
            return index >= 0 && index < pool.Count && pool[index].gameObject.activeInHierarchy ? pool[index] : null;
        }

        public void OpenOptions(LuoApprovedMenuItem item)
        {
            var data = item.Data;
            if (data?.options == null || data.choose == null) return;
            var options = new List<LuoMenuItemData>();
            for (int i = 0; i < data.options.Length; i++)
            {
                int n = i;
                options.Add(new LuoMenuItemData { label = data.options[i], compact = true, showCheck = true,
                    isChecked = i == data.optionIndex, activate = () => { CloseOverlay(); data.choose(n); } });
            }
            ShowOverlay(options, Mathf.Clamp(data.optionIndex, 0, options.Count - 1));
        }

        public void ShowOverlay(IList<LuoMenuItemData> items, int selected = 0)
        {
            Resolve();
            if (!modal.gameObject.activeSelf) { previousRegion = region; previousIndex = index; }
            choiceOverlay = items.Count > 0 && items[0].showCheck;
            clickBackdrop.raycastTarget = choiceOverlay;
            modal.gameObject.SetActive(true);
            modal.Find("Title").gameObject.SetActive(false);
            modal.Find("Message").gameObject.SetActive(false);
            modal.Find("TopRule").gameObject.SetActive(false);
            float height = Mathf.Clamp(items.Count * 54, 54, 432);
            Ensure(popupRows, popupList, items.Count);
            float labelWidth = 0;
            for (int i = 0; i < popupRows.Count; i++)
            {
                bool visible = i < items.Count;
                popupRows[i].gameObject.SetActive(visible);
                if (!visible) continue;
                popupRows[i].Bind(this, items[i]);
                if (choiceOverlay)
                {
                    var label = popupRows[i].Label;
                    SetTextFont(label, regularFont);
                    label.fontSize = 27;
                    labelWidth = Mathf.Max(labelWidth, label.GetPreferredValues(label.text).x);
                }
            }
            float width = choiceOverlay ? Mathf.Clamp(Mathf.Ceil(labelWidth) + 32, 52, 1200) : 600;
            Place(popupViewport, (DesignSize.x - width) * .5f, (DesignSize.y - height) * .5f, width, height);
            popupList.sizeDelta = new Vector2(width, Mathf.Max(54, items.Count * 54));
            for (int i = 0; i < items.Count; i++)
            {
                Simple(popupRows[i], 0, i * 54, width, 54, false);
                if (choiceOverlay)
                {
                    var label = popupRows[i].Label;
                    Place(label.rectTransform, 0, 0, width - 28, 54);
                    if (popupRows[i].Check != null)
                    {
                        float textWidth = Mathf.Ceil(label.GetPreferredValues(label.text).x);
                        Place((RectTransform)popupRows[i].Check.transform, textWidth + 3, 14, 24, 26);
                    }
                }
                positions[popupRows[i]] = (4, i);
            }
            var scrollRect = popupViewport.GetComponent<ScrollRect>();
            scrollRect.StopMovement();
            // Input modules scale scrollDelta differently. Set the same distance per wheel tick.
            var inputModule = EventSystem.current != null ? EventSystem.current.currentInputModule : null;
            float ticksPerUnit = inputModule != null
                ? Mathf.Abs(inputModule.ConvertPointerEventScrollDeltaToTicks(Vector2.up).y) : 1f;
            scrollRect.scrollSensitivity = PopupScrollPerTick * (ticksPerUnit > 0 ? ticksPerUnit : 1f);
            scrollRect.inertia = false;
            Canvas.ForceUpdateCanvases();
            float scrollRange = Mathf.Max(0, items.Count * 54 - height);
            float offset = Mathf.Clamp(selected * 54 + 27 - height * .5f, 0, scrollRange);
            scrollRect.verticalNormalizedPosition = scrollRange > 0 ? 1 - offset / scrollRange : 1;
            region = 4; index = selected; RefreshFocus();
        }

        public void ShowConfirmation(string title, string message, Action cancel, Action confirm)
        {
            ShowOverlay(new[]
            {
                new LuoMenuItemData { label = title == "确认操作" ? "取消" : "Cancel", keyHint = "ESC", activate = cancel },
                new LuoMenuItemData { label = title == "确认操作" ? "确认" : "Confirm", keyHint = "Enter", activate = confirm, accent = true }
            });
            modal.Find("Title").gameObject.SetActive(true);
            modal.Find("Message").gameObject.SetActive(true);
            modal.Find("TopRule").gameObject.SetActive(true);
            modal.Find("Title").GetComponent<TMP_Text>().text = title;
            confirmationMessage = message;
            modal.Find("Message").GetComponent<TMP_Text>().text = message;
            Place(popupViewport, 520, 453, 600, 62);
            popupList.sizeDelta = new Vector2(600, 62);
            Simple(popupRows[0], 0, 0, 280, 60, false);
            Simple(popupRows[1], 310, 0, 280, 60, false);
            FooterVisual(popupRows[0], popupRows[0].Data, 280, 56, 14, false);
            FooterVisual(popupRows[1], popupRows[1].Data, 280, 58, 14, true);
            RefreshFocus();
        }

        public void UpdateCountdown(int seconds, bool english)
        {
            if (modal == null || !modal.gameObject.activeSelf) return;
            modal.Find("Message").GetComponent<TMP_Text>().text = confirmationMessage + "\n" +
                (english ? $"Reverting in {seconds} seconds." : $"剩余 {seconds} 秒，超时将还原。");
        }

        public bool CloseOverlay()
        {
            if (modal == null || !modal.gameObject.activeSelf) return false;
            choiceOverlay = false;
            if (clickBackdrop != null) clickBackdrop.raycastTarget = false;
            modal.gameObject.SetActive(false);
            foreach (var row in popupRows) positions.Remove(row);
            if (region == 4) { region = previousRegion; index = previousIndex; }
            if (positions.Count > 0) RefreshFocus();
            return true;
        }

        public bool IsChoicePopupItem(LuoApprovedMenuItem item) =>
            choiceOverlay && positions.TryGetValue(item, out var position) && position.region == 4;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (choiceOverlay && eventData.button == PointerEventData.InputButton.Left) CloseOverlay();
        }

        public bool ClosePreviewFocus()
        {
            if (region != 5) return false;
            region = 2;
            comparison?.SetKeyboardFocus(false);
            if (positions.Count > 0) RefreshFocus();
            return true;
        }

        private void Update()
        {
            if (stage == null || blocked) return;
            if (homeVisible) RefreshFocus();
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null &&
                EventSystem.current.currentSelectedGameObject.GetComponent<TMP_InputField>() != null) return;
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            bool up = keyboard?.upArrowKey.wasPressedThisFrame == true || pad?.dpad.up.wasPressedThisFrame == true;
            bool down = keyboard?.downArrowKey.wasPressedThisFrame == true || pad?.dpad.down.wasPressedThisFrame == true;
            bool left = keyboard?.leftArrowKey.wasPressedThisFrame == true || pad?.dpad.left.wasPressedThisFrame == true;
            bool right = keyboard?.rightArrowKey.wasPressedThisFrame == true || pad?.dpad.right.wasPressedThisFrame == true;
            bool submit = keyboard?.enterKey.wasPressedThisFrame == true || keyboard?.numpadEnterKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true;
            bool tab = keyboard?.tabKey.wasPressedThisFrame == true;
            bool reverseTab = keyboard?.shiftKey.isPressed == true;
            bool previewToggle = pad?.rightStickButton.wasPressedThisFrame == true;
            if (region == 5)
            {
                if (left || right) comparison?.Adjust(right ? .02f : -.02f);
                if (!tab && !previewToggle && !submit && !up && !down) return;
                ClosePreviewFocus();
                if (tab)
                {
                    if (!reverseTab) { region = 3; index = 0; RefreshFocus(); }
                    return;
                }
                if (previewToggle || submit) return;
            }
            if (!homeVisible && region == 2 && (tab && !reverseTab || previewToggle) &&
                Current()?.Data?.compareTaa == true && comparison != null && comparison.gameObject.activeInHierarchy)
            {
                region = 5;
                comparison.SetKeyboardFocus(true);
                RefreshFocus();
                return;
            }
            if (!homeVisible && region != 4 && tab)
            {
                region = (region - 1 + (reverseTab ? 2 : 1)) % 3 + 1;
                if (region == 1 && !tabs.Exists(t => t.gameObject.activeSelf)) region = 2;
                index = region == 1 ? Mathf.Max(0, activeTab) : 0;
            }
            var pool = region == 0 ? homes : region == 1 ? tabs : region == 2 ? rows : region == 3 ? actions : popupRows;
            int count = pool.FindAll(x => x.gameObject.activeSelf).Count;
            if (count > 0 && (up || down)) { index = (index + (down ? 1 : -1) + count) % count; if (region == 0) homeIndex = index; }
            if (region == 1 && count > 0 && (left || right)) index = (index + (right ? 1 : -1) + count) % count;
            if (catalogBrowser && region == 1 && count > 0 && (up || down || left || right || submit))
            { tabChanged?.Invoke(index); return; }
            var current = Current();
            if (current != null && current.Data.enabled)
            {
                if (region == 1 && (left || right || submit)) { tabChanged?.Invoke(index); return; }
                if (left || right)
                {
                    if (current.Data.slider != null)
                    {
                        float f = Mathf.Clamp01(current.Data.fraction + (right ? .02f : -.02f));
                        current.Data.fraction = f; current.Data.slider(f);
                        SetRowVisual(current, current.Data, index);
                    }
                    else if (right) current.Data.next?.Invoke(); else current.Data.previous?.Invoke();
                }
                if (submit)
                {
                    if (current.Data.options != null) OpenOptions(current);
                    else current.Data.activate?.Invoke();
                }
            }
            if (catalogBrowser && region == 2 && count > 0 && (up || down))
            {
                float range = Mathf.Max(0, count * 48 - 450);
                float offset = Mathf.Clamp(index * 48 + 24 - 225, 0, range);
                scroll.verticalNormalizedPosition = range > 0 ? 1 - offset / range : 1;
                current?.Data.activate?.Invoke();
                return;
            }
            if ((up || down) && region == 2 && count > 0)
                scroll.verticalNormalizedPosition = count <= 7 ? 1 : 1 - Mathf.Clamp01((index - 3f) / (count - 7f));
            if (up || down || left || right) RefreshFocus();
        }
    }
}
