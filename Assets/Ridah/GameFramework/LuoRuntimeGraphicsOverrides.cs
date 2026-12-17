using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LUO.GameFramework
{
    // Owns temporary rendering objects. Project pipeline, renderer and volume assets remain untouched.
    internal static class LuoRuntimeGraphicsOverrides
    {
        private static UniversalRenderPipelineAsset pipeline;
        private static UniversalRenderPipelineAsset source;
        private static RenderPipelineAsset previousQualityPipeline;
        private static readonly List<Object> owned = new List<Object>();
        private static Volume volume;
        private static VolumeProfile profile;
        private static Bloom bloom;
        private static Camera bloomCamera;
        private static bool bloomEnabled;

        private static UniversalRenderPipelineAsset SourcePipeline()
        {
            var current = (QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline :
                GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
            return current == pipeline && source != null ? source : current;
        }

        public static bool TryGetShadowResolution(out int resolution)
        {
            var p = SourcePipeline();
            resolution = p != null ? p.mainLightShadowmapResolution : 0;
            return p != null;
        }

        public static bool TryGetAmbientOcclusion(out bool enabled)
        {
            enabled = false;
            var p = SourcePipeline();
            if (p == null) return false;
            foreach (var renderer in p.rendererDataList)
            {
                if (renderer == null) continue;
                foreach (var feature in renderer.rendererFeatures)
                {
                    if (feature == null || !feature.GetType().Name.Contains("AmbientOcclusion")) continue;
                    enabled |= feature.isActive;
                    return true;
                }
            }
            return false;
        }

        public static bool TryGetBloom(out bool enabled)
        {
            enabled = false;
            var camera = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            var data = camera != null ? camera.GetComponent<UniversalAdditionalCameraData>() : null;
            if (SourcePipeline() == null || data == null || !data.renderPostProcessing) return false;
            enabled = GetBaseBloomIntensity(camera, data) > 0;
            return true;
        }

        private static float GetBaseBloomIntensity(Camera camera, UniversalAdditionalCameraData data)
        {
            float weight = volume != null ? volume.weight : 0;
            var stack = VolumeManager.instance.CreateStack();
            try
            {
                if (volume != null) volume.weight = 0;
                VolumeManager.instance.Update(stack, data.volumeTrigger != null ? data.volumeTrigger : camera.transform, data.volumeLayerMask);
                var value = stack.GetComponent<Bloom>();
                return value != null && value.IsActive() ? value.intensity.value : 0;
            }
            finally
            {
                if (volume != null) volume.weight = weight;
                VolumeManager.instance.DestroyStack(stack);
            }
        }

        public static void Apply(LuoGlobalSettingsData settings)
        {
            if (settings == null) return;
            if (settings.overrideShadowQuality || settings.overrideAmbientOcclusion)
            {
                if (EnsurePipeline())
                {
                    pipeline.mainLightShadowmapResolution = settings.overrideShadowQuality
                        ? ShadowResolution(settings.shadowQuality) : source.mainLightShadowmapResolution;
                    pipeline.additionalLightsShadowmapResolution = settings.overrideShadowQuality
                        ? ShadowResolution(settings.shadowQuality) : source.additionalLightsShadowmapResolution;
                    var renderers = pipeline.rendererDataList;
                    for (int r = 0; r < renderers.Length; r++)
                    {
                        var renderer = renderers[r];
                        if (renderer == null) continue;
                        for (int f = 0; f < renderer.rendererFeatures.Count; f++)
                        {
                            var feature = renderer.rendererFeatures[f];
                            if (feature == null || !feature.GetType().Name.Contains("AmbientOcclusion")) continue;
                            if (settings.overrideAmbientOcclusion) feature.SetActive(settings.ambientOcclusion);
                            else
                            {
                                var original = source.rendererDataList[r].rendererFeatures[f];
                                if (original != null) feature.SetActive(original.isActive);
                            }
                        }
                    }
                }
            }
            else RestorePipeline();

            if (settings.overrideBloom)
            {
                EnsureBloom();
                bloomEnabled = settings.bloom;
                bloomCamera = null;
                var camera = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
                UpdateBloom(camera);
            }
            else RestoreBloom();
        }

        private static int ShadowResolution(int quality) => quality <= 0 ? 1024 : quality == 1 ? 2048 : 4096;

        public static bool DiffersFromCurrentPreset(LuoGlobalSettingsData settings)
        {
            // Other quality levels cannot be inspected without switching the active pipeline.
            if (settings == null || settings.qualityLevel != QualitySettings.GetQualityLevel()) return false;
            if (settings.overrideShadowQuality && TryGetShadowResolution(out int shadow) && shadow != ShadowResolution(settings.shadowQuality)) return true;
            if (settings.overrideAmbientOcclusion && TryGetAmbientOcclusion(out bool ao) && ao != settings.ambientOcclusion) return true;
            if (settings.overrideBloom && TryGetBloom(out bool bloom) && bloom != settings.bloom) return true;
            return false;
        }

        private static bool EnsurePipeline()
        {
            if (pipeline != null && QualitySettings.renderPipeline == pipeline) return true;
            RestorePipeline();
            var original = SourcePipeline();
            if (original == null) return false;
            previousQualityPipeline = QualitySettings.renderPipeline;
            try
            {
                source = original;
                pipeline = Object.Instantiate(original);
                pipeline.name = original.name + " (LUO runtime)";
                pipeline.hideFlags = HideFlags.HideAndDontSave;
                owned.Add(pipeline);
                var field = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (field == null) throw new InvalidOperationException("URP renderer list unavailable.");
                var originals = (ScriptableRendererData[])field.GetValue(original);
                var copies = new ScriptableRendererData[originals.Length];
                for (int i = 0; i < originals.Length; i++)
                {
                    if (originals[i] == null) continue;
                    copies[i] = Object.Instantiate(originals[i]);
                    copies[i].hideFlags = HideFlags.HideAndDontSave;
                    owned.Add(copies[i]);
                    if (ReferenceEquals(copies[i].rendererFeatures, originals[i].rendererFeatures))
                        throw new InvalidOperationException("URP renderer feature list was shared.");
                    for (int j = 0; j < copies[i].rendererFeatures.Count; j++)
                    {
                        var feature = originals[i].rendererFeatures[j];
                        if (feature == null) continue;
                        var copy = Object.Instantiate(feature);
                        copy.hideFlags = HideFlags.HideAndDontSave;
                        owned.Add(copy);
                        copies[i].rendererFeatures[j] = copy;
                    }
                    copies[i].SetDirty();
                }
                field.SetValue(pipeline, copies);
                QualitySettings.renderPipeline = pipeline;
                return true;
            }
            catch (Exception e)
            {
                RestorePipeline();
                Debug.LogWarning("LUO could not create runtime graphics overrides: " + e.Message);
                return false;
            }
        }

        private static void EnsureBloom()
        {
            if (volume != null) return;
            var root = new GameObject("LUO Runtime Bloom");
            root.hideFlags = HideFlags.HideAndDontSave;
            Object.DontDestroyOnLoad(root);
            volume = root.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10000;
            volume.weight = 0;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.hideFlags = HideFlags.HideAndDontSave;
            bloom = profile.Add<Bloom>(false);
            bloom.hideFlags = HideFlags.HideAndDontSave;
            bloom.intensity.overrideState = true;
            volume.sharedProfile = profile;
            RenderPipelineManager.beginCameraRendering += OnCameraRendering;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => bloomCamera = null;
        private static void OnCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera != bloomCamera) UpdateBloom(camera);
        }

        private static void UpdateBloom(Camera camera)
        {
            if (volume == null) return;
            var data = camera != null ? camera.GetComponent<UniversalAdditionalCameraData>() : null;
            if (data == null || data.volumeLayerMask.value == 0)
            {
                volume.weight = 0;
                return;
            }
            int layer = 0;
            while (layer < 31 && (data.volumeLayerMask.value & (1 << layer)) == 0) layer++;
            volume.gameObject.layer = layer;
            float baseline = bloomEnabled ? GetBaseBloomIntensity(camera, data) : 0;
            bloom.intensity.value = bloomEnabled ? (baseline > 0 ? baseline : 1f) : 0;
            volume.weight = 1;
            bloomCamera = camera;
        }

        private static void Release(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }

        private static void RestorePipeline()
        {
            if (pipeline != null && QualitySettings.renderPipeline == pipeline)
                QualitySettings.renderPipeline = previousQualityPipeline;
            pipeline = null;
            source = null;
            previousQualityPipeline = null;
            foreach (var item in owned) Release(item);
            owned.Clear();
        }

        private static void RestoreBloom()
        {
            RenderPipelineManager.beginCameraRendering -= OnCameraRendering;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (volume != null) Release(volume.gameObject);
            if (profile != null)
                foreach (var component in profile.components) Release(component);
            Release(profile);
            volume = null;
            profile = null;
            bloom = null;
            bloomCamera = null;
        }

        public static void Restore()
        {
            RestoreBloom();
            RestorePipeline();
        }

        public static void BeforeQualityChange() => RestorePipeline();

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void RegisterCleanup()
        {
            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= Restore;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Restore;
        }

        private static void OnPlayModeChanged(UnityEditor.PlayModeStateChange state)
        {
            if (state == UnityEditor.PlayModeStateChange.ExitingPlayMode) Restore();
        }
#endif
    }
}
