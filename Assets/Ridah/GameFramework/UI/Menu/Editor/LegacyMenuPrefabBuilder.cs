using System;
using System.Linq;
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
        private const string PlaceholderCardSprite = MenuRoot + "/Art/PlaceholderCard.png";

        [MenuItem("LUO/Menu/Rebuild From Legacy UI")]
        public static string RebuildLegacyMenuAssets()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play Mode before rebuilding menu prefabs.");

            BuildFromOriginalMenuScene();
            LuoLegacyUtilityPagesBuilder.BuildAndAttach();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Copied the authored Main, LevelScroll and Options state tree from the original MainMenu scene into the Ridah-owned runtime shell, then attached the Inspector-editable atlas and records pages. Original menu and prefab files were not changed.";
        }

        private static void BuildFromOriginalMenuScene()
        {
            const string sourcePath = "Assets/Scenes/MainMenu/MainMenu.unity";
            var sourceScene = EditorSceneManager.OpenPreviewScene(sourcePath);
            var authoringScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                var sourceCanvas = sourceScene.GetRootGameObjects().FirstOrDefault(x => x.name == "Canvas");
                if (sourceCanvas == null)
                    throw new InvalidOperationException("The original MainMenu scene has no Canvas root.");

                var canvas = UnityEngine.Object.Instantiate(sourceCanvas);
                SceneManager.MoveGameObjectToScene(canvas, authoringScene);
                canvas.name = "LuoLegacyMenuCanvas";
                var canvasRect = canvas.GetComponent<RectTransform>();
                if (canvasRect != null)
                {
                    canvasRect.localScale = Vector3.one;
                    canvasRect.anchoredPosition3D = Vector3.zero;
                    canvasRect.anchorMin = Vector2.zero;
                    canvasRect.anchorMax = Vector2.one;
                    canvasRect.offsetMin = Vector2.zero;
                    canvasRect.offsetMax = Vector2.zero;
                }

                var menuRoot = canvas.transform.Find("MainMenu");
                var home = menuRoot != null ? menuRoot.Find("Main") : null;
                var chapters = menuRoot != null ? menuRoot.Find("LevelScroll") : null;
                var settings = menuRoot != null ? menuRoot.Find("Options") : null;
                if (menuRoot == null || home == null || chapters == null || settings == null)
                    throw new InvalidOperationException("The original Canvas must contain MainMenu/Main, MainMenu/LevelScroll and MainMenu/Options.");

                var canvasGroup = canvas.GetComponent<CanvasGroup>();
                if (canvasGroup == null) canvasGroup = canvas.AddComponent<CanvasGroup>();
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;

                RemoveComponentNamed(menuRoot.gameObject, "OnMessageEvent");
                ConfigureHomeCopy(home);
                ConfigureChapterCopy(chapters, settings, home);
                ConfigureSettingsCopy(settings);
                ConfigureFonts(canvas.transform, settings);

                var view = canvas.GetComponent<LuoMenuPrefabView>() ?? canvas.AddComponent<LuoMenuPrefabView>();
                Assign(view, "menuStateMachine", menuRoot.GetComponent<GameplayIngredients.StateMachines.StateMachine>());
                Assign(view, "homePage", home.gameObject);
                Assign(view, "chaptersPage", chapters.gameObject);
                Assign(view, "settingsPage", settings.gameObject);
                Assign(view, "continueButton", home.Find("ContinueButton")?.GetComponent<Button>());
                Assign(view, "chaptersButton", home.Find("ChaptersButton")?.GetComponent<Button>());
                Assign(view, "atlasButton", home.Find("AtlasButton")?.GetComponent<Button>());
                Assign(view, "recordsButton", home.Find("RecordsButton")?.GetComponent<Button>());
                Assign(view, "settingsButton", home.Find("SettingsButton")?.GetComponent<Button>());
                Assign(view, "aboutButton", home.Find("AboutButton")?.GetComponent<Button>());
                Assign(view, "quitButton", home.Find("QuitButton")?.GetComponent<Button>());
                Assign(view, "homeContinueLabel", home.Find("ContinueButton")?.GetComponentInChildren<TMP_Text>(true));
                Assign(view, "homeChapterLabel", home.Find("ChaptersButton")?.GetComponentInChildren<TMP_Text>(true));
                Assign(view, "homeAtlasLabel", home.Find("AtlasButton")?.GetComponentInChildren<TMP_Text>(true));
                Assign(view, "homeRecordsLabel", home.Find("RecordsButton")?.GetComponentInChildren<TMP_Text>(true));
                Assign(view, "homeSettingsLabel", home.Find("SettingsButton")?.GetComponentInChildren<TMP_Text>(true));
                Assign(view, "homeAboutLabel", home.Find("AboutButton")?.GetComponentInChildren<TMP_Text>(true));
                Assign(view, "homeQuitLabel", home.Find("QuitButton")?.GetComponentInChildren<TMP_Text>(true));
                Assign(view, "chapterBackButton", chapters.Find("Button_Back")?.GetComponent<Button>());
                Assign(view, "categoryDropdown", chapters.Find("CategoryDropdown/Dropdown")?.GetComponent<Dropdown>());
                Assign(view, "chapterDropdown", chapters.Find("ChapterDropdown/Dropdown")?.GetComponent<Dropdown>());
                Assign(view, "legacySnap", chapters.GetComponentInChildren<LuoLevelCardSnap>(true));
                Assign(view, "cardTemplate", chapters.Find("Templates/LevelCardTemplate")?.gameObject);
                Assign(view, "previousCardButton", chapters.Find("Scroll-Snap/Previous")?.GetComponent<Button>());
                Assign(view, "nextCardButton", chapters.Find("Scroll-Snap/Next")?.GetComponent<Button>());
                Assign(view, "cardCounter", chapters.Find("ChapterTitle")?.GetComponent<TMP_Text>());
                var levelInfo = chapters.Find("LevelInfo");
                Assign(view, "detailChapter", levelInfo?.Find("ChapterName")?.GetComponent<TMP_Text>());
                Assign(view, "detailNumber", levelInfo?.Find("LevelNumber")?.GetComponent<TMP_Text>());
                Assign(view, "detailTitle", levelInfo?.Find("LevelTitle")?.GetComponent<TMP_Text>());
                Assign(view, "detailStatus", levelInfo?.Find("LevelStatus")?.GetComponent<TMP_Text>());
                Assign(view, "detailDescription", levelInfo?.Find("LevelDescription")?.GetComponent<TMP_Text>());
                Assign(view, "detailProgress", levelInfo?.Find("LevelProgress")?.GetComponent<TMP_Text>());
                Assign(view, "detailRequirements", levelInfo?.Find("LevelRequirements")?.GetComponent<TMP_Text>());
                Assign(view, "favoriteButton", levelInfo?.Find("FavoriteButton")?.GetComponent<Button>());
                Assign(view, "detailFavoriteLabel", levelInfo?.Find("FavoriteButton")?.GetComponentInChildren<TMP_Text>(true));
                Assign(view, "levelSettingsButton", chapters.Find("EntrySettingsButton")?.GetComponent<Button>());
                Assign(view, "startLevelButton", chapters.Find("StartButton")?.GetComponent<Button>());
                Assign(view, "chapterEmptyText", chapters.Find("EmptyMessage")?.GetComponent<TMP_Text>());
                Assign(view, "legacySettingsPanel", settings.GetComponent<LuoLegacySettingsPanel>());

                PrefabUtility.SaveAsPrefabAsset(canvas, ResourcePrefab);
                var savedRoot = PrefabUtility.LoadPrefabContents(ResourcePrefab);
                try
                {
                    savedRoot.transform.localScale = Vector3.one;
                    var savedRect = savedRoot.GetComponent<RectTransform>();
                    if (savedRect != null)
                    {
                        savedRect.anchoredPosition3D = Vector3.zero;
                        savedRect.anchorMin = Vector2.zero;
                        savedRect.anchorMax = Vector2.one;
                        savedRect.offsetMin = Vector2.zero;
                        savedRect.offsetMax = Vector2.zero;
                    }
                    if (savedRoot.transform.localScale == Vector3.zero)
                        throw new InvalidOperationException("The saved legacy menu root must have a non-zero scale.");
                    PrefabUtility.SaveAsPrefabAsset(savedRoot, ResourcePrefab);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(savedRoot);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(authoringScene, true);
                EditorSceneManager.ClosePreviewScene(sourceScene);
            }
        }

        private static void ConfigureHomeCopy(Transform home)
        {
            var start = home.Find("Button_Start");
            var tutorial = home.Find("Button_Tutorial");
            var options = home.Find("Button_Options");
            var load = home.Find("Button_Load");
            var exit = home.Find("Button_Exit");
            if (start == null || tutorial == null || options == null || load == null || exit == null)
                throw new InvalidOperationException("The original Main state is missing one of its five authored buttons.");

            RenameButton(start, "ContinueButton", "继续游戏");
            RenameButton(tutorial, "AtlasButton", "渲染图鉴");
            RenameButton(options, "SettingsButton", "游戏设置");
            RenameButton(load, "ChaptersButton", "章节选择");
            RenameButton(exit, "QuitButton", "退出游戏");

            ClearPersistentCalls(start.GetComponent<Button>());
            ClearPersistentCalls(tutorial.GetComponent<Button>());
            ClearPersistentCalls(exit.GetComponent<Button>());
            RemoveComponentNamed(exit.gameObject, "ApplicationExitAction");

            var records = CloneOldButton(tutorial, home, "RecordsButton", "游戏记录", new Vector2(130f, 280f));
            var about = CloneOldButton(tutorial, home, "AboutButton", "关于 LUO", new Vector2(130f, 70f));
            var startRect = start.GetComponent<RectTransform>();
            if (startRect != null)
            {
                var buttons = new[] { start, load, tutorial, records, options, about, exit };
                const float firstY = 450f;
                const float rowSpacing = 64f;
                for (int i = 0; i < buttons.Length; i++)
                {
                    var rect = buttons[i].GetComponent<RectTransform>();
                    if (rect == null) continue;
                    rect.anchorMin = rect.anchorMax = Vector2.zero;
                    rect.sizeDelta = startRect.sizeDelta;
                    rect.anchoredPosition = new Vector2(startRect.anchoredPosition.x, firstY - rowSpacing * i);
                }
            }

            var title = home.Find("Title")?.GetComponent<Text>();
            if (title != null) title.text = "LUO";
            foreach (var button in home.GetComponentsInChildren<Button>(true))
                button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
        }

        private static Transform CloneOldButton(Transform source, Transform parent, string name, string label, Vector2 position)
        {
            if (source == null) throw new InvalidOperationException("Cannot clone legacy button; source was not found for " + name + ".");
            var clone = UnityEngine.Object.Instantiate(source.gameObject, parent, false).transform;
            clone.name = name;
            var button = clone.GetComponent<Button>();
            ClearPersistentCalls(button);
            SetButtonLabel(clone, label);
            if (button != null) button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            var sourceRect = source.GetComponent<RectTransform>();
            var cloneRect = clone.GetComponent<RectTransform>();
            if (sourceRect != null && cloneRect != null) SetButtonPosition(clone, sourceRect, position);
            return clone;
        }

        private static void SetButtonPosition(Transform button, RectTransform sourceRect, Vector2 position)
        {
            var rect = button != null ? button.GetComponent<RectTransform>() : null;
            if (rect == null || sourceRect == null) return;
            rect.anchorMin = sourceRect.anchorMin;
            rect.anchorMax = sourceRect.anchorMax;
            rect.pivot = sourceRect.pivot;
            rect.sizeDelta = sourceRect.sizeDelta;
            rect.anchoredPosition = position;
        }

        private static void ConfigureChapterCopy(Transform page, Transform settings, Transform home)
        {
            var scrollRect = page.GetComponentInChildren<ScrollRect>(true);
            var scrollContent = scrollRect != null ? scrollRect.content : null;
            if (scrollRect == null || scrollContent == null)
                throw new InvalidOperationException("The original LevelScroll state is missing a ScrollRect or its Content.");
            var cardSnap = scrollRect.GetComponent<LuoLevelCardSnap>() ?? scrollRect.gameObject.AddComponent<LuoLevelCardSnap>();
            cardSnap.ConfigureLayout(new Vector2(640f, 360f), 88f);
            scrollRect.horizontal = true;
            scrollRect.vertical = false;
            scrollRect.inertia = false;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            ClearPersistentCalls(scrollRect);

            foreach (string buttonName in new[] { "Button_Back", "Previous", "Next" })
                ClearPersistentCalls(FindNamed(page, buttonName)?.GetComponent<Button>());
            SetPanelText(page, "Button_Back", "返回");

            var viewport = scrollRect.viewport != null ? scrollRect.viewport.transform : scrollRect.transform.Find("Viewport");
            var viewportImage = viewport != null ? viewport.GetComponent<Image>() : null;
            if (viewportImage != null)
            {
                // This Image also supplies the stencil mask, so keep the Graphic enabled
                // but remove the stretched file-browser icon from the old scroll template.
                viewportImage.sprite = null;
                viewportImage.color = new Color(1f, 1f, 1f, 0f);
                viewportImage.raycastTarget = false;
            }

            var snapRect = scrollRect.GetComponent<RectTransform>();
            if (snapRect != null)
            {
                snapRect.anchorMin = Vector2.zero;
                snapRect.anchorMax = new Vector2(0.66f, 1f);
                snapRect.offsetMin = Vector2.zero;
                snapRect.offsetMax = Vector2.zero;
            }

            var previous = scrollRect.transform.Find("Previous");
            var next = scrollRect.transform.Find("Next");
            ConfigureArrow(previous, "Previous", "‹");
            ConfigureArrow(next, "Next", "›");
            PositionFooterButton(previous, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-340f, 0f), new Vector2(72f, 112f));
            PositionFooterButton(next, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(340f, 0f), new Vector2(72f, 112f));

            foreach (var card in scrollContent.GetComponentsInChildren<Transform>(true)
                         .Where(x => x.parent == scrollContent && x.name.StartsWith("Level", StringComparison.OrdinalIgnoreCase)))
            {
                var button = card.GetComponent<Button>();
                ClearPersistentCalls(button);
                RemoveComponentNamed(card.gameObject, "SendMessageAction");
                RemoveComponentNamed(card.gameObject, "ToggleGameObjectAction");
            }

            var sourceCard = scrollContent.Find("Level1");
            if (sourceCard == null)
                throw new InvalidOperationException("The original LevelScroll state has no Level1 card template.");
            var templates = new GameObject("Templates", typeof(RectTransform));
            templates.transform.SetParent(page, false);
            templates.SetActive(false);
            var cardTemplate = UnityEngine.Object.Instantiate(sourceCard.gameObject, templates.transform, false);
            cardTemplate.name = "LevelCardTemplate";
            cardTemplate.SetActive(true);
            ClearPersistentCalls(cardTemplate.GetComponent<Button>());
            RemoveComponentNamed(cardTemplate, "SendMessageAction");
            RemoveComponentNamed(cardTemplate, "ToggleGameObjectAction");
            ConfigureLegacyCard(cardTemplate.transform);
            cardTemplate.SetActive(false);

            var optionsPanel = settings.Find("GraphicPanel");
            var category = CloneLegacyDropdownRowForMenu(optionsPanel, "Full Screen Mode DropDown Variant", page, "CategoryDropdown");
            var chapter = CloneLegacyDropdownRowForMenu(optionsPanel, "Quality DropDown Variant", page, "ChapterDropdown");
            ConfigureLegacyDropdownRow(category);
            ConfigureLegacyDropdownRow(chapter);
            PositionTopRow(category, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -58f), new Vector2(280f, 126f));
            PositionTopRow(chapter, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(340f, -58f), new Vector2(960f, 66f));
            var categoryLabel = category.Find("Label") as RectTransform;
            if (categoryLabel != null)
            {
                categoryLabel.anchorMin = new Vector2(0.04f, 0.54f);
                categoryLabel.anchorMax = new Vector2(0.96f, 0.98f);
                categoryLabel.offsetMin = Vector2.zero;
                categoryLabel.offsetMax = Vector2.zero;
            }
            var categorySelect = category.GetComponentInChildren<Dropdown>(true)?.GetComponent<RectTransform>();
            if (categorySelect != null)
            {
                categorySelect.anchorMin = new Vector2(0.04f, 0.05f);
                categorySelect.anchorMax = new Vector2(0.96f, 0.48f);
                categorySelect.offsetMin = Vector2.zero;
                categorySelect.offsetMax = Vector2.zero;
            }
            var chapterLabel = chapter.Find("Label") as RectTransform;
            if (chapterLabel != null)
            {
                chapterLabel.anchorMin = new Vector2(0f, 0f);
                chapterLabel.anchorMax = new Vector2(0.30f, 1f);
                chapterLabel.offsetMin = Vector2.zero;
                chapterLabel.offsetMax = Vector2.zero;
            }
            var chapterSelect = chapter.GetComponentInChildren<Dropdown>(true)?.GetComponent<RectTransform>();
            if (chapterSelect != null)
            {
                chapterSelect.anchorMin = new Vector2(0.32f, 0.08f);
                chapterSelect.anchorMax = new Vector2(0.98f, 0.92f);
                chapterSelect.offsetMin = Vector2.zero;
                chapterSelect.offsetMax = Vector2.zero;
            }
            SetPanelText(category, "CategoryDropdown", "渲染分类");
            SetPanelText(chapter, "ChapterDropdown", "技术章节");

            AddLegacyText(page, "ChapterTitle", "选择关卡", 22f,
                new Vector2(0.15f, 0.76f), new Vector2(0.52f, 0.84f), Vector2.zero, Vector2.zero,
                TextAlignmentOptions.Center, Color.white);

            var info = CreateLegacyPanel(page, "LevelInfo", new Color(0.025f, 0.055f, 0.075f, 0.48f));
            SetAnchors(info.GetComponent<RectTransform>(), new Vector2(0.70f, 0.18f), new Vector2(0.97f, 0.82f));
            AddLegacyText(info.transform, "ChapterName", "", 16f, new Vector2(0.07f, 0.88f), new Vector2(0.93f, 0.98f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Left, new Color(0.70f, 0.90f, 0.95f));
            AddLegacyText(info.transform, "LevelNumber", "", 18f, new Vector2(0.07f, 0.78f), new Vector2(0.93f, 0.88f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Left, new Color(1f, 0.86f, 0.63f));
            AddLegacyText(info.transform, "LevelTitle", "关卡名称", 26f, new Vector2(0.07f, 0.62f), new Vector2(0.93f, 0.80f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Left);
            AddLegacyText(info.transform, "LevelStatus", "", 17f, new Vector2(0.07f, 0.52f), new Vector2(0.93f, 0.62f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Left, new Color(0.54f, 0.90f, 0.77f));
            AddLegacyText(info.transform, "LevelDescription", "", 17f, new Vector2(0.07f, 0.31f), new Vector2(0.93f, 0.51f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft);
            AddLegacyText(info.transform, "LevelProgress", "", 15f, new Vector2(0.07f, 0.20f), new Vector2(0.93f, 0.30f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Left, new Color(0.83f, 0.89f, 0.91f));
            AddLegacyText(info.transform, "LevelRequirements", "", 15f, new Vector2(0.07f, 0.08f), new Vector2(0.93f, 0.19f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Left, new Color(0.83f, 0.89f, 0.91f));

            var sourceButton = home.Find("ChaptersButton");
            var favorite = CloneOldButton(sourceButton, info.transform, "FavoriteButton", "收藏关卡", Vector2.zero);
            PositionFooterButton(favorite, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(130f, 38f), new Vector2(230f, 58f));
            SetButtonTextSize(favorite, 25f, Color.white);
            var entrySettings = CloneOldButton(sourceButton, page, "EntrySettingsButton", "进入设置", Vector2.zero);
            PositionFooterButton(entrySettings, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-430f, 54f), new Vector2(200f, 58f));
            SetButtonTextSize(entrySettings, 25f, Color.white);
            SetButtonPlate(entrySettings);
            var start = CloneOldButton(home.Find("ContinueButton"), page, "StartButton", "开始游戏", Vector2.zero);
            PositionFooterButton(start, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-170f, 54f), new Vector2(220f, 58f));
            SetButtonTextSize(start, 25f, Color.white);
            SetButtonPlate(start);
            var empty = AddLegacyText(page, "EmptyMessage", "", 22f,
                new Vector2(0.22f, 0.42f), new Vector2(0.68f, 0.58f), Vector2.zero, Vector2.zero,
                TextAlignmentOptions.Center, Color.white);
            empty.gameObject.SetActive(false);
        }

        private static void ConfigureSettingsCopy(Transform settings)
        {
            AddSettingsRows(settings);
            AddSettingsFooterButtons(settings);
            NormalizeLegacySettingsLayout(settings);
            SetPanelText(settings, "Title", "游戏设置");
            SetPanelText(settings, "Button_Graph", "图形");
            SetPanelText(settings, "Button_Control", "控制");
            SetPanelText(settings, "Button_Audio", "音频");
            SetPanelText(settings, "Button_Back", "取消");
            SetPanelText(settings, "ApplyButton", "应用");
            SetPanelText(settings, "Button_Defaults", "恢复默认");
            SetPanelText(settings, "Button_Reset", "恢复默认按键");


            var apply = settings.Find("ApplyButton")?.GetComponent<Button>();
            ClearPersistentCalls(apply);
            var defaults = settings.Find("Button_Defaults")?.GetComponent<Button>();
            ClearPersistentCalls(defaults);
            foreach (string buttonName in new[] { "Button_Graph", "Button_Control", "Button_Audio", "Button_Back" })
                ClearPersistentCalls(settings.Find(buttonName)?.GetComponent<Button>());
            ClearPersistentCalls(FindNamed(settings.Find("ControlPanel"), "Button_Reset")?.GetComponent<Button>());
            foreach (var dropdown in settings.GetComponentsInChildren<Dropdown>(true)) ClearPersistentCalls(dropdown);
            foreach (var toggle in settings.GetComponentsInChildren<Toggle>(true)) ClearPersistentCalls(toggle);
            foreach (var slider in settings.GetComponentsInChildren<Slider>(true)) ClearPersistentCalls(slider);

            var legacyBrightness = FindNamed(settings.Find("GraphicPanel"), "brightness");
            if (legacyBrightness != null)
            {
                foreach (var selectable in legacyBrightness.GetComponentsInChildren<Selectable>(true))
                    selectable.interactable = false;
                SetButtonLabel(legacyBrightness, "亮度（未接入）");
            }

            foreach (var behaviour in settings.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null) continue;
                string ns = behaviour != null ? behaviour.GetType().Namespace ?? string.Empty : string.Empty;
                string typeName = behaviour != null ? behaviour.GetType().Name : string.Empty;
                if (!ns.StartsWith("GameOptionsUtility", StringComparison.Ordinal) && typeName != "ButtonApplyOptions") continue;

                // Keep the legacy dropdown's list scrolling helper. The framework panel owns
                // the setting values and listeners, so the old option writers stay disabled.
                behaviour.enabled = typeName == "DropDownAutoScrollOnChange";
            }

            var panel = settings.GetComponent<LuoLegacySettingsPanel>() ?? settings.gameObject.AddComponent<LuoLegacySettingsPanel>();
            Assign(panel, "localizedFont", AssetDatabase.LoadAssetAtPath<Font>(LegacyFont));
            var view = settings.GetComponentInParent<LuoMenuPrefabView>();
            if (view != null) Assign(view, "legacySettingsPanel", panel);
        }

        private static void RemoveComponentNamed(GameObject root, string typeName)
        {
            if (root == null) return;
            foreach (var component in root.GetComponents<Component>())
            {
                if (component != null && string.Equals(component.GetType().Name, typeName, StringComparison.Ordinal))
                    UnityEngine.Object.DestroyImmediate(component);
            }
        }

        private static Transform CloneLegacyDropdownRowForMenu(Transform sourceRoot, string rowName, Transform parent, string name)
        {
            var source = FindNamed(sourceRoot, rowName);
            if (source == null) throw new InvalidOperationException("Missing original dropdown row " + rowName);
            var clone = UnityEngine.Object.Instantiate(source.gameObject, parent, false).transform;
            clone.name = name;
            foreach (var behaviour in clone.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour != null && (behaviour.GetType().Namespace ?? string.Empty).StartsWith("GameOptionsUtility", StringComparison.Ordinal))
                    behaviour.enabled = false;
            }
            foreach (var dropdown in clone.GetComponentsInChildren<Dropdown>(true)) ClearPersistentCalls(dropdown);
            return clone;
        }

        private static void ConfigureLegacyDropdownRow(Transform row)
        {
            if (row == null) return;
            var label = row.Find("Label") as RectTransform;
            if (label != null)
            {
                label.anchorMin = new Vector2(0f, 0f);
                label.anchorMax = new Vector2(0.40f, 1f);
                label.offsetMin = Vector2.zero;
                label.offsetMax = Vector2.zero;
                var labelText = label.GetComponentInChildren<Text>(true);
                if (labelText != null)
                {
                    labelText.fontSize = 24;
                    labelText.alignment = TextAnchor.MiddleLeft;
                    labelText.horizontalOverflow = HorizontalWrapMode.Overflow;
                }
            }

            var dropdown = row.GetComponentInChildren<Dropdown>(true);
            var rect = dropdown != null ? dropdown.GetComponent<RectTransform>() : null;
            if (rect != null)
            {
                rect.anchorMin = new Vector2(0.42f, 0.08f);
                rect.anchorMax = new Vector2(0.98f, 0.92f);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }

            var caption = dropdown != null ? dropdown.captionText : null;
            if (caption != null)
            {
                var captionRect = caption.rectTransform;
                captionRect.anchorMin = Vector2.zero;
                captionRect.anchorMax = Vector2.one;
                captionRect.offsetMin = new Vector2(14f, 0f);
                captionRect.offsetMax = new Vector2(-52f, 0f);
                captionRect.anchoredPosition = Vector2.zero;
                captionRect.sizeDelta = Vector2.zero;
                caption.fontSize = 21;
                caption.alignment = TextAnchor.MiddleLeft;
                caption.horizontalOverflow = HorizontalWrapMode.Overflow;
                caption.verticalOverflow = VerticalWrapMode.Truncate;
            }

            if (dropdown != null && dropdown.template != null)
            {
                var itemLabel = FindNamed(dropdown.template, "Item Label")?.GetComponent<Text>();
                if (itemLabel != null)
                {
                    itemLabel.fontSize = 20;
                    itemLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
                    itemLabel.verticalOverflow = VerticalWrapMode.Truncate;
                }
            }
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

                ClearAllUiPersistentCalls(root.transform);
                RemoveNonVisualBehaviours(root.transform, true);
                var panel = root.AddComponent<LuoLegacySettingsPanel>();
                Assign(panel, "localizedFont", AssetDatabase.LoadAssetAtPath<Font>(LegacyFont));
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

            if (FindNamed(graphicContent, "MSAA DropDown Variant") == null)
            {
                var aaRow = FindNamed(graphicContent, "URP AntiAliasing Dropdown Variant");
                if (aaRow == null)
                    throw new InvalidOperationException("Legacy Options is missing its authored URP anti-aliasing dropdown row; cannot add the separate MSAA control.");
                var msaaRow = UnityEngine.Object.Instantiate(aaRow.gameObject, graphicContent, false).transform;
                msaaRow.name = "MSAA DropDown Variant";
                SetButtonLabel(msaaRow, "MSAA");
                var cameraAaScript = msaaRow.GetComponentInChildren<GameOptionsUtility.URP.URPAntiAliasingDropdown>(true);
                if (cameraAaScript != null) UnityEngine.Object.DestroyImmediate(cameraAaScript, true);
                var msaaDropdown = msaaRow.GetComponentInChildren<Dropdown>(true);
                if (msaaDropdown != null) ClearPersistentCalls(msaaDropdown);
            }

            var brightnessRow = FindNamed(graphicContent, "brightness");
            if (brightnessRow == null)
                throw new InvalidOperationException("Legacy Options is missing its authored brightness slider row; cannot add the render-scale setting in the same visual system.");
            if (FindNamed(graphicContent, "ScreenPercentage") == null)
            {
                var renderScale = UnityEngine.Object.Instantiate(brightnessRow.gameObject, graphicContent, false).transform;
                renderScale.name = "ScreenPercentage";
                SetButtonLabel(renderScale, "渲染比例");
                RemoveNonVisualBehaviours(renderScale, false);
                foreach (var selectable in renderScale.GetComponentsInChildren<Selectable>(true)) ClearPersistentCalls(selectable);
            }
        }

        [MenuItem("LUO/Menu/Restore Legacy Settings Layout")]
        public static void RestoreLegacySettingsInRuntimeShell()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before editing the settings prefab.");

            var sourceScene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/MainMenu/MainMenu.unity");
            GameObject shell = null;
            try
            {
                var canvas = sourceScene.GetRootGameObjects().FirstOrDefault(x => x.name == "Canvas");
                var source = canvas != null ? canvas.transform.Find("MainMenu/Options") : null;
                if (source == null) throw new InvalidOperationException("Original settings layout was not found.");
                shell = PrefabUtility.LoadPrefabContents(ResourcePrefab);
                var settings = shell.transform.Find("MainMenu/Options");
                if (settings == null) throw new InvalidOperationException("Runtime settings layout was not found.");

                CopySettingsVisuals(source, settings);
                NormalizeLegacySettingsLayout(settings);
                AddSettingsFooterButtons(settings);
                var panel = settings.GetComponent<LuoLegacySettingsPanel>() ?? settings.gameObject.AddComponent<LuoLegacySettingsPanel>();
                Assign(panel, "localizedFont", AssetDatabase.LoadAssetAtPath<Font>(LegacyFont));
                PrefabUtility.SaveAsPrefabAsset(shell, ResourcePrefab);
            }
            finally
            {
                if (shell != null) PrefabUtility.UnloadPrefabContents(shell);
                EditorSceneManager.ClosePreviewScene(sourceScene);
            }
        }

        private static void CopySettingsVisuals(Transform source, Transform target)
        {
            var fromRect = source as RectTransform;
            var toRect = target as RectTransform;
            if (fromRect != null && toRect != null)
            {
                toRect.anchorMin = fromRect.anchorMin;
                toRect.anchorMax = fromRect.anchorMax;
                toRect.pivot = fromRect.pivot;
                toRect.sizeDelta = fromRect.sizeDelta;
                toRect.anchoredPosition3D = fromRect.anchoredPosition3D;
                toRect.localRotation = fromRect.localRotation;
                toRect.localScale = fromRect.localScale;
            }

            var fromImage = source.GetComponent<Image>();
            var toImage = target.GetComponent<Image>();
            if (fromImage != null && toImage != null)
            {
                toImage.sprite = fromImage.sprite;
                toImage.type = fromImage.type;
                toImage.color = fromImage.color;
                toImage.preserveAspect = fromImage.preserveAspect;
                toImage.fillCenter = fromImage.fillCenter;
                toImage.fillAmount = fromImage.fillAmount;
                toImage.fillMethod = fromImage.fillMethod;
                toImage.fillOrigin = fromImage.fillOrigin;
                toImage.fillClockwise = fromImage.fillClockwise;
            }

            var fromText = source.GetComponent<Text>();
            var toText = target.GetComponent<Text>();
            if (fromText != null && toText != null)
            {
                if (fromText.font != null) toText.font = fromText.font;
                toText.fontSize = fromText.fontSize;
                toText.fontStyle = fromText.fontStyle;
                toText.alignment = fromText.alignment;
                toText.color = fromText.color;
                toText.lineSpacing = fromText.lineSpacing;
                toText.horizontalOverflow = fromText.horizontalOverflow;
                toText.verticalOverflow = fromText.verticalOverflow;
                toText.raycastTarget = false;
            }

            var fromSelectable = source.GetComponent<Selectable>();
            var toSelectable = target.GetComponent<Selectable>();
            if (fromSelectable != null && toSelectable != null)
            {
                toSelectable.transition = fromSelectable.transition;
                toSelectable.colors = fromSelectable.colors;
                toSelectable.spriteState = fromSelectable.spriteState;
            }

            foreach (Transform child in source)
            {
                var match = target.Find(child.name);
                if (match == null) continue;
                match.gameObject.SetActive(child.gameObject.activeSelf);
                CopySettingsVisuals(child, match);
            }
        }

        private static void NormalizeLegacySettingsLayout(Transform root)
        {
            var graphics = ContentOf(root.Find("GraphicPanel"));
            if (graphics == null) throw new InvalidOperationException("Missing legacy graphics content.");
            foreach (var rowName in new[] { "Refresh Rate Dropdown Variant", "MSAA DropDown Variant", "Upscaling Method DropDown", "FPS control Dropdown Variant" })
                ReplaceWithLegacyDropdown(graphics, rowName);

            LayoutCompactSettingsRows(root.Find("GraphicPanel"), new[]
            {
                "Full Screen Mode DropDown Variant", "Resolution DropDown Variant", "Target Framerate DropDown Variant",
                "VSync Toggle Variant", "Quality DropDown Variant", "URP AntiAliasing Dropdown Variant",
                "brightness", "DisplaySpeed", "Anisotropic", "Refresh Rate Dropdown Variant",
                "MSAA DropDown Variant", "Upscaling Method DropDown", "FPS control Dropdown Variant", "ScreenPercentage",
                "ShowTimerRow", "ShowMovementDataRow", "ShowTipsRow", "EnglishRow", "ReduceMotionRow", "HighContrastRow", "AutoSaveRow"
            });
            var controls = ContentOf(root.Find("ControlPanel"));
            foreach (var duplicate in new[] { "DisplaySpeed", "Anisotropic", "brightness" })
            {
                var row = FindNamed(controls, duplicate);
                if (row != null) row.gameObject.SetActive(false);
            }
            LayoutCompactSettingsRows(root.Find("ControlPanel"), new[]
            {
                "AutoBhop", "MiddleWheelJump", "ForwardInput", "BackInput", "LeftInput", "RightInput",
                "JumpInput", "CrouchInput", "InteractInput", "ChoiceInput", "Pause", "Shoot", "Sensitivity"
            }, true);
            LayoutCompactSettingsRows(root.Find("AudioPanel"), new[] { "Game", "Shoot", "BGM", "SubtitlesRow" });
            ConfigureSettingsRaycasts(root);
        }

        private static void ConfigureSettingsRaycasts(Transform root)
        {
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
            {
                if (graphic is Text || graphic is TMP_Text)
                {
                    graphic.raycastTarget = false;
                    continue;
                }

                // Scroll view viewports need raycasts for wheel input. Decorative
                // images must never intercept the controls underneath them.
                bool scrollSurface = graphic.GetComponent<ScrollRect>() != null ||
                                     graphic.GetComponent<Mask>() != null;
                if (!scrollSurface && graphic.GetComponentInParent<Selectable>(true) == null)
                    graphic.raycastTarget = false;
            }
        }

        private static void ReplaceWithLegacyDropdown(Transform content, string name)
        {
            var template = FindNamed(content, "Full Screen Mode DropDown Variant");
            if (template == null) throw new InvalidOperationException("Missing legacy dropdown template.");
            var previous = FindNamed(content, name);
            int index = previous != null ? previous.GetSiblingIndex() : content.childCount;
            var row = UnityEngine.Object.Instantiate(template.gameObject, content, false).transform;
            row.name = name;
            if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            row.SetSiblingIndex(Mathf.Min(index, content.childCount - 1));
            RemoveNonVisualBehaviours(row, false);
            ClearAllUiPersistentCalls(row);
            var label = FindNamed(row, "Label")?.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                if (name == "Refresh Rate Dropdown Variant") label.text = "刷新率";
                else if (name == "MSAA DropDown Variant") label.text = "多重采样";
                else if (name == "Upscaling Method DropDown") label.text = "升频滤镜";
                else label.text = "FPS 键盘方案";
            }
        }

        private static void LayoutCompactSettingsRows(Transform panel, string[] names, bool resetButton = false)
        {
            if (panel == null) return;
            var viewport = panel.Find("Viewport");
            var content = viewport != null ? viewport.Find("Content") : null;
            var viewportRect = viewport as RectTransform;
            var contentRect = content as RectTransform;
            if (viewportRect == null || contentRect == null)
                throw new InvalidOperationException("Missing settings viewport: " + panel.name);

            var scroll = viewport.GetComponent<ScrollRect>() ?? viewport.gameObject.AddComponent<ScrollRect>();
            scroll.verticalScrollbar = null;
            scroll.horizontalScrollbar = null;
            var oldScrollbar = panel.Find("SettingsScrollbar");
            if (oldScrollbar != null) UnityEngine.Object.DestroyImmediate(oldScrollbar.gameObject);

            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = new Vector2(0f, 100f);
            viewportRect.offsetMax = Vector2.zero;
            var mask = viewport.GetComponent<RectMask2D>() ?? viewport.gameObject.AddComponent<RectMask2D>();
            mask.padding = Vector4.zero;
            scroll.content = contentRect;
            scroll.viewport = viewportRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = true;
            scroll.scrollSensitivity = 35f;
            var viewportImage = viewport.GetComponent<Image>();
            if (viewportImage != null) viewportImage.raycastTarget = true;

            const float first = 80f, pitch = 50f, height = 96f;
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            for (int i = 0; i < names.Length; i++)
            {
                var row = FindNamed(content, names[i]);
                var rect = row as RectTransform;
                if (rect == null) continue;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, -first - pitch * i);
                rect.sizeDelta = new Vector2(0f, height);
                row.gameObject.SetActive(true);
            }
            float required = first + pitch * (names.Length - 1) + height + 24f;
            if (resetButton)
            {
                var reset = FindNamed(content, "Button_Reset") as RectTransform;
                if (reset != null)
                {
                    reset.anchorMin = reset.anchorMax = new Vector2(0.5f, 1f);
                    reset.pivot = new Vector2(0.5f, 1f);
                    reset.anchoredPosition = new Vector2(0f, -first - pitch * names.Length);
                    reset.sizeDelta = new Vector2(320f, 70f);
                    required = Mathf.Max(required, first + pitch * names.Length + 94f);
                }
            }
            contentRect.sizeDelta = new Vector2(0f, required);
        }

        private static void AddSettingsFooterButtons(Transform root)
        {
            var delete = root.Find("DeleteProgressButton");
            if (delete != null) UnityEngine.Object.DestroyImmediate(delete.gameObject);
            var source = root.Find("ApplyButton");
            if (source == null) return;
            var center = root.Find("Button_Defaults");
            if (center == null)
            {
                center = UnityEngine.Object.Instantiate(source.gameObject, root, false).transform;
                center.name = "Button_Defaults";
                ClearPersistentCalls(center.GetComponent<Button>());
            }
            SetPanelText(center, "Button_Defaults", "恢复默认");
            PositionFooterButton(center, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(300f, 70f));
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

                var scrollRect = legacy.GetComponentInChildren<ScrollRect>(true);
                if (scrollRect == null) throw new InvalidOperationException("Legacy LevelScroll prefab is missing its ScrollRect.");
                scrollRect.horizontal = true;
                scrollRect.vertical = false;
                scrollRect.inertia = false;
                scrollRect.movementType = ScrollRect.MovementType.Clamped;
                var snap = scrollRect.GetComponent<LuoLevelCardSnap>() ?? scrollRect.gameObject.AddComponent<LuoLevelCardSnap>();
                snap.ConfigureLayout(new Vector2(640f, 360f), 88f);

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

                var content = scrollRect.content;
                if (content == null) throw new InvalidOperationException("Legacy ScrollRect has no content RectTransform.");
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
                Assign(view, "legacySnap", root.GetComponentInChildren<LuoLevelCardSnap>(true));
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
                // Never reuse an unrelated legacy level's thumbnail. A solid owned
                // sprite keeps the old card proportions opaque when a level has no art.
                var placeholder = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderCardSprite);
                if (placeholder == null)
                    throw new InvalidOperationException("Missing Ridah-owned card placeholder sprite: " + PlaceholderCardSprite);
                image.sprite = placeholder;
                image.overrideSprite = null;
                // The copied level card can carry a gameplay outline material whose
                // shader ignores UI vertex tint. Use the normal uGUI material here.
                image.material = null;
                image.type = Image.Type.Simple;
                image.preserveAspect = false;
                image.color = Color.white;
                image.raycastTarget = true;
                var button = card.GetComponent<Button>();
                if (button != null) button.targetGraphic = image;
            }
            var title = card.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault();
            if (title != null)
            {
                title.gameObject.name = "CardTitle";
                title.text = "关卡名称";
                title.alignment = TextAlignmentOptions.Center;
                title.fontSize = 30f;
                title.textWrappingMode = TextWrappingModes.NoWrap;
                title.overflowMode = TextOverflowModes.Ellipsis;
                title.outlineColor = new Color32(0, 0, 0, 210);
                title.outlineWidth = 0.28f;
                title.margin = new Vector4(8f, 2f, 8f, 2f);
                var titleRect = title.rectTransform;
                // Keep the title inside the image area, between the center preview
                // hint and the bottom status row. The legacy anchor was below the card.
                titleRect.anchorMin = new Vector2(0.04f, 0.19f);
                titleRect.anchorMax = new Vector2(0.96f, 0.39f);
                titleRect.pivot = new Vector2(0.5f, 0.5f);
                titleRect.anchoredPosition = Vector2.zero;
                titleRect.sizeDelta = Vector2.zero;
            }
            var previewHint = AddLegacyText(card, "PreviewFallbackText", "预览图未配置", 22f,
                new Vector2(0.12f, 0.42f), new Vector2(0.88f, 0.62f), Vector2.zero, Vector2.zero,
                TextAlignmentOptions.Center, new Color(0.72f, 0.82f, 0.85f));
            previewHint.raycastTarget = false;
            AddLegacyText(card, "CardNumber", "05.01a", 18f, new Vector2(0.02f, 0.82f), new Vector2(0.98f, 0.96f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft, new Color(1f, 0.79f, 0.45f));
            AddLegacyText(card, "CardStatus", "可开始", 16f, new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.16f), Vector2.zero, Vector2.zero, TextAlignmentOptions.BottomRight, new Color(0.4f, 0.88f, 0.78f));
            var outline = card.GetComponent<UnityEngine.UI.Outline>() ?? card.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = Color.clear;
            outline.effectDistance = new Vector2(4f, -4f);
            outline.useGraphicAlpha = false;
        }

        private static void SetButtonPlate(Transform root)
        {
            if (root == null) return;
            var image = root.GetComponent<Image>();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderCardSprite);
            if (image == null || sprite == null) return;
            image.sprite = sprite;
            image.overrideSprite = null;
            image.material = null;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.color = new Color(1f, 1f, 1f, 0.72f);
            image.raycastTarget = true;
            var button = root.GetComponent<Button>();
            if (button == null) return;
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.91f, 0.98f, 1f, 1f);
            colors.pressedColor = new Color(0.78f, 0.9f, 0.94f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;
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
            if (rect != null) rect.sizeDelta = new Vector2(72f, 112f);
            if (root.GetComponentInChildren<TMP_Text>(true) == null && root.GetComponentInChildren<Text>(true) == null)
                AddLegacyText(root, "ArrowLabel", label, 64f, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        }

        private static void SetButtonTextSize(Transform root, float size, Color color)
        {
            if (root == null) return;
            foreach (var tmp in root.GetComponentsInChildren<TMP_Text>(true))
            {
                tmp.fontSize = size;
                tmp.alignment = TextAlignmentOptions.Center;
                // Adapt legacy labels that inherit oversized margins from their
                // original controls; compact buttons otherwise have no glyph area.
                tmp.margin = new Vector4(6f, 2f, 6f, 2f);
                tmp.enableAutoSizing = false;
                tmp.color = color;
                tmp.outlineColor = new Color32(0, 0, 0, 220);
                tmp.outlineWidth = 0.38f;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.overflowMode = TextOverflowModes.Ellipsis;
            }
            foreach (var text in root.GetComponentsInChildren<Text>(true))
            {
                text.fontSize = Mathf.RoundToInt(size);
                text.alignment = TextAnchor.MiddleCenter;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                text.verticalOverflow = VerticalWrapMode.Truncate;
            }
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

        private static void ConfigureFonts(Transform root, Transform excluded = null)
        {
            var tmpFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FrameworkFont);
            var legacyFont = AssetDatabase.LoadAssetAtPath<Font>(LegacyFont);
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                if (tmpFont != null && (excluded == null || !text.transform.IsChildOf(excluded))) text.font = tmpFont;
            if (legacyFont != null)
                foreach (var text in root.GetComponentsInChildren<Text>(true))
                    if (excluded == null || !text.transform.IsChildOf(excluded)) text.font = legacyFont;
        }

        private static void RemoveNonVisualBehaviours(Transform root, bool keepRebind)
        {
            var components = root.GetComponentsInChildren<MonoBehaviour>(true).Where(x => x != null).ToArray();
            foreach (var component in components)
            {
                string ns = component.GetType().Namespace ?? string.Empty;
                string typeName = component.GetType().Name;
                bool visual = ns.StartsWith("UnityEngine.UI", StringComparison.Ordinal) || ns.StartsWith("TMPro", StringComparison.Ordinal) ||
                              component is CanvasScaler || component is GraphicRaycaster || component is LuoLevelCardSnap;
                bool rebind = keepRebind && ns == "UnityEngine.InputSystem.Samples.RebindUI" && typeName == "RebindActionUI";
                bool dropdownScrollHelper = typeName == "DropDownAutoScrollOnChange";
                if (!visual && !rebind && !dropdownScrollHelper) UnityEngine.Object.DestroyImmediate(component);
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

        private static void ClearPersistentCalls(ScrollRect scrollRect)
        {
            ClearCalls(new SerializedObject(scrollRect), "m_OnValueChanged.m_PersistentCalls.m_Calls");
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
