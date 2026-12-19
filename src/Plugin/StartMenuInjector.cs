using System;
using System.Reflection;
using FairyGUI;
using HarmonyLib;
using InfantGod.Core.OSSystem;
using UnityEngine;

namespace L1nkO.PersonaRenamer
{
    /// <summary>
    /// Injects a localized "剧情树 / Flowchart" entry into the bottom-left Start popup menu
    /// (OS.UI_WorkSpace.m_TaskBar.m_TaskBar_Menu.m_Menu_List) and installs an F8/Esc hotkey helper.
    /// </summary>
    internal static class StartMenuInjector
    {
        private const string MenuItemName = "L1nkO_Btn_StoryTree";
        private static readonly FieldInfo WorkspaceTypedField =
            AccessTools.Field(typeof(OSManager), "_workspaceTyped");
        private static readonly FieldInfo WorkspaceRawField =
            AccessTools.Field(typeof(OSManager), "_workspace");

        private static Action<string> _log;
        private static WeakReference _injectedButton;
        private static Texture2D _treeIconTexture;
        private static StoryTreeHotkeyRunner _hotkeyRunner;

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

                // If plugin reloads while OS desktop is already live, inject immediately
                if (OSManager.Instance != null)
                {
                    TryInject(OSManager.Instance);
                }
            }
            catch (Exception ex)
            {
                log?.Invoke("[StartMenuInjector] 安装补丁失败: " + ex.Message);
            }
        }

        private static void OnBindWorkspaceSettingsPostfix(OSManager __instance)
        {
            TryInject(__instance);
        }

        internal static void TryInject(OSManager os)
        {
            if (os == null) return;
            try
            {
                EnsureHotkeyRunner(os);

                var workspace = (WorkspaceTypedField?.GetValue(os) ?? WorkspaceRawField?.GetValue(os)) as GComponent;
                var taskBar = GetFieldOrChild(workspace, "m_TaskBar", "TaskBar") as GComponent;
                var menu = GetFieldOrChild(taskBar, "m_TaskBar_Menu", "TaskBar_Menu") as GComponent;
                var menuList = GetFieldOrChild(menu, "m_Menu_List", "Menu_List") as GList;
                var expandCtrl = GetFieldOrController(taskBar, "m_ExpandMenu", "ExpandMenu");

                if (menu == null || menuList == null)
                {
                    _log?.Invoke("[StartMenuInjector] 桌面 TaskBar_Menu 尚未就绪，跳过注入。");
                    return;
                }

                // Avoid duplicate injection
                var existing = menuList.GetChild(MenuItemName) as GComponent;
                if (existing != null)
                {
                    UpdateButtonLabel(existing);
                    _injectedButton = new WeakReference(existing);
                    return;
                }

                // Clone native Start Menu button style from an existing item (e.g. Settings button)
                string templateUrl = null;
                GObject sampleItem = null;
                for (int i = 0; i < menuList.numChildren; i++)
                {
                    var child = menuList.GetChildAt(i);
                    if (child != null && !string.IsNullOrEmpty(child.resourceURL))
                    {
                        sampleItem = child;
                        templateUrl = child.resourceURL;
                        if (child.name != null && child.name.IndexOf("Setting", StringComparison.OrdinalIgnoreCase) >= 0)
                            break;
                    }
                }

                GObject created = !string.IsNullOrEmpty(templateUrl)
                    ? menuList.AddItemFromPool(templateUrl)
                    : menuList.AddItemFromPool();

                if (!(created is GComponent btnComp))
                {
                    _log?.Invoke("[StartMenuInjector] 无法从 m_Menu_List 创建菜单项。");
                    return;
                }

                btnComp.name = MenuItemName;
                if (sampleItem != null && sampleItem.width > 10f && sampleItem.height > 10f)
                {
                    btnComp.SetSize(sampleItem.width, sampleItem.height);
                }

                // Place right at top of menu list (above Save/Load/Settings) so it's immediately visible
                menuList.SetChildIndex(btnComp, 0);

                // Replace cloned icon with crisp 16x16 pixel flowchart tree icon
                ApplyTreeIcon(btnComp);

                // Localize label and prevent overflow
                UpdateButtonLabel(btnComp);

                // Clear any inherited click handlers and wire StoryTreeWindow.Show()
                btnComp.onClick.Clear();
                btnComp.onClick.Add(() =>
                {
                    try
                    {
                        if (expandCtrl != null) expandCtrl.selectedIndex = 0;
                    }
                    catch { }
                    StoryTreeWindow.Show();
                });

                // Grow menu list & menu container upward by 1 row height so nothing clips
                float deltaH = (btnComp.height > 10f ? btnComp.height : 46f) + menuList.lineGap;
                menuList.height += deltaH;
                menu.height += deltaH;
                menu.y -= deltaH;

                _injectedButton = new WeakReference(btnComp);
                _log?.Invoke("[StartMenuInjector] 已在左下角 Start 菜单注入「剧情树」入口。");
            }
            catch (Exception ex)
            {
                _log?.Invoke("[StartMenuInjector] 注入 Start 菜单异常: " + ex.Message);
            }
        }

        internal static void RefreshLanguage()
        {
            if (_injectedButton?.Target is GComponent btn && !btn.isDisposed)
            {
                UpdateButtonLabel(btn);
            }
            StoryTreeWindow.RefreshIfOpen();
        }

        internal static void Cleanup()
        {
            StoryTreeWindow.Dispose();
            if (_hotkeyRunner != null)
            {
                UnityEngine.Object.Destroy(_hotkeyRunner);
                _hotkeyRunner = null;
            }
            if (_treeIconTexture != null)
            {
                UnityEngine.Object.Destroy(_treeIconTexture);
                _treeIconTexture = null;
            }
        }

        private static void UpdateButtonLabel(GComponent btnComp)
        {
            string labelText = StoryTreeLocalization.Get("menu_item");
            GTextField tf = btnComp.GetChild("Start") as GTextField ?? btnComp.GetChild("title") as GTextField;
            if (tf == null)
            {
                for (int i = 0; i < btnComp.numChildren; i++)
                {
                    if (btnComp.GetChildAt(i) is GTextField candidate)
                    {
                        tf = candidate;
                        break;
                    }
                }
            }
            if (tf != null)
            {
                tf.text = labelText;
                tf.singleLine = true;
                tf.autoSize = AutoSizeType.Shrink;
                float maxW = Math.Max(60f, btnComp.width - tf.xMin - 10f);
                tf.width = maxW;
            }
            else if (btnComp is GButton gb)
            {
                gb.title = labelText;
            }
        }

        private static void ApplyTreeIcon(GComponent btnComp)
        {
            var tex = GetOrCreateTreeIcon();
            if (tex == null) return;
            var ntex = new NTexture(tex);

            // Replace first small square icon child (GLoader or GImage) on the left side of the button
            for (int i = 0; i < btnComp.numChildren; i++)
            {
                var child = btnComp.GetChildAt(i);
                if (child.xMin > btnComp.width * 0.45f || child.width > btnComp.width * 0.45f) continue;
                if (child is GLoader loader)
                {
                    loader.texture = ntex;
                    return;
                }
                if (child is GImage img && img.width <= 64f && img.height <= 64f)
                {
                    img.texture = ntex;
                    return;
                }
            }
        }

        private static Texture2D GetOrCreateTreeIcon()
        {
            if (_treeIconTexture != null) return _treeIconTexture;
            // Crisp 16x16 pixel-art branching flowchart icon in retro OS cream
            string[] bmp =
            {
                "................",
                ".....######.....",
                ".....#....#.....",
                ".....######.....",
                ".......##.......",
                ".......##.......",
                "...##########...",
                "...##......##...",
                "...##......##...",
                ".#####....#####.",
                ".#...#....#...#.",
                ".#####....#####.",
                "..........##....",
                "........#####...",
                "........#####...",
                "................"
            };
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color fg = new Color(0.925f, 0.902f, 0.831f, 1f);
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
            _treeIconTexture = tex;
            return _treeIconTexture;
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
            }
        }
    }
}
