using System;
using System.Reflection;
using FairyGUI;
using HarmonyLib;
using InfantGod.Core.OSSystem;
using UnityEngine;

namespace L1nkO.PersonaRenamer
{
    /// <summary>
    /// Displays a native-styled "剧情树 / Flowchart" top extension cap seamlessly above the bottom-left
    /// Start popup menu ONLY when the menu is expanded, without mutating m_Menu_List or m_TaskBar_Menu
    /// (completely eliminating m_Mask occlusion and GameExitController Button_Close hijacking).
    /// Also installs F8/Esc hotkeys and blocks OSManager's Escape handler while StoryTree is open.
    /// </summary>
    internal static class StartMenuInjector
    {
        private const string CapName = "L1nkO_StartMenu_StoryTreeCap";
        private static readonly FieldInfo WorkspaceTypedField =
            AccessTools.Field(typeof(OSManager), "_workspaceTyped");
        private static readonly FieldInfo WorkspaceRawField =
            AccessTools.Field(typeof(OSManager), "_workspace");

        // Exact sampled native Start Menu colors matching UI_TaskBar_Menu
        private static readonly Color ColMenuBg = new Color(54f / 255f, 58f / 255f, 64f / 255f, 1f);
        private static readonly Color ColMenuText = new Color(227f / 255f, 221f / 255f, 188f / 255f, 1f);
        private static readonly Color ColHoverBg = new Color(232f / 255f, 224f / 255f, 190f / 255f, 1f);
        private static readonly Color ColHoverFg = new Color(54f / 255f, 58f / 255f, 64f / 255f, 1f);
        private const float PixelChamfer = 4f;
        private const float BottomBridgeOverlap = 2f;

        private static Action<string> _log;
        private static WeakReference _lastOSManager;
        private static Texture2D _treeIconCream;
        private static Texture2D _treeIconDark;
        private static StoryTreeHotkeyRunner _hotkeyRunner;

        // Live TaskBar popup attachment state
        private static GComponent _capButton;
        private static GImage _capIcon;
        private static GTextField _capLabel;
        private static GGraph _capBgTop;
        private static GGraph _capBgBody;
        private static GGraph _capBgBridge;
        private static GGraph _capHoverTop;
        private static GGraph _capHoverMid;
        private static GGraph _capHoverBot;
        private static GComponent _trackedMenu;
        private static GList _trackedMenuList;
        private static Controller _trackedExpandCtrl;
        private static float _capRowHeight = 52f;
        private static float _capRowStride = 52f;
        private static float _hoverInsetLeft = 6f;
        private static float _hoverInsetRight = 6f;
        private static float _hoverInsetVert = 2f;
        private static bool _capHovered;

        internal static OSManager LastKnownOSManager =>
            (_lastOSManager?.Target is OSManager os && os != null) ? os : null;

        internal static void Install(Harmony harmony, Action<string> log)
        {
            _log = log;
            try
            {
                var bindSettings = AccessTools.Method(typeof(OSManager), "BindWorkspaceSettingsControls");
                if (bindSettings != null)
                {
                    harmony.Patch(bindSettings, postfix: new HarmonyMethod(typeof(StartMenuInjector), nameof(OnBindWorkspaceSettingsPostfix)));
                }
                else
                {
                    log?.Invoke("[StartMenuInjector] 未找到 OSManager.BindWorkspaceSettingsControls");
                }

                // Prevent OSManager's Escape shortcut from firing while StoryTree overlay is open or on the frame it closes
                var escMethod = AccessTools.Method(typeof(OSManager), "UpdateEscapeShortcut");
                if (escMethod != null)
                {
                    harmony.Patch(escMethod, prefix: new HarmonyMethod(typeof(StartMenuInjector), nameof(OnUpdateEscapeShortcutPrefix)));
                }

                // Prevent Space/Enter from leaking to the underlying real LiveStream while Replay LiveStream or StoryTree is open
                var speakerMgrType = AccessTools.TypeByName("InfantGod.UI.WindowSystem.Windows.LiveStreamSpeakerManager");
                if (speakerMgrType != null)
                {
                    var nextHotkey = AccessTools.Method(speakerMgrType, "TryTriggerNextLineByHotKey");
                    if (nextHotkey != null)
                    {
                        harmony.Patch(nextHotkey, prefix: new HarmonyMethod(typeof(StartMenuInjector), nameof(OnBlockLiveStreamHotkeysPrefix)));
                    }
                    var danmakuEnter = AccessTools.Method(speakerMgrType, "TrySendDanmakuByEnter");
                    if (danmakuEnter != null)
                    {
                        harmony.Patch(danmakuEnter, prefix: new HarmonyMethod(typeof(StartMenuInjector), nameof(OnBlockLiveStreamHotkeysPrefix)));
                    }
                }

                var liveOs = OSManager.HasInstance ? OSManager.Instance : UnityEngine.Object.FindObjectOfType<OSManager>();
                if (liveOs != null)
                {
                    TryInject(liveOs);
                }
            }
            catch (Exception ex)
            {
                log?.Invoke("[StartMenuInjector] 安装补丁失败: " + ex.Message);
            }
        }

        private static bool OnUpdateEscapeShortcutPrefix()
        {
            if (StorySceneViewerWindow.IsOpen ||
                StoryTreeWindow.IsOpen ||
                Time.frameCount <= StoryTreeWindow.LastClosedFrame + 1 ||
                Time.frameCount <= StorySceneViewerWindow.LastClosedFrame + 1)
            {
                return false;
            }
            return true;
        }

        private static bool OnBlockLiveStreamHotkeysPrefix()
        {
            if (StorySceneViewerWindow.IsOpen ||
                StoryTreeWindow.IsOpen ||
                Time.frameCount <= StoryTreeWindow.LastClosedFrame + 1 ||
                Time.frameCount <= StorySceneViewerWindow.LastClosedFrame + 1)
            {
                return false;
            }
            return true;
        }

        private static void OnBindWorkspaceSettingsPostfix(OSManager __instance)
        {
            TryInject(__instance);
        }

        internal static void TryInject(OSManager os)
        {
            if (os == null) return;
            _lastOSManager = new WeakReference(os);
            try
            {
                EnsureHotkeyRunner(os);

                var workspace = (WorkspaceTypedField?.GetValue(os) ?? WorkspaceRawField?.GetValue(os)) as GComponent;
                var taskBar = GetFieldOrChild(workspace, "m_TaskBar", "TaskBar") as GComponent;
                var menu = GetFieldOrChild(taskBar, "m_TaskBar_Menu", "TaskBar_Menu") as GComponent;
                var menuList = GetFieldOrChild(menu, "m_Menu_List", "Menu_List") as GList;
                var expandCtrl = GetFieldOrController(taskBar, "m_ExpandMenu", "ExpandMenu")
                                 ?? GetFieldOrController(menu, "m_ExpandMenu", "ExpandMenu");

                if (taskBar == null || menu == null || menuList == null)
                {
                    _log?.Invoke("[StartMenuInjector] 桌面 TaskBar_Menu 尚未就绪，跳过注入。");
                    return;
                }

                _trackedMenu = menu;
                _trackedMenuList = menuList;
                _trackedExpandCtrl = expandCtrl;

                // Clean up any stale cap from previous workspace instance
                var existing = taskBar.GetChild(CapName) as GComponent;
                if (existing != null && !existing.isDisposed)
                {
                    existing.RemoveFromParent();
                    existing.Dispose();
                }

                // Measure outer panel width & exact native row geometry from UI_TaskBar_Menu + m_Menu_List
                float panelW = menu.width > 60f ? menu.width : (menuList.width > 60f ? menuList.width : 260f);
                float listOffsetX = Mathf.Max(0f, menuList.xMin);
                float itemW = menuList.width > 60f ? menuList.width : panelW;
                float itemH = 52f;
                float rowStride = 52f;
                float sampleOffsetX = 0f;
                string sampleFont = null;
                int sampleFontSize = 22;
                Color sampleTextColor = ColMenuText;
                float iconCenterX = listOffsetX + 32f;
                float iconCenterY = itemH * 0.5f;
                float iconSize = 36f;
                float textX = listOffsetX + 74f;
                float textY = 0f;
                float textH = itemH;
                bool iconFound = false;

                if (menuList.numChildren > 0 && menuList.GetChildAt(0) is GComponent sample)
                {
                    if (sample.width > 60f) itemW = sample.width;
                    if (sample.height >= 24f && sample.height <= 120f) itemH = sample.height;
                    rowStride = itemH + Mathf.Max(0f, menuList.lineGap);
                    if (menuList.numChildren > 1)
                    {
                        var second = menuList.GetChildAt(1);
                        float dy = second.yMin - sample.yMin;
                        if (dy >= itemH * 0.8f && dy <= itemH * 1.6f) rowStride = dy;
                    }
                    sampleOffsetX = Mathf.Max(0f, sample.xMin);
                    float itemOriginX = listOffsetX + sampleOffsetX;
                    iconCenterY = itemH * 0.5f;
                    textH = itemH;

                    // Prefer named "title" / "icon" children used by FairyGUI GButton templates
                    GTextField stf = sample.GetChild("title") as GTextField;
                    GObject iconObj = sample.GetChild("icon");

                    for (int i = 0; i < sample.numChildren; i++)
                    {
                        var ch = sample.GetChildAt(i);
                        if (stf == null && ch is GTextField tf) stf = tf;
                        if (iconObj == null && (ch is GLoader || ch is GImage) &&
                            ch.xMin < itemW * 0.45f &&
                            ch.width >= 14f && ch.width <= itemH * 1.15f &&
                            ch.height >= 14f && ch.height <= itemH * 1.15f)
                        {
                            iconObj = ch;
                        }
                    }

                    if (stf != null)
                    {
                        if (stf.textFormat != null)
                        {
                            if (!string.IsNullOrEmpty(stf.textFormat.font)) sampleFont = stf.textFormat.font;
                            if (stf.textFormat.size >= 12) sampleFontSize = stf.textFormat.size;
                            if (stf.textFormat.color.a > 0.5f &&
                                (stf.textFormat.color.r > 0.5f || stf.textFormat.color.g > 0.5f))
                            {
                                sampleTextColor = stf.textFormat.color;
                            }
                        }
                        textX = itemOriginX + stf.xMin;
                        textY = stf.yMin;
                        if (stf.height >= 16f && stf.height <= itemH) textH = stf.height;
                    }

                    if (iconObj != null)
                    {
                        iconFound = true;
                        float rawW = iconObj.width > 0f ? iconObj.width : itemH * 0.68f;
                        float rawH = iconObj.height > 0f ? iconObj.height : itemH * 0.68f;
                        // Match native icon visual footprint cleanly without artificial 32px down-clamping
                        iconSize = Mathf.Clamp(Mathf.Min(rawW, rawH) * 0.92f, 24f, itemH * 0.78f);
                        iconCenterX = itemOriginX + iconObj.xMin + rawW * 0.5f;
                        iconCenterY = iconObj.yMin + rawH * 0.5f;
                    }
                    else
                    {
                        iconSize = Mathf.Clamp(itemH * 0.66f, 24f, itemH * 0.76f);
                        iconCenterX = itemOriginX + Mathf.Max(iconSize * 0.5f + 12f, (textX - itemOriginX) * 0.5f);
                    }

                    _hoverInsetLeft = Mathf.Clamp(itemOriginX, 3f, 14f);
                    _hoverInsetRight = Mathf.Clamp(panelW - (itemOriginX + itemW), 3f, 14f);
                    if (_hoverInsetLeft < 4f) _hoverInsetLeft = 4f;
                    if (_hoverInsetRight < 4f) _hoverInsetRight = 4f;
                }
                else
                {
                    iconSize = Mathf.Clamp(itemH * 0.66f, 24f, 44f);
                    _hoverInsetLeft = 6f;
                    _hoverInsetRight = 6f;
                }

                _capRowHeight = itemH;
                _capRowStride = rowStride;
                _hoverInsetVert = 2f;
                _capHovered = false;
                float totalCapH = rowStride + BottomBridgeOverlap;

                // Build seamless top extension cap on taskBar:
                // - Outer panel in exact native slate RGB(54, 58, 64) with 4px top pixel chamfers
                // - Seamless bottom bridge covers top chamfer / seam of UI_TaskBar_Menu
                // - Inner 4-corner pixel-chamfered cream hover pill RGB(232, 224, 190) identical to native rows
                var cap = new GComponent { name = CapName };
                cap.SetSize(panelW, totalCapH);
                cap.visible = false;

                var bgTop = new GGraph { name = "bg_top" };
                var bgBody = new GGraph { name = "bg_body" };
                var bgBridge = new GGraph { name = "bg_bridge" };
                cap.AddChild(bgTop);
                cap.AddChild(bgBody);
                cap.AddChild(bgBridge);

                var hoverTop = new GGraph { name = "hover_top", visible = false };
                var hoverMid = new GGraph { name = "hover_mid", visible = false };
                var hoverBot = new GGraph { name = "hover_bot", visible = false };
                cap.AddChild(hoverTop);
                cap.AddChild(hoverMid);
                cap.AddChild(hoverBot);

                // Crisp 16x16 pixel flowchart tree icon in both cream (normal) and dark slate (hover)
                var creamTex = GetOrCreateTreeIcon(false);
                GetOrCreateTreeIcon(true);
                GImage iconImg = null;
                if (creamTex != null)
                {
                    iconImg = new GImage { name = "icon", texture = new NTexture(creamTex) };
                    iconImg.SetSize(iconSize, iconSize);
                    iconImg.SetXY(Mathf.Round(iconCenterX - iconSize * 0.5f), Mathf.Round(iconCenterY - iconSize * 0.5f));
                    cap.AddChild(iconImg);
                }

                var lbl = new GTextField { name = "label" };
                lbl.SetXY(Mathf.Round(textX), Mathf.Round(textY));
                lbl.SetSize(Mathf.Max(60f, panelW - textX - _hoverInsetRight - 8f), textH);
                lbl.align = AlignType.Left;
                lbl.verticalAlign = VertAlignType.Middle;
                lbl.singleLine = true;
                lbl.autoSize = AutoSizeType.Shrink;
                var fmt = lbl.textFormat;
                if (!string.IsNullOrEmpty(sampleFont)) fmt.font = sampleFont;
                fmt.size = sampleFontSize;
                fmt.color = sampleTextColor;
                lbl.textFormat = fmt;
                cap.AddChild(lbl);

                _capButton = cap;
                _capIcon = iconImg;
                _capLabel = lbl;
                _capBgTop = bgTop;
                _capBgBody = bgBody;
                _capBgBridge = bgBridge;
                _capHoverTop = hoverTop;
                _capHoverMid = hoverMid;
                _capHoverBot = hoverBot;

                RedrawCapLayout(panelW);
                ApplyHoverVisual(false);

                cap.onRollOver.Add(() => ApplyHoverVisual(true));
                cap.onRollOut.Add(() => ApplyHoverVisual(false));
                cap.onClick.Add(ctx =>
                {
                    ctx.StopPropagation();
                    ApplyHoverVisual(false);
                    try
                    {
                        if (_trackedExpandCtrl != null) _trackedExpandCtrl.selectedIndex = 0;
                    }
                    catch { }
                    cap.visible = false;
                    StoryTreeWindow.Show();
                });

                taskBar.AddChild(cap);
                UpdateCapLabel();

                if (expandCtrl != null)
                {
                    expandCtrl.onChanged.Add(SyncCapVisibilityAndPosition);
                }

                SyncCapVisibilityAndPosition();
                _log?.Invoke($"[StartMenuInjector] 已挂载原生像素风格 Start 菜单「剧情树」扩展项 (panelW={panelW:0}, itemH={itemH:0}, iconSize={iconSize:0}, iconFound={iconFound})。");
            }
            catch (Exception ex)
            {
                _log?.Invoke("[StartMenuInjector] 挂载 Start 菜单扩展项异常: " + ex.Message);
            }
        }

        private static void RedrawCapLayout(float panelW)
        {
            float c = PixelChamfer;
            float topW = Mathf.Max(8f, panelW - c * 2f);
            float bodyH = Mathf.Max(4f, _capRowStride - c);

            if (_capBgTop != null)
            {
                _capBgTop.SetXY(c, 0f);
                _capBgTop.SetSize(topW, c);
                _capBgTop.DrawRect(topW, c, 0, Color.clear, ColMenuBg);
            }
            if (_capBgBody != null)
            {
                _capBgBody.SetXY(0f, c);
                _capBgBody.SetSize(panelW, bodyH);
                _capBgBody.DrawRect(panelW, bodyH, 0, Color.clear, ColMenuBg);
            }
            if (_capBgBridge != null)
            {
                _capBgBridge.SetXY(0f, _capRowStride);
                _capBgBridge.SetSize(panelW, BottomBridgeOverlap);
                _capBgBridge.DrawRect(panelW, BottomBridgeOverlap, 0, Color.clear, ColMenuBg);
            }

            // 4-corner pixel-chamfered cream highlight pill matching native UI_TaskBar_Menu hover
            float hx = _hoverInsetLeft;
            float hw = Mathf.Max(20f, panelW - _hoverInsetLeft - _hoverInsetRight);
            float hy = _hoverInsetVert;
            float hh = Mathf.Max(16f, _capRowHeight - _hoverInsetVert * 2f);
            float hc = PixelChamfer;
            float hInnerW = Mathf.Max(8f, hw - hc * 2f);
            float hMidH = Mathf.Max(4f, hh - hc * 2f);

            if (_capHoverTop != null)
            {
                _capHoverTop.SetXY(hx + hc, hy);
                _capHoverTop.SetSize(hInnerW, hc);
                _capHoverTop.DrawRect(hInnerW, hc, 0, Color.clear, ColHoverBg);
            }
            if (_capHoverMid != null)
            {
                _capHoverMid.SetXY(hx, hy + hc);
                _capHoverMid.SetSize(hw, hMidH);
                _capHoverMid.DrawRect(hw, hMidH, 0, Color.clear, ColHoverBg);
            }
            if (_capHoverBot != null)
            {
                _capHoverBot.SetXY(hx + hc, hy + hc + hMidH);
                _capHoverBot.SetSize(hInnerW, hc);
                _capHoverBot.DrawRect(hInnerW, hc, 0, Color.clear, ColHoverBg);
            }
        }

        private static void ApplyHoverVisual(bool hovered)
        {
            _capHovered = hovered;
            if (_capHoverTop != null) _capHoverTop.visible = hovered;
            if (_capHoverMid != null) _capHoverMid.visible = hovered;
            if (_capHoverBot != null) _capHoverBot.visible = hovered;

            if (_capIcon != null && !_capIcon.isDisposed)
            {
                var tex = GetOrCreateTreeIcon(hovered);
                if (tex != null) _capIcon.texture = new NTexture(tex);
            }
            if (_capLabel != null && !_capLabel.isDisposed)
            {
                var fmt = _capLabel.textFormat;
                fmt.color = hovered ? ColHoverFg : ColMenuText;
                _capLabel.textFormat = fmt;
            }
        }

        internal static void SyncCapVisibilityAndPosition()
        {
            if (_capButton == null || _capButton.isDisposed || _trackedMenu == null || _trackedMenu.isDisposed || _trackedMenuList == null || _trackedMenuList.isDisposed)
                return;

            bool expanded = IsStartMenuExpanded();
            if (!expanded)
            {
                if (_capButton.visible)
                {
                    ApplyHoverVisual(false);
                    _capButton.visible = false;
                }
                return;
            }

            float targetW = _trackedMenu.width > 60f ? _trackedMenu.width : _trackedMenuList.width;
            float targetX = _trackedMenu.xMin;
            float targetY = _trackedMenu.yMin + _trackedMenuList.yMin - _capRowStride;

            if (Mathf.Abs(_capButton.width - targetW) > 1f)
            {
                _capButton.SetSize(targetW, _capRowStride + BottomBridgeOverlap);
                RedrawCapLayout(targetW);
                if (_capLabel != null)
                {
                    _capLabel.width = Mathf.Max(60f, targetW - _capLabel.xMin - _hoverInsetRight - 8f);
                }
            }
            _capButton.SetXY(targetX, targetY);
            if (!_capButton.visible) _capButton.visible = true;
        }

        private static bool IsStartMenuExpanded()
        {
            if (_trackedExpandCtrl != null)
            {
                string page = _trackedExpandCtrl.selectedPage ?? "";
                if (string.Equals(page, "yes", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(page, "open", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(page, "expand", StringComparison.OrdinalIgnoreCase))
                    return true;
                if (string.Equals(page, "no", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(page, "close", StringComparison.OrdinalIgnoreCase))
                    return false;
                return _trackedExpandCtrl.selectedIndex != 0;
            }
            return _trackedMenu != null && _trackedMenu.visible;
        }

        internal static void RefreshLanguage()
        {
            UpdateCapLabel();
            StoryTreeWindow.RefreshIfOpen();
            StorySceneViewerWindow.RefreshIfOpen();
        }

        internal static void Cleanup()
        {
            StorySceneViewerWindow.Dispose();
            StoryTreeWindow.Dispose();
            StoryTreeRuntime.CleanupPortraitCache();
            if (_capButton != null && !_capButton.isDisposed)
            {
                _capButton.RemoveFromParent();
                _capButton.Dispose();
            }
            _capButton = null;
            _capIcon = null;
            _capLabel = null;
            _capBgTop = null;
            _capBgBody = null;
            _capBgBridge = null;
            _capHoverTop = null;
            _capHoverMid = null;
            _capHoverBot = null;
            _trackedMenu = null;
            _trackedMenuList = null;
            _trackedExpandCtrl = null;

            if (_hotkeyRunner != null)
            {
                UnityEngine.Object.Destroy(_hotkeyRunner);
                _hotkeyRunner = null;
            }
            if (_treeIconCream != null)
            {
                UnityEngine.Object.Destroy(_treeIconCream);
                _treeIconCream = null;
            }
            if (_treeIconDark != null)
            {
                UnityEngine.Object.Destroy(_treeIconDark);
                _treeIconDark = null;
            }
        }

        private static void UpdateCapLabel()
        {
            if (_capLabel != null && !_capLabel.isDisposed)
            {
                _capLabel.text = StoryTreeLocalization.Get("menu_item");
            }
        }

        private static Texture2D GetOrCreateTreeIcon(bool dark)
        {
            if (dark && _treeIconDark != null) return _treeIconDark;
            if (!dark && _treeIconCream != null) return _treeIconCream;

            // Bold 16x16 pixel flowchart tree icon spanning 1..14 to match native bug/sliders/floppy stroke weight
            string[] bmp =
            {
                "................",
                "....########....",
                "....#......#....",
                "....#......#....",
                "....########....",
                ".......##.......",
                ".......##.......",
                "..############..",
                "..##........##..",
                "..##........##..",
                ".#####....#####.",
                ".#...#....#...#.",
                ".#####....#####.",
                "...........##...",
                "........######..",
                "................"
            };
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color fg = dark ? ColHoverFg : ColMenuText;
            Color clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < 16; y++)
            {
                string row = bmp[15 - y];
                for (int x = 0; x < 16; x++)
                {
                    tex.SetPixel(x, y, row[x] == '#' ? fg : clear);
                }
            }
            tex.Apply();
            if (dark) _treeIconDark = tex;
            else _treeIconCream = tex;
            return tex;
        }

        private static GObject GetFieldOrChild(GComponent parent, string fieldName, string childName)
        {
            if (parent == null) return null;
            var f = AccessTools.Field(parent.GetType(), fieldName);
            if (f != null && f.GetValue(parent) is GObject g) return g;
            return parent.GetChild(childName);
        }

        private static Controller GetFieldOrController(GComponent parent, string fieldName, string ctrlName)
        {
            if (parent == null) return null;
            var f = AccessTools.Field(parent.GetType(), fieldName);
            if (f != null && f.GetValue(parent) is Controller c) return c;
            return parent.GetController(ctrlName);
        }

        private static void EnsureHotkeyRunner(OSManager os)
        {
            if (_hotkeyRunner != null) return;
            _hotkeyRunner = os.gameObject.GetComponent<StoryTreeHotkeyRunner>()
                            ?? os.gameObject.AddComponent<StoryTreeHotkeyRunner>();
        }

        private sealed class StoryTreeHotkeyRunner : MonoBehaviour
        {
            private void Update()
            {
                if (Input.GetKeyDown(KeyCode.F8))
                {
                    StoryTreeWindow.Toggle();
                }
                else if (StoryTreeWindow.IsOpen && Input.GetKeyDown(KeyCode.Escape))
                {
                    StoryTreeWindow.Close();
                }
                else if (StorySceneViewerWindow.IsOpen && Input.GetKeyDown(KeyCode.Escape))
                {
                    StorySceneViewerWindow.CloseToGame();
                }
                else if (StorySceneViewerWindow.IsOpen && !StoryTreeWindow.IsOpen)
                {
                    if (Input.GetKeyDown(KeyCode.Space) ||
                        Input.GetKeyDown(KeyCode.Return) ||
                        Input.GetKeyDown(KeyCode.KeypadEnter) ||
                        Input.GetKeyDown(KeyCode.RightArrow))
                    {
                        StorySceneViewerWindow.HandleKeyboardStep(next: true);
                    }
                    else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.Backspace))
                    {
                        StorySceneViewerWindow.HandleKeyboardStep(next: false);
                    }
                }
            }

            private void LateUpdate()
            {
                SyncCapVisibilityAndPosition();
            }
        }
    }
}
