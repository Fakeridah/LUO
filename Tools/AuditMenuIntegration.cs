using System;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using LUO.GameFramework;

namespace LUO.EditorTools
{
    public static class AuditMenuIntegration
    {
        private static readonly string[] AssetPaths =
        {
            "Assets/Scenes/MainMenu/MainMenu.unity",
            "Assets/Scenes/MainMenu.prefab",
            "Assets/Scenes/Main.prefab",
            "Assets/Scenes/LevelScroll.prefab",
            "Assets/Scenes/Level1.prefab",
            "Assets/Scenes/Options.prefab",
            "Assets/Scenes/KeyboardRebind.prefab",
            "Assets/Models/MainMenu/Models/MainMenuScene.prefab",
            "Assets/Ridah/GameFramework/Resources/LuoGameCatalog.asset",
            "Assets/Ridah/GameFramework/Resources/LuoGameSettings.asset"
        };

        public static string Inventory()
        {
            var output = new StringBuilder();
            foreach (var path in AssetPaths)
            {
                if (!File.Exists(path))
                {
                    output.AppendLine($"MISSING | {path}");
                    continue;
                }

                var dependencies = AssetDatabase.GetDependencies(path, true)
                    .Where(x => x.StartsWith("Assets/", StringComparison.Ordinal))
                    .Distinct().ToArray();
                long bytes = dependencies.Where(File.Exists).Sum(x => new FileInfo(x).Length);
                output.AppendLine($"ASSET | {path} | guid={AssetDatabase.AssetPathToGUID(path)} | dependencies={dependencies.Length} | bytes={bytes}");
            }

            return output.ToString();
        }

        public static string Dependencies(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("Asset path not found.", path);
            var output = new StringBuilder();
            var dependencies = AssetDatabase.GetDependencies(path, true)
                .Where(x => x.StartsWith("Assets/", StringComparison.Ordinal))
                .Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();
            output.AppendLine($"DEPENDENCIES | {path} | total={dependencies.Length}");
            foreach (var dependency in dependencies)
                output.AppendLine($"{dependency} | bytes={(File.Exists(dependency) ? new FileInfo(dependency).Length : 0)}");
            return output.ToString();
        }

        public static string Prefab(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("Prefab path not found.", path);
            var output = new StringBuilder();
            AuditPrefab(path, output);
            return output.ToString();
        }

        public static string OldMainMenuScene()
        {
            var path = "Assets/Scenes/MainMenu/MainMenu.unity";
            var scene = EditorSceneManager.OpenPreviewScene(path);
            try
            {
                var output = new StringBuilder();
                output.AppendLine($"PREVIEW SCENE | {path} | roots={scene.rootCount}");
                foreach (var root in scene.GetRootGameObjects())
                    AuditObject(root.transform, 0, 0, output);
                return output.ToString();
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        public static string SceneSnapshot(string path)
        {
            var scene = EditorSceneManager.OpenPreviewScene(path);
            try
            {
                var output = new StringBuilder();
                var roots = scene.GetRootGameObjects();
                output.AppendLine($"SCENE | {path} | roots={roots.Length}");
                foreach (var root in roots)
                {
                    var components = root.GetComponents<Component>().Where(x => x != null).Select(x => x.GetType().Name);
                    output.AppendLine($"ROOT | {root.name} | components={string.Join(",", components)}");
                }
                var dependencies = EditorUtility.CollectDependencies(roots.Cast<UnityEngine.Object>().ToArray())
                    .Select(AssetDatabase.GetAssetPath)
                    .Where(x => x.StartsWith("Assets/", StringComparison.Ordinal))
                    .Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();
                output.AppendLine($"ROOT DEPENDENCIES | total={dependencies.Length}");
                foreach (var dependency in dependencies)
                    output.AppendLine(dependency);
                return output.ToString();
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        public static string RuntimeSnapshot()
        {
            var output = new StringBuilder();
            output.AppendLine($"RUNTIME | playing={Application.isPlaying} | activeScene={SceneManager.GetActiveScene().path}");
            foreach (var service in Resources.FindObjectsOfTypeAll<LuoGameServices>()
                         .Where(x => x != null && x.gameObject.scene.IsValid() && x.gameObject.scene.isLoaded))
                output.AppendLine($"SERVICES | {service.gameObject.name} | state={service.State} | active={service.gameObject.activeInHierarchy} | ui={service.UI?.gameObject.name ?? "null"}");
            foreach (var canvas in Resources.FindObjectsOfTypeAll<Canvas>()
                         .Where(x => x != null && x.gameObject.scene.IsValid() && x.gameObject.scene.isLoaded))
            {
                var group = canvas.GetComponentInParent<CanvasGroup>();
                output.AppendLine($"CANVAS | {canvas.gameObject.name} | active={canvas.gameObject.activeInHierarchy} | enabled={canvas.enabled} | render={canvas.renderMode} | sort={canvas.sortingOrder} | alpha={group?.alpha ?? 1f}");
            }
            foreach (var view in Resources.FindObjectsOfTypeAll<LuoMenuPrefabView>()
                         .Where(x => x != null && x.gameObject.scene.IsValid() && x.gameObject.scene.isLoaded))
            {
                output.AppendLine($"MENU VIEW | {view.gameObject.name} | active={view.gameObject.activeInHierarchy}");
                foreach (var image in view.GetComponentsInChildren<Image>(true).Take(50))
                    output.AppendLine($"IMAGE | {image.gameObject.name} | active={image.gameObject.activeInHierarchy} | color={image.color} | sprite={(image.sprite != null ? image.sprite.name : "null")} | size={image.rectTransform.rect.size} | rendererAlpha={image.canvasRenderer.GetAlpha()}");
            }
            foreach (var text in Resources.FindObjectsOfTypeAll<TMP_Text>()
                         .Where(x => x != null && x.gameObject.scene.IsValid() && x.gameObject.scene.isLoaded && x.gameObject.activeInHierarchy)
                         .Take(100))
            {
                var rect = text.rectTransform;
                var corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                var screenMin = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
                var screenMax = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
                output.AppendLine($"TEXT | {text.gameObject.name} | active={text.gameObject.activeInHierarchy} | alpha={text.color.a:0.00} | size={text.fontSize:0.#} | rect={rect.rect.size} | screen=({screenMin.x:0},{screenMin.y:0})-({screenMax.x:0},{screenMax.y:0}) | content={(text.text ?? "<null>").Replace("\n", " / ")}");
            }
            return output.ToString();
        }

        public static string OpenLegacyMenuAuditCopy()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play Mode before opening a legacy menu copy.");

            const string source = "Assets/Scenes/MainMenu/MainMenu.unity";
            const string copy = "Assets/Ridah/GameFramework/UI/Menu/Art/LegacyMenuAudit.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(copy) != null)
                throw new InvalidOperationException("Legacy audit copy already exists. It was left unchanged.");
            if (!AssetDatabase.CopyAsset(source, copy))
                throw new InvalidOperationException("Could not create a visual audit copy from " + source);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EditorSceneManager.OpenScene(copy, OpenSceneMode.Single);
            return "Opened a temporary visual copy of the old menu scene. The source scene was left unchanged.";
        }

        public static string DeleteLegacyMenuAuditCopy()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play Mode before deleting the legacy menu audit copy.");

            const string copy = "Assets/Ridah/GameFramework/UI/Menu/Art/LegacyMenuAudit.unity";
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(copy) != null && !AssetDatabase.DeleteAsset(copy))
                throw new InvalidOperationException("Could not delete the temporary legacy menu scene copy.");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            return "Removed the temporary visual copy of the old menu scene.";
        }

        public static string InvokeActiveButton(string objectName)
        {
            var button = Resources.FindObjectsOfTypeAll<Button>()
                .FirstOrDefault(x => x != null && x.gameObject.name == objectName && x.gameObject.activeInHierarchy &&
                                    x.gameObject.scene.IsValid() && x.gameObject.scene.isLoaded);
            if (button == null)
            {
                var names = Resources.FindObjectsOfTypeAll<Button>()
                    .Where(x => x != null && x.gameObject.activeInHierarchy && x.gameObject.scene.IsValid() && x.gameObject.scene.isLoaded)
                    .Select(x => x.gameObject.name).Distinct().OrderBy(x => x, StringComparer.Ordinal);
                return "No active button named " + objectName + ". Active buttons: " + string.Join(", ", names);
            }
            button.onClick.Invoke();
            return "Invoked " + button.gameObject.name + ".";
        }

        public static string PrefabControls(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("Prefab path not found.", path);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var output = new StringBuilder();
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                {
                    var rect = transform as RectTransform;
                    var button = transform.GetComponent<Button>();
                    var dropdown = transform.GetComponent<Dropdown>();
                    var slider = transform.GetComponent<Slider>();
                    var toggle = transform.GetComponent<Toggle>();
                    var tmp = transform.GetComponent<TMP_Text>();
                    var text = transform.GetComponent<Text>();
                    var image = transform.GetComponent<Image>();
                    if (rect == null && button == null && dropdown == null && slider == null && toggle == null && tmp == null && text == null && image == null) continue;

                    string layout = rect == null ? string.Empty : $" | anchor={rect.anchorMin}-{rect.anchorMax} | pivot={rect.pivot} | pos={rect.anchoredPosition} | size={rect.sizeDelta}";
                    output.Append($"CONTROL | {transform.name}{layout}");
                    if (button != null) output.Append($" | button={button.interactable}/{button.transition}");
                    if (dropdown != null) output.Append($" | dropdown={dropdown.value}/{dropdown.options.Count} [{string.Join(" / ", dropdown.options.Select(x => x.text))}]");
                    if (slider != null) output.Append($" | slider={slider.minValue}..{slider.maxValue} value={slider.value}");
                    if (toggle != null) output.Append($" | toggle={toggle.isOn}");
                    if (tmp != null) output.Append($" | TMP size={tmp.fontSize} color={tmp.color} font={tmp.font?.name} text={tmp.text}");
                    if (text != null) output.Append($" | Text size={text.fontSize} color={text.color} text={text.text}");
                    if (image != null) output.Append($" | Image color={image.color} sprite={(image.sprite != null ? image.sprite.name : "null")} path={(image.sprite != null ? AssetDatabase.GetAssetPath(image.sprite) : "")}");
                    output.AppendLine();
                }
                return output.ToString();
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static string CatalogSnapshot()
        {
            const string path = "Assets/Ridah/GameFramework/Resources/LuoGameCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<LuoGameCatalog>(path);
            if (catalog == null) throw new InvalidOperationException("LUO catalog was not found at " + path);
            var output = new StringBuilder();
            output.AppendLine($"CATALOG | {path} | schema={catalog.schemaVersion} | categories={catalog.categories?.Length ?? 0}");
            foreach (var category in (catalog.categories ?? Array.Empty<LuoCategoryDefinition>()).Where(x => x != null).OrderBy(x => x.sortOrder))
            {
                output.AppendLine($"CATEGORY | order={category.sortOrder} | id={category.stableId} | number={category.displayNumber} | zh={category.nameZh} | en={category.nameEn} | status={category.status}");
                foreach (var chapter in (category.chapters ?? Array.Empty<LuoChapterDefinition>()).Where(x => x != null).OrderBy(x => x.sortOrder))
                {
                    output.AppendLine($"  CHAPTER | order={chapter.sortOrder} | id={chapter.stableId} | number={chapter.displayNumber} | zh={chapter.nameZh} | en={chapter.nameEn} | status={chapter.status}");
                    foreach (var level in (chapter.levels ?? Array.Empty<LuoLevelDefinition>()).Where(x => x != null).OrderBy(x => x.sortOrder))
                        output.AppendLine($"    LEVEL | order={level.sortOrder} | id={level.stableId} | number={level.displayNumber} | zh={level.nameZh} | en={level.nameEn} | status={level.status} | scene={level.scenePath}");
                }
            }
            return output.ToString();
        }

        public static string LegacyOptionsSummary()
        {
            const string path = "Assets/Scenes/Options.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var output = new StringBuilder();
                foreach (Transform child in root.transform)
                    output.AppendLine("ROOT_CHILD | " + child.name);
                foreach (var dropdown in root.GetComponentsInChildren<Dropdown>(true))
                {
                    string row = dropdown.transform.parent != null ? dropdown.transform.parent.name : "";
                    string label = dropdown.transform.parent != null
                        ? dropdown.transform.parent.GetComponentsInChildren<TMP_Text>(true).Select(x => x.text).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))
                        : "";
                    output.AppendLine($"DROPDOWN | {dropdown.transform.name} | row={row} | label={label} | options={string.Join(" / ", dropdown.options.Select(x => x.text))}");
                }
                foreach (var slider in root.GetComponentsInChildren<Slider>(true))
                {
                    string row = slider.transform.parent != null ? slider.transform.parent.name : "";
                    string label = slider.transform.parent != null
                        ? slider.transform.parent.GetComponentsInChildren<TMP_Text>(true).Select(x => x.text).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))
                        : "";
                    output.AppendLine($"SLIDER | {slider.transform.name} | row={row} | label={label}");
                }
                foreach (var toggle in root.GetComponentsInChildren<Toggle>(true))
                {
                    string row = toggle.transform.parent != null ? toggle.transform.parent.name : "";
                    string label = toggle.transform.parent != null
                        ? toggle.transform.parent.GetComponentsInChildren<TMP_Text>(true).Select(x => x.text).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))
                        : "";
                    output.AppendLine($"TOGGLE | {toggle.transform.name} | row={row} | label={label}");
                }
                foreach (var button in root.GetComponentsInChildren<Button>(true))
                    output.AppendLine($"BUTTON | {button.transform.name} | text={button.GetComponentInChildren<TMP_Text>(true)?.text}");
                foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true).Where(x => x != null))
                    output.AppendLine($"BEHAVIOUR | {behaviour.transform.name} | {behaviour.GetType().FullName}");
                return output.ToString();
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static string BackgroundDependencies()
        {
            const string scenePath = "Assets/Scenes/MainMenu/MainMenu.unity";
            var scene = EditorSceneManager.OpenPreviewScene(scenePath);
            try
            {
                var roots = scene.GetRootGameObjects()
                    .Where(x => x.name == "SceneObject" || x.name == "ViewCamera")
                    .Cast<UnityEngine.Object>().ToArray();
                var dependencies = EditorUtility.CollectDependencies(roots)
                    .Select(AssetDatabase.GetAssetPath)
                    .Where(x => x.StartsWith("Assets/", StringComparison.Ordinal))
                    .Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();
                var output = new StringBuilder();
                output.AppendLine($"BACKGROUND DEPENDENCIES | roots={string.Join(",", roots.Select(x => x.name))} | total={dependencies.Length}");
                foreach (var dependency in dependencies)
                    output.AppendLine($"{dependency} | bytes={(File.Exists(dependency) ? new FileInfo(dependency).Length : 0)}");
                return output.ToString();
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        public static string SceneDependencyDifference()
        {
            const string scenePath = "Assets/Scenes/MainMenu/MainMenu.unity";
            var sceneDependencies = AssetDatabase.GetDependencies(scenePath, true)
                .Where(x => x.StartsWith("Assets/", StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal);
            var scene = EditorSceneManager.OpenPreviewScene(scenePath);
            try
            {
                var roots = scene.GetRootGameObjects()
                    .Where(x => x.name == "SceneObject" || x.name == "ViewCamera")
                    .Cast<UnityEngine.Object>().ToArray();
                var backgroundDependencies = EditorUtility.CollectDependencies(roots)
                    .Select(AssetDatabase.GetAssetPath)
                    .Where(x => x.StartsWith("Assets/", StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal);
                sceneDependencies.ExceptWith(backgroundDependencies);
                var output = new StringBuilder();
                output.AppendLine($"SCENE ONLY DEPENDENCIES | total={sceneDependencies.Count}");
                foreach (var dependency in sceneDependencies.OrderBy(x => x, StringComparer.Ordinal))
                    output.AppendLine($"{dependency} | bytes={(File.Exists(dependency) ? new FileInfo(dependency).Length : 0)}");
                return output.ToString();
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        public static string LightingApi()
        {
            return string.Join("\n", typeof(Lightmapping).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                .Select(x => "P " + x.PropertyType.FullName + " " + x.Name)
                .Concat(typeof(Lightmapping).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                    .Select(x => "M " + x.Name + "(" + string.Join(",", x.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name)) + ")")));
        }

        private static void AuditPrefab(string path, StringBuilder output)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                output.AppendLine("  PREFAB OBJECTS | " + path);
                AuditObject(root.transform, 0, 0, output);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AuditObject(Transform transform, int depth, int rowCount, StringBuilder output)
        {
            if (rowCount >= 500) return;
            var gameObject = transform.gameObject;
            var indent = new string(' ', Math.Min(depth * 2, 32));
            var components = gameObject.GetComponents<Component>().Where(x => x != null).Select(x => x.GetType().Name).ToArray();
            output.AppendLine($"{indent}{gameObject.name} | active={gameObject.activeSelf} | {string.Join(",", components)}");

            foreach (var text in gameObject.GetComponents<TMP_Text>())
                output.AppendLine($"{indent}  TMP | {text.text.Replace("\n", " ").Replace("\r", " ")}");
            foreach (var text in gameObject.GetComponents<Text>())
                output.AppendLine($"{indent}  TEXT | {text.text.Replace("\n", " ").Replace("\r", " ")}");
            foreach (var button in gameObject.GetComponents<Button>())
                for (var i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                    output.AppendLine($"{indent}  BUTTON_EVENT | {button.onClick.GetPersistentTarget(i)}.{button.onClick.GetPersistentMethodName(i)}");
            foreach (var toggle in gameObject.GetComponents<Toggle>())
                for (var i = 0; i < toggle.onValueChanged.GetPersistentEventCount(); i++)
                    output.AppendLine($"{indent}  TOGGLE_EVENT | {toggle.onValueChanged.GetPersistentTarget(i)}.{toggle.onValueChanged.GetPersistentMethodName(i)}");
            foreach (var dropdown in gameObject.GetComponents<Dropdown>())
                for (var i = 0; i < dropdown.onValueChanged.GetPersistentEventCount(); i++)
                    output.AppendLine($"{indent}  DROPDOWN_EVENT | {dropdown.onValueChanged.GetPersistentTarget(i)}.{dropdown.onValueChanged.GetPersistentMethodName(i)}");

            for (var i = 0; i < transform.childCount; i++)
                AuditObject(transform.GetChild(i), depth + 1, rowCount + i + 1, output);
        }
    }
}
