using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LUO.GameFramework;
using RidahFPS.Controllers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LUO.EditorTools
{
    /// <summary>Creates the first data-driven framework catalog and safe lifecycle scenes.</summary>
    public static class BuildLuoFrameworkAssets
    {
        private const string Root = "Assets/Ridah/GameFramework";
        private const string SceneFolder = Root + "/Scenes";
        private const string MaterialFolder = Root + "/Materials";
        private const string CatalogPath = Root + "/Resources/LuoGameCatalog.asset";
        private const string PlayerPath = "Assets/Ridah/RidahPlayer/Prefabs/Player.prefab";
        private const string InputActionsPath = "Assets/Ridah/RidahPlayer/RidahPlayerInput.inputactions";
        private const string RuntimeInputActionsPath = Root + "/Resources/LuoPlayerActions.inputactions";
        private const string BootstrapPath = SceneFolder + "/Bootstrap.unity";
        private const string MainMenuPath = SceneFolder + "/MainMenu.unity";
        private const string TestAPath = SceneFolder + "/Test_A.unity";
        private const string TestBPath = SceneFolder + "/Test_B.unity";
        private const string TestCPath = SceneFolder + "/Test_C.unity";

        public static string Build()
        {
            var savedSetup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                EnsureFolder("Assets/Ridah");
                EnsureFolder(Root);
                EnsureFolder(Root + "/Resources");
                EnsureFolder(SceneFolder);
                EnsureFolder(MaterialFolder);

                if (!File.Exists(RuntimeInputActionsPath) && !AssetDatabase.CopyAsset(InputActionsPath, RuntimeInputActionsPath))
                    throw new InvalidOperationException("Could not create the shared UI rebinding copy of " + InputActionsPath);

                var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);
                if (playerPrefab == null) throw new InvalidOperationException("Existing Player prefab was not found at " + PlayerPath);

                var floor = GetOrCreateMaterial("FrameworkFloor.mat", new Color(0.21f, 0.28f, 0.33f));
                var trim = GetOrCreateMaterial("FrameworkTrim.mat", new Color(0.16f, 0.66f, 0.61f));
                var checkpoint = GetOrCreateMaterial("FrameworkCheckpoint.mat", new Color(1f, 0.69f, 0.25f));

                CreateBootstrapScene();
                CreateMainMenuScene();
                CreateTestScene(TestAPath, "Test_A", "test.coordinate.start", playerPrefab, floor, trim, checkpoint, true);
                CreateTestScene(TestBPath, "Test_B", "test.coordinate.checkpoint", playerPrefab, floor, trim, checkpoint, false);
                CreateTestScene(TestCPath, "Test_C", "test.progress.finish", playerPrefab, floor, trim, checkpoint, false);
                AssetDatabase.Refresh();

                var catalog = AssetDatabase.LoadAssetAtPath<LuoGameCatalog>(CatalogPath);
                if (catalog == null)
                {
                    catalog = ScriptableObject.CreateInstance<LuoGameCatalog>();
                    AssetDatabase.CreateAsset(catalog, CatalogPath);
                }
                PopulateCatalog(catalog, playerPrefab);
                EditorUtility.SetDirty(catalog);

                var scenePaths = new[] { BootstrapPath, MainMenuPath, TestAPath, TestBPath, TestCPath };
                var existing = EditorBuildSettings.scenes ?? Array.Empty<EditorBuildSettingsScene>();
                var preserved = existing.Where(s => s != null && !scenePaths.Contains(s.path, StringComparer.OrdinalIgnoreCase)).ToList();
                var desired = scenePaths.Select(path => new EditorBuildSettingsScene(path, true)).Concat(preserved).ToArray();
                EditorBuildSettings.scenes = desired;

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                var errors = catalog.ValidateCatalog();
                if (errors.Count > 0) throw new InvalidOperationException("Catalog validation failed: " + string.Join(" | ", errors));
                return "LUO framework assets created. Catalog: 2 categories, 3 playable test levels, 1 unpublished placeholder. " +
                       "Scenes added before preserved build scenes: " + string.Join(", ", scenePaths) +
                       ". Catalog validation: 0 errors.";
            }
            finally
            {
                EditorSceneManager.RestoreSceneManagerSetup(savedSetup);
            }
        }

        public static string Audit()
        {
            var savedSetup = EditorSceneManager.GetSceneManagerSetup();
            var errors = new List<string>();
            var scenePaths = new[] { BootstrapPath, MainMenuPath, TestAPath, TestBPath, TestCPath };
            try
            {
                AssetDatabase.Refresh();
                var catalog = AssetDatabase.LoadAssetAtPath<LuoGameCatalog>(CatalogPath);
                if (catalog == null)
                    errors.Add("Catalog asset is missing: " + CatalogPath);
                else
                {
                    errors.AddRange(catalog.ValidateCatalog());
                    if (catalog.categories == null || catalog.categories.Length < 2)
                        errors.Add("Expected at least two catalog categories.");
                    if (catalog.GetLevels().Count(level => level.status == LuoContentStatus.Published) < 3)
                        errors.Add("Expected at least three published test levels.");
                    if (!catalog.GetLevels().Any(level => level.status == LuoContentStatus.Unpublished))
                        errors.Add("Expected one unpublished placeholder entry.");
                    if (!catalog.categories.SelectMany(category => category.chapters ?? Array.Empty<LuoChapterDefinition>())
                            .Any(chapter => (chapter.levels ?? Array.Empty<LuoLevelDefinition>()).Length >= 2))
                        errors.Add("Expected a chapter with at least two levels.");
                }

                var buildScenes = EditorBuildSettings.scenes ?? Array.Empty<EditorBuildSettingsScene>();
                foreach (string path in scenePaths)
                    if (!buildScenes.Any(scene => scene != null && scene.enabled && scene.path == path))
                        errors.Add("Scene is missing or disabled in build settings: " + path);
                if (!buildScenes.Any(scene => scene != null && scene.enabled && scene.path == "Assets/Ridah/RidahRendering/PostProcessing/Test/Test1.unity"))
                    errors.Add("Existing Test1 scene is no longer enabled in build settings.");

                foreach (string path in scenePaths)
                {
                    var alreadyLoaded = SceneManager.GetSceneByPath(path);
                    if (!alreadyLoaded.IsValid() || !alreadyLoaded.isLoaded)
                        EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                }

                AuditBootstrap(SceneManager.GetSceneByPath(BootstrapPath), errors);
                AuditMenu(SceneManager.GetSceneByPath(MainMenuPath), errors);
                AuditLevelScene(TestAPath, "test.coordinate.start", true, errors);
                AuditLevelScene(TestBPath, "test.coordinate.checkpoint", false, errors);
                AuditLevelScene(TestCPath, "test.progress.finish", false, errors);
            }
            catch (Exception exception)
            {
                errors.Add("Editor structure audit threw: " + exception);
            }
            finally
            {
                EditorSceneManager.RestoreSceneManagerSetup(savedSetup);
            }

            if (errors.Count > 0)
                throw new InvalidOperationException("LUO framework editor audit failed (" + errors.Count + "): " + string.Join(" | ", errors));

            const string result = "LUO framework editor audit passed: catalog shape, stable entries, build scenes, preserved Test1, Bootstrap, menu, three player/runtime/spawn/finish scenes, and serialized SimpleKz mode verified. No Play Mode was entered.";
            Debug.Log(result);
            return result;
        }

        private static void AuditBootstrap(Scene scene, List<string> errors)
        {
            if (!scene.IsValid() || !scene.isLoaded) { errors.Add("Bootstrap scene could not be opened."); return; }
            var services = ComponentsInScene<LuoGameServices>(scene);
            if (services.Length != 1) errors.Add("Bootstrap should contain exactly one LUO Game Services component.");
            else if (!new SerializedObject(services[0]).FindProperty("bootstrapOnStart").boolValue)
                errors.Add("Bootstrap service is not configured to start the menu flow.");
            if (ComponentsInScene<LuoBootstrapAnchor>(scene).Length != 1)
                errors.Add("Bootstrap should contain exactly one persistent scene anchor.");
        }

        private static void AuditMenu(Scene scene, List<string> errors)
        {
            if (!scene.IsValid() || !scene.isLoaded) { errors.Add("MainMenu scene could not be opened."); return; }
            if (ComponentsInScene<LuoMainMenuRuntime>(scene).Length != 1)
                errors.Add("MainMenu should contain exactly one menu runtime component.");
        }

        private static void AuditLevelScene(string path, string levelId, bool hasCheckpoint, List<string> errors)
        {
            var scene = SceneManager.GetSceneByPath(path);
            if (!scene.IsValid() || !scene.isLoaded) { errors.Add("Level scene could not be opened: " + path); return; }
            var runtimes = ComponentsInScene<LuoLevelRuntime>(scene);
            if (runtimes.Length != 1) errors.Add(path + " should contain exactly one level runtime.");
            else if (runtimes[0].LevelId != levelId) errors.Add(path + " has an unexpected stable level ID.");

            int playerRoots = scene.GetRootGameObjects().Count(root => root.name == "Player");
            if (playerRoots != 1) errors.Add(path + " should contain exactly one existing Player prefab instance.");
            if (ComponentsInScene<LZM>(scene).Length != 1) errors.Add(path + " should contain exactly one LZM movement component.");
            if (ComponentsInScene<PlayerInput>(scene).Length != 1) errors.Add(path + " should contain exactly one PlayerInput component.");

            var movementRuntimes = ComponentsInScene<GokzRuntime>(scene);
            if (movementRuntimes.Length != 1) errors.Add(path + " should contain exactly one GokzRuntime component.");
            else
            {
                var mode = new SerializedObject(movementRuntimes[0]).FindProperty("mode");
                if (mode == null || mode.enumValueIndex != (int)GokzMode.SimpleKz)
                    errors.Add(path + " no longer keeps the existing serialized SimpleKz mode.");
            }
            if (ComponentsInScene<LuoSpawnPoint>(scene).Length != 1) errors.Add(path + " should contain exactly one spawn point.");
            if (ComponentsInScene<LuoFinishTrigger>(scene).Length != 1) errors.Add(path + " should contain exactly one finish trigger.");
            if (ComponentsInScene<LuoCheckpointAnchor>(scene).Length != (hasCheckpoint ? 1 : 0))
                errors.Add(path + " has an unexpected checkpoint anchor count.");
        }

        private static T[] ComponentsInScene<T>(Scene scene) where T : Component
        {
            return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
        }

        private static void PopulateCatalog(LuoGameCatalog catalog, GameObject playerPrefab)
        {
            catalog.schemaVersion = LuoGameCatalog.CurrentSchemaVersion;
            catalog.bootstrapScenePath = BootstrapPath;
            catalog.mainMenuScenePath = MainMenuPath;
            catalog.categories = new[]
            {
                new LuoCategoryDefinition
                {
                    stableId = "render.space",
                    displayNumber = "05",
                    nameZh = "坐标空间与变换",
                    nameEn = "Coordinate Spaces and Transforms",
                    sortOrder = 10,
                    descriptionZh = "空间主题的流程测试分类。当前只提供安全平面、起点、检查点与完成事件。",
                    descriptionEn = "A lifecycle test category for spatial topics. Current entries use a safe floor, spawn, checkpoint, and finish event.",
                    status = LuoContentStatus.Published,
                    prerequisiteIds = Array.Empty<string>(),
                    chapters = new[]
                    {
                        new LuoChapterDefinition
                        {
                            stableId = "render.space.start-and-recovery",
                            displayNumber = "05.01",
                            nameZh = "起点与恢复",
                            nameEn = "Spawn and Recovery",
                            sortOrder = 10,
                            descriptionZh = "测试开始、继续、检查点与重试的目录接线。",
                            descriptionEn = "Exercises catalog wiring for start, continue, checkpoint, and retry.",
                            status = LuoContentStatus.Published,
                            prerequisiteIds = Array.Empty<string>(),
                            levels = new[]
                            {
                                MakeLevel("test.coordinate.start", "05.01a", "起点与方向", "Start and Direction", TestAPath, playerPrefab, 10, true),
                                MakeLevel("test.coordinate.checkpoint", "05.01b", "检查点恢复", "Checkpoint Recovery", TestBPath, playerPrefab, 20, false)
                            }
                        }
                    }
                },
                new LuoCategoryDefinition
                {
                    stableId = "render.sampling",
                    displayNumber = "30",
                    nameZh = "采样与抗锯齿",
                    nameEn = "Sampling and Anti-Aliasing",
                    sortOrder = 20,
                    descriptionZh = "渲染主题的流程测试分类，不声明尚未实现的渲染实验。",
                    descriptionEn = "A lifecycle test category for rendering topics; it does not claim that a rendering experiment is implemented.",
                    status = LuoContentStatus.Published,
                    prerequisiteIds = Array.Empty<string>(),
                    chapters = new[]
                    {
                        new LuoChapterDefinition
                        {
                            stableId = "render.sampling.lifecycle",
                            displayNumber = "30.01",
                            nameZh = "完成与存档",
                            nameEn = "Completion and Progress",
                            sortOrder = 10,
                            descriptionZh = "验证完成事件、结算与历史记录的流程接线。",
                            descriptionEn = "Exercises completion, results, and progress-record wiring.",
                            status = LuoContentStatus.Published,
                            prerequisiteIds = Array.Empty<string>(),
                            levels = new[]
                            {
                                MakeLevel("test.progress.finish", "30.01a", "完成与记录", "Finish and Record", TestCPath, playerPrefab, 10, false),
                                new LuoLevelDefinition
                                {
                                    stableId = "render.sampling.visualization-placeholder",
                                    displayNumber = "30.02",
                                    nameZh = "采样可视化（未发布）",
                                    nameEn = "Sampling Visualization (Unpublished)",
                                    sortOrder = 20,
                                    descriptionZh = "目录占位条目。尚无可玩的场景，不表示渲染可视化已实现。",
                                    descriptionEn = "A catalog placeholder with no playable scene; it does not represent an implemented rendering visualization.",
                                    status = LuoContentStatus.Unpublished,
                                    prerequisiteIds = Array.Empty<string>(),
                                    scenePath = string.Empty,
                                    playerPrefab = playerPrefab,
                                    allowedModes = new[] { LuoPlayMode.Standard },
                                    checkpointIds = Array.Empty<string>()
                                }
                            }
                        }
                    }
                }
            };
        }

        private static LuoLevelDefinition MakeLevel(string id, string number, string nameZh, string nameEn,
            string scene, GameObject playerPrefab, int order, bool hasCheckpoint)
        {
            return new LuoLevelDefinition
            {
                stableId = id,
                displayNumber = number,
                nameZh = nameZh,
                nameEn = nameEn,
                sortOrder = order,
                descriptionZh = "流程验证场景：安全落脚面、现有 Player.prefab、出生点與可触发的测试完成入口。",
                descriptionEn = "Lifecycle test scene with a safe floor, the existing Player prefab, a spawn point, and a reachable finish trigger.",
                status = LuoContentStatus.Published,
                prerequisiteIds = Array.Empty<string>(),
                scenePath = scene,
                playerPrefab = playerPrefab,
                startPointId = "start",
                difficulty = LuoDifficulty.Easy,
                estimatedDurationSeconds = 20,
                movementMode = GokzMode.SimpleKz,
                overrideMovementMode = false,
                forceAntiAliasing = hasCheckpoint,
                forcedAntiAliasing = 2,
                overrideTimerHud = false,
                overrideSpeedHud = false,
                showTimerHud = true,
                showSpeedHud = true,
                showMovementData = true,
                showTips = true,
                allowTimerHudSetting = true,
                allowSpeedHudSetting = true,
                allowMovementDataSetting = true,
                allowTipsSetting = true,
                allowAutoSaveSetting = true,
                allowedModes = new[] { LuoPlayMode.Standard },
                checkpointIds = hasCheckpoint ? new[] { "checkpoint-a" } : Array.Empty<string>(),
                saveCheckpoints = true,
                saveCompletion = true,
                recordBestTime = true,
                technicalNotesZh = hasCheckpoint
                    ? "该场景中的检查点只用于验证存档与恢复接线。关卡实例沿用现有玩家序列化运动模式；没有覆盖 GOKZ 参数。"
                    : "该场景只验证加载和完成流程。关卡实例沿用现有玩家序列化运动模式；没有覆盖 GOKZ 参数。",
                technicalNotesEn = hasCheckpoint
                    ? "The checkpoint is for validating persistence and recovery wiring. The scene keeps the existing serialized player movement mode and does not override GOKZ parameters."
                    : "This scene only validates loading and completion. It keeps the existing serialized player movement mode and does not override GOKZ parameters."
            };
        }

        private static void CreateBootstrapScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var root = new GameObject("LUO Game Services");
            var services = root.AddComponent<LuoGameServices>();
            var serialized = new SerializedObject(services);
            serialized.FindProperty("bootstrapOnStart").boolValue = true;
            serialized.FindProperty("firstMenuScene").stringValue = MainMenuPath;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            new GameObject("LUO Persistent Bootstrap Anchor").AddComponent<LuoBootstrapAnchor>();
            SaveScene(scene, BootstrapPath);
        }

        private static void CreateMainMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            new GameObject("LUO Main Menu Runtime").AddComponent<LuoMainMenuRuntime>();
            SaveScene(scene, MainMenuPath);
        }

        private static void CreateTestScene(string path, string sceneName, string levelId,
            GameObject playerPrefab, Material floor, Material trim, Material checkpointMaterial, bool hasCheckpoint)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var runtime = new GameObject("Level Runtime").AddComponent<LuoLevelRuntime>();
            var runtimeSerialized = new SerializedObject(runtime);
            runtimeSerialized.FindProperty("levelId").stringValue = levelId;
            runtimeSerialized.ApplyModifiedPropertiesWithoutUndo();

            MakePrimitive("Safe Test Floor", PrimitiveType.Cube, new Vector3(0f, -0.15f, 9f), new Vector3(8f, 0.3f, 24f), floor);
            MakePrimitive("Left Safety Wall", PrimitiveType.Cube, new Vector3(-4f, 1f, 9f), new Vector3(0.18f, 2f, 24f), trim);
            MakePrimitive("Right Safety Wall", PrimitiveType.Cube, new Vector3(4f, 1f, 9f), new Vector3(0.18f, 2f, 24f), trim);

            var spawn = new GameObject("Spawn · start");
            spawn.transform.position = new Vector3(0f, 0f, 0f);
            var spawnPoint = spawn.AddComponent<LuoSpawnPoint>();
            var spawnSerialized = new SerializedObject(spawnPoint);
            spawnSerialized.FindProperty("pointId").stringValue = "start";
            spawnSerialized.ApplyModifiedPropertiesWithoutUndo();

            var player = PrefabUtility.InstantiatePrefab(playerPrefab, scene) as GameObject;
            if (player == null) throw new InvalidOperationException("Could not instantiate existing Player prefab for " + sceneName);
            player.name = "Player";
            player.transform.SetPositionAndRotation(spawn.transform.position, spawn.transform.rotation);

            if (hasCheckpoint)
            {
                MakePrimitive("Checkpoint Marker", PrimitiveType.Cylinder, new Vector3(0f, 0.035f, 4f), new Vector3(2.4f, 0.04f, 2.4f), checkpointMaterial);
                var checkpoint = new GameObject("Checkpoint Trigger");
                checkpoint.transform.position = new Vector3(0f, 1f, 4f);
                var trigger = checkpoint.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.size = new Vector3(3f, 2f, 0.8f);
                var anchor = checkpoint.AddComponent<LuoCheckpointAnchor>();
                var anchorSerialized = new SerializedObject(anchor);
                anchorSerialized.FindProperty("checkpointId").stringValue = "checkpoint-a";
                anchorSerialized.ApplyModifiedPropertiesWithoutUndo();
            }

            MakePrimitive("Finish Post Left", PrimitiveType.Cube, new Vector3(-1.55f, 1f, 8f), new Vector3(0.24f, 2f, 0.3f), trim);
            MakePrimitive("Finish Post Right", PrimitiveType.Cube, new Vector3(1.55f, 1f, 8f), new Vector3(0.24f, 2f, 0.3f), trim);
            MakePrimitive("Finish Header", PrimitiveType.Cube, new Vector3(0f, 2.05f, 8f), new Vector3(3.34f, 0.24f, 0.3f), trim);
            var finish = new GameObject("Finish Trigger · walk through");
            finish.transform.position = new Vector3(0f, 1.1f, 8f);
            var finishCollider = finish.AddComponent<BoxCollider>();
            finishCollider.isTrigger = true;
            finishCollider.size = new Vector3(3.1f, 2.1f, 1.1f);
            finish.AddComponent<LuoFinishTrigger>();

            var directional = new GameObject("Test Scene Light");
            directional.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
            var light = directional.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.color = new Color(0.82f, 0.91f, 1f);

            SceneManager.SetActiveScene(scene);
            SaveScene(scene, path);
        }

        private static GameObject MakePrimitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            var item = GameObject.CreatePrimitive(type);
            item.name = name;
            item.transform.position = position;
            item.transform.localScale = scale;
            var renderer = item.GetComponent<Renderer>();
            if (renderer != null && material != null) renderer.sharedMaterial = material;
            return item;
        }

        private static Material GetOrCreateMaterial(string name, Color color)
        {
            string path = MaterialFolder + "/" + name;
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (shader == null) throw new InvalidOperationException("Could not find a compatible lit shader.");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SaveScene(Scene scene, string path)
        {
            if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException("Could not save scene " + path);
            EditorSceneManager.CloseScene(scene, true);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (string.IsNullOrEmpty(parent) || !AssetDatabase.IsValidFolder(parent))
                throw new DirectoryNotFoundException("Asset folder parent does not exist: " + path);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
