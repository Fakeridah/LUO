using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RidahFPS.Controllers
{
    /// <summary>
    /// Unity equivalent of the information part of gokz-hud.
    ///
    /// The SourceMod HUD writes a centre panel and optional bottom speed and
    /// timer text. Unity does not have CSGO hint-text messages, so this uses
    /// ordinary Canvas Text elements while keeping the same information and
    /// colour rules.
    /// </summary>
    [AddComponentMenu("Ridah/GOKZ HUD")]
    public sealed class GokzHud : MonoBehaviour
    {
        public static GokzHud Active { get; private set; }

        [Header("Target")]
        [SerializeField] private LZM player;

        [Header("GOKZ HUD options")]
        [SerializeField] private bool showCenterPanel = true;
        [SerializeField] private bool showBottomSpeed = false;
        [SerializeField] private bool showKeys = false;
        [SerializeField] private bool showStoppedTimer = true;
        [SerializeField] private bool preciseTimer = false;
        [SerializeField] private bool showDeadStrafeColor = false;

        [Header("Existing or generated UI")]
        [SerializeField] private Text speedText;
        [SerializeField] private Text infoPanelText;
        [SerializeField] private Text timerText;
        [SerializeField] private Text jumpStatsText;

        private GameObject checkpointMenuPanel;
        private RectTransform checkpointMenuPanelRect;
        private Text checkpointMenuText;
        private bool checkpointMenuVisible = true;
        private float nextMenuRefreshTime;

        private GameplayIngredients.TimeKeeper _timeKeeper;
        private GokzRuntime _gokzRuntime;
        private GokzProfile _profile;
        private GokzPlayerFeatures _features;
        private float _nextLookupTime;
        private float _jumpStatsVisibleUntil;
        private string _jumpStatsLine;
        private string _jumpStatsStrafeLines;
        private int _jumpStatsDetailLineCount;
        private float _commandFeedbackUntil;
        private string _commandFeedback;
        private int _lastJumpCount = -1;
        private bool _showDuckString;
        private bool _lastJumpWasPerfect;

        private static readonly Color White = Color.white;
        private static readonly Color PerfGreen = new Color(0.25f, 1f, 0.25f, 1f);
        private static readonly Color DeadStrafeRed = new Color(1f, 0.125f, 0.125f, 1f);
        private static readonly Color KeyOverlapRed = new Color(1f, 0f, 0f, 1f);

        public bool CheckpointMenuVisible => checkpointMenuVisible;

        private void Awake()
        {
            if (Active != null && Active != this)
            {
                Destroy(this);
                return;
            }

            Active = this;
            EnsurePlayer();
            EnsureUi();
        }

        private void OnDestroy()
        {
            UnbindFeatureEvents();
            if (Active == this)
                Active = null;
        }

        private void OnDisable() => UnbindFeatureEvents();

        private void Update()
        {
            BindFeatureEvents();
            EnsurePlayer();
            if (player == null)
                return;

            if (_gokzRuntime == null)
                _gokzRuntime = GokzRuntime.Instance;
            if (_profile == null)
                _profile = GokzProfile.Instance;

            if (_timeKeeper == null && Time.unscaledTime >= _nextLookupTime)
            {
                _nextLookupTime = Time.unscaledTime + 1f;
                _timeKeeper = FindFirstObjectByType<GameplayIngredients.TimeKeeper>();
            }

            if (_lastJumpCount != player.GokzJumpCount)
            {
                _lastJumpCount = player.GokzJumpCount;
                _lastJumpWasPerfect = player.GokzLastJumpWasPerfect;
                _showDuckString = player.GokzJumpCount > 0 && player.GokzLastJumpWasDuck;
            }

            RefreshJumpStatsText();
            HandleCheckpointMenuInput();
            RefreshCheckpointMenuText();

            UpdateHudText();
        }

        private void EnsurePlayer()
        {
            if (player != null)
                return;

            player = LZM.Player;
            if (player == null)
                player = FindFirstObjectByType<LZM>();
        }

        private void EnsureUi()
        {
            if (speedText == null)
            {
                Transform existing = transform.Find("SpeedText");
                if (existing != null)
                    speedText = existing.GetComponent<Text>();
            }

            if (infoPanelText == null)
                infoPanelText = CreateText("GOKZInfoPanel", 26, TextAnchor.MiddleCenter);
            if (jumpStatsText == null)
                jumpStatsText = CreateText("GOKZJumpStatsText", 18, TextAnchor.MiddleCenter);

            ConfigureText(infoPanelText, 26, TextAnchor.MiddleCenter);
            ConfigureText(speedText, 45, TextAnchor.MiddleCenter);
            ConfigureText(jumpStatsText, 18, TextAnchor.MiddleCenter);
            if (timerText != null)
                timerText.gameObject.SetActive(false);

            SetLayout(infoPanelText, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -95f), new Vector2(800f, 220f));
            SetLayout(speedText, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 125f), new Vector2(650f, 140f));
            SetLayout(jumpStatsText, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -250f), new Vector2(1200f, 180f));
            jumpStatsText.gameObject.SetActive(false);

            EnsureCheckpointMenu();
        }

        private void EnsureCheckpointMenu()
        {
            if (checkpointMenuPanel != null)
                return;

            checkpointMenuPanel = new GameObject(
                "GOKZCheckpointMenu",
                typeof(RectTransform));
            checkpointMenuPanel.transform.SetParent(transform, false);

            checkpointMenuPanelRect = checkpointMenuPanel.GetComponent<RectTransform>();
            checkpointMenuPanelRect.anchorMin = new Vector2(0f, 0.5f);
            checkpointMenuPanelRect.anchorMax = new Vector2(0f, 0.5f);
            checkpointMenuPanelRect.pivot = new Vector2(0f, 0.5f);
            checkpointMenuPanelRect.anchoredPosition = new Vector2(8f, 0f);
            checkpointMenuPanelRect.sizeDelta = new Vector2(220f, 220f);
            checkpointMenuPanelRect.localScale = Vector3.one;
            checkpointMenuPanelRect.localRotation = Quaternion.identity;

            Image panelBackground = checkpointMenuPanel.AddComponent<Image>();
            panelBackground.color = new Color(0f, 0f, 0f, 0.58f);
            panelBackground.raycastTarget = false;

            checkpointMenuText = CreateText("GOKZCheckpointMenuText", 20, TextAnchor.UpperLeft);
            checkpointMenuText.transform.SetParent(checkpointMenuPanel.transform, false);
            checkpointMenuText.horizontalOverflow = HorizontalWrapMode.Overflow;
            RectTransform textRect = checkpointMenuText.rectTransform;
            textRect.anchorMin = new Vector2(0f, 1f);
            textRect.anchorMax = new Vector2(0f, 1f);
            textRect.pivot = new Vector2(0f, 1f);
            textRect.anchoredPosition = new Vector2(14f, -12f);
            textRect.sizeDelta = new Vector2(200f, 200f);
            textRect.localScale = Vector3.one;
            textRect.localRotation = Quaternion.identity;

            checkpointMenuVisible = true;
            checkpointMenuPanel.SetActive(true);
        }

        public void SetCheckpointMenuVisible(bool visible)
        {
            EnsureCheckpointMenu();
            checkpointMenuVisible = visible;
            if (checkpointMenuPanel != null && checkpointMenuPanel.activeSelf != visible)
                checkpointMenuPanel.SetActive(visible);
            if (visible)
            {
                nextMenuRefreshTime = 0f;
                RefreshCheckpointMenuText();
            }
        }

        private void HandleCheckpointMenuInput()
        {
            if (!checkpointMenuVisible || LZM.ConsoleInputBlocked)
                return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            string command = null;
            if (WasMenuNumberPressed(keyboard, 1)) command = "cp";
            else if (WasMenuNumberPressed(keyboard, 2)) command = "tp";
            else if (WasMenuNumberPressed(keyboard, 3)) command = "prev";
            else if (WasMenuNumberPressed(keyboard, 4)) command = "next";
            else if (WasMenuNumberPressed(keyboard, 5))
            {
                command = _gokzRuntime != null && _gokzRuntime.RunState == GokzRunState.Paused
                    ? "resume" : "pause";
            }
            else if (WasMenuNumberPressed(keyboard, 6))
                command = "restart";

            if (command == null)
                return;

            if (!CanExecuteMenuCommand(command))
                return;

            GokzPlayerFeatures features = _features != null
                ? _features
                : GokzPlayerFeatures.Instance;
            if (features != null)
                features.ExecuteCommand(command);
        }

        private bool CanExecuteMenuCommand(string command)
        {
            if (_gokzRuntime == null)
                return false;

            switch (command)
            {
                case "cp": return _gokzRuntime.CanMakeCheckpoint;
                case "tp": return _gokzRuntime.CanTeleportToCheckpoint;
                case "prev": return _gokzRuntime.CanPreviousCheckpoint;
                case "next": return _gokzRuntime.CanNextCheckpoint;
                case "pause": return _gokzRuntime.CanPause;
                case "resume": return _gokzRuntime.CanResume;
                case "restart": return _gokzRuntime.Player != null;
                default: return false;
            }
        }

        private void RefreshCheckpointMenuText()
        {
            if (!checkpointMenuVisible || checkpointMenuText == null ||
                Time.unscaledTime < nextMenuRefreshTime)
                return;

            nextMenuRefreshTime = Time.unscaledTime + 0.1f;
            if (_gokzRuntime == null)
                _gokzRuntime = GokzRuntime.Instance;

            int checkpointCount = _gokzRuntime != null ? _gokzRuntime.Checkpoints.Count : 0;
            GokzRunState state = _gokzRuntime != null ? _gokzRuntime.RunState : GokzRunState.Stopped;
            string timerState = state == GokzRunState.Paused ? " (PAUSED)" :
                state == GokzRunState.Finished ? " (FINISHED)" : string.Empty;
            string time = _gokzRuntime != null ? FormatSeconds(_gokzRuntime.RunTime) : "00:00.00";
            string timeType = _gokzRuntime != null && _gokzRuntime.TeleportCount > 0 ? "NUB" : "PRO";
            bool canMake = _gokzRuntime != null && _gokzRuntime.CanMakeCheckpoint;
            bool canTeleport = _gokzRuntime != null && _gokzRuntime.CanTeleportToCheckpoint;
            bool canPause = _gokzRuntime != null && (_gokzRuntime.CanPause || _gokzRuntime.CanResume);
            bool canStart = _gokzRuntime != null && _gokzRuntime.Player != null;
            string pauseLabel = state == GokzRunState.Paused ? "Resume" : "Pause";
            string startLabel = state == GokzRunState.Stopped ? "Start" : "Restart";
            string checkpointLabel = "CP #" + (checkpointCount + 1);
            string teleportLabel = "TP #" + (_gokzRuntime != null ? _gokzRuntime.TeleportCount : 0);

            StringBuilder menu = new StringBuilder(320);
            menu.Append("<color=#D5D5D5>");
            if (_profile == null || _profile.ShowTimeType)
                menu.Append(timeType).Append(' ');
            menu.Append(time).Append(timerState).Append("</color>\n");
            menu.Append(MenuOption(1, checkpointLabel, canMake)).Append('\n');
            menu.Append(MenuOption(2, teleportLabel, canTeleport)).Append('\n');
            menu.Append(MenuOption(3, "PC", _gokzRuntime != null && _gokzRuntime.CanPreviousCheckpoint)).Append('\n');
            menu.Append(MenuOption(4, "NC", _gokzRuntime != null && _gokzRuntime.CanNextCheckpoint)).Append('\n');
            menu.Append(MenuOption(5, pauseLabel, canPause)).Append('\n');
            menu.Append(MenuOption(6, startLabel, canStart));
            checkpointMenuText.text = menu.ToString();

            RectTransform textRect = checkpointMenuText.rectTransform;
            float textWidth = Mathf.Clamp(checkpointMenuText.preferredWidth, 1f, 360f);
            textRect.sizeDelta = new Vector2(textWidth, 320f);
            float textHeight = checkpointMenuText.preferredHeight;
            textRect.sizeDelta = new Vector2(textWidth, textHeight);
            checkpointMenuPanelRect.sizeDelta = new Vector2(textWidth + 28f, textHeight + 24f);
        }

        private static string MenuOption(int number, string label, bool enabled)
        {
            string keyColor = enabled ? "#E4BC54" : "#777777";
            string labelColor = enabled ? "#F1F1F1" : "#777777";
            return "<color=" + keyColor + ">" + number + ".</color> <color=" + labelColor + ">" + label + "</color>";
        }

        private static bool WasMenuNumberPressed(Keyboard keyboard, int number)
        {
            switch (number)
            {
                case 1: return keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame;
                case 2: return keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame;
                case 3: return keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame;
                case 4: return keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame;
                case 5: return keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame;
                case 6: return keyboard.digit6Key.wasPressedThisFrame || keyboard.numpad6Key.wasPressedThisFrame;
                default: return false;
            }
        }

        private Text CreateText(string objectName, int fontSize, TextAnchor alignment)
        {
            GameObject textObject = new GameObject(objectName, typeof(RectTransform));
            textObject.transform.SetParent(transform, false);

            Text text = textObject.AddComponent<Text>();
            text.font = speedText != null && speedText.font != null
                ? speedText.font
                : Resources.GetBuiltinResource<Font>("Arial.ttf");
            ConfigureText(text, fontSize, alignment);
            return text;
        }

        private static void ConfigureText(Text text, int fontSize, TextAnchor alignment)
        {
            if (text == null)
                return;

            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = White;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
        }

        private static void SetLayout(
            Text text,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPosition,
            Vector2 size)
        {
            if (text == null)
                return;

            RectTransform rect = text.rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }

        private void UpdateHudText()
        {
            bool grounded = player.GokzGrounded || player.MoveData.grounded;
            float speed = GetHorizontalSpeedHu();
            Color speedColor = GetSpeedColor(grounded);
            string speedString = FormatSpeed(speed, speedColor);
            Color takeoffColor = _lastJumpWasPerfect ? PerfGreen : White;
            string takeoffString = FormatTakeoff(player.GokzLastTakeoffSpeed, takeoffColor);
            string timerString = FormatTimer();
            float speedFontMultiplier = Mathf.Clamp(
                PlayerPrefs.GetFloat(GameOptionsUtility.GraphicOption.Preferences.speedFontSize, 0.5f),
                0.1f,
                1f) / 0.5f;

            if (infoPanelText != null)
            {
                bool showPanel = _profile == null ? showCenterPanel : _profile.CenterPanel;
                bool showKeysNow = _profile == null ? showKeys : _profile.ShowKeys;
                infoPanelText.gameObject.SetActive(showPanel);
                if (showPanel)
                {
                    string info = timerString;
                    bool showSpeedNow = _profile == null || _profile.SpeedText;
                    if (showSpeedNow)
                    {
                        int speedLineSize = Mathf.Max(1, Mathf.RoundToInt(infoPanelText.fontSize * speedFontMultiplier));
                        info += "\n<size=" + speedLineSize + ">Speed: " + speedString + " u/s";
                        if (!grounded)
                            info += "\n(" + takeoffString + ")" + (_showDuckString ? " <color=#71EEB8>C</color>" : string.Empty);
                        info += "</size>";
                    }
                    else if (!grounded && _showDuckString)
                    {
                        info += "\n<color=#71EEB8>C</color>";
                    }
                    if (showKeysNow)
                        info += "\n" + FormatKeys();
                    if (!string.IsNullOrEmpty(_commandFeedback) && Time.unscaledTime < _commandFeedbackUntil)
                        info += "\n" + _commandFeedback;
                    infoPanelText.text = info;
                }
            }

            if (speedText != null)
            {
                bool showSpeed = _profile == null
                    ? showBottomSpeed
                    : _profile.SpeedText && !_profile.CenterPanel;
                speedText.gameObject.SetActive(showSpeed);
                if (showSpeed)
                {
                    int bottomSpeedSize = Mathf.Max(1, Mathf.RoundToInt(45f * speedFontMultiplier));
                    if (speedText.fontSize != bottomSpeedSize) speedText.fontSize = bottomSpeedSize;
                    speedText.color = speedColor;
                    speedText.text = grounded
                        ? speed.ToString("0", CultureInfo.InvariantCulture)
                        : speed.ToString("0", CultureInfo.InvariantCulture) + "\n(" +
                          player.GokzLastTakeoffSpeed.ToString("0", CultureInfo.InvariantCulture) + ")";
                }
            }

        }

        private void BindFeatureEvents()
        {
            GokzPlayerFeatures features = GokzPlayerFeatures.Instance;
            if (features == null && player != null)
                features = player.GetComponent<GokzPlayerFeatures>();
            if (_features == features)
                return;

            UnbindFeatureEvents();
            _features = features;
            if (_features != null)
            {
                _features.JumpCompleted += OnJumpCompleted;
                _features.CommandCompleted += OnCommandCompleted;
            }
        }

        private void UnbindFeatureEvents()
        {
            if (_features != null)
            {
                _features.JumpCompleted -= OnJumpCompleted;
                _features.CommandCompleted -= OnCommandCompleted;
            }
            _features = null;
        }

        private void OnCommandCompleted(string message)
        {
            _commandFeedback = message;
            _commandFeedbackUntil = Time.unscaledTime + 4f;
        }

        private void OnJumpCompleted(GokzJumpResult result)
        {
            if (_profile == null)
                _profile = GokzProfile.Instance;
            if (_profile != null && !_profile.JumpstatsEnabled)
                return;

            StringBuilder summary = new StringBuilder(256);
            summary.AppendFormat(
                CultureInfo.InvariantCulture,
                "{0} | {1:0.0} HU | {2} | {3} strafes | Sync {4:0}% | Pre {5:0} / Max {6:0} HU/s | {7:0.00}s",
                result.type,
                result.distance,
                result.tier,
                result.strafes,
                result.sync,
                result.takeoffSpeed,
                result.maxSpeed,
                result.airtime);

            StringBuilder strafeLines = new StringBuilder(192);
            GokzStrafeResult[] strafes = result.strafeStats;
            if (strafes != null)
            {
                for (int i = 0; i < strafes.Length; i += 3)
                {
                    strafeLines.AppendLine();
                    AppendStrafe(strafeLines, i, strafes[i]);
                    if (i + 1 < strafes.Length)
                    {
                        strafeLines.Append("   |   ");
                        AppendStrafe(strafeLines, i + 1, strafes[i + 1]);
                    }
                    if (i + 2 < strafes.Length)
                    {
                        strafeLines.Append("   |   ");
                        AppendStrafe(strafeLines, i + 2, strafes[i + 2]);
                    }
                }
            }

            _jumpStatsLine = summary.ToString();
            _jumpStatsStrafeLines = strafeLines.ToString();
            _jumpStatsDetailLineCount = strafes == null ? 0 : (strafes.Length + 2) / 3;
            _jumpStatsVisibleUntil = Time.unscaledTime + 6f;
            RefreshJumpStatsText();
        }

        private void RefreshJumpStatsText()
        {
            if (jumpStatsText == null)
                return;

            bool jumpstatsEnabled = _profile == null || _profile.JumpstatsEnabled;
            bool visible = jumpstatsEnabled && Time.unscaledTime < _jumpStatsVisibleUntil &&
                !string.IsNullOrEmpty(_jumpStatsLine);
            jumpStatsText.gameObject.SetActive(visible);
            if (!visible)
                return;

            bool showStrafeStats = _profile == null || _profile.ShowStrafeStats;
            string displayText = _jumpStatsLine + (showStrafeStats ? _jumpStatsStrafeLines : string.Empty);
            if (jumpStatsText.text == displayText)
                return;

            jumpStatsText.text = displayText;
            int lineCount = 1 + (showStrafeStats ? _jumpStatsDetailLineCount : 0);
            RectTransform rect = jumpStatsText.rectTransform;
            rect.sizeDelta = new Vector2(1200f, Mathf.Clamp(32f + lineCount * 25f, 65f,
                Mathf.Max(350f, Screen.height - 80f)));
        }

        private static void AppendStrafe(StringBuilder report, int index, GokzStrafeResult strafe)
        {
            report.AppendFormat(
                CultureInfo.InvariantCulture,
                "{0}{1} +{2:0.00}/-{3:0.00} HU/s {4:0}%",
                index + 1,
                strafe.direction < 0 ? "L" : "R",
                strafe.gain,
                strafe.loss,
                strafe.sync);
        }

        private float GetHorizontalSpeedHu()
        {
            Vector3 up = player.MoveData.reverseGravity < 0f ? Vector3.down : Vector3.up;
            Vector3 velocity = Vector3.ProjectOnPlane(player.MoveData.Velocity, up);
            return velocity.magnitude *
                   SourceMovementCore.HammerUnitsPerUnityUnit;
        }

        private Color GetSpeedColor(bool grounded)
        {
            if (grounded || player.MoveData.underwater)
                return White;

            Vector3 up = player.MoveData.reverseGravity < 0f ? Vector3.down : Vector3.up;
            float verticalSpeedHu = Vector3.Dot(player.MoveData.Velocity, up) *
                SourceMovementCore.HammerUnitsPerUnityUnit;
            bool showDeadStrafe = _profile == null ? showDeadStrafeColor : _profile.DeadStrafe;
            if (showDeadStrafe && verticalSpeedHu > 0f && verticalSpeedHu < 140f)
                return DeadStrafeRed;
            if (_lastJumpWasPerfect)
                return PerfGreen;
            return White;
        }

        private static string FormatSpeed(float value, Color color)
        {
            return Colorize(value.ToString("0", CultureInfo.InvariantCulture), color);
        }

        private static string FormatTakeoff(float value, Color color)
        {
            return Colorize(value.ToString("0", CultureInfo.InvariantCulture), color);
        }

        private string FormatTimer()
        {
            if (_gokzRuntime != null)
            {
                if (_gokzRuntime.TimerRunning)
                    return "Time: " + FormatTimerValue();
                if (_gokzRuntime.RunState == GokzRunState.Paused)
                    return "Time: " + FormatTimerValue() + " (PAUSED)";
                if (_gokzRuntime.RunState == GokzRunState.Finished)
                    return "Time: " + FormatTimerValue() + " (FINISHED)";
                return showStoppedTimer ? "Time: Stopped" : string.Empty;
            }

            if (_timeKeeper == null || !_timeKeeper.isRunning)
                return showStoppedTimer ? "Time: Stopped" : string.Empty;
            return "Time: " + FormatTimerValue();
        }

        private string FormatTimerValue()
        {
            if (_gokzRuntime != null)
                return FormatSeconds(_gokzRuntime.RunTime);

            if (_timeKeeper == null)
                return "00:00.00";

            uint hours = _timeKeeper.CurrentHours;
            uint minutes = _timeKeeper.CurrentMinutes;
            uint seconds = _timeKeeper.CurrentSeconds;
            uint milliseconds = _timeKeeper.CurrentMilliseconds;
            if (hours > 0)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "{0:00}:{1:00}:{2:00}.{3:000}",
                    hours, minutes, seconds, milliseconds);
            }

            if (preciseTimer)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "{0:00}:{1:00}.{2:000}",
                    minutes, seconds, milliseconds);
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0:00}:{1:00}.{2:00}",
                minutes, seconds, milliseconds / 10);
        }

        private string FormatSeconds(float secondsValue)
        {
            secondsValue = Mathf.Max(0f, secondsValue);
            uint totalMilliseconds = (uint)(secondsValue * 1000f);
            uint milliseconds = totalMilliseconds % 1000;
            uint totalSeconds = totalMilliseconds / 1000;
            uint seconds = totalSeconds % 60;
            uint minutes = (totalSeconds / 60) % 60;
            uint hours = totalSeconds / 3600;

            if (hours > 0)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "{0:00}:{1:00}:{2:00}.{3:000}",
                    hours, minutes, seconds, milliseconds);
            }

            return preciseTimer
                ? string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}.{2:000}", minutes, seconds, milliseconds)
                : string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}.{2:00}", minutes, seconds, milliseconds / 10);
        }

        private string FormatKeys()
        {
            bool leftRightOverlap = player.MoveData.moveLeft && player.MoveData.moveRight;
            string forward = player.MoveData.moveForward ? "W" : "_";
            string left = player.MoveData.moveLeft ? (leftRightOverlap ? Colorize("A", KeyOverlapRed) : "A") : "_";
            string back = player.MoveData.moveBack ? "S" : "_";
            string right = player.MoveData.moveRight ? (leftRightOverlap ? Colorize("D", KeyOverlapRed) : "D") : "_";
            string crouch = player.MoveData.crouching ? "C" : "_";
            string jump = player.MoveData.wishJump || player.MoveData.jumpHeld ? "J" : "_";
            return "Keys: " + left + " " + forward + " " + back + " " + right + " " + crouch + " " + jump;
        }

        private static string Colorize(string value, Color color)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + value + "</color>";
        }
    }
}
