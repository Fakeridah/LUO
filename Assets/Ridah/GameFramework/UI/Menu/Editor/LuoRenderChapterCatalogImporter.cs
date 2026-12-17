#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace LUO.GameFramework
{
    // Reimports the learning order from the document without replacing existing level IDs or scenes.
    public static class LuoRenderChapterCatalogImporter
    {
        private sealed class Group
        {
            public string order, number, name;
            public readonly List<(string order, string number, string name, string kind)> levels =
                new List<(string, string, string, string)>();
        }

        [MenuItem("LUO/Game Framework/Sync Render Chapters")]
        public static void Import()
        {
            const string catalogPath = "Assets/Ridah/GameFramework/Resources/LuoGameCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<LuoGameCatalog>(catalogPath);
            if (catalog == null) throw new InvalidOperationException("LUO catalog not found.");
            var groups = ReadGroups(File.ReadAllLines("Docs/RENDER_CHAPTERS.md"));
            var categories = (catalog.categories ?? Array.Empty<LuoCategoryDefinition>()).ToList();
            var scenes = FindNumberedScenes();
            foreach (var group in groups)
            {
                var category = categories.FirstOrDefault(c => c != null && c.displayNumber == group.number);
                if (category == null)
                {
                    category = new LuoCategoryDefinition { stableId = "render.category." + group.number };
                    categories.Add(category);
                }
                category.displayNumber = group.number;
                category.nameZh = group.name;
                category.sortOrder = int.Parse(group.order) * 10;
                var existing = (category.chapters ?? Array.Empty<LuoChapterDefinition>()).Where(c => c != null).ToList();
                var oldLevels = existing.SelectMany(c => c.levels ?? Array.Empty<LuoLevelDefinition>())
                    .Where(l => l != null && l.stableId != null && l.stableId.StartsWith("render.level.", StringComparison.Ordinal))
                    .ToDictionary(l => l.stableId, StringComparer.Ordinal);
                var chapters = existing.Where(c => !c.stableId.StartsWith("render.chapter.", StringComparison.Ordinal)).ToList();
                // Migrate the temporary grouped index, retaining any manually added non-catalog levels.
                foreach (var index in chapters.Where(c => c.stableId.StartsWith("render.index.", StringComparison.Ordinal)).ToArray())
                {
                    index.levels = (index.levels ?? Array.Empty<LuoLevelDefinition>()).Where(l => l != null &&
                        !l.stableId.StartsWith("render.level.", StringComparison.Ordinal)).ToArray();
                    if (index.levels.Length == 0) chapters.Remove(index);
                }
                foreach (var row in group.levels)
                {
                    string id = "render.level." + row.number;
                    if (!oldLevels.TryGetValue(id, out var level)) level = new LuoLevelDefinition { stableId = id };
                    level.displayNumber = row.order;
                    level.sortOrder = int.Parse(row.order) * 10;
                    var bilingual = Regex.Match(row.name, @"^(.+[\u3400-\u9fff）)])\s+([A-Za-z][A-Za-z0-9 +/_.()\-]*)$");
                    level.nameZh = bilingual.Success ? bilingual.Groups[1].Value.Trim() : row.name;
                    level.nameEn = bilingual.Success ? bilingual.Groups[2].Value.Trim() : level.nameEn;
                    level.searchAliases = new[] { row.number, row.name, group.name, row.kind };
                    level.descriptionZh = "技术编号 " + row.number + "  ·  " + row.kind;
                    if (level.sceneAsset == null && !string.IsNullOrEmpty(level.scenePath))
                        level.sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(level.scenePath);
                    if (level.sceneAsset == null)
                    {
                        var candidates = new[] { row.number, "name:" + row.name, "name:" + level.nameZh, "name:" + level.nameEn }
                            .Where(k => scenes.ContainsKey(k)).SelectMany(k => scenes[k]).Distinct().ToArray();
                        if (candidates.Length == 1) level.sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(candidates[0]);
                    }
                    string chapterId = "render.chapter." + row.number;
                    var chapter = existing.FirstOrDefault(c => c.stableId == chapterId) ?? new LuoChapterDefinition { stableId = chapterId };
                    chapter.displayNumber = row.order;
                    chapter.nameZh = level.nameZh;
                    chapter.nameEn = level.nameEn;
                    chapter.sortOrder = 1000 + int.Parse(row.order) * 10;
                    chapter.levels = new[] { level };
                    chapters.Add(chapter);
                }
                category.chapters = chapters.ToArray();
            }
            catalog.categories = categories.ToArray();
            LuoGameCatalogEditor.SyncScenes(catalog);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            var errors = catalog.ValidateCatalog();
            Debug.Log($"LUO render catalog: {groups.Count} categories, {groups.Sum(g => g.levels.Count)} levels, " +
                $"{catalog.GetLevels().Count(l => l.stableId.StartsWith("render.level.", StringComparison.Ordinal) && l.sceneAsset != null)} assigned maps. " +
                $"Validation errors: {errors.Count}.");
            foreach (string error in errors) Debug.LogError(error);
        }

        private static List<Group> ReadGroups(string[] lines)
        {
            var groups = new List<Group>();
            Group current = null;
            string anchor = null;
            bool appendix = false;
            foreach (string line in lines)
            {
                if (line.StartsWith("# 工程附录", StringComparison.Ordinal)) appendix = true;
                if (appendix) continue;
                var id = Regex.Match(line, @"<a id=""game-(\d{2})"">");
                if (id.Success) anchor = id.Groups[1].Value;
                var heading = Regex.Match(line, @"^## (\d{2})[\s　]+(.+)$");
                if (heading.Success && anchor != null)
                {
                    current = new Group { order = heading.Groups[1].Value, number = anchor, name = heading.Groups[2].Value.Trim() };
                    groups.Add(current); anchor = null;
                }
                var row = Regex.Match(line, @"^\|\s*<a id=""learn-(\d{3})""></a>\d{3}\s*\|\s*(.*?)\s*\|\s*(\d{2}\.\d{2})\s*\|\s*(.*?)\s*\|");
                if (!row.Success) continue;
                if (current == null || !row.Groups[3].Value.StartsWith(current.number + ".", StringComparison.Ordinal))
                    throw new InvalidDataException("Invalid render chapter: " + line);
                current.levels.Add((row.Groups[1].Value, row.Groups[3].Value, row.Groups[2].Value, row.Groups[4].Value));
            }
            var all = groups.SelectMany(g => g.levels).ToArray();
            var declared = Regex.Match(string.Join(" ", lines.Take(5)), @"(\d+)\s*个大类.*?共\s*(\d+)\s*关");
            if (!declared.Success || groups.Count != int.Parse(declared.Groups[1].Value) ||
                all.Length != int.Parse(declared.Groups[2].Value) || groups.Select(g => g.number).Distinct().Count() != groups.Count ||
                all.Select(l => l.number).Distinct().Count() != all.Length ||
                all.Where((l, i) => l.order != (i + 1).ToString("000")).Any())
                throw new InvalidDataException("Category and level counts must match the document, with unique sequential learning numbers.");
            return groups;
        }

        private static Dictionary<string, List<string>> FindNumberedScenes()
        {
            var result = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Regex.IsMatch(path, @"/(ThirdParty|Plugins|Samples|Examples|Demo|Demos|TestVFX|URPSample|_Recovery|ExampleAssets|OtherResource|BuildReports)/", RegexOptions.IgnoreCase)) continue;
                string name = Path.GetFileNameWithoutExtension(path);
                Add("name:" + name, path);
                var match = Regex.Match(name, @"^(\d{2})[._ -](\d{2})(?:$|[ _.-])");
                if (match.Success) Add(match.Groups[1].Value + "." + match.Groups[2].Value, path);
            }
            return result;

            void Add(string key, string path)
            {
                if (!result.TryGetValue(key, out var paths)) result[key] = paths = new List<string>();
                paths.Add(path);
            }
        }
    }
}
#endif
