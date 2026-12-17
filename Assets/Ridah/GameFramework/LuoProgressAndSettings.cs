using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using GameplayIngredients;
using GameOptionsUtility;
using RidahFPS.Controllers;

namespace LUO.GameFramework
{
    /// <summary>
    /// Applies rendering settings to the active URP asset in memory. The original
    /// values are restored on exit without replacing the active pipeline asset.
    /// </summary>
    internal static class LuoRuntimeRenderSettings
    {
        private sealed class PipelineValues
        {
            public float renderScale;
            public UpscalingFilterSelection upscalingFilter;
            public int msaaSamples;
        }

        private static readonly Dictionary<UniversalRenderPipelineAsset, PipelineValues> originals =
            new Dictionary<UniversalRenderPipelineAsset, PipelineValues>();

        private static UniversalRenderPipelineAsset ActivePipeline()
        {
            var qualityPipeline = QualitySettings.renderPipeline;
            return (qualityPipeline != null ? qualityPipeline : GraphicsSettings.defaultRenderPipeline)
                as UniversalRenderPipelineAsset;
        }

        public static bool Apply(int screenPercentage, int legacyUpscalingMethod, int msaaSamples)
        {
            var pipeline = ActivePipeline();
            if (pipeline == null) return false;

            if (!originals.ContainsKey(pipeline))
            {
                originals.Add(pipeline, new PipelineValues
                {
                    renderScale = pipeline.renderScale,
                    upscalingFilter = pipeline.upscalingFilter,
                    msaaSamples = pipeline.msaaSampleCount
                });
            }

            float scale = Mathf.Clamp(screenPercentage, 50, 100) / 100f;
            var filter = ResolveFilter(legacyUpscalingMethod);
            int samples = NormalizeMsaaSamples(msaaSamples);
            if (!Mathf.Approximately(pipeline.renderScale, scale)) pipeline.renderScale = scale;
            if (pipeline.upscalingFilter != filter) pipeline.upscalingFilter = filter;
            if (pipeline.msaaSampleCount != samples) pipeline.msaaSampleCount = samples;
            return true;
        }

        public static int GetOriginalMsaaSamples()
        {
            var pipeline = ActivePipeline();
            if (pipeline == null) return Mathf.Max(0, QualitySettings.antiAliasing);
            return originals.TryGetValue(pipeline, out var values) ? values.msaaSamples : pipeline.msaaSampleCount;
        }

        public static void Restore()
        {
            foreach (var pair in originals)
            {
                var pipeline = pair.Key;
                if (pipeline == null) continue;
                var values = pair.Value;
                if (!Mathf.Approximately(pipeline.renderScale, values.renderScale)) pipeline.renderScale = values.renderScale;
                if (pipeline.upscalingFilter != values.upscalingFilter) pipeline.upscalingFilter = values.upscalingFilter;
                if (pipeline.msaaSampleCount != values.msaaSamples) pipeline.msaaSampleCount = values.msaaSamples;
            }
            originals.Clear();
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void RegisterEditorCleanup()
        {
            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= Restore;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Restore;
        }

        private static void OnPlayModeStateChanged(UnityEditor.PlayModeStateChange state)
        {
            if (state == UnityEditor.PlayModeStateChange.ExitingPlayMode) Restore();
        }
#endif

        private static int NormalizeMsaaSamples(int samples)
        {
            if (samples >= 6) return 8;
            if (samples >= 3) return 4;
            if (samples >= 2) return 2;
            return 1;
        }

        private static UpscalingFilterSelection ResolveFilter(int legacyMethod)
        {
            switch (legacyMethod)
            {
                case 1: return UpscalingFilterSelection.FSR;
                case 2: return UpscalingFilterSelection.STP;
                case 3: return UpscalingFilterSelection.FSR;
                default: return UpscalingFilterSelection.Auto;
            }
        }
    }
    public enum LuoProgressStatus { InProgress, Completed }

    [Serializable]
    public sealed class LuoLevelProgress
    {
        public string levelId;
        public LuoProgressStatus status;
        public int attempts;
        public int checkpointUses;
        public float bestTimeSeconds = -1f;
        public float lastTimeSeconds = -1f;
        public long lastPlayedUtcTicks;
    }

    [Serializable]
    internal sealed class LuoProgressDocument
    {
        public int schemaVersion = 1;
        public string lastLevelId;
        public string currentCheckpointId;
        public bool legacyImported;
        public List<LuoLevelProgress> levels = new List<LuoLevelProgress>();
        public List<string> favorites = new List<string>();
        public List<string> recent = new List<string>();
    }

    public sealed class LuoProgressStore
    {
        public const int CurrentSchemaVersion = 1;
        private readonly string filePath;
        private LuoProgressDocument data = new LuoProgressDocument();

        public string LastError { get; private set; }
        public string LastLevelId => data.lastLevelId;
        public string CurrentCheckpointId => data.currentCheckpointId;
        public IReadOnlyList<string> Favorites => data.favorites;
        public IReadOnlyList<string> Recent => data.recent;
        public IReadOnlyList<LuoLevelProgress> AllLevels => data.levels;

        public LuoProgressStore(string path = null)
        {
            filePath = string.IsNullOrWhiteSpace(path)
                ? Path.Combine(Application.persistentDataPath, "LUO", "Progress.json")
                : path;
        }

        public void Load()
        {
            LastError = string.Empty;
            data = new LuoProgressDocument();
            if (!File.Exists(filePath)) return;
            try
            {
                var loaded = JsonUtility.FromJson<LuoProgressDocument>(File.ReadAllText(filePath));
                if (loaded == null) throw new InvalidDataException("Save document was empty.");
                if (loaded.schemaVersion > CurrentSchemaVersion)
                    throw new InvalidDataException($"Save version {loaded.schemaVersion} is newer than supported version {CurrentSchemaVersion}.");
                if (loaded.schemaVersion <= 0) loaded.schemaVersion = CurrentSchemaVersion;
                loaded.levels ??= new List<LuoLevelProgress>();
                loaded.favorites ??= new List<string>();
                loaded.recent ??= new List<string>();
                data = loaded;
            }
            catch (Exception exception)
            {
                LastError = "存档损坏或无法读取，已从空进度继续：" + exception.Message;
                TryPreserveCorruptFile();
                data = new LuoProgressDocument();
            }
        }

        public bool Save()
        {
            try
            {
                data.schemaVersion = CurrentSchemaVersion;
                string directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                string tempPath = filePath + ".tmp";
                string backupPath = filePath + ".bak";
                File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));
                if (File.Exists(filePath))
                {
                    try { File.Replace(tempPath, filePath, backupPath, true); }
                    catch (PlatformNotSupportedException)
                    {
                        File.Copy(filePath, backupPath, true);
                        File.Copy(tempPath, filePath, true);
                        File.Delete(tempPath);
                    }
                    catch (IOException)
                    {
                        File.Copy(filePath, backupPath, true);
                        File.Copy(tempPath, filePath, true);
                        File.Delete(tempPath);
                    }
                }
                else File.Move(tempPath, filePath);
                LastError = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                LastError = "存档无法写入：" + exception.Message;
                Debug.LogError("LUO progress save failed: " + exception);
                return false;
            }
        }

        public LuoLevelProgress GetLevel(string levelId)
        {
            return data.levels.FirstOrDefault(x => x != null && string.Equals(x.levelId, levelId, StringComparison.OrdinalIgnoreCase));
        }

        public bool IsContentComplete(string id)
        {
            return GetLevel(id)?.status == LuoProgressStatus.Completed ||
                   data.levels.Any(x => x != null && x.status == LuoProgressStatus.Completed &&
                       string.Equals(x.levelId, "legacy:" + id, StringComparison.OrdinalIgnoreCase));
        }

        public void MarkStarted(string levelId, bool preserveCheckpoint = false)
        {
            if (string.IsNullOrWhiteSpace(levelId)) return;
            data.lastLevelId = levelId;
            if (!preserveCheckpoint) data.currentCheckpointId = string.Empty;
            var entry = GetOrCreate(levelId);
            if (entry.status != LuoProgressStatus.Completed) entry.status = LuoProgressStatus.InProgress;
            entry.attempts++;
            entry.lastPlayedUtcTicks = DateTime.UtcNow.Ticks;
            data.recent.RemoveAll(x => string.Equals(x, levelId, StringComparison.OrdinalIgnoreCase));
            data.recent.Insert(0, levelId);
            if (data.recent.Count > 50) data.recent.RemoveRange(50, data.recent.Count - 50);
            Save();
        }

        public void SetLastLevel(string levelId)
        {
            data.lastLevelId = levelId ?? string.Empty;
            Save();
        }

        public void SetCheckpoint(string levelId, string checkpointId)
        {
            if (string.IsNullOrWhiteSpace(levelId) || string.IsNullOrWhiteSpace(checkpointId)) return;
            data.lastLevelId = levelId;
            data.currentCheckpointId = checkpointId;
            Save();
        }

        public void ClearCheckpoint(string levelId)
        {
            if (!string.IsNullOrWhiteSpace(levelId) &&
                !string.Equals(data.lastLevelId, levelId, StringComparison.OrdinalIgnoreCase)) return;
            data.currentCheckpointId = string.Empty;
            Save();
        }

        public void MarkCheckpointUsed(string levelId)
        {
            if (string.IsNullOrWhiteSpace(levelId)) return;
            GetOrCreate(levelId).checkpointUses++;
            Save();
        }

        public bool Complete(string levelId, float elapsedSeconds, bool recordBest)
        {
            if (string.IsNullOrWhiteSpace(levelId)) return false;
            var entry = GetOrCreate(levelId);
            bool firstCompletion = entry.status != LuoProgressStatus.Completed;
            entry.status = LuoProgressStatus.Completed;
            entry.lastTimeSeconds = Mathf.Max(0f, elapsedSeconds);
            entry.lastPlayedUtcTicks = DateTime.UtcNow.Ticks;
            if (recordBest && (entry.bestTimeSeconds < 0f || elapsedSeconds < entry.bestTimeSeconds))
                entry.bestTimeSeconds = Mathf.Max(0f, elapsedSeconds);
            data.lastLevelId = levelId;
            data.currentCheckpointId = string.Empty;
            Save();
            return firstCompletion;
        }

        public void MarkContentComplete(string contentId)
        {
            if (string.IsNullOrWhiteSpace(contentId)) return;
            GetOrCreate(contentId).status = LuoProgressStatus.Completed;
            Save();
        }

        public bool IsFavorite(string levelId) => data.favorites.Contains(levelId);

        public void ToggleFavorite(string levelId)
        {
            if (string.IsNullOrWhiteSpace(levelId)) return;
            if (!data.favorites.Remove(levelId)) data.favorites.Add(levelId);
            Save();
        }

        public void ImportLegacyUnlockedLevels(LuoGameCatalog catalog)
        {
            if (data.legacyImported) return;
            foreach (var legacy in Resources.FindObjectsOfTypeAll<UnlockedLevel>())
            {
                if (legacy == null || legacy.Level == null) continue;
                foreach (string oldId in legacy.Level)
                    ImportLegacyCompletion(oldId, catalog, false);
            }
            data.legacyImported = true;
            Save();
        }

        public void ImportLegacyCompletion(string legacyId, LuoGameCatalog catalog, bool save = true)
        {
            if (string.IsNullOrWhiteSpace(legacyId)) return;
            string stableId = null;
            if (catalog != null)
            {
                stableId = catalog.GetLevels().FirstOrDefault(level =>
                    string.Equals(level.stableId, legacyId, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(level.displayNumber, legacyId, StringComparison.OrdinalIgnoreCase) ||
                    (level.legacyCompletionNames ?? Array.Empty<string>()).Any(x => string.Equals(x, legacyId, StringComparison.OrdinalIgnoreCase)))?.stableId;
            }
            var entry = GetOrCreate(stableId ?? "legacy:" + legacyId.Trim());
            entry.status = LuoProgressStatus.Completed;
            if (save) Save();
        }

        public bool DeleteAll()
        {
            try
            {
                if (File.Exists(filePath)) File.Delete(filePath);
                if (File.Exists(filePath + ".bak")) File.Delete(filePath + ".bak");
                data = new LuoProgressDocument();
                LastError = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                LastError = "存档无法删除：" + exception.Message;
                return false;
            }
        }

        private LuoLevelProgress GetOrCreate(string levelId)
        {
            var entry = GetLevel(levelId);
            if (entry != null) return entry;
            entry = new LuoLevelProgress { levelId = levelId, status = LuoProgressStatus.InProgress };
            data.levels.Add(entry);
            return entry;
        }

        private void TryPreserveCorruptFile()
        {
            try
            {
                string destination = filePath + ".corrupt." + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + ".json";
                File.Copy(filePath, destination, false);
            }
            catch (Exception preserveException) { Debug.LogWarning("LUO could not preserve damaged progress save: " + preserveException.Message); }
        }
    }

    [Serializable]
    public sealed class LuoGlobalSettingsData
    {
        public int schemaVersion = 3;
        public int qualityLevel;
        public int resolutionWidth;
        public int resolutionHeight;
        public int fullscreenMode;
        public bool vSync = true;
        public int antiAliasing = 2;
        [Range(0.01f, 2f)] public float sensitivity = 0.3f;
        [Range(0f, 1f)] public float masterVolume = 1f;
        [Range(0f, 1f)] public float musicVolume = 1f;
        [Range(0f, 1f)] public float effectsVolume = 1f;
        public bool showSpeed = true;
        public bool showTimer = true;
        public bool showMovementData = true;
        public bool showTips = true;
        public bool showSubtitles = true;
        public bool autoSave = true;
        public bool reduceMotion;
        public bool highContrast;
        public bool english;
        public string bindingOverridesJson;
        public bool overrideShadowQuality;
        public int shadowQuality = 2;
        public bool overrideAmbientOcclusion;
        public bool ambientOcclusion;
        public bool overrideBloom;
        public bool bloom;

        // Values retained from the legacy Options panel. Fields shared by both menus
        // (quality, resolution, VSync, volumes, sensitivity and speed visibility)
        // continue to use the framework fields above.
        public int legacyTargetFrameRate = -1;
        public int legacyRefreshRate = 60;
        public int refreshRateNumerator;
        public int refreshRateDenominator;
        public bool anisotropicFiltering = true;
        [Range(0f, 1f)] public float speedFontSize = 0.5f;
        public bool autoBhop = true;
        public bool middleWheelJump;
        public int fpsKeyboardScheme;
        public int upsamplingMethod = 3;
        public int screenPercentage = 100;
        public int legacyAntiAliasing = 3;

        public static LuoGlobalSettingsData Defaults()
        {
            var refreshRateRatio = Screen.currentResolution.refreshRateRatio;
            int refreshRate = Mathf.RoundToInt((float)refreshRateRatio.value);
            return new LuoGlobalSettingsData
            {
                qualityLevel = QualitySettings.GetQualityLevel(),
                resolutionWidth = Screen.width,
                resolutionHeight = Screen.height,
                fullscreenMode = (int)Screen.fullScreenMode,
                vSync = QualitySettings.vSyncCount > 0,
                antiAliasing = GetCurrentMsaaSamples(),
                sensitivity = 0.3f,
                musicVolume = 1f,
                effectsVolume = 1f,
                legacyRefreshRate = Mathf.Max(1, refreshRate),
                refreshRateNumerator = (int)refreshRateRatio.numerator,
                refreshRateDenominator = (int)refreshRateRatio.denominator
            };
        }

        private static int GetCurrentMsaaSamples()
        {
            int samples = LuoRuntimeRenderSettings.GetOriginalMsaaSamples();
            return samples <= 1 ? 0 : samples;
        }
    }

    public sealed class LuoSettingsService
    {
        private const int CurrentSchemaVersion = 3;
        private const string StorageKey = "LUO.GameFramework.Settings.v3";
        private const string PreviousStorageKey = "LUO.GameFramework.Settings.v2";
        private const string LegacyStorageKey = "LUO.GameFramework.Settings.v1";
        public LuoGlobalSettingsData Global { get; private set; }
        public InputActionAsset RebindActions { get; private set; }
        private LuoLevelDefinition currentOverride;
        private bool hasDisplayPreview;
        private int previewWidth;
        private int previewHeight;
        private RefreshRate previewRefreshRate;
        private FullScreenMode previewFullscreenMode;

        public void Load()
        {
            Global = LuoGlobalSettingsData.Defaults();
            RebindActions = Resources.Load<InputActionAsset>("LuoPlayerActions");
            string json = PlayerPrefs.GetString(StorageKey, string.Empty);
            if (string.IsNullOrWhiteSpace(json)) json = PlayerPrefs.GetString(PreviousStorageKey, string.Empty);
            if (string.IsNullOrWhiteSpace(json)) json = PlayerPrefs.GetString(LegacyStorageKey, string.Empty);
            bool loadedCurrentSettings = false;
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    var loaded = JsonUtility.FromJson<LuoGlobalSettingsData>(json);
                    if (loaded != null && loaded.schemaVersion <= CurrentSchemaVersion)
                    {
                        int loadedSchemaVersion = loaded.schemaVersion;
                        if (loadedSchemaVersion <= 1)
                        {
                            loaded.showSubtitles = true;
                        }
                        Global = loaded;
                        loadedCurrentSettings = loadedSchemaVersion >= 3;
                        if (loadedCurrentSettings) LoadLegacyOnlyFields(Global);
                        else ImportLegacyPreferences(Global);
                    }
                }
                catch (Exception exception) { Debug.LogWarning("LUO settings were invalid; defaults are active. " + exception.Message); }
            }
            if (!loadedCurrentSettings && string.IsNullOrWhiteSpace(Global.bindingOverridesJson)) ImportLegacyPreferences(Global);
            EnsureRefreshRateChoice(Global);
            Global.schemaVersion = CurrentSchemaVersion;
            ApplyBindings(RebindActions);
            ApplyGlobalValues();
            if (string.IsNullOrWhiteSpace(Global.bindingOverridesJson))
            {
                string legacyBindings = PlayerPrefs.GetString("rebinds", string.Empty);
                if (!string.IsNullOrWhiteSpace(legacyBindings))
                {
                    Global.bindingOverridesJson = legacyBindings;
                    ApplyBindings(RebindActions);
                }
            }
        }

        public LuoGlobalSettingsData CloneGlobal() => JsonUtility.FromJson<LuoGlobalSettingsData>(JsonUtility.ToJson(Global));

        public void ApplyAndSave(LuoGlobalSettingsData edited)
        {
            if (edited == null) return;
            Global = edited;
            Global.schemaVersion = CurrentSchemaVersion;
            EnsureRefreshRateChoice(Global);
            Global.sensitivity = Mathf.Clamp(Global.sensitivity, 0.01f, 2f);
            Global.masterVolume = Mathf.Clamp01(Global.masterVolume);
            Global.musicVolume = Mathf.Clamp01(Global.musicVolume);
            Global.effectsVolume = Mathf.Clamp01(Global.effectsVolume);
            Global.antiAliasing = NormalizeMsaaSamples(Global.antiAliasing);
            Global.legacyTargetFrameRate = Mathf.Clamp(Global.legacyTargetFrameRate, -1, 1000);
            Global.legacyRefreshRate = Mathf.Clamp(Global.legacyRefreshRate, 1, 1000);
            Global.speedFontSize = Mathf.Clamp(Global.speedFontSize, 0.1f, 1f);
            Global.fpsKeyboardScheme = Mathf.Clamp(Global.fpsKeyboardScheme, 0, 2);
            Global.upsamplingMethod = Mathf.Clamp(Global.upsamplingMethod, 0, 4);
            Global.screenPercentage = Mathf.Clamp(Global.screenPercentage, 50, 100);
            Global.legacyAntiAliasing = Mathf.Clamp(Global.legacyAntiAliasing, 0, 3);
            Global.shadowQuality = Mathf.Clamp(Global.shadowQuality, 0, 2);
            PlayerPrefs.SetString(StorageKey, JsonUtility.ToJson(Global));
            PlayerPrefs.SetFloat(GraphicOption.Preferences.sensitivity, Global.sensitivity);
            PlayerPrefs.SetFloat(GraphicOption.Preferences.bgmVolume, Global.musicVolume);
            PlayerPrefs.SetFloat(GraphicOption.Preferences.shootVolume, Global.effectsVolume);
            PlayerPrefs.SetFloat(GraphicOption.Preferences.gameVolume, Global.masterVolume);
            PlayerPrefs.SetInt(GraphicOption.Preferences.displaySpeed, Global.showSpeed ? 1 : 0);
            SaveLegacyOnlyFields(Global);
            PlayerPrefs.SetInt(GraphicOption.Preferences.fullScreenMode, Global.fullscreenMode);
            PlayerPrefs.SetInt(GraphicOption.Preferences.vSync, Global.vSync ? 1 : 0);
            PlayerPrefs.SetInt(GraphicOption.Preferences.quality, Global.qualityLevel);
            PlayerPrefs.SetInt(GraphicOption.Preferences.resolutionWidth, Global.resolutionWidth);
            PlayerPrefs.SetInt(GraphicOption.Preferences.resolutionHeight, Global.resolutionHeight);
            PlayerPrefs.SetString("rebinds", Global.bindingOverridesJson ?? string.Empty);
            PlayerPrefs.Save();
            if (RebindActions != null)
            {
                RebindActions.RemoveAllBindingOverrides();
                if (!string.IsNullOrWhiteSpace(Global.bindingOverridesJson)) ApplyBindings(RebindActions);
            }
            ApplyGlobalValues();
            ApplyPlayerHud();
        }

        public bool PreviewDisplayResolution(LuoGlobalSettingsData edited)
        {
            if (edited == null) return false;
            CancelDisplayResolutionPreview();

            int width = Mathf.Max(1, edited.resolutionWidth);
            int height = Mathf.Max(1, edited.resolutionHeight);
            EnsureRefreshRateChoice(edited);
            RefreshRate refreshRate = GetRefreshRate(edited);
            var fullscreenMode = (FullScreenMode)Mathf.Clamp(edited.fullscreenMode, 0, 3);
            if (!IsSupportedDisplayMode(width, height, refreshRate, fullscreenMode)) return false;

            previewWidth = Screen.width;
            previewHeight = Screen.height;
            previewFullscreenMode = Screen.fullScreenMode;
            previewRefreshRate = Screen.currentResolution.refreshRateRatio;
            hasDisplayPreview = true;
            try
            {
                Screen.SetResolution(width, height, fullscreenMode, refreshRate);
                return true;
            }
            catch (Exception exception)
            {
                hasDisplayPreview = false;
                Debug.LogWarning("LUO could not preview the requested display mode. " + exception.Message);
                return false;
            }
        }

        public void CommitDisplayResolutionPreview()
        {
            hasDisplayPreview = false;
        }

        public void CancelDisplayResolutionPreview()
        {
            if (!hasDisplayPreview) return;
            hasDisplayPreview = false;
            try
            {
                Screen.SetResolution(previewWidth, previewHeight, previewFullscreenMode, previewRefreshRate);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("LUO could not restore the previous display mode after preview. " + exception.Message);
            }
        }

        private static bool IsSupportedDisplayMode(int width, int height, RefreshRate refreshRate, FullScreenMode fullscreenMode)
        {
            if (fullscreenMode == FullScreenMode.Windowed) return true;
            var supported = LuoDisplayModes.Get();
            if (supported.Length == 0) return true;
            return supported.Any(mode => mode.Width == width && mode.Height == height &&
                Math.Abs(mode.Hertz - refreshRate.value) < 0.01d);
        }

        private static RefreshRate GetRefreshRate(LuoGlobalSettingsData settings)
        {
            if (settings != null && settings.refreshRateNumerator > 0 && settings.refreshRateDenominator > 0)
            {
                return new RefreshRate
                {
                    numerator = (uint)settings.refreshRateNumerator,
                    denominator = (uint)settings.refreshRateDenominator
                };
            }

            return new RefreshRate
            {
                numerator = (uint)Mathf.Clamp(settings != null ? settings.legacyRefreshRate : 60, 1, 1000),
                denominator = 1
            };
        }

        private static void EnsureRefreshRateChoice(LuoGlobalSettingsData settings)
        {
            if (settings == null) return;
            if (settings.refreshRateNumerator > 0 && settings.refreshRateDenominator > 0)
            {
                settings.legacyRefreshRate = Mathf.Clamp(
                    Mathf.RoundToInt(settings.refreshRateNumerator / (float)settings.refreshRateDenominator), 1, 1000);
                return;
            }

            var supported = LuoDisplayModes.Get()
                .Where(mode => mode.Width == settings.resolutionWidth && mode.Height == settings.resolutionHeight)
                .OrderBy(mode => Math.Abs(mode.Hertz - settings.legacyRefreshRate))
                .FirstOrDefault();
            if (supported.Width > 0)
            {
                settings.refreshRateNumerator = supported.Numerator;
                settings.refreshRateDenominator = supported.Denominator;
                return;
            }

            var current = Screen.currentResolution.refreshRateRatio;
            if (current.numerator > 0 && current.denominator > 0)
            {
                settings.refreshRateNumerator = (int)current.numerator;
                settings.refreshRateDenominator = (int)current.denominator;
                return;
            }

            settings.refreshRateNumerator = Mathf.Clamp(settings.legacyRefreshRate, 1, 1000);
            settings.refreshRateDenominator = 1;
        }

        public void ResetToDefaults()
        {
            Global = LuoGlobalSettingsData.Defaults();
            ApplyGlobalValues();
        }

        public void ApplyLevelOverride(LuoLevelDefinition level)
        {
            currentOverride = level;
            ApplyGlobalValues();
            ApplyPlayerHud();
        }

        public void RestoreGlobalAfterLevel()
        {
            currentOverride = null;
            ApplyGlobalValues();
            ApplyPlayerHud();
        }

        public bool IsOverridden(string key)
        {
            if (currentOverride == null) return false;
            return key == "antiAliasing" && currentOverride.forceAntiAliasing;
        }

        public string OverrideMessage(bool english)
        {
            if (currentOverride == null || !currentOverride.forceAntiAliasing) return string.Empty;
            return english ? "This level forces anti-aliasing for the session." : "本关临时强制启用抗锯齿，离开后恢复全局值。";
        }

        public void ApplyPlayerHud()
        {
            bool showTimer = currentOverride != null && currentOverride.overrideTimerHud ? currentOverride.showTimerHud : Global.showTimer;
            bool showSpeed = currentOverride != null && currentOverride.overrideSpeedHud ? currentOverride.showSpeedHud : Global.showSpeed;
            bool showMovementData = Global.showMovementData && (currentOverride == null || currentOverride.showMovementData);
            PlayerPrefs.SetInt(GraphicOption.Preferences.displaySpeed, showSpeed ? 1 : 0);
            var profile = GokzProfile.Instance;
            if (profile != null)
            {
                profile.SetTimerText(showTimer);
                profile.SetSpeedText(showSpeed);
                profile.SetJumpstatsEnabled(showMovementData);
                profile.SetShowStrafeStats(showMovementData);
            }
        }

        public void ApplySessionHud(LuoLevelDefinition level, LuoLevelSessionOptions options)
        {
            if (level == null || options == null) { ApplyPlayerHud(); return; }
            bool showTimer = level.overrideTimerHud ? level.showTimerHud : options.showTimer;
            bool showSpeed = level.overrideSpeedHud ? level.showSpeedHud : options.showSpeed;
            bool showMovementData = level.overrideMovementDataHud ? level.showMovementData : options.showMovementData;
            PlayerPrefs.SetInt(GraphicOption.Preferences.displaySpeed, showSpeed ? 1 : 0);
            var profile = GokzProfile.Instance;
            if (profile == null) return;
            profile.SetTimerText(showTimer);
            profile.SetSpeedText(showSpeed);
            profile.SetJumpstatsEnabled(showMovementData);
            profile.SetShowStrafeStats(showMovementData);
        }

        public void ApplyBindings(PlayerInput input)
        {
            if (input == null || input.actions == null || string.IsNullOrWhiteSpace(Global?.bindingOverridesJson)) return;
            try { input.actions.LoadBindingOverridesFromJson(Global.bindingOverridesJson); }
            catch (Exception exception) { Debug.LogWarning("LUO key binding overrides could not be loaded: " + exception.Message); }
        }

        public void ApplyBindings(InputActionAsset actions)
        {
            if (actions == null || string.IsNullOrWhiteSpace(Global?.bindingOverridesJson)) return;
            try { actions.LoadBindingOverridesFromJson(Global.bindingOverridesJson); }
            catch (Exception exception) { Debug.LogWarning("LUO shared key binding overrides could not be loaded: " + exception.Message); }
        }

        private void ApplyGlobalValues()
        {
            if (Global == null) return;
            EnsureRefreshRateChoice(Global);
            if (Global.qualityLevel >= 0 && Global.qualityLevel < QualitySettings.names.Length &&
                QualitySettings.GetQualityLevel() != Global.qualityLevel)
            {
                LuoRuntimeGraphicsOverrides.BeforeQualityChange();
                QualitySettings.SetQualityLevel(Global.qualityLevel, true);
            }
            QualitySettings.vSyncCount = Global.vSync ? 1 : 0;
            QualitySettings.anisotropicFiltering = Global.anisotropicFiltering ? AnisotropicFiltering.Enable : AnisotropicFiltering.Disable;
            int effectiveMsaa = NormalizeMsaaSamples(
                currentOverride != null && currentOverride.forceAntiAliasing
                    ? currentOverride.forcedAntiAliasing
                    : Global.antiAliasing);
            QualitySettings.antiAliasing = effectiveMsaa == 1 ? 0 : effectiveMsaa;
            AudioListener.volume = Mathf.Clamp01(Global.masterVolume);
            PlayerPrefs.SetFloat(GraphicOption.Preferences.sensitivity, Global.sensitivity);
            PlayerPrefs.SetFloat(GraphicOption.Preferences.bgmVolume, Global.musicVolume);
            PlayerPrefs.SetFloat(GraphicOption.Preferences.shootVolume, Global.effectsVolume);
            PlayerPrefs.SetFloat(GraphicOption.Preferences.gameVolume, Global.masterVolume);
            PlayerPrefs.SetInt(GraphicOption.Preferences.displaySpeed, Global.showSpeed ? 1 : 0);
            var fullscreenMode = (FullScreenMode)Mathf.Clamp(Global.fullscreenMode, 0, 3);
            var requestedRefreshRate = GetRefreshRate(Global);
            var currentRefreshRate = Screen.currentResolution.refreshRateRatio;
            if (Global.resolutionWidth > 0 && Global.resolutionHeight > 0 &&
                (Screen.width != Global.resolutionWidth || Screen.height != Global.resolutionHeight || Screen.fullScreenMode != fullscreenMode ||
                 Math.Abs(currentRefreshRate.value - requestedRefreshRate.value) >= 0.01d))
                Screen.SetResolution(Global.resolutionWidth, Global.resolutionHeight, fullscreenMode, requestedRefreshRate);
            Application.targetFrameRate = Global.legacyTargetFrameRate;
            PlayerPrefs.SetInt(GameOptionsUtility.URP.URPCameraOption.Preferences.antialiasing, Global.legacyAntiAliasing);
            GameOptionsUtility.AA.AudioOption option = GameOption.Get<GameOptionsUtility.AA.AudioOption>();
            option?.Apply();
            var spaceshipOptions = GameOption.Get<SpaceshipOptions>();
            if (spaceshipOptions != null)
            {
                spaceshipOptions.screenPercentage = Global.screenPercentage;
                spaceshipOptions.upsamplingMethod = (SpaceshipOptions.UpsamplingMethod)Mathf.Clamp(Global.upsamplingMethod, 0, 4);
                spaceshipOptions.fpsKeyboardScheme = (SpaceshipOptions.FPSKeyboardScheme)Mathf.Clamp(Global.fpsKeyboardScheme, 0, 2);
                spaceshipOptions.ApplyKeyboardScheme();
            }
            GameOptionsUtility.URP.URPCameraOption.SetMSAAEnabled(effectiveMsaa > 1);
            GameOption.Get<GameOptionsUtility.URP.URPCameraOption>()?.Apply();
            LuoRuntimeGraphicsOverrides.Apply(Global);
            LuoRuntimeRenderSettings.Apply(Global.screenPercentage, Global.upsamplingMethod, effectiveMsaa);
            if (Manager.TryGet<SubtitleManager>(out var subtitleManager))
            {
                subtitleManager.SubtitlesEnabled = Global.showSubtitles;
                if (!Global.showSubtitles) subtitleManager.StopSubtitles();
            }
            ApplyPlayerHud();
        }

        private static void ImportLegacyPreferences(LuoGlobalSettingsData settings)
        {
            if (settings == null) return;
            settings.qualityLevel = PlayerPrefs.GetInt(GraphicOption.Preferences.quality, settings.qualityLevel);
            settings.resolutionWidth = PlayerPrefs.GetInt(GraphicOption.Preferences.resolutionWidth, settings.resolutionWidth);
            settings.resolutionHeight = PlayerPrefs.GetInt(GraphicOption.Preferences.resolutionHeight, settings.resolutionHeight);
            settings.fullscreenMode = PlayerPrefs.GetInt(GraphicOption.Preferences.fullScreenMode, settings.fullscreenMode);
            settings.vSync = PlayerPrefs.GetInt(GraphicOption.Preferences.vSync, settings.vSync ? 1 : 0) != 0;
            settings.sensitivity = PlayerPrefs.GetFloat(GraphicOption.Preferences.sensitivity, settings.sensitivity);
            settings.masterVolume = PlayerPrefs.GetFloat(GraphicOption.Preferences.gameVolume, settings.masterVolume);
            settings.musicVolume = PlayerPrefs.GetFloat(GraphicOption.Preferences.bgmVolume, settings.musicVolume);
            settings.effectsVolume = PlayerPrefs.GetFloat(GraphicOption.Preferences.shootVolume, settings.effectsVolume);
            settings.showSpeed = PlayerPrefs.GetInt(GraphicOption.Preferences.displaySpeed, settings.showSpeed ? 1 : 0) != 0;
            settings.legacyTargetFrameRate = PlayerPrefs.GetInt(GraphicOption.Preferences.targetFrameRate, settings.legacyTargetFrameRate == 0 ? -1 : settings.legacyTargetFrameRate);
            settings.legacyRefreshRate = PlayerPrefs.GetInt(GraphicOption.Preferences.refreshRate, settings.legacyRefreshRate <= 0 ? Mathf.Max(1, Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value)) : settings.legacyRefreshRate);
            settings.anisotropicFiltering = PlayerPrefs.GetInt(GraphicOption.Preferences.anisotropicFiltering, 1) != 0;
            settings.speedFontSize = PlayerPrefs.GetFloat(GraphicOption.Preferences.speedFontSize, settings.speedFontSize <= 0f ? 0.5f : settings.speedFontSize);
            settings.autoBhop = PlayerPrefs.GetInt(GraphicOption.Preferences.autoBhop, 1) != 0;
            settings.middleWheelJump = PlayerPrefs.GetInt(GraphicOption.Preferences.middleWheelJump, settings.middleWheelJump ? 1 : 0) != 0;
            settings.fpsKeyboardScheme = PlayerPrefs.GetInt(SpaceshipOptions.Preferences.keyboardScheme, settings.fpsKeyboardScheme);
            settings.upsamplingMethod = PlayerPrefs.GetInt(SpaceshipOptions.Preferences.upsamplingMethod, PlayerPrefs.HasKey(SpaceshipOptions.Preferences.upsamplingMethod) ? settings.upsamplingMethod : 3);
            settings.screenPercentage = PlayerPrefs.GetInt(SpaceshipOptions.Preferences.screenPercentage, settings.screenPercentage <= 0 ? 100 : settings.screenPercentage);
            settings.legacyAntiAliasing = PlayerPrefs.GetInt(GameOptionsUtility.URP.URPCameraOption.Preferences.antialiasing, 3);
        }

        private static int NormalizeMsaaSamples(int samples)
        {
            if (samples <= 0) return 0;
            if (samples >= 6) return 8;
            if (samples >= 3) return 4;
            return 2;
        }

        private static void LoadLegacyOnlyFields(LuoGlobalSettingsData settings)
        {
            if (settings == null) return;
            settings.legacyTargetFrameRate = PlayerPrefs.GetInt(GraphicOption.Preferences.targetFrameRate, settings.legacyTargetFrameRate == 0 ? -1 : settings.legacyTargetFrameRate);
            settings.legacyRefreshRate = PlayerPrefs.GetInt(GraphicOption.Preferences.refreshRate, settings.legacyRefreshRate <= 0 ? Mathf.Max(1, Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value)) : settings.legacyRefreshRate);
            settings.anisotropicFiltering = PlayerPrefs.GetInt(GraphicOption.Preferences.anisotropicFiltering, settings.anisotropicFiltering ? 1 : 0) != 0;
            settings.speedFontSize = PlayerPrefs.GetFloat(GraphicOption.Preferences.speedFontSize, settings.speedFontSize <= 0f ? 0.5f : settings.speedFontSize);
            settings.autoBhop = PlayerPrefs.GetInt(GraphicOption.Preferences.autoBhop, settings.autoBhop ? 1 : 0) != 0;
            settings.middleWheelJump = PlayerPrefs.GetInt(GraphicOption.Preferences.middleWheelJump, settings.middleWheelJump ? 1 : 0) != 0;
            settings.fpsKeyboardScheme = PlayerPrefs.GetInt(SpaceshipOptions.Preferences.keyboardScheme, settings.fpsKeyboardScheme);
            settings.upsamplingMethod = PlayerPrefs.GetInt(SpaceshipOptions.Preferences.upsamplingMethod, settings.upsamplingMethod == 0 ? 3 : settings.upsamplingMethod);
            settings.screenPercentage = PlayerPrefs.GetInt(SpaceshipOptions.Preferences.screenPercentage, settings.screenPercentage <= 0 ? 100 : settings.screenPercentage);
            settings.legacyAntiAliasing = PlayerPrefs.GetInt(GameOptionsUtility.URP.URPCameraOption.Preferences.antialiasing, settings.legacyAntiAliasing);
        }

        private static void SaveLegacyOnlyFields(LuoGlobalSettingsData settings)
        {
            PlayerPrefs.SetInt(GraphicOption.Preferences.targetFrameRate, settings.legacyTargetFrameRate);
            PlayerPrefs.SetInt(GraphicOption.Preferences.refreshRate, settings.legacyRefreshRate);
            PlayerPrefs.SetInt(GraphicOption.Preferences.anisotropicFiltering, settings.anisotropicFiltering ? 1 : 0);
            PlayerPrefs.SetFloat(GraphicOption.Preferences.speedFontSize, settings.speedFontSize);
            PlayerPrefs.SetInt(GraphicOption.Preferences.autoBhop, settings.autoBhop ? 1 : 0);
            PlayerPrefs.SetInt(GraphicOption.Preferences.middleWheelJump, settings.middleWheelJump ? 1 : 0);
            PlayerPrefs.SetInt(SpaceshipOptions.Preferences.keyboardScheme, settings.fpsKeyboardScheme);
            PlayerPrefs.SetInt(SpaceshipOptions.Preferences.upsamplingMethod, settings.upsamplingMethod);
            PlayerPrefs.SetInt(SpaceshipOptions.Preferences.screenPercentage, settings.screenPercentage);
            PlayerPrefs.SetInt(GameOptionsUtility.URP.URPCameraOption.Preferences.antialiasing, settings.legacyAntiAliasing);
        }
    }
}
