using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using InfantGod.Core.UI;
using UnityEngine;

namespace L1nkO.PersonaRenamer
{
    /// <summary>
    /// Ensures the game window aligns with the current Windows Primary Display on multi-monitor setups,
    /// while strictly honoring the game's native DisplaySettingsManager Fullscreen / Borderless / Windowed logic
    /// (preventing fallback to a maximized windowed frame with a Windows titlebar).
    /// </summary>
    public static class PrimaryDisplayAligner
    {
        private const string SelectMonitorPrefKey = "UnitySelectMonitor";
        private const uint MONITOR_DEFAULTTOPRIMARY = 1;
        private const uint MONITOR_DEFAULTTONEAREST = 2;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_FRAMECHANGED = 0x0020;

        private static readonly FieldInfo DisplayInfoHandleField =
            typeof(DisplayInfo).GetField("handle", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly MethodInfo ApplyFullscreenMethod =
            typeof(DisplaySettingsManager).GetMethod("ApplyFullscreen", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(bool) }, null);
        private static readonly MethodInfo ApplyBorderlessMethod =
            typeof(DisplaySettingsManager).GetMethod("ApplyBorderless", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(bool) }, null);

        private static GameObject _runnerObject;
        private static bool _isReapplyingNativeMode;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;

            public int Width => Right - Left;
            public int Height => Bottom - Top;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        public static void EnsurePrimaryDisplay(Action<string> log)
        {
            if (Application.platform != RuntimePlatform.WindowsPlayer || _isReapplyingNativeMode)
            {
                return;
            }

            try
            {
                AlignImmediate(log);

                if (_runnerObject == null)
                {
                    _runnerObject = new GameObject("L1nkO_PrimaryDisplayAligner");
                    _runnerObject.hideFlags = HideFlags.HideAndDontSave;
                    UnityEngine.Object.DontDestroyOnLoad(_runnerObject);
                    var runner = _runnerObject.AddComponent<AlignRunner>();
                    runner.Initialize(log);
                }
            }
            catch (Exception ex)
            {
                log?.Invoke("[PrimaryDisplayAligner] 主屏对齐初始化异常: " + ex.Message);
            }
        }

        public static void Cleanup()
        {
            if (_runnerObject != null)
            {
                UnityEngine.Object.Destroy(_runnerObject);
                _runnerObject = null;
            }
        }

        private static bool TryGetPrimaryMonitorInfo(out IntPtr hPrimary, out MONITORINFO info)
        {
            hPrimary = MonitorFromPoint(new POINT { X = 0, Y = 0 }, MONITOR_DEFAULTTOPRIMARY);
            info = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
            return hPrimary != IntPtr.Zero && GetMonitorInfo(hPrimary, ref info) && info.rcMonitor.Width > 0 && info.rcMonitor.Height > 0;
        }

        private static void AlignImmediate(Action<string> log)
        {
            if (!TryGetPrimaryMonitorInfo(out var hPrimary, out var mi))
            {
                return;
            }

            var displays = new List<DisplayInfo>();
            Screen.GetDisplayLayout(displays);
            if (displays.Count <= 1)
            {
                if (PlayerPrefs.GetInt(SelectMonitorPrefKey, 0) != 0)
                {
                    PlayerPrefs.SetInt(SelectMonitorPrefKey, 0);
                    PlayerPrefs.Save();
                }
                return;
            }

            ulong primaryHandle = unchecked((ulong)hPrimary.ToInt64());
            int primaryIndex = FindPrimaryDisplayIndex(displays, primaryHandle, mi);
            if (primaryIndex < 0)
            {
                return;
            }

            if (PlayerPrefs.GetInt(SelectMonitorPrefKey, -1) != primaryIndex)
            {
                PlayerPrefs.SetInt(SelectMonitorPrefKey, primaryIndex);
                PlayerPrefs.Save();
            }

            var targetDisplay = displays[primaryIndex];
            var currentDisplay = Screen.mainWindowDisplayInfo;
            if (!IsSameDisplay(currentDisplay, targetDisplay))
            {
                Screen.MoveMainWindowTo(in targetDisplay, Vector2Int.zero);
                log?.Invoke($"[PrimaryDisplayAligner] 请求将主窗口移至系统主屏 index={primaryIndex} ({targetDisplay.width}x{targetDisplay.height}, name={targetDisplay.name})");
            }
        }

        private static ulong GetDisplayHandle(DisplayInfo info)
        {
            if (DisplayInfoHandleField != null && DisplayInfoHandleField.GetValue(info) is ulong h)
            {
                return h;
            }
            return 0UL;
        }

        private static bool IsSameDisplay(DisplayInfo a, DisplayInfo b)
        {
            ulong ha = GetDisplayHandle(a);
            ulong hb = GetDisplayHandle(b);
            if (ha != 0UL && hb != 0UL)
            {
                return ha == hb;
            }
            return a.Equals(b);
        }

        private static int FindPrimaryDisplayIndex(List<DisplayInfo> displays, ulong primaryHandle, MONITORINFO mi)
        {
            if (primaryHandle != 0UL)
            {
                for (int i = 0; i < displays.Count; i++)
                {
                    if (GetDisplayHandle(displays[i]) == primaryHandle)
                    {
                        return i;
                    }
                }
            }

            for (int i = 0; i < displays.Count; i++)
            {
                var wa = displays[i].workArea;
                if (wa.x == mi.rcWork.Left && wa.y == mi.rcWork.Top)
                {
                    return i;
                }
            }

            for (int i = 0; i < displays.Count; i++)
            {
                var wa = displays[i].workArea;
                if (wa.x <= 0 && wa.x + wa.width > 0 && wa.y <= 0 && wa.y + wa.height > 0)
                {
                    return i;
                }
            }

            return 0;
        }

        private static IntPtr FindUnityWindowHandle()
        {
            uint currentPid = (uint)Process.GetCurrentProcess().Id;
            IntPtr found = IntPtr.Zero;
            var sb = new System.Text.StringBuilder(64);

            EnumWindows((hWnd, lParam) =>
            {
                GetWindowThreadProcessId(hWnd, out uint pid);
                if (pid != currentPid || !IsWindowVisible(hWnd))
                {
                    return true;
                }

                sb.Length = 0;
                if (GetClassName(hWnd, sb, sb.Capacity) > 0 &&
                    string.Equals(sb.ToString(), "UnityWndClass", StringComparison.Ordinal))
                {
                    found = hWnd;
                    return false;
                }
                return true;
            }, IntPtr.Zero);

            return found;
        }

        private static void ApplyNativeNonWindowedMode(int primaryW, int primaryH, Action<string> log)
        {
            if (_isReapplyingNativeMode) return;
            _isReapplyingNativeMode = true;
            try
            {
                if (DisplaySettingsManager.HasInstance)
                {
                    var dsm = DisplaySettingsManager.Instance;
                    var mode = dsm.CurrentScreenMode;
                    if (mode == DisplaySettingsManager.ScreenMode.Fullscreen)
                    {
                        if (ApplyFullscreenMethod != null)
                        {
                            ApplyFullscreenMethod.Invoke(dsm, new object[] { false });
                        }
                        else
                        {
                            Screen.SetResolution(primaryW, primaryH, FullScreenMode.ExclusiveFullScreen);
                        }
                        log?.Invoke($"[PrimaryDisplayAligner] 已按游戏原生逻辑恢复全屏 (Fullscreen {primaryW}x{primaryH})");
                        return;
                    }
                    if (mode == DisplaySettingsManager.ScreenMode.Borderless)
                    {
                        if (ApplyBorderlessMethod != null)
                        {
                            ApplyBorderlessMethod.Invoke(dsm, new object[] { false });
                        }
                        else
                        {
                            Screen.SetResolution(primaryW, primaryH, FullScreenMode.FullScreenWindow);
                        }
                        log?.Invoke($"[PrimaryDisplayAligner] 已按游戏原生逻辑恢复无边框全屏 (Borderless {primaryW}x{primaryH})");
                        return;
                    }
                }

                // Fallback when DisplaySettingsManager not yet ready: use native FullScreenWindow
                Screen.SetResolution(primaryW, primaryH, FullScreenMode.FullScreenWindow);
                log?.Invoke($"[PrimaryDisplayAligner] 已恢复全屏模式 ({primaryW}x{primaryH})");
            }
            finally
            {
                _isReapplyingNativeMode = false;
            }
        }

        private static void VerifyAndSnapWindowToPrimary(Action<string> log)
        {
            if (!TryGetPrimaryMonitorInfo(out var hPrimary, out var mi))
            {
                return;
            }

            int primaryW = mi.rcMonitor.Width;
            int primaryH = mi.rcMonitor.Height;

            bool isWindowed = DisplaySettingsManager.HasInstance
                ? DisplaySettingsManager.Instance.IsWindowed
                : (Screen.fullScreenMode == FullScreenMode.Windowed);

            var displays = new List<DisplayInfo>();
            Screen.GetDisplayLayout(displays);
            if (displays.Count > 1)
            {
                ulong primaryHandle = unchecked((ulong)hPrimary.ToInt64());
                int primaryIndex = FindPrimaryDisplayIndex(displays, primaryHandle, mi);
                if (primaryIndex >= 0)
                {
                    var targetDisplay = displays[primaryIndex];
                    if (!IsSameDisplay(Screen.mainWindowDisplayInfo, targetDisplay))
                    {
                        Screen.MoveMainWindowTo(in targetDisplay, Vector2Int.zero);
                    }
                }
            }

            IntPtr hwnd = FindUnityWindowHandle();
            IntPtr curMonitor = hwnd != IntPtr.Zero ? MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST) : hPrimary;

            if (isWindowed)
            {
                // Windowed mode: only relocate if currently on a secondary monitor
                if (displays.Count > 1 && hwnd != IntPtr.Zero && curMonitor != hPrimary)
                {
                    Vector2Int winRes = DisplaySettingsManager.HasInstance
                        ? DisplaySettingsManager.Instance.CurrentWindowedResolution
                        : new Vector2Int(Screen.width, Screen.height);
                    int w = Mathf.Clamp(winRes.x, 640, mi.rcWork.Width);
                    int h = Mathf.Clamp(winRes.y, 480, mi.rcWork.Height);
                    int x = mi.rcWork.Left + (mi.rcWork.Width - w) / 2;
                    int y = mi.rcWork.Top + (mi.rcWork.Height - h) / 2;
                    SetWindowPos(hwnd, IntPtr.Zero, x, y, w, h, SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
                    log?.Invoke($"[PrimaryDisplayAligner] 窗口模式已迁至主屏 ({x},{y} {w}x{h})");
                }
                return;
            }

            // Fullscreen / Borderless mode: ensure we are on the primary monitor AND NOT stuck in Windowed/MaximizedWindow
            bool stuckWindowed = Screen.fullScreenMode == FullScreenMode.Windowed ||
                                 Screen.fullScreenMode == FullScreenMode.MaximizedWindow;
            bool wrongMonitor = displays.Count > 1 && hwnd != IntPtr.Zero && curMonitor != hPrimary;
            bool wrongSize = Screen.width != primaryW || Screen.height != primaryH;

            if (wrongMonitor)
            {
                // Temporarily position onto primary monitor without SWP_FRAMECHANGED forcing caption borders,
                // then immediately invoke the game's native ApplyFullscreen / ApplyBorderless.
                SetWindowPos(hwnd, IntPtr.Zero, mi.rcMonitor.Left, mi.rcMonitor.Top, primaryW, primaryH, SWP_NOZORDER | SWP_NOACTIVATE);
                ApplyNativeNonWindowedMode(primaryW, primaryH, log);
            }
            else if (stuckWindowed || wrongSize)
            {
                ApplyNativeNonWindowedMode(primaryW, primaryH, log);
            }
        }

        private sealed class AlignRunner : MonoBehaviour
        {
            private Action<string> _log;

            public void Initialize(Action<string> log)
            {
                _log = log;
                StartCoroutine(RunCheckSequence());
            }

            private IEnumerator RunCheckSequence()
            {
                yield return null;
                SafeVerify();

                yield return new WaitForSecondsRealtime(0.30f);
                SafeVerify();

                yield return new WaitForSecondsRealtime(0.85f);
                SafeVerify();

                if (_runnerObject == gameObject)
                {
                    _runnerObject = null;
                }
                Destroy(gameObject);
            }

            private void SafeVerify()
            {
                try
                {
                    VerifyAndSnapWindowToPrimary(_log);
                }
                catch (Exception ex)
                {
                    _log?.Invoke("[PrimaryDisplayAligner] 校验异常: " + ex.Message);
                }
            }
        }
    }
}
