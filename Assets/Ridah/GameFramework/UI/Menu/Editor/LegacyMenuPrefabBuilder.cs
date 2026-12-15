using System;
using System.Linq;
using DanielLochner.Assets.SimpleScrollSnap;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LUO.GameFramework.Editor
{
    public static class LegacyMenuPrefabBuilder
    {
        private const string MenuRoot = "Assets/Ridah/GameFramework/UI/Menu";
        private const string Prefabs = MenuRoot + "/Prefabs";
        private const string ResourcePrefab = "Assets/Ridah/GameFramework/Resources/Menu/LuoMenuShell.prefab";
        private const string HomePrefab = Prefabs + "/HomeView.prefab";
        private const string ChapterPrefab = Prefabs + "/ChapterBrowserView.prefab";
        private const string SettingsPrefab = Prefabs + "/SettingsView.prefab";
        private const string CardPrefab = Prefabs + "/LevelCard.prefab";
        private const string LegacyHome = "Assets/Scenes/Main.prefab";
        private const string LegacyOptions = "Assets/Scenes/Options.prefab";
        private const string LegacyLevelScroll = "Assets/Scenes/LevelScroll.prefab";
        private const string FrameworkFont = "Assets/Ridah/GameFramework/Resources/LuoFrameworkFont.asset";
        private const string LegacyFont = "Assets/Ridah/RidahUI/TextMesh Pro/Fonts/SIMKAI.TTF";

        [MenuItem("LUO/Menu/Rebuild From Legacy UI")]
        public static string RebuildLegacyMenuAssets()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play Mode before rebuilding menu prefabs.");

            BuildLegacyHome();
            BuildLegacySettings();
            BuildLegacyChapters();
            BuildLegacyShell();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Rebuilt HomeView, ChapterBrowserView, SettingsView and LuoMenuShell from legacy UI Prefabs. Existing asset GUIDs were retained.";
        }

        private static void BuildLegacyHome()
        {
            var root = PrefabUtility.LoadPrefabContents(LegacyHome);
            try
            {
                root.name = "HomePage";
                var start = root.transform.Find("Button_Start");
                var tutorial = root.transform.Find("Button_Benchmark");
                var options = root.transform.Find("Button_Options");
                var load = root.transform.Find("Button_Load");
                var exit = root.transform.Find("Button_Exit");
                if (start == null || tutorial == null || options == null || load == null || exit == null)
                    throw new InvalidOperationException("Legacy Main prefab no longer has its five authored menu buttons.");

                var continueButton = UnityEngine.Object.Instantiate(start.gameObject, start.parent, false).transform;
                continueButton.name = "ContinueButton";
                RenameButton(start, "ChaptersButton", "章节选择");
                RenameButton(tutorial, "AtlasButton", "渲染图鉴");
                RenameButton(options, "SettingsButton", "游戏设置");
                RenameButton(load, "RecordsButton", "游戏记录");
                RenameButton(exit, "QuitButton", "退出游戏");
                RenameButton(continueButton, "ContinueButton", "继续游戏");

                var aboutButton = UnityEngine.Object.Instantiate(tutorial.gameObject, tutorial.parent, false).transform;
                RenameButton(aboutButton, "AboutButton", "关于 LUO");

                var menuButtons = new[] { continueButton, start, tutorial, load, options, aboutButton, exit };
                string[] labels = { "继续游戏", "章节选择", "渲染图鉴", "游戏记录", "游戏设置", "关于 LUO", "退出游戏" };
                for (int i = 0; i < menuButtons.Length; i++)
                {
                    var rect = menuButtons[i].GetComponent<RectTransform>();
                    rect.anchorMin = rect.anchorMax = Vector2.zero;
                    rect.anchoredPosition = new Vector2(130f, 420f - i * 60f);
                    rect.sizeDelta = new Vector2(459.2f, 61.7f);
                    var button = menuButtons[i].GetComponent<Button>();
                    if (button != null)
                    {
                        button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
                        ClearPersistentCalls(button);
                        var image = button.GetComponent<Image>();
                        if (image != null)
                        {
                            image.color = new Color(1f, 1f, 1f, 0f);
                            image.raycastTarget = true;
                        }
                    }
                    SetButtonLabel(menuButtons[i], labels[i]);
                }

                var title = root.transform.Find("Title")?.GetComponent<Text>();
                if (title != null)
                {
                    title.text = "LUO";
                    var rect = title.rectTransform;
                    rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                    rect.pivot = new Vector2(0.5f, 1f);
                    rect.anchoredPosition = new Vector2(0f, -70f);
                    rect.sizeDelta = new Vector2(600f, 160f);
                }
                var credits = root.transform.Find("Credits")?.GetComponent<Text>();
                if (credits != null)
                {
                    credits.text = "SPACE  /  RENDERING  /  MOVEMENT";
                    credits.rectTransform.anchoredPosition = new Vector2(0f, 68f);
                }
                ConfigureFonts(root.transform);
                RemoveNonVisualBehaviours(root.transform, false);
                PrefabUtility.SaveAsPrefabAsset(root, HomePrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void BuildLegacySettings()
        {
            var root = PrefabUtility.LoadPrefabContents(LegacyOptions);
            try
            {
                root.name = "SettingsPage";
                AddSettingsRows(root.transform);
                AddSettingsFooterButtons(root.transform);
                NormalizeLegacySettingsLayout(root.transform);
                SetPanelText(root.transform, "Title", "游戏设置");
                SetPanelText(root.transform, "Button_Graph", "图形");
                SetPanelText(root.transform, "Button_Control", "控制");
                SetPanelText(root.transform, "Button_Audio", "音频");
                SetPanelText(root.transform, "Button_Back", "取消");
                SetPanelText(root.transform, "ApplyButton", "应用");
                SetPanelText(root.transform, "Button_Reset", "恢复默认按键");

                ConfigureFonts(root.transform);
                ClearAllUiPersistentCalls(root.transform);
                RemoveNonVisualBehaviours(root.transform, true);
                root.AddComponent<LuoLegacySettingsPanel>();
                PrefabUtility.SaveAsPrefabAsset(root, SettingsPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void AddSettingsRows(Transform root)
        {
            var graphicContent = ContentOf(root.Find("GraphicPanel"));
            var audioContent = ContentOf(root.Find("AudioPanel"));
            // DisplaySpeed also owns the legacy speed-font-size slider. Use a plain
            // toggle row so framework-only preferences do not inherit that slider.
            var toggleTemplate = FindNamed(graphicContent, "Anisotropic");
            if (graphicContent == null || audioContent == null || toggleTemplate == null)
                throw new InvalidOperationException($"Legacy Options prefab rows not resolved. graphicPanel={root.Find("GraphicPanel") != null}, audioPanel={root.Find("AudioPanel") != null}, graphicContent={graphicContent != null}, audioContent={audioContent != null}, plainToggle={toggleTemplate != null}, graphicChildren={(graphicContent != null ? string.Join(",", graphicContent.Cast<Transform>().Select(x => x.name)) : "null")}.");

            string[] graphicRows = { "ShowTimerRow", "ShowMovementDataRow", "ShowTipsRow", "EnglishRow", "ReduceMotionRow", "HighContrastRow", "AutoSaveRow" };
            string[] graphicLabels = { "显示计时", "显示移动数据", "操作提示", "English / 英语", "减少动画", "高对比度", "自动保存进度" };
            CloneRows(toggleTemplate, graphicContent, graphicRows, graphicLabels);
            CloneRows(toggleTemplate, audioContent, new[] { "SubtitlesRow" }, new[] { "显示字幕" });

            var upscalingRow = FindNamed(graphicContent, "Upscaling Method DropDown");
            var dropdownTemplate = FindNamed(graphicContent, "Full Screen Mode DropDown Variant");
            if (upscalingRow != null && dropdownTemplate != null)
            {
                var normalized = UnityEngine.Object.Instantiate(dropdownTemplate.gameObject, graphicContent, false).transform;
                normalized.name = "Upscaling Method DropDown";
                SetButtonLabel(normalized, "Upscaling Method");
                var dropdown = normalized.GetComponentInChildren<Dropdown>(true);
                if (dropdown != null) ClearPersistentCalls(dropdown);
                UnityEngine.Object.DestroyImmediate(upscalingRow.gameObject);
            }
        }

        private static void NormalizeLegacySettingsLayout(Transform root)
        {
            LayoutRows(ContentOf(root.Find("GraphicPanel")), new[]
            {
                "Full Screen Mode DropDown Variant", "Resolution DropDown Variant", "Refresh Rate Dropdown Variant",
                "Quality DropDown Variant", "Target Framerate DropDown Variant", "VSync Toggle Variant",
                "URP AntiAliasing Dropdown Variant", "Upscaling Method DropDown", "FPS control Dropdown Variant",
                "brightness", "DisplaySpeed", "Anisotropic", "ShowTimerRow", "ShowMovementDataRow",
                "ShowTipsRow", "EnglishRow", "ReduceMotionRow", "HighContrastRow", "AutoSaveRow"
            });
            var controlContent = ContentOf(root.Find("ControlPanel"));
            foreach (var duplicate in new[] { "DisplaySpeed", "Anisotropic", "brightness" })
            {
                var row = FindNamed(controlContent, duplicate);
                if (row != null) row.gameObject.SetActive(false);
            }
            LayoutRows(controlContent, new[]
            {
                "AutoBhop", "MiddleWheelJump", "ForwardInput", "BackInput", "LeftInput", "RightInput",
                "JumpInput", "CrouchInput", "InteractInput", "ChoiceInput", "Pause", "Shoot", "Sensitivity"
            });
            LayoutRows(ContentOf(root.Find("AudioPanel")), new[] { "Game", "Shoot", "BGM", "SubtitlesRow" });
        }

        private static void LayoutRows(Transform content, string[] rowNames)
        {
            if (content == null) return;
            const float firstRowOffset = 80f;
            const float rowHeight = 96f;
            const float rowSpacing = 104f;

            for (int i = 0; i < rowNames.Length; i++)
            {
                var row = FindNamed(content, rowNames[i]);
                if (row == null) continue;
                var rect = row.GetComponent<RectTransform>();
                if (rect == null) continue;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, -firstRowOffset - rowSpacing * i);
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, rowHeight);
                row.gameObject.SetActive(true);
            }

            var contentRect = content as RectTransform;
            var scroll = content.GetComponentInParent<ScrollRect>();
            if (contentRect == null) return;
            float viewportHeight = scroll != null && scroll.viewport != null ? scroll.viewport.rect.height : 0f;
            float requiredHeight = firstRowOffset + rowSpacing * rowNames.Length + 24f;
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(contentRect.sizeDelta.x, Mathf.Max(requiredHeight, viewportHeight));
        }

        private static void AddSettingsFooterButtons(Transform root)
        {
            var source = root.transform.Find("ApplyButton");
            if (source == null) return;
            var center = UnityEngine.Object.Instantiate(source.gameObject, root, false).transform;
            center.name = "Button_Defaults";
            SetPanelText(center, "Button_Defaults", "恢复默认");
            PositionFooterButton(center, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(300f, 70f));

            var delete = UnityEngine.Object.Instantiate(source.gameObject, root, false).transform;
            delete.name = "DeleteProgressButton";
            SetPanelText(delete, "DeleteProgressButton", "删除本地进度");
            PositionFooterButton(delete, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-390f, 50f), new Vector2(300f, 70f));
            PositionFooterButton(source, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-120f, 50f), new Vector2(250f, 70f));
            PositionFooterButton(root.Find("Button_Back"), Vector2.zero, Vector2.zero, new Vector2(120f, 50f), new Vector2(320f, 60f));
        }

        private static void CloneRows(Transform template, Transform content, string[] names, string[] labels)
        {
            float bottom = content.Cast<Transform>().Select(x => x as RectTransform).Where(x => x != null)
                .Select(x => x.anchoredPosition.y).DefaultIfEmpty(-80f).Min();
            var templateRect = template.GetComponent<RectTransform>();
            float spacing = Mathf.Max(54f, templateRect != null ? templateRect.sizeDelta.y + 8f : 54f);
            for (int i = 0; i < names.Length; i++)
            {
                var row = UnityEngine.Object.Instantiate(template.gameObject, content, false).transform;
                row.name = names[i];
                var rect = row.GetComponent<RectTransform>();
                if (rect != null) rect.anchoredPosition = new Vector2(templateRect.anchoredPosition.x, bottom - spacing * (i + 1));
                var label = row.GetComponentsInChildren<Text>(true).FirstOrDefault(x => x.gameObject.name == "Text");
                if (label != null) label.text = labels[i];
                var button = row.GetComponentInChildren<Button>(true);
                if (button != null) ClearPersistentCalls(button);
                foreach (var toggle in row.GetComponentsInChildren<Toggle>(true)) ClearPersistentCalls(toggle);
            }

            var contentRect = content as RectTransform;
            if (contentRect != null)
            {
                float requiredHeight = Mathf.Abs(bottom - spacing * names.Length) + Mathf.Max(70f, templateRect.sizeDelta.y * 0.55f);
                var scroll = content.GetComponentInParent<ScrollRect>();
                float viewportHeight = scroll != null && scroll.viewport != null ? scroll.viewport.rect.height : 0f;
                contentRect.anchorMin = new Vector2(0f, 1f);
                contentRect.anchorMax = new Vector2(1f, 1f);
                contentRect.pivot = new Vector2(0.5f, 1f);
                contentRect.anchoredPosition = Vector2.zero;
                contentRect.sizeDelta = new Vector2(contentRect.sizeDelta.x, Mathf.Max(requiredHeight, viewportHeight));
            }
        }

        private static void BuildLegacyChapters()
        {
            var legacy = PrefabUtility.LoadPrefabContents(LegacyLevelScroll);
            var legacyScene = legacy.scene;
            var options = PrefabUtility.LoadPrefabContents(LegacyOptions);
            try
            {
                var page = new GameObject("ChaptersPage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                SceneManager.MoveGameObjectToScene(page, legacy.scene);
                var pageRect = page.GetComponent<RectTransform>();
                Stretch(pageRect);
                page.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
                page.GetComponent<Image>().raycastTarget = false;

                legacy.name = "LegacyLevelScroll";
                legacy.transform.SetParent(page.transform, false);
                var legacyRect = legacy.GetComponent<RectTransform>();
                legacyRect.anchorMin = legacyRect.anchorMax = new Vector2(0.5f, 0.5f);
                legacyRect.pivot = new Vector2(0.5f, 0.5f);
                legacyRect.anchoredPosition = new Vector2(-265f, -42f);
                legacyRect.sizeDelta = new Vector2(1200f, 660f);

                var snap = legacy.GetComponentInChildren<SimpleScrollSnap>(true);
                if (snap == null) throw new InvalidOperationException("Legacy LevelScroll prefab is missing SimpleScrollSnap.");
                snap.UseAutomaticLayout = true;
                snap.SizeControl = SizeControl.Manual;
                snap.Size = new Vector2(640f, 360f);
                snap.AutomaticLayoutSpacing = 0.12f;
                snap.UseSwipeGestures = true;
                snap.UseHardSnapping = true;
                snap.UseUnscaledTime = true;

                var originalCard = legacy.transform.Find("Scroll-Snap/Content/Level1") ?? FindNamed(legacy.transform, "Level1");
                if (originalCard == null) throw new InvalidOperationException("Legacy LevelScroll prefab is missing its Level1 card template.");
                var templateRoot = new GameObject("Templates", typeof(RectTransform));
                templateRoot.transform.SetParent(page.transform, false);
                templateRoot.SetActive(false);
                var cardTemplate = UnityEngine.Object.Instantiate(originalCard.gameObject, templateRoot.transform, false);
                cardTemplate.name = "LevelCardTemplate";
                cardTemplate.SetActive(true);
                ConfigureLegacyCard(cardTemplate.transform);
                var cardButton = cardTemplate.GetComponent<Button>();
                if (cardButton != null) ClearPersistentCalls(cardButton);

                var content = snap.ScrollRect.content;
                if (content == null) throw new InvalidOperationException("Legacy SimpleScrollSnap has no content RectTransform.");
                for (int i = content.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(content.GetChild(i).gameObject);

                var back = FindNamed(legacy.transform, "Button_Back");
                RenameButton(back, "BackButton", "返回");
                var previous = FindNamed(legacy.transform, "Previous");
                var next = FindNamed(legacy.transform, "Next");
                ConfigureArrow(previous, "PreviousButton", "‹");
                ConfigureArrow(next, "NextButton", "›");

                var catRow = CloneLegacyDropdownRow(options.transform, "Full Screen Mode DropDown Variant", page.transform, "CategoryDropdown");
                var chapterRow = CloneLegacyDropdownRow(options.transform, "Quality DropDown Variant", page.transform, "ChapterDropdown");
                PositionTopRow(catRow, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(315f, -110f), new Vector2(390f, 64f));
                PositionTopRow(chapterRow, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(760f, -110f), new Vector2(440f, 64f));
                SetPanelText(catRow, "CategoryDropdown", "渲染分类");
                SetPanelText(chapterRow, "ChapterDropdown", "技术章节");

                AddLegacyText(page.transform, "ChapterTitle", "选择关卡", 30f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(315f, -45f), new Vector2(700f, 48f), TextAlignmentOptions.Left);
                var info = CreateLegacyPanel(page.transform, "LevelInfo", new Color(0.025f, 0.055f, 0.075f, 0.62f));
                SetAnchors(info.GetComponent<RectTransform>(), new Vector2(0.70f, 0.16f), new Vector2(0.97f, 0.84f));
                AddLegacyText(info.transform, "ChapterName", "05.01", 16f, new Vector2(0.07f, 0.87f), new Vector2(0.93f, 0.97f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Left, new Color(0.4f, 0.88f, 0.78f));
                AddLegacyText(info.transform, "LevelNumber", "05.01a", 18f, new Vector2(0.07f, 0.78f), new Vector2(0.93f, 0.87f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Left, new Color(1f, 0.79f, 0.45f));
                AddLegacyText(info.transform, "LevelTitle", "关卡名称", 28f, new Vector2(0.07f, 0.65f), new Vector2(0.93f, 0.80f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Left);
                AddLegacyText(info.transform, "LevelStatus", "可开始", 16f, new Vector2(0.07f, 0.56f), new Vector2(0.93f, 0.64f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Left, new Color(0.4f, 0.88f, 0.78f));
                AddLegacyText(info.transform, "LevelDescription", "", 17f, new Vector2(0.07f, 0.30f), new Vector2(0.93f, 0.55f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft);
                AddLegacyText(info.transform, "LevelProgress", "", 15f, new Vector2(0.07f, 0.20f), new Vector2(0.93f, 0.29f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Left, new Color(0.72f, 0.82f, 0.85f));
                AddLegacyText(info.transform, "LevelRequirements", "", 14f, new Vector2(0.07f, 0.11f), new Vector2(0.93f, 0.20f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft, new Color(0.72f, 0.82f, 0.85f));
                CreateLegacyButton(info.transform, "FavoriteButton", "收藏关卡", new Vector2(0.04f, 0.025f), new Vector2(0.47f, 0.105f));
                CreateLegacyButton(info.transform, "EntrySettingsButton", "进入设置", new Vector2(0.51f, 0.025f), new Vector2(0.96f, 0.105f));
                CreateLegacyButton(page.transform, "StartButton", "开始游戏", new Vector2(0.70f, 0.07f), new Vector2(0.97f, 0.14f));
                AddLegacyText(page.transform, "EmptyMessage", "该章节暂无关卡。", 20f, new Vector2(0.24f, 0.34f), new Vector2(0.63f, 0.48f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, new Color(0.72f, 0.82f, 0.85f));
                ConfigureFonts(page.transform);
                ClearAllUiPersistentCalls(page.transform);
                RemoveNonVisualBehaviours(page.transform, false);
                PrefabUtility.SaveAsPrefabAsset(page, ChapterPrefab);
                PrefabUtility.SaveAsPrefabAsset(cardTemplate, CardPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(options);
                EditorSceneManager.ClosePreviewScene(legacyScene);
            }
        }

        private static void BuildLegacyShell()
        {
            var old = AssetDatabase.LoadAssetAtPath<GameObject>(ResourcePrefab);
            var root = old != null ? PrefabUtility.LoadPrefabContents(ResourcePrefab) : new GameObject("LuoMenuShell", typeof(RectTransform), typeof(CanvasGroup));
            try
            {
                root.name = "LuoMenuShell";
                for (int i = root.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                if (root.GetComponent<CanvasGroup>() == null) root.AddComponent<CanvasGroup>();
                if (root.GetComponent<LuoMenuPrefabView>() == null) root.AddComponent<LuoMenuPrefabView>();
                Stretch(root.GetComponent<RectTransform>());
                InstantiateNested(HomePrefab, root.transform, "HomePage");
                InstantiateNested(ChapterPrefab, root.transform, "ChaptersPage");
                InstantiateNested(SettingsPrefab, root.transform, "SettingsPage");
                var view = root.GetComponent<LuoMenuPrefabView>();
                Assign(view, "homePage", root.transform.Find("HomePage")?.gameObject);
                Assign(view, "chaptersPage", root.transform.Find("ChaptersPage")?.gameObject);
                Assign(view, "settingsPage", root.transform.Find("SettingsPage")?.gameObject);
                foreach (var pair in new[]
                {
                    ("continueButton", "HomePage/ContinueButton"), ("chaptersButton", "HomePage/ChaptersButton"),
                    ("atlasButton", "HomePage/AtlasButton"), ("recordsButton", "HomePage/RecordsButton"),
                    ("settingsButton", "HomePage/SettingsButton"), ("aboutButton", "HomePage/AboutButton"),
                    ("quitButton", "HomePage/QuitButton")
                }) Assign(view, pair.Item1, Find(root, pair.Item2, typeof(Button)));
                Assign(view, "chapterBackButton", Find(root, "ChaptersPage/LegacyLevelScroll/BackButton", typeof(Button)));
                Assign(view, "categoryDropdown", Find(root, "ChaptersPage/CategoryDropdown/Bool Toggle/Dropdown", typeof(Dropdown)));
                Assign(view, "chapterDropdown", Find(root, "ChaptersPage/ChapterDropdown/Bool Toggle/Dropdown", typeof(Dropdown)));
                Assign(view, "cardTemplate", Find(root, "ChaptersPage/Templates/LevelCardTemplate", typeof(GameObject)));
                Assign(view, "previousCardButton", Find(root, "ChaptersPage/LegacyLevelScroll/PreviousButton", typeof(Button)));
                Assign(view, "nextCardButton", Find(root, "ChaptersPage/LegacyLevelScroll/NextButton", typeof(Button)));
                Assign(view, "favoriteButton", Find(root, "ChaptersPage/LevelInfo/FavoriteButton", typeof(Button)));
                Assign(view, "levelSettingsButton", Find(root, "ChaptersPage/LevelInfo/EntrySettingsButton", typeof(Button)));
                Assign(view, "startLevelButton", Find(root, "ChaptersPage/StartButton", typeof(Button)));
                foreach (var pair in new[]
                {
                    ("cardCounter", "ChaptersPage/ChapterTitle"), ("detailChapter", "ChaptersPage/LevelInfo/ChapterName"),
                    ("detailNumber", "ChaptersPage/LevelInfo/LevelNumber"), ("detailTitle", "ChaptersPage/LevelInfo/LevelTitle"),
                    ("detailStatus", "ChaptersPage/LevelInfo/LevelStatus"), ("detailDescription", "ChaptersPage/LevelInfo/LevelDescription"),
                    ("detailProgress", "ChaptersPage/LevelInfo/LevelProgress"), ("detailRequirements", "ChaptersPage/LevelInfo/LevelRequirements"),
                    ("chapterEmptyText", "ChaptersPage/EmptyMessage")
                }) Assign(view, pair.Item1, Find(root, pair.Item2, typeof(TMP_Text)));
                Assign(view, "legacySnap", root.GetComponentInChildren<SimpleScrollSnap>(true));
                Assign(view, "legacySettingsPanel", root.transform.Find("SettingsPage")?.GetComponent<LuoLegacySettingsPanel>());
                root.transform.Find("HomePage")?.gameObject.SetActive(false);
                root.transform.Find("ChaptersPage")?.gameObject.SetActive(false);
                root.transform.Find("SettingsPage")?.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, ResourcePrefab);
            }
            finally
            {
                if (old != null) PrefabUtility.UnloadPrefabContents(root);
                else UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Transform CloneLegacyDropdownRow(Transform sourceRoot, string rowName, Transform parent, string name)
        {
            var source = FindNamed(sourceRoot, rowName);
            if (source == null) throw new InvalidOperationException("Missing legacy dropdown row " + rowName);
            var clone = UnityEngine.Object.Instantiate(source.gameObject);
            clone.name = name;
            clone.transform.SetParent(null, false);
            SceneManager.MoveGameObjectToScene(clone, parent.gameObject.scene);
            clone.transform.SetParent(parent, false);
            RemoveNonVisualBehaviours(clone.transform, true);
            foreach (var dropdown in clone.GetComponentsInChildren<Dropdown>(true)) ClearPersistentCalls(dropdown);
            return clone.transform;
        }

        private static void ConfigureLegacyCard(Transform card)
        {
            var image = card.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = null;
                image.color = new Color(0.035f, 0.065f, 0.085f, 1f);
                image.raycastTarget = true;
            }
            var title = card.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault();
            if (title != null)
            {
                title.gameObject.name = "CardTitle";
                title.text = "关卡名称";
                title.alignment = TextAlignmentOptions.Bottom;
                title.fontSize = 36f;
                title.margin = new Vector4(14f, 6f, 14f, 20f);
            }
            AddLegacyText(card, "CardNumber", "05.01a", 18f, new Vector2(0f, 0.82f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, new Color(1f, 0.79f, 0.45f));
            AddLegacyText(card, "CardStatus", "可开始", 16f, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.18f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, new Color(0.4f, 0.88f, 0.78f));
        }

        private static void ConfigureArrow(Transform root, string name, string label)
        {
            if (root == null) return;
            RenameButton(root, name, label);
            var image = root.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = null;
                image.color = new Color(0f, 0f, 0f, 0.10f);
            }
            var rect = root.GetComponent<RectTransform>();
            if (rect != null) rect.sizeDelta = new Vector2(100f, 0f);
            if (root.GetComponentInChildren<TMP_Text>(true) == null && root.GetComponentInChildren<Text>(true) == null)
                AddLegacyText(root, "ArrowLabel", label, 82f, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        }

        private static void PositionTopRow(Transform row, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            var rect = row.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void PositionFooterButton(Transform button, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            if (button == null) return;
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void RenameButton(Transform root, string name, string label)
        {
            if (root == null) return;
            root.name = name;
            var button = root.GetComponent<Button>();
            if (button != null) ClearPersistentCalls(button);
            SetButtonLabel(root, label);
        }

        private static void SetButtonLabel(Transform root, string label)
        {
            if (root == null) return;
            var tmp = root.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null) tmp.text = label;
            var text = root.GetComponentInChildren<Text>(true);
            if (text != null) text.text = label;
        }

        private static void SetPanelText(Transform root, string name, string label)
        {
            var target = root.Find(name) ?? FindNamed(root, name);
            SetButtonLabel(target, label);
            if (target != null)
            {
                var text = target.GetComponent<Text>();
                if (text != null) text.text = label;
            }
        }

        private static Transform ContentOf(Transform panel)
        {
            if (panel == null) return null;
            var authored = panel.Find("Viewport/Content");
            if (authored != null) return authored;
            var scroll = panel.GetComponentInChildren<ScrollRect>(true);
            return scroll != null && scroll.content != null ? scroll.content : FindNamed(panel, "Content");
        }

        private static Transform FindNamed(Transform root, string name)
        {
            if (root == null) return null;
            foreach (var item in root.GetComponentsInChildren<Transform>(true))
                if (string.Equals(item.name, name, StringComparison.OrdinalIgnoreCase)) return item;
            return null;
        }

        private static void ConfigureFonts(Transform root)
        {
            var tmpFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FrameworkFont);
            var legacyFont = AssetDatabase.LoadAssetAtPath<Font>(LegacyFont);
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                if (tmpFont != null) text.font = tmpFont;
            if (legacyFont != null)
                foreach (var text in root.GetComponentsInChildren<Text>(true)) text.font = legacyFont;
        }

        private static void RemoveNonVisualBehaviours(Transform root, bool keepRebind)
        {
            var components = root.GetComponentsInChildren<MonoBehaviour>(true).Where(x => x != null).ToArray();
            foreach (var component in components)
            {
                string ns = component.GetType().Namespace ?? string.Empty;
                string typeName = component.GetType().Name;
                bool visual = ns.StartsWith("UnityEngine.UI", StringComparison.Ordinal) || ns.StartsWith("TMPro", StringComparison.Ordinal) ||
                              component is CanvasScaler || component is GraphicRaycaster ||
                              ns.StartsWith("DanielLochner.Assets.SimpleScrollSnap", StringComparison.Ordinal);
                bool rebind = keepRebind && ns == "UnityEngine.InputSystem.Samples.RebindUI" && typeName == "RebindActionUI";
                if (!visual && !rebind) UnityEngine.Object.DestroyImmediate(component);
            }
        }

        private static void ClearAllUiPersistentCalls(Transform root)
        {
            foreach (var button in root.GetComponentsInChildren<Button>(true)) ClearPersistentCalls(button);
            foreach (var toggle in root.GetComponentsInChildren<Toggle>(true)) ClearPersistentCalls(toggle);
            foreach (var dropdown in root.GetComponentsInChildren<Dropdown>(true)) ClearPersistentCalls(dropdown);
            foreach (var slider in root.GetComponentsInChildren<Slider>(true)) ClearPersistentCalls(slider);
        }

        private static void ClearPersistentCalls(Selectable selectable)
        {
            if (selectable is Button button) ClearPersistentCalls(button);
            else if (selectable is Toggle toggle) ClearPersistentCalls(toggle);
            else if (selectable is Dropdown dropdown) ClearPersistentCalls(dropdown);
            else if (selectable is Slider slider) ClearPersistentCalls(slider);
        }

        private static void ClearPersistentCalls(Button button)
        {
            ClearCalls(new SerializedObject(button), "m_OnClick.m_PersistentCalls.m_Calls");
        }

        private static void ClearPersistentCalls(Toggle toggle)
        {
            ClearCalls(new SerializedObject(toggle), "m_OnValueChanged.m_PersistentCalls.m_Calls");
        }

        private static void ClearPersistentCalls(Dropdown dropdown)
        {
            ClearCalls(new SerializedObject(dropdown), "m_OnValueChanged.m_PersistentCalls.m_Calls");
        }

        private static void ClearPersistentCalls(Slider slider)
        {
            ClearCalls(new SerializedObject(slider), "m_OnValueChanged.m_PersistentCalls.m_Calls");
        }

        private static void ClearCalls(SerializedObject serialized, string path)
        {
            var calls = serialized.FindProperty(path);
            if (calls == null) return;
            calls.arraySize = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateLegacyButton(Transform parent, string name, string label, Vector2 min, Vector2 max)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = root.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.03f);
            image.raycastTarget = true;
            root.GetComponent<Button>().targetGraphic = image;
            var textRoot = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textRoot.transform.SetParent(root.transform, false);
            var textRect = textRoot.GetComponent<RectTransform>();
            Stretch(textRect);
            var text = textRoot.GetComponent<TextMeshProUGUI>();
            text.text = label;
            text.fontSize = 36f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FrameworkFont);
            if (font != null) text.font = font;
        }

        private static GameObject CreateLegacyPanel(Transform parent, string name, Color color)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(parent, false);
            panel.GetComponent<Image>().color = color;
            panel.GetComponent<Image>().raycastTarget = false;
            return panel;
        }

        private static TMP_Text AddLegacyText(Transform parent, string name, string value, float size, Vector2 min, Vector2 max,
            Vector2 anchoredPosition, Vector2 sizeDelta, TextAlignmentOptions alignment, Color? color = null)
        {
            var textRoot = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textRoot.transform.SetParent(parent, false);
            var rect = textRoot.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            var text = textRoot.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color ?? Color.white;
            text.raycastTarget = false;
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FrameworkFont);
            if (font != null) text.font = font;
            return text;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect)
        {
            SetAnchors(rect, Vector2.zero, Vector2.one);
        }

        private static void InstantiateNested(string path, Transform parent, string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) throw new InvalidOperationException("Menu prefab is missing: " + path);
            var instance = PrefabUtility.InstantiatePrefab(asset, parent) as GameObject;
            instance.name = name;
        }

        private static UnityEngine.Object Find(GameObject root, string path, Type type)
        {
            var transform = root.transform.Find(path);
            if (transform == null) return null;
            if (type == typeof(GameObject)) return transform.gameObject;
            return transform.GetComponent(type);
        }

        private static void Assign(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);
            if (property == null) throw new InvalidOperationException("Serialized field not found: " + propertyName);
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
