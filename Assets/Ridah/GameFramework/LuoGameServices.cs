using System;
using System.Collections;
using System.Linq;
using GameplayIngredients;
using GameplayIngredients.Actions;
using GameplayIngredients.LevelStreaming;
using RidahFPS.Controllers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LUO.GameFramework
{
    public enum LuoGameState { Bootstrapping, MainMenu, Loading, Playing, Paused, Results, Error, Exiting }

    [Serializable]
    public sealed class LuoLevelSessionOptions
    {
        public LuoPlayMode playMode = LuoPlayMode.Standard;
        public string startPointId = "start";
        public bool showTimer = true;
        public bool showSpeed = true;
        public bool showMovementData = true;
        public bool showTips = true;
        public bool autoSave = true;
        public bool overrideTimerSetting;
        public bool overrideSpeedSetting;
        public bool overrideMovementDataSetting;
        public bool overrideTipsSetting;
        public bool overrideAutoSaveSetting;

        public static LuoLevelSessionOptions From(LuoGlobalSettingsData settings, LuoLevelDefinition level)
        {
            return new LuoLevelSessionOptions
            {
                playMode = LuoPlayMode.Standard,
                startPointId = level != null && !string.IsNullOrWhiteSpace(level.startPointId) ? level.startPointId : "start",
                showTimer = settings == null || settings.showTimer,
                showSpeed = settings == null || settings.showSpeed,
                showMovementData = level != null && level.overrideMovementDataHud ? level.showMovementData : settings == null || settings.showMovementData,
                showTips = level != null && level.overrideTips ? level.showTips : settings == null || settings.showTips,
                autoSave = settings == null || settings.autoSave
            };
        }
    }

    public sealed class LuoGameServices : MonoBehaviour
    {
        public static LuoGameServices Instance { get; private set; }

        [SerializeField] private LuoGameCatalog catalog;
        [SerializeField] private LuoAtlasCatalog atlasCatalog;
        [SerializeField] private bool bootstrapOnStart;
        [SerializeField] private string firstMenuScene = "Assets/Ridah/GameFramework/Scenes/MainMenu.unity";
        private LuoGameUI ui;
        private LuoSceneTransitionAction transitionAction;
        private LuoGameState transitionResultState;
        private string transitionTargetPath;
        private string failedTargetPath;
        private string activeContentPath;
        private LuoLevelDefinition currentLevel;
        private LuoLevelRuntime currentLevelRuntime;
        private GokzRuntime subscribedRuntime;
        private PlayerInput playerInput;
        private float previousTimeScale = 1f;
        private float fallbackRunStartTime;
        private bool completionCommitted;
        private bool continuing;
        private bool showChaptersAfterMenu;
        private bool gameplayInputBlocked;
        private bool externalInputContextActive;
        private bool playerInputWasActive;
        private bool playerFeaturesWasEnabled;
        private bool checkpointMenuWasVisible;
        private bool playerResetWasEnabled;
        private bool bootstrapSceneLoadPending;
        private GokzPlayerFeatures blockedPlayerFeatures;
        private GokzHud blockedHud;
        private LZM blockedPlayer;
        private LuoLevelSessionOptions sessionOptions = new LuoLevelSessionOptions();

        public LuoGameCatalog Catalog => catalog;
        public LuoAtlasCatalog AtlasCatalog => atlasCatalog;
        public LuoAtlasEntryStateStore AtlasEntryState { get; private set; }
        public LuoProgressStore Progress { get; private set; }
        public LuoSettingsService Settings { get; private set; }
        public LuoGameState State { get; private set; } = LuoGameState.Bootstrapping;
        public LuoLevelDefinition CurrentLevel => currentLevel;
        public string ActiveContentPath => activeContentPath;
        public LuoGameUI UI => ui;
        public LuoLevelSessionOptions SessionOptions => sessionOptions;
        public bool IsTransitioning => State == LuoGameState.Loading;
        public bool HasExternalInputContext => ConsoleUtility.Console.IsVisible ||
            (HeneGames.DialogueSystem.DialogueUI.instance != null && HeneGames.DialogueSystem.DialogueUI.instance.currentDialogueManager != null) ||
            (HeneGames.DialogueSystem.SpeakSelfUI.instance != null && HeneGames.DialogueSystem.SpeakSelfUI.instance.currentDialogueManager != null);
        public event Action<LuoGameState> StateChanged;
        public event Action<LuoLevelDefinition> LevelChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            catalog ??= Resources.Load<LuoGameCatalog>("LuoGameCatalog");
            atlasCatalog ??= Resources.Load<LuoAtlasCatalog>("LuoAtlasCatalog");
            Progress = new LuoProgressStore();
            Progress.Load();
            AtlasEntryState = new LuoAtlasEntryStateStore();
            AtlasEntryState.Load();
            Settings = new LuoSettingsService();
            Settings.Load();
            if (catalog != null) Progress.ImportLegacyUnlockedLevels(catalog);
            if (atlasCatalog != null)
            {
                foreach (string error in atlasCatalog.ValidateCatalog().Concat(atlasCatalog.ValidateReferences(catalog)))
                    Debug.LogError("LUO atlas catalog validation failed: " + error, atlasCatalog);
            }
            if (!string.IsNullOrWhiteSpace(AtlasEntryState.LastError)) Debug.LogWarning(AtlasEntryState.LastError);
            ui = GetComponent<LuoGameUI>() ?? gameObject.AddComponent<LuoGameUI>();
            if (Manager.TryGet<LevelStreamingManager>(out var streaming))
                ui.ConfigureStreamingManager(streaming);
            EnsureEventSystem();
            ConsoleUtility.Console.onConsoleToggle += HandleConsoleToggle;
            State = bootstrapOnStart ? LuoGameState.Bootstrapping : LuoGameState.MainMenu;
            SceneManager.sceneUnloaded += HandleSceneUnloaded;
            if (!string.IsNullOrWhiteSpace(Progress.LastError)) ui.Notify(Progress.LastError, true);
            if (!string.IsNullOrWhiteSpace(Progress.LastLevelId) && catalog != null && catalog.FindLevel(Progress.LastLevelId) == null)
            {
                Progress.SetLastLevel(string.Empty);
                ui.Notify("上次游玩的关卡已从目录移除，继续游戏已回退到章节目录。", true);
            }
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Start()
        {
            if (Instance != this) return;
            if (bootstrapOnStart) StartCoroutine(BootstrapRoutine());
        }

        private void Update() => SyncExternalInputContext();

        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;
            ConsoleUtility.Console.onConsoleToggle -= HandleConsoleToggle;
            UnsubscribeRuntime();
            LuoRuntimeGraphicsOverrides.Restore();
            LuoRuntimeRenderSettings.Restore();
            Instance = null;
        }

        private void OnApplicationQuit()
        {
            Progress?.Save();
            PlayerPrefs.Save();
        }

        public static LuoGameServices Ensure()
        {
            if (Instance != null) return Instance;
            var existing = FindFirstObjectByType<LuoGameServices>();
            if (existing != null) return existing;
            var root = new GameObject("LUO Game Services");
            return root.AddComponent<LuoGameServices>();
        }

        public static LuoGameServices Ensure(LuoGameCatalog source)
        {
            var service = Ensure();
            if (service.catalog == null) service.catalog = source;
            return service;
        }

        public void SetCatalog(LuoGameCatalog source) { if (source != null) catalog = source; }

        private IEnumerator BootstrapRoutine()
        {
            if (catalog == null)
            {
                Fail("游戏目录未找到。请检查 Resources/LuoGameCatalog.asset。", firstMenuScene);
                yield break;
            }
            var errors = catalog.ValidateCatalog();
            if (errors.Count > 0)
                ui.Notify("目录校验发现问题：" + string.Join("；", errors.Take(3)), true);
            BeginTransition(firstMenuScene, LuoGameState.MainMenu);
            yield return null;
        }

        public bool StartLevel(string levelId, bool fromContinue = false)
        {
            return StartLevel(levelId, fromContinue, null);
        }

        public bool StartLevel(string levelId, bool fromContinue, LuoLevelSessionOptions options)
        {
            if (IsTransitioning) return false;
            var level = catalog != null ? catalog.FindLevel(levelId) : null;
            if (level == null) { ui.Notify("目录中找不到该关卡。", true); return false; }
            if (!catalog.IsPublishedAndUnlocked(level, Progress, out string reason, Settings.Global.english))
            { ui.Notify(reason, true); return false; }
            if (string.IsNullOrWhiteSpace(level.scenePath) || !CanLoadScene(level.scenePath))
            { Fail("关卡场景缺失或未加入构建列表：" + level.scenePath, level.scenePath); return false; }

            continuing = fromContinue;
            currentLevel = level;
            sessionOptions = options ?? LuoLevelSessionOptions.From(Settings.Global, level);
            if (!level.allowTimerHudSetting || !sessionOptions.overrideTimerSetting) sessionOptions.showTimer = Settings.Global.showTimer;
            if (!level.allowSpeedHudSetting || !sessionOptions.overrideSpeedSetting) sessionOptions.showSpeed = Settings.Global.showSpeed;
            if (level.overrideMovementDataHud || !level.allowMovementDataSetting)
                sessionOptions.showMovementData = level.showMovementData;
            else if (!sessionOptions.overrideMovementDataSetting) sessionOptions.showMovementData = Settings.Global.showMovementData;
            if (level.overrideTips || !level.allowTipsSetting)
                sessionOptions.showTips = level.showTips;
            else if (!sessionOptions.overrideTipsSetting) sessionOptions.showTips = Settings.Global.showTips;
            if (!level.allowAutoSaveSetting || !sessionOptions.overrideAutoSaveSetting) sessionOptions.autoSave = Settings.Global.autoSave;
            var validStartPoints = new[] { level.startPointId }.Concat(level.checkpointIds ?? Array.Empty<string>());
            if (!validStartPoints.Contains(sessionOptions.startPointId, StringComparer.OrdinalIgnoreCase))
            {
                sessionOptions.startPointId = level.startPointId;
                ui.Notify(Settings.Global.english ? "The selected start point is not valid for this level; using its default." : "所选起点不属于本关，已改用默认起点。", true);
            }
            var allowedModes = level.allowedModes ?? Array.Empty<LuoPlayMode>();
            if (allowedModes.Length > 0 && !allowedModes.Contains(sessionOptions.playMode))
                sessionOptions.playMode = allowedModes.Contains(LuoPlayMode.Standard) ? LuoPlayMode.Standard : allowedModes[0];
            completionCommitted = false;
            if (!fromContinue && sessionOptions.autoSave) Progress.SetLastLevel(level.stableId);
            Settings.RestoreGlobalAfterLevel();
            PrepareForSceneChange();
            BeginTransition(level.scenePath, LuoGameState.Playing);
            return true;
        }

        public bool ContinueGame()
        {
            if (string.IsNullOrWhiteSpace(Progress.LastLevelId))
            { ui.Notify("还没有可继续的存档。", false); ui.ShowChapterBrowser(); return false; }
            var level = catalog != null ? catalog.FindLevel(Progress.LastLevelId) : null;
            string unavailableReason = string.Empty;
            bool unlocked = level != null && catalog.IsPublishedAndUnlocked(level, Progress, out unavailableReason, Settings.Global.english);
            if (!unlocked || string.IsNullOrWhiteSpace(level.scenePath) || !CanLoadScene(level.scenePath))
            {
                Progress.ClearCheckpoint(Progress.LastLevelId);
                Progress.SetLastLevel(string.Empty);
                ui.Notify(Settings.Global.english
                    ? "The saved level is no longer available. Choose another entry." 
                    : "上次游玩的关卡已不可用，请从目录选择其他条目。" + (string.IsNullOrWhiteSpace(unavailableReason) ? string.Empty : " " + unavailableReason), true);
                ui.ShowChapterBrowser();
                return false;
            }
            return StartLevel(Progress.LastLevelId, true);
        }

        public void RestartCurrentLevel()
        {
            if (currentLevel == null || IsTransitioning) return;
            if (sessionOptions.autoSave) Progress.ClearCheckpoint(currentLevel.stableId);
            continuing = false;
            StartLevel(currentLevel.stableId, false, sessionOptions);
        }

        public void LoadCurrentCheckpoint()
        {
            if (currentLevelRuntime != null && currentLevelRuntime.RestoreCheckpoint(Progress.CurrentCheckpointId))
            {
                Progress.MarkCheckpointUsed(currentLevel.stableId);
                ResumeFromPause();
                ui.Notify("已读取检查点。", false);
                return;
            }
            if (currentLevelRuntime != null && currentLevelRuntime.RestoreStart(sessionOptions.startPointId))
            {
                ResumeFromPause();
                ui.Notify("没有有效检查点，已回到关卡起点。", false);
                return;
            }
            RestartCurrentLevel();
        }

        public void ReturnToMainMenu()
        {
            if (IsTransitioning) return;
            showChaptersAfterMenu = false;
            BeginReturnToMenu();
        }

        public void ReturnToChapterBrowser()
        {
            if (IsTransitioning) return;
            showChaptersAfterMenu = true;
            BeginReturnToMenu();
        }

        private void BeginReturnToMenu()
        {
            PrepareForSceneChange();
            Settings.RestoreGlobalAfterLevel();
            currentLevel = null;
            currentLevelRuntime = null;
            continuing = false;
            BeginTransition(firstMenuScene, LuoGameState.MainMenu);
        }

        public void SetExiting()
        {
            PrepareForSceneChange();
            Settings?.RestoreGlobalAfterLevel();
            SetState(LuoGameState.Exiting);
        }

        public void PauseGame()
        {
            if (State != LuoGameState.Playing || IsTransitioning) return;
            previousTimeScale = Time.timeScale <= 0f ? 1f : Time.timeScale;
            if (GokzRuntime.Instance != null) GokzRuntime.Instance.PauseRun();
            BlockGameplayInput();
            Messager.Send("PAUSE");
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SetState(LuoGameState.Paused);
            ui.ShowPause();
        }

        public void ResumeFromPause()
        {
            if (State != LuoGameState.Paused) return;
            Time.timeScale = previousTimeScale <= 0f ? 1f : previousTimeScale;
            if (GokzRuntime.Instance != null) GokzRuntime.Instance.ResumeRun();
            Messager.Send("UNPAUSE");
            SetState(LuoGameState.Playing);
            ui.ShowPlay();
            SyncExternalInputContext();
            Cursor.lockState = HasExternalInputContext ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = HasExternalInputContext;
        }

        public void CompleteCurrentLevel(string source = "finish trigger")
        {
            if (completionCommitted || currentLevel == null || State == LuoGameState.Results) return;
            completionCommitted = true;
            float elapsed = GokzRuntime.Instance != null
                ? GokzRuntime.Instance.RunTime
                : Mathf.Max(0f, Time.unscaledTime - fallbackRunStartTime);
            BlockGameplayInput();
            if (GokzRuntime.Instance != null) GokzRuntime.Instance.StopRun();
            Time.timeScale = 1f;
            if (currentLevel.saveCompletion)
            {
                Progress.Complete(currentLevel.stableId, elapsed, currentLevel.recordBestTime);
                MarkParentsComplete(currentLevel);
            }
            currentLevelRuntime?.DisableFinishTriggers();
            SetState(LuoGameState.Results);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ui.ShowResults(currentLevel, elapsed, Progress.GetLevel(currentLevel.stableId), source);
        }

        public void GoToNextLevel()
        {
            if (currentLevel == null) { ReturnToMainMenu(); return; }
            var next = catalog != null ? catalog.GetNextPlayable(currentLevel.stableId, Progress, Settings.Global.english) : null;
            if (next == null) { ReturnToMainMenu(); return; }
            StartLevel(next.stableId, false);
        }

        public void RegisterLevel(LuoLevelRuntime runtime)
        {
            if (runtime == null) return;
            if (runtime == currentLevelRuntime && State == LuoGameState.Playing) return;
            bool transitionPrepared = State == LuoGameState.Loading && currentLevel != null &&
                                     string.Equals(currentLevel.stableId, runtime.LevelId, StringComparison.OrdinalIgnoreCase);
            currentLevelRuntime = runtime;
            gameplayInputBlocked = false;
            playerInput = null;
            blockedPlayer = null;
            blockedPlayerFeatures = null;
            blockedHud = null;
            playerInputWasActive = false;
            playerFeaturesWasEnabled = false;
            checkpointMenuWasVisible = false;
            playerResetWasEnabled = false;
            if (catalog != null && !string.IsNullOrWhiteSpace(runtime.LevelId))
                currentLevel = catalog.FindLevel(runtime.LevelId);
            if (currentLevel == null) currentLevel = catalog != null ? catalog.GetLevels().FirstOrDefault(l =>
                string.Equals(SceneName(l.scenePath), SceneManager.GetActiveScene().name, StringComparison.OrdinalIgnoreCase)) : null;
            if (currentLevel == null)
            {
                SetState(LuoGameState.Playing);
                ui.ShowPlay();
                fallbackRunStartTime = Time.unscaledTime;
                return;
            }

            if (!transitionPrepared)
            {
                sessionOptions = LuoLevelSessionOptions.From(Settings.Global, currentLevel);
                if (!currentLevel.allowTimerHudSetting || !sessionOptions.overrideTimerSetting) sessionOptions.showTimer = Settings.Global.showTimer;
                if (!currentLevel.allowSpeedHudSetting || !sessionOptions.overrideSpeedSetting) sessionOptions.showSpeed = Settings.Global.showSpeed;
                if (currentLevel.overrideMovementDataHud || !currentLevel.allowMovementDataSetting)
                    sessionOptions.showMovementData = currentLevel.showMovementData;
                if (currentLevel.overrideTips || !currentLevel.allowTipsSetting)
                    sessionOptions.showTips = currentLevel.showTips;
                if (!currentLevel.allowAutoSaveSetting || !sessionOptions.overrideAutoSaveSetting)
                    sessionOptions.autoSave = Settings.Global.autoSave;
                var allowedModes = currentLevel.allowedModes ?? Array.Empty<LuoPlayMode>();
                if (allowedModes.Length > 0 && !allowedModes.Contains(sessionOptions.playMode))
                    sessionOptions.playMode = allowedModes.Contains(LuoPlayMode.Standard) ? LuoPlayMode.Standard : allowedModes[0];
            }

            activeContentPath = currentLevel.scenePath;
            completionCommitted = false;
            Settings.ApplyLevelOverride(currentLevel);
            LevelChanged?.Invoke(currentLevel);
            UnsubscribeRuntime();
            subscribedRuntime = GokzRuntime.Instance;
            if (subscribedRuntime != null)
            {
                subscribedRuntime.RunFinished += HandleGokzRunFinished;
                if (currentLevel.overrideMovementMode) subscribedRuntime.SetMode(currentLevel.movementMode);
            }
            fallbackRunStartTime = Time.unscaledTime;
            playerInput = FindFirstObjectByType<PlayerInput>();
            Settings.ApplyBindings(playerInput);
            Settings.ApplySessionHud(currentLevel, sessionOptions);
            if (!runtime.RestoreStart(sessionOptions.startPointId))
            {
                UnsubscribeRuntime();
                Progress.ClearCheckpoint(currentLevel.stableId);
                if (string.Equals(Progress.LastLevelId, currentLevel.stableId, StringComparison.OrdinalIgnoreCase))
                    Progress.SetLastLevel(string.Empty);
                StartCoroutine(EnsureBootstrapSceneLoaded());
                Fail("当前关卡找不到可用出生点或玩家组件，已阻止关卡开始。", string.Empty);
                return;
            }
            if (sessionOptions.autoSave)
                Progress.MarkStarted(currentLevel.stableId, continuing && currentLevel.saveCheckpoints);
            if (subscribedRuntime != null) subscribedRuntime.StartRun();
            SetState(LuoGameState.Playing);
            ui.ShowPlay();
            SyncExternalInputContext();
            Cursor.lockState = HasExternalInputContext ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = HasExternalInputContext;
            if (continuing && currentLevel.saveCheckpoints && !string.IsNullOrWhiteSpace(Progress.CurrentCheckpointId))
            {
                if (runtime.RestoreCheckpoint(Progress.CurrentCheckpointId))
                {
                    Progress.MarkCheckpointUsed(currentLevel.stableId);
                    ui.Notify(Settings.Global.english ? "Restored the saved checkpoint." : "已恢复存档中的检查点。", false);
                }
                else
                {
                    Progress.ClearCheckpoint(currentLevel.stableId);
                    runtime.RestoreStart(sessionOptions.startPointId);
                    ui.Notify(Settings.Global.english ? "Saved checkpoint is no longer valid; starting from the beginning." : "存档检查点已失效，已从关卡起点开始。", true);
                }
            }
            continuing = false;
        }

        public void ImportLegacyCompletion(string oldName)
        {
            Progress?.ImportLegacyCompletion(oldName, catalog);
            ui?.Refresh();
        }

        public void CommitSettings(LuoGlobalSettingsData values)
        {
            Settings.ApplyAndSave(values);
            if (currentLevel != null)
            {
                if (!sessionOptions.overrideTimerSetting && currentLevel.allowTimerHudSetting) sessionOptions.showTimer = Settings.Global.showTimer;
                if (!sessionOptions.overrideSpeedSetting && currentLevel.allowSpeedHudSetting) sessionOptions.showSpeed = Settings.Global.showSpeed;
                if (currentLevel.overrideMovementDataHud || !currentLevel.allowMovementDataSetting)
                    sessionOptions.showMovementData = currentLevel.showMovementData;
                else if (!sessionOptions.overrideMovementDataSetting) sessionOptions.showMovementData = Settings.Global.showMovementData;
                if (currentLevel.overrideTips || !currentLevel.allowTipsSetting)
                    sessionOptions.showTips = currentLevel.showTips;
                else if (!sessionOptions.overrideTipsSetting) sessionOptions.showTips = Settings.Global.showTips;
                if (!sessionOptions.overrideAutoSaveSetting && currentLevel.allowAutoSaveSetting) sessionOptions.autoSave = Settings.Global.autoSave;
                Settings.ApplySessionHud(currentLevel, sessionOptions);
            }
            Settings.ApplyBindings(FindFirstObjectByType<PlayerInput>());
            ui.Refresh();
            if (currentLevel != null)
                ui.Notify(Settings.OverrideMessage(Settings.Global.english), false);
        }

        public void ChangeLanguage(bool english)
        {
            var settings = Settings.CloneGlobal();
            settings.english = english;
            CommitSettings(settings);
        }

        public void RetryFailedTransition()
        {
            if (string.IsNullOrWhiteSpace(failedTargetPath)) { ReturnToMainMenu(); return; }
            if (currentLevel != null) StartLevel(currentLevel.stableId, continuing);
            else BeginTransition(failedTargetPath, LuoGameState.MainMenu);
        }

        internal void StreamingCompleted(LuoSceneTransitionAction action, int requestId, string path)
        {
            if (action != transitionAction || requestId != transitionAction.RequestId) return;
            Destroy(transitionAction);
            transitionAction = null;
            if (!string.IsNullOrWhiteSpace(path))
            {
                var scene = SceneManager.GetSceneByPath(path);
                if (!scene.IsValid()) scene = SceneManager.GetSceneByName(SceneName(path));
                if (scene.IsValid() && scene.isLoaded)
                {
                    SceneManager.SetActiveScene(scene);
                    activeContentPath = path;
                    failedTargetPath = string.Empty;
                    if (transitionResultState == LuoGameState.MainMenu)
                    {
                        Settings.RestoreGlobalAfterLevel();
                        currentLevel = null;
                        currentLevelRuntime = null;
                        SetState(LuoGameState.MainMenu);
                        if (showChaptersAfterMenu)
                        {
                            showChaptersAfterMenu = false;
                            ui.ShowChapterBrowser();
                        }
                        else ui.ShowMainMenu();
                    }
                    else if (transitionResultState == LuoGameState.Playing)
                    {
                        var runtime = FindFirstObjectByType<LuoLevelRuntime>();
                        if (runtime == null)
                        {
                            StartCoroutine(EnsureBootstrapSceneLoaded());
                            if (currentLevel != null)
                            {
                                Progress.ClearCheckpoint(currentLevel.stableId);
                                if (string.Equals(Progress.LastLevelId, currentLevel.stableId, StringComparison.OrdinalIgnoreCase))
                                    Progress.SetLastLevel(string.Empty);
                            }
                            Fail("关卡场景缺少 LuoLevelRuntime，无法安全初始化玩家和设置。", string.Empty);
                            return;
                        }
                        if (currentLevelRuntime != runtime) RegisterLevel(runtime);
                        else if (State == LuoGameState.Loading) SetState(LuoGameState.Playing);
                    }
                    if (!string.IsNullOrWhiteSpace(catalog != null ? catalog.bootstrapScenePath : null))
                        StartCoroutine(EnsureBootstrapSceneLoaded());
                    return;
                }
            }
            Fail("场景加载未完成，请重试或返回主菜单。", path);
        }

        private IEnumerator BootstrapSceneRoutine()
        {
            string path = string.IsNullOrWhiteSpace(firstMenuScene) && catalog != null ? catalog.mainMenuScenePath : firstMenuScene;
            if (!CanLoadScene(path))
            {
                ui.ShowMainMenu();
                SetState(LuoGameState.Error);
                ui.Notify("主菜单场景无法加载，请检查构建列表：" + path, true);
                yield break;
            }
            BeginTransition(path, LuoGameState.MainMenu);
            yield return null;
        }

        private void BeginTransition(string path, LuoGameState successState)
        {
            if (string.IsNullOrWhiteSpace(path)) { Fail("场景路径为空。", path); return; }
            if (!CanLoadScene(path)) { Fail("场景不存在或未加入构建列表：" + path, path); return; }
            if (transitionAction != null) return;
            transitionTargetPath = path;
            transitionResultState = successState;
            SetState(LuoGameState.Loading);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ui.ShowLoading(path);
            int requestId = (int)(Time.realtimeSinceStartup * 1000f);
            transitionAction = gameObject.AddComponent<LuoSceneTransitionAction>();
            transitionAction.Configure(this, requestId, path);

            try
            {
                if (Manager.TryGet<LevelStreamingManager>(out var streaming))
                {
                    ui.ConfigureStreamingManager(streaming);
                    StartCoroutine(LoadThroughGameplayIngredients(streaming, path, requestId));
                }
                else StartCoroutine(FallbackLoad(path, requestId));
                StartCoroutine(TransitionWatchdog(requestId, path));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Fail("场景加载启动失败：" + exception.Message, path);
            }
        }

        private IEnumerator LoadThroughGameplayIngredients(LevelStreamingManager streaming, string path, int requestId)
        {
            while (streaming != null && streaming.isBusy && transitionAction != null && transitionAction.RequestId == requestId)
                yield return null;
            if (transitionAction == null || transitionAction.RequestId != requestId) yield break;
            if (streaming == null)
            {
                StartCoroutine(FallbackLoad(path, requestId));
                yield break;
            }

            try
            {
                streaming.LoadScenes(LevelStreamingManager.StreamingAction.Replace,
                    new[] { path }, path, true, new Callable[] { transitionAction });
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                StartCoroutine(FallbackLoad(path, requestId));
            }
        }

        private IEnumerator EnsureBootstrapSceneLoaded()
        {
            if (bootstrapSceneLoadPending || catalog == null || string.IsNullOrWhiteSpace(catalog.bootstrapScenePath))
                yield break;

            string bootstrapPath = catalog.bootstrapScenePath;
            var loaded = SceneManager.GetSceneByPath(bootstrapPath);
            if (loaded.IsValid() && loaded.isLoaded) yield break;

            bootstrapSceneLoadPending = true;
            if (Manager.TryGet<LevelStreamingManager>(out var streaming))
            {
                while (streaming != null && streaming.isBusy) yield return null;
                loaded = SceneManager.GetSceneByPath(bootstrapPath);
                if (!loaded.IsValid() || !loaded.isLoaded)
                {
                    Exception streamingError = null;
                    try { streaming.LoadScenes(LevelStreamingManager.StreamingAction.Load, new[] { bootstrapPath }, string.Empty, false, null); }
                    catch (Exception exception) { streamingError = exception; }
                    if (streamingError != null)
                    {
                        Debug.LogException(streamingError);
                        AsyncOperation operation = null;
                        try { operation = SceneManager.LoadSceneAsync(bootstrapPath, LoadSceneMode.Additive); }
                        catch (Exception exception) { Debug.LogException(exception); }
                        if (operation != null)
                            while (!operation.isDone) yield return null;
                    }
                    while (streaming != null && streaming.isBusy) yield return null;
                }
            }
            else
            {
                AsyncOperation operation = null;
                try { operation = SceneManager.LoadSceneAsync(bootstrapPath, LoadSceneMode.Additive); }
                catch (Exception exception) { Debug.LogException(exception); }
                if (operation != null)
                    while (!operation.isDone) yield return null;
            }
            bootstrapSceneLoadPending = false;
        }

        private IEnumerator FallbackLoad(string path, int requestId)
        {
            AsyncOperation operation = null;
            string startError = null;
            try { operation = SceneManager.LoadSceneAsync(path, LoadSceneMode.Single); }
            catch (Exception exception) { startError = exception.Message; }
            if (!string.IsNullOrEmpty(startError)) { Fail("场景加载启动失败：" + startError, path); yield break; }
            if (operation == null) { Fail("Unity 没有返回场景加载操作：" + path, path); yield break; }
            while (!operation.isDone)
            {
                ui.SetLoadingProgress(Mathf.Clamp01(operation.progress / 0.9f));
                yield return null;
            }
            StreamingCompleted(transitionAction, requestId, path);
        }

        private IEnumerator TransitionWatchdog(int requestId, string path)
        {
            float deadline = Time.realtimeSinceStartup + 90f;
            while (transitionAction != null && transitionAction.RequestId == requestId && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (transitionAction != null && transitionAction.RequestId == requestId)
                Fail("场景加载超过 90 秒，已停止等待：" + path, path);
        }

        private void Fail(string message, string failedPath)
        {
            bool wasPaused = State == LuoGameState.Paused || Time.timeScale == 0f;
            failedTargetPath = failedPath ?? string.Empty;
            BlockGameplayInput();
            if (GokzRuntime.Instance != null && GokzRuntime.Instance.RunState == GokzRunState.Running)
                GokzRuntime.Instance.PauseRun();
            SetState(LuoGameState.Error);
            if (transitionAction != null) { Destroy(transitionAction); transitionAction = null; }
            Settings?.RestoreGlobalAfterLevel();
            if (wasPaused) Messager.Send("UNPAUSE");
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ui?.ShowError(message, !string.IsNullOrWhiteSpace(failedTargetPath));
        }

        private bool CanLoadScene(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            string sceneName = SceneName(path);
            return Application.CanStreamedLevelBeLoaded(path) || Application.CanStreamedLevelBeLoaded(sceneName) ||
                   SceneManager.GetSceneByPath(path).isLoaded;
        }

        private static string SceneName(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return string.Empty;
            string normalized = path.Replace('\\', '/');
            int slash = normalized.LastIndexOf('/');
            string name = slash >= 0 ? normalized.Substring(slash + 1) : normalized;
            return name.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) ? name.Substring(0, name.Length - 6) : name;
        }

        private void PrepareForSceneChange()
        {
            BlockGameplayInput();
            if (State == LuoGameState.Paused || Time.timeScale == 0f)
            {
                Time.timeScale = previousTimeScale <= 0f ? 1f : previousTimeScale;
                Messager.Send("UNPAUSE");
            }
            if (GokzRuntime.Instance != null) GokzRuntime.Instance.StopRun();
            UnsubscribeRuntime();
            playerInput = null;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void BlockGameplayInput()
        {
            if (gameplayInputBlocked) return;
            gameplayInputBlocked = true;
            playerInput = FindFirstObjectByType<PlayerInput>();
            playerInputWasActive = playerInput != null && playerInput.inputIsActive;
            if (playerInputWasActive) playerInput.DeactivateInput();

            blockedPlayer = GokzRuntime.Instance != null ? GokzRuntime.Instance.Player : LZM.Player;
            if (blockedPlayer != null)
            {
                playerResetWasEnabled = blockedPlayer.ResetEnabled;
                blockedPlayer.ResetEnabled = false;
            }

            blockedPlayerFeatures = GokzPlayerFeatures.Instance;
            playerFeaturesWasEnabled = blockedPlayerFeatures != null && blockedPlayerFeatures.enabled;
            if (playerFeaturesWasEnabled) blockedPlayerFeatures.enabled = false;

            blockedHud = GokzHud.Active;
            checkpointMenuWasVisible = blockedHud != null && blockedHud.CheckpointMenuVisible;
            blockedHud?.SetCheckpointMenuVisible(false);
        }

        private void RestoreGameplayInput()
        {
            if (!gameplayInputBlocked) return;
            gameplayInputBlocked = false;
            if (blockedPlayer != null) blockedPlayer.ResetEnabled = playerResetWasEnabled;
            if (playerFeaturesWasEnabled && blockedPlayerFeatures != null) blockedPlayerFeatures.enabled = true;
            if (blockedHud != null) blockedHud.SetCheckpointMenuVisible(checkpointMenuWasVisible);
            if (playerInputWasActive && playerInput != null && playerInput.enabled) playerInput.ActivateInput();
            playerInput = null;
            blockedPlayer = null;
            blockedPlayerFeatures = null;
            blockedHud = null;
        }

        private void HandleConsoleToggle(bool visible) => SyncExternalInputContext();

        private void SyncExternalInputContext()
        {
            bool active = HasExternalInputContext;
            if (active != externalInputContextActive)
            {
                externalInputContextActive = active;
                ui?.SetExternalInputContextBlocked(active);
            }
            if (State != LuoGameState.Playing) return;
            if (active) BlockGameplayInput();
            else if (gameplayInputBlocked) RestoreGameplayInput();
        }

        private void EnsureEventSystem()
        {
            var systems = Resources.FindObjectsOfTypeAll<EventSystem>()
                .Where(x => x != null && x.gameObject.scene.IsValid() && x.gameObject.scene.isLoaded)
                .ToArray();
            var primary = EventSystem.current;
            if (primary == null)
                primary = systems.FirstOrDefault(x => x.isActiveAndEnabled);

            if (primary != null)
            {
                foreach (var duplicate in systems)
                {
                    if (duplicate != primary && duplicate.isActiveAndEnabled)
                        duplicate.enabled = false;
                }

                var eventRoot = primary.gameObject;
                if (eventRoot.transform.parent != null) eventRoot.transform.SetParent(null, true);
                DontDestroyOnLoad(eventRoot);
                return;
            }
            var root = new GameObject("LUO UI EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            DontDestroyOnLoad(root);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureEventSystem();

        private void HandleSceneUnloaded(Scene scene)
        {
            if (scene.path == activeContentPath)
            {
                activeContentPath = string.Empty;
                currentLevelRuntime = null;
            }
        }

        private void HandleGokzRunFinished(GokzRunResult result) => CompleteCurrentLevel("GOKZ 结束事件");

        private void UnsubscribeRuntime()
        {
            if (subscribedRuntime != null) subscribedRuntime.RunFinished -= HandleGokzRunFinished;
            subscribedRuntime = null;
        }

        private void MarkParentsComplete(LuoLevelDefinition level)
        {
            if (catalog == null || level == null) return;
            foreach (var category in catalog.categories ?? Array.Empty<LuoCategoryDefinition>())
            {
                foreach (var chapter in category.chapters ?? Array.Empty<LuoChapterDefinition>())
                {
                    if (!(chapter.levels ?? Array.Empty<LuoLevelDefinition>()).Any(x => x != null && x.stableId == level.stableId)) continue;
                    if (chapter.levels.Where(x => x != null && x.status == LuoContentStatus.Published).All(x => Progress.IsContentComplete(x.stableId)))
                        Progress.MarkContentComplete(chapter.stableId);
                    if (category.chapters.Where(x => x != null && x.status == LuoContentStatus.Published)
                        .All(x => Progress.IsContentComplete(x.stableId))) Progress.MarkContentComplete(category.stableId);
                    return;
                }
            }
        }

        private void SetState(LuoGameState state)
        {
            if (State == state) return;
            State = state;
            StateChanged?.Invoke(State);
        }
    }

}
