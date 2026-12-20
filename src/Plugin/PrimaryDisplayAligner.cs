using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using InfantGod.Core.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace L1nkO.PersonaRenamer
{
    /// <summary>
    /// 1. Aligns the game window to the Windows Primary Display on multi-monitor setups.
    /// 2. Promotes ExclusiveFullScreen to FullScreenWindow (borderless fullscreen) so Alt-Tab /
    ///    multi-monitor focus switch NEVER minimizes the game window.
    /// 3. Freezes gameplay & throttles rendering/loop when the window loses focus to cut CPU/GPU
    ///    usage in background, and restores exact foreground settings immediately on focus return.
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
        private static readonly MethodInfo ApplyBorderlessMethod =
            typeof(DisplaySettingsManager).GetMethod("ApplyBorderless", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(bool) }, null);

        private static GameObject _runnerObject;
        private static AlignRunner _runner;
        private static bool _isReapplyingNativeMode;
        private static bool _isBackgroundFrozen;

        public static bool IsBackgroundFrozen => _isBackgroundFrozen;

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
                    _runner = _runnerObject.AddComponent<AlignRunner>();
                    _runner.Initialize(log);
                }
                else if (_runner != null)
                {
                    _runner.RestartAlignment(log);
                }
            }
            catch (Exception ex)
            {
                log?.Invoke("[PrimaryDisplayAligner] 主屏对齐初始化异常: " + ex.Message);
            }
        }

        /// <summary>
        /// Converts ExclusiveFullScreen -> FullScreenWindow (borderless fullscreen) so Windows D3D11
        /// never auto-minimizes the game when switching monitors or Alt-Tabbing.
        /// </summary>
        public static void EnsureNonMinimizingFullscreen(Action<string> log)
        {
            if (Application.platform != RuntimePlatform.WindowsPlayer || _isReapplyingNativeMode)
            {
                return;
            }
            try
            {
                if (Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen)
                {
                    _isReapplyingNativeMode = true;
                    try
                    {
                        int w = Screen.width > 0 ? Screen.width : Display.main.systemWidth;
                        int h = Screen.height > 0 ? Screen.height : Display.main.systemHeight;
                        Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
                        log?.Invoke($"[PrimaryDisplayAligner] 已将独占全屏转为无边框全屏 ({w}x{h})，防止切屏自动最小化。");
                    }
                    finally
                    {
                        _isReapplyingNativeMode = false;
                    }
                }
            }
            catch (Exception ex)
            {
                log?.Invoke("[PrimaryDisplayAligner] EnsureNonMinimizingFullscreen 异常: " + ex.Message);
            }
        }

        public static void Cleanup()
        {
            if (_runner != null)
            {
                _runner.RestoreForegroundNow();
                _runner = null;
            }
            if (_runnerObject != null)
            {
                UnityEngine.Object.Destroy(_runnerObject);
                _runnerObject = null;
            }
            _isBackgroundFrozen = false;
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
                    if (mode == DisplaySettingsManager.ScreenMode.Fullscreen ||
                        mode == DisplaySettingsManager.ScreenMode.Borderless)
                    {
                        // Always use FullScreenWindow (borderless fullscreen) on Windows so Alt-Tab /
                        // clicking another monitor keeps the game visible in place instead of minimizing.
                        if (ApplyBorderlessMethod != null && mode == DisplaySettingsManager.ScreenMode.Borderless)
                        {
                            ApplyBorderlessMethod.Invoke(dsm, new object[] { false });
                        }
                        else
                        {
                            Screen.SetResolution(primaryW, primaryH, FullScreenMode.FullScreenWindow);
                        }
                        log?.Invoke($"[PrimaryDisplayAligner] 已按防切屏最小化模式应用全屏 (FullScreenWindow {primaryW}x{primaryH})");
                        return;
                    }
                }

                // Fallback when DisplaySettingsManager not yet ready: use native FullScreenWindow
                Screen.SetResolution(primaryW, primaryH, FullScreenMode.FullScreenWindow);
                log?.Invoke($"[PrimaryDisplayAligner] 已恢复无边框全屏模式 ({primaryW}x{primaryH})");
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

            // Fullscreen / Borderless mode: ensure we are on the primary monitor, NOT stuck in Windowed/MaximizedWindow,
            // AND NOT in ExclusiveFullScreen (which causes Windows to auto-minimize on focus loss).
            bool stuckWindowed = Screen.fullScreenMode == FullScreenMode.Windowed ||
                                 Screen.fullScreenMode == FullScreenMode.MaximizedWindow;
            bool isExclusive = Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen;
            bool wrongMonitor = displays.Count > 1 && hwnd != IntPtr.Zero && curMonitor != hPrimary;
            bool wrongSize = Screen.width != primaryW || Screen.height != primaryH;

            if (wrongMonitor)
            {
                SetWindowPos(hwnd, IntPtr.Zero, mi.rcMonitor.Left, mi.rcMonitor.Top, primaryW, primaryH, SWP_NOZORDER | SWP_NOACTIVATE);
                ApplyNativeNonWindowedMode(primaryW, primaryH, log);
            }
            else if (stuckWindowed || isExclusive || wrongSize)
            {
                ApplyNativeNonWindowedMode(primaryW, primaryH, log);
            }
        }

        /// <summary>
        /// Persistent runner handling initial primary-monitor alignment plus background freeze/throttle
        /// when the user switches focus away from the game window.
        /// </summary>
        private sealed class AlignRunner : MonoBehaviour
        {
            private Action<string> _log;
            private Coroutine _alignCoroutine;

            // Saved foreground state restored cleanly when focus returns
            private bool _hasSavedForeground;
            private float _savedTimeScale = 1f;
            private int _savedVSyncCount = 1;
            private int _savedTargetFps = 60;
            private int _savedRenderInterval = 1;
            private bool _savedRunInBackground = true;

            public void Initialize(Action<string> log)
            {
                _log = log;
                // Keep game responsive in foreground, and suspend/freeze immediately on focus loss
                Application.runInBackground = false;
                RestartAlignment(log);
            }

            public void RestartAlignment(Action<string> log)
            {
                _log = log ?? _log;
                if (_alignCoroutine != null)
                {
                    StopCoroutine(_alignCoroutine);
                }
                _alignCoroutine = StartCoroutine(RunCheckSequence());
            }

            private IEnumerator RunCheckSequence()
            {
                yield return null;
                SafeVerify();

                yield return new WaitForSecondsRealtime(0.30f);
                SafeVerify();

                yield return new WaitForSecondsRealtime(0.85f);
                SafeVerify();

                _alignCoroutine = null;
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

            private void OnApplicationFocus(bool hasFocus)
            {
                if (!hasFocus)
                {
                    EnterBackgroundFreeze();
                }
                else
                {
                    RestoreForegroundNow();
                }
            }

            private void OnDestroy()
            {
                RestoreForegroundNow();
            }

            private void EnterBackgroundFreeze()
            {
                if (_isBackgroundFrozen) return;
                try
                {
                    // Ensure non-windowed mode is FullScreenWindow so DWM keeps the frozen frame on screen
                    EnsureNonMinimizingFullscreen(_log);

                    _savedTimeScale = Time.timeScale;
                    _savedVSyncCount = QualitySettings.vSyncCount;
                    _savedTargetFps = Application.targetFrameRate;
                    _savedRenderInterval = Math.Max(1, OnDemandRendering.renderFrameInterval);
                    _savedRunInBackground = Application.runInBackground;
                    _hasSavedForeground = true;
                    _isBackgroundFrozen = true;

                    // Freeze simulation & halt background rendering to minimize CPU/GPU usage
                    Time.timeScale = 0f;
                    Application.runInBackground = false;
                    QualitySettings.vSyncCount = 0;
                    Application.targetFrameRate = 1;
                    OnDemandRendering.renderFrameInterval = 60;
                }
                catch (Exception ex)
                {
                    _log?.Invoke("[PrimaryDisplayAligner] 后台冻结异常: " + ex.Message);
                }
            }

            public void RestoreForegroundNow()
            {
                if (!_isBackgroundFrozen && !_hasSavedForeground) return;
                try
                {
                    _isBackgroundFrozen = false;
                    OnDemandRendering.renderFrameInterval = _hasSavedForeground ? Math.Max(1, _savedRenderInterval) : 1;
                    Time.timeScale = _hasSavedForeground ? _savedTimeScale : 1f;
                    QualitySettings.vSyncCount = _hasSavedForeground ? _savedVSyncCount : 1;
                    Application.targetFrameRate = _hasSavedForeground ? _savedTargetFps : 60;
                    Application.runInBackground = _hasSavedForeground ? _savedRunInBackground : false;
                    _hasSavedForeground = false;

                    if (DisplaySettingsManager.HasInstance && DisplaySettingsManager.Instance != null)
                    {
                        DisplaySettingsManager.Instance.ApplyPerformanceSettings();
                    }
                    EnsureNonMinimizingFullscreen(_log);
                }
                catch (Exception ex)
                {
                    _log?.Invoke("[PrimaryDisplayAligner] 前台恢复异常: " + ex.Message);
                }
            }
        }
    }
}
