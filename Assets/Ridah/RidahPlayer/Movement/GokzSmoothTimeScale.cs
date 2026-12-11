using System;
using System.Collections.Generic;
using System.Globalization;
using ConsoleUtility;
using UnityEngine;
using RuntimeConsole = ConsoleUtility.Console;

namespace RidahFPS.Controllers
{
    /// <summary>
    /// Smooth slow motion keeps Source movement and Unity physics at 128 ticks
    /// per real-time second while reducing simulated time per tick.
    /// </summary>
    public static class GokzSmoothTimeScale
    {
        private static float _scale = 1f;

        public static bool IsActive { get; private set; }

        public static float EffectiveTickInterval => IsActive
            ? SourceMovementCore.TickInterval * _scale
            : SourceMovementCore.TickInterval;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
            TimeCommand.LegacyTimeControlExecuted -= UseLegacyTimeScale;
            TimeCommand.LegacyTimeControlExecuted += UseLegacyTimeScale;
            _scale = 1f;
            IsActive = false;
        }

        public static bool TrySetScale(float scale)
        {
            if (float.IsNaN(scale) || float.IsInfinity(scale) || scale <= 0f)
                return false;

            float step = SourceMovementCore.TickInterval * scale;
            if (float.IsNaN(step) || float.IsInfinity(step) || step <= 0f)
                return false;

            _scale = scale;
            IsActive = true;
            Time.timeScale = scale;
            Time.fixedDeltaTime = step;
            return true;
        }

        public static void Reset()
        {
            _scale = 1f;
            IsActive = false;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = SourceMovementCore.TickInterval;
        }

        private static void UseLegacyTimeScale()
        {
            _scale = 1f;
            IsActive = false;
            Time.fixedDeltaTime = SourceMovementCore.TickInterval;
        }
    }

    [AutoRegisterConsoleCommand]
    public sealed class SmoothTimeScaleConsoleCommand : IConsoleCommand
    {
        public string name => "timescale";
        public string summary => "Changes simulated time while preserving the 128 Hz real-time tick rate.";
        public string help => "Usage: timescale <positive value> | timescale reset. " +
                              "The existing 'time scale' command keeps its original behavior.";

        public IEnumerable<RuntimeConsole.Alias> aliases
        {
            get { yield break; }
        }

        public void Execute(string[] args)
        {
            if (args == null || args.Length == 0)
            {
                RuntimeConsole.Log(name, $"Smooth mode: {(GokzSmoothTimeScale.IsActive ? "on" : "off")}; " +
                    $"timeScale={Time.timeScale.ToString(CultureInfo.InvariantCulture)}; " +
                    $"fixedDeltaTime={Time.fixedDeltaTime.ToString(CultureInfo.InvariantCulture)}");
                return;
            }

            if (args.Length == 1 && args[0].Equals("reset", StringComparison.OrdinalIgnoreCase))
            {
                GokzSmoothTimeScale.Reset();
                RuntimeConsole.Log(name, "Smooth time scale reset to 1.");
                return;
            }

            if (args.Length != 1 ||
                !float.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float scale) ||
                !GokzSmoothTimeScale.TrySetScale(scale))
            {
                RuntimeConsole.Log(name, help, LogType.Warning);
                return;
            }

            RuntimeConsole.Log(name, $"Smooth time scale set to {scale.ToString(CultureInfo.InvariantCulture)} " +
                $"with a {SourceMovementCore.TickRate} Hz real-time tick rate.");
        }
    }
}
