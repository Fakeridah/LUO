using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Legacy = LUO.GameFramework.LuoLegacySettingsPanel;

namespace LUO.GameFramework
{
    public sealed partial class LuoGameUI
    {
        private int approvedSettingsTab = 1, approvedAtlasTab, approvedRecordsTab;
        private string approvedSearch = "", approvedAtlasId, approvedRecordId;
        private string approvedAtlasCategory = "", approvedRecordCategory = "", approvedRecordChapter = "";
        private int approvedRecordStatus;
        private bool approvedAtlasReading;
        private readonly Stack<string> approvedAtlasHistory = new Stack<string>();
        private LuoApprovedMenuView Approved => menuPrefabView.Approved;
        private string A(string zh, string en) => (page == Page.Settings ? workingSettings?.english == true : English) ? en : zh;
        private bool Reduced => services?.Settings?.Global?.reduceMotion == true;

        private static LuoMenuItemData ActionRow(string label, Action action, bool accent = false, bool enabled = true)
        {
            string key = null;
            if (label.StartsWith("Esc  ", StringComparison.Ordinal)) { key = "ESC"; label = label.Substring(5); }
            else if (label.StartsWith("R  ", StringComparison.Ordinal)) { key = "R"; label = label.Substring(3); }
            if (label.EndsWith("  ↵", StringComparison.Ordinal)) { key = "Enter"; label = label.Substring(0, label.Length - 3); }
            return new LuoMenuItemData { label = label, keyHint = key, activate = action, accent = accent, enabled = enabled };
        }

        private LuoMenuItemData BackRow() => ActionRow(A("Esc  返回", "Esc  Back"), MenuBack);
        private static LuoMenuItemData Detail(string title, string text, Sprite image = null, bool art = false) =>
            new LuoMenuItemData { title = title, description = text, image = image, artwork = art };

        private void RenderApproved()
        {
            if (services == null) services = LuoGameServices.Instance;
            if (!menuPrefabView.gameObject.activeSelf) menuPrefabView.gameObject.SetActive(true);
            Approved.gameObject.SetActive(true);
            Approved.SetHighContrast(page == Page.Settings
                ? workingSettings?.highContrast ?? services?.Settings?.Global?.highContrast == true
                : services?.Settings?.Global?.highContrast == true);
            window.gameObject.SetActive(false);
            if (menuBackdrop != null) menuBackdrop.SetActive(false);
            if (backdropTint != null) backdropTint.SetActive(false);
            if (headerRoot != null) headerRoot.SetActive(false);
            if (footerText != null) footerText.gameObject.SetActive(false);
            if (loadingRoot != null) loadingRoot.SetActive(false);
            menuPrefabView.SetInputAllowed(!externalInputContextBlocked);
            Approved.SetBlocked(externalInputContextBlocked);

            switch (page)
            {
                case Page.Main: ApprovedHome(); break;
                case Page.Chapters: ApprovedChapters(); break;
                case Page.Settings: ApprovedSettings(); break;
                case Page.LevelSettings: ApprovedEntry(); break;
                case Page.Atlas: ApprovedAtlas(); break;
                case Page.Records: ApprovedRecords(); break;
                case Page.Pause: ApprovedPause(); break;
                case Page.About:
                    Approved.ShowSecondary("about", A("关于游戏", "About"), "ABOUT", null, 0, null,
                        new[] { ActionRow(A("项目介绍", "Project"), null), ActionRow(A("当前内容", "Current content"), null) },
                        new[] { BackRow() }, Detail("LUO", A("空间、渲染与运动系统的测试框架。\n\n当前内容包含测试场景 A / B / C。\n版本 0.1 · Unity 6.6", "A framework for spatial, rendering and movement experiments.\n\nCurrent content: Test A / B / C.\nVersion 0.1 · Unity 6.6")), Reduced);
                    break;
                case Page.Technical: ApprovedTechnical(); break;
                case Page.Results: ApprovedResults(); break;
                case Page.Error:
                    Approved.ShowSecondary("error", A("加载失败", "Could not load"), "ERROR", null, 0, null,
                        new[] { Detail(A("失败原因", "Reason"), errorMessage) },
                        hasRetry ? new[] { ActionRow(A("返回主菜单", "Main menu"), () => services.ReturnToMainMenu()), ActionRow(A("重试  ↵", "Retry  ↵"), () => services.RetryFailedTransition(), true) }
                                 : new[] { ActionRow(A("返回主菜单  ↵", "Main menu  ↵"), () => services.ReturnToMainMenu(), true) },
                        Detail(A("加载失败", "Could not load"), errorMessage), Reduced);
                    break;
                case Page.Confirm:
                    Approved.ShowConfirmation(A("确认操作", "Confirm action"), confirmMessage, GoBack, ExecuteConfirm);
                    if (pendingDisplaySettings != null) Approved.UpdateCountdown(Mathf.CeilToInt(displayConfirmRemaining), English);
                    break;
            }
        }

        private void ApprovedHome()
        {
            var last = services?.Catalog?.FindLevel(services.Progress.LastLevelId);
            bool canContinue = last != null && services.Catalog.IsPublishedAndUnlocked(last, services.Progress, out _, English)
                && !string.IsNullOrWhiteSpace(last.scenePath);
            Approved.ShowHome(new[] { A("继续游戏", "Continue"), A("章节选择", "Chapter Select"), A("渲染图鉴", "Render Atlas"),
                A("游戏记录", "Records"), A("游戏设置", "Game Settings"), A("关于游戏", "About"), A("退出游戏", "Quit") }, n =>
            {
                switch (n)
                {
                    case 0: MenuContinue(); break;
                    case 1: ShowChapterBrowser(); break;
                    case 2: MenuOpenAtlas(); break;
                    case 3: MenuOpenRecords(); break;
                    case 4: MenuOpenSettings(); break;
                    case 5: MenuOpenAbout(); break;
                    case 6: MenuQuit(); break;
                }
            }, canContinue, Reduced, English);
        }

        private LuoMenuItemData Choice(string label, string[] options, int selected, Action<int> set, string description,
            bool art = false, bool enabled = true, bool dropdown = true)
        {
            options ??= Array.Empty<string>();
            int n = options.Length == 0 ? 0 : Mathf.Clamp(selected, 0, options.Length - 1);
            void Change(int value) { if (options.Length == 0) return; set(value); Render(); }
            return new LuoMenuItemData
            {
                label = label, title = label, description = description, artwork = art, enabled = enabled && options.Length > 0,
                value = options.Length > 0 ? options[n] : "—", options = dropdown && options.Length > 0 ? options : null,
                optionIndex = n, choose = Change,
                previous = options.Length > 1 ? () => Change((n + options.Length - 1) % options.Length) : null,
                next = options.Length > 1 ? () => Change((n + 1) % options.Length) : null,
                activate = options.Length > 1 ? () => Change((n + 1) % options.Length) : null
            };
        }

        private LuoMenuItemData ToggleRow(string label, bool value, Action<bool> set, string description) =>
            Choice(label, new[] { A("关闭", "Off"), A("开启", "On") }, value ? 1 : 0, i => set(i == 1), description, dropdown: false);

        private LuoMenuItemData SliderRow(string label, float value, Action<float> set, string description, Func<float, string> format)
        {
            return new LuoMenuItemData { label = label, title = label, description = description,
                value = format(value), fraction = Mathf.Clamp01(value), slider = set, format = format };
        }

        private void ApprovedSettings()
        {
            workingSettings ??= services.Settings.CloneGlobal();
            var s = workingSettings;
            var rows = new List<LuoMenuItemData>();
            var names = new[] { A("显示", "Display"), A("图形", "Graphics"), A("声音", "Audio"),
                A("操作", "Controls"), A("界面", "Interface"), A("辅助功能", "Accessibility") };
            switch (approvedSettingsTab)
            {
                case 0:
                {
                    var modes = new[] { FullScreenMode.ExclusiveFullScreen, FullScreenMode.FullScreenWindow,
                        FullScreenMode.MaximizedWindow, FullScreenMode.Windowed };
                    int mode = Array.FindIndex(modes, m => (int)m == s.fullscreenMode);
                    rows.Add(Choice(A("显示模式", "Display mode"), Legacy.FullScreenLabels(s.english), mode,
                        i => s.fullscreenMode = (int)modes[i], A("应用后可在 15 秒内确认或还原。", "Confirm the display mode within 15 seconds.")));
                    var resolutions = Legacy.Resolutions();
                    rows.Add(Choice(A("分辨率", "Resolution"), Legacy.ResolutionNames(), Legacy.ResolutionIndex(s), i =>
                    {
                        s.resolutionWidth = resolutions[i].width; s.resolutionHeight = resolutions[i].height;
                        var rates = Legacy.RefreshRates(s);
                        var rate = rates[Legacy.RefreshRateIndex(s)];
                        s.refreshRateNumerator = rate.Numerator; s.refreshRateDenominator = rate.Denominator;
                        s.legacyRefreshRate = Mathf.RoundToInt((float)rate.Value);
                    }, A("选择显示器支持的分辨率。", "Choose a resolution supported by the display.")));
                    var refresh = Legacy.RefreshRates(s);
                    rows.Add(Choice(A("刷新率", "Refresh rate"), Legacy.RefreshRateNames(s), Legacy.RefreshRateIndex(s), i =>
                    {
                        s.refreshRateNumerator = refresh[i].Numerator; s.refreshRateDenominator = refresh[i].Denominator;
                        s.legacyRefreshRate = Mathf.RoundToInt((float)refresh[i].Value);
                    }, A("按分辨率列出刷新率，保留小数刷新率。", "Refresh rates for the selected resolution, including fractional rates.")));
                    var fps = Legacy.FrameRateChoices;
                    rows.Add(Choice(A("帧率上限", "Frame limit"), Legacy.FrameRateNames(s.english), Array.IndexOf(fps, s.legacyTargetFrameRate),
                        i => s.legacyTargetFrameRate = fps[i], A("垂直同步开启时由显示器刷新率限制帧率。", "VSync can limit the frame rate to the display refresh rate.")));
                    rows.Add(ToggleRow(A("垂直同步", "VSync"), s.vSync, v => s.vSync = v,
                        A("将画面输出与显示器刷新同步。", "Synchronize frame presentation with the display.")));
                    break;
                }
                case 1:
                {
                    var qualityNames = Legacy.QualityNames(s.english);
                    int presetCount = qualityNames.Length;
                    bool customQuality = LuoRuntimeGraphicsOverrides.DiffersFromCurrentPreset(s);
                    if (customQuality)
                    {
                        Array.Resize(ref qualityNames, presetCount + 1);
                        qualityNames[presetCount] = A("自定义", "Custom");
                    }
                    rows.Add(Choice(A("画质预设", "Quality preset"), qualityNames, customQuality ? presetCount : s.qualityLevel,
                        i =>
                        {
                            if (i >= presetCount) return;
                            s.qualityLevel = i;
                            s.overrideShadowQuality = false;
                            s.overrideAmbientOcclusion = false;
                            s.overrideBloom = false;
                        }, A("选择预设会恢复独立阴影、环境光遮蔽和泛光的预设值。", "Selecting a preset restores its shadow, ambient occlusion and bloom values.")));
                    rows.Add(SliderRow(A("渲染比例", "Render scale"), (s.screenPercentage - 50) / 50f,
                        v => s.screenPercentage = Mathf.RoundToInt(50 + 50 * v),
                        A("调整 URP 内部渲染分辨率比例。", "Adjust the internal URP rendering scale."),
                        v => Mathf.RoundToInt(50 + 50 * v) + "%"));
                    var antiAliasing = Choice(A("抗锯齿", "Anti-aliasing"), Legacy.AntiAliasingLabels(s.english), s.legacyAntiAliasing,
                        i => s.legacyAntiAliasing = i, A("选择相机抗锯齿方式。", "Choose the camera anti-aliasing method."), true);
                    if (s.legacyAntiAliasing == 3)
                    {
                        antiAliasing.compareTaa = true;
                        antiAliasing.title = A("时间抗锯齿", "Temporal anti-aliasing") + "  <color=#FF8200>TAA</color>";
                        antiAliasing.description = A("结合历史帧，减少边缘锯齿与画面闪烁。", "Uses previous frames to reduce jagged edges and flicker.");
                    }
                    rows.Add(antiAliasing);
                    rows.Add(ToggleRow(A("各向异性过滤", "Anisotropic filtering"), s.anisotropicFiltering, v => s.anisotropicFiltering = v,
                        A("改善倾斜表面的纹理清晰度。", "Improve texture clarity on angled surfaces.")));
                    if (LuoRuntimeGraphicsOverrides.TryGetShadowResolution(out int shadowResolution))
                    {
                        int shadow = s.overrideShadowQuality ? s.shadowQuality : shadowResolution >= 4096 ? 2 : shadowResolution >= 2048 ? 1 : 0;
                        rows.Add(Choice(A("阴影质量", "Shadow quality"), s.english
                            ? new[] { "Low", "Medium", "High", "Preset" } : new[] { "低", "中", "高", "跟随预设" }, shadow,
                            i => { s.overrideShadowQuality = i != 3; if (i != 3) s.shadowQuality = i; },
                            A("调整主光源与附加光源的阴影贴图分辨率。", "Adjust main and additional light shadow-map resolution.")));
                    }
                    else rows.Add(new LuoMenuItemData { label = A("阴影质量", "Shadow quality"), value = A("当前管线不可用", "Unavailable"),
                        title = A("阴影质量", "Shadow quality"), description = A("当前渲染管线不支持独立调整。", "The current rendering pipeline cannot adjust this setting."), enabled = false });
                    rows.Add(FeatureRow(A("环境光遮蔽", "Ambient occlusion"), "AmbientOcclusion"));
                    rows.Add(FeatureRow(A("泛光", "Bloom"), "Bloom"));
                    int[] msaa = Legacy.GetSupportedMsaaSamples();
                    bool locked = services.CurrentLevel?.forceAntiAliasing == true;
                    if (locked) rows.Add(new LuoMenuItemData { label = A("多重采样", "MSAA"), value = services.CurrentLevel.forcedAntiAliasing + "×",
                        title = A("多重采样", "MSAA"), description = A("本关强制指定多重采样。", "This level forces the MSAA value."), enabled = false });
                    else rows.Add(Choice(A("多重采样", "MSAA"), Legacy.MSAALabels(s.english, msaa), Legacy.MsaaIndex(s.antiAliasing, msaa),
                        i => s.antiAliasing = msaa[i], A("独立于相机抗锯齿的多重采样。", "Multisampling is separate from camera anti-aliasing."), enabled: msaa.Length > 1));
                    rows.Add(Choice(A("升频", "Upscaling"), s.english ? new[] { "Auto", "FSR", "STP" } : new[] { "自动", "FSR", "STP" },
                        Legacy.UpscalingIndex(s.upsamplingMethod), i => s.upsamplingMethod = Legacy.UpscalingValue(i),
                        A("选择 URP 渲染比例使用的升频方式。", "Choose the upscaling method used with render scale.")));
                    break;
                }
                case 2:
                    rows.Add(SliderRow(A("主音量", "Master volume"), s.masterVolume, v => s.masterVolume = v,
                        A("调整游戏主音量。", "Adjust the game master volume."), Percent));
                    rows.Add(SliderRow(A("音乐音量", "Music volume"), s.musicVolume, v => s.musicVolume = v,
                        A("调整背景音乐音量。", "Adjust background music volume."), Percent));
                    rows.Add(SliderRow(A("射击音量", "Shooting volume"), s.effectsVolume, v => s.effectsVolume = v,
                        A("调整旧版射击音频组的音量。", "Adjust the legacy shooting audio group."), Percent));
                    rows.Add(ToggleRow(A("字幕", "Subtitles"), s.showSubtitles, v => s.showSubtitles = v,
                        A("显示语音字幕。", "Display spoken dialogue subtitles.")));
                    break;
                case 3:
                    rows.Add(SliderRow(A("灵敏度", "Sensitivity"), Mathf.InverseLerp(.01f, 2f, s.sensitivity),
                        v => s.sensitivity = Mathf.Lerp(.01f, 2f, v), A("调整视角灵敏度。", "Adjust view sensitivity."),
                        v => Mathf.Lerp(.01f, 2f, v).ToString("0.00")));
                    rows.Add(Choice(A("键盘布局", "Keyboard layout"), new[] { "WASD", "IJKL", "ZQSD" }, s.fpsKeyboardScheme,
                        i => s.fpsKeyboardScheme = i, A("保留旧版键盘布局偏好，当前玩家动作优先使用绑定表。", "The current player uses the action bindings before the legacy layout.")));
                    rows.Add(ToggleRow(A("自动连跳", "Auto bunny hop"), s.autoBhop, v => s.autoBhop = v,
                        A("保留旧版偏好。当前 KZ 运动由独立配置控制。", "Legacy preference. KZ movement uses its own configuration.")));
                    rows.Add(ToggleRow(A("滚轮跳跃", "Wheel jump"), s.middleWheelJump, v => s.middleWheelJump = v,
                        A("保留旧版滚轮跳跃偏好。", "Retains the legacy mouse-wheel jump preference.")));
                    foreach (var pair in new[] { ("Forward", A("前进", "Forward")), ("Back", A("后退", "Back")),
                        ("Left", A("向左", "Left")), ("Right", A("向右", "Right")), ("Jump", A("跳跃", "Jump")),
                        ("Crouch", A("蹲下", "Crouch")), ("Interact", A("交互", "Interact")), ("Chose", A("选择", "Choose")) })
                    {
                        var action = GetSettingsRebindActions()?.FindAction(pair.Item1, false);
                        string actionName = pair.Item1;
                        rows.Add(new LuoMenuItemData { label = pair.Item2, value = action?.GetBindingDisplayString() ?? "—",
                            title = pair.Item2, description = A("选择后按新键，Esc 取消。已占用的按键会保留原绑定。", "Press a new key or Esc to cancel. Conflicting keys keep the previous binding."),
                            enabled = action != null, activate = () => StartRebind(actionName) });
                    }
                    rows.Add(ActionRow(A("恢复默认按键", "Reset bindings"), ResetBindings));
                    break;
                case 4:
                    rows.Add(Choice(A("语言", "Language"), new[] { "简体中文", "English" }, s.english ? 1 : 0, i => s.english = i == 1,
                        A("切换菜单语言草稿。", "Change the draft menu language.")));
                    rows.Add(ToggleRow(A("显示速度", "Show speed"), s.showSpeed, v => s.showSpeed = v, A("显示玩家速度。", "Show player speed.")));
                    rows.Add(SliderRow(A("速度字号", "Speed text size"), Mathf.InverseLerp(.1f, 1, s.speedFontSize),
                        v => s.speedFontSize = Mathf.Lerp(.1f, 1, v), A("调整速度文字大小。", "Adjust speed text size."),
                        v => Percent(Mathf.Lerp(.1f, 1, v))));
                    rows.Add(ToggleRow(A("显示计时", "Show timer"), s.showTimer, v => s.showTimer = v, A("显示当前计时。", "Show the current timer.")));
                    rows.Add(ToggleRow(A("显示移动数据", "Movement data"), s.showMovementData, v => s.showMovementData = v, A("显示移动统计。", "Show movement statistics.")));
                    rows.Add(ToggleRow(A("操作提示", "Control tips"), s.showTips, v => s.showTips = v, A("显示操作提示。", "Show control hints.")));
                    rows.Add(ToggleRow(A("自动保存检查点", "Autosave checkpoints"), s.autoSave, v => s.autoSave = v, A("按关卡允许范围保存检查点。", "Save checkpoints where the level permits.")));
                    break;
                case 5:
                    rows.Add(ToggleRow(A("高对比度", "High contrast"), s.highContrast, v => s.highContrast = v,
                        A("提高界面文字与背景对比度。", "Increase text and background contrast.")));
                    rows.Add(ToggleRow(A("减少动态效果", "Reduce motion"), s.reduceMotion, v => s.reduceMotion = v,
                        A("减少菜单过渡和像素动画。", "Reduce menu transitions and pixel animation.")));
                    rows.Add(ActionRow(A("字幕设置", "Subtitle settings"), () => { approvedSettingsTab = 2; Render(); }));
                    rows.Add(ActionRow(A("速度字号", "Speed text size"), () => { approvedSettingsTab = 4; Render(); }));
                    break;
            }
            Approved.ShowSecondary("settings-" + approvedSettingsTab, A("游戏设置", "Game Settings"),
                $"SETTINGS / {approvedSettingsTab + 1:00}", names, approvedSettingsTab,
                i => { approvedSettingsTab = i; Render(); }, rows,
                new[] { BackRow(), ActionRow(A("R  恢复默认", "R  Defaults"), ResetSettingsDraftToDefaults),
                    ActionRow(A("应用更改  ↵", "Apply changes  ↵"), ApplySettings, true) },
                rows.FirstOrDefault(), s.reduceMotion);
        }

        private static string Percent(float value) => Mathf.RoundToInt(value * 100) + "%";

        private LuoMenuItemData FeatureRow(string label, string feature)
        {
            bool ao = feature == "AmbientOcclusion";
            bool available = ao ? LuoRuntimeGraphicsOverrides.TryGetAmbientOcclusion(out bool active)
                : LuoRuntimeGraphicsOverrides.TryGetBloom(out active);
            if (!available)
            {
                return new LuoMenuItemData { label = label, value = A("当前管线不可用", "Unavailable"), title = label,
                    description = A("当前相机或渲染器不支持此效果。", "The current camera or renderer does not support this effect."), enabled = false };
            }
            var s = workingSettings;
            if (ao)
                return ToggleRow(label, s.overrideAmbientOcclusion ? s.ambientOcclusion : active,
                    value => { s.overrideAmbientOcclusion = true; s.ambientOcclusion = value; },
                    A("调整 URP 渲染器的环境光遮蔽。", "Toggle ambient occlusion in the URP renderer."));
            return ToggleRow(label, s.overrideBloom ? s.bloom : active,
                value => { s.overrideBloom = true; s.bloom = value; },
                A("调整支持后处理相机的泛光。", "Toggle bloom for cameras with post-processing enabled."));
        }

        private string approvedCatalogSearch = "";
        private int approvedCatalogPage;
        private bool approvedCatalogLegacy;
        private const int CatalogPageSize = 50;

        private static bool IsRenderCatalogLevel(LuoLevelDefinition level) =>
            level?.stableId?.StartsWith("render.level.", StringComparison.Ordinal) == true;

        private void SelectCatalogCategory(string id)
        {
            approvedCatalogSearch = "";
            approvedCatalogPage = 0;
            Approved.ResetCatalogLevels();
            MenuSelectCategory(id);
        }

        private void ToggleCatalogSource()
        {
            approvedCatalogLegacy = !approvedCatalogLegacy;
            approvedCatalogSearch = "";
            approvedCatalogPage = 0;
            selectedCategoryId = selectedChapterId = selectedLevelId = null;
            Approved.ResetCatalogLevels();
            Render();
        }

        private void ApprovedChapters()
        {
            var categories = (services?.Catalog?.categories ?? Array.Empty<LuoCategoryDefinition>())
                .Where(c => c != null && (c.chapters ?? Array.Empty<LuoChapterDefinition>())
                    .Any(ch => ch != null && (ch.levels ?? Array.Empty<LuoLevelDefinition>())
                        .Any(l => l != null && IsRenderCatalogLevel(l) != approvedCatalogLegacy)))
                .OrderBy(c => c.sortOrder).ToArray();
            int ci = Array.FindIndex(categories, c => c.stableId == selectedCategoryId);
            if (ci < 0) ci = 0;
            var category = categories.ElementAtOrDefault(ci);
            selectedCategoryId = category?.stableId;
            var all = categories.SelectMany(c => (c.chapters ?? Array.Empty<LuoChapterDefinition>())
                .Where(ch => ch != null).OrderBy(ch => ch.sortOrder)
                .SelectMany(ch => (ch.levels ?? Array.Empty<LuoLevelDefinition>())
                    .Where(l => l != null && IsRenderCatalogLevel(l) != approvedCatalogLegacy)
                    .OrderBy(l => l.sortOrder).Select(l => (category: c, chapter: ch, level: l)))).ToArray();
            string query = (approvedCatalogSearch ?? "").Trim();
            bool searching = query.Length > 0;
            var matches = all.Where(x => searching
                ? (x.level.displayNumber + " " + x.level.GetName(English) + " " + x.category.GetName(English) + " " +
                   string.Join(" ", x.level.searchAliases ?? Array.Empty<string>()))
                   .IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                : x.category == category).ToArray();
            int pages = Mathf.Max(1, (matches.Length + CatalogPageSize - 1) / CatalogPageSize);
            approvedCatalogPage = Mathf.Clamp(approvedCatalogPage, 0, pages - 1);
            var visible = matches.Skip(approvedCatalogPage * CatalogPageSize).Take(CatalogPageSize).ToArray();
            int li = Array.FindIndex(visible, x => x.level.stableId == selectedLevelId);
            if (li < 0) li = 0;
            LuoLevelDefinition level = visible.Length == 0 ? null : visible[li].level;
            if (level != null)
            {
                selectedCategoryId = visible[li].category.stableId;
                selectedChapterId = visible[li].chapter.stableId;
                selectedLevelId = level.stableId;
                ci = Array.FindIndex(categories, c => c.stableId == selectedCategoryId);
            }
            else selectedLevelId = selectedChapterId = null;
            bool Playable(LuoLevelDefinition l) => services?.Catalog != null &&
                services.Catalog.IsPublishedAndUnlocked(l, services.Progress, out _, English);
            var rows = visible.Select(x =>
            {
                bool playable = Playable(x.level);
                return new LuoMenuItemData
                {
                    label = x.level.displayNumber + "  " + x.level.GetName(English),
                    value = playable ? A("可进入", "Ready") : string.IsNullOrWhiteSpace(x.level.scenePath)
                        ? A("未配置", "No map") : A("已锁定", "Locked"),
                    muted = !playable, accent = x.level.stableId == selectedLevelId,
                    activate = () =>
                    {
                        selectedCategoryId = x.category.stableId;
                        selectedChapterId = x.chapter.stableId;
                        selectedLevelId = x.level.stableId;
                        Render();
                    }
                };
            }).ToList();
            bool canEnter = Playable(level);
            string reason = "";
            if (level != null) services.Catalog.IsPublishedAndUnlocked(level, services.Progress, out reason, English);
            var detail = level == null
                ? Detail(A("没有匹配的关卡", "No matching levels"), A("尝试其他分类或搜索词。", "Try another category or search."))
                : Detail(level.displayNumber + "  " + level.GetName(English),
                    level.GetDescription(English) + (string.IsNullOrEmpty(reason) ? "" : "\n\n" + reason) +
                    (string.IsNullOrEmpty(level.GetTechnicalNotes(English)) ? "" : "\n\n" + level.GetTechnicalNotes(English)),
                    level.previewImage ?? visible[li].category.previewImage);
            detail.usePlaceholder = detail.image == null && canEnter;
            detail.placeholderLabel = A("预览图未配置", "No preview image");
            var actions = new List<LuoMenuItemData> { BackRow(),
                ActionRow(approvedCatalogLegacy ? A("渲染目录", "Render catalog") : A("原有目录", "Legacy catalog"), ToggleCatalogSource) };
            if (pages > 1)
            {
                actions.Add(ActionRow(A("上一页", "Previous"), () => { approvedCatalogPage--; selectedLevelId = null; Approved.ResetCatalogLevels(); Render(); }, enabled: approvedCatalogPage > 0));
                actions.Add(ActionRow($"{approvedCatalogPage + 1}/{pages}", null));
                actions.Add(ActionRow(A("下一页", "Next"), () => { approvedCatalogPage++; selectedLevelId = null; Approved.ResetCatalogLevels(); Render(); }, enabled: approvedCatalogPage + 1 < pages));
            }
            if (level != null)
                actions.Add(ActionRow(services.Progress.IsFavorite(level.stableId) ? A("取消收藏", "Unfavorite") : A("收藏", "Favorite"),
                    () => { services.Progress.ToggleFavorite(level.stableId); Render(); }));
            actions.Add(ActionRow(A("进入设置", "Entry settings"), () => MenuOpenLevelSettings(level?.stableId), enabled: canEnter));
            actions.Add(ActionRow(A("开始游戏  ↵", "Start  ↵"), () => MenuStartLevel(level?.stableId), true, canEnter));
            Approved.ShowSecondary("chapters", A("关卡选择", "Level Select"),
                searching ? $"SEARCH / {matches.Length}" : $"{ci + 1:00} / {categories.Length:00}  ·  {matches.Length}",
                categories.Select((c, i) => $"{i + 1:00}  {c.GetName(English)}").ToArray(), ci,
                i => { if (i >= 0 && i < categories.Length) SelectCatalogCategory(categories[i].stableId); },
                rows, actions, detail, Reduced, approvedCatalogSearch, value =>
                {
                    approvedCatalogSearch = value; approvedCatalogPage = 0; selectedLevelId = null;
                    Approved.ResetCatalogLevels(); Render();
                }, detail, A("搜索全部关卡", "Search all levels"),
                new[] { A("分类", "Categories"), A("关卡", "Levels"), A("关卡详情", "Details") });
            if (level != null) Approved.RevealCatalogLevel(li);
        }

        private void ApprovedEntry()
        {
            var level = FindSelectedLevel() ?? services?.CurrentLevel;
            if (level == null)
            {
                Approved.ShowSecondary("entry", A("进入设置", "Entry Settings"), "ENTRY", null, 0, null,
                    Array.Empty<LuoMenuItemData>(), new[] { BackRow() }, Detail("", A("请先选择关卡。", "Choose a level first.")), Reduced);
                return;
            }
            sessionDraft ??= LuoLevelSessionOptions.From(services.Settings.Global, level);
            var s = sessionDraft;
            var locations = new[] { level.startPointId }.Concat(level.checkpointIds ?? Array.Empty<string>())
                .Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var rows = new List<LuoMenuItemData>
            {
                new LuoMenuItemData { label = A("模式", "Mode"), value = A("标准", "Standard"), enabled = false,
                    title = A("模式", "Mode"), description = A("当前仅开放标准模式。", "Only Standard mode is available.") },
                Choice(A("出生位置", "Start position"), locations, Array.IndexOf(locations, s.startPointId),
                    i => s.startPointId = locations[i], A("选择本次游玩的起点或检查点。", "Choose a start or checkpoint for this session."), enabled: locations.Length > 1)
            };
            void Add(string zh, string en, bool current, bool allowed, bool forced, Action<bool> set)
            {
                var row = ToggleRow(A(zh, en), current, v => set(v),
                    allowed && !forced ? A("仅对本次游玩生效。", "Applies only to this session.") : A("本关强制指定或不允许覆盖。", "This level does not allow overriding this option."));
                row.enabled = allowed && !forced; rows.Add(row);
            }
            Add("显示计时", "Show timer", s.showTimer, level.allowTimerHudSetting, level.overrideTimerHud, v => { s.showTimer = v; s.overrideTimerSetting = true; });
            Add("显示速度", "Show speed", s.showSpeed, level.allowSpeedHudSetting, level.overrideSpeedHud, v => { s.showSpeed = v; s.overrideSpeedSetting = true; });
            Add("显示移动数据", "Movement data", s.showMovementData, level.allowMovementDataSetting, level.overrideMovementDataHud, v => { s.showMovementData = v; s.overrideMovementDataSetting = true; });
            Add("显示操作提示", "Control tips", s.showTips, level.allowTipsSetting, level.overrideTips, v => { s.showTips = v; s.overrideTipsSetting = true; });
            Add("自动保存检查点", "Autosave checkpoints", s.autoSave, level.allowAutoSaveSetting, false, v => { s.autoSave = v; s.overrideAutoSaveSetting = true; });
            bool playable = services.Catalog.IsPublishedAndUnlocked(level, services.Progress, out _, English) && !string.IsNullOrWhiteSpace(level.scenePath);
            Approved.ShowSecondary("entry", A("进入设置", "Entry Settings"), "ENTRY", null, 0, null, rows,
                new[] { BackRow(), ActionRow(A("恢复全局默认", "Use global defaults"), () => { sessionDraft = LuoLevelSessionOptions.From(services.Settings.Global, level); Render(); }),
                    ActionRow(A("开始游戏  ↵", "Start  ↵"), () => services.StartLevel(level.stableId, false, sessionDraft), true, playable) },
                Detail($"{level.displayNumber}  {level.GetName(English)}", level.GetDescription(English) + "\n\n" + level.GetTechnicalNotes(English), level.previewImage), Reduced);
        }

        private void ApprovedAtlas()
        {
            var utility = menuPrefabView.UtilityData;
            if (utility == null) return;
            var all = utility.GetAtlasRows();
            var categories = all.GroupBy(r => r.CategoryId).OrderBy(g => g.Min(r => r.CategorySortOrder)).ToArray();
            var categoryIds = new[] { "" }.Concat(categories.Select(g => g.Key)).ToArray();
            var categoryNames = new[] { A("全部分类", "All categories") }.Concat(categories.Select(g => utility.GetAtlasCategoryName(g.First(), English))).ToArray();
            IEnumerable<LuoLegacyUtilityPanel.AtlasItem> query = all;
            if (approvedAtlasTab == 1) query = query.Where(r => r.LastViewedTicks > 0).OrderByDescending(r => r.LastViewedTicks);
            if (approvedAtlasTab == 2) query = query.Where(r => r.Entry != null ? services.AtlasEntryState?.IsFavorite(r.Entry.entryId) == true : services.Progress.IsFavorite(r.Level.stableId));
            if (approvedAtlasTab == 3) query = query.Where(r => r.Entry != null ? services.AtlasEntryState?.IsRead(r.Entry.entryId) != true : services.Progress.GetLevel(r.Level.stableId)?.status != LuoProgressStatus.Completed);
            if (!string.IsNullOrEmpty(approvedAtlasCategory)) query = query.Where(r => r.CategoryId == approvedAtlasCategory);
            if (!string.IsNullOrWhiteSpace(approvedSearch)) query = query.Where(r => utility.Matches(r, approvedSearch.Trim()));
            var matches = query.OrderBy(r => r.CategorySortOrder).ThenBy(r => r.Number, StringComparer.OrdinalIgnoreCase).ToList();
            if (approvedAtlasTab == 1) matches = matches.OrderByDescending(r => r.LastViewedTicks).ToList();
            var selected = (approvedAtlasReading ? all : matches).FirstOrDefault(r => r.StableId == approvedAtlasId) ?? matches.FirstOrDefault();
            approvedAtlasId = selected?.StableId;
            var rows = new List<LuoMenuItemData>
            {
                Choice(A("分类", "Category"), categoryNames, Array.IndexOf(categoryIds, approvedAtlasCategory),
                    i => { approvedAtlasCategory = categoryIds[i]; approvedAtlasId = null; approvedAtlasReading = false; },
                    A("筛选图鉴分类。", "Filter the atlas by category."))
            };
            foreach (var item in matches)
            {
                var r = item;
                bool unlocked = r.Entry == null || utility.IsAtlasEntryUnlocked(r.Entry, out _, English);
                string reason = "";
                if (r.Entry != null) utility.IsAtlasEntryUnlocked(r.Entry, out reason, English);
                string description = r.Entry != null
                    ? unlocked ? (approvedAtlasReading && approvedAtlasId == r.StableId ? LuoLegacyUtilityPanel.FormatAtlasArticle(r.Entry, English) : r.Entry.GetSummary(English)) : reason
                    : r.Level.GetDescription(English) + "\n\n" + r.Level.GetTechnicalNotes(English);
                rows.Add(new LuoMenuItemData { label = $"{r.Number}  {r.GetName(English)}", title = $"{r.Number}  {r.GetName(English)}",
                    description = description, image = unlocked ? (r.Entry != null ? r.Entry.illustration : r.Level.previewImage) : null,
                    activate = () =>
                    {
                        approvedAtlasId = r.StableId; approvedAtlasReading = true;
                        if (r.Entry != null && unlocked) services.AtlasEntryState?.MarkViewed(r.Entry.entryId);
                        Render();
                    } });
            }
            if (matches.Count == 0) rows.Add(Detail(A("没有匹配的条目", "No matching entries"), A("清除搜索或调整分类。", "Clear search or change the category.")));
            bool favorite = selected != null && (selected.Entry != null ? services.AtlasEntryState?.IsFavorite(selected.Entry.entryId) == true : services.Progress.IsFavorite(selected.Level.stableId));
            var actions = new List<LuoMenuItemData> { BackRow() };
            if (selected != null)
            {
                actions.Add(ActionRow(favorite ? A("取消收藏", "Unfavorite") : A("收藏", "Favorite"), () =>
                {
                    if (selected.Entry != null) services.AtlasEntryState?.ToggleFavorite(selected.Entry.entryId);
                    else services.Progress.ToggleFavorite(selected.Level.stableId);
                    Render();
                }));
                bool hasRelated = selected.Level != null || (selected.Entry != null && utility.IsAtlasEntryUnlocked(selected.Entry, out _, English) &&
                    ((selected.Entry.relatedLevelIds?.Length ?? 0) > 0 || (selected.Entry.relatedEntryIds?.Length ?? 0) > 0));
                if (hasRelated) actions.Add(ActionRow(A("关联内容  ↵", "Related  ↵"), () => OpenApprovedRelated(selected), true));
            }
            LuoMenuItemData pinned = null;
            if (approvedAtlasReading && selected != null)
            {
                bool unlocked = selected.Entry == null || utility.IsAtlasEntryUnlocked(selected.Entry, out _, English);
                string text = selected.Entry != null
                    ? unlocked ? LuoLegacyUtilityPanel.FormatAtlasArticle(selected.Entry, English) : A("该条目尚未解锁。", "This entry is locked.")
                    : selected.Level.GetDescription(English) + "\n\n" + selected.Level.GetTechnicalNotes(English);
                pinned = Detail($"{selected.Number}  {selected.GetName(English)}", text,
                    unlocked ? (selected.Entry != null ? selected.Entry.illustration : selected.Level.previewImage) : null);
            }
            Approved.ShowSecondary("atlas-" + approvedAtlasTab, A("渲染图鉴", "Render Atlas"), $"ATLAS / {approvedAtlasTab + 1:00}",
                new[] { A("全部", "All"), A("最近", "Recent"), A("收藏", "Favorites"), A("未完成", "Unfinished") }, approvedAtlasTab,
                i => { approvedAtlasTab = i; approvedAtlasId = null; approvedAtlasReading = false; approvedAtlasHistory.Clear(); Render(); }, rows, actions,
                Detail(A("渲染图鉴", "Render Atlas"), A("搜索编号、名称或缩写。", "Search by number, name or abbreviation.")), Reduced,
                approvedSearch, value => { approvedSearch = value; approvedAtlasId = null; approvedAtlasReading = false; approvedAtlasHistory.Clear(); Render(); }, pinned,
                A("搜索", "Search"));
        }

        private void OpenApprovedRelated(LuoLegacyUtilityPanel.AtlasItem item)
        {
            if (item == null) return;
            if (item.Level != null) { MenuNavigateToLevel(item.Level.stableId); return; }
            var entry = item.Entry;
            if (entry == null || !menuPrefabView.UtilityData.IsAtlasEntryUnlocked(entry, out _, English)) return;
            var targets = new List<LuoMenuItemData>();
            foreach (string id in entry.relatedLevelIds ?? Array.Empty<string>())
            {
                var level = services.Catalog.FindLevel(id);
                if (level != null) targets.Add(ActionRow($"{level.displayNumber}  {level.GetName(English)}", () => { Approved.CloseOverlay(); MenuNavigateToLevel(id); }));
            }
            foreach (string id in entry.relatedEntryIds ?? Array.Empty<string>())
            {
                var related = services.AtlasCatalog?.FindEntry(id);
                if (related != null) targets.Add(ActionRow($"{related.indexNumber}  {related.GetName(English)}", () =>
                {
                    Approved.CloseOverlay(); approvedAtlasHistory.Push(approvedAtlasId); approvedAtlasId = id; approvedAtlasReading = true;
                    if (menuPrefabView.UtilityData.IsAtlasEntryUnlocked(related, out _, English)) services.AtlasEntryState?.MarkViewed(id);
                    Render();
                }));
            }
            if (targets.Count == 1) targets[0].activate();
            else if (targets.Count > 1) Approved.ShowOverlay(targets);
        }

        private void ApprovedRecords()
        {
            var levels = FlattenLevels().ToDictionary(x => x.level.stableId, x => x.level);
            var ids = approvedRecordsTab switch
            {
                0 => services.Progress.Recent,
                2 => services.Progress.Favorites,
                _ => services.Progress.AllLevels.Select(x => x.levelId).ToArray()
            };
            var records = ids.Distinct().Select(id => (id, record: services.Progress.GetLevel(id), level: levels.TryGetValue(id, out var l) ? l : null))
                .Where(x => approvedRecordStatus == 0 || (approvedRecordStatus == 1 ? x.record?.status == LuoProgressStatus.Completed : x.record?.status == LuoProgressStatus.InProgress))
                .Where(x => string.IsNullOrEmpty(approvedRecordCategory) || FlattenLevels().Any(r => r.level.stableId == x.id && r.category.stableId == approvedRecordCategory))
                .Where(x => string.IsNullOrEmpty(approvedRecordChapter) || FlattenLevels().Any(r => r.level.stableId == x.id && r.chapter.stableId == approvedRecordChapter)).ToList();
            var categories = (services.Catalog.categories ?? Array.Empty<LuoCategoryDefinition>()).Where(c => c != null).OrderBy(c => c.sortOrder).ToArray();
            var categoryIds = new[] { "" }.Concat(categories.Select(c => c.stableId)).ToArray();
            var chapters = categories.Where(c => string.IsNullOrEmpty(approvedRecordCategory) || c.stableId == approvedRecordCategory)
                .SelectMany(c => c.chapters ?? Array.Empty<LuoChapterDefinition>()).Where(c => c != null).ToArray();
            var chapterIds = new[] { "" }.Concat(chapters.Select(c => c.stableId)).ToArray();
            var rows = new List<LuoMenuItemData>
            {
                Choice(A("分类", "Category"), new[] { A("全部", "All") }.Concat(categories.Select(c => c.GetName(English))).ToArray(),
                    Array.IndexOf(categoryIds, approvedRecordCategory), i => { approvedRecordCategory = categoryIds[i]; approvedRecordChapter = ""; }, A("筛选记录分类。", "Filter records by category.")),
                Choice(A("章节", "Chapter"), new[] { A("全部", "All") }.Concat(chapters.Select(c => c.GetName(English))).ToArray(),
                    Array.IndexOf(chapterIds, approvedRecordChapter), i => approvedRecordChapter = chapterIds[i], A("筛选记录章节。", "Filter records by chapter.")),
                Choice(A("状态", "Status"), new[] { A("全部状态", "All"), A("已完成", "Completed"), A("进行中", "In progress") },
                    approvedRecordStatus, i => approvedRecordStatus = i, A("按完成状态筛选。", "Filter by completion state."))
            };
            foreach (var record in records)
            {
                var r = record;
                rows.Add(new LuoMenuItemData { label = r.level?.GetName(English) ?? r.id, value = r.record?.status == LuoProgressStatus.Completed ? A("完成", "Complete") : A("进行中", "In progress"),
                    title = r.level?.GetName(English) ?? r.id,
                    description = A("最佳：", "Best: ") + FormatDuration(r.record?.bestTimeSeconds ?? -1) + "\n" +
                        A("上次：", "Last: ") + FormatDuration(r.record?.lastTimeSeconds ?? -1) + "\n" +
                        A("尝试次数：", "Attempts: ") + (r.record?.attempts ?? 0) + "\n" +
                        A("检查点读取：", "Checkpoint loads: ") + (r.record?.checkpointUses ?? 0),
                    image = r.level?.previewImage, activate = () => { approvedRecordId = r.id; Render(); } });
            }
            if (!records.Any()) rows.Add(Detail(A("没有符合条件的记录", "No matching records"), A("游玩关卡后会显示记录。", "Play a level to create a record.")));
            if (!records.Any(r => r.id == approvedRecordId)) approvedRecordId = records.FirstOrDefault().id;
            Approved.ShowSecondary("records-" + approvedRecordsTab, A("游戏记录", "Records"), $"RECORDS / {approvedRecordsTab + 1:00}",
                new[] { A("最近", "Recent"), A("全部记录", "All records"), A("收藏", "Favorites") }, approvedRecordsTab,
                i => { approvedRecordsTab = i; Render(); }, rows,
                new[] { BackRow(), ActionRow(A("查看关卡  ↵", "View level  ↵"), () => MenuNavigateToLevel(approvedRecordId), true, approvedRecordId != null && levels.ContainsKey(approvedRecordId)) },
                Detail(A("记录总览", "Records overview"), $"{A("记录", "Records")} {services.Progress.AllLevels.Count}  ·  {A("收藏", "Favorites")} {services.Progress.Favorites.Count}"), Reduced);
        }

        private void ApprovedPause()
        {
            var level = services.CurrentLevel;
            var rows = new[]
            {
                ActionRow(A("继续", "Resume"), services.ResumeFromPause),
                ActionRow(A("重新开始", "Restart"), () => Confirm(ConfirmAction.ReturnMenu, A("重新开始当前关卡？", "Restart this level?"), () => services.RestartCurrentLevel())),
                ActionRow(A("读取检查点", "Load checkpoint"), () => services.LoadCurrentCheckpoint(), enabled: (level?.checkpointIds?.Length ?? 0) > 0),
                ActionRow(A("章节信息", "Chapter information"), OpenTechnical),
                ActionRow(A("关卡设置", "Level settings"), () => OpenLevelSettings(level)),
                ActionRow(A("游戏设置", "Game settings"), OpenSettings),
                ActionRow(A("返回章节", "Return to chapters"), () => Confirm(ConfirmAction.ReturnMenu, A("返回章节目录？", "Return to chapters?"), ReturnToChapters)),
                ActionRow(A("返回主菜单", "Main menu"), () => Confirm(ConfirmAction.ReturnMenu, A("返回主菜单？", "Return to the main menu?"), () => services.ReturnToMainMenu())),
                ActionRow(A("退出游戏", "Quit"), MenuQuit)
            };
            Approved.ShowSecondary("pause", A("已暂停", "Paused"), "PAUSE", null, 0, null, rows,
                new[] { ActionRow(A("Esc  继续", "Esc  Resume"), services.ResumeFromPause, true) },
                Detail(level?.GetName(English) ?? "", level?.GetDescription(English) ?? "", level?.previewImage), Reduced);
        }

        private void ApprovedTechnical()
        {
            var level = services.CurrentLevel ?? FindSelectedLevel();
            var detail = level == null ? Detail(A("关卡信息", "Level information"), A("当前没有关卡信息。", "No level information is available.")) :
                Detail($"{level.displayNumber}  {level.GetName(English)}", level.GetDescription(English) + "\n\n" + level.GetTechnicalNotes(English), level.previewImage);
            Approved.ShowSecondary("technical", A("关卡信息", "Level Information"), "TECHNICAL", null, 0, null,
                new[] { detail }, new[] { BackRow() }, detail, Reduced);
        }

        private void ApprovedResults()
        {
            var next = services.Catalog?.GetNextPlayable(resultLevel?.stableId, services.Progress, English);
            var detail = Detail(A("本次成绩", "Current time"), FormatDuration(resultTime) + "\n\n" +
                A("历史最佳：", "Best: ") + FormatDuration(resultProgress?.bestTimeSeconds ?? -1) + "\n" +
                A("尝试：", "Attempts: ") + (resultProgress?.attempts ?? 0) + "\n" +
                A("检查点读取：", "Checkpoint loads: ") + (resultProgress?.checkpointUses ?? 0),
                next?.previewImage ?? resultLevel?.previewImage);
            var rows = new List<LuoMenuItemData> { detail, ActionRow(A("重试", "Retry"), () => services.RestartCurrentLevel()),
                ActionRow(A("章节选择", "Chapter Select"), ReturnToChapters), ActionRow(A("主菜单", "Main menu"), () => services.ReturnToMainMenu()) };
            if (next != null) rows.Add(ActionRow(A("下一关", "Next level"), () => services.GoToNextLevel()));
            Approved.ShowSecondary("results", A("关卡结算", "Level Results"), "RESULTS", null, 0, null, rows,
                next != null ? new[] { ActionRow(A("下一关  ↵", "Next level  ↵"), () => services.GoToNextLevel(), true) } : new[] { ActionRow(A("章节选择  ↵", "Chapter Select  ↵"), ReturnToChapters, true) }, detail, Reduced);
        }
    }
}
