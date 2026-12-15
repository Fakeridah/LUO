using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace LUO.EditorTools
{
    public static class RestoreGeneratedMainMenuScene
    {
        public static string Main()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play Mode before restoring the generated main menu scene.");

            const string backup = "Temp/restore/menu-integration-20261215/Assets_Ridah_GameFramework_Scenes_MainMenu.unity";
            const string target = "Assets/Ridah/GameFramework/Scenes/MainMenu.unity";
            if (!File.Exists(backup)) throw new FileNotFoundException("Pre-implementation scene backup was not found.", backup);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            File.Copy(backup, target, true);
            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceUpdate);
            EditorSceneManager.OpenScene(target, OpenSceneMode.Single);
            return "Restored the generated main menu scene from its pre-validation backup while retaining its existing .meta GUID.";
        }
    }
}
