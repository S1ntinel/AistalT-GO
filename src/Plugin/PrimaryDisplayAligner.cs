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
    /// overriding stale UnitySelectMonitor registry state or dual-GPU output ordering.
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

        private static GameObject _runnerObject;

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
            if (Application.platform != RuntimePlatform.WindowsPlayer)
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

        private static void VerifyAndSnapWindowToPrimary(Action<string> log)
        {
            if (!TryGetPrimaryMonitorInfo(out var hPrimary, out var mi))
            {
                return;
            }

            var displays = new List<DisplayInfo>();
            Screen.GetDisplayLayout(displays);
            if (displays.Count <= 1)
            {
                return;
            }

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

            IntPtr hwnd = FindUnityWindowHandle();
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            IntPtr curMonitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            int primaryW = mi.rcMonitor.Width;
            int primaryH = mi.rcMonitor.Height;
            bool isWindowed = DisplaySettingsManager.HasInstance
                ? DisplaySettingsManager.Instance.IsWindowed
                : (Screen.fullScreenMode == FullScreenMode.Windowed);

            if (curMonitor != hPrimary)
            {
                if (isWindowed)
                {
                    Vector2Int winRes = DisplaySettingsManager.HasInstance
                        ? DisplaySettingsManager.Instance.CurrentWindowedResolution
                        : new Vector2Int(Screen.width, Screen.height);
                    int w = Mathf.Clamp(winRes.x, 640, mi.rcWork.Width);
                    int h = Mathf.Clamp(winRes.y, 480, mi.rcWork.Height);
                    int x = mi.rcWork.Left + (mi.rcWork.Width - w) / 2;
                    int y = mi.rcWork.Top + (mi.rcWork.Height - h) / 2;
                    SetWindowPos(hwnd, IntPtr.Zero, x, y, w, h, SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
                }
                else
                {
                    SetWindowPos(hwnd, IntPtr.Zero, mi.rcMonitor.Left, mi.rcMonitor.Top, primaryW, primaryH, SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
                    Screen.SetResolution(primaryW, primaryH, Screen.fullScreenMode);
                }

                log?.Invoke($"[PrimaryDisplayAligner] Win32 强制迁移窗口至系统主屏 ({mi.rcMonitor.Left},{mi.rcMonitor.Top} {primaryW}x{primaryH}, windowed={isWindowed})");
            }
            else if (!isWindowed && (Screen.width != primaryW || Screen.height != primaryH))
            {
                Screen.SetResolution(primaryW, primaryH, Screen.fullScreenMode);
                log?.Invoke($"[PrimaryDisplayAligner] 已同步系统主屏原生分辨率: {primaryW}x{primaryH}");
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

                yield return new WaitForSecondsRealtime(0.25f);
                SafeVerify();

                yield return new WaitForSecondsRealtime(0.75f);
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
