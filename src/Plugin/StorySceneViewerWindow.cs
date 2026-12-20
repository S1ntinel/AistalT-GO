using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using FairyGUI;
using UnityEngine;

namespace L1nkO.PersonaRenamer
{
    internal sealed class StoryScriptLine
    {
        public string Speaker;
        public string PersonaTag;
        public string LineId;
        public string Fallback;
        public bool IsVariantDivider;
    }

    internal sealed class StoryScriptChoice
    {
        public string LineId;
        public string Fallback;
        public string Check;
        public string TargetNodeId;
        public List<StoryScriptLine> ReplyLines = new List<StoryScriptLine>();
    }

    internal sealed class StoryScriptScene
    {
        public StoryNodeData Node;
        public List<StoryScriptLine> Lines = new List<StoryScriptLine>();
        public List<StoryScriptChoice> Choices = new List<StoryScriptChoice>();
        public List<string> NextNodeIds = new List<string>();
    }

    /// <summary>
    /// On-demand Yarn script reader that extracts real dialogue lines, inline choice replies,
    /// and branch targets directly from Mods/MyMod/Yarn without touching game save state.
    /// </summary>
    internal static class StoryScriptLoader
    {
        private static readonly Regex TitleRe = new Regex(@"^title:\s*(\S+)", RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex LineIdRe = new Regex(@"#(line:[0-9a-fA-F]+)", RegexOptions.Compiled);
        private static readonly Regex CheckRe = new Regex(@"#Check:([A-Za-z0-9_]+):(\d+)", RegexOptions.Compiled);
        private static readonly Regex PersonaTagRe = new Regex(@"#(?:W_)?(Empathy|Tech|Troll|Kitsch)(?![A-Za-z0-9_])", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex JumpRe = new Regex(@"<<\s*(?:jump|detour)\s+([^\s>]+)\s*>>", RegexOptions.Compiled);
        private static readonly Regex ChoiceRe = new Regex(@"^(\s*)->\s*(.+)$", RegexOptions.Compiled);
        private static readonly Regex SpeakerRe = new Regex(@"^(?:=>\s*)?([A-Za-z0-9_.-]+)\s*:\s*(.*)$", RegexOptions.Compiled);

        private static string _yarnRootDir;

        internal static string ResolveYarnRootDir()
        {
            if (!string.IsNullOrEmpty(_yarnRootDir) && Directory.Exists(_yarnRootDir))
                return _yarnRootDir;

            try
            {
                string sa = Application.streamingAssetsPath;
                if (!string.IsNullOrEmpty(sa))
                {
                    string candidate = Path.Combine(sa, "Mods", "MyMod", "Yarn");
                    if (Directory.Exists(candidate))
                    {
                        _yarnRootDir = candidate;
                        return _yarnRootDir;
                    }
                }
            }
            catch { }

            try
            {
                string asmLoc = typeof(StoryScriptLoader).Assembly.Location;
                if (!string.IsNullOrEmpty(asmLoc))
                {
                    // .../Mods/L1nkO MoD/Plugins/L1nkO.PersonaRenamer.dll -> .../Mods/MyMod/Yarn
                    var pluginDir = Directory.GetParent(asmLoc);
                    var modDir = pluginDir?.Parent;
                    var modsDir = modDir?.Parent;
                    if (modsDir != null)
                    {
                        string candidate = Path.Combine(modsDir.FullName, "MyMod", "Yarn");
                        if (Directory.Exists(candidate))
                        {
                            _yarnRootDir = candidate;
                            return _yarnRootDir;
                        }
                    }
                }
            }
            catch { }

            return null;
        }

        internal static StoryScriptScene LoadScene(StoryNodeData node, string explicitYarnRoot = null)
        {
            var scene = new StoryScriptScene { Node = node };
            if (node == null) return scene;

            string root = !string.IsNullOrEmpty(explicitYarnRoot) ? explicitYarnRoot : ResolveYarnRootDir();
            string fullPath = (!string.IsNullOrEmpty(root) && !string.IsNullOrEmpty(node.File))
                ? Path.Combine(root, node.File.Replace('/', Path.DirectorySeparatorChar))
                : null;

            if (!string.IsNullOrEmpty(fullPath) && File.Exists(fullPath))
            {
                try
                {
                    string content = File.ReadAllText(fullPath, Encoding.UTF8);
                    ParseBlocksForTitle(content, node, scene);
                }
                catch { }
            }

            // Ensure fallback preview line if file could not be read
            if (scene.Lines.Count == 0 && (!string.IsNullOrEmpty(node.PreviewLineId) || !string.IsNullOrEmpty(node.PreviewFallback)))
            {
                scene.Lines.Add(new StoryScriptLine
                {
                    Speaker = !string.IsNullOrEmpty(node.PreviewSpeaker) ? node.PreviewSpeaker : node.Character,
                    LineId = node.PreviewLineId,
                    Fallback = node.PreviewFallback,
                });
            }

            // Ensure choices from graph metadata if parser found none
            if (scene.Choices.Count == 0 && node.Choices != null && node.Choices.Count > 0)
            {
                foreach (var ch in node.Choices)
                {
                    scene.Choices.Add(new StoryScriptChoice
                    {
                        LineId = ch.LineId,
                        Fallback = ch.Fallback,
                        Check = ch.Check,
                        TargetNodeId = ch.Target,
                    });
                }
            }

            // Collect unique outgoing continuation targets from graph edges (excluding choice targets already listed)
            var choiceTargets = new HashSet<string>(scene.Choices.Where(c => !string.IsNullOrEmpty(c.TargetNodeId)).Select(c => c.TargetNodeId), StringComparer.Ordinal);
            if (node.Edges != null)
            {
                foreach (var e in node.Edges)
                {
                    if (!string.IsNullOrEmpty(e.To) && e.To != node.Id &&
                        StoryGraphStore.ById.ContainsKey(e.To) &&
                        !choiceTargets.Contains(e.To) &&
                        !scene.NextNodeIds.Contains(e.To))
                    {
                        scene.NextNodeIds.Add(e.To);
                    }
                }
            }

            return scene;
        }

        private static void ParseBlocksForTitle(string content, StoryNodeData node, StoryScriptScene scene)
        {
            var blocks = Regex.Split(content, @"^===\s*$", RegexOptions.Multiline);
            int matchedBlocks = 0;

            foreach (var rawBlock in blocks)
            {
                var tm = TitleRe.Match(rawBlock);
                if (!tm.Success) continue;
                string title = tm.Groups[1].Value.Trim();
                if (!string.Equals(title, node.YarnTitle, StringComparison.Ordinal)) continue;

                var parts = Regex.Split(rawBlock, @"^---\s*$", RegexOptions.Multiline);
                if (parts.Length < 2) continue;
                string body = parts[1];

                if (matchedBlocks > 0 && scene.Lines.Count > 0)
                {
                    scene.Lines.Add(new StoryScriptLine
                    {
                        IsVariantDivider = true,
                        Fallback = $"── 分支变体 #{matchedBlocks + 1} ──",
                    });
                }
                matchedBlocks++;

                var rawLines = body.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
                var active = new List<string>(rawLines.Length);
                foreach (var ln in rawLines)
                {
                    string trim = ln.Trim();
                    if (string.IsNullOrEmpty(trim) || trim.StartsWith("//", StringComparison.Ordinal)) continue;
                    active.Add(ln);
                }

                var consumed = new HashSet<int>();
                for (int i = 0; i < active.Count; i++)
                {
                    if (consumed.Contains(i)) continue;
                    string ln = active[i];
                    var cm = ChoiceRe.Match(ln);
                    if (cm.Success)
                    {
                        int indent = CountIndent(cm.Groups[1].Value);
                        string cBody = cm.Groups[2].Value;
                        var lidM = LineIdRe.Match(cBody);
                        var chkM = CheckRe.Match(cBody);
                        string cLid = lidM.Success ? lidM.Groups[1].Value : "";
                        string cChk = chkM.Success ? (chkM.Groups[1].Value + ":" + chkM.Groups[2].Value) : "";
                        string cFb = StoryTreeRuntime.CleanDisplayLine(cBody);

                        var choice = new StoryScriptChoice
                        {
                            LineId = cLid,
                            Fallback = cFb,
                            Check = cChk,
                        };

                        // Collect indented reply lines and first jump/detour target belonging to this choice
                        for (int j = i + 1; j < active.Count; j++)
                        {
                            string nxt = active[j];
                            int nIndent = CountLeadingIndent(nxt);
                            if (nIndent <= indent) break;
                            consumed.Add(j);

                            string st = nxt.Trim();
                            var jm = JumpRe.Match(st);
                            if (jm.Success && string.IsNullOrEmpty(choice.TargetNodeId))
                            {
                                choice.TargetNodeId = ResolveTargetNodeId(jm.Groups[1].Value, node);
                                continue;
                            }
                            if (st.StartsWith("<<", StringComparison.Ordinal) || st.StartsWith("->", StringComparison.Ordinal))
                                continue;

                            if (TryParseDialogueLine(st, node.Character, out var replyLine))
                            {
                                choice.ReplyLines.Add(replyLine);
                            }
                        }

                        // Fallback target resolution from graph node.Choices
                        if (string.IsNullOrEmpty(choice.TargetNodeId) && node.Choices != null)
                        {
                            var matchGraph = node.Choices.FirstOrDefault(gc =>
                                (!string.IsNullOrEmpty(cLid) && gc.LineId == cLid) ||
                                (!string.IsNullOrEmpty(cFb) && gc.Fallback == cFb));
                            if (matchGraph != null && !string.IsNullOrEmpty(matchGraph.Target))
                            {
                                choice.TargetNodeId = matchGraph.Target;
                            }
                        }

                        // Deduplicate merged when: choices
                        bool dup = scene.Choices.Any(existing =>
                            (!string.IsNullOrEmpty(choice.LineId) && existing.LineId == choice.LineId) ||
                            (string.IsNullOrEmpty(choice.LineId) && existing.Fallback == choice.Fallback));
                        if (!dup)
                        {
                            scene.Choices.Add(choice);
                        }
                        continue;
                    }

                    string trimmed = ln.Trim();
                    if (trimmed.StartsWith("<<", StringComparison.Ordinal))
                    {
                        var jm = JumpRe.Match(trimmed);
                        if (jm.Success)
                        {
                            string tid = ResolveTargetNodeId(jm.Groups[1].Value, node);
                            if (!string.IsNullOrEmpty(tid) && tid != node.Id && !scene.NextNodeIds.Contains(tid))
                            {
                                scene.NextNodeIds.Add(tid);
                            }
                        }
                        continue;
                    }

                    if (TryParseDialogueLine(trimmed, node.Character, out var dLine))
                    {
                        scene.Lines.Add(dLine);
                    }
                }
            }
        }

        private static bool TryParseDialogueLine(string trimmed, string defaultChar, out StoryScriptLine result)
        {
            result = null;
            if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("<<", StringComparison.Ordinal) || trimmed.StartsWith("->", StringComparison.Ordinal))
                return false;

            var lidM = LineIdRe.Match(trimmed);
            string lid = lidM.Success ? lidM.Groups[1].Value : "";
            string speaker = defaultChar ?? "";
            var sm = SpeakerRe.Match(trimmed);
            if (sm.Success)
            {
                speaker = sm.Groups[1].Value;
            }

            // Detect Aistalt internal persona discussion lines (#Empathy / #Tech / #Troll / #Kitsch / #W_*)
            // Real spoken lines by Aistalt do NOT carry persona hashtags and remain "Aistalt" with initial portrait.
            string personaTag = "";
            bool isAistaltOrPersona = string.IsNullOrEmpty(speaker) ||
                                      string.Equals(speaker, "Aistalt", StringComparison.OrdinalIgnoreCase) ||
                                      StoryTreeRuntime.IsPersonaTechName(speaker);
            if (isAistaltOrPersona)
            {
                if (StoryTreeRuntime.IsPersonaTechName(speaker))
                {
                    personaTag = CanonicalPersonaTag(speaker);
                }
                else
                {
                    var pm = PersonaTagRe.Match(trimmed);
                    if (pm.Success)
                    {
                        personaTag = CanonicalPersonaTag(pm.Groups[1].Value);
                    }
                }
            }

            string clean = StoryTreeRuntime.CleanDisplayLine(trimmed);
            if (string.IsNullOrEmpty(clean) && string.IsNullOrEmpty(lid)) return false;

            result = new StoryScriptLine
            {
                Speaker = speaker,
                PersonaTag = personaTag,
                LineId = lid,
                Fallback = clean,
            };
            return true;
        }

        private static string CanonicalPersonaTag(string raw)
        {
            if (string.Equals(raw, "Empathy", StringComparison.OrdinalIgnoreCase)) return "Empathy";
            if (string.Equals(raw, "Tech", StringComparison.OrdinalIgnoreCase)) return "Tech";
            if (string.Equals(raw, "Troll", StringComparison.OrdinalIgnoreCase)) return "Troll";
            if (string.Equals(raw, "Kitsch", StringComparison.OrdinalIgnoreCase)) return "Kitsch";
            return "";
        }

        private static string ResolveTargetNodeId(string rawYarnTitle, StoryNodeData fromNode)
        {
            if (string.IsNullOrEmpty(rawYarnTitle)) return "";
            if (StoryGraphStore.ById.ContainsKey(rawYarnTitle)) return rawYarnTitle;
            if (StoryGraphStore.ByYarnTitle.TryGetValue(rawYarnTitle, out var list) && list.Count > 0)
            {
                var sameFile = list.FirstOrDefault(n => fromNode != null && n.File == fromNode.File);
                if (sameFile != null) return sameFile.Id;
                var sameSub = list.FirstOrDefault(n => fromNode != null && n.SubGroup == fromNode.SubGroup);
                if (sameSub != null) return sameSub.Id;
                return list[0].Id;
            }
            // If target was a contracted routing shell, check fromNode.Edges for best playable match
            return "";
        }

        private static int CountIndent(string ws)
        {
            int n = 0;
            for (int i = 0; i < ws.Length; i++) n += (ws[i] == '\t') ? 4 : 1;
            return n;
        }

        private static int CountLeadingIndent(string line)
        {
            int n = 0;
            for (int i = 0; i < line.Length; i++)
            {
                if (line[i] == ' ') n++;
                else if (line[i] == '\t') n += 4;
                else break;
            }
            return n;
        }
    }

    /// <summary>
    /// Independent, save-isolated floating LiveStream Replay Window (MishioLive.exe style).
    /// - Reuses a single OS desktop window instance and refreshes it in-place on subsequent Story Tree jumps.
    /// - Dual live-stream monitor stage (Left: Aistalt initial outfit; Right: dynamic Guest / NPC speaker).
    /// - Strictly NEVER mutates SaveSystem, AistaltVariableStorage, DialogueLog, or VisitedNodes.
    /// </summary>
    internal static class StorySceneViewerWindow
    {
        private static readonly Color ColWinFrame = new Color(54f / 255f, 58f / 255f, 64f / 255f, 1f);
        private static readonly Color ColTitleBar = new Color(40f / 255f, 44f / 255f, 50f / 255f, 1f);
        private static readonly Color ColStageBg = new Color(26f / 255f, 30f / 255f, 37f / 255f, 1f);
        private static readonly Color ColMonitorBg = new Color(34f / 255f, 39f / 255f, 47f / 255f, 1f);
        private static readonly Color ColDialogueBg = new Color(36f / 255f, 41f / 255f, 49f / 255f, 0.98f);
        private static readonly Color ColCream = new Color(232f / 255f, 224f / 255f, 190f / 255f, 1f);
        private static readonly Color ColCreamDark = new Color(214f / 255f, 206f / 255f, 178f / 255f, 1f);
        private static readonly Color ColSlate = new Color(54f / 255f, 58f / 255f, 64f / 255f, 1f);
        private static readonly Color ColSlateLight = new Color(72f / 255f, 78f / 255f, 88f / 255f, 1f);
        private static readonly Color ColBorder = new Color(22f / 255f, 25f / 255f, 30f / 255f, 1f);
        private static readonly Color ColSubBorder = new Color(82f / 255f, 88f / 255f, 98f / 255f, 1f);
        private static readonly Color ColOrange = new Color(235f / 255f, 122f / 255f, 46f / 255f, 1f);
        private static readonly Color ColTeal = new Color(58f / 255f, 152f / 255f, 126f / 255f, 1f);
        private static readonly Color ColAmber = new Color(224f / 255f, 174f / 255f, 68f / 255f, 1f);
        private static readonly Color ColCrimson = new Color(198f / 255f, 74f / 255f, 80f / 255f, 1f);
        private static readonly Color ColDarkText = new Color(34f / 255f, 38f / 255f, 44f / 255f, 1f);
        private static readonly Color ColLightText = new Color(240f / 255f, 234f / 255f, 214f / 255f, 1f);
        private static readonly Color ColMutedText = new Color(156f / 255f, 162f / 255f, 174f / 255f, 1f);

        // Exact native persona impression colors from LiveStreamSpeakerManager.GetPersonaPupilColor
        private static readonly Color ColPersonaEmpathy = new Color(1.000f, 0.510f, 0.400f, 1f); // #FF8266
        private static readonly Color ColPersonaTech = new Color(0.400f, 0.588f, 1.000f, 1f);    // #6696FF
        private static readonly Color ColPersonaTroll = new Color(0.400f, 1.000f, 0.800f, 1f);   // #66FFCC
        private static readonly Color ColPersonaKitsch = new Color(1.000f, 0.400f, 0.918f, 1f);  // #FF66EA
        private static readonly Color ColGuestLabel = new Color(90f / 255f, 217f / 255f, 181f / 255f, 1f); // #5AD9B5
        private static readonly Color ColPersonaLogBg = new Color(39f / 255f, 44f / 255f, 54f / 255f, 1f);

        private static readonly HashSet<string> AistaltSideSpeakers = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Aistalt", "Empathy", "Tech", "Troll", "Kitsch", "Self", "System", "Player", "Narrator"
        };

        private static GComponent _root;
        private static string _uiFont;
        private static float _uiScale = 1f;
        private static float _winW;
        private static float _winH;
        private static bool _hasCustomPos;
        private static int _refreshSerial;

        // Dragging state for movable desktop window
        private static bool _draggingWin;
        private static Vector2 _dragStartMouse;
        private static Vector2 _dragStartWinPos;

        private static StoryScriptScene _currentScene;
        private static readonly List<StoryScriptLine> ActiveLines = new List<StoryScriptLine>();
        private static int _lineIndex;
        private static bool _fullLogMode;
        private static readonly List<string> SceneHistory = new List<string>();
        private static string _pendingChoiceJumpTarget;
        private static string _primaryGuestTech;

        // Title bar refs
        private static GTextField _titleLabel;
        private static GTextField _badgeLabel;
        private static GComponent _btnPrevScene;
        private static GComponent _btnToggleMode;
        private static GComponent _btnBackTree;
        private static GComponent _btnClose;

        // Dual LiveStream Stage refs
        private static GComponent _vnStage;
        private static GTextField _statusStripLeft;
        private static GTextField _statusStripRight;

        private static GComponent _aistaltPane;
        private static GGraph _aistaltBorder;
        private static GImage _aistaltPortraitImg;
        private static GTextField _aistaltFallback;
        private static GTextField _aistaltTagLabel;

        private static GComponent _guestPane;
        private static GGraph _guestBorder;
        private static GImage _guestPortraitImg;
        private static GTextField _guestFallback;
        private static GTextField _guestTagLabel;

        private static GComponent _dialogueBox;
        private static GGraph _dialogueBorder;
        private static GGraph _speakerPillBg;
        private static GTextField _speakerName;
        private static GTextField _lineCounter;
        private static GTextField _dialogueText;
        private static GTextField _dialogueHint;
        private static GComponent _btnPrevLine;
        private static GComponent _btnNextLine;

        // Full log drawer refs
        private static GComponent _logContainer;
        private static GComponent _logInner;
        private static float _logScrollY;
        private static float _logContentH;

        // Right branch / choice panel refs
        private static GComponent _branchContainer;
        private static GComponent _branchInner;
        private static float _branchScrollY;
        private static float _branchContentH;

        private static bool _globalListenersInstalled;

        internal static bool IsOpen => _root != null && !_root.isDisposed && _root.visible;
        internal static int LastClosedFrame { get; private set; } = -100;
        internal static int RefreshCount => _refreshSerial;
        internal static string CurrentSceneNodeId => _currentScene?.Node?.Id ?? "";

        private static float Sc(float px1080) => Mathf.Round(px1080 * _uiScale);
        private static int Fs(int size1080) => Mathf.Max(13, Mathf.RoundToInt(size1080 * _uiScale));

        /// <summary>
        /// Opens the dedicated non-recording LiveStream replay window, or refreshes the existing
        /// window in-place when jumping again from the Story Tree.
        /// </summary>
        internal static void Open(StoryNodeData node, bool pushHistory = false)
        {
            if (node == null) return;
            if (pushHistory && _currentScene?.Node != null && _currentScene.Node.Id != node.Id)
            {
                SceneHistory.Add(_currentScene.Node.Id);
            }
            else if (!pushHistory)
            {
                SceneHistory.Clear();
            }

            bool wasAlreadyOpen = IsOpen;
            if (_root == null || _root.isDisposed)
            {
                _uiFont = DetectUiFont();
                BuildUi();
            }

            _refreshSerial++;
            _root.visible = true;
            BringToFront();
            LoadNodeIntoViewer(node, isInPlaceRefresh: wasAlreadyOpen);
        }

        internal static void RefreshIfOpen()
        {
            if (!IsOpen || _currentScene?.Node == null) return;
            RefreshAll(isInPlaceRefresh: false);
        }

        internal static void BringToFront()
        {
            if (_root != null && !_root.isDisposed && _root.parent != null)
            {
                _root.parent.SetChildIndex(_root, _root.parent.numChildren - 1);
            }
        }

        internal static void CloseToGame()
        {
            LastClosedFrame = Time.frameCount;
            _draggingWin = false;
            if (_root != null && !_root.isDisposed)
            {
                _root.visible = false;
            }
        }

        /// <summary>
        /// Re-opens the Story Tree ABOVE this LiveStream replay window while keeping the window alive
        /// on the desktop so the next jump refreshes this exact same LiveStream interface in-place.
        /// </summary>
        internal static void ReturnToStoryTree()
        {
            string focusId = _currentScene?.Node?.Id;
            StoryTreeWindow.Show();
            if (!string.IsNullOrEmpty(focusId))
            {
                StoryTreeWindow.FocusNodeFromViewer(focusId);
            }
        }

        internal static void HandleKeyboardStep(bool next)
        {
            if (!IsOpen || _fullLogMode) return;
            if (next) StepNextLine();
            else StepPrevLine();
        }

        internal static void Dispose()
        {
            _draggingWin = false;
            if (_globalListenersInstalled)
            {
                Stage.inst.onMouseWheel.Remove(OnWheel);
                Stage.inst.onTouchMove.Remove(OnGlobalTouchMove);
                Stage.inst.onTouchEnd.Remove(OnGlobalTouchEnd);
                _globalListenersInstalled = false;
            }
            if (_root != null && !_root.isDisposed)
            {
                _root.RemoveFromParent();
                _root.Dispose();
            }
            _root = null;
            _hasCustomPos = false;
            _currentScene = null;
            ActiveLines.Clear();
            SceneHistory.Clear();
        }

        private static void LoadNodeIntoViewer(StoryNodeData node, bool isInPlaceRefresh)
        {
            _currentScene = StoryScriptLoader.LoadScene(node);
            ActiveLines.Clear();
            ActiveLines.AddRange(_currentScene.Lines);
            _lineIndex = 0;
            _pendingChoiceJumpTarget = "";
            _fullLogMode = false;
            _primaryGuestTech = DetectPrimaryGuest(node, _currentScene.Lines);
            RefreshAll(isInPlaceRefresh);
        }

        private static string DetectPrimaryGuest(StoryNodeData node, List<StoryScriptLine> lines)
        {
            if (node != null && !string.IsNullOrEmpty(node.Character) && !IsAistaltSide(node.Character))
                return node.Character;
            if (lines != null)
            {
                foreach (var ln in lines)
                {
                    if (!ln.IsVariantDivider && !string.IsNullOrEmpty(ln.Speaker) && !IsAistaltSide(ln.Speaker))
                        return ln.Speaker;
                }
            }
            return "";
        }

        private static bool IsAistaltSide(string speakerTech)
        {
            if (string.IsNullOrEmpty(speakerTech)) return true;
            return AistaltSideSpeakers.Contains(speakerTech);
        }

        private static void BuildUi()
        {
            float sw = Mathf.Max(1280f, GRoot.inst.width);
            float sh = Mathf.Max(720f, GRoot.inst.height);
            _uiScale = Mathf.Clamp(Mathf.Min(sw / 1920f, sh / 1080f), 0.72f, 1.15f);

            // Floating desktop OS window sized cleanly above the bottom taskbar
            float taskbarReserve = Sc(74f);
            _winW = Mathf.Min(sw - Sc(64f), Sc(1480f));
            _winH = Mathf.Min(sh - taskbarReserve - Sc(44f), Sc(880f));

            _root = new GComponent { name = "L1nkO_LiveStreamReplayWindow" };
            _root.SetSize(_winW, _winH);
            if (!_hasCustomPos)
            {
                float x = Mathf.Round((sw - _winW) * 0.5f);
                float y = Mathf.Round(Mathf.Max(Sc(18f), (sh - taskbarReserve - _winH) * 0.5f));
                _root.SetXY(x, y);
            }

            // Clicking anywhere in this floating OS window focuses it
            _root.onTouchBegin.Add(() => BringToFront());

            // Outer drop shadow + dark native OS window frame
            var shadow = MakeRect(_winW + 8f, _winH + 8f, new Color(0f, 0f, 0f, 0.36f), Color.clear, 0);
            shadow.SetXY(5f, 5f);
            shadow.touchable = false;
            _root.AddChild(shadow);

            var outer = MakeRect(_winW, _winH, ColWinFrame, ColBorder, 3);
            _root.AddChild(outer);

            // Draggable MishioLive.exe Title Bar (54px @1080p)
            float headerH = Sc(54f);
            var header = new GComponent { x = 3f, y = 3f };
            header.SetSize(_winW - 6f, headerH);
            header.AddChild(MakeRect(_winW - 6f, headerH, ColTitleBar, ColBorder, 0));

            var titleDragArea = new GGraph();
            titleDragArea.SetSize(_winW - 6f, headerH);
            titleDragArea.DrawRect(_winW - 6f, headerH, 0, Color.clear, new Color(0f, 0f, 0f, 0f));
            titleDragArea.onTouchBegin.Add(ctx =>
            {
                BringToFront();
                _draggingWin = true;
                _dragStartMouse = Stage.inst.touchPosition;
                _dragStartWinPos = new Vector2(_root.x, _root.y);
                ctx.CaptureTouch();
            });
            header.AddChild(titleDragArea);

            // Live status dot + app name
            var liveDot = MakeRect(Sc(12f), Sc(12f), ColOrange, Color.clear, 0);
            liveDot.SetXY(Sc(16f), (headerH - Sc(12f)) * 0.5f);
            liveDot.touchable = false;
            header.AddChild(liveDot);

            var appLbl = MakeLabel(Sc(34f), Sc(10f), Sc(174f), Sc(34f), Fs(18), ColCream, AlignType.Left, true);
            appLbl.text = "MishioLive.exe";
            appLbl.touchable = false;
            header.AddChild(appLbl);

            // Save-isolated badge pill
            float badgeX = Sc(206f);
            float badgeW = Sc(226f);
            var badgeBg = MakeRect(badgeW, Sc(30f), ColTeal, ColBorder, 1);
            badgeBg.SetXY(badgeX, (headerH - Sc(30f)) * 0.5f);
            badgeBg.touchable = false;
            header.AddChild(badgeBg);

            _badgeLabel = MakeLabel(badgeX + Sc(6f), (headerH - Sc(26f)) * 0.5f, badgeW - Sc(12f), Sc(26f), Fs(14), ColLightText, AlignType.Center, true);
            _badgeLabel.touchable = false;
            header.AddChild(_badgeLabel);

            // Right-side title bar buttons
            float btnH = Sc(36f);
            float btnY = (headerH - btnH) * 0.5f;
            float rx = _winW - Sc(14f);

            _btnClose = MakeButton("×", Sc(42f), btnH, ColCrimson, ColLightText, Fs(22), CloseToGame);
            rx -= Sc(42f);
            _btnClose.SetXY(rx, btnY);
            header.AddChild(_btnClose);

            rx -= Sc(8f);
            _btnBackTree = MakeButton("", Sc(132f), btnH, ColOrange, ColLightText, Fs(15), ReturnToStoryTree);
            rx -= Sc(132f);
            _btnBackTree.SetXY(rx, btnY);
            header.AddChild(_btnBackTree);

            rx -= Sc(8f);
            _btnToggleMode = MakeButton("", Sc(114f), btnH, ColSlateLight, ColLightText, Fs(15), () =>
            {
                _fullLogMode = !_fullLogMode;
                RefreshAll(isInPlaceRefresh: false);
            });
            rx -= Sc(114f);
            _btnToggleMode.SetXY(rx, btnY);
            header.AddChild(_btnToggleMode);

            rx -= Sc(8f);
            _btnPrevScene = MakeButton("", Sc(112f), btnH, ColSlateLight, ColLightText, Fs(15), GoBackScene);
            rx -= Sc(112f);
            _btnPrevScene.SetXY(rx, btnY);
            header.AddChild(_btnPrevScene);

            float titleX = badgeX + badgeW + Sc(14f);
            float titleW = Mathf.Max(Sc(120f), rx - titleX - Sc(12f));
            _titleLabel = MakeLabel(titleX, Sc(10f), titleW, Sc(34f), Fs(17), ColLightText, AlignType.Left, true);
            _titleLabel.touchable = false;
            header.AddChild(_titleLabel);

            _root.AddChild(header);

            // Main Body: Left LiveStream Stage (70%), Right Branches & Choices (30%)
            float bodyPad = Sc(10f);
            float bodyY = headerH + Sc(10f);
            float bodyH = _winH - bodyY - bodyPad;
            float innerW = _winW - bodyPad * 2f;
            float gap = Sc(10f);
            float rightW = Mathf.Clamp(innerW * 0.30f, Sc(340f), Sc(440f));
            float leftW = innerW - rightW - gap;

            // Left Dual-Monitor LiveStream Stage
            _vnStage = new GComponent { x = bodyPad, y = bodyY };
            _vnStage.SetSize(leftW, bodyH);
            _vnStage.AddChild(MakeRect(leftW, bodyH, ColStageBg, ColBorder, 2));
            _root.AddChild(_vnStage);

            // LiveStream Broadcast Status Strip (34px)
            float stripH = Sc(34f);
            var stripBg = MakeRect(leftW - 4f, stripH, ColTitleBar, ColBorder, 0);
            stripBg.SetXY(2f, 2f);
            _vnStage.AddChild(stripBg);

            _statusStripLeft = MakeLabel(Sc(14f), Sc(4f), leftW * 0.58f, stripH - Sc(6f), Fs(14), ColAmber, AlignType.Left, true);
            _vnStage.AddChild(_statusStripLeft);

            _statusStripRight = MakeLabel(leftW * 0.58f, Sc(4f), leftW * 0.42f - Sc(14f), stripH - Sc(6f), Fs(14), ColMutedText, AlignType.Right, true);
            _vnStage.AddChild(_statusStripRight);

            // Dual Speaker Monitor Row (Left: Aistalt initial skin | Right: Guest/NPC)
            float dlgH = Mathf.Clamp(bodyH * 0.34f, Sc(224f), Sc(276f));
            float monY = stripH + Sc(12f);
            float monH = Mathf.Max(Sc(220f), bodyH - monY - dlgH - Sc(22f));
            float monGap = Sc(12f);
            float monPad = Sc(14f);
            float monW = (leftW - monPad * 2f - monGap) * 0.5f;

            _aistaltPane = BuildSpeakerMonitor(monPad, monY, monW, monH,
                out _aistaltBorder, out _aistaltPortraitImg, out _aistaltFallback, out _aistaltTagLabel);
            _vnStage.AddChild(_aistaltPane);

            _guestPane = BuildSpeakerMonitor(monPad + monW + monGap, monY, monW, monH,
                out _guestBorder, out _guestPortraitImg, out _guestFallback, out _guestTagLabel);
            _vnStage.AddChild(_guestPane);

            // Bottom LiveStream Dialogue Box (native orange-framed dark presenter style)
            float dlgY = monY + monH + Sc(12f);
            float dlgW = leftW - monPad * 2f;
            _dialogueBox = new GComponent { x = monPad, y = dlgY };
            _dialogueBox.SetSize(dlgW, dlgH);
            _dialogueBorder = MakeRect(dlgW, dlgH, ColDialogueBg, ColOrange, 3);
            _dialogueBox.AddChild(_dialogueBorder);

            float dlgTopH = Sc(40f);
            var dlgTopBg = MakeRect(dlgW - 6f, dlgTopH, ColTitleBar, Color.clear, 0);
            dlgTopBg.SetXY(3f, 3f);
            _dialogueBox.AddChild(dlgTopBg);

            _speakerPillBg = MakeRect(Sc(220f), Sc(28f), ColOrange, Color.clear, 0);
            _speakerPillBg.SetXY(Sc(12f), Sc(9f));
            _dialogueBox.AddChild(_speakerPillBg);

            _speakerName = MakeLabel(Sc(18f), Sc(9f), Sc(208f), Sc(28f), Fs(17), ColLightText, AlignType.Center, true);
            _dialogueBox.AddChild(_speakerName);

            _lineCounter = MakeLabel(dlgW - Sc(148f), Sc(9f), Sc(134f), Sc(28f), Fs(15), ColAmber, AlignType.Right, true);
            _dialogueBox.AddChild(_lineCounter);

            _dialogueText = MakeLabel(Sc(20f), dlgTopH + Sc(12f), dlgW - Sc(40f), dlgH - dlgTopH - Sc(68f), Fs(22), ColLightText, AlignType.Left, false);
            _dialogueText.verticalAlign = VertAlignType.Top;
            _dialogueText.autoSize = AutoSizeType.None;
            var dFmt = _dialogueText.textFormat;
            dFmt.lineSpacing = Mathf.Max(4, Mathf.RoundToInt(7 * _uiScale));
            _dialogueText.textFormat = dFmt;
            _dialogueBox.AddChild(_dialogueText);

            float navBtnW = Sc(118f);
            float nextBtnW = Sc(206f);
            float navBtnH = Sc(36f);
            float navBtnY = dlgH - navBtnH - Sc(10f);

            _btnPrevLine = MakeButton("", navBtnW, navBtnH, ColSlateLight, ColLightText, Fs(15), StepPrevLine);
            _btnPrevLine.SetXY(Sc(14f), navBtnY);
            _btnPrevLine.onClick.Add(ctx => ctx.StopPropagation());
            _dialogueBox.AddChild(_btnPrevLine);

            float hintX = Sc(14f) + navBtnW + Sc(10f);
            float hintW = Mathf.Max(Sc(120f), dlgW - hintX - nextBtnW - Sc(24f));
            _dialogueHint = MakeLabel(hintX, navBtnY, hintW, navBtnH, Fs(14), ColCream, AlignType.Center, true);
            _dialogueHint.touchable = false;
            _dialogueBox.AddChild(_dialogueHint);

            _btnNextLine = MakeButton("", nextBtnW, navBtnH, ColOrange, ColLightText, Fs(15), StepNextLine);
            _btnNextLine.SetXY(dlgW - nextBtnW - Sc(14f), navBtnY);
            _btnNextLine.onClick.Add(ctx => ctx.StopPropagation());
            _dialogueBox.AddChild(_btnNextLine);

            _dialogueBox.onClick.Add(StepNextLine);
            _vnStage.AddChild(_dialogueBox);

            // Full-Script Log Overlay (toggled by Log button)
            _logContainer = new GComponent { x = bodyPad, y = bodyY };
            _logContainer.SetSize(leftW, bodyH);
            _logContainer.AddChild(MakeRect(leftW, bodyH, ColStageBg, ColBorder, 2));
            ClipComponent(_logContainer);
            _logInner = new GComponent();
            _logContainer.AddChild(_logInner);
            _logContainer.visible = false;
            _root.AddChild(_logContainer);

            // Right Panel: Native-Style Option & Next-Scene Panel
            var rightFrame = new GComponent { x = bodyPad + leftW + gap, y = bodyY };
            rightFrame.SetSize(rightW, bodyH);
            rightFrame.AddChild(MakeRect(rightW, bodyH, ColStageBg, ColBorder, 2));
            _root.AddChild(rightFrame);

            _branchContainer = new GComponent { x = Sc(8f), y = Sc(8f) };
            _branchContainer.SetSize(rightW - Sc(16f), bodyH - Sc(16f));
            ClipComponent(_branchContainer);
            _branchInner = new GComponent();
            _branchContainer.AddChild(_branchInner);
            rightFrame.AddChild(_branchContainer);

            if (!_globalListenersInstalled)
            {
                Stage.inst.onMouseWheel.Add(OnWheel);
                Stage.inst.onTouchMove.Add(OnGlobalTouchMove);
                Stage.inst.onTouchEnd.Add(OnGlobalTouchEnd);
                _globalListenersInstalled = true;
            }
            GRoot.inst.AddChild(_root);
        }

        private static GComponent BuildSpeakerMonitor(
            float x, float y, float w, float h,
            out GGraph border, out GImage img, out GTextField fallback, out GTextField tagLabel)
        {
            var pane = new GComponent { x = x, y = y };
            pane.SetSize(w, h);
            border = MakeRect(w, h, ColMonitorBg, ColSubBorder, 2);
            pane.AddChild(border);

            float tagH = Sc(30f);
            var portraitClip = new GComponent { x = Sc(4f), y = Sc(4f) };
            portraitClip.SetSize(w - Sc(8f), h - tagH - Sc(8f));
            ClipComponent(portraitClip);
            pane.AddChild(portraitClip);

            img = new GImage { fillMethod = FillMethod.None };
            portraitClip.AddChild(img);

            fallback = MakeLabel(Sc(14f), (portraitClip.height - Sc(64f)) * 0.5f, portraitClip.width - Sc(28f), Sc(64f), Fs(19), ColMutedText, AlignType.Center, false);
            portraitClip.AddChild(fallback);

            var tagBar = MakeRect(w - 4f, tagH, ColTitleBar, Color.clear, 0);
            tagBar.SetXY(2f, h - tagH - 2f);
            pane.AddChild(tagBar);

            tagLabel = MakeLabel(Sc(10f), h - tagH - 1f, w - Sc(20f), tagH - 2f, Fs(16), ColCream, AlignType.Center, true);
            pane.AddChild(tagLabel);

            return pane;
        }

        private static void OnGlobalTouchMove(EventContext ctx)
        {
            if (!_draggingWin || _root == null || _root.isDisposed) return;
            var cur = Stage.inst.touchPosition;
            float nx = _dragStartWinPos.x + (cur.x - _dragStartMouse.x);
            float ny = _dragStartWinPos.y + (cur.y - _dragStartMouse.y);
            float sw = Mathf.Max(800f, GRoot.inst.width);
            float sh = Mathf.Max(600f, GRoot.inst.height);
            nx = Mathf.Clamp(nx, -_winW + Sc(180f), sw - Sc(180f));
            ny = Mathf.Clamp(ny, 0f, sh - Sc(96f));
            _root.SetXY(Mathf.Round(nx), Mathf.Round(ny));
            _hasCustomPos = true;
        }

        private static void OnGlobalTouchEnd(EventContext ctx)
        {
            _draggingWin = false;
        }

        private static void OnWheel(EventContext ctx)
        {
            if (!IsOpen || StoryTreeWindow.IsOpen) return;
            float delta = ctx.inputEvent.mouseWheelDelta;
            if (Mathf.Approximately(delta, 0f)) return;
            var mouse = Stage.inst.touchPosition;

            if (_fullLogMode && IsInside(_logContainer, mouse))
            {
                float maxS = Mathf.Max(0f, _logContentH - _logContainer.height);
                _logScrollY = Mathf.Clamp(_logScrollY + delta * Sc(64f), 0f, maxS);
                _logInner.y = -_logScrollY;
                return;
            }
            if (IsInside(_branchContainer, mouse))
            {
                float maxS = Mathf.Max(0f, _branchContentH - _branchContainer.height);
                _branchScrollY = Mathf.Clamp(_branchScrollY + delta * Sc(54f), 0f, maxS);
                _branchInner.y = -_branchScrollY;
            }
        }

        private static bool IsInside(GComponent c, Vector2 stagePos)
        {
            if (c == null || !c.visible) return false;
            var loc = c.GlobalToLocal(stagePos);
            return loc.x >= 0f && loc.y >= 0f && loc.x <= c.width && loc.y <= c.height;
        }

        private static void StepPrevLine()
        {
            if (_lineIndex > 0)
            {
                _lineIndex--;
                RefreshDialogueView();
            }
        }

        private static void StepNextLine()
        {
            if (_lineIndex + 1 < ActiveLines.Count)
            {
                _lineIndex++;
                RefreshDialogueView();
            }
            else if (!string.IsNullOrEmpty(_pendingChoiceJumpTarget) &&
                     StoryGraphStore.ById.TryGetValue(_pendingChoiceJumpTarget, out var nextNode))
            {
                Open(nextNode, pushHistory: true);
            }
            else if ((_currentScene?.Choices == null || _currentScene.Choices.Count == 0) &&
                     _currentScene?.NextNodeIds != null && _currentScene.NextNodeIds.Count == 1 &&
                     StoryGraphStore.ById.TryGetValue(_currentScene.NextNodeIds[0], out var autoNext))
            {
                Open(autoNext, pushHistory: true);
            }
        }

        private static void GoBackScene()
        {
            if (SceneHistory.Count == 0) return;
            int lastIdx = SceneHistory.Count - 1;
            string prevId = SceneHistory[lastIdx];
            SceneHistory.RemoveAt(lastIdx);
            if (StoryGraphStore.ById.TryGetValue(prevId, out var prevNode))
            {
                LoadNodeIntoViewer(prevNode, isInPlaceRefresh: true);
            }
        }

        private static void RefreshAll(bool isInPlaceRefresh)
        {
            if (_root == null || _root.isDisposed || _currentScene?.Node == null) return;
            var node = _currentScene.Node;

            _badgeLabel.text = StoryTreeLocalization.Get("viewer_badge");
            string routeName = StoryTreeLocalization.RouteName(node.Route);
            string subName = StoryTreeRuntime.ResolveSubGroupDisplayName(node.SubGroup);
            string title = StoryTreeRuntime.ResolveNodeDisplayTitle(node, 22);
            _titleLabel.text = $"{routeName} · {subName} — {title}";

            _statusStripLeft.text = isInPlaceRefresh
                ? $"● ON AIR // LIVE REPLAY #{_refreshSerial} · {node.YarnTitle}"
                : $"● ON AIR // LIVE REPLAY · {node.YarnTitle}";
            _statusStripRight.text = $"{StoryTreeLocalization.KindName(node.Kind)} · {LocalizedText.Day(PersonaNameStore.GetCurrentLanguageCode(), node.Day)}";

            SetButtonText(_btnBackTree, StoryTreeLocalization.Get("viewer_back_tree"));
            SetButtonText(_btnToggleMode, StoryTreeLocalization.Get(_fullLogMode ? "viewer_toggle_vn" : "viewer_toggle_log"));
            SetButtonText(_btnPrevScene, "← " + StoryTreeLocalization.Get("viewer_prev_scene"));
            _btnPrevScene.visible = SceneHistory.Count > 0;
            SetButtonText(_btnPrevLine, "◀ " + StoryTreeLocalization.Get("viewer_prev_line"));
            SetButtonText(_btnNextLine, StoryTreeLocalization.Get("viewer_next_line") + " [Space/Enter] ▶");

            _vnStage.visible = !_fullLogMode;
            _logContainer.visible = _fullLogMode;

            RefreshDialogueView();
            RefreshFullLogView();
            RefreshBranchPanel();
        }

        private static Color GetPersonaImpressionColor(string personaTag)
        {
            if (string.Equals(personaTag, "Empathy", StringComparison.OrdinalIgnoreCase)) return ColPersonaEmpathy;
            if (string.Equals(personaTag, "Tech", StringComparison.OrdinalIgnoreCase)) return ColPersonaTech;
            if (string.Equals(personaTag, "Troll", StringComparison.OrdinalIgnoreCase)) return ColPersonaTroll;
            if (string.Equals(personaTag, "Kitsch", StringComparison.OrdinalIgnoreCase)) return ColPersonaKitsch;
            return ColOrange;
        }

        private static string GetPersonaHex(string personaTag)
        {
            if (string.Equals(personaTag, "Empathy", StringComparison.OrdinalIgnoreCase)) return "#FF8266";
            if (string.Equals(personaTag, "Tech", StringComparison.OrdinalIgnoreCase)) return "#6696FF";
            if (string.Equals(personaTag, "Troll", StringComparison.OrdinalIgnoreCase)) return "#66FFCC";
            if (string.Equals(personaTag, "Kitsch", StringComparison.OrdinalIgnoreCase)) return "#FF66EA";
            return "#EB7A2E";
        }

        private static string EscapeRichText(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            return raw.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        }

        private static void RefreshDialogueView()
        {
            if (_currentScene?.Node == null) return;
            var node = _currentScene.Node;

            if (ActiveLines.Count == 0)
            {
                string charName = StoryTreeRuntime.ResolveCharacterDisplayName(node.Character);
                _speakerName.text = string.IsNullOrEmpty(charName) ? "---" : charName;
                _lineCounter.text = "0 / 0";
                _dialogueText.text = StoryTreeLocalization.Get("viewer_empty");
                SetHintText(StoryTreeLocalization.Get("viewer_step_hint"), ColMutedText);
                UpdateSpeakerHighlight("Aistalt", "", _primaryGuestTech);
                return;
            }

            _lineIndex = Mathf.Clamp(_lineIndex, 0, ActiveLines.Count - 1);
            var cur = ActiveLines[_lineIndex];
            string spkTech = !string.IsNullOrEmpty(cur.Speaker) ? cur.Speaker : node.Character;
            string personaTag = cur.IsVariantDivider ? "" : (cur.PersonaTag ?? "");
            // Internal persona discussion uses custom persona ID; real spoken Aistalt dialogue keeps "爱式塔"
            string effectiveSpeakerTech = !string.IsNullOrEmpty(personaTag) ? personaTag : spkTech;
            string spkDisplay = cur.IsVariantDivider ? "---" : StoryTreeRuntime.ResolveCharacterDisplayName(effectiveSpeakerTech);
            string text = cur.IsVariantDivider
                ? cur.Fallback
                : StoryTreeRuntime.ResolveLocalizedLine(cur.LineId, cur.Fallback);

            if (PersonaNameStore.HasAnyCustomName() && !string.IsNullOrEmpty(text))
            {
                text = PersonaNameStore.ReplaceDialoguePlainText(text);
            }

            bool isLastLine = _lineIndex >= ActiveLines.Count - 1;
            if (isLastLine && string.IsNullOrEmpty(_pendingChoiceJumpTarget) &&
                (_currentScene.Choices.Count > 0 || _currentScene.NextNodeIds.Count > 0))
            {
                SetHintText(StoryTreeLocalization.Get("viewer_scene_end"), ColAmber);
            }
            else
            {
                SetHintText(StoryTreeLocalization.Get("viewer_step_hint"), ColCream);
            }

            _speakerName.text = string.IsNullOrEmpty(spkDisplay) ? "---" : spkDisplay;
            _lineCounter.text = $"{_lineIndex + 1} / {ActiveLines.Count}";
            _dialogueText.text = text;

            // Track active guest portrait on right monitor
            string guestTech = !cur.IsVariantDivider && string.IsNullOrEmpty(personaTag) && !IsAistaltSide(spkTech) ? spkTech : _primaryGuestTech;
            UpdateSpeakerHighlight(spkTech, personaTag, guestTech);

            _btnPrevLine.alpha = _lineIndex > 0 ? 1f : 0.42f;
        }

        private static void UpdateSpeakerHighlight(string activeSpeakerTech, string personaTag, string guestTech)
        {
            bool isPersonaLine = !string.IsNullOrEmpty(personaTag);
            bool aistaltSpeaking = isPersonaLine || IsAistaltSide(activeSpeakerTech);

            // Left monitor: show initial persona portrait & custom persona ID for internal persona discussion,
            // and strictly keep "爱式塔" + initial default portrait (A_Origin) for real spoken dialogue / listening.
            string leftPortraitTech = isPersonaLine ? personaTag : "Aistalt";
            string leftLabel = isPersonaLine
                ? StoryTreeRuntime.ResolveCharacterDisplayName(personaTag)
                : StoryTreeRuntime.ResolveCharacterDisplayName("Aistalt");
            Color leftAccent = isPersonaLine ? GetPersonaImpressionColor(personaTag) : ColOrange;

            RenderMonitorPortrait(_aistaltPortraitImg, _aistaltFallback, leftPortraitTech, leftLabel);
            _aistaltTagLabel.text = leftLabel;
            var leftTagFmt = _aistaltTagLabel.textFormat;
            leftTagFmt.color = isPersonaLine ? leftAccent : ColCream;
            _aistaltTagLabel.textFormat = leftTagFmt;

            if (!string.IsNullOrEmpty(guestTech))
            {
                string guestName = StoryTreeRuntime.ResolveCharacterDisplayName(guestTech);
                _guestTagLabel.text = guestName;
                RenderMonitorPortrait(_guestPortraitImg, _guestFallback, guestTech, guestName);
            }
            else
            {
                string soloLabel = _currentScene?.Node != null
                    ? StoryTreeRuntime.ResolveSubGroupDisplayName(_currentScene.Node.SubGroup)
                    : "SOLO STREAM";
                _guestTagLabel.text = "SIGNAL // " + soloLabel;
                _guestPortraitImg.visible = false;
                _guestFallback.visible = true;
                _guestFallback.text = $"[ {soloLabel} ]\nLIVE FEED";
            }

            // Highlight active speaker monitor, dialogue box border, and speaker pill with persona impression color
            Color activeCol = aistaltSpeaking ? leftAccent : ColTeal;
            RedrawRect(_aistaltBorder, _aistaltPane.width, _aistaltPane.height, ColMonitorBg,
                aistaltSpeaking ? leftAccent : ColSubBorder, aistaltSpeaking ? 3 : 2);
            RedrawRect(_guestBorder, _guestPane.width, _guestPane.height, ColMonitorBg,
                (!aistaltSpeaking && !string.IsNullOrEmpty(guestTech)) ? ColTeal : ColSubBorder,
                (!aistaltSpeaking && !string.IsNullOrEmpty(guestTech)) ? 3 : 2);
            RedrawRect(_dialogueBorder, _dialogueBox.width, _dialogueBox.height, ColDialogueBg, activeCol, 3);
            RedrawRect(_speakerPillBg, _speakerPillBg.width, _speakerPillBg.height, activeCol, Color.clear, 0);

            // Use dark text on bright pastel persona pills (Empathy/Troll/Kitsch) for crisp legibility
            var pillFmt = _speakerName.textFormat;
            pillFmt.color = (isPersonaLine && !string.Equals(personaTag, "Tech", StringComparison.OrdinalIgnoreCase))
                ? ColDarkText
                : ColLightText;
            _speakerName.textFormat = pillFmt;

            _aistaltPortraitImg.alpha = aistaltSpeaking ? 1f : 0.72f;
            _guestPortraitImg.alpha = !aistaltSpeaking ? 1f : 0.72f;
        }

        private static void RenderMonitorPortrait(GImage img, GTextField fallback, string techName, string displayName)
        {
            if (img == null || img.parent == null) return;
            Sprite sp = StoryTreeRuntime.ResolveCharacterPortrait(techName);
            if (sp != null && sp.texture != null)
            {
                var ntex = new NTexture(sp);
                img.texture = ntex;
                float sw = ntex.width > 0 ? ntex.width : (sp.textureRect.width > 0f ? sp.textureRect.width : sp.rect.width);
                float sh = ntex.height > 0 ? ntex.height : (sp.textureRect.height > 0f ? sp.textureRect.height : sp.rect.height);
                float boxW = img.parent.width - Sc(16f);
                float boxH = img.parent.height - Sc(12f);
                float scale = Mathf.Min(boxW / Mathf.Max(1f, sw), boxH / Mathf.Max(1f, sh));
                float dw = Mathf.Max(1f, sw * scale);
                float dh = Mathf.Max(1f, sh * scale);
                img.SetSize(dw, dh);
                img.SetXY(Mathf.Round((img.parent.width - dw) * 0.5f), Mathf.Round((img.parent.height - dh) * 0.5f));
                img.visible = true;
                if (fallback != null) fallback.visible = false;
            }
            else
            {
                img.visible = false;
                if (fallback != null)
                {
                    fallback.visible = true;
                    fallback.text = $"[ {displayName} ]";
                }
            }
        }

        private static void RefreshFullLogView()
        {
            _logInner.RemoveChildren(0, -1, true);
            _logScrollY = 0f;
            _logInner.y = 0f;
            if (!_fullLogMode) return;

            float pad = Sc(14f);
            float w = _logContainer.width - pad * 2f;
            float y = pad;
            int fs = Fs(18);

            foreach (var ln in ActiveLines)
            {
                if (ln.IsVariantDivider)
                {
                    var div = MakeLabel(pad, y, w, Sc(28f), Fs(15), ColOrange, AlignType.Center, true);
                    div.text = ln.Fallback;
                    _logInner.AddChild(div);
                    y += Sc(34f);
                    continue;
                }

                bool isPersona = !string.IsNullOrEmpty(ln.PersonaTag);
                string spkTech = isPersona
                    ? ln.PersonaTag
                    : (!string.IsNullOrEmpty(ln.Speaker) ? ln.Speaker : _currentScene.Node.Character);
                bool isRealAistalt = !isPersona && IsAistaltSide(spkTech);
                string spk = StoryTreeRuntime.ResolveCharacterDisplayName(spkTech);
                string txt = StoryTreeRuntime.ResolveLocalizedLine(ln.LineId, ln.Fallback);
                if (PersonaNameStore.HasAnyCustomName() && !string.IsNullOrEmpty(txt))
                    txt = PersonaNameStore.ReplaceDialoguePlainText(txt);
                string plainCombined = string.IsNullOrEmpty(spk) ? txt : $"【{spk}】 {txt}";

                float indentX = isPersona ? Sc(18f) : 0f;
                float rowW = Mathf.Max(Sc(200f), w - indentX);
                float estW = LocalizedText.EstimateTextWidth(plainCombined, fs) * 1.06f;
                int rows = Mathf.Clamp(Mathf.CeilToInt(estW / Mathf.Max(120f, rowW - Sc(26f))), 1, 8);
                float h = Sc(14f) + rows * Sc(26f);

                Color accentCol = isPersona ? GetPersonaImpressionColor(ln.PersonaTag) : (isRealAistalt ? ColOrange : ColTeal);
                string spkHex = isPersona ? GetPersonaHex(ln.PersonaTag) : (isRealAistalt ? "#EB7A2E" : "#5AD9B5");

                var rowBg = MakeRect(rowW, h, isPersona ? ColPersonaLogBg : ColMonitorBg, ColSubBorder, 1);
                rowBg.SetXY(pad + indentX, y);
                _logInner.AddChild(rowBg);

                var strip = MakeRect(Sc(4f), h - 2f, accentCol, Color.clear, 0);
                strip.SetXY(pad + indentX + 1f, y + 1f);
                _logInner.AddChild(strip);

                var rtf = new GRichTextField { x = pad + indentX + Sc(12f), y = y + Sc(6f) };
                rtf.SetSize(rowW - Sc(22f), h - Sc(12f));
                rtf.align = AlignType.Left;
                rtf.verticalAlign = VertAlignType.Middle;
                rtf.singleLine = false;
                rtf.autoSize = AutoSizeType.None;
                var f = rtf.textFormat;
                if (!string.IsNullOrEmpty(_uiFont)) f.font = _uiFont;
                f.size = fs;
                f.color = ColLightText;
                f.lineSpacing = Mathf.Max(3, Mathf.RoundToInt(4 * _uiScale));
                rtf.textFormat = f;

                string safeTxt = EscapeRichText(txt);
                rtf.text = string.IsNullOrEmpty(spk)
                    ? safeTxt
                    : $"<font color='{spkHex}'><b>【{EscapeRichText(spk)}】</b></font> {safeTxt}";
                _logInner.AddChild(rtf);

                y += h + Sc(8f);
            }
            _logContentH = y + pad;
        }

        private static void RefreshBranchPanel()
        {
            _branchInner.RemoveChildren(0, -1, true);
            _branchScrollY = 0f;
            _branchInner.y = 0f;
            if (_currentScene == null) return;

            float cw = _branchContainer.width - Sc(6f);
            float cy = Sc(6f);

            // Section 1: Choices
            var chHead = MakeLabel(Sc(6f), cy, cw - Sc(12f), Sc(28f), Fs(17), ColOrange, AlignType.Left, true);
            chHead.text = "▸ " + StoryTreeLocalization.Get("choices_header");
            _branchInner.AddChild(chHead);
            cy += Sc(32f);

            if (_currentScene.Choices.Count == 0)
            {
                var empty = MakeLabel(Sc(10f), cy, cw - Sc(20f), Sc(26f), Fs(15), ColMutedText, AlignType.Left, true);
                empty.text = StoryTreeLocalization.Get("no_choices");
                _branchInner.AddChild(empty);
                cy += Sc(32f);
            }
            else
            {
                int cfs = Fs(16);
                float rowW = cw - Sc(6f);
                float txtW = Mathf.Max(Sc(130f), rowW - Sc(40f));

                for (int i = 0; i < _currentScene.Choices.Count; i++)
                {
                    var ch = _currentScene.Choices[i];
                    string cText = StoryTreeRuntime.ResolveLocalizedLine(ch.LineId, ch.Fallback);
                    if (PersonaNameStore.HasAnyCustomName() && !string.IsNullOrEmpty(cText))
                        cText = PersonaNameStore.ReplaceDialoguePlainText(cText);
                    if (!string.IsNullOrEmpty(ch.Check)) cText = $"[{ch.Check}] " + cText;
                    string label = $"{i + 1}. {cText}";

                    float estW = LocalizedText.EstimateTextWidth(label, cfs) * 1.06f;
                    int lines = Mathf.Clamp(Mathf.CeilToInt(estW / txtW), 1, 5);
                    float rowH = Sc(16f) + lines * Sc(24f);

                    bool hasTarget = !string.IsNullOrEmpty(ch.TargetNodeId) && StoryGraphStore.ById.ContainsKey(ch.TargetNodeId);
                    bool hasAction = hasTarget || ch.ReplyLines.Count > 0;

                    var row = new GComponent { x = Sc(3f), y = cy };
                    row.SetSize(rowW, rowH);
                    var rowBg = MakeRect(rowW, rowH, hasAction ? ColCream : ColMonitorBg, ColBorder, 2);
                    row.AddChild(rowBg);

                    if (hasAction)
                    {
                        var bar = MakeRect(Sc(5f), rowH - 4f, hasTarget ? ColOrange : ColTeal, Color.clear, 0);
                        bar.SetXY(2f, 2f);
                        row.AddChild(bar);
                    }

                    var tf = MakeLabel(Sc(12f), Sc(6f), txtW, rowH - Sc(12f), cfs, hasAction ? ColDarkText : ColMutedText, AlignType.Left, false);
                    tf.verticalAlign = VertAlignType.Middle;
                    tf.autoSize = AutoSizeType.None;
                    var f = tf.textFormat;
                    f.lineSpacing = Mathf.Max(3, Mathf.RoundToInt(4 * _uiScale));
                    tf.textFormat = f;
                    tf.text = label;
                    row.AddChild(tf);

                    if (hasAction)
                    {
                        var arrow = MakeLabel(rowW - Sc(26f), 0f, Sc(22f), rowH, Fs(18), hasTarget ? ColOrange : ColTeal, AlignType.Center, true);
                        arrow.text = hasTarget ? "→" : "▸";
                        row.AddChild(arrow);

                        var captured = ch;
                        row.onRollOver.Add(() => RedrawRect(rowBg, rowW, rowH, ColCreamDark, ColOrange, 2));
                        row.onRollOut.Add(() => RedrawRect(rowBg, rowW, rowH, ColCream, ColBorder, 2));
                        row.onClick.Add(() => OnChoiceSelected(captured));
                    }

                    _branchInner.AddChild(row);
                    cy += rowH + Sc(8f);
                }
            }

            // Section 2: Direct Next Scenes
            if (_currentScene.NextNodeIds.Count > 0)
            {
                cy += Sc(10f);
                var nHead = MakeLabel(Sc(6f), cy, cw - Sc(12f), Sc(28f), Fs(17), ColTeal, AlignType.Left, true);
                nHead.text = "▸ " + StoryTreeLocalization.Get("viewer_next_scenes");
                _branchInner.AddChild(nHead);
                cy += Sc(32f);

                float rowW = cw - Sc(6f);
                foreach (var nid in _currentScene.NextNodeIds)
                {
                    if (!StoryGraphStore.ById.TryGetValue(nid, out var nxt)) continue;
                    string nTitle = StoryTreeRuntime.ResolveNodeDisplayTitle(nxt, 20);
                    string nSub = $"{StoryTreeRuntime.ResolveSubGroupDisplayName(nxt.SubGroup)} · {StoryTreeLocalization.KindName(nxt.Kind)}";

                    float rowH = Sc(54f);
                    var row = new GComponent { x = Sc(3f), y = cy };
                    row.SetSize(rowW, rowH);
                    var rowBg = MakeRect(rowW, rowH, ColMonitorBg, ColSubBorder, 2);
                    row.AddChild(rowBg);

                    var bar = MakeRect(Sc(5f), rowH - 4f, ColTeal, Color.clear, 0);
                    bar.SetXY(2f, 2f);
                    row.AddChild(bar);

                    var t1 = MakeLabel(Sc(12f), Sc(6f), rowW - Sc(40f), Sc(22f), Fs(16), ColLightText, AlignType.Left, true);
                    t1.text = nTitle;
                    row.AddChild(t1);

                    var t2 = MakeLabel(Sc(12f), Sc(30f), rowW - Sc(40f), Sc(18f), Fs(13), ColMutedText, AlignType.Left, true);
                    t2.text = nSub;
                    row.AddChild(t2);

                    var ar = MakeLabel(rowW - Sc(26f), 0f, Sc(22f), rowH, Fs(18), ColTeal, AlignType.Center, true);
                    ar.text = "→";
                    row.AddChild(ar);

                    var targetNode = nxt;
                    row.onRollOver.Add(() => RedrawRect(rowBg, rowW, rowH, ColSlateLight, ColTeal, 2));
                    row.onRollOut.Add(() => RedrawRect(rowBg, rowW, rowH, ColMonitorBg, ColSubBorder, 2));
                    row.onClick.Add(() => Open(targetNode, pushHistory: true));
                    _branchInner.AddChild(row);
                    cy += rowH + Sc(8f);
                }
            }

            _branchContentH = cy + Sc(16f);
        }

        private static void OnChoiceSelected(StoryScriptChoice ch)
        {
            if (ch == null) return;
            bool hasTarget = !string.IsNullOrEmpty(ch.TargetNodeId) && StoryGraphStore.ById.ContainsKey(ch.TargetNodeId);

            if (ch.ReplyLines.Count > 0)
            {
                ActiveLines.Clear();
                ActiveLines.AddRange(ch.ReplyLines);
                _lineIndex = 0;
                _pendingChoiceJumpTarget = hasTarget ? ch.TargetNodeId : "";
                _fullLogMode = false;
                RefreshAll(isInPlaceRefresh: false);
                return;
            }

            if (hasTarget && StoryGraphStore.ById.TryGetValue(ch.TargetNodeId, out var target))
            {
                Open(target, pushHistory: true);
            }
        }

        private static void ClipComponent(GComponent comp)
        {
            if (comp?.container != null)
            {
                comp.container.clipRect = new Rect(0f, 0f, comp.width, comp.height);
            }
        }

        private static GGraph MakeRect(float w, float h, Color fill, Color border, int lineSize)
        {
            var g = new GGraph();
            g.SetSize(Mathf.Max(1f, w), Mathf.Max(1f, h));
            g.DrawRect(Mathf.Max(1f, w), Mathf.Max(1f, h), lineSize, border, fill);
            return g;
        }

        private static void RedrawRect(GGraph g, float w, float h, Color fill, Color border, int lineSize)
        {
            if (g == null) return;
            g.SetSize(Mathf.Max(1f, w), Mathf.Max(1f, h));
            g.DrawRect(Mathf.Max(1f, w), Mathf.Max(1f, h), lineSize, border, fill);
        }

        private static GTextField MakeLabel(float x, float y, float w, float h, int size, Color color, AlignType align, bool singleLine)
        {
            var tf = new GTextField { x = x, y = y };
            tf.SetSize(Mathf.Max(1f, w), Mathf.Max(1f, h));
            tf.align = align;
            tf.verticalAlign = VertAlignType.Middle;
            tf.singleLine = singleLine;
            tf.autoSize = singleLine ? AutoSizeType.Shrink : AutoSizeType.None;
            var fmt = tf.textFormat;
            if (!string.IsNullOrEmpty(_uiFont)) fmt.font = _uiFont;
            fmt.size = size;
            fmt.color = color;
            tf.textFormat = fmt;
            return tf;
        }

        private static GComponent MakeButton(string text, float w, float h, Color bg, Color textColor, int fontSize, Action onClick)
        {
            var btn = new GComponent();
            btn.SetSize(w, h);
            var rect = MakeRect(w, h, bg, ColBorder, 2);
            rect.name = "bg";
            btn.AddChild(rect);

            var label = MakeLabel(6f, 2f, w - 12f, h - 4f, fontSize, textColor, AlignType.Center, true);
            label.name = "label";
            label.text = text;
            btn.AddChild(label);

            btn.onRollOver.Add(() => { btn.alpha = 0.88f; });
            btn.onRollOut.Add(() => { btn.alpha = 1f; });
            btn.onClick.Add(ctx =>
            {
                ctx.StopPropagation();
                onClick?.Invoke();
            });
            return btn;
        }

        private static void SetHintText(string text, Color color)
        {
            if (_dialogueHint == null || _dialogueHint.isDisposed) return;
            _dialogueHint.text = text ?? "";
            var fmt = _dialogueHint.textFormat;
            fmt.color = color;
            _dialogueHint.textFormat = fmt;
        }

        private static void SetButtonText(GComponent btn, string text)
        {
            if (btn?.GetChild("label") is GTextField tf) tf.text = text ?? "";
        }

        private static string DetectUiFont()
        {
            try
            {
                for (int i = 0; i < GRoot.inst.numChildren; i++)
                {
                    if (GRoot.inst.GetChildAt(i) is GComponent comp)
                    {
                        string found = FindFontRecursive(comp, 0);
                        if (!string.IsNullOrEmpty(found)) return found;
                    }
                }
            }
            catch { }
            return null;
        }

        private static string FindFontRecursive(GComponent comp, int depth)
        {
            if (comp == null || depth > 4) return null;
            for (int i = 0; i < comp.numChildren; i++)
            {
                var c = comp.GetChildAt(i);
                if (c is GTextField tf && tf.textFormat != null && !string.IsNullOrEmpty(tf.textFormat.font))
                    return tf.textFormat.font;
                if (c is GComponent sub)
                {
                    var f = FindFontRecursive(sub, depth + 1);
                    if (!string.IsNullOrEmpty(f)) return f;
                }
            }
            return null;
        }
    }
}
