using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using I2.Loc;
using InfantGod.Core;
using InfantGod.Core.OSSystem;
using InfantGod.Core.RewindSystem;
using InfantGod.Core.SaveSystem;
using InfantGod.Dialogue;
using InfantGod.UI.WindowSystem.Windows;
using Newtonsoft.Json;
using UnityEngine;

namespace L1nkO.PersonaRenamer
{
    internal sealed class StoryTreePersistence
    {
        public HashSet<string> VisitedNodeIds { get; set; } = new HashSet<string>(StringComparer.Ordinal);
        public HashSet<string> VisitedYarnTitles { get; set; } = new HashSet<string>(StringComparer.Ordinal);
        // Legacy global snapshot map (kept for backward compatibility)
        public Dictionary<string, string> SnapshotsByNodeId { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);
        public List<string> SnapshotOrder { get; set; } = new List<string>();
        // Per-save-slot snapshot maps so different saves never contaminate each other
        public Dictionary<int, Dictionary<string, string>> SnapshotsBySlot { get; set; } = new Dictionary<int, Dictionary<string, string>>();
        public Dictionary<int, List<string>> SnapshotOrderBySlot { get; set; } = new Dictionary<int, List<string>>();
        public string LastNodeId { get; set; } = "";
    }

    internal static class StoryTreeRuntime
    {
        private const int MaxSnapshotsPerSlot = 120;
        private static string _dataRoot;
        private static string _visitedPath;
        private static string _snapshotRootDir;
        private static StoryTreePersistence _state = new StoryTreePersistence();
        private static Action<string> _log;
        private static bool _isJumping;
        private static string _pendingSnapshotNodeId;

        // Strictly tracks the CURRENT loaded save's visited nodes (reset whenever a save is loaded)
        private static bool _hasLiveSaveStorage;
        private static readonly HashSet<string> CurrentSaveVisitedTitles = new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<string> CurrentSaveVisitedNodeIds = new HashSet<string>(StringComparer.Ordinal);

        // Reflection cache
        private static FieldInfo _lineProviderField;
        private static MethodInfo _getLocalizedStringMethod;
        private static bool _lineProviderResolved;
        private static readonly Dictionary<string, Sprite> AistaltSkinPortraits = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> AistaltSkinTried = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<Texture2D> LoadedDiskTextures = new List<Texture2D>();
        private static readonly FieldInfo CurrentActiveSlotField =
            AccessTools.Field(typeof(SaveSystem), "currentActiveSlot");

        internal static string CurrentNodeId { get; private set; } = "";
        internal static bool IsJumping => _isJumping;
        internal static bool HasLiveSaveStorage => _hasLiveSaveStorage;

        internal static event Action StateChanged;

        internal static void Initialize(string dataPath, string assemblyLocation, Action<string> log)
        {
            _log = log;
            _dataRoot = string.IsNullOrEmpty(dataPath)
                ? Path.Combine(Application.persistentDataPath, "L1nkO_StoryTree")
                : Path.Combine(dataPath, "StoryTree");
            _visitedPath = Path.Combine(_dataRoot, "visited.json");
            _snapshotRootDir = Path.Combine(_dataRoot, "Snapshots");

            try
            {
                Directory.CreateDirectory(_dataRoot);
                Directory.CreateDirectory(_snapshotRootDir);
            }
            catch (Exception ex)
            {
                _log?.Invoke("[StoryTree] 创建持久化目录失败: " + ex.Message);
            }

            LoadPersistence();
            StoryGraphStore.Load(assemblyLocation, log);
        }

        internal static void Install(Harmony harmony, Action<string> log)
        {
            _log = log;
            try
            {
                var target = AccessTools.Method(typeof(AistaltVariableStorage), "MarkNodeAsVisitedOnEntry", new[] { typeof(string) });
                if (target != null)
                {
                    harmony.Patch(target, postfix: new HarmonyMethod(typeof(StoryTreeRuntime), nameof(OnMarkNodeAsVisitedPostfix)));
                }
                else
                {
                    log?.Invoke("[StoryTree] 警告: 未找到 AistaltVariableStorage.MarkNodeAsVisitedOnEntry");
                }

                var fallback = AccessTools.Method(typeof(AistaltVariableStorage), "MarkNodeAsVisited", new[] { typeof(string) });
                if (fallback != null)
                {
                    harmony.Patch(fallback, postfix: new HarmonyMethod(typeof(StoryTreeRuntime), nameof(OnMarkNodeAsVisitedPostfix)));
                }

                // Hook SaveSystem load & delete so StoryTree stays strictly synchronized with the active save slot
                var applySave = AccessTools.Method(typeof(SaveSystem), "ApplySaveData", new[] { typeof(SaveData) });
                if (applySave != null)
                {
                    harmony.Patch(applySave, postfix: new HarmonyMethod(typeof(StoryTreeRuntime), nameof(OnSaveLoadedPostfix)));
                }
                var deleteSlot = AccessTools.Method(typeof(SaveSystem), "DeleteSlot", new[] { typeof(int) });
                if (deleteSlot != null)
                {
                    harmony.Patch(deleteSlot, postfix: new HarmonyMethod(typeof(StoryTreeRuntime), nameof(OnSaveSlotDeletedPostfix)));
                }
            }
            catch (Exception ex)
            {
                log?.Invoke("[StoryTree] 安装访问追踪补丁失败: " + ex.Message);
            }
        }

        private static void OnSaveLoadedPostfix()
        {
            try
            {
                CurrentNodeId = "";
                SyncFromLiveSave();
                StoryTreeWindow.RefreshIfOpen();
            }
            catch (Exception ex)
            {
                _log?.Invoke("[StoryTree] OnSaveLoadedPostfix 异常: " + ex.Message);
            }
        }

        private static void OnSaveSlotDeletedPostfix(int slotId)
        {
            try
            {
                if (_state.SnapshotsBySlot != null && _state.SnapshotsBySlot.Remove(slotId))
                {
                    _state.SnapshotOrderBySlot?.Remove(slotId);
                    SavePersistence();
                }
                string slotDir = GetSlotSnapshotDir(slotId);
                if (Directory.Exists(slotDir))
                {
                    Directory.Delete(slotDir, true);
                }
                _log?.Invoke($"[StoryTree] 已清理存档槽 {slotId} 对应的剧情树快照。");
            }
            catch (Exception ex)
            {
                _log?.Invoke($"[StoryTree] 清理存档槽 {slotId} 快照异常: {ex.Message}");
            }
        }

        private static void OnMarkNodeAsVisitedPostfix(string nodeName)
        {
            try
            {
                if (string.IsNullOrEmpty(nodeName)) return;
                RecordVisitedYarnNode(nodeName, scheduleSnapshot: !_isJumping);
            }
            catch (Exception ex)
            {
                _log?.Invoke("[StoryTree] OnMarkNodeAsVisitedPostfix 异常: " + ex.Message);
            }
        }

        internal static int GetActiveSaveSlotId()
        {
            try
            {
                if (SaveSystem.HasInstance && SaveSystem.Instance != null && CurrentActiveSlotField != null)
                {
                    object val = CurrentActiveSlotField.GetValue(SaveSystem.Instance);
                    if (val is int slot && slot >= 0) return slot;
                }
            }
            catch { }
            return 0;
        }

        private static string GetSlotSnapshotDir(int slotId)
        {
            string dir = Path.Combine(_snapshotRootDir ?? "", "Slot_" + slotId);
            try { Directory.CreateDirectory(dir); } catch { }
            return dir;
        }

        private static Dictionary<string, string> GetSlotSnapshots(int slotId)
        {
            if (_state.SnapshotsBySlot == null)
                _state.SnapshotsBySlot = new Dictionary<int, Dictionary<string, string>>();
            if (!_state.SnapshotsBySlot.TryGetValue(slotId, out var dict) || dict == null)
            {
                dict = new Dictionary<string, string>(StringComparer.Ordinal);
                _state.SnapshotsBySlot[slotId] = dict;
            }
            return dict;
        }

        private static List<string> GetSlotSnapshotOrder(int slotId)
        {
            if (_state.SnapshotOrderBySlot == null)
                _state.SnapshotOrderBySlot = new Dictionary<int, List<string>>();
            if (!_state.SnapshotOrderBySlot.TryGetValue(slotId, out var list) || list == null)
            {
                list = new List<string>();
                _state.SnapshotOrderBySlot[slotId] = list;
            }
            return list;
        }

        internal static void RecordVisitedYarnNode(string yarnTitle, bool scheduleSnapshot)
        {
            if (string.IsNullOrEmpty(yarnTitle)) return;

            int today = GetCurrentDay();
            string resolvedId = ResolveBestNodeId(yarnTitle, today);
            bool changed = false;

            CurrentSaveVisitedTitles.Add(yarnTitle);
            if (_state.VisitedYarnTitles.Add(yarnTitle)) changed = true;

            if (!string.IsNullOrEmpty(resolvedId) && StoryGraphStore.ById.ContainsKey(resolvedId))
            {
                CurrentSaveVisitedNodeIds.Add(resolvedId);
                if (_state.VisitedNodeIds.Add(resolvedId)) changed = true;
                CurrentNodeId = resolvedId;
                _state.LastNodeId = resolvedId;
            }
            else
            {
                resolvedId = "";
            }

            if (changed)
            {
                SavePersistence();
            }

            if (scheduleSnapshot && !string.IsNullOrEmpty(resolvedId) && ShouldAutoSnapshot(resolvedId))
            {
                ScheduleDelayedSnapshot(resolvedId);
            }

            StateChanged?.Invoke();
        }

        private static bool ShouldAutoSnapshot(string nodeId)
        {
            if (!StoryGraphStore.ById.TryGetValue(nodeId, out var node)) return false;
            if (node.Kind == "logic" && node.Choices.Count == 0 && string.IsNullOrEmpty(node.PreviewLineId))
                return false;
            return true;
        }

        private static OSManager ResolveOSManager()
        {
            if (OSManager.HasInstance && OSManager.Instance != null) return OSManager.Instance;
            var cached = StartMenuInjector.LastKnownOSManager;
            if (cached != null) return cached;
            try
            {
                return UnityEngine.Object.FindObjectOfType<OSManager>();
            }
            catch
            {
                return null;
            }
        }

        private static void ScheduleDelayedSnapshot(string nodeId)
        {
            var os = ResolveOSManager();
            if (os == null) return;
            _pendingSnapshotNodeId = nodeId;
            os.StartCoroutine(CaptureSnapshotNextFrame(nodeId));
        }

        private static IEnumerator CaptureSnapshotNextFrame(string nodeId)
        {
            yield return null;
            if (_isJumping || _pendingSnapshotNodeId != nodeId) yield break;

            try
            {
                int slotId = GetActiveSaveSlotId();
                string snapDir = GetSlotSnapshotDir(slotId);
                string snapName = MakeSnapshotKey(nodeId);
                if (RewindService.SaveSnapshot(snapName, snapDir, out _, out _))
                {
                    var slotSnaps = GetSlotSnapshots(slotId);
                    var slotOrder = GetSlotSnapshotOrder(slotId);
                    slotSnaps[nodeId] = snapName;
                    slotOrder.Remove(nodeId);
                    slotOrder.Add(nodeId);
                    TrimSnapshotsIfNeeded(slotId, snapDir);
                    SavePersistence();
                }
            }
            catch (Exception ex)
            {
                _log?.Invoke($"[StoryTree] 自动快照失败 ({nodeId}): {ex.Message}");
            }
        }

        private static void TrimSnapshotsIfNeeded(int slotId, string snapDir)
        {
            var slotSnaps = GetSlotSnapshots(slotId);
            var slotOrder = GetSlotSnapshotOrder(slotId);
            while (slotOrder.Count > MaxSnapshotsPerSlot)
            {
                int evictIdx = 0;
                for (int i = 0; i < slotOrder.Count - 20; i++)
                {
                    string cand = slotOrder[i];
                    if (StoryGraphStore.ById.TryGetValue(cand, out var n) && n.Kind != "choice" && n.Kind != "ending" && n.Kind != "entry")
                    {
                        evictIdx = i;
                        break;
                    }
                }
                string oldNodeId = slotOrder[evictIdx];
                slotOrder.RemoveAt(evictIdx);
                if (slotSnaps.TryGetValue(oldNodeId, out var snapName))
                {
                    slotSnaps.Remove(oldNodeId);
                    try { RewindService.DeleteSnapshot(snapName, snapDir); } catch { }
                }
            }
        }

        internal static void SyncFromLiveSave()
        {
            CurrentSaveVisitedTitles.Clear();
            CurrentSaveVisitedNodeIds.Clear();
            _hasLiveSaveStorage = false;
            try
            {
                var vs = RewindService.GetVariableStorage();
                if (vs == null) return;
                var visited = vs.GetVisitedNodes();
                if (visited == null) return;

                _hasLiveSaveStorage = true;
                int today = GetCurrentDay();
                bool changed = false;
                foreach (var title in visited)
                {
                    if (string.IsNullOrEmpty(title)) continue;
                    CurrentSaveVisitedTitles.Add(title);
                    if (_state.VisitedYarnTitles.Add(title)) changed = true;

                    // Map to all matching graph nodes for this yarnTitle (respecting current day for multi-day nodes)
                    if (StoryGraphStore.ByYarnTitle.TryGetValue(title, out var list) && list.Count > 0)
                    {
                        if (list.Count == 1)
                        {
                            CurrentSaveVisitedNodeIds.Add(list[0].Id);
                            if (_state.VisitedNodeIds.Add(list[0].Id)) changed = true;
                        }
                        else
                        {
                            string best = ResolveBestNodeId(title, today);
                            if (!string.IsNullOrEmpty(best) && StoryGraphStore.ById.ContainsKey(best))
                            {
                                CurrentSaveVisitedNodeIds.Add(best);
                                if (_state.VisitedNodeIds.Add(best)) changed = true;
                            }
                            // Also mark earlier day variants if day <= today
                            foreach (var cand in list)
                            {
                                if (cand.Day > 0 && cand.Day <= today)
                                {
                                    CurrentSaveVisitedNodeIds.Add(cand.Id);
                                }
                            }
                        }
                    }
                }
                if (changed) SavePersistence();
            }
            catch
            {
                // Live variable storage may not be active on title screen
            }
        }

        internal static bool IsNodeVisited(StoryNodeData node, bool currentSaveOnly = false)
        {
            if (node == null) return false;

            if (currentSaveOnly && _hasLiveSaveStorage)
            {
                if (CurrentSaveVisitedNodeIds.Contains(node.Id)) return true;
                if (!string.IsNullOrEmpty(node.YarnTitle) &&
                    StoryGraphStore.ByYarnTitle.TryGetValue(node.YarnTitle, out var list) && list.Count == 1 &&
                    CurrentSaveVisitedTitles.Contains(node.YarnTitle))
                    return true;
                return false;
            }

            if (CurrentSaveVisitedNodeIds.Contains(node.Id) || _state.VisitedNodeIds.Contains(node.Id)) return true;
            if (!string.IsNullOrEmpty(node.YarnTitle))
            {
                if (StoryGraphStore.ByYarnTitle.TryGetValue(node.YarnTitle, out var list) && list.Count == 1)
                {
                    if (_state.VisitedYarnTitles.Contains(node.YarnTitle) || CurrentSaveVisitedTitles.Contains(node.YarnTitle))
                        return true;
                }
            }
            return false;
        }

        internal static bool IsSubGroupVisible(string routeId, StorySubGroupInfo sg, bool spoilerMask)
        {
            if (sg == null) return false;
            if (!spoilerMask) return true;

            // Prologue & Aistalt daytime are always visible from Day 1 so the flowchart is never empty
            if (sg.Id == "Main_Day1" || sg.Id == "Aistalt_Day") return true;

            // Check if any playable node in this sub-group has been reached in the current save
            string key = routeId + "|" + sg.Id;
            if (StoryGraphStore.ByRouteSubGroup.TryGetValue(key, out var sgNodes) && sgNodes != null)
            {
                foreach (var n in sgNodes)
                {
                    if (IsNodeVisited(n, currentSaveOnly: true)) return true;
                }
            }

            // Also check raw visited Yarn titles (catches Entry_* / Live_Special_* shells for single-act characters)
            if (_hasLiveSaveStorage && !string.IsNullOrEmpty(sg.Character))
            {
                string c = sg.Character;
                // Only apply broad character-prefix match when this sub-group represents the character's sole or first act
                bool isFirstOrOnlyAct = string.Equals(sg.Id, c, StringComparison.OrdinalIgnoreCase)
                                        || sg.Id.EndsWith("_1", StringComparison.Ordinal)
                                        || sg.Id.EndsWith("_Act1", StringComparison.Ordinal);
                if (isFirstOrOnlyAct)
                {
                    foreach (var t in CurrentSaveVisitedTitles)
                    {
                        if (t.Equals("Entry_" + c, StringComparison.OrdinalIgnoreCase) ||
                            t.Equals("Entry_" + c + "_1", StringComparison.OrdinalIgnoreCase) ||
                            t.Equals("Live_Special_" + c, StringComparison.OrdinalIgnoreCase) ||
                            t.Equals("Live_Special_" + c + "_1", StringComparison.OrdinalIgnoreCase) ||
                            t.Equals("Night_Entry_" + c, StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        internal static List<StorySubGroupInfo> GetVisibleSubGroups(StoryRouteInfo route, bool spoilerMask)
        {
            var result = new List<StorySubGroupInfo>();
            if (route?.SubGroups == null) return result;
            foreach (var sg in route.SubGroups)
            {
                if (IsSubGroupVisible(route.Id, sg, spoilerMask))
                {
                    result.Add(sg);
                }
            }
            return result;
        }

        internal static List<StoryRouteInfo> GetVisibleRoutes(bool spoilerMask)
        {
            var result = new List<StoryRouteInfo>();
            if (StoryGraphStore.Graph?.Routes == null) return result;
            foreach (var r in StoryGraphStore.Graph.Routes)
            {
                if (!spoilerMask || GetVisibleSubGroups(r, true).Count > 0)
                {
                    result.Add(r);
                }
            }
            return result;
        }

        internal static bool IsCurrentNode(StoryNodeData node)
        {
            if (node == null) return false;
            string cur = !string.IsNullOrEmpty(CurrentNodeId) ? CurrentNodeId : _state.LastNodeId;
            return !string.IsNullOrEmpty(cur) && string.Equals(node.Id, cur, StringComparison.Ordinal);
        }

        internal static bool HasSnapshot(StoryNodeData node)
        {
            if (node == null) return false;
            return TryResolveSnapshotLocation(node, out _, out _);
        }

        private static bool TryResolveSnapshotLocation(StoryNodeData node, out string snapDir, out string snapKey)
        {
            int slotId = GetActiveSaveSlotId();
            string slotDir = GetSlotSnapshotDir(slotId);
            var slotSnaps = GetSlotSnapshots(slotId);

            if (slotSnaps.TryGetValue(node.Id, out var savedKey))
            {
                try
                {
                    if (RewindService.HasSnapshotGameState(savedKey, slotDir))
                    {
                        snapDir = slotDir;
                        snapKey = savedKey;
                        return true;
                    }
                }
                catch { }
            }

            string canonical = MakeSnapshotKey(node.Id);
            try
            {
                if (RewindService.HasSnapshotGameState(canonical, slotDir))
                {
                    snapDir = slotDir;
                    snapKey = canonical;
                    return true;
                }
            }
            catch { }

            snapDir = slotDir;
            snapKey = canonical;
            return false;
        }

        internal static int CountVisitedIn(IEnumerable<StoryNodeData> nodes, bool currentSaveOnly = false)
        {
            int count = 0;
            if (nodes == null) return 0;
            foreach (var n in nodes)
            {
                if (IsNodeVisited(n, currentSaveOnly)) count++;
            }
            return count;
        }

        internal static void TryJumpToNode(StoryNodeData node, bool allowForceJump, Action<bool, string> onDone)
        {
            if (node == null)
            {
                onDone?.Invoke(false, "Invalid node");
                return;
            }
            if (_isJumping)
            {
                onDone?.Invoke(false, "Jump already in progress");
                return;
            }

            var os = ResolveOSManager();
            if (os == null)
            {
                onDone?.Invoke(false, "请在进入存档桌面后再执行跳转 (OSManager unavailable)");
                return;
            }

            if (TryResolveSnapshotLocation(node, out var snapDir, out var snapKey))
            {
                _isJumping = true;
                os.StartCoroutine(RunRewindJump(node, snapDir, snapKey, onDone));
                return;
            }

            if (allowForceJump)
            {
                _isJumping = true;
                os.StartCoroutine(RunForceJump(os, node, onDone));
                return;
            }

            onDone?.Invoke(false, StoryTreeLocalization.Get("snap_missing"));
        }

        private static IEnumerator RunRewindJump(StoryNodeData node, string snapDir, string snapKey, Action<bool, string> onDone)
        {
            bool ok = false;
            string msg = "";
            IEnumerator routine = null;
            try
            {
                routine = RewindService.LoadRoutine(
                    snapKey,
                    snapDir,
                    line => _log?.Invoke("[StoryTree.Rewind] " + line),
                    (success, resultMsg) => { ok = success; msg = resultMsg ?? ""; },
                    false);
            }
            catch (Exception ex)
            {
                _isJumping = false;
                onDone?.Invoke(false, ex.Message);
                yield break;
            }

            if (routine != null)
            {
                yield return routine;
            }

            _isJumping = false;
            if (ok)
            {
                CurrentNodeId = node.Id;
                _state.LastNodeId = node.Id;
                SyncFromLiveSave();
                SavePersistence();
            }
            onDone?.Invoke(ok, msg);
        }

        private static IEnumerator RunForceJump(OSManager os, StoryNodeData node, Action<bool, string> onDone)
        {
            string error = null;
            try
            {
                // 1. Ensure LiveStream window is open & focused
                if (os != null)
                {
                    if (!os.IsWindowOpen("Window_LiveStream"))
                    {
                        os.OpenWindowByName("Window_LiveStream");
                    }
                    else if (os.TryGetOpenWindow("Window_LiveStream", out var win) && win != null)
                    {
                        AccessTools.Method(typeof(OSManager), "BringWindowToFront")?.Invoke(os, new object[] { win });
                    }
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }

            // 2. Wait up to 20 frames for LiveStreamDialogueController & Yarn runner to initialize cleanly
            LiveStreamDialogueController ctrl = null;
            Yarn.Unity.DialogueRunner runner = null;
            if (error == null)
            {
                for (int frame = 0; frame < 20; frame++)
                {
                    yield return null;
                    try
                    {
                        if (GameDialogueManager.HasInstance && GameDialogueManager.Instance != null)
                        {
                            GameDialogueManager.Instance.TryEnsureDialogueProjectReady();
                        }
                        ctrl = UnityEngine.Object.FindObjectOfType<LiveStreamDialogueController>(true);
                        runner = RewindService.GetLiveRunner() ?? (GameDialogueManager.HasInstance ? GameDialogueManager.Instance.DialogueRunner : null);
                        if (ctrl != null && runner != null && runner.YarnProject != null)
                        {
                            break;
                        }
                    }
                    catch { }
                }
            }

            // 3. Resolve exact compiled Yarn node name (handles Yarn Spinner 3 node-group titles & variants)
            string targetNode = null;
            if (error == null)
            {
                try
                {
                    if (ctrl == null && runner == null)
                    {
                        error = "直播对话控制器尚未就绪，请先打开直播窗口后重试";
                    }
                    else
                    {
                        string[] avail = ctrl != null ? ctrl.GetAvailableNodes() : null;
                        if (avail != null)
                        {
                            if (avail.Contains(node.YarnTitle))
                            {
                                targetNode = node.YarnTitle;
                            }
                            else
                            {
                                string prefix = node.YarnTitle + ".";
                                targetNode = avail.FirstOrDefault(n => n.StartsWith(prefix, StringComparison.Ordinal));
                            }
                        }

                        if (string.IsNullOrEmpty(targetNode) && ctrl != null)
                        {
                            var isExists = AccessTools.Method(typeof(LiveStreamDialogueController), "IsNodeExists", new[] { typeof(string) });
                            if (isExists != null && isExists.Invoke(ctrl, new object[] { node.YarnTitle }) is bool ok && ok)
                            {
                                targetNode = node.YarnTitle;
                            }
                        }

                        if (string.IsNullOrEmpty(targetNode))
                        {
                            error = "Yarn 工程中未找到节点: " + node.YarnTitle;
                        }
                    }
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
            }

            // 4. Stop active dialogue cleanly, wait 1 frame to settle, then start target node
            if (error == null && !string.IsNullOrEmpty(targetNode))
            {
                try
                {
                    if (ctrl != null) ctrl.StopDialogue();
                    else if (runner != null && runner.IsDialogueRunning) runner.Stop();
                }
                catch { }

                yield return null;

                try
                {
                    if (ctrl != null)
                    {
                        ctrl.StartDialogue(targetNode);
                    }
                    else if (runner != null)
                    {
                        runner.StartDialogue(targetNode);
                    }
                    CurrentNodeId = node.Id;
                    _state.LastNodeId = node.Id;
                    CurrentSaveVisitedNodeIds.Add(node.Id);
                    CurrentSaveVisitedTitles.Add(node.YarnTitle);
                    SavePersistence();
                    _log?.Invoke($"[StoryTree] 调试强跳成功: {node.Id} (yarn={targetNode})");
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
            }

            _isJumping = false;
            onDone?.Invoke(error == null, error ?? "OK");
        }

        internal static string ResolveLocalizedLine(string lineId, string fallback)
        {
            if (!string.IsNullOrEmpty(lineId))
            {
                try
                {
                    var runner = RewindService.GetLiveRunner();
                    if (runner != null)
                    {
                        EnsureLineProviderReflection(runner.GetType());
                        var provider = _lineProviderField?.GetValue(runner);
                        if (provider != null)
                        {
                            if (_getLocalizedStringMethod == null)
                            {
                                _getLocalizedStringMethod = AccessTools.Method(provider.GetType(), "GetLocalizedString", new[] { typeof(string) });
                            }
                            if (_getLocalizedStringMethod != null)
                            {
                                string text = _getLocalizedStringMethod.Invoke(provider, new object[] { lineId }) as string;
                                if (!string.IsNullOrEmpty(text))
                                {
                                    return CleanDisplayLine(text);
                                }
                            }
                        }
                    }
                }
                catch
                {
                    // Fallback gracefully
                }
            }
            return CleanDisplayLine(fallback ?? "");
        }

        internal static string ResolveSubGroupDisplayName(string subGroupId)
        {
            if (string.IsNullOrEmpty(subGroupId)) return "";
            string key = "sub_" + subGroupId;
            if (StoryTreeLocalization.HasKey(key))
            {
                return StoryTreeLocalization.Get(key);
            }
            if (subGroupId.EndsWith("_1", StringComparison.Ordinal))
            {
                string baseName = ResolveCharacterDisplayName(subGroupId.Substring(0, subGroupId.Length - 2));
                return baseName + " · I";
            }
            if (subGroupId.EndsWith("_2", StringComparison.Ordinal))
            {
                string baseName = ResolveCharacterDisplayName(subGroupId.Substring(0, subGroupId.Length - 2));
                return baseName + " · II";
            }
            return ResolveCharacterDisplayName(subGroupId);
        }

        internal static string ResolveNodeDisplayTitle(StoryNodeData node, int maxChars = 18)
        {
            if (node == null) return "";
            string line = ResolveLocalizedLine(node.PreviewLineId, node.PreviewFallback);
            if (!string.IsNullOrEmpty(line))
            {
                line = line.Trim('「', '」', '"', '\'', '“', '”', '…', ' ');
                if (line.Length > 0)
                {
                    if (line.Length > maxChars) return line.Substring(0, maxChars - 1) + "…";
                    return line;
                }
            }
            if (node.Choices != null && node.Choices.Count > 0)
            {
                string firstChoice = ResolveLocalizedLine(node.Choices[0].LineId, node.Choices[0].Fallback);
                if (!string.IsNullOrEmpty(firstChoice))
                {
                    firstChoice = firstChoice.Trim('「', '」', '"', '\'', '“', '”', '…', ' ');
                    if (firstChoice.Length > 0)
                    {
                        string prefix = "⑂ ";
                        int avail = Math.Max(4, maxChars - prefix.Length);
                        if (firstChoice.Length > avail) firstChoice = firstChoice.Substring(0, avail - 1) + "…";
                        return prefix + firstChoice;
                    }
                }
            }
            string fallback = !string.IsNullOrEmpty(node.CleanLabel) ? node.CleanLabel : node.YarnTitle;
            if (fallback.Length > maxChars) return fallback.Substring(0, maxChars - 1) + "…";
            return fallback;
        }

        internal static string ResolveRouteCastSummary(StoryRouteInfo route, bool spoilerMask = false)
        {
            var sgs = GetVisibleSubGroups(route, spoilerMask);
            if (sgs.Count == 0) return "";
            bool multiChar = route.SubGroups.Select(s => s.Character).Distinct(StringComparer.Ordinal).Count() > 1;
            var names = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var sg in sgs)
            {
                string label = multiChar
                    ? ResolveCharacterDisplayName(string.IsNullOrEmpty(sg.Character) ? sg.Id : sg.Character)
                    : ResolveSubGroupDisplayName(sg.Id);
                if (!string.IsNullOrEmpty(label) && seen.Add(label))
                {
                    names.Add(label);
                }
            }
            return string.Join(" · ", names);
        }

        internal static string ResolveCharacterDisplayName(string techName)
        {
            if (string.IsNullOrEmpty(techName)) return "";
            if (IsPersonaTechName(techName))
            {
                if (PersonaNameStore.TryGetByTechName(techName, out var custom) && !string.IsNullOrEmpty(custom))
                {
                    return custom;
                }
                string defPersona = PersonaNameStore.GetDefaultPersonaName(techName);
                if (!string.IsNullOrEmpty(defPersona))
                {
                    return defPersona;
                }
            }
            string overrideKey = "char_" + techName;
            if (StoryTreeLocalization.HasKey(overrideKey))
            {
                return StoryTreeLocalization.Get(overrideKey);
            }
            if (techName.StartsWith("Day", StringComparison.OrdinalIgnoreCase) && int.TryParse(techName.Substring(3), out int d))
            {
                return LocalizedText.Day(PersonaNameStore.GetCurrentLanguageCode(), d);
            }
            try
            {
                if (CharacterDefinitionRegistry.TryGet(techName, out var def) && def != null)
                {
                    if (!string.IsNullOrEmpty(def.DisplayName) && !def.DisplayName.EndsWith("的名字", StringComparison.Ordinal))
                        return def.DisplayName;
                    if (!string.IsNullOrEmpty(def.NameKey))
                    {
                        string translated = LocalizationManager.GetTranslation(def.NameKey);
                        if (!string.IsNullOrEmpty(translated) && !translated.EndsWith("的名字", StringComparison.Ordinal))
                            return translated;
                    }
                }
            }
            catch { }
            return techName;
        }

        internal static bool IsPersonaTechName(string techName)
        {
            return string.Equals(techName, "Empathy", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(techName, "Tech", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(techName, "Troll", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(techName, "Kitsch", StringComparison.OrdinalIgnoreCase);
        }

        internal static Sprite ResolveCharacterPortrait(string techName)
        {
            if (string.IsNullOrEmpty(techName)) return null;
            if (string.Equals(techName, "Aistalt", StringComparison.OrdinalIgnoreCase) || IsPersonaTechName(techName))
            {
                var skinSp = ResolveAistaltSkinPortrait(techName);
                if (skinSp != null) return skinSp;
            }
            try
            {
                if (CharacterDefinitionRegistry.TryGet(techName, out var def) && def != null)
                {
                    return def.Portrait != null ? def.Portrait : def.EmailPortrait;
                }
            }
            catch { }
            return null;
        }

        internal static Sprite ResolveAistaltInitialSkinPortrait() => ResolveAistaltSkinPortrait("Aistalt");

        internal static Sprite ResolveAistaltSkinPortrait(string techName)
        {
            string key = string.IsNullOrEmpty(techName) ? "Aistalt" : techName;
            if (AistaltSkinPortraits.TryGetValue(key, out var cached) && cached != null)
                return cached;
            if (AistaltSkinTried.Contains(key))
                return null;

            string skinTech;
            string pngName;
            bool matchInitial = false;
            if (string.Equals(key, "Empathy", StringComparison.OrdinalIgnoreCase)) { skinTech = "Skin_Empathy"; pngName = "A_Empathy"; }
            else if (string.Equals(key, "Tech", StringComparison.OrdinalIgnoreCase)) { skinTech = "Skin_Tech"; pngName = "A_Tech"; }
            else if (string.Equals(key, "Troll", StringComparison.OrdinalIgnoreCase)) { skinTech = "Skin_Troll"; pngName = "A_Troll"; }
            else if (string.Equals(key, "Kitsch", StringComparison.OrdinalIgnoreCase)) { skinTech = "Skin_Kitsch"; pngName = "A_Kitsch"; }
            else { skinTech = "Skin_Normal"; pngName = "A_Origin"; matchInitial = true; }

            // 1. Resolve from live DecorationManager (Skin_Normal / Skin_Empathy / Skin_Tech / Skin_Troll / Skin_Kitsch)
            try
            {
                var dmType = AccessTools.TypeByName("InfantGod.Animation.DecorationManager");
                if (dmType != null)
                {
                    var instProp = AccessTools.Property(dmType, "Instance");
                    object dm = instProp?.GetValue(null, null);
                    if (dm != null)
                    {
                        var allProp = AccessTools.Property(dmType, "AllDecorations");
                        if (allProp?.GetValue(dm, null) is IEnumerable decs)
                        {
                            Sprite fallbackInitial = null;
                            foreach (var dec in decs)
                            {
                                if (dec == null) continue;
                                var t = dec.GetType();
                                bool isSkin = (AccessTools.Property(t, "IsSkinType")?.GetValue(dec, null) as bool?) == true;
                                if (!isSkin) continue;
                                string tech = AccessTools.Property(t, "TechName")?.GetValue(dec, null) as string;
                                bool isInit = (AccessTools.Property(t, "IsInitial")?.GetValue(dec, null) as bool?) == true;
                                var icon = AccessTools.Property(t, "Icon")?.GetValue(dec, null) as Sprite;
                                if (icon == null) continue;
                                if (string.Equals(tech, skinTech, StringComparison.OrdinalIgnoreCase))
                                {
                                    AistaltSkinPortraits[key] = icon;
                                    return icon;
                                }
                                if (matchInitial && isInit && fallbackInitial == null)
                                {
                                    fallbackInitial = icon;
                                }
                            }
                            if (fallbackInitial != null)
                            {
                                AistaltSkinPortraits[key] = fallbackInitial;
                                return fallbackInitial;
                            }
                        }
                    }
                }
            }
            catch { }

            // 2. Fallback: Unity Resources sprite path ("Art/UI/Icon/Decoration/Skin/A_*")
            try
            {
                var resSprite = Resources.Load<Sprite>("Art/UI/Icon/Decoration/Skin/" + pngName);
                if (resSprite != null)
                {
                    AistaltSkinPortraits[key] = resSprite;
                    return resSprite;
                }
            }
            catch { }

            // 3. Fallback: Load A_*.png directly from StreamingAssets/Mods/SODefines with crisp Point filtering
            AistaltSkinTried.Add(key);
            try
            {
                var candidates = new List<string>();
                try
                {
                    if (!string.IsNullOrEmpty(Application.streamingAssetsPath))
                    {
                        candidates.Add(Path.Combine(Application.streamingAssetsPath,
                            "Mods", "SODefines", "Sprites", "Resources", "Art", "UI", "Icon", "Decoration", "Skin", pngName + ".png"));
                    }
                }
                catch { }
                try
                {
                    string asmLoc = typeof(StoryTreeRuntime).Assembly.Location;
                    var modsDir = !string.IsNullOrEmpty(asmLoc) ? Directory.GetParent(asmLoc)?.Parent?.Parent : null;
                    if (modsDir != null)
                    {
                        candidates.Add(Path.Combine(modsDir.FullName,
                            "SODefines", "Sprites", "Resources", "Art", "UI", "Icon", "Decoration", "Skin", pngName + ".png"));
                    }
                }
                catch { }

                foreach (var path in candidates)
                {
                    if (string.IsNullOrEmpty(path) || !File.Exists(path)) continue;
                    byte[] bytes = File.ReadAllBytes(path);
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                    if (ImageConversion.LoadImage(tex, bytes))
                    {
                        LoadedDiskTextures.Add(tex);
                        var sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                        AistaltSkinPortraits[key] = sp;
                        _log?.Invoke($"[StoryTree] 已从 {pngName}.png 加载立绘 ({key})。");
                        return sp;
                    }
                    UnityEngine.Object.Destroy(tex);
                }
            }
            catch (Exception ex)
            {
                _log?.Invoke($"[StoryTree] 加载立绘 {pngName}.png 失败: {ex.Message}");
            }

            return null;
        }

        internal static void CleanupPortraitCache()
        {
            AistaltSkinPortraits.Clear();
            AistaltSkinTried.Clear();
            for (int i = 0; i < LoadedDiskTextures.Count; i++)
            {
                if (LoadedDiskTextures[i] != null)
                {
                    UnityEngine.Object.Destroy(LoadedDiskTextures[i]);
                }
            }
            LoadedDiskTextures.Clear();
        }

        internal static string CleanDisplayLine(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string s = raw.Trim();

            int commentIdx = s.IndexOf("//", StringComparison.Ordinal);
            if (commentIdx >= 0)
            {
                s = s.Substring(0, commentIdx);
            }

            var sb = new System.Text.StringBuilder(s.Length);
            bool inBracket = false;
            bool inCommand = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!inCommand && c == '<' && i + 1 < s.Length && s[i + 1] == '<')
                {
                    inCommand = true;
                    i++;
                    continue;
                }
                if (inCommand)
                {
                    if (c == '>' && i + 1 < s.Length && s[i + 1] == '>')
                    {
                        inCommand = false;
                        i++;
                    }
                    continue;
                }
                if (c == '[') { inBracket = true; continue; }
                if (c == ']' && inBracket) { inBracket = false; continue; }
                if (inBracket) continue;

                // Strip Yarn metadata hashtags (#line:..., #Check:..., #Empathy, #state:..., etc.) even without preceding space
                if (c == '#' && i + 1 < s.Length && ((s[i + 1] >= 'A' && s[i + 1] <= 'Z') || (s[i + 1] >= 'a' && s[i + 1] <= 'z')))
                {
                    while (i < s.Length && !char.IsWhiteSpace(s[i])) i++;
                    continue;
                }

                sb.Append(c);
            }

            s = sb.ToString().Trim();

            while (s.StartsWith("=>", StringComparison.Ordinal) || s.StartsWith("->", StringComparison.Ordinal))
            {
                s = s.Substring(2).Trim();
            }

            int colon = s.IndexOf(':');
            if (colon > 0 && colon < 28)
            {
                bool asciiPrefix = true;
                for (int i = 0; i < colon; i++)
                {
                    char c = s[i];
                    if (!(char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '.' || c == ' '))
                    {
                        asciiPrefix = false;
                        break;
                    }
                }
                if (asciiPrefix) s = s.Substring(colon + 1).Trim();
            }

            while (s.Contains("  ")) s = s.Replace("  ", " ");
            return s.Trim();
        }

        private static void EnsureLineProviderReflection(Type runnerType)
        {
            if (_lineProviderResolved) return;
            _lineProviderResolved = true;
            _lineProviderField = AccessTools.Field(runnerType, "lineProvider");
        }

        private static int GetCurrentDay()
        {
            try
            {
                var vs = RewindService.GetVariableStorage();
                if (vs != null && vs.TryGetValue<float>("$Today", out float day) && day >= 1f)
                {
                    return Mathf.RoundToInt(day);
                }
            }
            catch { }
            return 1;
        }

        internal static string ResolveBestNodeId(string yarnTitle, int today)
        {
            if (string.IsNullOrEmpty(yarnTitle)) return "";
            if (!StoryGraphStore.ByYarnTitle.TryGetValue(yarnTitle, out var list) || list.Count == 0)
                return yarnTitle;
            if (list.Count == 1) return list[0].Id;

            foreach (var cand in list)
            {
                if (cand.Day == today) return cand.Id;
            }
            return list[0].Id;
        }

        internal static string MakeSnapshotKey(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) return "st_unknown";
            var chars = nodeId.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                char c = chars[i];
                if (!(char.IsLetterOrDigit(c) || c == '_' || c == '-'))
                    chars[i] = '_';
            }
            return "st_" + new string(chars);
        }

        private static void LoadPersistence()
        {
            try
            {
                if (File.Exists(_visitedPath))
                {
                    string json = File.ReadAllText(_visitedPath, System.Text.Encoding.UTF8);
                    var loaded = JsonConvert.DeserializeObject<StoryTreePersistence>(json);
                    if (loaded != null)
                    {
                        _state = loaded;
                        if (_state.VisitedNodeIds == null) _state.VisitedNodeIds = new HashSet<string>(StringComparer.Ordinal);
                        if (_state.VisitedYarnTitles == null) _state.VisitedYarnTitles = new HashSet<string>(StringComparer.Ordinal);
                        if (_state.SnapshotsByNodeId == null) _state.SnapshotsByNodeId = new Dictionary<string, string>(StringComparer.Ordinal);
                        if (_state.SnapshotOrder == null) _state.SnapshotOrder = new List<string>();
                        if (_state.SnapshotsBySlot == null) _state.SnapshotsBySlot = new Dictionary<int, Dictionary<string, string>>();
                        if (_state.SnapshotOrderBySlot == null) _state.SnapshotOrderBySlot = new Dictionary<int, List<string>>();
                        CurrentNodeId = _state.LastNodeId ?? "";
                    }
                }
            }
            catch (Exception ex)
            {
                _log?.Invoke("[StoryTree] 读取 visited.json 失败: " + ex.Message);
                _state = new StoryTreePersistence();
            }
        }

        private static void SavePersistence()
        {
            try
            {
                Directory.CreateDirectory(_dataRoot);
                string json = JsonConvert.SerializeObject(_state, Formatting.None);
                File.WriteAllText(_visitedPath, json, System.Text.Encoding.UTF8);
            }
            catch (Exception ex)
            {
                _log?.Invoke("[StoryTree] 保存 visited.json 失败: " + ex.Message);
            }
        }
    }
}
