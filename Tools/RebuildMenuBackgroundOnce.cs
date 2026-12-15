using System;
using UnityEditor;
using UnityEngine;
using LUO.GameFramework.Editor;

namespace LUO.EditorTools
{
    public static class RebuildMenuBackgroundOnce
    {
        public static string Main()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play Mode before rebuilding the menu background.");

            const string scenePath = "Assets/Ridah/GameFramework/UI/Menu/Art/MenuBackground.unity";
            const string importedAssetsPath = "Assets/Ridah/GameFramework/UI/Menu/Art/LegacySource";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null && !AssetDatabase.DeleteAsset(scenePath))
                throw new InvalidOperationException("Could not remove the incomplete generated scene at " + scenePath);
            if (AssetDatabase.IsValidFolder(importedAssetsPath) && !AssetDatabase.DeleteAsset(importedAssetsPath))
                throw new InvalidOperationException("Could not remove generated dependency copies at " + importedAssetsPath);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            return MenuPrefabBuilder.CreateBackgroundScene();
        }
    }
}
