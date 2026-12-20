using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Aistalt.Plugins;
using FairyGUI;
using HarmonyLib;
using I2.Loc;
using InfantGod.Core;
using InfantGod.Core.DialogueSystem;
using InfantGod.Core.Localization;
using InfantGod.Core.UI;

namespace L1nkO.PersonaRenamer
{
    [AistaltPlugin(
        Id = "l1nko.infantgod.personarenamer",
        Name = "AistalT GO",
        Version = "1.0.2",
        Author = "L1nkO",
        ApiVersion = "1.5",
        Description = "用剧情树查看分支，独立回放剧情且不改变存档进度，自定义四个人格名称。包含直播界面优化，支持 11 种语言。"
    )]
    public sealed class PersonaRenamerPlugin : IAistaltPlugin
    {
        private static IPluginContext _context;
        private static bool _resolverInstalled;
        private object _patchHandle;
        private IDisposable _consoleCmd;

        public void OnLoad(IPluginContext context)
        {
            _context = context;
            EnsureHarmonyResolver();

            PersonaNameStore.Initialize(context.DataPath);
            PersonaNameStore.Changed += StaticUiTextRewriter.RefreshAllTracked;
            PersonaNameStore.Changed += StorySceneViewerWindow.RefreshIfOpen;
            StoryTreeRuntime.Initialize(context.DataPath, typeof(PersonaRenamerPlugin).Assembly.Location, msg => context.Log(msg));
            _patchHandle = HarmonyBridge.Apply(context);
            PrimaryDisplayAligner.EnsurePrimaryDisplay(msg => context.Log(msg));

            _consoleCmd = context.RegisterConsoleCommand(
                "l1nko_names",
                "l1nko_names [reload|reset|show]",
                "查看、重载或重置 L1nkO 自定义四个人格名称配置",
                HandleConsoleCommand);

            context.Log("[L1nkO.PersonaRenamer] 插件已加载。配置文件: " + PersonaNameStore.ConfigPath);
        }

        public void OnUnload()
        {
            try
            {
                PersonaNameStore.Changed -= StaticUiTextRewriter.RefreshAllTracked;
                PersonaNameStore.Changed -= StorySceneViewerWindow.RefreshIfOpen;
                StaticUiTextRewriter.ClearTracking();
                StartMenuInjector.Cleanup();
                PrimaryDisplayAligner.Cleanup();
                _consoleCmd?.Dispose();
                _consoleCmd = null;
                if (_patchHandle != null)
                {
                    HarmonyBridge.Unpatch(_patchHandle);
                    _patchHandle = null;
                }
                _context?.Log("[L1nkO.PersonaRenamer] 插件已卸载。");
            }
            catch (Exception ex)
            {
                _context?.LogException(ex);
            }
        }

        private static string HandleConsoleCommand(string arg)
        {
            string cmd = string.IsNullOrWhiteSpace(arg) ? "show" : arg.Trim().ToLowerInvariant();
            switch (cmd)
            {
                case "reload":
                    PersonaNameStore.Reload();
                    return "已重新加载人格命名配置。";
                case "reset":
                    PersonaNameStore.ResetAll();
                    return "已重置四个人格名称为默认值。";
                default:
                    return $"Empathy={ShowOrDefault("Empathy")}, Tech={ShowOrDefault("Tech")}, Troll={ShowOrDefault("Troll")}, Kitsch={ShowOrDefault("Kitsch")} | 文件: {PersonaNameStore.ConfigPath}";
            }
        }

        private static string ShowOrDefault(string tech)
        {
            var v = PersonaNameStore.GetCustomName(tech);
            return string.IsNullOrEmpty(v) ? "(默认)" : v;
        }

        private static void EnsureHarmonyResolver()
        {
            if (_resolverInstalled) return;
            _resolverInstalled = true;

            AppDomain.CurrentDomain.AssemblyResolve += (sender, e) =>
            {
                var asmName = new AssemblyName(e.Name).Name;
                if (!string.Equals(asmName, "0Harmony", StringComparison.OrdinalIgnoreCase))
                {
                    return null;
                }

                try
                {
                    string selfDir = Path.GetDirectoryName(typeof(PersonaRenamerPlugin).Assembly.Location);
                    if (string.IsNullOrEmpty(selfDir)) return null;
                    string candidate = Path.Combine(selfDir, "lib", "0Harmony.dll");
                    if (File.Exists(candidate))
                    {
                        return Assembly.LoadFrom(candidate);
                    }
                }
                catch
                {
                    // Fall back to default resolution.
                }
                return null;
            };
        }

        /// <summary>
        /// Isolates all HarmonyLib type references so AssemblyResolve is registered before CLR resolves 0Harmony.
        /// </summary>
        private static class HarmonyBridge
        {
            private const string HarmonyId = "l1nko.infantgod.personarenamer";
            private static readonly FieldInfo MainMenuSettingsPanelField =
                typeof(FGUIMainMenuController).GetField("settingsPanelUI", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            private static readonly FieldInfo ChoosePersonalPanelField =
                typeof(InfantGod.UI.Tutorial.ChoosePersonalTutorialController).GetField("choosePersonal", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            private static readonly FieldInfo MindMapWindowField =
                typeof(InfantGod.UI.HexSystem.HexMindMapController).GetField("_window", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            private static readonly FieldInfo ModListEntryDescField =
                typeof(InfantGod.Core.ModSystem.ModLoader.ModListEntry).GetField("Description", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            public static object Apply(IPluginContext context)
            {
                var harmony = new Harmony(HarmonyId);

                // 1a. 局内桌面设置界面
                PatchPostfix(harmony, context,
                    typeof(SettingsPanelRuntimeBinder),
                    "Bind",
                    new[] { typeof(GComponent), typeof(Action) },
                    nameof(OnSettingsPanelBindPostfix));

                // 1b. 主菜单设置界面
                PatchPostfix(harmony, context,
                    typeof(FGUIMainMenuController),
                    "SetupModButtonsAndController",
                    Type.EmptyTypes,
                    nameof(OnMainMenuSetupModButtonsPostfix));

                // 若插件热重载时主菜单控制器已在场景中，立即补注一次
                TryInjectExistingMainMenu(context);

                PatchPostfix(harmony, context,
                    typeof(Attr),
                    "GetLocalizedName",
                    Type.EmptyTypes,
                    nameof(OnAttrGetLocalizedNamePostfix));

                foreach (var m in typeof(LocalizationManager).GetMethods(BindingFlags.Public | BindingFlags.Static))
                {
                    if (m.Name == "GetTranslation" && m.ReturnType == typeof(string))
                    {
                        var ps = m.GetParameters();
                        if (ps.Length >= 1 && ps[0].ParameterType == typeof(string))
                        {
                            harmony.Patch(m, postfix: new HarmonyMethod(typeof(HarmonyBridge), nameof(OnI2GetTranslationPostfix)));
                        }
                    }
                }

                PatchPostfix(harmony, context,
                    typeof(StreamerModeService),
                    "FilterPlainText",
                    new[] { typeof(string), typeof(string) },
                    nameof(OnFilterPlainTextPostfix));

                PatchPostfix(harmony, context,
                    typeof(StreamerModeService),
                    "FilterMarkupText",
                    new[] { typeof(string), typeof(string) },
                    nameof(OnFilterMarkupTextPostfix));

                // 5. 对话选项按钮文本替换（绕过 StreamerModeService 的选项分支也一并覆盖）
                PatchFirstByName(harmony, context,
                    typeof(InfantGod.UI.WindowSystem.Windows.LiveStreamOptionManager),
                    "GetOptionDisplayText",
                    nameof(OnFilterMarkupTextPostfix));

                // 6. Day1 选择人格界面（静态 .fui 文本 + GearText）
                PatchFirstByName(harmony, context,
                    typeof(InfantGod.UI.Tutorial.ChoosePersonalTutorialController),
                    "BindToWindow",
                    nameof(OnChoosePersonalBindPostfix),
                    requireStringReturn: false);

                // 7. AISTALT.exe 安装协议界面（顶部 4 Tab、右侧大标题与简介、筛选与合成面板）
                var mindMapType = typeof(InfantGod.UI.HexSystem.HexMindMapController);
                PatchFirstByName(harmony, context, mindMapType, "InitializeUI", nameof(OnMindMapUiPostfix), requireStringReturn: false);
                PatchFirstByName(harmony, context, mindMapType, "RefreshMindMapInfo", nameof(OnMindMapUiPostfix), requireStringReturn: false);
                PatchFirstByName(harmony, context, mindMapType, "RefreshAttributeList", nameof(OnMindMapUiPostfix), requireStringReturn: false);

                // 8. FairyGUI 静态人格 UI 组件构建（覆盖全部 11 种语言的 Day1 初始化选择、脑图、检定、对话标签）
                PatchPostfix(harmony, context,
                    typeof(GComponent),
                    "ConstructFromResource",
                    new[] { typeof(List<GObject>), typeof(int) },
                    nameof(OnGComponentConstructPostfix));

                // 9. 多语言切换后刷新已追踪 UI
                PatchFirstByName(harmony, context,
                    typeof(LanguageManager),
                    "SetFairyGUILanguage",
                    nameof(OnLanguageChangedPostfix),
                    requireStringReturn: false);

                // 10. 显示设置初始化与切换全屏时对齐主屏并防止切屏自动最小化
                PatchPostfix(harmony, context,
                    typeof(DisplaySettingsManager),
                    "ApplySavedSettings",
                    Type.EmptyTypes,
                    nameof(OnDisplayApplySavedSettingsPostfix));
                PatchPostfix(harmony, context,
                    typeof(DisplaySettingsManager),
                    "ApplyFullscreen",
                    new[] { typeof(bool) },
                    nameof(OnDisplayApplyFullscreenPostfix));

                // 11. 模组管理器中按当前游戏语言动态适配 AistalT GO 的多语言描述
                PatchPostfix(harmony, context,
                    typeof(InfantGod.Core.ModSystem.ModLoader),
                    "GetInstalledMods",
                    Type.EmptyTypes,
                    nameof(OnGetInstalledModsPostfix));

                LocalizationAndLayoutFixer.LanguageChanged(PersonaNameStore.GetCurrentLanguageCode());
                SaveLoadStabilityFix.Install(harmony);
                StoryTreeRuntime.Install(harmony, msg => context?.Log(msg));
                StartMenuInjector.Install(harmony, msg => context?.Log(msg));
                return harmony;
            }

            private static void PatchFirstByName(Harmony harmony, IPluginContext context, Type targetType, string methodName, string postfixMethodName, bool requireStringReturn = true)
            {
                foreach (var m in targetType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
                {
                    if (m.Name == methodName && (!requireStringReturn || m.ReturnType == typeof(string)))
                    {
                        harmony.Patch(m, postfix: new HarmonyMethod(typeof(HarmonyBridge), postfixMethodName));
                        return;
                    }
                }
                context?.LogWarning($"[L1nkO.PersonaRenamer] 未找到目标方法: {targetType.FullName}.{methodName}");
            }

            public static void Unpatch(object handle)
            {
                if (handle is Harmony harmony)
                {
                    harmony.UnpatchSelf();
                }
            }

            private static void PatchPostfix(Harmony harmony, IPluginContext context, Type targetType, string methodName, Type[] parameterTypes, string postfixMethodName)
            {
                var original = targetType.GetMethod(
                    methodName,
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static,
                    null,
                    parameterTypes,
                    null);

                if (original == null)
                {
                    context?.LogWarning($"[L1nkO.PersonaRenamer] 未找到目标方法: {targetType.FullName}.{methodName}");
                    return;
                }

                harmony.Patch(original, postfix: new HarmonyMethod(typeof(HarmonyBridge), postfixMethodName));
            }

            private static void OnSettingsPanelBindPostfix(GComponent panel)
            {
                SettingsPanelInjector.TryInject(panel, msg => _context?.Log(msg));
            }

            private static void OnMainMenuSetupModButtonsPostfix(FGUIMainMenuController __instance)
            {
                if (__instance == null || MainMenuSettingsPanelField == null) return;
                if (MainMenuSettingsPanelField.GetValue(__instance) is GComponent settingsPanel)
                {
                    SettingsPanelInjector.TryInject(settingsPanel, msg => _context?.Log(msg));
                }
            }

            private static void TryInjectExistingMainMenu(IPluginContext context)
            {
                try
                {
                    if (MainMenuSettingsPanelField == null) return;
                    var existing = UnityEngine.Object.FindObjectOfType<FGUIMainMenuController>();
                    if (existing != null && MainMenuSettingsPanelField.GetValue(existing) is GComponent settingsPanel)
                    {
                        SettingsPanelInjector.TryInject(settingsPanel, msg => context?.Log(msg));
                    }
                }
                catch
                {
                    // Ignore when main menu scene is not loaded yet.
                }
            }

            private static void OnAttrGetLocalizedNamePostfix(Attr __instance, ref string __result)
            {
                if (__instance == null) return;
                if (PersonaNameStore.TryGetByTechName(__instance.TechName, out var custom))
                {
                    __result = custom;
                }
            }

            [ThreadStatic]
            private static bool _inI2FallbackLookup;

            private static void OnI2GetTranslationPostfix(string Term, ref string __result)
            {
                if (_inI2FallbackLookup) return;

                string lang = PersonaNameStore.GetCurrentLanguageCode();
                if (!string.IsNullOrEmpty(__result))
                {
                    __result = LocalizedText.Clean(Term, __result);
                }

                __result = LocalizedText.I2Fallback(lang, Term, __result);

                // Official I2Languages CSV mistakenly pasted Korean Hangul into ~563 French entries.
                // After explicit French overrides above, fall back any remaining Hangul-corrupted French key to English.
                if (lang == "fr" && !string.IsNullOrEmpty(__result) && LocalizedText.ContainsHangul(__result))
                {
                    _inI2FallbackLookup = true;
                    try
                    {
                        string en = LocalizationManager.GetTranslation(Term, overrideLanguage: "English");
                        if (!string.IsNullOrEmpty(en) && !LocalizedText.ContainsHangul(en))
                        {
                            __result = LocalizedText.Clean(Term, en);
                        }
                    }
                    finally
                    {
                        _inI2FallbackLookup = false;
                    }
                }

                if (string.IsNullOrEmpty(__result)) return;

                if (PersonaNameStore.TryTransformI2Translation(Term, __result, out var transformed))
                {
                    __result = transformed;
                }
            }

            private static void OnFilterPlainTextPostfix(ref string __result)
            {
                if (!string.IsNullOrEmpty(__result))
                {
                    __result = LocalizedText.YarnLine(PersonaNameStore.GetCurrentLanguageCode(), __result);
                }
                if (!string.IsNullOrEmpty(__result) && PersonaNameStore.HasAnyCustomName())
                {
                    __result = PersonaNameStore.ReplaceDialoguePlainText(__result);
                }
            }

            private static void OnFilterMarkupTextPostfix(ref string __result)
            {
                if (!string.IsNullOrEmpty(__result))
                {
                    __result = LocalizedText.YarnLine(PersonaNameStore.GetCurrentLanguageCode(), __result);
                }
                if (!string.IsNullOrEmpty(__result) && PersonaNameStore.HasAnyCustomName())
                {
                    __result = PersonaNameStore.ReplaceDialogueMarkupText(__result);
                }
            }

            private static void OnChoosePersonalBindPostfix(object __instance)
            {
                if (__instance == null || ChoosePersonalPanelField == null) return;
                if (ChoosePersonalPanelField.GetValue(__instance) is GComponent panel)
                {
                    StaticUiTextRewriter.TrackAndApply(panel);
                }
            }

            private static void OnMindMapUiPostfix(object __instance)
            {
                if (__instance == null || MindMapWindowField == null) return;
                if (MindMapWindowField.GetValue(__instance) is GComponent win)
                {
                    StaticUiTextRewriter.TrackAndApply(win);
                }
            }

            private static void OnGComponentConstructPostfix(GComponent __instance)
            {
                if (__instance == null) return;
                LocalizationAndLayoutFixer.Construct(__instance);
                if (StaticUiTextRewriter.ShouldTrackPackageItem(__instance.packageItem))
                {
                    StaticUiTextRewriter.TrackAndApply(__instance);
                }
            }

            private static void OnLanguageChangedPostfix(string __0)
            {
                LocalizationAndLayoutFixer.LanguageChanged(__0);
                StaticUiTextRewriter.RefreshAllTracked();
                StartMenuInjector.RefreshLanguage();
                try
                {
                    var mm = UnityEngine.Object.FindObjectOfType<FGUIMainMenuController>();
                    if (mm != null)
                    {
                        var refreshMods = AccessTools.Method(typeof(FGUIMainMenuController), "RefreshModManagerUI");
                        refreshMods?.Invoke(mm, null);
                    }
                }
                catch { }
            }

            private static void OnGetInstalledModsPostfix(ref IReadOnlyList<InfantGod.Core.ModSystem.ModLoader.ModListEntry> __result)
            {
                if (__result == null || __result.Count == 0 || ModListEntryDescField == null) return;
                try
                {
                    string localizedDesc = StoryTreeLocalization.Get("mod_description");
                    if (string.IsNullOrEmpty(localizedDesc)) return;

                    bool modified = false;
                    var updated = new List<InfantGod.Core.ModSystem.ModLoader.ModListEntry>(__result.Count);
                    for (int i = 0; i < __result.Count; i++)
                    {
                        var entry = __result[i];
                        bool isSelf =
                            string.Equals(entry.Name, "AistalT GO", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(entry.FolderName, "L1nkO MoD", StringComparison.OrdinalIgnoreCase) ||
                            (!string.IsNullOrEmpty(entry.Id) &&
                             (entry.Id.IndexOf("L1nkO MoD", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              entry.Id.IndexOf("AistalT", StringComparison.OrdinalIgnoreCase) >= 0));

                        if (isSelf)
                        {
                            object boxed = entry;
                            ModListEntryDescField.SetValue(boxed, localizedDesc);
                            updated.Add((InfantGod.Core.ModSystem.ModLoader.ModListEntry)boxed);
                            modified = true;
                        }
                        else
                        {
                            updated.Add(entry);
                        }
                    }

                    if (modified)
                    {
                        __result = updated;
                    }
                }
                catch { }
            }

            private static void OnDisplayApplySavedSettingsPostfix()
            {
                PrimaryDisplayAligner.EnsurePrimaryDisplay(msg => _context?.Log(msg));
                PrimaryDisplayAligner.EnsureNonMinimizingFullscreen(msg => _context?.Log(msg));
            }

            private static void OnDisplayApplyFullscreenPostfix()
            {
                PrimaryDisplayAligner.EnsureNonMinimizingFullscreen(msg => _context?.Log(msg));
            }
        }
    }
}
