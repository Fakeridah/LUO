using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LUO.GameFramework
{
    [CreateAssetMenu(fileName = "LuoAtlasCatalog", menuName = "LUO/Game Framework/Atlas Catalog")]
    public sealed class LuoAtlasCatalog : ScriptableObject
    {
        public const int CurrentSchemaVersion = 1;
        public int schemaVersion = CurrentSchemaVersion;
        public LuoAtlasCategoryDefinition[] categories = Array.Empty<LuoAtlasCategoryDefinition>();
        public LuoAtlasEntry[] entries = Array.Empty<LuoAtlasEntry>();

        public IEnumerable<LuoAtlasCategoryDefinition> GetCategories() =>
            (categories ?? Array.Empty<LuoAtlasCategoryDefinition>())
                .Where(category => category != null)
                .OrderBy(category => category.sortOrder)
                .ThenBy(category => category.stableId, StringComparer.OrdinalIgnoreCase);

        public IEnumerable<LuoAtlasEntry> GetEntries() =>
            (entries ?? Array.Empty<LuoAtlasEntry>())
                .Where(entry => entry != null && entry.visible)
                .OrderBy(entry => entry.sortOrder)
                .ThenBy(entry => entry.entryId, StringComparer.OrdinalIgnoreCase);

        public LuoAtlasCategoryDefinition FindCategory(string id) => GetCategories().FirstOrDefault(category =>
            string.Equals(category.stableId, id, StringComparison.OrdinalIgnoreCase));

        public LuoAtlasEntry FindEntry(string id) => GetEntries().FirstOrDefault(entry =>
            string.Equals(entry.entryId, id, StringComparison.OrdinalIgnoreCase));

        public List<string> ValidateCatalog()
        {
            var errors = new List<string>();
            var categoryIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var category in categories ?? Array.Empty<LuoAtlasCategoryDefinition>())
            {
                if (category == null) { errors.Add("Atlas catalog contains a null category."); continue; }
                if (string.IsNullOrWhiteSpace(category.stableId)) errors.Add("Atlas category has an empty stable ID.");
                else if (!categoryIds.Add(category.stableId)) errors.Add($"Duplicate atlas category ID '{category.stableId}'.");
                if (string.IsNullOrWhiteSpace(category.nameZh) && string.IsNullOrWhiteSpace(category.nameEn))
                    errors.Add($"Atlas category '{category.stableId}' has no localized name.");
            }

            var entriesById = new Dictionary<string, LuoAtlasEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in entries ?? Array.Empty<LuoAtlasEntry>())
            {
                if (entry == null) { errors.Add("Atlas catalog contains a null entry."); continue; }
                if (string.IsNullOrWhiteSpace(entry.entryId)) errors.Add("Atlas entry has an empty stable ID.");
                else if (!entriesById.TryAdd(entry.entryId, entry)) errors.Add($"Duplicate atlas entry ID '{entry.entryId}'.");
                if (string.IsNullOrWhiteSpace(entry.nameZh) && string.IsNullOrWhiteSpace(entry.nameEn))
                    errors.Add($"Atlas entry '{entry.entryId}' has no localized name.");
                if (!categoryIds.Contains(entry.categoryId))
                    errors.Add($"Atlas entry '{entry.entryId}' references missing category '{entry.categoryId}'.");
                if (entry.relatedLevelIds == null || entry.relatedEntryIds == null || entry.prerequisiteLevelIds == null)
                    errors.Add($"Atlas entry '{entry.entryId}' has a null relationship list.");
                if ((entry.relatedEntryIds ?? Array.Empty<string>()).Any(id => string.Equals(id, entry.entryId, StringComparison.OrdinalIgnoreCase)))
                    errors.Add($"Atlas entry '{entry.entryId}' references itself.");
            }

            foreach (var entry in entriesById.Values)
                foreach (string relatedId in entry.relatedEntryIds ?? Array.Empty<string>())
                    if (!entriesById.ContainsKey(relatedId)) errors.Add($"Atlas entry '{entry.entryId}' references missing entry '{relatedId}'.");

            return errors;
        }

        public List<string> ValidateReferences(LuoGameCatalog gameCatalog)
        {
            var errors = new List<string>();
            if (gameCatalog == null) return errors;
            foreach (var entry in GetEntries())
            {
                foreach (string levelId in entry.relatedLevelIds ?? Array.Empty<string>())
                    if (gameCatalog.FindLevel(levelId) == null) errors.Add($"Atlas entry '{entry.entryId}' references missing level '{levelId}'.");
                foreach (string levelId in entry.prerequisiteLevelIds ?? Array.Empty<string>())
                    if (gameCatalog.FindLevel(levelId) == null) errors.Add($"Atlas entry '{entry.entryId}' requires missing level '{levelId}'.");
            }
            return errors;
        }
    }
}
