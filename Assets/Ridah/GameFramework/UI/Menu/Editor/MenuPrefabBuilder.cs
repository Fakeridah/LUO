using System.IO;
using System.Linq;
using LUO.GameFramework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LUO.GameFramework.Editor
{
    public static class MenuPrefabBuilder
    {
        private const string Root = "Assets/Ridah/GameFramework/UI/Menu";
        private const string Prefabs = Root + "/Prefabs";
        private const string MenuResourcesFolder = "Assets/Ridah/GameFramework/Resources/Menu";
        private const string ShellPath = MenuResourcesFolder + "/LuoMenuShell.prefab";
        private const string CardPath = Prefabs + "/LevelCard.prefab";
        private const string HomePath = Prefabs + "/HomeView.prefab";
        private const string ChaptersPath = Prefabs + "/ChapterBrowserView.prefab";
        private const string SettingsPath = Prefabs + "/SettingsView.prefab";
        private const string SettingsRowPath = MenuResourcesFolder + "/SettingsRow.prefab";
        private const string LegacyScenePath = "Assets/Scenes/MainMenu/MainMenu.unity";
        private const string BackgroundScenePath = Root + "/Art/MenuBackground.unity";
        private const string LegacySourceFolder = Root + "/Art/LegacySource";

        [MenuItem("LUO/Menu/Create Editable Menu Prefabs")]
        public static string CreateIfMissing()
        {
            EnsureFolder("Assets/Ridah/GameFramework", "UI");
            EnsureFolder("Assets/Ridah/GameFramework/UI", "Menu");
            EnsureFolder(Root, "Scripts");
            EnsureFolder(Root, "Editor");
            EnsureFolder(Root, "Prefabs");
            EnsureFolder("Assets/Ridah/GameFramework/Resources", "Menu");

            if (AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath) != null)
                return "Menu prefab assets already exist. Existing editable assets were left unchanged.";

            BuildLevelCard();
            BuildPagePrefab(HomePath, "HomeView", CreateHomePage);
            BuildPagePrefab(ChaptersPath, "ChapterBrowserView", CreateChapterPage);
            BuildPagePrefab(SettingsPath, "SettingsView", CreateSettingsPage);
            BuildSettingsRow();
            BuildShell();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Created editable menu pages, chapter card and Resources/Menu/LuoMenuShell.prefab.";
        }

        public static string RebuildEditableMenuPrefabs()
        {
            if (EditorApplication.isPlaying)
                throw new System.InvalidOperationException("Exit Play Mode before rebuilding menu prefabs.");

            EnsureFolder("Assets/Ridah/GameFramework", "UI");
            EnsureFolder("Assets/Ridah/GameFramework/UI", "Menu");
            EnsureFolder(Root, "Scripts");
            EnsureFolder(Root, "Editor");
            EnsureFolder(Root, "Prefabs");
            EnsureFolder("Assets/Ridah/GameFramework/Resources", "Menu");
            BuildLevelCard();
            BuildPagePrefab(HomePath, "HomeView", CreateHomePage);
            BuildPagePrefab(ChaptersPath, "ChapterBrowserView", CreateChapterPage);
            BuildPagePrefab(SettingsPath, "SettingsView", CreateSettingsPage);
            BuildSettingsRow();
            BuildShell();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Regenerated editable menu pages, chapter card and settings row in place. Existing asset GUIDs were retained.";
        }

        [MenuItem("LUO/Menu/Import Legacy 3D Background")]
        public static string CreateBackgroundScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BackgroundScenePath) != null)
                return "Menu background scene already exists. Existing scene was left unchanged.";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LegacyScenePath) == null)
                throw new System.InvalidOperationException("Legacy MainMenu scene not found: " + LegacyScenePath);

            EnsureAssetDirectory(Root + "/Art");
            var sourceScene = EditorSceneManager.OpenPreviewScene(LegacyScenePath);
            var sourceRoots = sourceScene.GetRootGameObjects()
                .Where(x => x.name == "SceneObject" || x.name == "ViewCamera").ToArray();
            if (sourceRoots.Length != 2)
            {
                EditorSceneManager.ClosePreviewScene(sourceScene);
                throw new System.InvalidOperationException("Expected SceneObject and ViewCamera in the legacy menu scene.");
            }

            var sourceAssets = new System.Collections.Generic.HashSet<string>(
                EditorUtility.CollectDependencies(sourceRoots).Select(AssetDatabase.GetAssetPath)
                    .Where(IsAssetPath), System.StringComparer.Ordinal);
            var lightingData = Lightmapping.GetLightingDataAssetForScene(sourceScene);
            var lightingDataPath = AssetDatabase.GetAssetPath(lightingData);
            AddDirectDependencies(sourceAssets, lightingDataPath);
            var lightingSettings = Lightmapping.GetLightingSettingsForScene(sourceScene);
            var lightingSettingsPath = AssetDatabase.GetAssetPath(lightingSettings);
            AddDirectDependencies(sourceAssets, lightingSettingsPath);
            EditorSceneManager.ClosePreviewScene(sourceScene);

            var remap = CopyLegacyAssets(sourceAssets);
            if (!AssetDatabase.CopyAsset(LegacyScenePath, BackgroundScenePath))
                throw new System.InvalidOperationException("Could not copy the legacy menu scene to " + BackgroundScenePath);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var backgroundScene = EditorSceneManager.OpenScene(BackgroundScenePath, OpenSceneMode.Additive);
            foreach (var root in backgroundScene.GetRootGameObjects())
                if (root.name != "SceneObject" && root.name != "ViewCamera") Object.DestroyImmediate(root);

            var artRoot = backgroundScene.GetRootGameObjects().FirstOrDefault(x => x.name == "SceneObject");
            if (artRoot == null) throw new System.InvalidOperationException("Copied background lost its SceneObject root.");
            var prefabRoots = artRoot.GetComponentsInChildren<Transform>(true)
                .Select(x => PrefabUtility.GetOutermostPrefabInstanceRoot(x.gameObject))
                .Where(x => x != null).Distinct().ToArray();
            foreach (var prefabRoot in prefabRoots)
                if (PrefabUtility.IsPartOfPrefabInstance(prefabRoot))
                    PrefabUtility.UnpackPrefabInstance(prefabRoot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            RemapSceneObjects(backgroundScene, remap);
            RemapCopiedAssets(remap);
            var copiedLightingData = FindCopiedAsset(lightingData, remap) as LightingDataAsset;
            var copiedLightingSettings = FindCopiedAsset(lightingSettings, remap) as LightingSettings;
            if (copiedLightingData != null) Lightmapping.SetLightingDataAssetForScene(backgroundScene, copiedLightingData);
            if (copiedLightingSettings != null) Lightmapping.SetLightingSettingsForScene(backgroundScene, copiedLightingSettings);
            EditorSceneManager.SaveScene(backgroundScene, BackgroundScenePath);
            EditorSceneManager.CloseScene(backgroundScene, true);

            var buildScenes = EditorBuildSettings.scenes.ToList();
            if (!buildScenes.Any(x => x.path == BackgroundScenePath))
            {
                buildScenes.Add(new EditorBuildSettingsScene(BackgroundScenePath, true));
                EditorBuildSettings.scenes = buildScenes.ToArray();
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return $"Created {BackgroundScenePath}, copied {remap.Count} background dependencies under Assets/Ridah, retained legacy lighting data and added the scene to Build Settings.";
        }

        private static void BuildLevelCard()
        {
            var root = CreatePanel("LevelCard", new Color(0.045f, 0.09f, 0.13f, 0.96f));
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(430f, 330f);
            var button = root.AddComponent<Button>();
            button.targetGraphic = root.GetComponent<Image>();
            button.transition = Selectable.Transition.ColorTint;
            AddText(root.transform, "CardNumber", "05.01a", 16f, new Color(0.40f, 0.88f, 0.78f), TextAlignmentOptions.Left,
                new Vector2(0.07f, 0.80f), new Vector2(0.93f, 0.93f));
            AddText(root.transform, "CardTitle", "关卡名称", 30f, Color.white, TextAlignmentOptions.Left,
                new Vector2(0.07f, 0.60f), new Vector2(0.93f, 0.80f));
            AddText(root.transform, "CardStatus", "可开始", 16f, new Color(1f, 0.79f, 0.45f), TextAlignmentOptions.Left,
                new Vector2(0.07f, 0.12f), new Vector2(0.93f, 0.28f));
            var numberField = root.AddComponent<LayoutElement>();
            numberField.preferredWidth = 430f;
            numberField.preferredHeight = 330f;
            PrefabUtility.SaveAsPrefabAsset(root, CardPath);
            Object.DestroyImmediate(root);
        }

        private static GameObject CreateHomePage()
        {
            var root = CreatePanel("HomePage", new Color(0f, 0f, 0f, 0f));
            Stretch(root.GetComponent<RectTransform>());
            root.GetComponent<Image>().raycastTarget = false;

            var actionPanel = CreatePanel("ActionsPanel", new Color(0.025f, 0.055f, 0.075f, 0.83f));
            actionPanel.transform.SetParent(root.transform, false);
            SetAnchors(actionPanel.GetComponent<RectTransform>(), new Vector2(0.045f, 0.085f), new Vector2(0.315f, 0.915f));
            AddText(actionPanel.transform, "SectionKicker", "LUO  /  GAME MENU", 15f, new Color(0.40f, 0.88f, 0.78f), TextAlignmentOptions.Left,
                new Vector2(0.10f, 0.88f), new Vector2(0.90f, 0.96f));
            AddText(actionPanel.transform, "SectionTitle", "主菜单", 31f, Color.white, TextAlignmentOptions.Left,
                new Vector2(0.10f, 0.79f), new Vector2(0.90f, 0.89f));
            var actions = new GameObject("Actions", typeof(RectTransform)).GetComponent<RectTransform>();
            actions.SetParent(actionPanel.transform, false);
            SetAnchors(actions, new Vector2(0.08f, 0.17f), new Vector2(0.92f, 0.77f));
            var layout = actions.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;
            CreateButton(actions, "ContinueButton", "继续游戏", 54f, true);
            CreateButton(actions, "ChaptersButton", "章节选择", 50f);
            CreateButton(actions, "AtlasButton", "渲染图鉴", 50f);
            CreateButton(actions, "RecordsButton", "游戏记录", 50f);
            CreateButton(actions, "SettingsButton", "游戏设置", 50f);
            CreateButton(actions, "AboutButton", "关于 LUO", 50f);
            CreateButton(actions, "QuitButton", "退出游戏", 50f);
            AddText(actionPanel.transform, "ResumeSummary", "选择章节，开始探索。", 15f, new Color(0.70f, 0.80f, 0.83f), TextAlignmentOptions.Left,
                new Vector2(0.10f, 0.045f), new Vector2(0.90f, 0.145f));

            AddText(root.transform, "Brand", "LUO", 120f, new Color(0.94f, 0.97f, 0.98f), TextAlignmentOptions.Left,
                new Vector2(0.39f, 0.55f), new Vector2(0.91f, 0.83f));
            AddText(root.transform, "BrandLine", "SPACE  /  RENDERING  /  MOVEMENT", 19f, new Color(0.40f, 0.88f, 0.78f), TextAlignmentOptions.Left,
                new Vector2(0.405f, 0.47f), new Vector2(0.91f, 0.57f));
            AddText(root.transform, "BrandDescription", "A place to study light, geometry and movement.\n\n空间、渲染与运动的实验空间。", 22f, Color.white, TextAlignmentOptions.Left,
                new Vector2(0.405f, 0.28f), new Vector2(0.88f, 0.43f));
            AddText(root.transform, "HomeFooter", "LUO  ·  INTERACTIVE RENDERING STUDIES", 13f, new Color(0.73f, 0.81f, 0.84f), TextAlignmentOptions.Left,
                new Vector2(0.405f, 0.115f), new Vector2(0.91f, 0.16f));
            return root;
        }

        private static GameObject CreateChapterPage()
        {
            var root = CreatePanel("ChaptersPage", new Color(0f, 0f, 0f, 0f));
            Stretch(root.GetComponent<RectTransform>());
            root.GetComponent<Image>().raycastTarget = false;

            var header = new GameObject("Header", typeof(RectTransform)).GetComponent<RectTransform>();
            header.SetParent(root.transform, false);
            SetAnchors(header, new Vector2(0.035f, 0.91f), new Vector2(0.965f, 0.985f));
            CreateButton(header, "BackButton", "返回", 42f, false, new Vector2(0f, 0f), new Vector2(0.12f, 1f));
            AddText(header, "ChapterHeading", "选择章节", 28f, Color.white, TextAlignmentOptions.Left,
                new Vector2(0.15f, 0.04f), new Vector2(0.95f, 0.96f));

            var categoryPanel = CreatePanel("CategoryPanel", new Color(0.025f, 0.055f, 0.075f, 0.76f));
            categoryPanel.transform.SetParent(root.transform, false);
            SetAnchors(categoryPanel.GetComponent<RectTransform>(), new Vector2(0.035f, 0.07f), new Vector2(0.22f, 0.89f));
            AddText(categoryPanel.transform, "PanelTitle", "渲染分类", 17f, new Color(0.40f, 0.88f, 0.78f), TextAlignmentOptions.Left,
                new Vector2(0.08f, 0.91f), new Vector2(0.92f, 0.98f));
            CreateScroll(categoryPanel.transform, "Scroll", new Vector2(0.04f, 0.035f), new Vector2(0.96f, 0.89f), false, out var categoryContent);
            var categoryTemplate = CreateButton(categoryContent, "CategoryTemplate", "05\n坐标空间", 66f, false);
            categoryTemplate.gameObject.SetActive(false);

            AddText(root.transform, "ChapterHeading", "05.01  起点与恢复", 21f, Color.white, TextAlignmentOptions.Left,
                new Vector2(0.245f, 0.81f), new Vector2(0.69f, 0.88f));
            var chapterTabs = new GameObject("ChapterTabs", typeof(RectTransform)).GetComponent<RectTransform>();
            chapterTabs.SetParent(root.transform, false);
            SetAnchors(chapterTabs, new Vector2(0.245f, 0.71f), new Vector2(0.69f, 0.80f));
            var chapterContent = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            chapterContent.SetParent(chapterTabs, false);
            Stretch(chapterContent);
            var chapterLayout = chapterContent.gameObject.AddComponent<HorizontalLayoutGroup>();
            chapterLayout.spacing = 8f;
            chapterLayout.childControlWidth = false;
            chapterLayout.childControlHeight = true;
            chapterLayout.childForceExpandWidth = false;
            chapterLayout.childForceExpandHeight = true;
            var chapterTemplate = CreateButton(chapterContent, "ChapterTemplate", "05.01  起点与恢复", 50f, false);
            chapterTemplate.gameObject.AddComponent<LayoutElement>().preferredWidth = 280f;
            chapterTemplate.gameObject.SetActive(false);

            var cardCarousel = new GameObject("CardCarousel", typeof(RectTransform)).GetComponent<RectTransform>();
            cardCarousel.SetParent(root.transform, false);
            SetAnchors(cardCarousel, new Vector2(0.245f, 0.105f), new Vector2(0.69f, 0.69f));
            var cardScrollRoot = new GameObject("CardScroll", typeof(RectTransform), typeof(ScrollRect)).GetComponent<RectTransform>();
            cardScrollRoot.SetParent(cardCarousel, false);
            SetAnchors(cardScrollRoot, new Vector2(0f, 0.12f), new Vector2(1f, 1f));
            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D)).GetComponent<RectTransform>();
            viewport.SetParent(cardScrollRoot, false);
            Stretch(viewport);
            viewport.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.015f);
            var cardContent = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            cardContent.SetParent(viewport, false);
            cardContent.anchorMin = new Vector2(0f, 0f);
            cardContent.anchorMax = new Vector2(0f, 1f);
            cardContent.pivot = new Vector2(0f, 0.5f);
            cardContent.offsetMin = Vector2.zero;
            cardContent.offsetMax = Vector2.zero;
            var cardLayout = cardContent.gameObject.AddComponent<HorizontalLayoutGroup>();
            cardLayout.spacing = 24f;
            cardLayout.padding = new RectOffset(100, 100, 4, 4);
            cardLayout.childControlWidth = false;
            cardLayout.childControlHeight = false;
            cardLayout.childForceExpandWidth = false;
            cardLayout.childForceExpandHeight = false;
            cardContent.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var cardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CardPath);
            var cardTemplateInstance = PrefabUtility.InstantiatePrefab(cardPrefab, cardContent) as GameObject;
            cardTemplateInstance.name = "LevelCardTemplate";
            cardTemplateInstance.GetComponent<Button>().navigation = new Navigation { mode = Navigation.Mode.Automatic };
            cardTemplateInstance.SetActive(false);
            var scroll = cardScrollRoot.GetComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = cardContent;
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.inertia = true;
            scroll.decelerationRate = 0.12f;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            CreateButton(cardCarousel, "PreviousButton", "‹", 42f, false, new Vector2(0.04f, 0f), new Vector2(0.19f, 0.12f));
            AddText(cardCarousel, "CardCounter", "00 / 00", 16f, Color.white, TextAlignmentOptions.Center,
                new Vector2(0.35f, 0.015f), new Vector2(0.65f, 0.11f));
            CreateButton(cardCarousel, "NextButton", "›", 42f, false, new Vector2(0.81f, 0f), new Vector2(0.96f, 0.12f));
            AddText(root.transform, "EmptyMessage", "该章节暂无关卡。", 18f, new Color(0.72f, 0.82f, 0.85f), TextAlignmentOptions.Center,
                new Vector2(0.27f, 0.39f), new Vector2(0.67f, 0.54f));

            var detail = CreatePanel("LevelDetail", new Color(0.025f, 0.055f, 0.075f, 0.83f));
            detail.transform.SetParent(root.transform, false);
            SetAnchors(detail.GetComponent<RectTransform>(), new Vector2(0.715f, 0.07f), new Vector2(0.965f, 0.89f));
            AddText(detail.transform, "ChapterName", "05.01  起点与恢复", 14f, new Color(0.40f, 0.88f, 0.78f), TextAlignmentOptions.Left,
                new Vector2(0.08f, 0.91f), new Vector2(0.92f, 0.98f));
            AddText(detail.transform, "LevelNumber", "05.01a", 16f, new Color(1f, 0.79f, 0.45f), TextAlignmentOptions.Left,
                new Vector2(0.08f, 0.82f), new Vector2(0.92f, 0.90f));
            AddText(detail.transform, "LevelTitle", "关卡名称", 30f, Color.white, TextAlignmentOptions.Left,
                new Vector2(0.08f, 0.71f), new Vector2(0.92f, 0.83f));
            AddText(detail.transform, "LevelStatus", "可开始", 16f, new Color(0.40f, 0.88f, 0.78f), TextAlignmentOptions.Left,
                new Vector2(0.08f, 0.64f), new Vector2(0.92f, 0.70f));
            AddText(detail.transform, "LevelDescription", "关卡简介", 17f, new Color(0.91f, 0.95f, 0.96f), TextAlignmentOptions.TopLeft,
                new Vector2(0.08f, 0.40f), new Vector2(0.92f, 0.62f));
            AddText(detail.transform, "LevelProgress", "最佳成绩  暂无成绩", 15f, new Color(0.72f, 0.82f, 0.85f), TextAlignmentOptions.Left,
                new Vector2(0.08f, 0.31f), new Vector2(0.92f, 0.39f));
            AddText(detail.transform, "LevelRequirements", "无前置条件", 14f, new Color(0.72f, 0.82f, 0.85f), TextAlignmentOptions.TopLeft,
                new Vector2(0.08f, 0.22f), new Vector2(0.92f, 0.30f));
            CreateButton(detail.transform, "FavoriteButton", "收藏关卡", 42f, false, new Vector2(0.08f, 0.125f), new Vector2(0.48f, 0.205f));
            CreateButton(detail.transform, "EntrySettingsButton", "进入设置", 42f, false, new Vector2(0.52f, 0.125f), new Vector2(0.92f, 0.205f));
            CreateButton(detail.transform, "StartButton", "开始游戏", 50f, true, new Vector2(0.08f, 0.045f), new Vector2(0.92f, 0.12f));
            return root;
        }

        private static GameObject CreateSettingsPage()
        {
            var root = CreatePanel("SettingsPage", new Color(0.01f, 0.025f, 0.035f, 0.35f));
            Stretch(root.GetComponent<RectTransform>());
            root.GetComponent<Image>().raycastTarget = false;
            var header = new GameObject("Header", typeof(RectTransform)).GetComponent<RectTransform>();
            header.SetParent(root.transform, false);
            SetAnchors(header, new Vector2(0.035f, 0.935f), new Vector2(0.965f, 0.99f));
            CreateButton(header, "BackButton", "返回", 42f, false, new Vector2(0f, 0f), new Vector2(0.12f, 1f));
            AddText(header, "SettingsHeading", "游戏设置", 25f, Color.white, TextAlignmentOptions.Left,
                new Vector2(0.15f, 0.05f), new Vector2(0.75f, 0.95f));
            var runtimeContent = new GameObject("RuntimeSettingsContent", typeof(RectTransform)).GetComponent<RectTransform>();
            runtimeContent.SetParent(root.transform, false);
            SetAnchors(runtimeContent, new Vector2(0.035f, 0.04f), new Vector2(0.965f, 0.92f));
            return root;
        }

        private static void BuildSettingsRow()
        {
            var root = CreatePanel("SettingsRow", new Color(0.075f, 0.12f, 0.15f, 0.92f));
            var element = root.AddComponent<LayoutElement>();
            element.minHeight = 56f;
            element.preferredHeight = 56f;
            AddText(root.transform, "Label", "设置项", 18f, Color.white, TextAlignmentOptions.Left,
                new Vector2(0.03f, 0.06f), new Vector2(0.58f, 0.94f));
            var reason = AddText(root.transform, "Reason", "说明", 15f, new Color(0.70f, 0.80f, 0.83f), TextAlignmentOptions.Left,
                new Vector2(0.48f, 0.06f), new Vector2(0.97f, 0.94f));
            reason.gameObject.SetActive(false);
            AddText(root.transform, "Value", "0.50", 16f, new Color(0.40f, 0.88f, 0.78f), TextAlignmentOptions.Right,
                new Vector2(0.79f, 0.56f), new Vector2(0.97f, 0.94f)).gameObject.SetActive(false);
            var valueButton = CreateButton(root.transform, "ValueButton", "选择", 42f, true, new Vector2(0.62f, 0.08f), new Vector2(0.97f, 0.92f));
            valueButton.gameObject.SetActive(false);

            var toggleRoot = CreatePanel("ToggleControl", new Color(0.02f, 0.05f, 0.07f, 0.94f));
            toggleRoot.transform.SetParent(root.transform, false);
            SetAnchors(toggleRoot.GetComponent<RectTransform>(), new Vector2(0.86f, 0.18f), new Vector2(0.96f, 0.82f));
            var check = CreatePanel("Checkmark", new Color(0.40f, 0.88f, 0.78f, 1f));
            check.transform.SetParent(toggleRoot.transform, false);
            Stretch(check.GetComponent<RectTransform>());
            var toggle = toggleRoot.AddComponent<Toggle>();
            toggle.targetGraphic = toggleRoot.GetComponent<Image>();
            toggle.graphic = check.GetComponent<Image>();
            toggleRoot.SetActive(false);

            var sliderRoot = new GameObject("SliderControl", typeof(RectTransform), typeof(Slider));
            sliderRoot.transform.SetParent(root.transform, false);
            SetAnchors(sliderRoot.GetComponent<RectTransform>(), new Vector2(0.53f, 0.15f), new Vector2(0.97f, 0.46f));
            var track = CreatePanel("Track", new Color(0.02f, 0.05f, 0.07f, 0.96f));
            track.transform.SetParent(sliderRoot.transform, false);
            Stretch(track.GetComponent<RectTransform>());
            var fillArea = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(track.transform, false);
            Stretch(fillArea);
            var fill = CreatePanel("Fill", new Color(0.40f, 0.88f, 0.78f, 1f));
            fill.transform.SetParent(fillArea, false);
            Stretch(fill.GetComponent<RectTransform>());
            var handleArea = new GameObject("HandleArea", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(track.transform, false);
            Stretch(handleArea);
            var handle = CreatePanel("Handle", Color.white);
            handle.transform.SetParent(handleArea, false);
            SetAnchors(handle.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 1f));
            handle.GetComponent<RectTransform>().sizeDelta = new Vector2(16f, 0f);
            var slider = sliderRoot.GetComponent<Slider>();
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            sliderRoot.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, SettingsRowPath);
            Object.DestroyImmediate(root);
        }

        private static void BuildPagePrefab(string path, string name, System.Func<GameObject> create)
        {
            var root = create();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void BuildShell()
        {
            var root = new GameObject("LuoMenuShell", typeof(RectTransform), typeof(CanvasGroup), typeof(LuoMenuPrefabView));
            Stretch(root.GetComponent<RectTransform>());
            InstantiateNested(HomePath, root.transform, "HomePage");
            InstantiateNested(ChaptersPath, root.transform, "ChaptersPage");
            InstantiateNested(SettingsPath, root.transform, "SettingsPage");
            var view = root.GetComponent<LuoMenuPrefabView>();
            Assign(view, "homePage", root.transform.Find("HomePage")?.gameObject);
            Assign(view, "chaptersPage", root.transform.Find("ChaptersPage")?.gameObject);
            Assign(view, "settingsPage", root.transform.Find("SettingsPage")?.gameObject);
            Assign(view, "continueButton", Find(root, "HomePage/ActionsPanel/Actions/ContinueButton", typeof(Button)));
            Assign(view, "chaptersButton", Find(root, "HomePage/ActionsPanel/Actions/ChaptersButton", typeof(Button)));
            Assign(view, "atlasButton", Find(root, "HomePage/ActionsPanel/Actions/AtlasButton", typeof(Button)));
            Assign(view, "recordsButton", Find(root, "HomePage/ActionsPanel/Actions/RecordsButton", typeof(Button)));
            Assign(view, "settingsButton", Find(root, "HomePage/ActionsPanel/Actions/SettingsButton", typeof(Button)));
            Assign(view, "aboutButton", Find(root, "HomePage/ActionsPanel/Actions/AboutButton", typeof(Button)));
            Assign(view, "quitButton", Find(root, "HomePage/ActionsPanel/Actions/QuitButton", typeof(Button)));
            Assign(view, "homeResumeSummary", Find(root, "HomePage/ActionsPanel/ResumeSummary", typeof(TMP_Text)));
            Assign(view, "chapterBackButton", Find(root, "ChaptersPage/Header/BackButton", typeof(Button)));
            Assign(view, "categoryContent", Find(root, "ChaptersPage/CategoryPanel/Scroll/Viewport/Content", typeof(RectTransform)));
            Assign(view, "categoryTemplate", Find(root, "ChaptersPage/CategoryPanel/Scroll/Viewport/Content/CategoryTemplate", typeof(Button)));
            Assign(view, "chapterContent", Find(root, "ChaptersPage/ChapterTabs/Content", typeof(RectTransform)));
            Assign(view, "chapterTemplate", Find(root, "ChaptersPage/ChapterTabs/Content/ChapterTemplate", typeof(Button)));
            Assign(view, "cardScrollRect", Find(root, "ChaptersPage/CardCarousel/CardScroll", typeof(ScrollRect)));
            Assign(view, "cardContent", Find(root, "ChaptersPage/CardCarousel/CardScroll/Viewport/Content", typeof(RectTransform)));
            Assign(view, "cardTemplate", Find(root, "ChaptersPage/CardCarousel/CardScroll/Viewport/Content/LevelCardTemplate", typeof(Button)));
            Assign(view, "previousCardButton", Find(root, "ChaptersPage/CardCarousel/PreviousButton", typeof(Button)));
            Assign(view, "nextCardButton", Find(root, "ChaptersPage/CardCarousel/NextButton", typeof(Button)));
            Assign(view, "cardCounter", Find(root, "ChaptersPage/CardCarousel/CardCounter", typeof(TMP_Text)));
            Assign(view, "detailChapter", Find(root, "ChaptersPage/LevelDetail/ChapterName", typeof(TMP_Text)));
            Assign(view, "detailNumber", Find(root, "ChaptersPage/LevelDetail/LevelNumber", typeof(TMP_Text)));
            Assign(view, "detailTitle", Find(root, "ChaptersPage/LevelDetail/LevelTitle", typeof(TMP_Text)));
            Assign(view, "detailStatus", Find(root, "ChaptersPage/LevelDetail/LevelStatus", typeof(TMP_Text)));
            Assign(view, "detailDescription", Find(root, "ChaptersPage/LevelDetail/LevelDescription", typeof(TMP_Text)));
            Assign(view, "detailProgress", Find(root, "ChaptersPage/LevelDetail/LevelProgress", typeof(TMP_Text)));
            Assign(view, "detailRequirements", Find(root, "ChaptersPage/LevelDetail/LevelRequirements", typeof(TMP_Text)));
            Assign(view, "favoriteButton", Find(root, "ChaptersPage/LevelDetail/FavoriteButton", typeof(Button)));
            Assign(view, "levelSettingsButton", Find(root, "ChaptersPage/LevelDetail/EntrySettingsButton", typeof(Button)));
            Assign(view, "startLevelButton", Find(root, "ChaptersPage/LevelDetail/StartButton", typeof(Button)));
            Assign(view, "chapterEmptyText", Find(root, "ChaptersPage/EmptyMessage", typeof(TMP_Text)));
            Assign(view, "settingsBackButton", Find(root, "SettingsPage/Header/BackButton", typeof(Button)));
            Assign(view, "settingsRuntimeContent", Find(root, "SettingsPage/RuntimeSettingsContent", typeof(RectTransform)));
            var home = root.transform.Find("HomePage");
            var chapters = root.transform.Find("ChaptersPage");
            var settings = root.transform.Find("SettingsPage");
            if (home != null) home.gameObject.SetActive(false);
            if (chapters != null) chapters.gameObject.SetActive(false);
            if (settings != null) settings.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, ShellPath);
            Object.DestroyImmediate(root);
        }

        private static void InstantiateNested(string path, Transform parent, string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var instance = PrefabUtility.InstantiatePrefab(asset, parent) as GameObject;
            instance.name = name;
        }

        private static void Assign(Object target, string propertyName, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);
            if (property == null) throw new System.InvalidOperationException("Serialized field not found: " + propertyName);
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Object Find(GameObject root, string path, System.Type type)
        {
            var transform = root.transform.Find(path);
            return transform != null ? transform.GetComponent(type) : null;
        }

        private static void CreateScroll(Transform parent, string name, Vector2 min, Vector2 max, bool horizontal, out RectTransform content)
        {
            var scrollRoot = new GameObject(name, typeof(RectTransform), typeof(ScrollRect)).GetComponent<RectTransform>();
            scrollRoot.SetParent(parent, false);
            SetAnchors(scrollRoot, min, max);
            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D)).GetComponent<RectTransform>();
            viewport.SetParent(scrollRoot, false);
            Stretch(viewport);
            viewport.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.012f);
            content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollRoot.GetComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = horizontal;
            scroll.vertical = !horizontal;
            scroll.movementType = ScrollRect.MovementType.Clamped;
        }

        private static GameObject CreatePanel(string name, Color color)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            root.GetComponent<Image>().color = color;
            return root;
        }

        private static Button CreateButton(Transform parent, string name, string label, float minHeight, bool highlighted = false,
            Vector2? min = null, Vector2? max = null)
        {
            var root = CreatePanel(name, highlighted ? new Color(0.15f, 0.48f, 0.45f, 0.92f) : new Color(0.045f, 0.09f, 0.12f, 0.91f));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            if (min.HasValue) SetAnchors(rect, min.Value, max.Value);
            var button = root.AddComponent<Button>();
            button.targetGraphic = root.GetComponent<Image>();
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = highlighted ? new Color(0.17f, 0.50f, 0.47f, 0.95f) : new Color(0.045f, 0.09f, 0.12f, 0.92f);
            colors.highlightedColor = new Color(0.28f, 0.77f, 0.69f, 0.98f);
            colors.pressedColor = new Color(0.10f, 0.36f, 0.34f, 1f);
            colors.disabledColor = new Color(0.10f, 0.15f, 0.18f, 0.68f);
            button.colors = colors;
            var text = AddText(root.transform, "Label", label, 17f, Color.white, TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.96f));
            text.enableAutoSizing = true;
            text.fontSizeMin = 12f;
            text.fontSizeMax = 20f;
            var element = root.GetComponent<LayoutElement>() ?? root.AddComponent<LayoutElement>();
            element.minHeight = minHeight;
            element.preferredHeight = minHeight;
            return button;
        }

        private static TMP_Text AddText(Transform parent, string name, string content, float size, Color color,
            TextAlignmentOptions alignment, Vector2 min, Vector2 max)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            gameObject.transform.SetParent(parent, false);
            var rect = gameObject.GetComponent<RectTransform>();
            SetAnchors(rect, min, max);
            var text = gameObject.GetComponent<TextMeshProUGUI>();
            text.font = Resources.Load<TMP_FontAsset>("LuoFrameworkFont") ?? TMP_Settings.defaultFontAsset;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.text = content;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }

        private static void Stretch(RectTransform rect) => SetAnchors(rect, Vector2.zero, Vector2.one);

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
        }

        private static bool IsAssetPath(string path) => !string.IsNullOrWhiteSpace(path) && path.StartsWith("Assets/", System.StringComparison.Ordinal);

        private static void AddDirectDependencies(System.Collections.Generic.HashSet<string> paths, string assetPath)
        {
            if (!IsAssetPath(assetPath)) return;
            paths.Add(assetPath);
            foreach (var dependency in AssetDatabase.GetDependencies(assetPath, false))
                if (IsAssetPath(dependency)) paths.Add(dependency);
        }

        private static System.Collections.Generic.Dictionary<string, string> CopyLegacyAssets(System.Collections.Generic.IEnumerable<string> sourcePaths)
        {
            var remap = new System.Collections.Generic.Dictionary<string, string>(System.StringComparer.Ordinal);
            foreach (var source in sourcePaths.OrderBy(x => x, System.StringComparer.Ordinal))
            {
                if (!IsAssetPath(source) || source.StartsWith("Assets/Ridah/", System.StringComparison.Ordinal)) continue;
                if (source == "Assets/Models/MainMenu/Models/MainMenuScene.prefab") continue;
                var extension = System.IO.Path.GetExtension(source);
                if (extension.Equals(".cs", System.StringComparison.OrdinalIgnoreCase) ||
                    extension.Equals(".unity", System.StringComparison.OrdinalIgnoreCase)) continue;
                var relative = source.Substring("Assets/".Length).Replace('\\', '/');
                var target = LegacySourceFolder + "/" + relative;
                EnsureAssetDirectory(System.IO.Path.GetDirectoryName(target).Replace('\\', '/'));
                if (AssetDatabase.LoadMainAssetAtPath(target) == null && !AssetDatabase.CopyAsset(source, target))
                    throw new System.InvalidOperationException("Could not copy legacy menu dependency " + source + " to " + target);
                remap[source] = target;
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            return remap;
        }

        private static void EnsureAssetDirectory(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || path == "Assets") return;
            string current = "Assets";
            foreach (string part in path.Replace('\\', '/').Split('/').Skip(1))
            {
                if (string.IsNullOrWhiteSpace(part)) continue;
                string next = current + "/" + part;
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, part);
                current = next;
            }
        }

        private static void RemapSceneObjects(Scene scene, System.Collections.Generic.Dictionary<string, string> remap)
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var component in root.GetComponentsInChildren<Component>(true))
                    if (component != null) RemapSerializedReferences(component, remap);
        }

        private static void RemapCopiedAssets(System.Collections.Generic.Dictionary<string, string> remap)
        {
            foreach (string copiedPath in remap.Values.Distinct())
            {
                if (System.IO.Path.GetExtension(copiedPath).Equals(".unity", System.StringComparison.OrdinalIgnoreCase)) continue;
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(copiedPath))
                    if (asset != null) RemapSerializedReferences(asset, remap);
            }
        }

        private static void RemapSerializedReferences(Object target, System.Collections.Generic.Dictionary<string, string> remap)
        {
            if (target == null) return;
            var serialized = new SerializedObject(target);
            var property = serialized.GetIterator();
            bool changed = false;
            while (property.NextVisible(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue == null) continue;
                var replacement = FindCopiedAsset(property.objectReferenceValue, remap);
                if (replacement == null || replacement == property.objectReferenceValue) continue;
                property.objectReferenceValue = replacement;
                changed = true;
            }
            if (changed)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(target);
            }
        }

        private static Object FindCopiedAsset(Object source, System.Collections.Generic.Dictionary<string, string> remap)
        {
            if (source == null) return null;
            string sourcePath = AssetDatabase.GetAssetPath(source);
            if (string.IsNullOrWhiteSpace(sourcePath) || !remap.TryGetValue(sourcePath, out var targetPath)) return null;
            var candidates = AssetDatabase.LoadAllAssetsAtPath(targetPath);
            var match = candidates.FirstOrDefault(x => x != null && x.GetType() == source.GetType() && x.name == source.name);
            return match ?? AssetDatabase.LoadMainAssetAtPath(targetPath);
        }
    }
}
