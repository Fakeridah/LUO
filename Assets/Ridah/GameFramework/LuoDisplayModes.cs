using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using System.Runtime.InteropServices;
#endif
using UnityEngine;

namespace LUO.GameFramework
{
    internal static class LuoDisplayModes
    {
        internal readonly struct Mode
        {
            public readonly int Width, Height, Numerator, Denominator;
            public double Hertz => Numerator / (double)Denominator;

            public Mode(int width, int height, int numerator, int denominator)
            {
                Width = width;
                Height = height;
                Numerator = numerator;
                Denominator = denominator;
            }
        }

        private static Mode[] cached = Array.Empty<Mode>();
        private static (int width, int height, uint numerator, uint denominator) cachedDisplay;
        private static long cachedAt;

        internal static Mode[] Get()
        {
            var current = Screen.currentResolution;
            var ratio = current.refreshRateRatio;
            var key = (current.width, current.height, ratio.numerator, ratio.denominator);
            long now = Stopwatch.GetTimestamp();
            if (cachedAt != 0 && cachedDisplay.Equals(key) && now - cachedAt < Stopwatch.Frequency * 3L)
                return cached;

            var unityModes = Screen.resolutions ?? Array.Empty<Resolution>();
            var modes = new List<Mode>();
            var sizesWithRates = new HashSet<(int, int)>();
            var sizes = new HashSet<(int, int)>();
            foreach (var resolution in unityModes)
            {
                if (resolution.width <= 0 || resolution.height <= 0) continue;
                var size = (resolution.width, resolution.height);
                sizes.Add(size);
                var rate = resolution.refreshRateRatio;
                if (rate.numerator == 0 || rate.denominator == 0 ||
                    rate.numerator > int.MaxValue || rate.denominator > int.MaxValue) continue;
                modes.Add(new Mode(size.Item1, size.Item2, (int)rate.numerator, (int)rate.denominator));
                sizesWithRates.Add(size);
            }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            // Some Unity/driver combinations return 0/0 for every Screen.resolutions rate.
            // Windows exposes integer frequencies for the affected display modes.
            if (sizes.Count > sizesWithRates.Count)
            {
                foreach (var mode in WindowsModes(current))
                {
                    var size = (mode.Width, mode.Height);
                    if (sizes.Contains(size) && !sizesWithRates.Contains(size)) modes.Add(mode);
                }
            }
#endif
            if (modes.Count == 0 && current.width > 0 && current.height > 0 &&
                ratio.numerator > 0 && ratio.denominator > 0 &&
                ratio.numerator <= int.MaxValue && ratio.denominator <= int.MaxValue)
                modes.Add(new Mode(current.width, current.height, (int)ratio.numerator, (int)ratio.denominator));

            cached = modes.GroupBy(m => (m.Width, m.Height, m.Numerator, m.Denominator))
                .Select(g => g.First()).OrderBy(m => m.Width).ThenBy(m => m.Height).ThenBy(m => m.Hertz).ToArray();
            cachedDisplay = key;
            cachedAt = now;
            return cached;
        }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DisplayDevice
        {
            public int size;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string name;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string description;
            public int flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string id;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string key;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DevMode
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string name;
            public ushort spec, driver, size, extra;
            public uint fields;
            public int x, y;
            public uint orientation, fixedOutput;
            public short color, duplex, yResolution, tt, collate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string form;
            public ushort logPixels;
            public uint bpp, width, height, displayFlags, hz, icmMethod, icmIntent, media, dither;
            public uint reserved1, reserved2, panWidth, panHeight;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplayDevices(string device, uint index, ref DisplayDevice info, uint flags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplaySettingsEx(string device, int index, ref DevMode info, uint flags);

        private static List<Mode> WindowsModes(Resolution current)
        {
            var result = new List<Mode>();
            try
            {
                string selected = null;
                DevMode selectedCurrent = default;
                for (uint i = 0; i < 32; i++)
                {
                    var device = new DisplayDevice { size = Marshal.SizeOf<DisplayDevice>() };
                    if (!EnumDisplayDevices(null, i, ref device, 0)) break;
                    if ((device.flags & 1) == 0 || (device.flags & 8) != 0) continue;
                    var active = new DevMode { size = (ushort)Marshal.SizeOf<DevMode>() };
                    if (!EnumDisplaySettingsEx(device.name, -1, ref active, 0) ||
                        active.width != current.width || active.height != current.height) continue;
                    if (selected == null || (device.flags & 4) != 0)
                    {
                        selected = device.name;
                        selectedCurrent = active;
                    }
                    if ((device.flags & 4) != 0) break;
                }
                if (selected == null) return result;

                var currentRate = current.refreshRateRatio;
                for (int i = 0; i < 8192; i++)
                {
                    var mode = new DevMode { size = (ushort)Marshal.SizeOf<DevMode>() };
                    if (!EnumDisplaySettingsEx(selected, i, ref mode, 0)) break;
                    if (mode.bpp < 32 || mode.width == 0 || mode.height == 0 || mode.hz <= 1 || mode.hz > 1000) continue;
                    int numerator = (int)mode.hz, denominator = 1;
                    // Preserve Unity's fractional value for the active Windows mode.
                    if (mode.width == selectedCurrent.width && mode.height == selectedCurrent.height &&
                        mode.hz == selectedCurrent.hz && currentRate.numerator > 0 && currentRate.denominator > 0 &&
                        currentRate.numerator <= int.MaxValue && currentRate.denominator <= int.MaxValue &&
                        Math.Abs(currentRate.value - mode.hz) < 1.01)
                    {
                        numerator = (int)currentRate.numerator;
                        denominator = (int)currentRate.denominator;
                    }
                    result.Add(new Mode((int)mode.width, (int)mode.height, numerator, denominator));
                }
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            catch (BadImageFormatException) { }
            return result;
        }
#endif
    }
}
