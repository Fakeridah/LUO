using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using GameplayIngredients.Actions;
using GameplayIngredients.StateMachines;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Samples.RebindUI;
using UnityEngine.UI;

namespace LUO.GameFramework
{
    /// <summary>
    /// Binds the legacy Options prefab controls to the framework's settings draft.
    /// Layout and controls remain authored in the prefab.
    /// </summary>
    public sealed class LuoLegacySettingsPanel : MonoBehaviour
    {
        private static readonly int[] FrameRateChoices = { -1, 30, 60, 90, 120, 144, 165, 240, 360 };
        private static readonly string[] KeyboardLabels = { "WASD", "IJKL", "ZQSD" };

        [SerializeField] private Font localizedFont;
        private readonly Dictionary<Text, Font> originalFonts = new Dictionary<Text, Font>();
        private LuoGameUI owner;
        private bool initialized;
        private Transform graphicPanel;
        private Transform controlPanel;
        private Transform audioPanel;
        private readonly List<InputActionReference> runtimeActionReferences = new List<InputActionReference>();

        public void Initialize(LuoGameUI gameUI)
        {
            owner = gameUI;
            if (initialized) return;
            initialized = true;
            foreach (var text in GetComponentsInChildren<Text>(true))
                originalFonts[text] = text.font;

            graphicPanel = transform.Find("GraphicPanel");
            controlPanel = transform.Find("ControlPanel");
            audioPanel = transform.Find("AudioPanel");
            BindNavigation();
            BindDisplayControls();
            BindAudioControls();
            BindControlControls();
            BindExtraSettings();
            ShowPanel("GraphicPanel");
        }

        public void Refresh()
        {
            if (owner == null) return;
            var settings = owner.GetSettingsDraftSnapshot();
            if (settings == null) return;

            SetDropdown("Full Screen Mode DropDown Variant", FullScreenLabels(settings.english), settings.fullscreenMode);
            SetDropdown("Quality DropDown Variant", QualityNames(settings.english), settings.qualityLevel);
            SetDropdown("Refresh Rate Dropdown Variant", RefreshRateNames(settings), RefreshRateIndex(settings));
            SetDropdown("Resolution DropDown Variant", ResolutionNames(), ResolutionIndex(settings));
            SetDropdown("URP AntiAliasing Dropdown Variant", AntiAliasingLabels(settings.english), settings.legacyAntiAliasing);
            int[] msaaSamples = GetSupportedMsaaSamples();
            SetDropdown("MSAA DropDown Variant", MSAALabels(settings.english, msaaSamples), MsaaIndex(settings.antiAliasing, msaaSamples));
            SetDropdown("Upscaling Method DropDown", UpscalingLabels(settings.english), UpscalingIndex(settings.upsamplingMethod));
            var msaaDropdown = FindDropdown("MSAA DropDown Variant");
            if (msaaDropdown != null)
            {
                msaaDropdown.interactable = msaaSamples.Length > 1;
                if (!msaaSamples.Contains(settings.antiAliasing) && msaaDropdown.captionText != null)
                    msaaDropdown.captionText.text = settings.english
                        ? $"{settings.antiAliasing}× (unsupported; saved)"
                        : $"{settings.antiAliasing}×（设备不支持，已保留）";
            }
            if (settings.upsamplingMethod == (int)SpaceshipOptions.UpsamplingMethod.DLSS)
            {
                var upscaling = FindDropdown("Upscaling Method DropDown");
                if (upscaling != null && upscaling.captionText != null)
                    upscaling.captionText.text = settings.english ? "DLSS (unsupported; saved)" : "DLSS（不支持，已保留）";
            }
            SetDropdown("FPS control Dropdown Variant", KeyboardLabels, settings.fpsKeyboardScheme);
            SetDropdown("Target Framerate DropDown Variant", FrameRateNames(settings.english), Array.IndexOf(FrameRateChoices, settings.legacyTargetFrameRate));

            SetSlider(graphicPanel, "ScreenPercentage", settings.screenPercentage);
            SetSlider(audioPanel, "Game", settings.masterVolume);
            SetSlider(audioPanel, "Shoot", settings.effectsVolume);
            SetSlider(audioPanel, "BGM", settings.musicVolume);
            SetSlider(controlPanel, "Sensitivity", settings.sensitivity);
            SetSlider(graphicPanel, "DisplaySpeed", settings.speedFontSize);

            SetToggle(controlPanel, "AutoBhop", settings.autoBhop);
            SetToggle(controlPanel, "MiddleWheelJump", settings.middleWheelJump);
            SetToggle(graphicPanel, "VSync Toggle Variant", settings.vSync);
            SetToggle(graphicPanel, "DisplaySpeed", settings.showSpeed);
            SetToggle(graphicPanel, "Anisotropic", settings.anisotropicFiltering);
            SetToggle(graphicPanel, "ShowTimerRow", settings.showTimer);
            SetToggle(graphicPanel, "ShowMovementDataRow", settings.showMovementData);
            SetToggle(graphicPanel, "ShowTipsRow", settings.showTips);
            SetToggle(graphicPanel, "EnglishRow", settings.english);
            SetToggle(graphicPanel, "ReduceMotionRow", settings.reduceMotion);
            SetToggle(graphicPanel, "HighContrastRow", settings.highContrast);
            SetToggle(graphicPanel, "AutoSaveRow", settings.autoSave);
            SetToggle(audioPanel, "SubtitlesRow", settings.showSubtitles);

            ApplyLanguage(settings.english);
            BindRebindControls();
        }

        private void BindNavigation()
        {
            BindButton(transform.Find("Button_Graph"), () => ShowPanel("GraphicPanel"));
            BindButton(transform.Find("Button_Control"), () => ShowPanel("ControlPanel"));
            BindButton(transform.Find("Button_Audio"), () => ShowPanel("AudioPanel"));
            BindButton(transform.Find("Button_Back"), () => owner?.MenuBack());
            BindButton(transform.Find("ApplyButton"), () => owner?.ApplySettingsDraft());
            BindButton(transform.Find("Button_Defaults"), () => owner?.ResetSettingsDraft());

            BindButton(FindNamed(controlPanel, "Button_Reset"), () => owner?.ResetBindingsDraft());
        }

        private void BindDisplayControls()
        {
            BindDropdown("Full Screen Mode DropDown Variant", value => UpdateSettings(s => s.fullscreenMode = value));
            BindDropdown("Quality DropDown Variant", value => UpdateSettings(s => s.qualityLevel = value));
            BindDropdown("Refresh Rate Dropdown Variant", value =>
            {
                var rates = RefreshRates(owner.GetSettingsDraftSnapshot());
                if (rates.Length == 0) return;
                var rate = rates[Mathf.Clamp(value, 0, rates.Length - 1)];
                UpdateSettings(s =>
                {
                    s.legacyRefreshRate = Mathf.Max(1, Mathf.RoundToInt((float)rate.Value));
                    s.refreshRateNumerator = rate.Numerator;
                    s.refreshRateDenominator = rate.Denominator;
                });
            });
            BindDropdown("Resolution DropDown Variant", value =>
            {
                var resolutions = Resolutions();
                if (resolutions.Length > 0)
                {
                    var resolution = resolutions[Mathf.Clamp(value, 0, resolutions.Length - 1)];
                    UpdateSettings(s => { s.resolutionWidth = resolution.width; s.resolutionHeight = resolution.height; });
                    var settings = owner.GetSettingsDraftSnapshot();
                    var rates = RefreshRates(settings);
                    if (rates.Length > 0)
                    {
                        var rate = rates[Mathf.Clamp(RefreshRateIndex(settings), 0, rates.Length - 1)];
                        UpdateSettings(s =>
                        {
                            s.legacyRefreshRate = Mathf.Max(1, Mathf.RoundToInt((float)rate.Value));
                            s.refreshRateNumerator = rate.Numerator;
                            s.refreshRateDenominator = rate.Denominator;
                        });
                        settings = owner.GetSettingsDraftSnapshot();
                    }
                    SetDropdown("Refresh Rate Dropdown Variant", RefreshRateNames(settings), RefreshRateIndex(settings));
                }
            });
            BindDropdown("MSAA DropDown Variant", value =>
            {
                int[] supportedSamples = GetSupportedMsaaSamples();
                int index = Mathf.Clamp(value, 0, supportedSamples.Length - 1);
                UpdateSettings(s => s.antiAliasing = supportedSamples[index]);
            });
            BindDropdown("Upscaling Method DropDown", value => UpdateSettings(s => s.upsamplingMethod = UpscalingValue(value)));
            BindDropdown("FPS control Dropdown Variant", value => UpdateSettings(s => s.fpsKeyboardScheme = value));
            BindDropdown("Target Framerate DropDown Variant", value => UpdateSettings(s => s.legacyTargetFrameRate = FrameRateChoices[Mathf.Clamp(value, 0, FrameRateChoices.Length - 1)]));

            var screenPercentage = FindNamed(graphicPanel, "ScreenPercentage")?.GetComponentInChildren<Slider>(true);
            if (screenPercentage != null)
            {
                screenPercentage.minValue = 50f;
                screenPercentage.maxValue = 100f;
                screenPercentage.wholeNumbers = true;
            }
            BindSlider(graphicPanel, "ScreenPercentage", value => UpdateSettings(s => s.screenPercentage = Mathf.RoundToInt(value)));

            BindToggle(graphicPanel, "VSync Toggle Variant", value => UpdateSettings(s => s.vSync = value));
            BindToggle(graphicPanel, "DisplaySpeed", value => UpdateSettings(s => s.showSpeed = value));
            BindToggle(graphicPanel, "Anisotropic", value => UpdateSettings(s => s.anisotropicFiltering = value));
            SetSliderRange(graphicPanel, "DisplaySpeed", 0.1f, 1f);
            BindSlider(graphicPanel, "DisplaySpeed", value => UpdateSettings(s => s.speedFontSize = value));
        }

        private void BindAudioControls()
        {
            BindSlider(audioPanel, "Game", value => UpdateSettings(s => s.masterVolume = value));
            BindSlider(audioPanel, "Shoot", value => UpdateSettings(s => s.effectsVolume = value));
            BindSlider(audioPanel, "BGM", value => UpdateSettings(s => s.musicVolume = value));
            BindToggle(audioPanel, "SubtitlesRow", value => UpdateSettings(s => s.showSubtitles = value));
        }

        private void BindControlControls()
        {
            SetSliderRange(controlPanel, "SensitivityVariant", 0.01f, 2f);
            SetSliderRange(controlPanel, "Sensitivity", 0.01f, 2f);
            BindToggle(controlPanel, "AutoBhop", value => UpdateSettings(s => s.autoBhop = value));
            BindToggle(controlPanel, "MiddleWheelJump", value => UpdateSettings(s => s.middleWheelJump = value));
            BindSlider(controlPanel, "Sensitivity", value => UpdateSettings(s => s.sensitivity = value));
        }

        private void BindExtraSettings()
        {
            BindToggle(graphicPanel, "ShowTimerRow", value => UpdateSettings(s => s.showTimer = value));
            BindToggle(graphicPanel, "ShowMovementDataRow", value => UpdateSettings(s => s.showMovementData = value));
            BindToggle(graphicPanel, "ShowTipsRow", value => UpdateSettings(s => s.showTips = value));
            BindToggle(graphicPanel, "EnglishRow", value =>
            {
                UpdateSettings(s => s.english = value);
                Refresh();
            });
            BindToggle(graphicPanel, "ReduceMotionRow", value => UpdateSettings(s => s.reduceMotion = value));
            BindToggle(graphicPanel, "HighContrastRow", value => UpdateSettings(s => s.highContrast = value));
            BindToggle(graphicPanel, "AutoSaveRow", value => UpdateSettings(s => s.autoSave = value));
        }

        private void BindRebindControls()
        {
            var input = owner != null ? owner.GetSettingsRebindActions() : null;
            if (input == null || controlPanel == null) return;
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["ForwardInput"] = "Forward", ["BackInput"] = "Back", ["LeftInput"] = "Left",
                ["RightInput"] = "Right", ["JumpInput"] = "Jump", ["CrouchInput"] = "Crouch",
                ["InteractInput"] = "Interact", ["ChoiceInput"] = "Chose"
            };
            foreach (var pair in map)
            {
                var row = FindNamed(controlPanel, pair.Key);
                var bindingUi = row != null ? row.GetComponent<RebindActionUI>() : null;
                var action = input.FindAction("FirstRoom/" + pair.Value, false);
                if (bindingUi == null || action == null) continue;
                int bindingIndex = Enumerable.Range(0, action.bindings.Count)
                    .FirstOrDefault(i => !action.bindings[i].isComposite && !action.bindings[i].isPartOfComposite);
                if (bindingIndex < 0 || bindingIndex >= action.bindings.Count) continue;
                if (bindingUi.actionReference == null || bindingUi.actionReference.action != action)
                {
                    var previousReference = bindingUi.actionReference;
                    if (previousReference != null && runtimeActionReferences.Remove(previousReference))
                        Destroy(previousReference);
                    var reference = InputActionReference.Create(action);
                    runtimeActionReferences.Add(reference);
                    bindingUi.actionReference = reference;
                }
                bindingUi.bindingId = action.bindings[bindingIndex].id.ToString();
            }
        }

        public void CancelActiveRebinds()
        {
            foreach (var bindingUi in GetComponentsInChildren<RebindActionUI>(true))
                bindingUi.ongoingRebind?.Cancel();
        }

        private void OnDestroy()
        {
            CancelActiveRebinds();
            foreach (var reference in runtimeActionReferences)
                if (reference != null) Destroy(reference);
            runtimeActionReferences.Clear();
        }

        private void ShowPanel(string panelName)
        {
            string buttonName = panelName switch
            {
                "GraphicPanel" => "Button_Graph",
                "ControlPanel" => "Button_Control",
                "AudioPanel" => "Button_Audio",
                _ => string.Empty
            };
            var action = string.IsNullOrEmpty(buttonName) ? null : transform.Find(buttonName)?.GetComponent<SetStateAction>();
            if (action != null && action.StateMachine != null && action.state == panelName)
            {
                action.Execute(gameObject);
                return;
            }

            var stateMachine = GetComponent<StateMachine>();
            if (stateMachine != null && (stateMachine.States ?? Array.Empty<State>()).Any(state => state != null && state.StateName == panelName))
            {
                var localAction = stateMachine.GetComponents<SetStateAction>()
                    .FirstOrDefault(candidate => candidate != null && candidate.StateMachine == stateMachine && candidate.state == panelName);
                if (localAction != null) localAction.Execute(gameObject);
                else stateMachine.SetState(panelName);
                return;
            }

            if (graphicPanel != null) graphicPanel.gameObject.SetActive(panelName == "GraphicPanel");
            if (controlPanel != null) controlPanel.gameObject.SetActive(panelName == "ControlPanel");
            if (audioPanel != null) audioPanel.gameObject.SetActive(panelName == "AudioPanel");
        }

        private void ApplyLanguage(bool english)
        {
            SetLabel(graphicPanel, "Full Screen Mode DropDown Variant", english ? "Full screen mode" : "全屏模式");
            SetLabel(graphicPanel, "Quality DropDown Variant", english ? "Quality" : "画质");
            SetLabel(graphicPanel, "Refresh Rate Dropdown Variant", english ? "Refresh rate" : "刷新率");
            SetLabel(graphicPanel, "Resolution DropDown Variant", english ? "Resolution" : "分辨率");
            SetLabel(graphicPanel, "URP AntiAliasing Dropdown Variant", english ? "URP anti-aliasing" : "URP 抗锯齿");
            SetLabel(graphicPanel, "MSAA DropDown Variant", GetSupportedMsaaSamples().Length > 1
                ? (english ? "MSAA samples" : "多重采样")
                : (english ? "MSAA (unsupported)" : "MSAA（设备不支持）"));
            SetLabel(graphicPanel, "Upscaling Method DropDown", english ? "Upscaling filter" : "升频滤镜");
            SetLabel(graphicPanel, "FPS control Dropdown Variant", english ? "FPS keyboard layout" : "FPS 键盘方案");
            SetLabel(graphicPanel, "Target Framerate DropDown Variant", english ? "Target frame rate" : "目标帧率");
            SetLabel(graphicPanel, "VSync Toggle Variant", english ? "VSync" : "垂直同步");
            SetLabel(graphicPanel, "DisplaySpeed", english ? "Display speed" : "显示速度");
            SetLabel(graphicPanel, "SpeedFontSize", english ? "Speed font size" : "速度字号");
            SetLabel(graphicPanel, "Anisotropic", english ? "Anisotropic filtering" : "各向异性过滤");
            SetLabel(graphicPanel, "brightness", english ? "Brightness (inactive)" : "亮度（未接入）");
            SetLabel(graphicPanel, "ScreenPercentage", english ? "Render scale" : "渲染比例");
            SetLabel(graphicPanel, "ShowTimerRow", english ? "Show timer" : "显示计时");
            SetLabel(graphicPanel, "ShowMovementDataRow", english ? "Show movement data" : "显示移动数据");
            SetLabel(graphicPanel, "ShowTipsRow", english ? "Control tips" : "操作提示");
            SetLabel(graphicPanel, "EnglishRow", english ? "English" : "English / 英语");
            SetLabel(graphicPanel, "ReduceMotionRow", english ? "Reduce motion" : "减少动画");
            SetLabel(graphicPanel, "HighContrastRow", english ? "High contrast" : "高对比度");
            SetLabel(graphicPanel, "AutoSaveRow", english ? "Autosave progress" : "自动保存进度");
            SetLabel(controlPanel, "AutoBhop", english ? "Auto-bhop (legacy; unused)" : "旧版自动连跳偏好（当前移动未读取）");
            SetLabel(controlPanel, "MiddleWheelJump", english ? "Wheel jump (legacy; unused)" : "旧版滚轮跳跃偏好（当前移动未读取）");
            SetLabel(controlPanel, "Sensitivity", english ? "Mouse sensitivity" : "鼠标灵敏度");
            SetLabel(audioPanel, "Game", english ? "Master volume" : "主音量");
            SetLabel(audioPanel, "Shoot", english ? "Effects volume" : "效果音量");
            SetLabel(audioPanel, "BGM", english ? "Music volume" : "背景音乐音量");
            SetLabel(audioPanel, "SubtitlesRow", english ? "Show subtitles" : "显示字幕");
            SetText(transform.Find("Title"), english ? "Game Settings" : "游戏设置");
            SetButtonText(transform.Find("Button_Graph"), english ? "Graphics" : "图形");
            SetButtonText(transform.Find("Button_Control"), english ? "Controls" : "控制");
            SetButtonText(transform.Find("Button_Audio"), english ? "Audio" : "音频");
            SetButtonText(transform.Find("Button_Back"), english ? "Cancel" : "取消");
            SetButtonText(transform.Find("ApplyButton"), english ? "Apply" : "应用");
            SetButtonText(transform.Find("Button_Defaults"), english ? "Defaults" : "恢复默认");
            foreach (var pair in originalFonts)
            {
                if (pair.Key == null) continue;
                bool needsLocalizedFont = !english && (pair.Key.GetComponentInParent<Dropdown>(true) != null ||
                    (pair.Key.text ?? string.Empty).Any(c => c >= 0x2e80 && c <= 0xffef));
                var font = needsLocalizedFont && localizedFont != null ? localizedFont : pair.Value;
                if (font != null && pair.Key.font != font) pair.Key.font = font;
            }
        }

        private void SetDropdown(string rowName, string[] labels, int value)
        {
            var row = FindNamed(graphicPanel, rowName);
            if (row != null) row.gameObject.SetActive(true);
            var dropdown = FindDropdown(rowName);
            if (dropdown == null) return;
            dropdown.ClearOptions();
            dropdown.AddOptions((labels ?? Array.Empty<string>()).ToList());
            dropdown.SetValueWithoutNotify(labels == null || labels.Length == 0 ? 0 : Mathf.Clamp(value, 0, labels.Length - 1));
            dropdown.RefreshShownValue();
        }

        private void BindDropdown(string rowName, Action<int> onChanged)
        {
            var dropdown = FindDropdown(rowName);
            if (dropdown == null) return;
            dropdown.onValueChanged.RemoveAllListeners();
            dropdown.onValueChanged.AddListener(value => onChanged?.Invoke(value));
        }

        private Dropdown FindDropdown(string rowName)
        {
            var row = FindNamed(graphicPanel, rowName);
            return row != null ? row.GetComponentInChildren<Dropdown>(true) : null;
        }

        private void BindToggle(Transform panel, string rowName, Action<bool> onChanged)
        {
            var row = FindNamed(panel, rowName);
            var toggle = row != null ? row.GetComponentsInChildren<Toggle>(true).FirstOrDefault(x => x.gameObject.name == "Toggle") : null;
            if (toggle == null) return;
            toggle.onValueChanged.RemoveAllListeners();
            toggle.onValueChanged.AddListener(value => onChanged?.Invoke(value));
        }

        private void SetToggle(Transform panel, string rowName, bool value)
        {
            var row = FindNamed(panel, rowName);
            var toggle = row != null ? row.GetComponentsInChildren<Toggle>(true).FirstOrDefault(x => x.gameObject.name == "Toggle") : null;
            if (toggle != null) toggle.SetIsOnWithoutNotify(value);
        }

        private void BindSlider(Transform panel, string rowName, Action<float> onChanged)
        {
            var row = FindNamed(panel, rowName);
            var slider = row != null ? row.GetComponentInChildren<Slider>(true) : null;
            if (slider == null) return;
            slider.onValueChanged.RemoveAllListeners();
            slider.onValueChanged.AddListener(value => onChanged?.Invoke(value));
        }

        private void SetSlider(Transform panel, string rowName, float value)
        {
            var row = FindNamed(panel, rowName);
            var slider = row != null ? row.GetComponentInChildren<Slider>(true) : null;
            if (slider != null) slider.SetValueWithoutNotify(Mathf.Clamp(value, slider.minValue, slider.maxValue));
        }

        private void BindSliderByName(Transform panel, string contains, Action<float> onChanged)
        {
            var slider = FindNamedContaining(panel, contains)?.GetComponentInChildren<Slider>(true);
            if (slider == null) return;
            slider.onValueChanged.RemoveAllListeners();
            slider.onValueChanged.AddListener(value => onChanged?.Invoke(value));
        }

        private void SetSliderRange(Transform panel, string contains, float minimum, float maximum)
        {
            var slider = FindNamedContaining(panel, contains)?.GetComponentInChildren<Slider>(true);
            if (slider == null) return;
            slider.minValue = minimum;
            slider.maxValue = maximum;
        }

        private void SetSliderByName(Transform panel, string contains, float value)
        {
            var slider = FindNamedContaining(panel, contains)?.GetComponentInChildren<Slider>(true);
            if (slider != null) slider.SetValueWithoutNotify(Mathf.Clamp(value, slider.minValue, slider.maxValue));
        }

        private void UpdateSettings(Action<LuoGlobalSettingsData> update)
        {
            owner?.UpdateSettingsDraft(update);
        }

        public LuoGlobalSettingsData GetSettingsDraftSnapshot()
        {
            return owner != null ? owner.GetSettingsDraftSnapshot() : null;
        }

        public bool TryUpdateSettingsDraft(Action<LuoGlobalSettingsData> update)
        {
            if (GetSettingsDraftSnapshot() == null) return false;
            owner.UpdateSettingsDraft(update);
            return true;
        }

        private static string[] UpscalingLabels(bool english) => english
            ? new[] { "Auto", "FSR 1.0", "STP" }
            : new[] { "自动", "FSR 1.0", "STP" };

        private static int[] GetSupportedMsaaSamples()
        {
            var samples = new List<int> { 0 };
            if (SystemInfo.supportsMultisampledTextures <= 0) return samples.ToArray();
            var descriptor = new RenderTextureDescriptor(64, 64, RenderTextureFormat.Default, 24);
            foreach (int requested in new[] { 2, 4, 8 })
            {
                descriptor.msaaSamples = requested;
                if (SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor) == requested)
                    samples.Add(requested);
            }
            return samples.ToArray();
        }

        private static string[] MSAALabels(bool english, int[] samples) => (samples ?? Array.Empty<int>())
            .Select(value => value == 0 ? (english ? "Off" : "关闭") : value + "×").ToArray();

        private static int MsaaIndex(int current, int[] supportedSamples)
        {
            int index = Array.IndexOf(supportedSamples, current);
            if (index >= 0) return index;
            int selected = 0;
            for (int i = 0; i < supportedSamples.Length; i++)
                if (supportedSamples[i] <= current) selected = i;
            return selected;
        }

        private static int UpscalingIndex(int legacyValue) => legacyValue switch
        {
            (int)SpaceshipOptions.UpsamplingMethod.CAS => 1,
            (int)SpaceshipOptions.UpsamplingMethod.TAAU => 2,
            (int)SpaceshipOptions.UpsamplingMethod.EASU_FSR => 1,
            _ => 0
        };

        private static int UpscalingValue(int visibleIndex) => Mathf.Clamp(visibleIndex, 0, 2) switch
        {
            1 => (int)SpaceshipOptions.UpsamplingMethod.EASU_FSR,
            2 => (int)SpaceshipOptions.UpsamplingMethod.TAAU,
            _ => (int)SpaceshipOptions.UpsamplingMethod.CatmullRom
        };

        private static string[] FullScreenLabels(bool english) => english
            ? new[] { "Exclusive fullscreen", "Fullscreen window", "Maximized window", "Window" }
            : new[] { "独占全屏", "全屏窗口", "最大化窗口", "窗口" };

        private static string[] AntiAliasingLabels(bool english) => english
            ? new[] { "Off", "FXAA", "SMAA", "TAA" }
            : new[] { "关闭", "FXAA", "SMAA", "TAA" };

        private static string[] QualityNames(bool english)
        {
            var names = QualitySettings.names;
            if (names == null || names.Length == 0) return new[] { english ? "Default" : "默认" };
            return names.Select(name => LocalizeQualityName(name, english)).ToArray();
        }

        private static string LocalizeQualityName(string name, bool english)
        {
            switch ((name ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "very low": case "最低": case "极低": return english ? "Very Low" : "极低";
                case "low": case "低": return english ? "Low" : "低";
                case "medium": case "normal": case "中": case "中等": return english ? "Medium" : "中等";
                case "performant": case "性能优先": return english ? "Performant" : "性能优先";
                case "balanced": case "均衡": return english ? "Balanced" : "均衡";
                case "high": case "高": return english ? "High" : "高";
                case "very high": case "极高": return english ? "Very High" : "极高";
                case "ultra": case "超高": return english ? "Ultra" : "超高";
                case "high fidelity": case "高保真": return english ? "High Fidelity" : "高保真";
                case "mobile": case "移动": case "移动端": return english ? "Mobile" : "移动端";
                default: return name;
            }
        }

        private static string[] FrameRateNames(bool english) => FrameRateChoices
            .Select(x => x < 0 ? (english ? "Unlimited" : "不限") : x + " FPS").ToArray();

        private static Resolution[] Resolutions()
        {
            return (Screen.resolutions ?? Array.Empty<Resolution>())
                .GroupBy(x => new Vector2Int(x.width, x.height)).Select(x => x.First())
                .OrderByDescending(x => x.width).ThenByDescending(x => x.height).ToArray();
        }

        private static string[] ResolutionNames() => Resolutions()
            .Select(x => $"{x.width} × {x.height}").ToArray();

        private static int ResolutionIndex(LuoGlobalSettingsData settings)
        {
            var resolutions = Resolutions();
            int index = Array.FindIndex(resolutions, x => x.width == settings.resolutionWidth && x.height == settings.resolutionHeight);
            return Mathf.Max(0, index);
        }

        private struct DisplayRefreshRate
        {
            public readonly int Numerator;
            public readonly int Denominator;
            public double Value => Denominator > 0 ? Numerator / (double)Denominator : 0d;

            public DisplayRefreshRate(int numerator, int denominator)
            {
                Numerator = numerator;
                Denominator = denominator;
            }
        }

        private static DisplayRefreshRate[] RefreshRates(LuoGlobalSettingsData settings)
        {
            var rates = (Screen.resolutions ?? Array.Empty<Resolution>())
                .Where(x => settings == null || (x.width == settings.resolutionWidth && x.height == settings.resolutionHeight))
                .Select(x => new DisplayRefreshRate((int)x.refreshRateRatio.numerator, (int)x.refreshRateRatio.denominator))
                .Where(x => x.Numerator > 0 && x.Denominator > 0)
                .GroupBy(x => x.Numerator + "/" + x.Denominator, StringComparer.Ordinal)
                .Select(x => x.First())
                .OrderBy(x => x.Value)
                .ToArray();
            if (rates.Length > 0) return rates;

            var current = Screen.currentResolution.refreshRateRatio;
            return new[] { new DisplayRefreshRate((int)current.numerator, (int)current.denominator) };
        }

        private static string[] RefreshRateNames(LuoGlobalSettingsData settings) => RefreshRates(settings)
            .Select(x => x.Value.ToString("0.##", CultureInfo.InvariantCulture) + " Hz").ToArray();

        private static int RefreshRateIndex(LuoGlobalSettingsData settings)
        {
            var rates = RefreshRates(settings);
            if (rates.Length == 0) return 0;

            if (settings.refreshRateNumerator > 0 && settings.refreshRateDenominator > 0)
            {
                int exactIndex = Array.FindIndex(rates, rate => rate.Numerator == settings.refreshRateNumerator &&
                    rate.Denominator == settings.refreshRateDenominator);
                if (exactIndex >= 0) return exactIndex;

                double storedValue = settings.refreshRateNumerator / (double)settings.refreshRateDenominator;
                int matchingIndex = Array.FindIndex(rates, rate => Math.Abs(rate.Value - storedValue) < 0.01d);
                if (matchingIndex >= 0) return matchingIndex;
            }

            int legacyIndex = Array.FindIndex(rates, rate => Mathf.RoundToInt((float)rate.Value) == settings.legacyRefreshRate);
            if (legacyIndex >= 0) return legacyIndex;

            double nearestDifference = double.MaxValue;
            int nearestIndex = 0;
            for (int i = 0; i < rates.Length; i++)
            {
                double difference = Math.Abs(rates[i].Value - settings.legacyRefreshRate);
                if (difference >= nearestDifference) continue;
                nearestDifference = difference;
                nearestIndex = i;
            }
            return nearestIndex;
        }

        private void SetLabel(Transform panel, string rowName, string text)
        {
            var row = FindNamed(panel, rowName);
            var label = row != null ? row.GetComponentsInChildren<Text>(true).FirstOrDefault(x => x.gameObject.name == "Text") : null;
            if (label != null) label.text = text;
            var tmp = row != null ? row.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(x => x.gameObject.name == "Label") : null;
            if (tmp != null) tmp.text = text;
        }

        private static void SetButtonText(Transform buttonRoot, string value)
        {
            if (buttonRoot == null) return;
            var legacy = buttonRoot.GetComponentInChildren<Text>(true);
            if (legacy != null) legacy.text = value;
            var tmp = buttonRoot.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null) tmp.text = value;
        }

        private static void SetText(Transform root, string value)
        {
            if (root == null) return;
            var legacy = root.GetComponent<Text>();
            if (legacy != null) legacy.text = value;
            var tmp = root.GetComponent<TMP_Text>();
            if (tmp != null) tmp.text = value;
        }

        private static void BindButton(Transform buttonRoot, Action callback)
        {
            var button = buttonRoot != null ? buttonRoot.GetComponent<Button>() : null;
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => callback?.Invoke());
        }

        private static Transform FindNamed(Transform root, string name)
        {
            if (root == null || string.IsNullOrEmpty(name)) return null;
            var stack = new Stack<Transform>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var current = stack.Pop();
                if (string.Equals(current.name, name, StringComparison.OrdinalIgnoreCase)) return current;
                for (int i = current.childCount - 1; i >= 0; i--) stack.Push(current.GetChild(i));
            }
            return null;
        }

        private static Transform FindNamedContaining(Transform root, string text)
        {
            if (root == null) return null;
            var stack = new Stack<Transform>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var current = stack.Pop();
                if (current.name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0) return current;
                for (int i = current.childCount - 1; i >= 0; i--) stack.Push(current.GetChild(i));
            }
            return null;
        }
    }
}
