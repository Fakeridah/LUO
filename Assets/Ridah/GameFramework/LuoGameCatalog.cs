using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif
using RidahFPS.Controllers;

namespace LUO.GameFramework
{
    public enum LuoContentStatus { Published, Development, Unpublished }
    public enum LuoPlayMode { Standard, Learning, Challenge, Free, Developer }
    public enum LuoDifficulty { Unrated, Easy, Normal, Hard, Expert }
    public enum LuoProgressState { Unplayed, InProgress, Completed, Locked, Development }

    [Serializable]
    public class LuoCatalogInfo
    {
        public string stableId;
        public string displayNumber;
        public string nameZh;
        public string nameEn;
        public int sortOrder;
        [TextArea(2, 6)] public string descriptionZh;
        [TextArea(2, 6)] public string descriptionEn;
        public Sprite previewImage;
        public LuoContentStatus status = LuoContentStatus.Development;
        public string[] prerequisiteIds = Array.Empty<string>();

        public string GetName(bool english) => english && !string.IsNullOrWhiteSpace(nameEn) ? nameEn : nameZh;
        public string GetDescription(bool english) => english && !string.IsNullOrWhiteSpace(descriptionEn) ? descriptionEn : descriptionZh;
    }

    [Serializable]
    public sealed class LuoCategoryDefinition : LuoCatalogInfo
    {
        public LuoChapterDefinition[] chapters = Array.Empty<LuoChapterDefinition>();
    }

    [Serializable]
    public sealed class LuoChapterDefinition : LuoCatalogInfo
    {
        public LuoLevelDefinition[] levels = Array.Empty<LuoLevelDefinition>();
    }

    [Serializable]
    public sealed class LuoLevelDefinition : LuoCatalogInfo
    {
        [Tooltip("Scene asset path, e.g. Assets/Ridah/GameFramework/Scenes/Test_A.unity")]
        public string scenePath;
#if UNITY_EDITOR
        [Tooltip("Assign an existing scene for a render catalog level. Clearing it makes the level unavailable.")]
        public SceneAsset sceneAsset;
#endif
        public string[] searchAliases = Array.Empty<string>();
        public GameObject playerPrefab;
        public string startPointId = "start";
        public string[] legacyCompletionNames = Array.Empty<string>();
        public LuoDifficulty difficulty = LuoDifficulty.Unrated;
        [Min(0)] public int estimatedDurationSeconds;
        public Sprite loadingBackground;
        public GokzMode movementMode = GokzMode.SimpleKz;
        public bool overrideMovementMode;
        public bool forceAntiAliasing;
        [Min(0)] public int forcedAntiAliasing = 2;
        public bool overrideTimerHud;
        public bool showTimerHud = true;
        public bool overrideSpeedHud;
        public bool showSpeedHud = true;
        public bool overrideMovementDataHud;
        public bool showMovementData = true;
        public bool overrideTips;
        public bool showTips = true;
        public bool allowTimerHudSetting = true;
        public bool allowSpeedHudSetting = true;
        public bool allowMovementDataSetting = true;
        public bool allowTipsSetting = true;
        public bool allowAutoSaveSetting = true;
        public LuoPlayMode[] allowedModes = { LuoPlayMode.Standard };
        public string[] checkpointIds = Array.Empty<string>();
        public bool saveCheckpoints = true;
        public bool saveCompletion = true;
        public bool recordBestTime = true;
        [TextArea(2, 6)] public string technicalNotesZh;
        [TextArea(2, 6)] public string technicalNotesEn;

        public string GetTechnicalNotes(bool english) => english && !string.IsNullOrWhiteSpace(technicalNotesEn)
            ? technicalNotesEn : technicalNotesZh;
    }

    [CreateAssetMenu(fileName = "LuoGameCatalog", menuName = "LUO/Game Framework/Game Catalog")]
    public sealed class LuoGameCatalog : ScriptableObject
    {
        public const int CurrentSchemaVersion = 1;
        public int schemaVersion = CurrentSchemaVersion;
        public string bootstrapScenePath = "Assets/Ridah/GameFramework/Scenes/Bootstrap.unity";
        public string mainMenuScenePath = "Assets/Ridah/GameFramework/Scenes/MainMenu.unity";
        public LuoCategoryDefinition[] categories = Array.Empty<LuoCategoryDefinition>();

        public IEnumerable<LuoLevelDefinition> GetLevels()
        {
            if (categories == null) yield break;
            foreach (var category in categories.Where(c => c != null).OrderBy(c => c.sortOrder))
            {
                if (category.chapters == null) continue;
                foreach (var chapter in category.chapters.Where(c => c != null).OrderBy(c => c.sortOrder))
                {
                    if (chapter.levels == null) continue;
                    foreach (var level in chapter.levels.Where(l => l != null).OrderBy(l => l.sortOrder))
                        yield return level;
                }
            }
        }

        public LuoLevelDefinition FindLevel(string id) => GetLevels().FirstOrDefault(l =>
            string.Equals(l.stableId, id, StringComparison.OrdinalIgnoreCase));

        public LuoChapterDefinition FindChapter(string id)
        {
            return (categories ?? Array.Empty<LuoCategoryDefinition>())
                .Where(c => c != null).SelectMany(c => c.chapters ?? Array.Empty<LuoChapterDefinition>())
                .FirstOrDefault(c => c != null && string.Equals(c.stableId, id, StringComparison.OrdinalIgnoreCase));
        }

        public bool IsPublishedAndUnlocked(LuoCatalogInfo entry, LuoProgressStore progress, out string reason, bool english = false)
        {
            reason = string.Empty;
            if (entry == null) { reason = english ? "Missing catalog entry." : "目录条目不存在。"; return false; }
            if (entry is LuoLevelDefinition level && string.IsNullOrWhiteSpace(level.scenePath))
            { reason = english ? "Map not assigned." : "地图未配置。"; return false; }
            if (entry.status == LuoContentStatus.Unpublished)
            { reason = english ? "Not published yet." : "尚未发布。"; return false; }
            if (entry.status == LuoContentStatus.Development)
            { reason = english ? "In development." : "开发中。"; return false; }
            foreach (string id in entry.prerequisiteIds ?? Array.Empty<string>())
            {
                if (progress == null || !progress.IsContentComplete(id))
                {
                    reason = english ? $"Complete prerequisite {id} first." : $"请先完成前置内容 {id}。";
                    return false;
                }
            }
            return true;
        }

#if UNITY_EDITOR
        private void OnValidate() => LuoGameCatalogEditor.QueueSceneSync(this);
#endif

        public LuoLevelDefinition GetNextPlayable(string afterId, LuoProgressStore progress, bool english = false)
        {
            var levels = GetLevels().ToList();
            int index = levels.FindIndex(l => l.stableId == afterId);
            for (int i = index + 1; i < levels.Count; i++)
                if (IsPublishedAndUnlocked(levels[i], progress, out _, english) && !string.IsNullOrWhiteSpace(levels[i].scenePath))
                    return levels[i];
            return null;
        }

        public List<string> ValidateCatalog()
        {
            var errors = new List<string>();
            var nodes = new Dictionary<string, LuoCatalogInfo>(StringComparer.OrdinalIgnoreCase);
            var all = new List<LuoCatalogInfo>();
            if (categories == null) { errors.Add("Catalog categories array is null."); return errors; }

            foreach (var category in categories)
            {
                if (category == null) { errors.Add("Catalog contains a null category."); continue; }
                all.Add(category);
                if (category.chapters == null) { errors.Add($"Category '{category.stableId}' has a null chapters array."); continue; }
                foreach (var chapter in category.chapters)
                {
                    if (chapter == null) { errors.Add($"Category '{category.stableId}' contains a null chapter."); continue; }
                    all.Add(chapter);
                    if (chapter.levels == null) { errors.Add($"Chapter '{chapter.stableId}' has a null levels array."); continue; }
                    foreach (var level in chapter.levels)
                    {
                        if (level == null) { errors.Add($"Chapter '{chapter.stableId}' contains a null level."); continue; }
                        all.Add(level);
                        if (level.status == LuoContentStatus.Published && string.IsNullOrWhiteSpace(level.scenePath))
                            errors.Add($"Published level '{level.stableId}' has no scene path.");
#if UNITY_EDITOR
                        else if (level.status == LuoContentStatus.Published && !File.Exists(level.scenePath))
                            errors.Add($"Published level '{level.stableId}' points to a missing scene: {level.scenePath}");
#endif
                    }
                }
            }

            foreach (var item in all)
            {
                if (string.IsNullOrWhiteSpace(item.stableId)) { errors.Add($"{item.GetType().Name} has an empty stable ID."); continue; }
                if (nodes.ContainsKey(item.stableId)) errors.Add($"Duplicate stable ID '{item.stableId}'.");
                else nodes.Add(item.stableId, item);
            }

            foreach (var item in all)
                foreach (string prerequisite in item.prerequisiteIds ?? Array.Empty<string>())
                    if (string.IsNullOrWhiteSpace(prerequisite) || !nodes.ContainsKey(prerequisite))
                        errors.Add($"'{item.stableId}' has invalid prerequisite '{prerequisite}'.");

            var visit = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var stack = new List<string>();
            foreach (string id in nodes.Keys) Visit(id);
            return errors;

            void Visit(string id)
            {
                if (visit.TryGetValue(id, out int state))
                {
                    if (state == 1)
                    {
                        int start = stack.FindIndex(x => string.Equals(x, id, StringComparison.OrdinalIgnoreCase));
                        errors.Add("Prerequisite cycle: " + string.Join(" -> ", stack.Skip(Math.Max(0, start)).Concat(new[] { id })));
                    }
                    return;
                }
                visit[id] = 1;
                stack.Add(id);
                foreach (string next in nodes[id].prerequisiteIds ?? Array.Empty<string>())
                    if (nodes.ContainsKey(next)) Visit(next);
                stack.RemoveAt(stack.Count - 1);
                visit[id] = 2;
            }
        }
    }

#if UNITY_EDITOR
    public static class LuoGameCatalogEditor
    {
        private static readonly HashSet<LuoGameCatalog> pending = new HashSet<LuoGameCatalog>();

        internal static void QueueSceneSync(LuoGameCatalog catalog)
        {
            if (catalog == null || !pending.Add(catalog)) return;
            EditorApplication.delayCall += () =>
            {
                pending.Remove(catalog);
                if (catalog != null && AssetDatabase.Contains(catalog)) SyncScenes(catalog);
            };
        }

        public static void SyncScenes(LuoGameCatalog catalog)
        {
            bool changed = false;
            var buildScenes = EditorBuildSettings.scenes.ToList();
            bool buildChanged = false;
            foreach (var level in catalog.GetLevels().Where(l => l.stableId != null &&
                         l.stableId.StartsWith("render.level.", StringComparison.Ordinal)))
            {
                string path = level.sceneAsset != null ? AssetDatabase.GetAssetPath(level.sceneAsset) : string.Empty;
                var status = string.IsNullOrEmpty(path) ? LuoContentStatus.Unpublished : LuoContentStatus.Published;
                if (level.scenePath != path || level.status != status)
                {
                    level.scenePath = path;
                    level.status = status;
                    changed = true;
                }
                if (string.IsNullOrEmpty(path)) continue;
                int index = buildScenes.FindIndex(s => s.path == path);
                if (index < 0) { buildScenes.Add(new EditorBuildSettingsScene(path, true)); buildChanged = true; }
                else if (!buildScenes[index].enabled)
                { buildScenes[index] = new EditorBuildSettingsScene(path, true); buildChanged = true; }
            }
            if (buildChanged) EditorBuildSettings.scenes = buildScenes.ToArray();
            if (changed) EditorUtility.SetDirty(catalog);
        }

        [MenuItem("LUO/Game Framework/Validate Catalog")]
        public static void ValidateAll()
        {
            string[] guids = AssetDatabase.FindAssets("t:LuoGameCatalog");
            int failures = 0;
            foreach (string guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var catalog = AssetDatabase.LoadAssetAtPath<LuoGameCatalog>(path);
                var errors = catalog.ValidateCatalog();
                if (errors.Count == 0) Debug.Log($"LUO catalog valid: {path}");
                else { failures += errors.Count; foreach (string error in errors) Debug.LogError($"{path}: {error}"); }
            }
            Debug.Log($"LUO catalog validation complete: {guids.Length} catalog(s), {failures} error(s).");
        }
    }
#endif
}
