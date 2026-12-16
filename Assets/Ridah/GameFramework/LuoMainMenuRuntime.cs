using UnityEngine;
using UnityEngine.SceneManagement;

namespace LUO.GameFramework
{
    public sealed class LuoMainMenuRuntime : MonoBehaviour
    {
        private const string MenuBackgroundScene = "Assets/Ridah/GameFramework/UI/Menu/Art/MenuBackground.unity";

        private void Awake()
        {
            EnsureBackgroundLoaded();
        }

        private void Start()
        {
            var services = LuoGameServices.Ensure();
            services.SetCatalog(Resources.Load<LuoGameCatalog>("LuoGameCatalog"));
            if (services.State != LuoGameState.Loading) services.UI.ShowMainMenu();
        }

        private static void EnsureBackgroundLoaded()
        {
            var loaded = SceneManager.GetSceneByPath(MenuBackgroundScene);
            if (loaded.IsValid() && loaded.isLoaded) return;
            if (!Application.CanStreamedLevelBeLoaded(MenuBackgroundScene))
            {
                Debug.LogWarning("LUO legacy menu background is not in Build Settings: " + MenuBackgroundScene);
                return;
            }
            try
            {
                // Load before the first audio frame so the background camera's AudioListener
                // is active as soon as the menu starts.
                SceneManager.LoadScene(MenuBackgroundScene, LoadSceneMode.Additive);
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("Unity could not load the additive menu background: " + MenuBackgroundScene + "\n" + exception.Message);
            }
        }
    }
}
