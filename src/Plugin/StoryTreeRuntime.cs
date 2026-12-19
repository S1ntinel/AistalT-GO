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
        public Dictionary<string, string> SnapshotsByNodeId { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);
        public List<string> SnapshotOrder { get; set; } = new List<string>();
        public string LastNodeId { get; set; } = "";
    }

    internal static class StoryTreeRuntime
    {
        private const int MaxSnapshots = 160;
        private static string _dataRoot;
        private static string _visitedPath;
        private static string _snapshotDir;
        private static StoryTreePersistence _state = new StoryTreePersistence();
        private static Action<string> _log;
        private static bool _isJumping;
        private static string _pendingSnapshotNodeId;
        private static readonly HashSet<string> LiveSaveVisitedCache = new HashSet<string>(StringComparer.Ordinal);

        // Reflection cache for YarnSpinner.Unity (avoid hard compile dependency)
        private static FieldInfo _lineProviderField;
        private static MethodInfo _getLocalizedStringMethod;
        private static bool _lineProviderResolved;

        internal static string CurrentNodeId { get; private set; } = "";
        internal static bool IsJumping => _isJumping;
        internal static string SnapshotDirectory => _snapshotDir;

        internal static event Action StateChanged;

        internal static void Initialize(string dataPath, string assemblyLocation, Action<string> log)
        {
            _log = log;
            _dataRoot = string.IsNullOrEmpty(dataPath)
                ? Path.Combine(Application.persistentDataPath, "L1nkO_StoryTree")
                : Path.Combine(dataPath, "StoryTree");
            _visitedPath = Path.Combine(_dataRoot, "visited.json");
            _snapshotDir = Path.Combine(_dataRoot, "Snapshots");

            try
            {
                Directory.CreateDirectory(_dataRoot);
                Directory.CreateDirectory(_snapshotDir);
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

                // Also hook MarkNodeAsVisited as fallback for nodes marked directly
                var fallback = AccessTools.Method(typeof(AistaltVariableStorage), "MarkNodeAsVisited", new[] { typeof(string) });
                if (fallback != null)
                {
                    harmony.Patch(fallback, postfix: new HarmonyMethod(typeof(StoryTreeRuntime), nameof(OnMarkNodeAsVisitedPostfix)));
                }
            }
            catch (Exception ex)
            {
                log?.Invoke("[StoryTree] 安装访问追踪补丁失败: " + ex.Message);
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

        internal static void RecordVisitedYarnNode(string yarnTitle, bool scheduleSnapshot)
        {
            if (string.IsNullOrEmpty(yarnTitle)) return;

            int today = GetCurrentDay();
            string resolvedId = ResolveBestNodeId(yarnTitle, today);
            bool changed = false;

            if (_state.VisitedYarnTitles.Add(yarnTitle)) changed = true;
            if (!string.IsNullOrEmpty(resolvedId))
            {
                if (_state.VisitedNodeIds.Add(resolvedId)) changed = true;
                CurrentNodeId = resolvedId;
                _state.LastNodeId = resolvedId;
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
            // Always capture entry, choice, hub, ending, and day-mainline nodes; skip tiny pure-logic routers
            if (node.Kind == "logic" && node.Choices.Count == 0 && string.IsNullOrEmpty(node.PreviewLineId))
                return false;
            return true;
        }

        private static void ScheduleDelayedSnapshot(string nodeId)
        {
            var os = OSManager.Instance;
            if (os == null) return;
            _pendingSnapshotNodeId = nodeId;
            os.StartCoroutine(CaptureSnapshotNextFrame(nodeId));
        }

        private static IEnumerator CaptureSnapshotNextFrame(string nodeId)
        {
            // Wait 1 frame so DialogueRunner / speaker presentation / options finish settling
            yield return null;
            if (_isJumping || _pendingSnapshotNodeId != nodeId) yield break;

            try
            {
                string snapName = MakeSnapshotKey(nodeId);
                if (RewindService.SaveSnapshot(snapName, _snapshotDir, out _, out _))
                {
                    _state.SnapshotsByNodeId[nodeId] = snapName;
                    _state.SnapshotOrder.Remove(nodeId);
                    _state.SnapshotOrder.Add(nodeId);
                    TrimSnapshotsIfNeeded();
                    SavePersistence();
                }
            }
            catch (Exception ex)
            {
                _log?.Invoke($"[StoryTree] 自动快照失败 ({nodeId}): {ex.Message}");
            }
        }

        private static void TrimSnapshotsIfNeeded()
        {
            while (_state.SnapshotOrder.Count > MaxSnapshots)
            {
                // Prefer evicting oldest non-choice / non-ending node
                int evictIdx = 0;
                for (int i = 0; i < _state.SnapshotOrder.Count - 20; i++)
                {
                    string cand = _state.SnapshotOrder[i];
                    if (StoryGraphStore.ById.TryGetValue(cand, out var n) && n.Kind != "choice" && n.Kind != "ending" && n.Kind != "entry")
                    {
                        evictIdx = i;
                        break;
                    }
                }
                string oldNodeId = _state.SnapshotOrder[evictIdx];
                _state.SnapshotOrder.RemoveAt(evictIdx);
                if (_state.SnapshotsByNodeId.TryGetValue(oldNodeId, out var snapName))
                {
                    _state.SnapshotsByNodeId.Remove(oldNodeId);
                    try { RewindService.DeleteSnapshot(snapName, _snapshotDir); } catch { }
                }
            }
        }

        internal static void SyncFromLiveSave()
        {
            LiveSaveVisitedCache.Clear();
            try
            {
                var vs = RewindService.GetVariableStorage();
                if (vs == null) return;
                var visited = vs.GetVisitedNodes();
                if (visited == null) return;
                int today = GetCurrentDay();
                bool changed = false;
                foreach (var title in visited)
                {
                    if (string.IsNullOrEmpty(title)) continue;
                    LiveSaveVisitedCache.Add(title);
                    if (_state.VisitedYarnTitles.Add(title)) changed = true;
                    string id = ResolveBestNodeId(title, today);
                    if (!string.IsNullOrEmpty(id) && _state.VisitedNodeIds.Add(id)) changed = true;
                }
                if (changed) SavePersistence();
            }
            catch
            {
                // Live variable storage may not be active on main menu
            }
        }

        internal static bool IsNodeVisited(StoryNodeData node)
        {
            if (node == null) return false;
            if (_state.VisitedNodeIds.Contains(node.Id)) return true;
            if (!string.IsNullOrEmpty(node.YarnTitle))
            {
                // For unique titles, matching yarnTitle is exact; for multi-day when: groups, only match if day <= current or exact id
                if (StoryGraphStore.ByYarnTitle.TryGetValue(node.YarnTitle, out var list) && list.Count == 1)
                {
                    if (_state.VisitedYarnTitles.Contains(node.YarnTitle) || LiveSaveVisitedCache.Contains(node.YarnTitle))
                        return true;
                }
            }
            return false;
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
            if (_state.SnapshotsByNodeId.TryGetValue(node.Id, out var snapName))
            {
                try
                {
                    if (RewindService.HasSnapshotGameState(snapName, _snapshotDir))
                        return true;
                }
                catch { }
            }
            // Fallback check by canonical key
            try
            {
                string key = MakeSnapshotKey(node.Id);
                return RewindService.HasSnapshotGameState(key, _snapshotDir);
            }
            catch
            {
                return false;
            }
        }

        internal static int CountVisitedIn(IEnumerable<StoryNodeData> nodes)
        {
            int count = 0;
            if (nodes == null) return 0;
            foreach (var n in nodes)
            {
                if (IsNodeVisited(n)) count++;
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

            var os = OSManager.Instance;
            if (os == null)
            {
                onDone?.Invoke(false, "OSManager unavailable");
                return;
            }

            string snapKey = _state.SnapshotsByNodeId.TryGetValue(node.Id, out var savedKey) ? savedKey : MakeSnapshotKey(node.Id);
            bool hasSnap = false;
            try { hasSnap = RewindService.HasSnapshotGameState(snapKey, _snapshotDir); } catch { }

            if (hasSnap)
            {
                _isJumping = true;
                os.StartCoroutine(RunRewindJump(node, snapKey, onDone));
                return;
            }

            if (allowForceJump)
            {
                _isJumping = true;
                os.StartCoroutine(RunForceJump(node, onDone));
                return;
            }

            onDone?.Invoke(false, StoryTreeLocalization.Get("snap_missing"));
        }

        private static IEnumerator RunRewindJump(StoryNodeData node, string snapKey, Action<bool, string> onDone)
        {
            bool ok = false;
            string msg = "";
            IEnumerator routine = null;
            try
            {
                routine = RewindService.LoadRoutine(
                    snapKey,
                    _snapshotDir,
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
                SavePersistence();
            }
            onDone?.Invoke(ok, msg);
        }

        private static IEnumerator RunForceJump(StoryNodeData node, Action<bool, string> onDone)
        {
            string error = null;
            try
            {
                var os = OSManager.Instance;
                if (os != null && !os.IsWindowOpen("Window_LiveStream"))
                {
                    os.OpenWindowByName("Window_LiveStream");
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }

            yield return null;

            if (error == null)
            {
                try
                {
                    var ctrl = UnityEngine.Object.FindObjectOfType<LiveStreamDialogueController>();
                    var avail = ctrl?.GetAvailableNodes();
                    bool exists = avail != null && avail.Contains(node.YarnTitle);
                    if (ctrl != null && exists)
                    {
                        ctrl.StopDialogue();
                        ctrl.StartDialogue(node.YarnTitle);
                        CurrentNodeId = node.Id;
                        _state.LastNodeId = node.Id;
                        SavePersistence();
                    }
                    else
                    {
                        error = "LiveStreamDialogueController / node not found: " + node.YarnTitle;
                    }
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
                                    // Strip speaker prefix and markup tags for clean preview card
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
            return fallback ?? "";
        }

        internal static string ResolveCharacterDisplayName(string techName)
        {
            if (string.IsNullOrEmpty(techName)) return "";
            // Handle DayN / News / Logic / Function labels nicely
            if (techName.StartsWith("Day", StringComparison.OrdinalIgnoreCase) && int.TryParse(techName.Substring(3), out int d))
            {
                return LocalizedText.Day(PersonaNameStore.GetCurrentLanguageCode(), d);
            }
            try
            {
                if (CharacterDefinitionRegistry.TryGet(techName, out var def) && def != null)
                {
                    if (!string.IsNullOrEmpty(def.DisplayName)) return def.DisplayName;
                    if (!string.IsNullOrEmpty(def.NameKey))
                    {
                        string translated = LocalizationManager.GetTranslation(def.NameKey);
                        if (!string.IsNullOrEmpty(translated)) return translated;
                    }
                }
            }
            catch { }
            return techName;
        }

        internal static Sprite ResolveCharacterPortrait(string techName)
        {
            if (string.IsNullOrEmpty(techName)) return null;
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

        private static string CleanDisplayLine(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string s = raw;
            // Remove leading "Speaker: "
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
                if (asciiPrefix) s = s.Substring(colon + 1).TrimStart();
            }
            // Strip [tag ...]
            var sb = new System.Text.StringBuilder(s.Length);
            bool inBracket = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '[') { inBracket = true; continue; }
                if (c == ']' && inBracket) { inBracket = false; continue; }
                if (!inBracket) sb.Append(c);
            }
            return sb.ToString().Trim();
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

            // Match by current Day when multiple `when:` variants share a title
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
