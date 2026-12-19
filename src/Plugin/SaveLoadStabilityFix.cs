using System;
using System.Reflection;
using System.Collections.Generic;
using System.Collections;
using FairyGUI;
using HarmonyLib;
using InfantGod.Animation;
using InfantGod.Core;
using InfantGod.Core.AudioSystem;
using InfantGod.Core.CGSystem;
using InfantGod.Core.CutSceneSystem;
using InfantGod.Core.GoodsSystem;
using InfantGod.Core.HardwareSystem;
using InfantGod.Core.Localization;
using InfantGod.Core.OSSystem;
using InfantGod.Core.QuestSystem;
using InfantGod.Core.SaveSystem;
using InfantGod.Core.SpecialEffectSystem;
using InfantGod.Core.UI;
using UnityEngine;

namespace L1nkO.PersonaRenamer
{
    internal static class SaveLoadStabilityFix
    {
        private static readonly Type Menu = typeof(FGUIMainMenuController);
        private static readonly Type[] Settings = { typeof(DisplaySettingsManager), typeof(TextSizeSettingsManager), typeof(AudioBusSettingsManager), typeof(GameplaySettingsManager) };
        internal static void Install(Harmony harmony)
        {
            void Hook(Type type, string method, string prefix = null, string postfix = null, string finalizer = null)
            {
                var target = AccessTools.Method(type, method);
                if (target == null)
                {
                    Debug.LogWarning($"[L1nkO] Target method not found: {type?.FullName}.{method}");
                    return;
                }
                HarmonyMethod Patch(string name) => name == null ? null : new HarmonyMethod(typeof(SaveLoadStabilityFix), name);
                harmony.Patch(target, Patch(prefix), Patch(postfix), finalizer: Patch(finalizer));
            }
            Hook(Menu, "SetupEventListeners", nameof(CleanEvents));
            Hook(Menu, "ReloadUI", nameof(CleanEvents));
            Hook(Menu, "OnSlotsDataUpdated", nameof(MenuAlive));
            Hook(Menu, "ApplyPublishedMainNewsImageToSlot", nameof(ImageAlive), finalizer: nameof(RefreshError));
            Hook(Menu, "LoadSaveData", finalizer: nameof(RefreshError));
            Hook(typeof(LanguageManager), "DestroyAllActiveUI", nameof(BeforeDestroy));
            Hook(typeof(LanguageManager), "RecreateMainMenuUI", postfix: nameof(AfterReload));
            Hook(typeof(OSManager), "UpdateOverlayInitialDayTexts", postfix: nameof(UpdateDay));
            Hook(typeof(ShortCut), "GetLocalizedName", postfix: nameof(ShortcutName));

            // Prevent LiveStream dialogue soft-lock when 0 conditional options are available
            var optMgrType = AccessTools.TypeByName("InfantGod.UI.WindowSystem.Windows.LiveStreamOptionManager");
            var evalType = AccessTools.TypeByName("InfantGod.UI.WindowSystem.Windows.OptionAvailabilityEvaluator");
            if (optMgrType != null && evalType != null)
            {
                Hook(optMgrType, "ShowNativeOptionsAsync", prefix: nameof(EnsureSelectableOptions));
                Hook(optMgrType, "CancelNativeOptionFlow", postfix: nameof(ClearForcedOptions));
                Hook(evalType, "Evaluate", postfix: nameof(OverrideForcedOptionAvailability));
            }

            // Localize untranslated Chinese Yarn lines/options before LinePresenter, DialogueLog, and OptionManager consume them
            var lineProviderType = AccessTools.TypeByName("Yarn.Unity.BuiltinLocalisedLineProvider");
            if (lineProviderType != null)
            {
                Hook(lineProviderType, "GetLocalizedString", postfix: nameof(PatchYarnLocalizedString));
            }

            // Restore vanilla prefab references (backgroundPrefab / targetSpinePrefab) wiped to null by SODefines JSON overrides
            Hook(typeof(DecorationManager), "RebuildCatalog", postfix: nameof(RepairDecorationPrefabs));
            Hook(typeof(CharacterAnimationManager), "InitializeLookups", postfix: nameof(RepairCharacterStatePrefabs));
            Hook(typeof(CharacterDefinitionRegistry), "EnsureLoaded", postfix: nameof(RepairCharacterDefinitionPrefabs));

            // Fix broken/typo/empty Salute CharacterState selectors in Cassidy (Soldier) right-wing gesture scene
            Hook(typeof(CharacterAnimationManager), "TryGetCharacterState", prefix: nameof(ResolveStateAlias));

            // Restore vanilla Song.image & Song.album wiped to null by SODefines / Audio mod Song JSON overrides
            Hook(typeof(SongManager), "LoadAllSongs", postfix: nameof(RepairSongVisuals));
            Hook(typeof(SongManager), "ReloadModSongs", postfix: nameof(RepairSongVisuals));
            Hook(typeof(SongManager), "UnlockAlbum", postfix: nameof(UnlockAlbumByMetadata));
            Hook(typeof(SongManager), "LoadSaveData", postfix: nameof(ReconcilePurchasedAlbums));

            // Restore vanilla CGDefinition / CutSceneDefinition / Hardware / Goods asset references wiped to null by SODefines
            Hook(typeof(CGDefinitionRegistry), "EnsureLoaded", postfix: nameof(RepairCGDefinitions));
            Hook(typeof(CGDefinitionRegistry), "Get", prefix: nameof(ResolveCGAlias));
            Hook(typeof(CGDefinitionRegistry), "TryGet", prefix: nameof(ResolveCGAlias));
            Hook(typeof(CutSceneManager), "LoadDefinitions", postfix: nameof(RepairCutSceneDefinitions));
            Hook(typeof(HardwareManager), "RebuildDefinitionCache", postfix: nameof(RepairHardwareDefinitions));
            Hook(typeof(GoodsManager), "LoadAllGoods", postfix: nameof(RepairGoodsReferences));
            Hook(typeof(GoodsManager), "LoadSaveData", postfix: nameof(ReconcilePurchasedAlbums));

            // Enforce mutually exclusive Decoration special effects (prevents old & new Skin buffs appearing simultaneously)
            Hook(typeof(DecorationManager), "Equip", postfix: nameof(ReconcileExclusiveDecorationEffects));
            Hook(typeof(DecorationManager), "Unequip", postfix: nameof(ReconcileExclusiveDecorationEffects));
            Hook(typeof(DecorationManager), "LoadSaveData", postfix: nameof(ReconcileExclusiveDecorationEffects));
            Hook(typeof(DecorationManager), "SyncActiveDecorationSpecialEffects", postfix: nameof(ReconcileExclusiveDecorationEffects));
            Hook(typeof(SpecialEffectManager), "LoadSaveData", postfix: nameof(ReconcileExclusiveDecorationEffects));
            var managerWinType = AccessTools.TypeByName("InfantGod.UI.WindowSystem.Windows.ManagerWindowController");
            if (managerWinType != null)
            {
                Hook(managerWinType, "HandleDecorationsChanged", postfix: nameof(RefreshManagerBuffList));
                Hook(managerWinType, "RefreshDecorationBuffList", prefix: nameof(ReconcileExclusiveDecorationEffects));
            }

            // Localize raw-Chinese Quest_92 description & objective and clean dirty quote/tag leftovers across all quests
            Hook(typeof(QuestDefinition), "GetLocalizedDesc", postfix: nameof(FixQuestDesc));
            Hook(typeof(QuestStepDefinition), "GetLocalizedDesc", postfix: nameof(FixQuestStepDesc));

            // Also repair immediately if singletons/caches were already initialized (e.g., plugin hot-reload)
            if (DecorationManager.HasInstance) RepairDecorationPrefabs(DecorationManager.Instance);
            if (CharacterAnimationManager.HasInstance) RepairCharacterStatePrefabs(CharacterAnimationManager.Instance);
            RepairCharacterDefinitionPrefabs();
            RepairCGDefinitions();
            if (CutSceneManager.HasInstance) RepairCutSceneDefinitions(CutSceneManager.Instance);
            if (HardwareManager.HasInstance) RepairHardwareDefinitions(HardwareManager.Instance);
            if (SongManager.HasInstance) RepairSongVisuals(SongManager.Instance);
            if (GoodsManager.HasInstance) RepairGoodsReferences(GoodsManager.Instance);
            ReconcilePurchasedAlbums();
            ReconcileExclusiveDecorationEffects();
        }
        private static void Remove(Type owner, object instance, string name, object target, string method)
        {
            var field = AccessTools.Field(owner, name);
            if (!(field?.GetValue(instance) is Delegate source)) return;
            var eventInfo = owner.GetEvent(name);
            foreach (var entry in source.GetInvocationList())
            {
                if (!(entry.Target is UnityEngine.Object obj && obj == null) && !(ReferenceEquals(entry.Target, target) && entry.Method.Name == method)) continue;
                if (eventInfo != null) eventInfo.RemoveEventHandler(instance, entry);
                else field.SetValue(instance, Delegate.Remove((Delegate)field.GetValue(instance), entry));
            }
        }
        private static void CleanEvents(FGUIMainMenuController __instance)
        {
            Remove(typeof(SaveSystemUI), null, "OnSlotsDataUpdated", __instance, "OnSlotsDataUpdated");
            Remove(typeof(SaveSystemUI), null, "OnOperationResult", __instance, "OnSaveOperationResult");
            foreach (var type in Settings) Remove(type, null, "SettingsChanged", null, null);
        }
        private static bool MenuAlive(FGUIMainMenuController __instance, GComponent ___mainMenuUI) => __instance != null && ___mainMenuUI != null && !___mainMenuUI.isDisposed;
        private static bool ImageAlive(GComponent __0) => __0 != null && !__0.isDisposed && __0.GetChild("Img_Loader") is GLoader loader && !loader.isDisposed && loader.displayObject != null;
        private static Exception RefreshError(Exception __exception, MethodBase __originalMethod)
        {
            if (__exception != null) Debug.LogWarning("[L1nkO] " + __originalMethod.Name + ": " + __exception);
            return null;
        }
        private static readonly FieldInfo Workspace = AccessTools.Field(typeof(OSManager), "_workspace");
        private static readonly FieldInfo WorkspaceTyped = AccessTools.Field(typeof(OSManager), "_workspaceTyped");
        private static OSManager pending;
        private static List<ShortCut> shortcuts;
        private static int caseIndex = -1;
        private static void BeforeDestroy()
        {
            var os = UnityEngine.Object.FindObjectOfType<OSManager>();
            if (os == null || !(Workspace.GetValue(os) is GComponent ws) || ws.isDisposed || ws.parent != GRoot.inst) return;
            pending = os;
            caseIndex = ws.GetController("Case")?.selectedIndex ?? -1;
            shortcuts = ShortCutManager.Instance == null ? null : new List<ShortCut>(ShortCutManager.Instance.GetAllShortcuts());
            AccessTools.Method(typeof(OSManager), "DisposeWorkspaceSavePanels")?.Invoke(os, null);
            (AccessTools.Field(typeof(OSManager), "_workspaceSettingsBinder")?.GetValue(os) as SettingsPanelRuntimeBinder)?.Unbind();
            AccessTools.Method(typeof(OSManager), "UnbindInputCaretStyle")?.Invoke(os, null);
            if (ShortCutManager.Instance != null) Remove(typeof(ShortCutManager), ShortCutManager.Instance, "OnShortcutClicked", os, "OnShortcutActivated");
            if (TaskBarManager.Instance != null) Remove(typeof(TaskBarManager), TaskBarManager.Instance, "OnTaskBarItemClicked", os, "OnTaskBarItemClicked");
            if (GameTimeManager.Instance != null) Remove(typeof(GameTimeManager), GameTimeManager.Instance, "OnDayChanged", os, "OnGameDayChanged");
        }
        private static void AfterReload()
        {
            var os = pending;
            pending = null;
            if (os == null || !(Workspace.GetValue(os) is GComponent ws) || !ws.isDisposed) return;
            WorkspaceTyped?.SetValue(os, null);
            AccessTools.Method(typeof(OSManager), "InitializeOS")?.Invoke(os, null);
            if (!(Workspace.GetValue(os) is GComponent rebuilt) || rebuilt.isDisposed) return;
            if (WorkspaceTyped != null && WorkspaceTyped.FieldType.IsInstanceOfType(rebuilt)) WorkspaceTyped.SetValue(os, rebuilt);
            if (shortcuts != null && ShortCutManager.Instance != null)
            {
                AccessTools.Method(typeof(ShortCutManager), "ClearAllShortcuts")?.Invoke(ShortCutManager.Instance, null);
                foreach (var shortcut in shortcuts) if (shortcut != null) ShortCutManager.Instance.AddShortcut(shortcut);
            }
            shortcuts = null;
            var controller = rebuilt.GetController("Case");
            if (controller != null && caseIndex >= 0 && caseIndex < controller.pageCount) controller.selectedIndex = caseIndex;
            caseIndex = -1;
            var rebind = AccessTools.Method(typeof(OSManager), "RebindExistingWindowsCoroutine")?.Invoke(os, null) as IEnumerator;
            if (rebind != null) os.StartCoroutine(rebind);
        }
        private static void ShortcutName(ref string __result)
        {
            if (__result == "资料终端") __result = LocalizedText.Label(PersonaNameStore.GetCurrentLanguageCode(), __result);
        }
        private static void UpdateDay(GComponent __0, int __1) => LocalizationAndLayoutFixer.Day(__0?.GetChild("Overlay_Initial") as GComponent, __1);

        private static readonly HashSet<object> ForcedFallbackOptions = new HashSet<object>();
        private static MethodInfo _hasAnySelectableMethod;
        private static FieldInfo _dialogueOptionIsAvailableField;
        private static FieldInfo _evalResultIsAvailableField;

        private static void ClearForcedOptions()
        {
            ForcedFallbackOptions.Clear();
        }

        private static void EnsureSelectableOptions(object __instance, object __0)
        {
            ForcedFallbackOptions.Clear();
            if (__instance == null || !(__0 is Array options) || options.Length == 0) return;

            try
            {
                if (_hasAnySelectableMethod == null)
                {
                    _hasAnySelectableMethod = AccessTools.Method(__instance.GetType(), "HasAnySelectableOption");
                }
                if (_hasAnySelectableMethod != null &&
                    _hasAnySelectableMethod.Invoke(__instance, new object[] { options }) is bool anySelectable &&
                    anySelectable)
                {
                    return;
                }

                int unlocked = 0;
                foreach (var opt in options)
                {
                    if (opt == null) continue;
                    ForcedFallbackOptions.Add(opt);
                    if (_dialogueOptionIsAvailableField == null)
                    {
                        _dialogueOptionIsAvailableField = AccessTools.Field(opt.GetType(), "IsAvailable");
                    }
                    _dialogueOptionIsAvailableField?.SetValue(opt, true);
                    unlocked++;
                }

                if (unlocked > 0)
                {
                    Debug.LogWarning($"[L1nkO] Prevented 0-selectable-options LiveStream soft-lock: unlocked {unlocked} fallback option(s).");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[L1nkO] EnsureSelectableOptions error: " + ex);
            }
        }

        private static void OverrideForcedOptionAvailability(object __0, object __result)
        {
            if (__0 == null || __result == null || ForcedFallbackOptions.Count == 0) return;
            if (!ForcedFallbackOptions.Contains(__0)) return;

            if (_evalResultIsAvailableField == null)
            {
                _evalResultIsAvailableField = AccessTools.Field(__result.GetType(), "<IsAvailable>k__BackingField");
            }
            _evalResultIsAvailableField?.SetValue(__result, true);
        }

        private static void PatchYarnLocalizedString(string __0, ref string __result)
        {
            if (string.IsNullOrEmpty(__result)) return;
            __result = LocalizedText.YarnLineWithId(PersonaNameStore.GetCurrentLanguageCode(), __0, __result);
            if (PersonaNameStore.HasAnyCustomName())
            {
                __result = PersonaNameStore.ReplaceDialogueMarkupText(__result);
            }
        }

        private static readonly FieldInfo DecorationAllField = AccessTools.Field(typeof(DecorationManager), "allDecorations");
        private static readonly FieldInfo DecorationBgField = AccessTools.Field(typeof(Decoration), "backgroundPrefab");
        private static readonly FieldInfo StateCacheField = AccessTools.Field(typeof(CharacterAnimationManager), "stateCache");
        private static readonly FieldInfo StateBgField = AccessTools.Field(typeof(CharacterState), "backgroundPrefab");
        private static readonly FieldInfo CharDefCacheField = AccessTools.Field(typeof(CharacterDefinitionRegistry), "cache");
        private static readonly FieldInfo CharDefSpineField = AccessTools.Field(typeof(CharacterDefinition), "targetSpinePrefab");
        private static readonly FieldInfo CharDefInitStatesField = AccessTools.Field(typeof(CharacterDefinition), "initialCharacterStates");
        private static readonly Dictionary<string, GameObject> VanillaDecorationBgs = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, GameObject> VanillaStateBgs = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, GameObject> VanillaCharSpines = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<object> RetainedHandles = new List<object>();
        private static bool _loadedVanillaDecorations;
        private static bool _loadedVanillaStates;
        private static bool _loadedVanillaCharDefs;

        private static IList<T> LoadVanillaAddressables<T>(string key) where T : UnityEngine.Object
        {
            try
            {
                var addrType = AccessTools.TypeByName("UnityEngine.AddressableAssets.Addressables");
                if (addrType == null) return null;
                MethodInfo openMethod = null;
                foreach (var m in addrType.GetMethods(BindingFlags.Public | BindingFlags.Static))
                {
                    if (m.Name != "LoadAssetsAsync" || !m.IsGenericMethodDefinition) continue;
                    var ps = m.GetParameters();
                    if (ps.Length == 2 && ps[0].ParameterType == typeof(object))
                    {
                        openMethod = m;
                        break;
                    }
                }
                if (openMethod == null) return null;
                var closed = openMethod.MakeGenericMethod(typeof(T));
                object handle = closed.Invoke(null, new object[] { key, null });
                if (handle == null) return null;
                RetainedHandles.Add(handle);
                var waitMethod = handle.GetType().GetMethod("WaitForCompletion", BindingFlags.Public | BindingFlags.Instance);
                return waitMethod?.Invoke(handle, null) as IList<T>;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[L1nkO] LoadVanillaAddressables<{typeof(T).Name}>('{key}') failed: {ex.Message}");
                return null;
            }
        }

        private static void EnsureVanillaDecorationBgs()
        {
            if (_loadedVanillaDecorations) return;
            var list = LoadVanillaAddressables<Decoration>("Define/Decoration");
            if (list == null || list.Count == 0) return;
            _loadedVanillaDecorations = true;
            foreach (var dec in list)
            {
                if (dec == null || string.IsNullOrWhiteSpace(dec.TechName)) continue;
                var bg = DecorationBgField?.GetValue(dec) as GameObject;
                if (bg != null) VanillaDecorationBgs[dec.TechName.Trim()] = bg;
            }
        }

        private static void EnsureVanillaStateBgs()
        {
            if (_loadedVanillaStates) return;
            var list = LoadVanillaAddressables<CharacterState>("Define/Animation/CharacterState");
            if (list == null || list.Count == 0) return;
            _loadedVanillaStates = true;
            foreach (var st in list)
            {
                if (st == null || string.IsNullOrWhiteSpace(st.TechName)) continue;
                var bg = StateBgField?.GetValue(st) as GameObject;
                if (bg != null) VanillaStateBgs[st.TechName.Trim()] = bg;
            }
        }

        private static void EnsureVanillaCharSpines()
        {
            if (_loadedVanillaCharDefs) return;
            var list = LoadVanillaAddressables<CharacterDefinition>("Define/Character");
            if (list == null || list.Count == 0) return;
            _loadedVanillaCharDefs = true;
            foreach (var def in list)
            {
                if (def == null || string.IsNullOrWhiteSpace(def.TechName)) continue;
                var prefab = CharDefSpineField?.GetValue(def) as GameObject;
                if (prefab != null) VanillaCharSpines[def.TechName.Trim()] = prefab;
            }
        }

        private static void RepairDecorationPrefabs(DecorationManager __instance)
        {
            if (__instance == null || DecorationAllField == null || DecorationBgField == null) return;
            if (!(DecorationAllField.GetValue(__instance) is IEnumerable<Decoration> all)) return;
            EnsureVanillaDecorationBgs();
            if (VanillaDecorationBgs.Count == 0) return;

            int restored = 0;
            foreach (var dec in all)
            {
                if (dec == null || string.IsNullOrWhiteSpace(dec.TechName)) continue;
                if ((DecorationBgField.GetValue(dec) as GameObject) != null) continue;
                if (VanillaDecorationBgs.TryGetValue(dec.TechName.Trim(), out var bg) && bg != null)
                {
                    DecorationBgField.SetValue(dec, bg);
                    restored++;
                }
            }
            if (restored > 0)
            {
                Debug.Log($"[L1nkO] Restored {restored} vanilla backgroundPrefab reference(s) on Decoration definitions.");
            }
        }

        private static void RepairCharacterStatePrefabs(CharacterAnimationManager __instance)
        {
            if (__instance == null || StateCacheField == null || StateBgField == null) return;
            if (!(StateCacheField.GetValue(__instance) is IDictionary<string, CharacterState> cache)) return;
            EnsureVanillaStateBgs();
            if (VanillaStateBgs.Count == 0) return;

            int restored = 0;
            foreach (var kv in cache)
            {
                var st = kv.Value;
                if (st == null || string.IsNullOrWhiteSpace(st.TechName)) continue;
                if ((StateBgField.GetValue(st) as GameObject) != null) continue;
                if (VanillaStateBgs.TryGetValue(st.TechName.Trim(), out var bg) && bg != null)
                {
                    StateBgField.SetValue(st, bg);
                    restored++;
                }
            }
            if (restored > 0)
            {
                Debug.Log($"[L1nkO] Restored {restored} vanilla backgroundPrefab reference(s) on CharacterState definitions.");
            }
        }

        private static void RepairCharacterDefinitionPrefabs()
        {
            if (CharDefCacheField == null || CharDefSpineField == null) return;
            if (!(CharDefCacheField.GetValue(null) is IDictionary<string, CharacterDefinition> cache) || cache.Count == 0) return;
            EnsureVanillaCharSpines();
            EnsureVanillaStateBgs();

            int restoredSpines = 0;
            int restoredInitBgs = 0;
            foreach (var kv in cache)
            {
                var def = kv.Value;
                if (def == null || string.IsNullOrWhiteSpace(def.TechName)) continue;
                if ((CharDefSpineField.GetValue(def) as GameObject) == null &&
                    VanillaCharSpines.TryGetValue(def.TechName.Trim(), out var prefab) &&
                    prefab != null)
                {
                    CharDefSpineField.SetValue(def, prefab);
                    restoredSpines++;
                }

                if (StateBgField != null &&
                    VanillaStateBgs.Count > 0 &&
                    CharDefInitStatesField?.GetValue(def) is IEnumerable<CharacterState> initStates)
                {
                    foreach (var st in initStates)
                    {
                        if (st == null || string.IsNullOrWhiteSpace(st.TechName)) continue;
                        if ((StateBgField.GetValue(st) as GameObject) != null) continue;
                        if (VanillaStateBgs.TryGetValue(st.TechName.Trim(), out var bg) && bg != null)
                        {
                            StateBgField.SetValue(st, bg);
                            restoredInitBgs++;
                        }
                    }
                }
            }
            if (restoredSpines > 0 || restoredInitBgs > 0)
            {
                Debug.Log($"[L1nkO] Restored {restoredSpines} vanilla targetSpinePrefab(s) and {restoredInitBgs} initial-state backgroundPrefab(s).");
            }
        }

        private static void ResolveStateAlias(ref string stateTechName)
        {
            if (string.IsNullOrWhiteSpace(stateTechName)) return;
            string resolved = LocalizedText.ResolveCharacterStateAlias(stateTechName);
            if (!string.Equals(resolved, stateTechName, StringComparison.Ordinal))
            {
                stateTechName = resolved;
            }
        }

        private static void ResolveCGAlias(ref string __0)
        {
            if (string.IsNullOrWhiteSpace(__0)) return;
            string resolved = LocalizedText.ResolveCGTechNameAlias(__0);
            if (!string.Equals(resolved, __0, StringComparison.Ordinal))
            {
                __0 = resolved;
            }
        }

        private static readonly FieldInfo SongAllField = AccessTools.Field(typeof(SongManager), "allSongs");
        private static readonly FieldInfo SongImageField = AccessTools.Field(typeof(Song), "image");
        private static readonly FieldInfo SongAlbumField = AccessTools.Field(typeof(Song), "album");
        private static readonly Dictionary<string, Sprite> VanillaSongImages = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, Album> VanillaSongAlbums = new Dictionary<string, Album>(StringComparer.OrdinalIgnoreCase);
        private static bool _loadedVanillaSongs;

        private static void EnsureVanillaSongVisuals()
        {
            if (_loadedVanillaSongs) return;
            var list = LoadVanillaAddressables<Song>("Define/Song");
            if (list == null || list.Count == 0) return;
            _loadedVanillaSongs = true;
            foreach (var song in list)
            {
                if (song == null || string.IsNullOrWhiteSpace(song.TechName)) continue;
                string key = song.TechName.Trim();
                var img = SongImageField?.GetValue(song) as Sprite;
                var alb = SongAlbumField?.GetValue(song) as Album;
                if (img != null) VanillaSongImages[key] = img;
                if (alb != null) VanillaSongAlbums[key] = alb;
            }
        }

        private static void RepairSongVisuals(SongManager __instance)
        {
            if (__instance == null || SongAllField == null) return;
            if (!(SongAllField.GetValue(__instance) is IDictionary<string, Song> all) || all.Count == 0) return;
            EnsureVanillaSongVisuals();
            if (VanillaSongImages.Count == 0 && VanillaSongAlbums.Count == 0) return;

            int restoredImages = 0;
            int restoredAlbums = 0;
            foreach (var kv in all)
            {
                var song = kv.Value;
                if (song == null || string.IsNullOrWhiteSpace(song.TechName)) continue;
                string key = song.TechName.Trim();
                string lookupKey = VanillaSongImages.ContainsKey(key) || VanillaSongAlbums.ContainsKey(key)
                    ? key
                    : (string.Equals(key, "Tech_Monologue", StringComparison.OrdinalIgnoreCase) ? "Tech_To_Control" : key);

                if (SongImageField != null && (SongImageField.GetValue(song) as Sprite) == null &&
                    VanillaSongImages.TryGetValue(lookupKey, out var img) && img != null)
                {
                    SongImageField.SetValue(song, img);
                    restoredImages++;
                }

                if (SongAlbumField != null && (SongAlbumField.GetValue(song) as Album) == null &&
                    VanillaSongAlbums.TryGetValue(lookupKey, out var alb) && alb != null)
                {
                    SongAlbumField.SetValue(song, alb);
                    restoredAlbums++;
                }
            }

            if (restoredImages > 0 || restoredAlbums > 0)
            {
                Debug.Log($"[L1nkO] Restored {restoredImages} vanilla Song image(s) and {restoredAlbums} Album reference(s).");
            }
        }

        private static readonly FieldInfo ActiveEffectsField = AccessTools.Field(typeof(SpecialEffectManager), "activeEffects");
        private static readonly MethodInfo RemoveEffectAtMethod = AccessTools.Method(typeof(SpecialEffectManager), "RemoveAt");
        private static readonly MethodInfo NotifyEffectsChangedMethod = AccessTools.Method(typeof(SpecialEffectManager), "NotifyEffectsChanged");
        private static readonly MethodInfo RefreshBuffListMethod = AccessTools.Method(
            AccessTools.TypeByName("InfantGod.UI.WindowSystem.Windows.ManagerWindowController"),
            "RefreshDecorationBuffList");
        private static bool _reconcilingDecorations;

        private static void ReconcileExclusiveDecorationEffects()
        {
            if (_reconcilingDecorations) return;
            if (!DecorationManager.HasInstance || !SpecialEffectManager.HasInstance) return;
            if (DecorationAllField == null || ActiveEffectsField == null || RemoveEffectAtMethod == null) return;

            _reconcilingDecorations = true;
            try
            {
                var dm = DecorationManager.Instance;
                var sem = SpecialEffectManager.Instance;
                if (!(DecorationAllField.GetValue(dm) is IEnumerable<Decoration> all)) return;
                if (!(ActiveEffectsField.GetValue(sem) is IList activeList)) return;

                var equippedExclusive = new Dictionary<DecorationType, Decoration>();
                var activeExclusiveEffectNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var slotType in new[] { DecorationType.Skin, DecorationType.Background, DecorationType.Emote })
                {
                    var eq = dm.GetEquipped(slotType);
                    if (eq == null) continue;
                    equippedExclusive[slotType] = eq;
                    if (eq.SpecialEffects != null)
                    {
                        foreach (var se in eq.SpecialEffects)
                        {
                            string tn = GetSpecialEffectKey(se);
                            if (!string.IsNullOrEmpty(tn)) activeExclusiveEffectNames.Add(tn);
                        }
                    }
                }

                var inactiveSourceIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var inactiveEffectNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var dec in all)
                {
                    if (dec == null) continue;
                    bool isExclusive = dec.Type == DecorationType.Skin || dec.Type == DecorationType.Background || dec.Type == DecorationType.Emote;
                    if (isExclusive)
                    {
                        equippedExclusive.TryGetValue(dec.Type, out var eq);
                        if (eq != null && string.Equals(eq.TechName, dec.TechName, StringComparison.OrdinalIgnoreCase)) continue;
                    }
                    else if (dec.Type == DecorationType.InteractItem)
                    {
                        // Keep active interactable decorations (e.g. Int_Speaker -> Deco_Speaker_SE), purge inactive stale ones
                        if (dec.InteractItem != null &&
                            IsInteractItemDecorationActive(dm, dec))
                        {
                            continue;
                        }
                    }
                    else
                    {
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(dec.TechName)) inactiveSourceIds.Add(dec.TechName.Trim());
                    if (dec.SpecialEffects != null)
                    {
                        foreach (var se in dec.SpecialEffects)
                        {
                            string tn = GetSpecialEffectKey(se);
                            if (!string.IsNullOrEmpty(tn) && !activeExclusiveEffectNames.Contains(tn))
                            {
                                inactiveEffectNames.Add(tn);
                            }
                        }
                    }
                }

                int removedCount = 0;
                bool changed = false;
                var seenDecorationEffects = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = activeList.Count - 1; i >= 0; i--)
                {
                    if (!(activeList[i] is SpecialEffectManager.ActiveSpecialEffect entry)) continue;
                    if (entry.SourceKind != SpecialEffectSourceKind.Decoration) continue;

                    string effKey = GetSpecialEffectKey(entry.Effect);
                    string srcId = (entry.SourceId ?? string.Empty).Trim();
                    bool staleSource = !string.IsNullOrEmpty(srcId) && inactiveSourceIds.Contains(srcId);
                    bool staleEffect = !string.IsNullOrEmpty(effKey) && inactiveEffectNames.Contains(effKey);
                    bool duplicateEffect = !string.IsNullOrEmpty(effKey) && !seenDecorationEffects.Add(effKey);

                    if (staleSource || staleEffect || duplicateEffect)
                    {
                        RemoveEffectAtMethod.Invoke(sem, new object[] { i, SpecialEffectRemovalReason.Manual });
                        removedCount++;
                        changed = true;
                    }
                }

                // Ensure currently equipped exclusive decorations' own effects are present
                foreach (var kv in equippedExclusive)
                {
                    var eq = kv.Value;
                    if (eq?.SpecialEffects == null || string.IsNullOrWhiteSpace(eq.TechName)) continue;
                    foreach (var se in eq.SpecialEffects)
                    {
                        string effKey = GetSpecialEffectKey(se);
                        if (string.IsNullOrEmpty(effKey) || seenDecorationEffects.Contains(effKey)) continue;
                        sem.AddEffect(se, SpecialEffectSourceKind.Decoration, eq.TechName, false);
                        seenDecorationEffects.Add(effKey);
                        changed = true;
                    }
                }

                if (changed)
                {
                    if (removedCount > 0)
                    {
                        Debug.Log($"[L1nkO] ReconcileExclusiveDecorationEffects: removed {removedCount} stale/duplicate decoration effect(s).");
                    }
                    NotifyEffectsChangedMethod?.Invoke(sem, null);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[L1nkO] ReconcileExclusiveDecorationEffects error: " + ex.Message);
            }
            finally
            {
                _reconcilingDecorations = false;
            }
        }

        private static string GetSpecialEffectKey(SpecialEffect se)
        {
            if (se == null) return string.Empty;
            if (!string.IsNullOrWhiteSpace(se.TechName)) return se.TechName.Trim();
            return string.IsNullOrWhiteSpace(se.name) ? string.Empty : se.name.Trim();
        }

        private static void RefreshManagerBuffList(object __instance)
        {
            if (__instance == null || RefreshBuffListMethod == null) return;
            try
            {
                RefreshBuffListMethod.Invoke(__instance, null);
            }
            catch
            {
                // Ignore if window view is not attached yet.
            }
        }

        private static readonly MethodInfo IsDecorationActiveMethod = AccessTools.Method(typeof(DecorationManager), "IsDecorationActive");

        private static bool IsInteractItemDecorationActive(DecorationManager dm, Decoration dec)
        {
            if (dm == null || dec == null || IsDecorationActiveMethod == null) return true;
            try
            {
                return IsDecorationActiveMethod.Invoke(dm, new object[] { dec }) is bool active && active;
            }
            catch
            {
                return true;
            }
        }

        private static readonly FieldInfo CGCacheField = AccessTools.Field(typeof(CGDefinitionRegistry), "cache");
        private static readonly FieldInfo CGSpineField = AccessTools.Field(typeof(CGDefinition), "targetSpinePrefab");
        private static readonly Dictionary<string, GameObject> VanillaCGPrefabs = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        private static bool _loadedVanillaCGs;

        private static void EnsureVanillaCGPrefabs()
        {
            if (_loadedVanillaCGs) return;
            var list = LoadVanillaAddressables<CGDefinition>("Define/CG");
            if (list == null || list.Count == 0) return;
            _loadedVanillaCGs = true;
            foreach (var cg in list)
            {
                if (cg == null || string.IsNullOrWhiteSpace(cg.TechName)) continue;
                var prefab = CGSpineField?.GetValue(cg) as GameObject;
                if (prefab != null) VanillaCGPrefabs[cg.TechName.Trim()] = prefab;
            }
        }

        private static void RepairCGDefinitions()
        {
            if (CGCacheField == null || CGSpineField == null) return;
            if (!(CGCacheField.GetValue(null) is IDictionary<string, CGDefinition> cache) || cache.Count == 0) return;
            EnsureVanillaCGPrefabs();
            if (VanillaCGPrefabs.Count == 0) return;

            int restored = 0;
            foreach (var kv in cache)
            {
                var cg = kv.Value;
                if (cg == null || string.IsNullOrWhiteSpace(cg.TechName)) continue;
                if ((CGSpineField.GetValue(cg) as GameObject) != null) continue;
                if (VanillaCGPrefabs.TryGetValue(cg.TechName.Trim(), out var prefab) && prefab != null)
                {
                    CGSpineField.SetValue(cg, prefab);
                    restored++;
                }
            }
            if (restored > 0)
            {
                Debug.Log($"[L1nkO] Restored {restored} vanilla targetSpinePrefab reference(s) on CGDefinition definitions.");
            }
        }

        private static readonly FieldInfo CutSceneLookupField = AccessTools.Field(typeof(CutSceneManager), "cutSceneLookup");
        private static readonly FieldInfo CutScenePrefabField = AccessTools.Field(typeof(CutSceneDefinition), "Prefab");
        private static readonly Dictionary<string, GameObject> VanillaCutScenePrefabs = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        private static bool _loadedVanillaCutScenes;

        private static void RepairCutSceneDefinitions(CutSceneManager __instance)
        {
            if (__instance == null || CutSceneLookupField == null || CutScenePrefabField == null) return;
            if (!(CutSceneLookupField.GetValue(__instance) is IDictionary<string, CutSceneDefinition> lookup) || lookup.Count == 0) return;
            if (!_loadedVanillaCutScenes)
            {
                var list = LoadVanillaAddressables<CutSceneDefinition>("Define/CutScene");
                if (list != null && list.Count > 0)
                {
                    _loadedVanillaCutScenes = true;
                    foreach (var cs in list)
                    {
                        if (cs == null || string.IsNullOrWhiteSpace(cs.TechName)) continue;
                        if (CutScenePrefabField.GetValue(cs) is GameObject p && p != null) VanillaCutScenePrefabs[cs.TechName.Trim()] = p;
                    }
                }
            }
            if (VanillaCutScenePrefabs.Count == 0) return;

            int restored = 0;
            foreach (var kv in lookup)
            {
                var cs = kv.Value;
                if (cs == null || string.IsNullOrWhiteSpace(cs.TechName)) continue;
                if ((CutScenePrefabField.GetValue(cs) as GameObject) != null) continue;
                if (VanillaCutScenePrefabs.TryGetValue(cs.TechName.Trim(), out var p) && p != null)
                {
                    CutScenePrefabField.SetValue(cs, p);
                    restored++;
                }
            }
            if (restored > 0)
            {
                Debug.Log($"[L1nkO] Restored {restored} vanilla Prefab reference(s) on CutSceneDefinition definitions.");
            }
        }

        private static readonly FieldInfo HardwareByTechField = AccessTools.Field(typeof(HardwareManager), "hardwareByTechName");
        private static readonly FieldInfo HardwarePartByTechField = AccessTools.Field(typeof(HardwareManager), "partByTechName");
        private static readonly FieldInfo HardwareModelPrefabField = AccessTools.Field(typeof(HardwareDefinition), "modelPrefab");
        private static readonly FieldInfo HardwareCameraPrefabField = AccessTools.Field(typeof(HardwareDefinition), "cameraPrefab");
        private static readonly FieldInfo HardwarePartPrefabField = AccessTools.Field(typeof(HardwarePartDefinition), "prefab");
        private static readonly Dictionary<string, GameObject> VanillaHwModels = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, GameObject> VanillaHwCameras = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, GameObject> VanillaHwPartPrefabs = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        private static bool _loadedVanillaHardware;

        private static void RepairHardwareDefinitions(HardwareManager __instance)
        {
            if (__instance == null) return;
            if (!_loadedVanillaHardware)
            {
                var hwList = LoadVanillaAddressables<HardwareDefinition>("Define/Hardware");
                var partList = LoadVanillaAddressables<HardwarePartDefinition>("Define/Hardware");
                if ((hwList != null && hwList.Count > 0) || (partList != null && partList.Count > 0))
                {
                    _loadedVanillaHardware = true;
                    if (hwList != null)
                    {
                        foreach (var hw in hwList)
                        {
                            if (hw == null || string.IsNullOrWhiteSpace(hw.TechName)) continue;
                            string k = hw.TechName.Trim();
                            if (HardwareModelPrefabField?.GetValue(hw) is GameObject mp && mp != null) VanillaHwModels[k] = mp;
                            if (HardwareCameraPrefabField?.GetValue(hw) is GameObject cp && cp != null) VanillaHwCameras[k] = cp;
                        }
                    }
                    if (partList != null)
                    {
                        foreach (var pt in partList)
                        {
                            if (pt == null || string.IsNullOrWhiteSpace(pt.TechName)) continue;
                            if (HardwarePartPrefabField?.GetValue(pt) is GameObject pp && pp != null) VanillaHwPartPrefabs[pt.TechName.Trim()] = pp;
                        }
                    }
                }
            }

            int restored = 0;
            if (HardwareByTechField?.GetValue(__instance) is IDictionary<string, HardwareDefinition> hwMap)
            {
                foreach (var kv in hwMap)
                {
                    var hw = kv.Value;
                    if (hw == null || string.IsNullOrWhiteSpace(hw.TechName)) continue;
                    string k = hw.TechName.Trim();
                    if (HardwareModelPrefabField != null && (HardwareModelPrefabField.GetValue(hw) as GameObject) == null && VanillaHwModels.TryGetValue(k, out var mp) && mp != null)
                    {
                        HardwareModelPrefabField.SetValue(hw, mp);
                        restored++;
                    }
                    if (HardwareCameraPrefabField != null && (HardwareCameraPrefabField.GetValue(hw) as GameObject) == null && VanillaHwCameras.TryGetValue(k, out var cp) && cp != null)
                    {
                        HardwareCameraPrefabField.SetValue(hw, cp);
                        restored++;
                    }
                }
            }
            if (HardwarePartByTechField?.GetValue(__instance) is IDictionary<string, HardwarePartDefinition> partMap)
            {
                foreach (var kv in partMap)
                {
                    var pt = kv.Value;
                    if (pt == null || string.IsNullOrWhiteSpace(pt.TechName)) continue;
                    if (HardwarePartPrefabField != null && (HardwarePartPrefabField.GetValue(pt) as GameObject) == null && VanillaHwPartPrefabs.TryGetValue(pt.TechName.Trim(), out var pp) && pp != null)
                    {
                        HardwarePartPrefabField.SetValue(pt, pp);
                        restored++;
                    }
                }
            }
            if (restored > 0)
            {
                Debug.Log($"[L1nkO] Restored {restored} vanilla Hardware prefab reference(s).");
            }
        }

        private static readonly FieldInfo GoodsCacheField = AccessTools.Field(typeof(GoodsManager), "goodsCache");
        private static readonly FieldInfo GoodsTargetField = AccessTools.Field(typeof(Goods), "targetObject");
        private static readonly FieldInfo GoodsIconField = AccessTools.Field(typeof(Goods), "icon");
        private static readonly FieldInfo AlbumIdField = AccessTools.Field(typeof(Album), "id");
        private static readonly FieldInfo AlbumNameKeyField = AccessTools.Field(typeof(Album), "nameKey");
        private static readonly Dictionary<string, ScriptableObject> VanillaGoodsTargets = new Dictionary<string, ScriptableObject>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, Sprite> VanillaGoodsIcons = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        private static bool _loadedVanillaGoods;

        private static void EnsureVanillaGoods()
        {
            if (_loadedVanillaGoods) return;
            var list = LoadVanillaAddressables<Goods>("Define/Goods");
            if (list == null || list.Count == 0) return;
            _loadedVanillaGoods = true;
            foreach (var g in list)
            {
                if (g == null || string.IsNullOrWhiteSpace(g.TechName)) continue;
                string k = g.TechName.Trim();
                if (GoodsTargetField?.GetValue(g) is ScriptableObject t && t != null) VanillaGoodsTargets[k] = t;
                if (GoodsIconField?.GetValue(g) is Sprite s && s != null) VanillaGoodsIcons[k] = s;
            }
        }

        private static void RepairGoodsReferences(GoodsManager __instance)
        {
            if (__instance == null || GoodsCacheField == null) return;
            if (!(GoodsCacheField.GetValue(__instance) is IDictionary<string, Goods> cache) || cache.Count == 0) return;
            EnsureVanillaGoods();
            EnsureVanillaSongVisuals();

            int restoredTargets = 0;
            int restoredIcons = 0;
            foreach (var kv in cache)
            {
                var g = kv.Value;
                if (g == null || string.IsNullOrWhiteSpace(g.TechName)) continue;
                string k = g.TechName.Trim();
                if (GoodsTargetField != null && (GoodsTargetField.GetValue(g) as ScriptableObject) == null)
                {
                    if (VanillaGoodsTargets.TryGetValue(k, out var target) && target != null)
                    {
                        GoodsTargetField.SetValue(g, target);
                        restoredTargets++;
                    }
                }
                if (GoodsIconField != null && (GoodsIconField.GetValue(g) as Sprite) == null)
                {
                    if (VanillaGoodsIcons.TryGetValue(k, out var icon) && icon != null)
                    {
                        GoodsIconField.SetValue(g, icon);
                        restoredIcons++;
                    }
                }
            }
            if (restoredTargets > 0 || restoredIcons > 0)
            {
                Debug.Log($"[L1nkO] Restored {restoredTargets} vanilla Goods targetObject(s) and {restoredIcons} icon(s).");
            }
        }

        private static bool AlbumsMatch(Album a, Album b)
        {
            if (a == null || b == null) return false;
            if (a == b) return true;
            string nkA = (AlbumNameKeyField?.GetValue(a) as string ?? string.Empty).Trim();
            string nkB = (AlbumNameKeyField?.GetValue(b) as string ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(nkA) && string.Equals(nkA, nkB, StringComparison.OrdinalIgnoreCase)) return true;
            string idA = (AlbumIdField?.GetValue(a) as string ?? string.Empty).Trim();
            string idB = (AlbumIdField?.GetValue(b) as string ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(idA) && string.Equals(idA, idB, StringComparison.OrdinalIgnoreCase)) return true;
            return !string.IsNullOrEmpty(a.name) && string.Equals(a.name, b.name, StringComparison.OrdinalIgnoreCase);
        }

        private static void UnlockAlbumByMetadata(SongManager __instance, Album album)
        {
            if (__instance == null || album == null || SongAllField == null) return;
            if (!(SongAllField.GetValue(__instance) is IDictionary<string, Song> all) || all.Count == 0) return;

            int unlockedExtra = 0;
            foreach (var kv in all)
            {
                var song = kv.Value;
                if (song == null || string.IsNullOrWhiteSpace(song.TechName)) continue;
                if (!AlbumsMatch(song.Album, album)) continue;
                if (!__instance.IsSongUnlocked(song.TechName) && __instance.UnlockSong(song.TechName))
                {
                    unlockedExtra++;
                }
            }
            if (unlockedExtra > 0)
            {
                Debug.Log($"[L1nkO] Unlocked {unlockedExtra} additional song(s) matching album '{album.name}'.");
            }
        }

        private static void ReconcilePurchasedAlbums()
        {
            if (!GoodsManager.HasInstance || !SongManager.HasInstance || GoodsCacheField == null) return;
            var gm = GoodsManager.Instance;
            var sm = SongManager.Instance;
            RepairGoodsReferences(gm);
            RepairSongVisuals(sm);
            if (!(GoodsCacheField.GetValue(gm) is IDictionary<string, Goods> cache)) return;

            foreach (var kv in cache)
            {
                var g = kv.Value;
                if (g == null || !g.IsAlbum() || string.IsNullOrEmpty(g.ID)) continue;
                if (!gm.IsGoodsPurchased(g.ID)) continue;
                if (GoodsTargetField?.GetValue(g) is Album album && album != null)
                {
                    sm.UnlockAlbum(album);
                }
            }
        }

        private static void FixQuestDesc(QuestDefinition __instance, ref string __result)
        {
            if (__instance == null) return;
            __result = LocalizedText.FixQuestText(PersonaNameStore.GetCurrentLanguageCode(), __instance.TechName, __result);
        }

        private static void FixQuestStepDesc(QuestStepDefinition __instance, ref string __result)
        {
            if (__instance == null) return;
            __result = LocalizedText.FixQuestText(PersonaNameStore.GetCurrentLanguageCode(), __instance.TechName, __result);
        }
    }
}
