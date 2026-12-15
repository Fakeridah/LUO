using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using LUO.GameFramework.Editor;

namespace LUO.EditorTools
{
    public static class RegenerateMenuPrefabsOnce
    {
        public static string Main()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play Mode before rebuilding menu prefabs.");

            var type = typeof(MenuPrefabBuilder);
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
            type.GetMethod("BuildLevelCard", flags).Invoke(null, null);
            var buildPage = type.GetMethod("BuildPagePrefab", flags);
            BuildPage(type, buildPage, "Assets/Ridah/GameFramework/UI/Menu/Prefabs/HomeView.prefab", "HomeView", "CreateHomePage", flags);
            BuildPage(type, buildPage, "Assets/Ridah/GameFramework/UI/Menu/Prefabs/ChapterBrowserView.prefab", "ChapterBrowserView", "CreateChapterPage", flags);
            BuildPage(type, buildPage, "Assets/Ridah/GameFramework/UI/Menu/Prefabs/SettingsView.prefab", "SettingsView", "CreateSettingsPage", flags);
            type.GetMethod("BuildSettingsRow", flags).Invoke(null, null);
            type.GetMethod("BuildShell", flags).Invoke(null, null);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Rebuilt editable menu prefabs from the current builder while overwriting the existing prefab assets in place.";
        }

        private static void BuildPage(Type builderType, MethodInfo buildPage, string path, string name, string factory, BindingFlags flags)
        {
            var factoryMethod = builderType.GetMethod(factory, flags);
            var create = (Func<GameObject>)Delegate.CreateDelegate(typeof(Func<GameObject>), factoryMethod);
            buildPage.Invoke(null, new object[] { path, name, create });
        }
    }
}
