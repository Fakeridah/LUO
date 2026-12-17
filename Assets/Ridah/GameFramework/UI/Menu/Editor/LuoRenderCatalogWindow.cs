#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LUO.GameFramework
{
    public sealed class LuoRenderCatalogWindow : EditorWindow
    {
        private const int PageSize = 30;
        private LuoGameCatalog catalog;
        private string query = "";
        private int category, page;
        private Vector2 scroll;

        [MenuItem("LUO/Game Framework/Render Catalog Maps")]
        public static void Open() => GetWindow<LuoRenderCatalogWindow>("Render Catalog Maps");

        private void OnEnable() => catalog = AssetDatabase.LoadAssetAtPath<LuoGameCatalog>(
            "Assets/Ridah/GameFramework/Resources/LuoGameCatalog.asset");

        private void OnGUI()
        {
            if (catalog == null) { EditorGUILayout.HelpBox("LUO catalog not found.", MessageType.Warning); return; }
            var categories = (catalog.categories ?? Array.Empty<LuoCategoryDefinition>()).Where(c => c != null)
                .OrderBy(c => c.sortOrder).ToArray();
            var labels = new[] { "全部分类" }.Concat(categories.Select(c => c.nameZh)).ToArray();
            int nextCategory = EditorGUILayout.Popup("分类", Mathf.Clamp(category, 0, labels.Length - 1), labels);
            string nextQuery = EditorGUILayout.TextField("搜索编号或名称", query);
            if (nextCategory != category || nextQuery != query) { category = nextCategory; query = nextQuery; page = 0; scroll = Vector2.zero; }
            var levels = categories.Where((c, i) => category == 0 || i == category - 1)
                .SelectMany(c => c.chapters ?? Array.Empty<LuoChapterDefinition>()).Where(c => c != null)
                .SelectMany(c => c.levels ?? Array.Empty<LuoLevelDefinition>()).Where(l => l != null &&
                    l.stableId != null && l.stableId.StartsWith("render.level.", StringComparison.Ordinal) &&
                    (l.displayNumber + " " + l.nameZh + " " + l.nameEn + " " + string.Join(" ", l.searchAliases ?? Array.Empty<string>()))
                    .IndexOf(query.Trim(), StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(l => l.sortOrder).ToArray();
            int pages = Mathf.Max(1, (levels.Length + PageSize - 1) / PageSize);
            page = Mathf.Clamp(page, 0, pages - 1);
            EditorGUILayout.LabelField($"{levels.Length} 关，已关联 {levels.Count(l => l.sceneAsset != null)} 个地图");
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(page == 0)) if (GUILayout.Button("上一页")) { page--; scroll = Vector2.zero; }
            GUILayout.Label($"{page + 1}/{pages}", GUILayout.Width(60));
            using (new EditorGUI.DisabledScope(page + 1 >= pages)) if (GUILayout.Button("下一页")) { page++; scroll = Vector2.zero; }
            EditorGUILayout.EndHorizontal();
            bool changed = false;
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var level in levels.Skip(page * PageSize).Take(PageSize))
            {
                EditorGUI.BeginChangeCheck();
                var scene = (SceneAsset)EditorGUILayout.ObjectField(level.displayNumber + "  " + level.GetName(false),
                    level.sceneAsset, typeof(SceneAsset), false);
                if (!EditorGUI.EndChangeCheck()) continue;
                Undo.RecordObject(catalog, "Assign render level map");
                level.sceneAsset = scene;
                changed = true;
            }
            EditorGUILayout.EndScrollView();
            if (changed)
            {
                LuoGameCatalogEditor.SyncScenes(catalog);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
            }
        }
    }
}
#endif
