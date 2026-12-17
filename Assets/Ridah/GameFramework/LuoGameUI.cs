using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GameplayIngredients;
using GameplayIngredients.LevelStreaming;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RidahFPS.Controllers;

namespace LUO.GameFramework
{
    public sealed partial class LuoGameUI : MonoBehaviour
    {
        private enum Page { Main, Chapters, LevelSettings, Pause, Results, Settings, Atlas, Records, About, Technical, Confirm, Play, Loading, Error }
        private enum SettingsTab { Display, Audio, Controls, Hud, Accessibility, Language, Saves }
        private enum AtlasFilter { All, Recent, Favorites, Unfinished }
        private enum ConfirmAction { None, Quit, DeleteSave, ReturnMenu, DisplayResolution, ResetSettings }

        private static readonly Color Ink = Hex("#101820");
        private static readonly Color Panel = Hex("#182531");
        private static readonly Color PanelLight = Hex("#223543");
        private static readonly Color Line = Hex("#36505E");
        private static readonly Color White = Hex("#EAF2F4");
        private static readonly Color Muted = Hex("#A6BAC1");
        private static readonly Color Accent = Hex("#56D8C1");
        private static readonly Color Warm = Hex("#FFC978");
        private static readonly Color Danger = Hex("#EF7B72");

        private LuoGameServices services;
        private Canvas canvas;
        private TMP_FontAsset frameworkFont;
        private GameObject menuBackdrop;
        private GameObject backdropTint;
        private RectTransform body;
        private RectTransform window;
        private LuoMenuPrefabView menuPrefabView;
        private Image windowFrame;
        private GameObject headerRoot;
        private TMP_Text titleText;
        private TMP_Text subtitleText;
        private TMP_Text footerText;
        private Button backButton;
        private GameObject loadingRoot;
        private Text loadingText;
        private Text percentageText;
        private GameObject loadingBar;
        private GameObject loadingBarContainer;
        private GameObject loadingIcon;
        private Image loadingArt;
        private Image loadingScrim;
        private TMP_Text loadingHeading;
        private TMP_Text notificationText;
        private CanvasGroup notificationGroup;
        private Vector2 notificationCanvasSize;
        private AudioSource uiAudio;
        private AudioClip clickClip;
        private AudioClip cancelClip;
        private Page page = Page.Main;
        private SettingsTab settingsTab;
        private AtlasFilter atlasFilter;
        private readonly Stack<Page> pageStack = new Stack<Page>();
        private readonly HashSet<string> collapsedCategoryIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private string selectedCategoryId;
        private string selectedChapterId;
        private string selectedLevelId;
        private string searchText = string.Empty;
        private string errorMessage = string.Empty;
        private bool hasRetry;
        private bool externalInputContextBlocked;
        private ConfirmAction confirmAction;
        private LuoGlobalSettingsData workingSettings;
        private LuoLevelSessionOptions sessionDraft;
        private InputActionRebindingExtensions.RebindingOperation activeRebind;
        private InputActionAsset settingsRebindActions;
        private float notificationTimer;
        private Coroutine presentationRoutine;
        private float categoryScroll = 1f;
        private float chapterScroll = 1f;
        private float atlasScroll = 1f;
        private float lastShownTime;
        private LuoLevelDefinition resultLevel;
        private LuoLevelProgress resultProgress;
        private float resultTime;
        private string resultSource;
        private string confirmMessage = string.Empty;
        private Action customConfirm;
        private LuoGlobalSettingsData pendingDisplaySettings;
        private float displayConfirmRemaining;
        private TMP_Text confirmCountdownText;
        private RectTransform atlasResults;
        public string SelectedChapterId => selectedChapterId;

        private bool English => services != null && services.Settings != null && services.Settings.Global != null && services.Settings.Global.english;

        private void Awake()
        {
            services = LuoGameServices.Instance;
            frameworkFont = CreateFrameworkFont();
            BuildCanvas();
            var menuPrefab = Resources.Load<LuoMenuPrefabView>("Menu/LuoMenuShell");
            if (menuPrefab != null)
            {
                menuPrefabView = Instantiate(menuPrefab, canvas.transform, false);
                menuPrefabView.name = "LUO Menu Prefab View";
                menuPrefabView.Initialize(this);
                DisableLegacyMenuCanvas();
            }
            BuildLoadingOverlay();
            BuildNotification();
            BuildUiAudio();
            BuildSubtitleOverlay();
            Render();
        }

        private void DisableLegacyMenuCanvas()
        {
            if (menuPrefabView == null) return;
            var legacyMenuRoot = GameObject.Find("Canvas/MainMenu");
            var legacyCanvas = legacyMenuRoot != null ? legacyMenuRoot.GetComponentInParent<Canvas>() : null;
            var prefabCanvas = menuPrefabView.GetComponentInParent<Canvas>();
            if (legacyCanvas != null && legacyCanvas != prefabCanvas)
                legacyCanvas.enabled = false;
        }

        private void OnDestroy()
        {
            services?.Settings?.CancelDisplayResolutionPreview();
            CancelRebind();
            menuPrefabView?.CancelLegacyRebinds();
            DisposeSettingsRebindActions();
        }

        private static TMP_FontAsset CreateFrameworkFont()
        {
            var combinedFont = Resources.Load<TMP_FontAsset>("LuoFrameworkFont");
            if (combinedFont != null) return combinedFont;
            var baseFont = TMP_Settings.defaultFontAsset;
            var cjkFallback = Resources.Load<TMP_FontAsset>("LuoCjkFont");
            if (baseFont == null) return cjkFallback;
            if (cjkFallback == null) return baseFont;
            baseFont.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
            if (!baseFont.fallbackFontAssetTable.Contains(cjkFallback)) baseFont.fallbackFontAssetTable.Add(cjkFallback);
            return baseFont;
        }

        private void Update()
        {
            if (pendingDisplaySettings != null && page == Page.Confirm)
            {
                displayConfirmRemaining -= Time.unscaledDeltaTime;
                menuPrefabView?.Approved?.UpdateCountdown(Mathf.Max(0, Mathf.CeilToInt(displayConfirmRemaining)), English);
                if (confirmCountdownText != null)
                    confirmCountdownText.text = T(
                        $"剩余 {Mathf.Max(0, Mathf.CeilToInt(displayConfirmRemaining))} 秒，超时将还原。",
                        $"Reverting in {Mathf.Max(0, Mathf.CeilToInt(displayConfirmRemaining))} seconds.");
                if (displayConfirmRemaining <= 0f)
                {
                    CloseDisplayConfirmation(true);
                    return;
                }
            }
            if (notificationTimer > 0f)
            {
                notificationTimer -= Time.unscaledDeltaTime;
                if (notificationGroup != null)
                {
                    PositionNotification();
                    notificationGroup.alpha = services?.Settings?.Global?.reduceMotion == true
                        ? (notificationTimer > 0f ? 1f : 0f)
                        : Mathf.Clamp01(notificationTimer * 2.5f);
                    if (notificationTimer <= 0f) notificationGroup.gameObject.SetActive(false);
                }
            }
            if (page == Page.Play && services != null && services.CurrentLevel != null)
            {
                float now = Time.unscaledTime;
                if (now - lastShownTime > 0.1f)
                {
                    lastShownTime = now;
                    RefreshPlayHud();
                }
            }
            if (externalInputContextBlocked) return;
            var keyboard = Keyboard.current;
            if (page == Page.Settings && activeRebind == null && keyboard?.rKey.wasPressedThisFrame == true &&
                menuPrefabView?.Approved?.OverlayOpen != true && !IsTextEntryFocused())
            {
                ResetSettingsDraftToDefaults();
                return;
            }
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            if (menuPrefabView?.Approved != null && menuPrefabView.Approved.ClosePreviewFocus()) return;
            if (page != Page.Confirm && menuPrefabView?.Approved != null && menuPrefabView.Approved.CloseOverlay()) return;
            if (activeRebind != null)
            {
                CancelRebind();
                Notify(T("已取消按键重绑定。", "Key rebinding cancelled."), false);
                return;
            }
            if (IsTextEntryFocused())
            {
                EventSystem.current?.SetSelectedGameObject(null);
                return;
            }
            if (page == Page.Play) services?.PauseGame();
            else if (page != Page.Loading && page != Page.Main)
            {
                PlayClick(true);
                GoBack();
            }
        }

        public void Refresh()
        {
            if (services == null) services = LuoGameServices.Instance;
            if (menuPrefabView?.Approved != null) { Render(); return; }
            if (page == Page.Atlas && menuPrefabView != null && menuPrefabView.HasLegacyUtilityPages)
                menuPrefabView.RefreshLegacyUtilityPage(LuoMenuPrefabView.ViewPage.Atlas);
            else if (page == Page.Atlas) RenderAtlasResults();
            else Render();
        }

        public void SetExternalInputContextBlocked(bool blocked)
        {
            externalInputContextBlocked = blocked;
            if (blocked && activeRebind != null) CancelRebind();
            var group = window != null ? window.GetComponent<CanvasGroup>() : null;
            bool allowInput = page != Page.Play && page != Page.Loading && !blocked;
            if (group != null)
            {
                group.interactable = allowInput;
                group.blocksRaycasts = allowInput;
            }
            menuPrefabView?.SetInputAllowed(allowInput && (menuPrefabView.Approved != null ||
                page == Page.Main || page == Page.Chapters || page == Page.Settings));
            if (menuPrefabView?.Approved != null) menuPrefabView.Approved.SetBlocked(!allowInput);
        }

        public void ShowMainMenu()
        {
            pageStack.Clear();
            page = Page.Main;
            if (loadingRoot != null) loadingRoot.SetActive(false);
            Render();
        }

        public void ShowChapterBrowser()
        {
            approvedCatalogLegacy = false;
            approvedCatalogSearch = "";
            approvedCatalogPage = 0;
            pageStack.Clear();
            page = Page.Chapters;
            Render();
        }

        public void MenuContinue() => services?.ContinueGame();
        public void MenuOpenAtlas()
        {
            approvedAtlasReading = false;
            approvedAtlasHistory.Clear();
            Push(Page.Atlas);
        }
        public void MenuOpenRecords() => Push(Page.Records);
        public void MenuOpenAbout() => Push(Page.About);
        public void MenuOpenSettings() => OpenSettings();
        public void MenuQuit() => Confirm(ConfirmAction.Quit);
        public void MenuBack() { PlayClick(true); GoBack(); }

        public void MenuNavigateToLevel(string levelId)
        {
            var row = FlattenLevels().FirstOrDefault(item => string.Equals(item.level.stableId, levelId, StringComparison.OrdinalIgnoreCase));
            if (row == null) return;
            approvedCatalogLegacy = !IsRenderCatalogLevel(row.level);
            approvedCatalogSearch = "";
            approvedCatalogPage = 0;
            selectedCategoryId = row.category.stableId;
            selectedChapterId = row.chapter.stableId;
            selectedLevelId = row.level.stableId;
            if (page == Page.Atlas || page == Page.Records) pageStack.Push(page);
            page = Page.Chapters;
            Render();
        }
        public LuoGlobalSettingsData GetSettingsDraftSnapshot()
        {
            workingSettings ??= services?.Settings?.CloneGlobal();
            return workingSettings;
        }

        public void UpdateSettingsDraft(Action<LuoGlobalSettingsData> update)
        {
            workingSettings ??= services?.Settings?.CloneGlobal();
            update?.Invoke(workingSettings);
        }

        public InputActionAsset GetSettingsRebindActions()
        {
            settingsRebindActions ??= CreateSettingsRebindActions();
            return settingsRebindActions;
        }

        public void ApplySettingsDraft() => ApplySettings();
        public void ResetSettingsDraft() => ResetSettingsDraftToDefaults();
        public void ResetBindingsDraft() => ResetBindings();
        public void RequestDeleteProgress() => Confirm(ConfirmAction.DeleteSave);

        public void MenuSelectCategory(string categoryId)
        {
            selectedCategoryId = categoryId;
            selectedChapterId = null;
            selectedLevelId = null;
            Render();
        }

        public void MenuSelectChapter(string chapterId)
        {
            selectedChapterId = chapterId;
            selectedLevelId = null;
            Render();
        }

        public void MenuSelectLevel(string levelId) => selectedLevelId = levelId;

        public void MenuOpenLevelSettings(string levelId)
        {
            var level = services?.Catalog?.FindLevel(levelId);
            if (level != null) OpenLevelSettings(level);
        }

        public void MenuStartLevel(string levelId) => services?.StartLevel(levelId);

        public void ShowPlay()
        {
            pageStack.Clear();
            page = Page.Play;
            if (loadingRoot != null) loadingRoot.SetActive(false);
            Render();
        }

        public void ShowPause()
        {
            if (page != Page.Pause)
            {
                pageStack.Clear();
                pageStack.Push(Page.Play);
                page = Page.Pause;
            }
            Render();
        }

        public void ShowResults(LuoLevelDefinition level, float seconds, LuoLevelProgress progress, string source)
        {
            resultLevel = level;
            resultTime = seconds;
            resultProgress = progress;
            resultSource = source;
            pageStack.Clear();
            page = Page.Results;
            Render();
        }

        public void ShowLoading(string path)
        {
            page = Page.Loading;
            if (loadingRoot != null) loadingRoot.SetActive(true);
            var level = services?.Catalog?.GetLevels().FirstOrDefault(l => l.scenePath == path);
            if (loadingArt != null)
            {
                loadingArt.sprite = level?.loadingBackground;
                loadingArt.gameObject.SetActive(loadingArt.sprite != null);
                loadingScrim.gameObject.SetActive(loadingArt.sprite != null);
            }
            if (loadingText != null) loadingText.text = T("正在加载内容", "Loading content");
            if (loadingHeading != null) loadingHeading.text = T("加载关卡", "Loading level");
            if (percentageText != null) percentageText.text = string.Empty;
            if (loadingBar != null) loadingBar.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 0);
            Render();
        }

        public void SetLoadingProgress(float progress)
        {
            if (loadingRoot != null) loadingRoot.SetActive(true);
            if (loadingText != null) loadingText.text = T("正在加载内容", "Loading content");
            if (percentageText != null) percentageText.text = Mathf.RoundToInt(progress * 100f) + "%";
            if (loadingBar != null && loadingBarContainer != null)
            {
                var fill = loadingBar.GetComponent<RectTransform>();
                var area = loadingBarContainer.GetComponent<RectTransform>();
                var size = fill.sizeDelta;
                size.x = Mathf.Max(0f, area.rect.width * Mathf.Clamp01(progress));
                fill.sizeDelta = size;
            }
        }

        public void ConfigureStreamingManager(LevelStreamingManager manager)
        {
            if (manager == null) return;
            manager.LoadingRoot = loadingRoot;
            manager.LoadingIcon = loadingIcon;
            manager.ProgressBar = loadingBar;
            manager.ProgressBarContainer = loadingBarContainer;
            manager.LoadingText = loadingText;
            manager.PercentageText = percentageText;
            manager.EnableDebug = false;
        }

        public void ShowError(string message, bool retryAvailable)
        {
            errorMessage = message ?? T("发生未知错误。", "An unknown error occurred.");
            hasRetry = retryAvailable;
            if (loadingRoot != null) loadingRoot.SetActive(false);
            pageStack.Clear();
            page = Page.Error;
            Render();
        }

        public void Notify(string message, bool warning)
        {
            if (notificationText == null) return;
            notificationText.text = message ?? string.Empty;
            notificationText.color = warning ? LuoApprovedMenuView.Orange : LuoApprovedMenuView.White;
            PositionNotification(true);
            notificationGroup.gameObject.SetActive(true);
            notificationGroup.alpha = 1f;
            notificationTimer = 4f;
        }

        private void BuildCanvas()
        {
            var root = new GameObject("LUO Framework Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 100;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var background = MakeImage(root.transform, "FrameworkBackdrop", Ink);
            Stretch(background.rectTransform);
            menuBackdrop = background.gameObject;
            var tint = MakeImage(root.transform, "BackdropTint", new Color(0.07f, 0.12f, 0.16f, 0.78f));
            Stretch(tint.rectTransform);
            backdropTint = tint.gameObject;

            window = MakeRect(root.transform, "FrameworkWindow");
            Stretch(window, new Vector2(0.025f, 0.035f), new Vector2(0.975f, 0.965f));
            window.gameObject.AddComponent<CanvasGroup>();
            windowFrame = window.gameObject.AddComponent<Image>();
            windowFrame.color = new Color(0.06f, 0.09f, 0.12f, 0.96f);

            var header = MakeRect(window, "Header");
            headerRoot = header.gameObject;
            Stretch(header, new Vector2(0.025f, 0.885f), new Vector2(0.975f, 0.99f));
            MakeImage(header, "HeaderLine", Line, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 2f));
            titleText = MakeText(header, "PageTitle", 34, White, TextAlignmentOptions.Left, new Vector2(0f, 0.35f), new Vector2(0.58f, 1f));
            subtitleText = MakeText(header, "PageSubtitle", 17, Muted, TextAlignmentOptions.Left, new Vector2(0f, 0f), new Vector2(0.75f, 0.38f));
            backButton = CreateButton(header, T("返回", "Back"), GoBack, true, 46, 0.84f, 0.18f, 0.98f, 0.88f, cancelSound: true);

            body = MakeRect(window, "PageBody");
            Stretch(body, new Vector2(0.025f, 0.07f), new Vector2(0.975f, 0.86f));

            footerText = MakeText(window, "PageFooter", 15, Muted, TextAlignmentOptions.Left, new Vector2(0.025f, 0.005f), new Vector2(0.75f, 0.055f));
        }

        private void BuildLoadingOverlay()
        {
            loadingRoot = MakeImage(canvas.transform, "LoadingOverlay", Color.black).gameObject;
            Stretch(loadingRoot.GetComponent<RectTransform>());
            loadingArt = MakeImage(loadingRoot.transform, "LoadingArt", Color.white, Vector2.zero, Vector2.one);
            loadingArt.preserveAspect = true; loadingArt.raycastTarget = false;
            loadingScrim = MakeImage(loadingRoot.transform, "LoadingScrim", new Color(0, 0, 0, .85f), Vector2.zero, Vector2.one);
            loadingScrim.raycastTarget = false;
            loadingArt.gameObject.SetActive(false); loadingScrim.gameObject.SetActive(false);
            loadingIcon = MakeImage(loadingRoot.transform, "LoadingAccent", LuoApprovedMenuView.Orange).gameObject;
            SetAnchors(loadingIcon.GetComponent<RectTransform>(), new Vector2(.5f, .67f), new Vector2(.5f, .67f), new Vector2(-4, -4), new Vector2(4, 4));
            loadingHeading = MakeText(loadingRoot.transform, "LoadingHeading", 32, LuoApprovedMenuView.White, TextAlignmentOptions.Center, new Vector2(.2f, .57f), new Vector2(.8f, .64f));
            var approvedFont = Resources.Load<TMP_FontAsset>("Menu/LuoApprovedSans");
            if (approvedFont != null) loadingHeading.font = approvedFont;
            loadingHeading.text = T("加载关卡", "Loading level");
            loadingText = MakeLegacyText(loadingRoot.transform, "LoadingStatus", 19, new Color(.75f, .75f, .75f), TextAnchor.MiddleCenter);
            if (approvedFont != null && approvedFont.sourceFontFile != null) loadingText.font = approvedFont.sourceFontFile;
            SetAnchors(loadingText.rectTransform, new Vector2(.2f, .50f), new Vector2(.8f, .55f), Vector2.zero, Vector2.zero);
            loadingBarContainer = MakeImage(loadingRoot.transform, "LoadingBarContainer", new Color(1, 1, 1, .025f)).gameObject;
            loadingBarContainer.GetComponent<Image>().raycastTarget = false;
            SetAnchors(loadingBarContainer.GetComponent<RectTransform>(), new Vector2(.25f, .465f), new Vector2(.75f, .468f), Vector2.zero, Vector2.zero);
            loadingBar = MakeImage(loadingBarContainer.transform, "LoadingProgress", LuoApprovedMenuView.Orange).gameObject;
            loadingBar.GetComponent<Image>().raycastTarget = false;
            SetAnchors(loadingBar.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            loadingBar.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            percentageText = MakeLegacyText(loadingRoot.transform, "LoadingPercentage", 16, LuoApprovedMenuView.White, TextAnchor.MiddleRight);
            SetAnchors(percentageText.rectTransform, new Vector2(.25f, .41f), new Vector2(.75f, .45f), Vector2.zero, Vector2.zero);
            loadingRoot.SetActive(false);
        }

        private void BuildNotification()
        {
            var panel = MakeImage(canvas.transform, "Notification", new Color(.008f, .008f, .008f, .98f));
            panel.raycastTarget = false;
            notificationGroup = panel.gameObject.AddComponent<CanvasGroup>();
            notificationGroup.blocksRaycasts = false;
            notificationGroup.interactable = false;
            PositionNotification(true);
            var accent = MakeImage(panel.transform, "NotificationAccent", LuoApprovedMenuView.Orange);
            accent.raycastTarget = false;
            LuoApprovedMenuView.Place(accent.rectTransform, 0, 20, 28, 3);
            var rule = MakeImage(panel.transform, "NotificationRule", new Color(1, 1, 1, .025f));
            rule.raycastTarget = false;
            LuoApprovedMenuView.Place(rule.rectTransform, 19, 43, 704, 1);
            notificationText = MakeText(panel.transform, "NotificationText", 22, LuoApprovedMenuView.White, TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.one);
            var approvedFont = Resources.Load<TMP_FontAsset>("Menu/LuoApprovedSans");
            if (approvedFont != null) notificationText.font = approvedFont;
            notificationText.margin = new Vector4(47, 0, 14, 0);
            notificationText.textWrappingMode = TextWrappingModes.NoWrap;
            notificationText.overflowMode = TextOverflowModes.Ellipsis;
            notificationGroup.alpha = 0f;
            panel.gameObject.SetActive(false);
        }

        private void PositionNotification(bool force = false)
        {
            if (canvas == null || notificationGroup == null) return;
            var canvasRect = (RectTransform)canvas.transform;
            var size = canvasRect.rect.size;
            if (size.x <= 0 || size.y <= 0 || (!force && size == notificationCanvasSize)) return;
            notificationCanvasSize = size;
            float scale = Mathf.Min(size.x / LuoApprovedMenuView.DesignSize.x, size.y / LuoApprovedMenuView.DesignSize.y);
            var rect = (RectTransform)notificationGroup.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(723, 44);
            rect.localScale = Vector3.one * scale;
            rect.anchoredPosition = new Vector2((56 - 1672 / 2f) * scale, (941 / 2f - 778) * scale);
        }

        private void BuildUiAudio()
        {
            uiAudio = gameObject.AddComponent<AudioSource>();
            uiAudio.playOnAwake = false;
            uiAudio.ignoreListenerPause = true;
            clickClip = MakeTone("LUO_UI_Click", 720f, 0.055f);
            cancelClip = MakeTone("LUO_UI_Cancel", 440f, 0.075f);
        }

        private void BuildSubtitleOverlay()
        {
            if (!Manager.TryGet<SubtitleManager>(out var manager) || manager == null ||
                (manager.SubtitleContainer != null && manager.SubtitleText != null)) return;
            var panel = MakeImage(canvas.transform, "FrameworkSubtitleContainer", new Color(0.02f, 0.04f, 0.06f, 0.82f));
            SetAnchors(panel.rectTransform, new Vector2(0.16f, 0.105f), new Vector2(0.84f, 0.19f), Vector2.zero, Vector2.zero);
            panel.raycastTarget = false;
            var text = MakeText(panel.transform, "FrameworkSubtitleText", 23, White, TextAlignmentOptions.Center, new Vector2(0.025f, 0.05f), new Vector2(0.975f, 0.95f));
            text.margin = new Vector4(12f, 5f, 12f, 5f);
            manager.SubtitleContainer = panel.gameObject;
            manager.SubtitleText = text;
            panel.gameObject.SetActive(false);
        }

        private static AudioClip MakeTone(string clipName, float frequency, float seconds)
        {
            const int rate = 24000;
            int count = Mathf.CeilToInt(rate * seconds);
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float fade = 1f - i / (float)count;
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * i / rate) * fade * 0.07f;
            }
            var clip = AudioClip.Create(clipName, count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void Render()
        {
            if (menuPrefabView != null && menuPrefabView.Approved != null && page != Page.Play && page != Page.Loading)
            {
                RenderApproved();
                return;
            }
            if (services == null) services = LuoGameServices.Instance;
            if (body == null || titleText == null) return;
            foreach (Transform child in body) Destroy(child.gameObject);
            bool isPlay = page == Page.Play;
            bool usesPrefabPage = menuPrefabView != null && (page == Page.Main || page == Page.Chapters || page == Page.Settings ||
                (menuPrefabView.HasLegacyUtilityPages && (page == Page.Atlas || page == Page.Records)));
            bool showMenuBackground = page == Page.Main || page == Page.Chapters || page == Page.Settings || page == Page.Atlas || page == Page.Records || page == Page.About || page == Page.Technical || page == Page.Confirm || page == Page.Error;
            bool showWindow = page != Page.Loading;
            window.gameObject.SetActive(showWindow && !usesPrefabPage);
            if (menuPrefabView != null)
            {
                menuPrefabView.SetPage(page switch
                {
                    Page.Main => LuoMenuPrefabView.ViewPage.Home,
                    Page.Chapters => LuoMenuPrefabView.ViewPage.Chapters,
                    Page.Settings => LuoMenuPrefabView.ViewPage.Settings,
                    Page.Atlas => LuoMenuPrefabView.ViewPage.Atlas,
                    Page.Records => LuoMenuPrefabView.ViewPage.Records,
                    _ => LuoMenuPrefabView.ViewPage.Hidden
                });
                menuPrefabView.SetInputAllowed(!externalInputContextBlocked && usesPrefabPage);
            }
            if (menuBackdrop != null) menuBackdrop.SetActive(!isPlay && !showMenuBackground);
            if (backdropTint != null) backdropTint.SetActive(!isPlay && !showMenuBackground);
            if (headerRoot != null) headerRoot.SetActive(!isPlay && !usesPrefabPage);
            if (footerText != null) footerText.gameObject.SetActive(!isPlay && !usesPrefabPage);
            if (windowFrame != null) windowFrame.color = isPlay ? new Color(0f, 0f, 0f, 0f) : showMenuBackground ? new Color(0.025f, 0.05f, 0.07f, 0.52f) : new Color(0.06f, 0.09f, 0.12f, 0.96f);
            if (loadingRoot != null && page != Page.Loading) loadingRoot.SetActive(false);
            string title = string.Empty;
            string subtitle = string.Empty;
            switch (page)
            {
                case Page.Main: title = T("LUO · 游戏入口", "LUO · Game Hub"); subtitle = T("从章节进入测试场景，进度按稳定 ID 保存。", "Choose a chapter and test scene. Progress uses stable IDs."); if (usesPrefabPage) menuPrefabView.RefreshHome(English); else RenderMain(); break;
                case Page.Chapters: title = T("章节浏览", "Chapter Browser"); subtitle = T("分类 → 章节 → 关卡；未发布内容不会绕过限制。", "Category → chapter → level. Unpublished entries stay locked."); if (usesPrefabPage) RenderPrefabChapters(); else RenderChapters(); break;
                case Page.LevelSettings: title = T("进入设置", "Entry Settings"); subtitle = T("这些选项只作用于本次游玩。", "These options apply to this session."); RenderLevelSettings(); break;
                case Page.Pause: title = T("已暂停", "Paused"); subtitle = services?.CurrentLevel != null ? DisplayName(services.CurrentLevel) : string.Empty; RenderPause(); break;
                case Page.Results: title = T("关卡结算", "Level Complete"); subtitle = resultLevel != null ? DisplayName(resultLevel) : string.Empty; RenderResults(); break;
                case Page.Settings: title = T("游戏设置", "Game Settings"); subtitle = T("应用后从菜单与暂停页使用同一组全局偏好。", "Applied preferences are shared by menu and pause settings."); RenderSettings(); break;
                case Page.Atlas:
                    title = T("渲染图鉴", "Render Atlas"); subtitle = T("可按编号、中英文名和缩写检索。", "Search by number, Chinese or English name, and abbreviation.");
                    if (!usesPrefabPage) RenderAtlas();
                    break;
                case Page.Records:
                    title = T("游戏记录", "Records"); subtitle = T("完成状态、最佳成绩与最近游玩。", "Completion state, best times, and recent plays.");
                    if (!usesPrefabPage) RenderRecords();
                    break;
                case Page.About: title = T("关于 LUO", "About LUO"); subtitle = T("空间、渲染与运动系统的测试框架。", "A framework for spatial, rendering, and movement experiments."); RenderAbout(); break;
                case Page.Technical: title = T("关卡信息", "Level Information"); subtitle = services?.CurrentLevel != null ? DisplayName(services.CurrentLevel) : string.Empty; RenderTechnical(); break;
                case Page.Confirm: title = T("确认操作", "Confirm Action"); subtitle = T("请确认后继续。", "Confirm before continuing."); RenderConfirm(); break;
                case Page.Play: title = string.Empty; RenderPlayHud(); break;
                case Page.Error: title = T("加载失败", "Could not load"); subtitle = T("可以重试，或回到主菜单。", "Retry the operation or return to the main menu."); RenderError(); break;
            }
            titleText.text = title;
            subtitleText.text = subtitle;
            backButton.gameObject.SetActive(!usesPrefabPage && page != Page.Main && page != Page.Play && page != Page.Loading);
            footerText.text = page == Page.Play
                ? T("Esc 暂停 · GOKZ 速度与计时由现有 GokzHud 提供", "Esc pauses · GokzHud owns the existing speed and timer displays")
                : T("LUO Game Framework  ·  Unity 6.6", "LUO Game Framework  ·  Unity 6.6");
            menuPrefabView?.ApplyAccessibilityPreferences();
            if (presentationRoutine != null) StopCoroutine(presentationRoutine);
            bool animate = showWindow && services?.Settings?.Global?.reduceMotion != true;
            presentationRoutine = StartCoroutine(PresentPage(animate));
        }

        private IEnumerator PresentPage(bool animate)
        {
            var group = menuPrefabView != null && menuPrefabView.gameObject.activeSelf &&
                        (page == Page.Main || page == Page.Chapters || page == Page.Settings ||
                         (menuPrefabView.HasLegacyUtilityPages && (page == Page.Atlas || page == Page.Records)))
                ? menuPrefabView.GetComponent<CanvasGroup>()
                : window.GetComponent<CanvasGroup>();
            if (group == null) yield break;
            bool allowInput = page != Page.Play && page != Page.Loading && !externalInputContextBlocked;
            group.alpha = animate ? 0f : 1f;
            group.interactable = allowInput && !animate;
            group.blocksRaycasts = allowInput && !animate;
            if (animate)
            {
                float elapsed = 0f;
                while (elapsed < 0.14f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    group.alpha = Mathf.Clamp01(elapsed / 0.14f);
                    yield return null;
                }
                group.alpha = 1f;
            }
            allowInput = page != Page.Play && page != Page.Loading && !externalInputContextBlocked;
            group.interactable = allowInput;
            group.blocksRaycasts = allowInput;
            bool viewActive = menuPrefabView != null && menuPrefabView.gameObject.activeInHierarchy &&
                              (page == Page.Main || page == Page.Chapters || page == Page.Settings ||
                               (menuPrefabView.HasLegacyUtilityPages && (page == Page.Atlas || page == Page.Records)));
            if (!allowInput || (!window.gameObject.activeInHierarchy && !viewActive))
            {
                presentationRoutine = null;
                yield break;
            }
            yield return null;
            var focusRoot = viewActive ? menuPrefabView.transform : window.transform;
            var first = focusRoot.GetComponentsInChildren<Selectable>(false).FirstOrDefault(x => x != null && x.IsInteractable());
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first != null ? first.gameObject : null);
            presentationRoutine = null;
        }

        private void RenderMain()
        {
            var left = MakeImage(body, "MainMenuActions", Panel);
            SetAnchors(left.rectTransform, new Vector2(0.015f, 0.055f), new Vector2(0.36f, 0.96f), Vector2.zero, Vector2.zero);
            AddInset(left.rectTransform, 24f);
            MakeText(left.transform, "MainMenuTitle", 30, Accent, TextAlignmentOptions.Left, new Vector2(0.04f, 0.86f), new Vector2(0.96f, 0.98f)).text = T("开始探索", "Start Exploring");
            var list = MakeRect(left.transform, "MainMenuButtonList");
            SetAnchors(list, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.85f), Vector2.zero, Vector2.zero);
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 9f;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;

            bool canContinue = services != null && !string.IsNullOrWhiteSpace(services.Progress.LastLevelId) && services.Catalog?.FindLevel(services.Progress.LastLevelId) != null;
            CreateButton(list, T("继续游戏", "Continue"), () => services?.ContinueGame(), canContinue, 62, highlighted: true);
            CreateButton(list, T("章节选择", "Chapters"), ShowChapterBrowser, true, 58);
            CreateButton(list, T("渲染图鉴", "Render Atlas"), () => Push(Page.Atlas), true, 58);
            CreateButton(list, T("游戏记录", "Records"), () => Push(Page.Records), true, 58);
            CreateButton(list, T("游戏设置", "Settings"), OpenSettings, true, 58);
            CreateButton(list, T("关于", "About"), () => Push(Page.About), true, 58);
            CreateButton(list, T("退出游戏", "Quit"), () => Confirm(ConfirmAction.Quit), true, 58, danger: true);

            var hero = MakeImage(body, "MainMenuHero", PanelLight);
            SetAnchors(hero.rectTransform, new Vector2(0.38f, 0.055f), new Vector2(0.985f, 0.96f), Vector2.zero, Vector2.zero);
            AddInset(hero.rectTransform, 56f);
            MakeText(hero.transform, "Brand", 92, White, TextAlignmentOptions.Left, new Vector2(0.035f, 0.67f), new Vector2(0.95f, 0.96f)).text = "LUO";
            MakeText(hero.transform, "BrandLine", 26, Accent, TextAlignmentOptions.Left, new Vector2(0.04f, 0.58f), new Vector2(0.95f, 0.69f)).text = T("空间 · 渲染 · 运动", "Space · Rendering · Movement");
            MakeText(hero.transform, "BrandDescription", 23, White, TextAlignmentOptions.TopLeft, new Vector2(0.04f, 0.31f), new Vector2(0.8f, 0.55f)).text = T(
                "从一个可重复的测试场景开始。\n目录、设置、暂停、进度和结算共用同一套流程。\n现有 Player、传送门和 GOKZ 行为保持原连接。",
                "Start in a repeatable test scene.\nCatalog, settings, pause, progress, and results share one flow.\nExisting Player, portal, and GOKZ wiring stays in place.");
            MakeText(hero.transform, "VersionLine", 17, Muted, TextAlignmentOptions.Left, new Vector2(0.04f, 0.08f), new Vector2(0.8f, 0.17f)).text = "LUO Framework  ·  0.1  ·  Unity 6.6";
        }

        private void RenderChapters()
        {
            var catalog = services?.Catalog;
            if (catalog == null) { EmptyState(T("尚未加载游戏目录。", "The game catalog is not loaded.")); return; }
            var categories = (catalog.categories ?? Array.Empty<LuoCategoryDefinition>()).Where(x => x != null).OrderBy(x => x.sortOrder).ToList();
            if (categories.Count == 0) { EmptyState(T("目录中暂无分类。", "The catalog has no categories yet.")); return; }
            if (categories.All(x => x.stableId != selectedCategoryId)) selectedCategoryId = categories[0].stableId;
            var category = categories.First(x => x.stableId == selectedCategoryId);
            var chapters = (category.chapters ?? Array.Empty<LuoChapterDefinition>()).Where(x => x != null).OrderBy(x => x.sortOrder).ToList();
            if (chapters.All(x => x.stableId != selectedChapterId)) selectedChapterId = chapters.FirstOrDefault()?.stableId;
            var chapter = chapters.FirstOrDefault(x => x.stableId == selectedChapterId);
            var levels = (chapter?.levels ?? Array.Empty<LuoLevelDefinition>()).Where(x => x != null).OrderBy(x => x.sortOrder).ToList();
            if (levels.All(x => x.stableId != selectedLevelId)) selectedLevelId = levels.FirstOrDefault()?.stableId;
            var level = levels.FirstOrDefault(x => x.stableId == selectedLevelId);

            var categoryList = CreateListPanel(body, "CategoryColumn", new Vector2(0f, 0f), new Vector2(0.245f, 1f), T("技术分类", "Categories"), out var categoryScrollRect);
            categoryScrollRect.verticalNormalizedPosition = categoryScroll;
            categoryScrollRect.onValueChanged.AddListener(_ => categoryScroll = categoryScrollRect.verticalNormalizedPosition);
            foreach (var item in categories)
            {
                int count = (item.chapters ?? Array.Empty<LuoChapterDefinition>()).SelectMany(c => c.levels ?? Array.Empty<LuoLevelDefinition>()).Count(l => l != null && l.status == LuoContentStatus.Published);
                int done = (item.chapters ?? Array.Empty<LuoChapterDefinition>()).Where(c => c != null && c.status == LuoContentStatus.Published)
                    .Count(c => services.Progress.IsContentComplete(c.stableId));
                string foldMark = collapsedCategoryIds.Contains(item.stableId) ? "+" : "-";
                CreateListButton(categoryList, $"{foldMark}  {item.displayNumber}  {DisplayName(item)}\n{count} {T("个测试条目", "test entries")} · {done}/{Math.Max(1, item.chapters?.Length ?? 0)} {T("章完成", "chapters done")}", () =>
                {
                    if (string.Equals(selectedCategoryId, item.stableId, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!collapsedCategoryIds.Add(item.stableId)) collapsedCategoryIds.Remove(item.stableId);
                    }
                    else
                    {
                        selectedCategoryId = item.stableId;
                        collapsedCategoryIds.Remove(item.stableId);
                    }
                    selectedChapterId = null;
                    selectedLevelId = null;
                    Render();
                }, item.stableId == selectedCategoryId, 78);
            }

            var chapterList = CreateListPanel(body, "ChapterColumn", new Vector2(0.26f, 0f), new Vector2(0.56f, 1f), T("章节与关卡", "Chapters & Levels"), out var chapterScrollRect);
            chapterScrollRect.verticalNormalizedPosition = chapterScroll;
            chapterScrollRect.onValueChanged.AddListener(_ => chapterScroll = chapterScrollRect.verticalNormalizedPosition);
            if (collapsedCategoryIds.Contains(category.stableId))
                AddEmptyText(chapterList, T("分类已折叠。再次选择左侧分类以展开章节。", "Category collapsed. Select it again to expand its chapters."));
            else if (chapters.Count == 0) AddEmptyText(chapterList, T("该分类暂无章节。", "No chapters in this category yet."));
            else foreach (var item in chapters)
            {
                CreateListButton(chapterList, $"{item.displayNumber}  {DisplayName(item)}\n{ChapterProgress(item)}", () =>
                {
                    selectedChapterId = item.stableId;
                    selectedLevelId = null;
                    Render();
                }, item.stableId == selectedChapterId, 72, section: true);
                foreach (var child in (item.levels ?? Array.Empty<LuoLevelDefinition>()).Where(x => x != null).OrderBy(x => x.sortOrder))
                {
                    string reason = string.Empty;
                    bool available = catalog.IsPublishedAndUnlocked(child, services.Progress, out reason, English);
                    string status = StatusName(child, available, reason);
                    CreateListButton(chapterList, $"    {child.displayNumber}  {DisplayName(child)}\n{status}", () =>
                    {
                        selectedChapterId = item.stableId;
                        selectedLevelId = child.stableId;
                        Render();
                    }, child.stableId == selectedLevelId, 61);
                }
            }

            var detail = MakeImage(body, "LevelDetailColumn", Panel);
            SetAnchors(detail.rectTransform, new Vector2(0.575f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            AddInset(detail.rectTransform, 26f);
            MakeText(detail.transform, "DetailHeading", 22, Accent, TextAlignmentOptions.Left, new Vector2(0f, 0.9f), new Vector2(1f, 1f)).text = T("关卡详情", "Level Details");
            if (level == null)
            {
                MakeText(detail.transform, "NoLevel", 20, Muted, TextAlignmentOptions.TopLeft, new Vector2(0f, 0.52f), new Vector2(1f, 0.85f)).text = T("选择一个关卡查看简介、条件和成绩。", "Select a level to see its description, requirements, and records.");
                return;
            }
            bool canStart = catalog.IsPublishedAndUnlocked(level, services.Progress, out string why, English) && !string.IsNullOrWhiteSpace(level.scenePath);
            string statusText = StatusName(level, canStart, why);
            MakeText(detail.transform, "Number", 18, Warm, TextAlignmentOptions.Left, new Vector2(0f, 0.84f), new Vector2(0.98f, 0.9f)).text = level.displayNumber;
            MakeText(detail.transform, "LevelName", 30, White, TextAlignmentOptions.Left, new Vector2(0f, 0.76f), new Vector2(0.98f, 0.85f)).text = DisplayName(level);
            MakeText(detail.transform, "LevelMeta", 16, Muted, TextAlignmentOptions.Left, new Vector2(0f, 0.69f), new Vector2(0.98f, 0.76f)).text = $"{statusText}  ·  {T("难度", "Difficulty")}: {DifficultyName(level.difficulty)}  ·  {T("预计", "Est.")} {FormatDuration(level.estimatedDurationSeconds)}";
            MakeText(detail.transform, "LevelDescription", 19, White, TextAlignmentOptions.TopLeft, new Vector2(0f, 0.51f), new Vector2(0.98f, 0.67f)).text = level.GetDescription(English);
            string prerequisites = (level.prerequisiteIds ?? Array.Empty<string>()).Length == 0
                ? T("无前置条件", "No prerequisites")
                : T("前置：", "Prerequisites: ") + string.Join(", ", level.prerequisiteIds);
            var record = services.Progress.GetLevel(level.stableId);
            string best = record != null && record.bestTimeSeconds >= 0f ? FormatDuration(record.bestTimeSeconds) : T("暂无成绩", "No time yet");
            MakeText(detail.transform, "LevelProgress", 17, Muted, TextAlignmentOptions.TopLeft, new Vector2(0f, 0.34f), new Vector2(0.98f, 0.49f)).text = $"{prerequisites}\n{T("进度", "Progress")}: {ProgressName(level)}  ·  {T("最佳", "Best")}: {best}";
            if (level.previewImage != null)
            {
                var preview = MakeImage(detail.transform, "LevelPreview", PanelLight);
                preview.sprite = level.previewImage;
                preview.preserveAspect = true;
                SetAnchors(preview.rectTransform, new Vector2(0.72f, 0.31f), new Vector2(0.98f, 0.48f), Vector2.zero, Vector2.zero);
            }
            CreateButton(detail.transform, services.Progress.IsFavorite(level.stableId) ? T("★ 已收藏", "★ Favorite") : T("☆ 收藏", "☆ Favorite"), () =>
            {
                services.Progress.ToggleFavorite(level.stableId);
                Render();
            }, true, 42, 0f, 0.19f, 0.3f, 0.28f);
            CreateButton(detail.transform, T("关卡设置", "Entry Settings"), () => OpenLevelSettings(level), true, 50, 0.34f, 0.19f, 0.65f, 0.28f);
            CreateButton(detail.transform, T("开始关卡", "Start Level"), () =>
            {
                if (services.StartLevel(level.stableId)) page = Page.Loading;
            }, canStart, 58, 0.69f, 0.19f, 1f, 0.28f, highlighted: true);
            if (!canStart && !string.IsNullOrEmpty(why))
                MakeText(detail.transform, "LockReason", 16, Warm, TextAlignmentOptions.Left, new Vector2(0f, 0.06f), new Vector2(1f, 0.16f)).text = why;
        }

        private void RenderPrefabChapters()
        {
            var catalog = services?.Catalog;
            var categories = (catalog?.categories ?? Array.Empty<LuoCategoryDefinition>())
                .Where(x => x != null).OrderBy(x => x.sortOrder).ToArray();
            if (categories.Length == 0)
            {
                menuPrefabView.RefreshChapters(services, English, categories, null, null, null, null,
                    MenuSelectCategory, MenuSelectChapter, MenuSelectLevel, MenuOpenLevelSettings, MenuStartLevel);
                return;
            }
            if (!categories.Any(x => string.Equals(x.stableId, selectedCategoryId, StringComparison.OrdinalIgnoreCase)))
                selectedCategoryId = categories[0].stableId;
            var category = categories.First(x => string.Equals(x.stableId, selectedCategoryId, StringComparison.OrdinalIgnoreCase));
            var chapters = (category.chapters ?? Array.Empty<LuoChapterDefinition>()).Where(x => x != null).OrderBy(x => x.sortOrder).ToArray();
            if (!chapters.Any(x => string.Equals(x.stableId, selectedChapterId, StringComparison.OrdinalIgnoreCase)))
                selectedChapterId = chapters.FirstOrDefault()?.stableId;
            var chapter = chapters.FirstOrDefault(x => string.Equals(x.stableId, selectedChapterId, StringComparison.OrdinalIgnoreCase));
            var levels = (chapter?.levels ?? Array.Empty<LuoLevelDefinition>()).Where(x => x != null).OrderBy(x => x.sortOrder).ToArray();
            if (!levels.Any(x => string.Equals(x.stableId, selectedLevelId, StringComparison.OrdinalIgnoreCase)))
                selectedLevelId = levels.FirstOrDefault()?.stableId;
            menuPrefabView.RefreshChapters(services, English, categories, chapter, selectedCategoryId, selectedChapterId, selectedLevelId,
                MenuSelectCategory, MenuSelectChapter, MenuSelectLevel, MenuOpenLevelSettings, MenuStartLevel);
        }

        private void RenderLevelSettings()
        {
            var level = FindSelectedLevel() ?? services?.CurrentLevel;
            if (level == null) { EmptyState(T("请先选择一个关卡。", "Choose a level first.")); return; }
            sessionDraft ??= LuoLevelSessionOptions.From(services.Settings.Global, level);
            var card = MakeImage(body, "EntrySettingsCard", Panel);
            SetAnchors(card.rectTransform, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.96f), Vector2.zero, Vector2.zero);
            AddInset(card.rectTransform, 32f);
            MakeText(card.transform, "EntrySettingsLevel", 28, Accent, TextAlignmentOptions.Left, new Vector2(0f, 0.88f), new Vector2(1f, 0.98f)).text = $"{level.displayNumber}  {DisplayName(level)}";
            MakeText(card.transform, "ModeDescription", 19, White, TextAlignmentOptions.Left, new Vector2(0f, 0.79f), new Vector2(1f, 0.87f)).text = T("模式：标准（首版唯一开放）", "Mode: Standard (the only mode enabled in this first release)");
            MakeText(card.transform, "TechSummary", 18, Muted, TextAlignmentOptions.TopLeft, new Vector2(0f, 0.62f), new Vector2(1f, 0.77f)).text = level.GetTechnicalNotes(English);
            string pointInfo = string.Join("  ·  ", new[] { level.startPointId }.Concat(level.checkpointIds ?? Array.Empty<string>()).Where(x => !string.IsNullOrWhiteSpace(x)));
            MakeText(card.transform, "CheckpointSummary", 17, Muted, TextAlignmentOptions.Left, new Vector2(0f, 0.54f), new Vector2(1f, 0.61f)).text = T("起点与检查点：", "Start and checkpoints: ") + (string.IsNullOrEmpty(pointInfo) ? T("起点", "Start") : pointInfo);
            var locations = new[] { level.startPointId }.Concat(level.checkpointIds ?? Array.Empty<string>())
                .Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (locations.Length > 1)
            {
                CreateButton(card.transform, T("出生位置：", "Start point: ") + sessionDraft.startPointId, () =>
                {
                    int index = Array.FindIndex(locations, x => string.Equals(x, sessionDraft.startPointId, StringComparison.OrdinalIgnoreCase));
                    sessionDraft.startPointId = locations[(index + 1 + locations.Length) % locations.Length];
                    Render();
                }, true, 44, 0f, 0.47f, 1f, 0.53f);
            }

            if (level.allowTimerHudSetting && !level.overrideTimerHud) CreateToggleRow(card.transform, T("显示计时", "Show timer"), sessionDraft.showTimer, value => { sessionDraft.showTimer = value; sessionDraft.overrideTimerSetting = true; }, 0.39f);
            else CreateLockedRow(card.transform, T("显示计时", "Show timer"), level.overrideTimerHud
                ? (level.showTimerHud ? T("本关强制显示", "Forced on for this level") : T("本关强制隐藏", "Forced off for this level"))
                : T("本关不允许覆盖此项", "This level does not allow this override"), 0.39f);
            if (level.allowSpeedHudSetting && !level.overrideSpeedHud) CreateToggleRow(card.transform, T("显示速度", "Show speed"), sessionDraft.showSpeed, value => { sessionDraft.showSpeed = value; sessionDraft.overrideSpeedSetting = true; }, 0.31f);
            else CreateLockedRow(card.transform, T("显示速度", "Show speed"), level.overrideSpeedHud
                ? (level.showSpeedHud ? T("本关强制显示", "Forced on for this level") : T("本关强制隐藏", "Forced off for this level"))
                : T("本关不允许覆盖此项", "This level does not allow this override"), 0.31f);
            if (level.allowMovementDataSetting && !level.overrideMovementDataHud) CreateToggleRow(card.transform, T("显示移动数据", "Show movement data"), sessionDraft.showMovementData, value => { sessionDraft.showMovementData = value; sessionDraft.overrideMovementDataSetting = true; }, 0.23f);
            else CreateLockedRow(card.transform, T("显示移动数据", "Show movement data"), T("本关不允许覆盖此项", "This level does not allow this override"), 0.23f);
            if (level.allowTipsSetting && !level.overrideTips) CreateToggleRow(card.transform, T("显示操作提示", "Show control tips"), sessionDraft.showTips, value => { sessionDraft.showTips = value; sessionDraft.overrideTipsSetting = true; }, 0.15f);
            else CreateLockedRow(card.transform, T("显示操作提示", "Show control tips"), T("本关不允许覆盖此项", "This level does not allow this override"), 0.15f);
            if (level.allowAutoSaveSetting) CreateToggleRow(card.transform, T("自动保存检查点", "Autosave checkpoints"), sessionDraft.autoSave, value => { sessionDraft.autoSave = value; sessionDraft.overrideAutoSaveSetting = true; }, 0.07f);
            else CreateLockedRow(card.transform, T("自动保存检查点", "Autosave checkpoints"), T("本关不允许覆盖此项", "This level does not allow this override"), 0.07f);

            CreateButton(card.transform, T("恢复全局默认", "Use global defaults"), () =>
            {
                sessionDraft = LuoLevelSessionOptions.From(services.Settings.Global, level);
                Render();
            }, true, 48, 0f, 0.005f, 0.28f, 0.065f);
            CreateButton(card.transform, T("开始", "Start"), () =>
            {
                if (services.StartLevel(level.stableId, false, sessionDraft)) page = Page.Loading;
            }, true, 54, 0.68f, 0.005f, 1f, 0.065f, highlighted: true);
        }

        private void RenderPause()
        {
            var card = MakeImage(body, "PausePanel", Panel);
            SetAnchors(card.rectTransform, new Vector2(0.22f, 0.035f), new Vector2(0.78f, 0.965f), Vector2.zero, Vector2.zero);
            AddInset(card.rectTransform, 28f);
            var list = MakeRect(card.transform, "PauseActions");
            SetAnchors(list, new Vector2(0.06f, 0.03f), new Vector2(0.94f, 0.97f), Vector2.zero, Vector2.zero);
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f; layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            CreateButton(list, T("继续", "Resume"), () => services.ResumeFromPause(), true, 52, highlighted: true);
            CreateButton(list, T("重新开始", "Restart"), () => Confirm(ConfirmAction.ReturnMenu, T("重新开始当前关卡？", "Restart this level?"), () => services.RestartCurrentLevel()), true, 48);
            CreateButton(list, T("读取检查点", "Load checkpoint"), () => services.LoadCurrentCheckpoint(), services.CurrentLevel != null && (services.CurrentLevel.checkpointIds ?? Array.Empty<string>()).Length > 0, 48);
            CreateButton(list, T("章节信息", "Chapter information"), OpenTechnical, true, 48);
            CreateButton(list, T("关卡设置", "Level settings"), () => OpenLevelSettings(services.CurrentLevel), true, 48);
            CreateButton(list, T("全局设置", "Global settings"), OpenSettings, true, 48);
            CreateButton(list, T("返回章节", "Return to chapters"), () => Confirm(ConfirmAction.ReturnMenu, T("返回章节目录？", "Return to the chapter browser?"), ReturnToChapters), true, 48);
            CreateButton(list, T("返回主菜单", "Return to main menu"), () => Confirm(ConfirmAction.ReturnMenu, T("返回主菜单？", "Return to the main menu?"), () => services.ReturnToMainMenu()), true, 48);
            CreateButton(list, T("退出游戏", "Quit"), () => Confirm(ConfirmAction.Quit), true, 48, danger: true);
        }

        private void RenderResults()
        {
            var card = MakeImage(body, "ResultsCard", Panel);
            SetAnchors(card.rectTransform, new Vector2(0.14f, 0.06f), new Vector2(0.86f, 0.94f), Vector2.zero, Vector2.zero);
            AddInset(card.rectTransform, 42f);
            MakeText(card.transform, "ResultHeadline", 36, Accent, TextAlignmentOptions.Center, new Vector2(0.05f, 0.79f), new Vector2(0.95f, 0.95f)).text = T("测试完成", "Test complete");
            MakeText(card.transform, "ResultTime", 64, White, TextAlignmentOptions.Center, new Vector2(0.05f, 0.58f), new Vector2(0.95f, 0.78f)).text = FormatDuration(resultTime);
            string bestText = resultProgress != null && resultProgress.bestTimeSeconds >= 0f ? FormatDuration(resultProgress.bestTimeSeconds) : T("未记录", "Not recorded");
            int attempts = resultProgress?.attempts ?? 0;
            int checkpoints = resultProgress?.checkpointUses ?? 0;
            MakeText(card.transform, "ResultStats", 20, Muted, TextAlignmentOptions.Center, new Vector2(0.05f, 0.44f), new Vector2(0.95f, 0.57f)).text =
                $"{T("历史最佳", "Best")}: {bestText}    ·    {T("尝试", "Attempts")}: {attempts}    ·    {T("检查点读取", "Checkpoint loads")}: {checkpoints}";
            MakeText(card.transform, "ResultSource", 15, Muted, TextAlignmentOptions.Center, new Vector2(0.05f, 0.37f), new Vector2(0.95f, 0.44f)).text =
                T("计时来源：GokzRuntime.RunTime（Source tick 累加）", "Timer source: GokzRuntime.RunTime (Source tick accumulation)") + (string.IsNullOrEmpty(resultSource) ? "" : "  ·  " + resultSource);
            var next = services?.Catalog?.GetNextPlayable(resultLevel?.stableId, services.Progress, English);
            if (next != null) CreateButton(card.transform, T("下一关：", "Next: ") + DisplayName(next), () => services.GoToNextLevel(), true, 56, 0.18f, 0.23f, 0.82f, 0.33f, highlighted: true);
            else MakeText(card.transform, "EndOfCatalog", 18, Warm, TextAlignmentOptions.Center, new Vector2(0.1f, 0.22f), new Vector2(0.9f, 0.33f)).text = T("已到当前可玩目录末尾。", "You reached the end of the playable catalog.");
            CreateButton(card.transform, T("重试", "Retry"), () => services.RestartCurrentLevel(), true, 48, 0.07f, 0.08f, 0.29f, 0.18f);
            CreateButton(card.transform, T("章节选择", "Chapters"), ReturnToChapters, true, 48, 0.36f, 0.08f, 0.64f, 0.18f);
            CreateButton(card.transform, T("主菜单", "Main menu"), () => services.ReturnToMainMenu(), true, 48, 0.71f, 0.08f, 0.93f, 0.18f);
        }

        private void RenderSettings()
        {
            if (menuPrefabView != null && menuPrefabView.gameObject.activeSelf && page == Page.Settings)
            {
                workingSettings ??= services.Settings.CloneGlobal();
                menuPrefabView.RefreshLegacySettings();
                return;
            }
            var settingsBody = body;
            var bar = MakeRect(settingsBody, "SettingsTabs");
            SetAnchors(bar, new Vector2(0f, 0.875f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            var tabLayout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 8f; tabLayout.childControlWidth = true; tabLayout.childControlHeight = true; tabLayout.childForceExpandWidth = true; tabLayout.childForceExpandHeight = true;
            foreach (SettingsTab tab in Enum.GetValues(typeof(SettingsTab)))
                CreateButton(bar, SettingsTabName(tab), () => { settingsTab = tab; Render(); }, true, 44, highlighted: tab == settingsTab);

            var content = CreateListPanel(settingsBody, "SettingsContent", new Vector2(0f, 0.09f), new Vector2(1f, 0.85f), SettingsTabName(settingsTab), out _);
            workingSettings ??= services.Settings.CloneGlobal();
            switch (settingsTab)
            {
                case SettingsTab.Display:
                    AddCycleSetting(content, T("画质", "Quality"), () => QualityName(workingSettings.qualityLevel), () =>
                    {
                        int count = Math.Max(1, QualitySettings.names.Length);
                        workingSettings.qualityLevel = (workingSettings.qualityLevel + 1) % count;
                        Render();
                    });
                    AddCycleSetting(content, T("分辨率", "Resolution"), () => $"{workingSettings.resolutionWidth} × {workingSettings.resolutionHeight}", CycleResolution);
                    AddCycleSetting(content, T("显示模式", "Display mode"), () => ((FullScreenMode)Mathf.Clamp(workingSettings.fullscreenMode, 0, 3)).ToString(), () =>
                    {
                        workingSettings.fullscreenMode = (workingSettings.fullscreenMode + 1) % 4; Render();
                    });
                    AddToggleSetting(content, T("垂直同步", "VSync"), workingSettings.vSync, value => workingSettings.vSync = value);
                    AddCycleSetting(content, T("抗锯齿", "Anti-aliasing"), () => workingSettings.antiAliasing == 0 ? "Off" : workingSettings.antiAliasing + "×", () =>
                    {
                        int[] values = { 0, 2, 4, 8 };
                        int index = Array.IndexOf(values, workingSettings.antiAliasing);
                        workingSettings.antiAliasing = values[(index + 1 + values.Length) % values.Length]; Render();
                    });
                    AddCycleSetting(content, T("刷新率", "Refresh rate"), () =>
                        LuoLegacySettingsPanel.RefreshRateNames(workingSettings)[LuoLegacySettingsPanel.RefreshRateIndex(workingSettings)], CycleRefreshRate);
                    AddCycleSetting(content, T("帧率上限", "Frame rate limit"), () => workingSettings.legacyTargetFrameRate < 0 ? T("不限制", "Unlimited") : workingSettings.legacyTargetFrameRate + " FPS", CycleTargetFrameRate);
                    AddToggleSetting(content, T("各向异性过滤", "Anisotropic filtering"), workingSettings.anisotropicFiltering, value => workingSettings.anisotropicFiltering = value);
                    AddCycleSetting(content, T("URP 相机抗锯齿", "URP camera anti-aliasing"), () => LegacyAntiAliasingName(workingSettings.legacyAntiAliasing), () =>
                    {
                        workingSettings.legacyAntiAliasing = (workingSettings.legacyAntiAliasing + 1) % 4;
                        Render();
                    });
                    AddCycleSetting(content, T("旧版升频方式", "Legacy upscaling method"), () => LegacyUpscalingName(workingSettings.upsamplingMethod), () =>
                    {
                        workingSettings.upsamplingMethod = (workingSettings.upsamplingMethod + 1) % 5;
                        Render();
                    });
                    AddCycleSetting(content, T("渲染比例", "Render scale"), () => workingSettings.screenPercentage + "%", () =>
                    {
                        workingSettings.screenPercentage = workingSettings.screenPercentage >= 100 ? 50 : workingSettings.screenPercentage + 10;
                        Render();
                    });
                    break;
                case SettingsTab.Audio:
                    AddSliderSetting(content, T("主音量", "Master"), workingSettings.masterVolume, value => workingSettings.masterVolume = value, 0f, 1f);
                    AddSliderSetting(content, T("背景音乐", "Music"), workingSettings.musicVolume, value => workingSettings.musicVolume = value, 0f, 1f);
                    AddSliderSetting(content, T("效果音", "Effects"), workingSettings.effectsVolume, value => workingSettings.effectsVolume = value, 0f, 1f);
                    AddToggleSetting(content, T("显示字幕", "Show subtitles"), workingSettings.showSubtitles, value => workingSettings.showSubtitles = value);
                    break;
                case SettingsTab.Controls:
                    AddSliderSetting(content, T("视角灵敏度", "Mouse sensitivity"), workingSettings.sensitivity, value => workingSettings.sensitivity = value, 0.01f, 2f);
                    AddCycleSetting(content, T("旧版 FPS 键盘方案", "Legacy FPS keyboard scheme"), () => LegacyKeyboardSchemeName(workingSettings.fpsKeyboardScheme), () =>
                    {
                        workingSettings.fpsKeyboardScheme = (workingSettings.fpsKeyboardScheme + 1) % 3;
                        Render();
                    });
                    AddToggleSetting(content, T("旧版自动连跳偏好", "Legacy auto-bhop preference"), workingSettings.autoBhop, value => workingSettings.autoBhop = value);
                    AddToggleSetting(content, T("旧版滚轮跳跃偏好", "Legacy mouse-wheel jump preference"), workingSettings.middleWheelJump, value => workingSettings.middleWheelJump = value);
                    AddLockedRow(content, T("兼容性说明", "Compatibility note"), T("键盘方案、自动连跳和滚轮跳跃保留旧值，当前 LUO 玩家输入与移动路径不读取这些字段。", "These legacy preferences are retained, but the current LUO player input and movement path does not read them."));
                    RenderRebindRows(content);
                    CreateButton(content, T("恢复默认按键", "Reset bindings"), ResetBindings, true, 48);
                    break;
                case SettingsTab.Hud:
                    AddToggleSetting(content, T("显示速度", "Show speed"), workingSettings.showSpeed, value => workingSettings.showSpeed = value);
                    AddToggleSetting(content, T("显示计时", "Show timer"), workingSettings.showTimer, value => workingSettings.showTimer = value);
                    AddToggleSetting(content, T("显示移动数据", "Show movement data"), workingSettings.showMovementData, value => workingSettings.showMovementData = value);
                    AddToggleSetting(content, T("操作提示", "Control tips"), workingSettings.showTips, value => workingSettings.showTips = value);
                    AddSliderSetting(content, T("速度字号", "Speed font size"), workingSettings.speedFontSize, value => workingSettings.speedFontSize = value, 0.1f, 1f);
                    AddLockedRow(content, T("章节标题与技术页", "Chapter title and technical page"), T("由 LUO 通用 HUD 提供", "Provided by the LUO framework HUD"));
                    break;
                case SettingsTab.Accessibility:
                    AddToggleSetting(content, T("减少过渡动画", "Reduce motion"), workingSettings.reduceMotion, value => workingSettings.reduceMotion = value);
                    AddToggleSetting(content, T("高对比度", "High contrast"), workingSettings.highContrast, value => workingSettings.highContrast = value);
                    AddLockedRow(content, T("键盘导航", "Keyboard navigation"), T("所有页面均可使用 Tab、方向键与 Enter。", "All pages support Tab, arrows, and Enter."));
                    break;
                case SettingsTab.Language:
                    AddToggleSetting(content, T("English / 英语", "English"), workingSettings.english, value => workingSettings.english = value);
                    AddLockedRow(content, T("语言设置", "Language"), T("菜单和目录文本在应用后刷新。", "Menus and catalog text refresh after Apply."));
                    break;
                case SettingsTab.Saves:
                    AddToggleSetting(content, T("自动保存进度", "Autosave progress"), workingSettings.autoSave, value => workingSettings.autoSave = value);
                    AddLockedRow(content, T("存档文件", "Save file"), Application.persistentDataPath + "/LUO/Progress.json");
                    CreateButton(content, T("删除本地进度", "Delete local progress"), () => Confirm(ConfirmAction.DeleteSave), true, 50, danger: true);
                    break;
            }
            var footer = MakeRect(settingsBody, "SettingsActions");
            SetAnchors(footer, new Vector2(0f, 0f), new Vector2(1f, 0.075f), Vector2.zero, Vector2.zero);
            CreateButton(footer, T("恢复默认", "Defaults"), ResetSettingsDraftToDefaults, true, 42, 0f, 0f, 0.25f, 1f);
            CreateButton(footer, T("取消", "Cancel"), GoBack, true, 42, 0.375f, 0f, 0.625f, 1f, cancelSound: true);
            CreateButton(footer, T("应用", "Apply"), ApplySettings, true, 42, 0.75f, 0f, 1f, 1f, highlighted: true);
        }

        private void RenderAtlas()
        {
            var filterBar = MakeRect(body, "AtlasFilterBar");
            SetAnchors(filterBar, new Vector2(0f, 0.86f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            var layout = filterBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f; layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = true;
            foreach (AtlasFilter filter in Enum.GetValues(typeof(AtlasFilter)))
                CreateButton(filterBar, FilterName(filter), () => { atlasFilter = filter; RenderAtlasResults(); }, true, 44, highlighted: atlasFilter == filter);
            var search = MakeRect(body, "AtlasSearch");
            SetAnchors(search, new Vector2(0f, 0.79f), new Vector2(1f, 0.85f), Vector2.zero, Vector2.zero);
            CreateSearchField(search, searchText, value => { searchText = value; RenderAtlasResults(); });
            var resultPanel = MakeImage(body, "AtlasResultsPanel", Panel);
            SetAnchors(resultPanel.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.77f), Vector2.zero, Vector2.zero);
            var viewport = MakeRect(resultPanel.transform, "Viewport");
            Stretch(viewport, new Vector2(0.015f, 0.015f), new Vector2(0.985f, 0.985f));
            viewport.gameObject.AddComponent<RectMask2D>();
            atlasResults = CreateScrollableList(viewport);
            var scroll = resultPanel.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = atlasResults; scroll.horizontal = false; scroll.vertical = true;
            scroll.verticalNormalizedPosition = atlasScroll;
            scroll.onValueChanged.AddListener(_ => atlasScroll = scroll.verticalNormalizedPosition);
            RenderAtlasResults();
        }

        private void RenderAtlasResults()
        {
            if (atlasResults == null || services?.Catalog == null) return;
            foreach (Transform child in atlasResults) Destroy(child.gameObject);
            var rows = FlattenLevels().ToList();
            IEnumerable<CatalogRow> query = rows;
            switch (atlasFilter)
            {
                case AtlasFilter.Recent:
                    query = services.Progress.Recent.Select(id => rows.FirstOrDefault(x => x.level.stableId == id)).Where(x => x != null);
                    break;
                case AtlasFilter.Favorites:
                    query = rows.Where(x => services.Progress.IsFavorite(x.level.stableId));
                    break;
                case AtlasFilter.Unfinished:
                    query = rows.Where(x => services.Progress.GetLevel(x.level.stableId)?.status != LuoProgressStatus.Completed);
                    break;
            }
            if (!string.IsNullOrWhiteSpace(searchText))
            {
                string q = searchText.Trim();
                query = query.Where(x => SearchMatch(x.level, q) || SearchMatch(x.chapter, q) || SearchMatch(x.category, q));
            }
            var results = query.ToList();
            if (results.Count == 0)
            {
                AddEmptyText(atlasResults, T("没有匹配的关卡。", "No matching levels."));
                return;
            }
            foreach (var row in results)
            {
                var level = row.level;
                bool canOpen = services.Catalog.IsPublishedAndUnlocked(level, services.Progress, out string reason, English);
                string suffix = services.Progress.IsFavorite(level.stableId) ? "  ★" : string.Empty;
                CreateListButton(atlasResults, $"{level.displayNumber}  {DisplayName(level)}{suffix}\n{DisplayName(row.category)} / {DisplayName(row.chapter)}  ·  {StatusName(level, canOpen, reason)}", () =>
                {
                    selectedCategoryId = row.category.stableId;
                    selectedChapterId = row.chapter.stableId;
                    selectedLevelId = level.stableId;
                    page = Page.Chapters;
                    Render();
                }, level.stableId == selectedLevelId, 68);
            }
        }

        private void RenderRecords()
        {
            var panel = CreateListPanel(body, "RecordsPanel", new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.98f), T("已保存记录", "Saved records"), out _);
            var levels = FlattenLevels().ToDictionary(x => x.level.stableId, x => x.level);
            var rows = services.Progress.Recent.Select(id => services.Progress.GetLevel(id)).Where(x => x != null)
                .OrderByDescending(x => x.lastPlayedUtcTicks).ToList();
            if (rows.Count == 0) { AddEmptyText(panel, T("尚无记录。浏览目录不会自动记为完成。", "No records yet. Browsing a catalog entry does not mark it complete.")); return; }
            foreach (var record in rows)
            {
                levels.TryGetValue(record.levelId, out var level);
                string name = level != null ? $"{level.displayNumber} {DisplayName(level)}" : record.levelId;
                string best = record.bestTimeSeconds >= 0 ? FormatDuration(record.bestTimeSeconds) : T("暂无成绩", "No time");
                string status = record.status == LuoProgressStatus.Completed ? T("完成", "Complete") : T("进行中", "In progress");
                CreateListButton(panel, $"{name}  ·  {status}\n{T("最佳", "Best")}: {best}  ·  {T("尝试", "Attempts")}: {record.attempts}  ·  {T("检查点读取", "Checkpoint loads")}: {record.checkpointUses}", () =>
                {
                    if (level == null) return;
                    var row = FlattenLevels().First(x => x.level.stableId == level.stableId);
                    selectedCategoryId = row.category.stableId;
                    selectedChapterId = row.chapter.stableId;
                    selectedLevelId = level.stableId;
                    page = Page.Chapters;
                    Render();
                }, false, 68, enabled: level != null);
            }
        }

        private void RenderAbout()
        {
            var card = MakeImage(body, "AboutCard", Panel);
            SetAnchors(card.rectTransform, new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.9f), Vector2.zero, Vector2.zero);
            AddInset(card.rectTransform, 38f);
            MakeText(card.transform, "AboutBrand", 48, Accent, TextAlignmentOptions.Left, new Vector2(0f, 0.75f), new Vector2(0.95f, 0.95f)).text = "LUO";
            MakeText(card.transform, "AboutBody", 22, White, TextAlignmentOptions.TopLeft, new Vector2(0f, 0.28f), new Vector2(0.95f, 0.72f)).text = T(
                "版本：0.1\nUnity：6.6\n\n此框架只录入测试分类与测试场景，不代替正式关卡设计。\n玩法层继续使用现有 Player.prefab、Gameplay Ingredients、GOKZ、传送门、输入和音频系统。\n\n当前版本：测试场景 A / B / C。",
                "Version: 0.1\nUnity: 6.6\n\nThis framework contains test categories and test scenes only; it does not replace production level design.\nGameplay continues to use the existing Player.prefab, Gameplay Ingredients, GOKZ, portals, input, and audio systems.\n\nCurrent content: Test A / B / C.");
        }

        private void RenderTechnical()
        {
            var level = services?.CurrentLevel;
            var card = MakeImage(body, "TechnicalCard", Panel);
            SetAnchors(card.rectTransform, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.95f), Vector2.zero, Vector2.zero);
            AddInset(card.rectTransform, 36f);
            if (level == null)
            {
                MakeText(card.transform, "TechUnavailable", 21, Muted, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.one).text = T("当前没有关卡信息。", "No level information is available.");
                return;
            }
            MakeText(card.transform, "TechNumber", 18, Warm, TextAlignmentOptions.Left, new Vector2(0f, 0.87f), new Vector2(1f, 0.95f)).text = level.displayNumber;
            MakeText(card.transform, "TechName", 34, White, TextAlignmentOptions.Left, new Vector2(0f, 0.77f), new Vector2(1f, 0.87f)).text = DisplayName(level);
            MakeText(card.transform, "TechDescription", 20, Muted, TextAlignmentOptions.TopLeft, new Vector2(0f, 0.57f), new Vector2(1f, 0.74f)).text = level.GetDescription(English);
            MakeText(card.transform, "TechNotes", 19, White, TextAlignmentOptions.TopLeft, new Vector2(0f, 0.17f), new Vector2(1f, 0.53f)).text = string.IsNullOrWhiteSpace(level.GetTechnicalNotes(English))
                ? T("该测试条目没有额外技术说明。", "This test entry has no additional technical notes.")
                : level.GetTechnicalNotes(English);
            MakeText(card.transform, "TechScene", 15, Muted, TextAlignmentOptions.Left, new Vector2(0f, 0.06f), new Vector2(1f, 0.14f)).text = level.scenePath;
        }

        private void RenderConfirm()
        {
            var card = MakeImage(body, "ConfirmCard", Panel);
            SetAnchors(card.rectTransform, new Vector2(0.24f, 0.25f), new Vector2(0.76f, 0.75f), Vector2.zero, Vector2.zero);
            AddInset(card.rectTransform, 28f);
            MakeText(card.transform, "ConfirmMessage", 24, White, TextAlignmentOptions.Center, new Vector2(0.04f, 0.45f), new Vector2(0.96f, 0.95f)).text = confirmMessage;
            confirmCountdownText = pendingDisplaySettings != null
                ? MakeText(card.transform, "ConfirmCountdown", 17, Warm, TextAlignmentOptions.Center, new Vector2(0.04f, 0.31f), new Vector2(0.96f, 0.43f))
                : null;
            if (confirmCountdownText != null)
                confirmCountdownText.text = T($"剩余 {Mathf.CeilToInt(displayConfirmRemaining)} 秒，超时将还原。", $"Reverting in {Mathf.CeilToInt(displayConfirmRemaining)} seconds.");
            var cancelButton = CreateButton(card.transform, T("取消", "Cancel"), () =>
            {
                if (pendingDisplaySettings != null) CloseDisplayConfirmation(false);
                else { confirmAction = ConfirmAction.None; GoBack(); }
            }, true, 50, 0.08f, 0.08f, 0.43f, 0.28f, cancelSound: true);
            CreateButton(card.transform, T("确认", "Confirm"), ExecuteConfirm, true, 50, 0.57f, 0.08f, 0.92f, 0.28f, danger: confirmAction == ConfirmAction.DeleteSave || confirmAction == ConfirmAction.Quit);
            if (cancelButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(cancelButton.gameObject);
        }

        private void RenderError()
        {
            var card = MakeImage(body, "ErrorCard", Panel);
            SetAnchors(card.rectTransform, new Vector2(0.12f, 0.18f), new Vector2(0.88f, 0.82f), Vector2.zero, Vector2.zero);
            AddInset(card.rectTransform, 38f);
            MakeText(card.transform, "ErrorMessage", 21, Danger, TextAlignmentOptions.TopLeft, new Vector2(0f, 0.4f), new Vector2(1f, 0.95f)).text = errorMessage;
            CreateButton(card.transform, T("返回主菜单", "Return to main menu"), () => services?.ReturnToMainMenu(), true, 54, 0.05f, 0.08f, hasRetry ? 0.45f : 0.95f, 0.28f, highlighted: true);
            if (hasRetry) CreateButton(card.transform, T("重试", "Retry"), () => services?.RetryFailedTransition(), true, 54, 0.55f, 0.08f, 0.95f, 0.28f);
        }

        private void RenderPlayHud()
        {
            var hud = MakeImage(body, "PlayHud", new Color(0f, 0f, 0f, 0f));
            hud.raycastTarget = false;
            Stretch(hud.rectTransform);
            var banner = MakeImage(hud.transform, "ChapterBanner", new Color(0.05f, 0.09f, 0.12f, 0.72f));
            SetAnchors(banner.rectTransform, new Vector2(0.015f, 0.86f), new Vector2(0.45f, 0.99f), Vector2.zero, Vector2.zero);
            var name = MakeText(banner.transform, "ChapterName", 22, White, TextAlignmentOptions.Left, new Vector2(0.04f, 0.36f), new Vector2(0.96f, 0.96f));
            var sub = MakeText(banner.transform, "ChapterNumber", 15, Accent, TextAlignmentOptions.Left, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.38f));
            var hint = MakeText(hud.transform, "PlayHint", 17, White, TextAlignmentOptions.Left, new Vector2(0.02f, 0.02f), new Vector2(0.55f, 0.09f));
            hint.text = T("Esc 暂停 · 到达发光终点完成测试", "Esc pauses · Reach the marked finish to complete the test");
            var movement = MakeText(hud.transform, "MovementData", 17, White, TextAlignmentOptions.Right, new Vector2(0.64f, 0.82f), new Vector2(0.98f, 0.9f));
            CreateButton(hud.transform, T("关卡信息", "Info"), OpenTechnicalFromPlay, true, 40, 0.83f, 0.91f, 0.985f, 0.99f);
            RefreshPlayHud();
        }

        private void RefreshPlayHud()
        {
            if (services?.CurrentLevel == null) return;
            var hud = body != null ? body.Find("PlayHud") : null;
            if (hud == null) return;
            var level = services.CurrentLevel;
            var name = hud.Find("ChapterBanner/ChapterName")?.GetComponent<TMP_Text>();
            var sub = hud.Find("ChapterBanner/ChapterNumber")?.GetComponent<TMP_Text>();
            if (name != null) name.text = DisplayName(level);
            if (sub != null) sub.text = level.displayNumber;
            var hint = hud.Find("PlayHint");
            if (hint != null) hint.gameObject.SetActive(level.overrideTips ? level.showTips : services.SessionOptions.showTips);
            var movement = hud.Find("MovementData")?.GetComponent<TMP_Text>();
            bool showMovement = level.overrideMovementDataHud ? level.showMovementData : services.SessionOptions.showMovementData;
            if (movement != null)
            {
                movement.gameObject.SetActive(showMovement);
                var player = GokzRuntime.Instance != null ? GokzRuntime.Instance.Player : null;
                Vector3 velocity = player != null ? player.MoveData.Velocity : Vector3.zero;
                movement.text = T("移动数据", "Movement") + $"  X {velocity.x:0.0}   Y {velocity.y:0.0}   Z {velocity.z:0.0}";
            }
        }

        private void OpenTechnicalFromPlay()
        {
            services?.PauseGame();
            Push(Page.Technical);
        }

        private void OpenTechnical() => Push(Page.Technical);

        private void OpenSettings()
        {
            workingSettings = services.Settings.CloneGlobal();
            DisposeSettingsRebindActions();
            settingsRebindActions = CreateSettingsRebindActions();
            settingsTab = SettingsTab.Display;
            Push(Page.Settings);
        }

        private InputActionAsset CreateSettingsRebindActions()
        {
            var player = FindFirstObjectByType<PlayerInput>();
            var source = player != null ? player.actions : services?.Settings?.RebindActions;
            if (source == null) return null;

            var draft = InputActionAsset.FromJson(source.ToJson());
            if (draft == null) return null;
            string overrides = workingSettings?.bindingOverridesJson;
            if (string.IsNullOrWhiteSpace(overrides)) overrides = source.SaveBindingOverridesAsJson();
            draft.RemoveAllBindingOverrides();
            if (!string.IsNullOrWhiteSpace(overrides))
            {
                try { draft.LoadBindingOverridesFromJson(overrides); }
                catch (Exception exception)
                {
                    Debug.LogWarning("LUO could not initialize the settings binding draft: " + exception.Message);
                }
            }
            return draft;
        }

        private void DisposeSettingsRebindActions()
        {
            if (settingsRebindActions == null) return;
            settingsRebindActions.Disable();
            Destroy(settingsRebindActions);
            settingsRebindActions = null;
        }

        private void OpenLevelSettings(LuoLevelDefinition level)
        {
            if (level == null) return;
            selectedLevelId = level.stableId;
            sessionDraft = services.CurrentLevel != null && services.CurrentLevel.stableId == level.stableId
                ? JsonUtility.FromJson<LuoLevelSessionOptions>(JsonUtility.ToJson(services.SessionOptions))
                : LuoLevelSessionOptions.From(services.Settings.Global, level);
            Push(Page.LevelSettings);
        }

        private void ReturnToChapters() => services.ReturnToChapterBrowser();

        private void ApplySettings()
        {
            if (workingSettings == null) return;
            CancelRebind();
            menuPrefabView?.CancelLegacyRebinds();
            var rebindActions = GetSettingsRebindActions();
            if (rebindActions != null) workingSettings.bindingOverridesJson = rebindActions.SaveBindingOverridesAsJson();
            if (HasDisplaySettingsChanged(workingSettings, services.Settings.Global))
            {
                if (!services.Settings.PreviewDisplayResolution(workingSettings))
                {
                    Notify(T("所选显示模式不可用，其他设置尚未应用。", "The selected display mode is unavailable. No settings were applied."), true);
                    Render();
                    return;
                }
                pendingDisplaySettings = workingSettings;
                displayConfirmRemaining = 15f;
                Confirm(ConfirmAction.DisplayResolution,
                    T("显示模式已临时切换。确认后保留，取消或超时会自动还原。", "The display mode is previewed. Keep it to save, or cancel and let it revert."),
                    CommitPendingDisplaySettings);
                return;
            }
            CommitSettingsDraft();
        }

        private void CommitSettingsDraft()
        {
            services.CommitSettings(workingSettings);
            workingSettings = services.Settings.CloneGlobal();
            Notify(T("设置已应用并保存。", "Settings applied and saved."), false);
            Render();
        }

        private void CommitPendingDisplaySettings()
        {
            if (pendingDisplaySettings == null) return;
            services.Settings.CommitDisplayResolutionPreview();
            workingSettings = pendingDisplaySettings;
            pendingDisplaySettings = null;
            displayConfirmRemaining = 0f;
            confirmCountdownText = null;
            services.CommitSettings(workingSettings);
            workingSettings = services.Settings.CloneGlobal();
            Notify(T("显示模式与设置已保存。", "Display mode and settings saved."), false);
            GoBack();
        }

        private void CloseDisplayConfirmation(bool timedOut)
        {
            if (pendingDisplaySettings == null) return;
            services?.Settings?.CancelDisplayResolutionPreview();
            RestoreDisplaySettings(pendingDisplaySettings, services?.Settings?.Global);
            pendingDisplaySettings = null;
            displayConfirmRemaining = 0f;
            confirmCountdownText = null;
            confirmAction = ConfirmAction.None;
            customConfirm = null;
            if (pageStack.Count > 0)
            {
                page = pageStack.Pop();
                Render();
            }
            else ShowMainMenu();
            if (timedOut)
                Notify(T("确认时间已到，显示模式已还原。其他草稿仍保留。", "Time expired. The display mode was reverted. Other draft changes remain."), true);
        }

        private static bool HasDisplaySettingsChanged(LuoGlobalSettingsData edited, LuoGlobalSettingsData current)
        {
            return edited != null && current != null &&
                (edited.resolutionWidth != current.resolutionWidth || edited.resolutionHeight != current.resolutionHeight ||
                 edited.fullscreenMode != current.fullscreenMode || !SameRefreshRate(edited, current));
        }

        private static bool SameRefreshRate(LuoGlobalSettingsData a, LuoGlobalSettingsData b)
        {
            if (a.refreshRateNumerator > 0 && a.refreshRateDenominator > 0 &&
                b.refreshRateNumerator > 0 && b.refreshRateDenominator > 0)
                return (long)a.refreshRateNumerator * b.refreshRateDenominator ==
                       (long)b.refreshRateNumerator * a.refreshRateDenominator;
            return a.legacyRefreshRate == b.legacyRefreshRate;
        }

        private static void RestoreDisplaySettings(LuoGlobalSettingsData destination, LuoGlobalSettingsData source)
        {
            if (destination == null || source == null) return;
            destination.resolutionWidth = source.resolutionWidth;
            destination.resolutionHeight = source.resolutionHeight;
            destination.fullscreenMode = source.fullscreenMode;
            destination.legacyRefreshRate = source.legacyRefreshRate;
            destination.refreshRateNumerator = source.refreshRateNumerator;
            destination.refreshRateDenominator = source.refreshRateDenominator;
        }

        private void ResetBindings()
        {
            var actions = GetSettingsRebindActions();
            if (actions == null)
            {
                Notify(T("无法加载输入动作资源。", "The input actions asset could not be loaded."), true);
                return;
            }
            actions.RemoveAllBindingOverrides();
            workingSettings ??= services.Settings.CloneGlobal();
            workingSettings.bindingOverridesJson = string.Empty;
            Notify(T("按键默认值已暂存，点击应用后保存。", "Default bindings are staged. Apply to save them."), false);
            Render();
        }

        private void StartRebind(string actionName)
        {
            var actions = GetSettingsRebindActions();
            var action = actions != null ? actions.FindAction(actionName, false) : null;
            if (action == null)
            {
                Notify(T("输入动作资源中找不到该操作。", "The input action asset does not contain that action."), true);
                return;
            }
            CancelRebind();
            int bindingIndex = -1;
            for (int i = 0; i < action.bindings.Count; i++)
                if (!action.bindings[i].isComposite && !action.bindings[i].isPartOfComposite) { bindingIndex = i; break; }
            if (bindingIndex < 0)
            {
                Notify(T("该操作没有可重绑定的按键。", "This action has no rebindable binding."), true);
                return;
            }
            var previous = action.bindings[bindingIndex];
            Notify(T("按下新的按键；Esc 取消。", "Press a new key; Esc cancels."), false);
            activeRebind = action.PerformInteractiveRebinding()
                .WithTargetBinding(bindingIndex)
                .WithCancelingThrough("<Keyboard>/escape")
                .OnComplete(operation =>
                {
                    string conflict = FindBindingConflict(action, bindingIndex, operation.selectedControl);
                    if (conflict != null)
                    {
                        action.RemoveBindingOverride(bindingIndex);
                        action.ApplyBindingOverride(bindingIndex, new InputBinding
                        {
                            overridePath = previous.overridePath,
                            overrideProcessors = previous.overrideProcessors,
                            overrideInteractions = previous.overrideInteractions
                        });
                        operation.Dispose();
                        activeRebind = null;
                        Notify(T("该按键已用于其他操作，已保留原绑定。", "This control is already bound to another action. The previous binding was kept.") + " " + conflict, true);
                        Render();
                        return;
                    }
                    operation.Dispose();
                    activeRebind = null;
                    workingSettings ??= services.Settings.CloneGlobal();
                    workingSettings.bindingOverridesJson = actions.SaveBindingOverridesAsJson();
                    Notify(T("新按键已暂存，点击应用后保存。", "Binding staged. Apply to save it."), false);
                    Render();
                })
                .OnCancel(operation => { operation.Dispose(); activeRebind = null; })
                .Start();
        }

        private static string FindBindingConflict(InputAction action, int bindingIndex, InputControl control)
        {
            if (action?.actionMap == null || control == null) return null;
            string path = action.bindings[bindingIndex].effectivePath;
            foreach (var other in action.actionMap.actions)
            {
                if (other == action) continue;
                foreach (var binding in other.bindings)
                {
                    if (binding.isComposite || string.IsNullOrEmpty(binding.effectivePath)) continue;
                    if (string.Equals(path, binding.effectivePath, StringComparison.OrdinalIgnoreCase) ||
                        InputControlPath.Matches(binding.effectivePath, control)) return other.name;
                }
            }
            return null;
        }

        private void CancelRebind()
        {
            if (activeRebind == null) return;
            var operation = activeRebind;
            activeRebind = null;
            operation.Cancel();
        }

        private void RenderRebindRows(RectTransform content)
        {
            string[] actions = { "Forward", "Jump", "Crouch", "PaintHold" };
            string[] names = { T("移动", "Move"), T("跳跃", "Jump"), T("蹲下", "Crouch"), T("涂鸦", "Paint") };
            var actionAsset = GetSettingsRebindActions();
            for (int i = 0; i < actions.Length; i++)
            {
                string actionName = actions[i];
                string label = names[i];
                string binding = actionAsset?.FindAction(actionName, false)?.GetBindingDisplayString() ?? T("未加载", "Unavailable");
                CreateButton(content, $"{label}  ·  {binding}", () => StartRebind(actionName), actionAsset != null, 50);
            }
            AddLockedRow(content, T("输入焦点", "Input focus"), T("菜单打开时禁用角色 PlayerInput；文本框与重绑定不会触发 GOKZ 数字快捷键。", "PlayerInput is disabled while menus are open; text and rebinding do not send GOKZ number shortcuts."));
        }

        private void AddSliderSetting(RectTransform content, string label, float value, Action<float> changed, float min, float max)
        {
            var row = CreateSettingsRow(content, "SliderRow", 78f);
            var title = row.transform.Find("Label")?.GetComponent<TMP_Text>();
            var valueText = row.transform.Find("Value")?.GetComponent<TMP_Text>();
            var sliderObject = row.transform.Find("SliderControl");
            var slider = sliderObject != null ? sliderObject.GetComponent<Slider>() : null;
            if (title == null || valueText == null || slider == null) return;
            title.text = label;
            valueText.gameObject.SetActive(true);
            valueText.text = value.ToString("0.00");
            sliderObject.gameObject.SetActive(true);
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(Mathf.Clamp(value, min, max));
            slider.direction = Slider.Direction.LeftToRight;
            slider.onValueChanged.AddListener(v => { valueText.text = v.ToString("0.00"); changed(v); });
        }

        private void AddToggleSetting(RectTransform content, string label, bool value, Action<bool> changed)
        {
            var row = CreateSettingsRow(content, "ToggleRow", 54f);
            var title = row.transform.Find("Label")?.GetComponent<TMP_Text>();
            var toggleObject = row.transform.Find("ToggleControl");
            var toggle = toggleObject != null ? toggleObject.GetComponent<Toggle>() : null;
            if (title == null || toggle == null) return;
            title.text = label;
            toggleObject.gameObject.SetActive(true);
            toggle.SetIsOnWithoutNotify(value);
            toggle.onValueChanged.AddListener(value => changed?.Invoke(value));
        }

        private void AddCycleSetting(RectTransform content, string label, Func<string> value, Action next)
        {
            var row = CreateSettingsRow(content, "CycleRow", 54f);
            var title = row.transform.Find("Label")?.GetComponent<TMP_Text>();
            var buttonTransform = row.transform.Find("ValueButton");
            var button = buttonTransform != null ? buttonTransform.GetComponent<Button>() : null;
            if (title == null || button == null) return;
            title.text = label;
            buttonTransform.gameObject.SetActive(true);
            var buttonLabel = buttonTransform.GetComponentInChildren<TMP_Text>(true);
            if (buttonLabel != null) buttonLabel.text = value();
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => next?.Invoke());
        }

        private void AddLockedRow(RectTransform content, string label, string reason)
        {
            var row = CreateSettingsRow(content, "LockedRow", 56f);
            var title = row.transform.Find("Label")?.GetComponent<TMP_Text>();
            var explanation = row.transform.Find("Reason")?.GetComponent<TMP_Text>();
            if (title != null) { title.text = label; title.color = Muted; }
            if (explanation != null) { explanation.text = reason; explanation.gameObject.SetActive(true); }
        }

        private GameObject CreateSettingsRow(RectTransform content, string name, float height)
        {
            var prefab = Resources.Load<GameObject>("Menu/SettingsRow");
            GameObject row;
            if (prefab != null) row = Instantiate(prefab, content, false);
            else
            {
                row = MakeImage(content, name, PanelLight).gameObject;
                row.AddComponent<LayoutElement>();
                var label = MakeText(row.transform, "Label", 18, White, TextAlignmentOptions.Left, new Vector2(0.03f, 0.06f), new Vector2(0.58f, 0.94f));
                label.text = string.Empty;
                var reason = MakeText(row.transform, "Reason", 15, Muted, TextAlignmentOptions.Left, new Vector2(0.48f, 0.06f), new Vector2(0.97f, 0.94f));
                reason.gameObject.SetActive(false);
                var value = MakeText(row.transform, "Value", 16, Accent, TextAlignmentOptions.Right, new Vector2(0.79f, 0.56f), new Vector2(0.97f, 0.94f));
                value.gameObject.SetActive(false);
                var cycle = CreateButton(row.transform, string.Empty, null, true, 42, 0.62f, 0.08f, 0.97f, 0.92f, highlighted: true);
                cycle.name = "ValueButton";
                cycle.gameObject.SetActive(false);
                var toggleImage = MakeImage(row.transform, "ToggleControl", Ink);
                SetAnchors(toggleImage.rectTransform, new Vector2(0.86f, 0.18f), new Vector2(0.96f, 0.82f), Vector2.zero, Vector2.zero);
                var check = MakeImage(toggleImage.transform, "Checkmark", Accent);
                Stretch(check.rectTransform, new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f));
                var toggle = toggleImage.gameObject.AddComponent<Toggle>();
                toggle.targetGraphic = toggleImage;
                toggle.graphic = check;
                toggleImage.gameObject.SetActive(false);
                var sliderRoot = MakeRect(row.transform, "SliderControl");
                SetAnchors(sliderRoot, new Vector2(0.53f, 0.15f), new Vector2(0.97f, 0.46f), Vector2.zero, Vector2.zero);
                var track = MakeImage(sliderRoot, "Track", Ink);
                Stretch(track.rectTransform);
                var fill = MakeImage(track.transform, "Fill", Accent);
                Stretch(fill.rectTransform);
                var handle = MakeImage(track.transform, "Handle", White);
                SetAnchors(handle.rectTransform, Vector2.zero, new Vector2(0f, 1f), new Vector2(-8f, 0f), new Vector2(8f, 0f));
                var slider = sliderRoot.gameObject.AddComponent<Slider>();
                slider.fillRect = fill.rectTransform;
                slider.handleRect = handle.rectTransform;
                slider.targetGraphic = handle;
                sliderRoot.gameObject.SetActive(false);
            }
            row.name = name;
            var layout = row.GetComponent<LayoutElement>();
            if (layout != null) { layout.minHeight = height; layout.preferredHeight = height; }
            return row;
        }

        private void CreateToggleRow(Transform parent, string label, bool value, Action<bool> changed, float y)
        {
            var row = MakeRect(parent, label);
            SetAnchors(row, new Vector2(0f, y), new Vector2(1f, y + 0.07f), Vector2.zero, Vector2.zero);
            var image = row.gameObject.AddComponent<Image>(); image.color = PanelLight;
            MakeText(row, "Label", 18, White, TextAlignmentOptions.Left, new Vector2(0.03f, 0f), new Vector2(0.78f, 1f)).text = label;
            var box = MakeImage(row, "ToggleBackground", Ink);
            SetAnchors(box.rectTransform, new Vector2(0.86f, 0.18f), new Vector2(0.96f, 0.82f), Vector2.zero, Vector2.zero);
            var check = MakeImage(box.transform, "Checkmark", Accent); Stretch(check.rectTransform, new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f));
            var toggle = row.gameObject.AddComponent<Toggle>(); toggle.targetGraphic = image; toggle.graphic = check; toggle.isOn = value; toggle.onValueChanged.AddListener(next => changed?.Invoke(next));
        }

        private void CreateLockedRow(Transform parent, string label, string reason, float y)
        {
            var row = MakeRect(parent, label);
            SetAnchors(row, new Vector2(0f, y), new Vector2(1f, y + 0.07f), Vector2.zero, Vector2.zero);
            row.gameObject.AddComponent<Image>().color = PanelLight;
            MakeText(row, "Label", 17, Muted, TextAlignmentOptions.Left, new Vector2(0.03f, 0f), new Vector2(0.45f, 1f)).text = label;
            MakeText(row, "Reason", 15, Muted, TextAlignmentOptions.Right, new Vector2(0.46f, 0f), new Vector2(0.97f, 1f)).text = reason;
        }

        private void CycleResolution()
        {
            var resolutions = Screen.resolutions;
            if (resolutions == null || resolutions.Length == 0) return;
            int current = Array.FindIndex(resolutions, x => x.width == workingSettings.resolutionWidth && x.height == workingSettings.resolutionHeight);
            var next = resolutions[(current + 1 + resolutions.Length) % resolutions.Length];
            workingSettings.resolutionWidth = next.width;
            workingSettings.resolutionHeight = next.height;
            var rates = LuoLegacySettingsPanel.RefreshRates(workingSettings);
            var rate = rates[LuoLegacySettingsPanel.RefreshRateIndex(workingSettings)];
            workingSettings.refreshRateNumerator = rate.Numerator;
            workingSettings.refreshRateDenominator = rate.Denominator;
            workingSettings.legacyRefreshRate = Mathf.RoundToInt((float)rate.Value);
            Render();
        }

        private void CycleRefreshRate()
        {
            var rates = LuoLegacySettingsPanel.RefreshRates(workingSettings);
            int index = LuoLegacySettingsPanel.RefreshRateIndex(workingSettings);
            var rate = rates[(index + 1) % rates.Length];
            workingSettings.refreshRateNumerator = rate.Numerator;
            workingSettings.refreshRateDenominator = rate.Denominator;
            workingSettings.legacyRefreshRate = Mathf.RoundToInt((float)rate.Value);
            Render();
        }

        private void CycleTargetFrameRate()
        {
            int[] limits = { -1, 30, 60, 90, 120, 144, 165, 240, 360 };
            int index = Array.IndexOf(limits, workingSettings.legacyTargetFrameRate);
            workingSettings.legacyTargetFrameRate = limits[(index + 1 + limits.Length) % limits.Length];
            Render();
        }

        private string LegacyAntiAliasingName(int value) => value switch
        {
            1 => "FXAA", 2 => "SMAA", 3 => "TAA", _ => "Off"
        };

        private string LegacyUpscalingName(int value) => value switch
        {
            0 => "Catmull–Rom", 1 => "CAS", 2 => "TAAU", 3 => "EASU (FSR)", _ => T("DLSS（不支持，保留旧值）", "DLSS (unsupported; retained)")
        };

        private string LegacyKeyboardSchemeName(int value) => value switch
        {
            1 => "IJKL", 2 => "ZQSD", _ => "WASD"
        };

        private void CreateSearchField(Transform parent, string value, Action<string> changed)
        {
            var background = MakeImage(parent, "SearchField", PanelLight);
            Stretch(background.rectTransform);
            var input = background.gameObject.AddComponent<TMP_InputField>();
            var text = MakeText(background.transform, "SearchText", 18, White, TextAlignmentOptions.Left, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.96f));
            var placeholder = MakeText(background.transform, "SearchPlaceholder", 18, Muted, TextAlignmentOptions.Left, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.96f));
            placeholder.text = T("搜索编号、名称或缩写…", "Search number, name, or abbreviation…");
            input.textComponent = text;
            input.placeholder = placeholder;
            input.text = value;
            input.onValueChanged.AddListener(changed.Invoke);
        }

        private void EmptyState(string message)
        {
            MakeText(body, "EmptyState", 22, Muted, TextAlignmentOptions.Center, new Vector2(0.1f, 0.35f), new Vector2(0.9f, 0.65f)).text = message;
        }

        private void AddEmptyText(Transform parent, string message)
        {
            var text = MakeText(parent, "EmptyList", 17, Muted, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.one);
            text.text = message;
            text.margin = new Vector4(18, 18, 18, 18);
            text.gameObject.AddComponent<LayoutElement>().minHeight = 64f;
        }

        private RectTransform CreateListPanel(Transform parent, string name, Vector2 min, Vector2 max, string heading, out ScrollRect scroll)
        {
            var panel = MakeImage(parent, name, Panel);
            SetAnchors(panel.rectTransform, min, max, Vector2.zero, Vector2.zero);
            AddInset(panel.rectTransform, 14f);
            MakeText(panel.transform, "PanelHeading", 18, Accent, TextAlignmentOptions.Left, new Vector2(0.02f, 0.92f), new Vector2(0.98f, 0.99f)).text = heading;
            var scrollRoot = MakeRect(panel.transform, "ScrollRoot");
            SetAnchors(scrollRoot, new Vector2(0.01f, 0.01f), new Vector2(0.99f, 0.9f), Vector2.zero, Vector2.zero);
            scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 28f;
            var viewport = MakeRect(scrollRoot, "Viewport");
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = CreateScrollableList(viewport);
            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        private RectTransform CreateScrollableList(Transform parent)
        {
            var content = MakeRect(parent, "Content");
            content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f); content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f; layout.padding = new RectOffset(0, 0, 4, 4); layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained; fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return content;
        }

        private void CreateListButton(Transform parent, string label, Action action, bool selected, int height, bool enabled = true, bool section = false)
        {
            CreateButton(parent, label, action, enabled, height, highlighted: selected, section: section);
        }

        private Button CreateButton(Transform parent, string label, Action action, bool enabled = true, int height = 52,
            float xMin = 0f, float yMin = 0f, float xMax = 1f, float yMax = 1f, bool highlighted = false, bool danger = false, bool section = false, bool cancelSound = false)
        {
            var image = MakeImage(parent, "Button", highlighted ? new Color(Accent.r, Accent.g, Accent.b, 0.18f) : section ? PanelLight : Panel);
            var button = image.gameObject.AddComponent<Button>();
            button.interactable = enabled;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = highlighted ? new Color(Accent.r, Accent.g, Accent.b, 0.2f) : section ? PanelLight : Panel;
            colors.highlightedColor = new Color(Accent.r, Accent.g, Accent.b, 0.4f);
            colors.pressedColor = new Color(Accent.r, Accent.g, Accent.b, 0.55f);
            colors.disabledColor = new Color(PanelLight.r, PanelLight.g, PanelLight.b, 0.55f);
            button.colors = colors;
            if (parent is RectTransform rt && (rt.GetComponent<VerticalLayoutGroup>() != null || rt.GetComponent<HorizontalLayoutGroup>() != null))
                image.gameObject.AddComponent<LayoutElement>().minHeight = height;
            else SetAnchors(image.rectTransform, new Vector2(xMin, yMin), new Vector2(xMax, yMax), Vector2.zero, Vector2.zero);
            var text = MakeText(image.transform, "ButtonLabel", 18, enabled ? (danger ? Danger : White) : Muted, TextAlignmentOptions.Center, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.98f));
            text.text = label;
            text.textWrappingMode = TextWrappingModes.Normal;
            button.onClick.AddListener(() =>
            {
                PlayClick(cancelSound);
                action?.Invoke();
            });
            return button;
        }

        private Image MakeImage(Transform parent, string name, Color color, Vector2? min = null, Vector2? max = null, Vector2? offsetMin = null, Vector2? offsetMax = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>(); image.color = color;
            if (min.HasValue) SetAnchors(image.rectTransform, min.Value, max ?? Vector2.one, offsetMin ?? Vector2.zero, offsetMax ?? Vector2.zero);
            return image;
        }

        private RectTransform MakeRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private TMP_Text MakeText(Transform parent, string name, float fontSize, Color color, TextAlignmentOptions alignment, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); SetAnchors(rect, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = frameworkFont != null ? frameworkFont : TMP_Settings.defaultFontAsset;
            text.fontSize = fontSize;
            text.color = services?.Settings?.Global?.highContrast == true && color == Muted ? White : color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }

        private Text MakeLegacyText(Transform parent, string name, int fontSize, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize; text.color = color; text.alignment = anchor; text.raycastTarget = false;
            return text;
        }

        private void Stretch(RectTransform rect, Vector2? min = null, Vector2? max = null)
        {
            SetAnchors(rect, min ?? Vector2.zero, max ?? Vector2.one, Vector2.zero, Vector2.zero);
        }

        private void AddInset(RectTransform rect, float amount)
        {
            rect.offsetMin = new Vector2(amount, amount);
            rect.offsetMax = new Vector2(-amount, -amount);
        }

        private void SetAnchors(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
        }

        private void Push(Page next)
        {
            pageStack.Push(page);
            page = next;
            Render();
        }

        private void GoBack()
        {
            if (page == Page.Play) { services?.PauseGame(); return; }
            if (page == Page.Pause) { services?.ResumeFromPause(); return; }
            if (page == Page.Main) return;
            if (page == Page.Atlas && approvedAtlasReading)
            {
                if (approvedAtlasHistory.Count > 0) approvedAtlasId = approvedAtlasHistory.Pop();
                else approvedAtlasReading = false;
                Render();
                return;
            }
            if (page == Page.Settings) CancelSettingsDraft();
            if (page == Page.Confirm && pendingDisplaySettings != null) { CloseDisplayConfirmation(false); return; }
            if (page == Page.Confirm) { confirmAction = ConfirmAction.None; customConfirm = null; }
            if (pageStack.Count > 0)
            {
                page = pageStack.Pop();
                Render();
            }
            else ShowMainMenu();
        }

        private void ResetSettingsDraftToDefaults()
        {
            Confirm(ConfirmAction.ResetSettings,
                T("恢复全部设置为默认值？更改只会暂存，点击“应用”后才会保存。", "Restore all settings to their defaults? Changes stay in the draft until you click Apply."),
                ApplyDefaultSettingsToDraft);
        }

        private void ApplyDefaultSettingsToDraft()
        {
            workingSettings = LuoGlobalSettingsData.Defaults();
            workingSettings.bindingOverridesJson = string.Empty;
            GetSettingsRebindActions()?.RemoveAllBindingOverrides();
            GoBack();
        }

        private void CancelSettingsDraft()
        {
            CancelRebind();
            menuPrefabView?.CancelLegacyRebinds();
            DisposeSettingsRebindActions();
            workingSettings = null;
        }

        private void Confirm(ConfirmAction action, string message = null, Action onConfirm = null)
        {
            confirmAction = action;
            customConfirm = onConfirm;
            confirmMessage = message ?? action switch
            {
                ConfirmAction.Quit => T("退出游戏？未保存的设置将不会应用。", "Quit the game? Unapplied settings will be discarded."),
                ConfirmAction.DeleteSave => T("将删除关卡进度、检查点、关卡收藏、图鉴阅读状态与词条收藏及其备份。此操作无法撤销。", "Delete level progress, checkpoints, level favorites, atlas read states, entry favorites, and their backups? This cannot be undone."),
                ConfirmAction.ResetSettings => T("设置草稿将恢复默认值。PlayerPrefs 与实际设置仍要点击“应用”后才会更新。", "The settings draft will be reset. PlayerPrefs and active settings are unchanged until you click Apply."),
                ConfirmAction.ReturnMenu => T("确定执行此操作？", "Continue with this action?"),
                _ => T("确认操作？", "Confirm this action?")
            };
            Push(Page.Confirm);
        }

        private void ExecuteConfirm()
        {
            var action = confirmAction;
            confirmAction = ConfirmAction.None;
            if (customConfirm != null)
            {
                var callback = customConfirm; customConfirm = null; callback(); return;
            }
            if (action == ConfirmAction.DeleteSave)
            {
                if (!services.Progress.DeleteAll()) Notify(services.Progress.LastError, true);
                else if (services.AtlasEntryState != null && !services.AtlasEntryState.DeleteAll())
                    Notify(T("关卡进度已删除，但图鉴记录删除失败：", "Level progress was deleted, but atlas state could not be removed: ") + services.AtlasEntryState.LastError, true);
                else Notify(T("本地进度与图鉴记录已删除。", "Local progress and atlas state were deleted."), false);
                ShowMainMenu();
            }
            else if (action == ConfirmAction.Quit)
            {
                services.Progress.Save();
                services.SetExiting();
                Application.Quit();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
            }
            else GoBack();
        }

        private CatalogRow[] FlattenLevels()
        {
            if (services?.Catalog?.categories == null) return Array.Empty<CatalogRow>();
            return services.Catalog.categories.Where(c => c != null).OrderBy(c => c.sortOrder)
                .SelectMany(c => (c.chapters ?? Array.Empty<LuoChapterDefinition>()).Where(ch => ch != null).OrderBy(ch => ch.sortOrder)
                    .SelectMany(ch => (ch.levels ?? Array.Empty<LuoLevelDefinition>()).Where(l => l != null).OrderBy(l => l.sortOrder)
                        .Select(l => new CatalogRow(c, ch, l)))).ToArray();
        }

        private LuoLevelDefinition FindSelectedLevel()
        {
            if (services?.Catalog == null || string.IsNullOrEmpty(selectedLevelId)) return null;
            return services.Catalog.FindLevel(selectedLevelId);
        }

        private bool SearchMatch(LuoLevelDefinition level, string query)
        {
            return Contains(level.stableId, query) || Contains(level.displayNumber, query) || Contains(level.nameZh, query) || Contains(level.nameEn, query) ||
                   (level.searchAliases ?? Array.Empty<string>()).Any(x => Contains(x, query)) ||
                   (level.legacyCompletionNames ?? Array.Empty<string>()).Any(x => Contains(x, query));
        }

        private bool SearchMatch(LuoCatalogInfo item, string query)
        {
            if (item == null) return false;
            return Contains(item.displayNumber, query) || Contains(item.nameZh, query) || Contains(item.nameEn, query);
        }

        private static bool Contains(string value, string query) => !string.IsNullOrWhiteSpace(value) && value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        private string DisplayName(LuoCatalogInfo item) => item == null ? string.Empty : item.GetName(English);

        private string StatusName(LuoCatalogInfo item, bool unlocked, string reason)
        {
            if (item.status == LuoContentStatus.Unpublished) return T("未发布", "Unpublished");
            if (item.status == LuoContentStatus.Development) return T("开发中", "In development");
            if (!unlocked) return string.IsNullOrWhiteSpace(reason) ? T("锁定", "Locked") : reason;
            return ProgressName(item);
        }

        private string ProgressName(LuoCatalogInfo item)
        {
            if (services.Progress.IsContentComplete(item.stableId)) return T("已完成", "Completed");
            if (item is LuoLevelDefinition level && services.Progress.GetLevel(level.stableId)?.status == LuoProgressStatus.InProgress) return T("进行中", "In progress");
            return T("未游玩", "Unplayed");
        }

        private string ChapterProgress(LuoChapterDefinition chapter)
        {
            var levels = (chapter.levels ?? Array.Empty<LuoLevelDefinition>()).Where(x => x != null && x.status == LuoContentStatus.Published).ToList();
            int complete = levels.Count(x => services.Progress.IsContentComplete(x.stableId));
            return $"{complete}/{levels.Count} {T("完成", "complete")}";
        }

        private string DifficultyName(LuoDifficulty difficulty) => English ? difficulty.ToString() : difficulty switch
        {
            LuoDifficulty.Unrated => "未评级", LuoDifficulty.Easy => "简单", LuoDifficulty.Normal => "普通",
            LuoDifficulty.Hard => "困难", LuoDifficulty.Expert => "专家", _ => "未评级"
        };

        private string SettingsTabName(SettingsTab tab) => tab switch
        {
            SettingsTab.Display => T("显示", "Display"), SettingsTab.Audio => T("音频", "Audio"), SettingsTab.Controls => T("操作", "Controls"),
            SettingsTab.Hud => T("界面", "HUD"), SettingsTab.Accessibility => T("辅助", "Accessibility"),
            SettingsTab.Language => T("语言", "Language"), _ => T("存档", "Saves")
        };

        private string FilterName(AtlasFilter filter) => filter switch
        {
            AtlasFilter.All => T("全部", "All"), AtlasFilter.Recent => T("最近", "Recent"),
            AtlasFilter.Favorites => T("收藏", "Favorites"), _ => T("未完成", "Unfinished")
        };

        private string T(string zh, string en) => English ? en : zh;

        private static string FormatDuration(float seconds)
        {
            if (seconds < 0f) return "--:--.---";
            int minutes = Mathf.FloorToInt(seconds / 60f);
            float remainder = seconds - minutes * 60f;
            return $"{minutes:00}:{remainder:00.000}";
        }

        private string QualityName(int index)
        {
            var names = QualitySettings.names;
            return names == null || names.Length == 0 ? T("默认", "Default") : names[Mathf.Clamp(index, 0, names.Length - 1)];
        }

        private bool IsTextEntryFocused()
        {
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            return selected != null && (selected.GetComponent<TMP_InputField>() != null || selected.GetComponentInParent<TMP_InputField>() != null);
        }

        private void PlayClick(bool cancel = false)
        {
            if (uiAudio == null) return;
            uiAudio.volume = services?.Settings?.Global != null
                ? services.Settings.Global.effectsVolume : 1f;
            uiAudio.PlayOneShot(cancel ? cancelClip : clickClip);
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString(value, out var color);
            return color;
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
