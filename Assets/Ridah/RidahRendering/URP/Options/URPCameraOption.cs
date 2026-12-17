using System.Collections.Generic;
using GameplayIngredients;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GameOptionsUtility.URP
{
    public class URPCameraOption : GameOption
    {
        public class Preferences
        {
            public const string prefix = GameOptions.Preferences.prefix + "URP.";
            public const string antialiasing = prefix + "AntiAliasing";
        }

        static List<UniversalAdditionalCameraData> s_Cameras;
        private static bool s_AllowMSAA = true;

        public AntialiasingMode antiAliasing
        {
            get { return (AntialiasingMode)PlayerPrefs.GetInt(Preferences.antialiasing, (int)AntialiasingMode.TemporalAntiAliasing); }
            set { PlayerPrefs.SetInt(Preferences.antialiasing, (int)value); }
        }


        public static void AddCamera(UniversalAdditionalCameraData camera)
        {
            if (s_Cameras == null)
                s_Cameras = new List<UniversalAdditionalCameraData>();

            if (!s_Cameras.Contains(camera))
                s_Cameras.Add(camera);

            if (camera != null)
            {
                var unityCamera = camera.GetComponent<Camera>();
                if (unityCamera != null) unityCamera.allowMSAA = s_AllowMSAA;
            }

            Get<URPCameraOption>().Apply();
        }

        public static void SetMSAAEnabled(bool enabled)
        {
            s_AllowMSAA = enabled;
            if (s_Cameras == null) return;
            for (int i = s_Cameras.Count - 1; i >= 0; i--)
            {
                var camera = s_Cameras[i];
                if (camera == null)
                {
                    s_Cameras.RemoveAt(i);
                    continue;
                }
                var unityCamera = camera.GetComponent<Camera>();
                if (unityCamera != null) unityCamera.allowMSAA = enabled;
            }

            if (Manager.TryGet<VirtualCameraManager>(out var virtualCameraManager))
            {
                var gameCamera = virtualCameraManager.GetComponent<Camera>();
                if (gameCamera != null) gameCamera.allowMSAA = enabled;
            }
        }

        public static void RemoveCamera(UniversalAdditionalCameraData camera)
        {
            if (s_Cameras == null)
                s_Cameras = new List<UniversalAdditionalCameraData>();

            if (s_Cameras.Contains(camera))
                s_Cameras.Remove(camera);
        }

        public override void Apply()
        {
            if (s_Cameras == null)
                return;

            foreach (var camera in s_Cameras)
            {
                camera.antialiasing = antiAliasing;
            }
        }
    }
}
