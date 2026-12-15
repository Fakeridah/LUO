using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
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
        private static readonly string[] FullScreenLabels = { "独占全屏", "全屏窗口", "最大化窗口", "窗口" };
        private static readonly string[] UpscalingLabels = { "Catmull-Rom", "CAS", "TAAU", "FSR EASU" };
        private static readonly string[] AntiAliasingLabels = { "关闭", "FXAA", "SMAA", "TAA" };
        private static readonly string[] KeyboardLabels = { "WASD", "IJKL", "ZQSD" };

        private LuoGameUI owner;
        private bool initialized;
        private Transform graphicPanel;
        private Transform controlPanel;
        private Transform audioPanel;

        public void Initialize(LuoGameUI gameUI)
        {
            owner = gameUI;
            if (initialized) return;
            initialized = true;

            graphicPanel = transform.Find("GraphicPanel");
            controlPanel = transform.Find("ControlPanel");
            audioPanel = transform.Find("AudioPanel");
            BindNavigation();
            BindDisplayControls();
            BindAudioControls();
            BindControlControls();
            BindExtraSettings();
            BindRebindControls();
            Refresh();
            ShowPanel("GraphicPanel");
        }

        public void Refresh()
        {
            if (owner == null) return;
            var settings = owner.GetSettingsDraftSnapshot();
            if (settings == null) return;

            SetDropdown("Full Screen Mode DropDown Variant", FullScreenLabels, settings.fullscreenMode);
            SetDropdown("Quality DropDown Variant", QualityNames(), settings.qualityLevel);
            SetDropdown("Refresh Rate Dropdown Variant", RefreshRateNames(settings), RefreshRateIndex(settings));
            SetDropdown("Resolution DropDown Variant", ResolutionNames(), ResolutionIndex(settings));
            SetDropdown("URP AntiAliasing Dropdown Variant", AntiAliasingLabels, settings.legacyAntiAliasing);
            SetDropdown("Upscaling Method DropDown", UpscalingLabels, settings.upsamplingMethod);
            SetDropdown("FPS control Dropdown Variant", KeyboardLabels, settings.fpsKeyboardScheme);
            SetDropdown("Target Framerate DropDown Variant", FrameRateNames(), Array.IndexOf(FrameRateChoices, settings.legacyTargetFrameRate));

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
        }

        private void BindNavigation()
        {
            BindButton(transform.Find("Button_Graph"), () => ShowPanel("GraphicPanel"));
            BindButton(transform.Find("Button_Control"), () => ShowPanel("ControlPanel"));
            BindButton(transform.Find("Button_Audio"), () => ShowPanel("AudioPanel"));
            BindButton(transform.Find("Button_Back"), () => owner?.MenuBack());
            BindButton(transform.Find("ApplyButton"), () => owner?.ApplySettingsDraft());
            BindButton(transform.Find("Button_Defaults"), () => owner?.ResetSettingsDraft());
            BindButton(transform.Find("DeleteProgressButton"), () => owner?.RequestDeleteProgress());
            BindButton(FindNamed(controlPanel, "Button_Reset"), () => owner?.ResetBindingsDraft());
        }

        private void BindDisplayControls()
        {
            BindDropdown("Full Screen Mode DropDown Variant", value => UpdateSettings(s => s.fullscreenMode = value));
            BindDropdown("Quality DropDown Variant", value => UpdateSettings(s => s.qualityLevel = value));
            BindDropdown("Refresh Rate Dropdown Variant", value =>
            {
                int[] rates = RefreshRates(owner.GetSettingsDraftSnapshot());
                if (rates.Length > 0) UpdateSettings(s => s.legacyRefreshRate = rates[Mathf.Clamp(value, 0, rates.Length - 1)]);
            });
            BindDropdown("Resolution DropDown Variant", value =>
            {
                var resolutions = Resolutions();
                if (resolutions.Length > 0)
                {
                    var resolution = resolutions[Mathf.Clamp(value, 0, resolutions.Length - 1)];
                    UpdateSettings(s => { s.resolutionWidth = resolution.width; s.resolutionHeight = resolution.height; });
                    var settings = owner.GetSettingsDraftSnapshot();
                    SetDropdown("Refresh Rate Dropdown Variant", RefreshRateNames(settings), RefreshRateIndex(settings));
                }
            });
            BindDropdown("URP AntiAliasing Dropdown Variant", value => UpdateSettings(s => s.legacyAntiAliasing = value));
            BindDropdown("Upscaling Method DropDown", value => UpdateSettings(s => s.upsamplingMethod = value));
            BindDropdown("FPS control Dropdown Variant", value => UpdateSettings(s => s.fpsKeyboardScheme = value));
            BindDropdown("Target Framerate DropDown Variant", value => UpdateSettings(s => s.legacyTargetFrameRate = FrameRateChoices[Mathf.Clamp(value, 0, FrameRateChoices.Length - 1)]));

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
            BindSlider(controlPanel, "Sensitivity", value => UpdateSettings(s => s.sensitivity = value));
            BindToggle(controlPanel, "AutoBhop", value => UpdateSettings(s => s.autoBhop = value));
            BindToggle(controlPanel, "MiddleWheelJump", value => UpdateSettings(s => s.middleWheelJump = value));
        }

        private void BindExtraSettings()
        {
            BindToggle(graphicPanel, "ShowTimerRow", value => UpdateSettings(s => s.showTimer = value));
            BindToggle(graphicPanel, "ShowMovementDataRow", value => UpdateSettings(s => s.showMovementData = value));
            BindToggle(graphicPanel, "ShowTipsRow", value => UpdateSettings(s => s.showTips = value));
            BindToggle(graphicPanel, "EnglishRow", value =>
            {
                UpdateSettings(s => s.english = value);
                ApplyLanguage(value);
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
                bindingUi.actionReference = InputActionReference.Create(action);
                bindingUi.bindingId = action.bindings[bindingIndex].id.ToString();
                var trigger = FindNamed(row, "TriggerRebindButton")?.GetComponent<Button>();
                var reset = FindNamed(row, "ResetToDefaultButton")?.GetComponent<Button>();
                if (trigger != null)
                {
                    trigger.onClick.RemoveAllListeners();
                    trigger.onClick.AddListener(bindingUi.StartInteractiveRebind);
                }
                if (reset != null)
                {
                    reset.onClick.RemoveAllListeners();
                    reset.onClick.AddListener(bindingUi.ResetToDefault);
                }
            }
        }

        private void ShowPanel(string panelName)
        {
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
            SetLabel(graphicPanel, "Upscaling Method DropDown", english ? "Upscaling method" : "升频方式");
            SetLabel(graphicPanel, "FPS control Dropdown Variant", english ? "Keyboard scheme" : "键盘方案");
            SetLabel(graphicPanel, "Target Framerate DropDown Variant", english ? "Target frame rate" : "目标帧率");
            SetLabel(graphicPanel, "VSync Toggle Variant", english ? "VSync" : "垂直同步");
            SetLabel(graphicPanel, "DisplaySpeed", english ? "Display speed" : "显示速度");
            SetLabel(graphicPanel, "SpeedFontSize", english ? "Speed font size" : "速度字号");
            SetLabel(graphicPanel, "Anisotropic", english ? "Anisotropic filtering" : "各向异性过滤");
            SetLabel(graphicPanel, "brightness", english ? "Brightness" : "亮度");
            SetLabel(graphicPanel, "ShowTimerRow", english ? "Show timer" : "显示计时");
            SetLabel(graphicPanel, "ShowMovementDataRow", english ? "Show movement data" : "显示移动数据");
            SetLabel(graphicPanel, "ShowTipsRow", english ? "Control tips" : "操作提示");
            SetLabel(graphicPanel, "EnglishRow", english ? "English" : "English / 英语");
            SetLabel(graphicPanel, "ReduceMotionRow", english ? "Reduce motion" : "减少动画");
            SetLabel(graphicPanel, "HighContrastRow", english ? "High contrast" : "高对比度");
            SetLabel(graphicPanel, "AutoSaveRow", english ? "Autosave progress" : "自动保存进度");
            SetLabel(controlPanel, "AutoBhop", english ? "Legacy auto-bhop preference" : "旧版自动连跳偏好");
            SetLabel(controlPanel, "MiddleWheelJump", english ? "Legacy wheel-jump preference" : "旧版滚轮跳跃偏好");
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
            SetButtonText(transform.Find("DeleteProgressButton"), english ? "Delete progress" : "删除本地进度");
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

        private static string[] QualityNames()
        {
            var names = QualitySettings.names;
            return names != null && names.Length > 0 ? names : new[] { "Default" };
        }

        private static string[] FrameRateNames() => FrameRateChoices.Select(x => x < 0 ? "不限" : x + " FPS").ToArray();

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

        private static int[] RefreshRates(LuoGlobalSettingsData settings)
        {
            var rates = (Screen.resolutions ?? Array.Empty<Resolution>())
                .Where(x => settings == null || (x.width == settings.resolutionWidth && x.height == settings.resolutionHeight))
                .Select(x => Mathf.RoundToInt((float)x.refreshRateRatio.value)).Where(x => x > 0).Distinct().OrderBy(x => x).ToArray();
            if (rates.Length > 0) return rates;
            return new[] { Mathf.Max(1, Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value)) };
        }

        private static string[] RefreshRateNames(LuoGlobalSettingsData settings) => RefreshRates(settings).Select(x => x + " Hz").ToArray();

        private static int RefreshRateIndex(LuoGlobalSettingsData settings)
        {
            var rates = RefreshRates(settings);
            int index = Array.IndexOf(rates, settings.legacyRefreshRate);
            return Mathf.Max(0, index);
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
