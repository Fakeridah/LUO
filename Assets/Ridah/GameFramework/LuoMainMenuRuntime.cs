using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LUO.GameFramework
{
    public sealed class LuoMainMenuRuntime : MonoBehaviour
    {
        private const string MenuBackgroundScene = "Assets/Ridah/GameFramework/UI/Menu/Art/MenuBackground.unity";

        private void Start()
        {
            var services = LuoGameServices.Ensure();
            services.SetCatalog(Resources.Load<LuoGameCatalog>("LuoGameCatalog"));
            if (services.State != LuoGameState.Loading) services.UI.ShowMainMenu();
            StartCoroutine(EnsureBackgroundLoaded());
        }

        private IEnumerator EnsureBackgroundLoaded()
        {
            var loaded = SceneManager.GetSceneByPath(MenuBackgroundScene);
            if (loaded.IsValid() && loaded.isLoaded) yield break;
            if (!Application.CanStreamedLevelBeLoaded(MenuBackgroundScene))
            {
                Debug.LogWarning("LUO legacy menu background is not in Build Settings: " + MenuBackgroundScene);
                yield break;
            }
            var operation = SceneManager.LoadSceneAsync(MenuBackgroundScene, LoadSceneMode.Additive);
            if (operation == null)
            {
                Debug.LogWarning("Unity did not start the additive menu background load: " + MenuBackgroundScene);
                yield break;
            }
            while (!operation.isDone) yield return null;
        }
    }
}
