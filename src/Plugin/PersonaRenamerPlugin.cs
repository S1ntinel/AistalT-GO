using System;
using System.IO;
using System.Reflection;
using Aistalt.Plugins;
using FairyGUI;
using HarmonyLib;
using I2.Loc;
using InfantGod.Core;
using InfantGod.Core.DialogueSystem;
using InfantGod.Core.UI;

namespace L1nkO.PersonaRenamer
{
    [AistaltPlugin(
        Id = "l1nko.infantgod.personarenamer",
        Name = "L1nkO 自定义人格名称",
        Version = "0.1.0",
        Author = "L1nkO",
        ApiVersion = "1.5",
        Description = "在设置界面新增四个人格自定义名称栏，并同步替换 UI 与全部台词文本。"
    )]
    public sealed class PersonaRenamerPlugin : IAistaltPlugin
    {
        private static IPluginContext _context;
        private static bool _resolverInstalled;
        private object _patchHandle;
        private IDisposable _consoleCmd;
        private IDisposable _tickHandle;

        public void OnLoad(IPluginContext context)
        {
            _context = context;
            EnsureHarmonyResolver();

            PersonaNameStore.Initialize(context.DataPath);
            _patchHandle = HarmonyBridge.Apply(context);
            _tickHandle = context.RegisterTick(_ => SettingsPanelInjector.PollRefreshOnMainThread());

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
                _tickHandle?.Dispose();
                _tickHandle = null;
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

            public static object Apply(IPluginContext context)
            {
                var harmony = new Harmony(HarmonyId);

                PatchPostfix(harmony, context,
                    typeof(SettingsPanelRuntimeBinder),
                    "Bind",
                    new[] { typeof(GComponent), typeof(Action) },
                    nameof(OnSettingsPanelBindPostfix));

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

                return harmony;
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

            private static void OnAttrGetLocalizedNamePostfix(Attr __instance, ref string __result)
            {
                if (__instance == null) return;
                if (PersonaNameStore.TryGetByTechName(__instance.TechName, out var custom))
                {
                    __result = custom;
                }
            }

            private static void OnI2GetTranslationPostfix(string Term, ref string __result)
            {
                if (string.IsNullOrEmpty(__result)) return;

                if (PersonaNameStore.TryGetByLocalizationKey(Term, out var exact))
                {
                    __result = exact;
                    return;
                }

                if (PersonaNameStore.HasAnyReplacement())
                {
                    __result = PersonaNameStore.ReplaceMarkupText(__result);
                }
            }

            private static void OnFilterPlainTextPostfix(ref string __result)
            {
                if (!string.IsNullOrEmpty(__result) && PersonaNameStore.HasAnyReplacement())
                {
                    __result = PersonaNameStore.ReplacePlainText(__result);
                }
            }

            private static void OnFilterMarkupTextPostfix(ref string __result)
            {
                if (!string.IsNullOrEmpty(__result) && PersonaNameStore.HasAnyReplacement())
                {
                    __result = PersonaNameStore.ReplaceMarkupText(__result);
                }
            }
        }
    }
}
