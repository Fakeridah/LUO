using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LUO.GameFramework
{
    public sealed class LuoMainMenuRuntime : MonoBehaviour
    {
        private const string MenuBackgroundScene = "Assets/Ridah/GameFramework/UI/Menu/Art/MenuBackground.unity";

        private void Awake()
        {
            if (HasApprovedArtwork()) CreateMenuCamera();
            else EnsureBackgroundLoaded();
        }

        private static bool HasApprovedArtwork()
        {
            var shell = Resources.Load<GameObject>("Menu/LuoMenuShell");
            var view = shell != null ? shell.GetComponentInChildren<LuoApprovedMenuView>(true) : null;
            var artwork = view != null ? view.transform.Find("Stage/HomeArtwork")?.GetComponent<RawImage>() : null;
            return artwork != null && artwork.texture != null;
        }

        private void CreateMenuCamera()
        {
            var background = SceneManager.GetSceneByPath(MenuBackgroundScene);
            if (background.IsValid() && background.isLoaded) return;
            var root = new GameObject("LUO Menu Camera");
            root.SetActive(false);
            SceneManager.MoveGameObjectToScene(root, gameObject.scene);
            root.transform.SetParent(transform, false);
            root.tag = "MainCamera";
            var camera = root.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.cullingMask = 0;
            camera.useOcclusionCulling = false;
            var data = root.AddComponent<UniversalAdditionalCameraData>();
            data.renderShadows = false;
            data.renderPostProcessing = true;
            root.AddComponent<AudioListener>();
            root.AddComponent<GameOptionsUtility.URP.URPGameOptionsManagedCamera>();
            root.SetActive(true);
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
