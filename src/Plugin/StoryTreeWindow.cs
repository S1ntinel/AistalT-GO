using System;
using System.Collections.Generic;
using System.Linq;
using FairyGUI;
using UnityEngine;

namespace L1nkO.PersonaRenamer
{
    /// <summary>
    /// Full-screen Yuzusoft-style 3-pane Flowchart UI dressed in Infant God's retro pixel OS aesthetic.
    /// Responsive 1080p-tuned large typography (auto-scales smoothly across 720p / 1080p / 1440p):
    /// - Left: Node detail card (aspect-correct portrait, 20px excerpt, 17px multi-line wrapped choices, Scene Jump).
    /// - Center: Interactive pan/zoom collision-free top-down flowchart + scrollable act/character sub-tabs
    ///           + freely draggable floating Mini-Map inside the viewport + vertical nav track (or full-bleed Overview).
    /// - Right: Full-height Character-centric route tabs (large 58px portrait badges, 21px titles) + Return button.
    /// </summary>
    internal static class StoryTreeWindow
    {
        // Retro Pixel OS Palette matching Infant God desktop
        private static readonly Color ColBackdrop = new Color(0.08f, 0.10f, 0.13f, 0.94f);
        private static readonly Color ColCream = new Color(0.925f, 0.902f, 0.831f, 1f);
        private static readonly Color ColCreamDark = new Color(0.84f, 0.81f, 0.73f, 1f);
        private static readonly Color ColSlate = new Color(0.165f, 0.188f, 0.227f, 1f);
        private static readonly Color ColSlateAlpha = new Color(0.135f, 0.155f, 0.192f, 0.93f);
        private static readonly Color ColSlateLight = new Color(0.227f, 0.255f, 0.306f, 1f);
        private static readonly Color ColLeafBg = new Color(0.195f, 0.220f, 0.265f, 1f);
        private static readonly Color ColLeafVisited = new Color(0.885f, 0.860f, 0.788f, 1f);
        private static readonly Color ColCanvasBg = new Color(0.118f, 0.138f, 0.172f, 1f);
        private static readonly Color ColBorder = new Color(0.10f, 0.115f, 0.145f, 1f);
        private static readonly Color ColOrange = new Color(0.910f, 0.478f, 0.180f, 1f);
        private static readonly Color ColOrangeBright = new Color(0.98f, 0.62f, 0.28f, 1f);
        private static readonly Color ColTeal = new Color(0.243f, 0.620f, 0.510f, 1f);
        private static readonly Color ColAmber = new Color(0.851f, 0.643f, 0.255f, 1f);
        private static readonly Color ColCrimson = new Color(0.784f, 0.294f, 0.322f, 1f);
        private static readonly Color ColMutedText = new Color(0.68f, 0.71f, 0.76f, 1f);
        private static readonly Color ColDarkText = new Color(0.13f, 0.15f, 0.18f, 1f);
        private static readonly Color ColLightText = new Color(0.94f, 0.92f, 0.87f, 1f);
        private static readonly Color ColGoldRing = new Color(1f, 0.88f, 0.45f, 1f);

        private static float _uiScale = 1f;
        private static float _minimapW = 256f;
        private static float _minimapFullH = 208f;
        private static float _minimapHeaderH = 36f;

        private static GComponent _root;
        private static string _uiFont;
        private static bool _spoilerMask = true;
        private static bool _allowForceJump;
        private static string _activeRoute = "overview";
        private static string _activeSubGroup = "";
        private static StoryNodeData _selectedNode;
        private static string _statusBannerText = "";
        private static float _zoom = 1f;
        private static Vector2 _pan = Vector2.zero;
        private static bool _isDragging;
        private static Vector2 _dragStartMouse;
        private static Vector2 _dragStartPan;
        private static float _lastClickTime;
        private static string _lastClickNodeId;

        // Floating Mini-Map drag & collapse state
        private static bool _minimapPosInitialized;
        private static Vector2 _minimapPos;
        private static bool _minimapCollapsed;
        private static bool _isDraggingMinimap;
        private static Vector2 _mmDragStartMouse;
        private static Vector2 _mmDragStartPos;

        // UI References
        private static GTextField _headerTitle;
        private static GTextField _headerProgress;
        private static GComponent _btnSpoiler;
        private static GComponent _btnForceJump;
        private static GComponent _btnLocate;
        private static GComponent _btnCloseTop;

        private static GComponent _leftCard;
        private static GTextField _detailTitle;
        private static GTextField _detailMeta;
        private static GComponent _detailPortraitBox;
        private static GImage _detailPortraitImg;
        private static GTextField _detailPortraitFallback;
        private static GTextField _detailPortraitCaption;
        private static GTextField _detailExcerpt;
        private static GComponent _choicesContainer;
        private static GTextField _detailSnapHint;
        private static GComponent _btnJump;
        private static GComponent _btnRewind;

        private static GComponent _centerPane;
        private static GComponent _subGroupBar;
        private static GComponent _btnSubLeft;
        private static GComponent _btnSubRight;
        private static GComponent _viewportClip;
        private static GComponent _graphLayer;
        private static GComponent _overviewLayer;
        private static GGraph _scrollThumb;
        private static float _scrollTrackY;
        private static float _scrollTrackH;
        private static float _graphContentW = 800f;
        private static float _graphContentH = 600f;
        private static float _topoMinX;
        private static float _topoMaxX = 800f;
        private static float _topoMinY;
        private static float _topoMaxY = 600f;

        // Floating Mini-Map inside _viewportClip
        private static GComponent _minimapBox;
        private static GGraph _minimapBodyBg;
        private static GComponent _minimapHeader;
        private static GComponent _btnMinimapCollapse;
        private static GComponent _minimapDotsLayer;
        private static GGraph _minimapViewportRect;
        private static float _mmScale = 1f;
        private static float _mmOffX;
        private static float _mmOffY;

        private static GComponent _rightSidebar;
        private static GComponent _routeTabsContainer;
        private static GComponent _btnReturnBottom;

        private static float _choicesScrollY;
        private static float _choicesContentH;
        private static float _subBarScrollX;
        private static float _subBarContentW;
        private static float _tabsScrollY;
        private static float _tabsContentH;
        private static float _overviewScrollY;
        private static float _overviewContentH;
        private static GComponent _choicesInner;
        private static GComponent _subGroupInner;
        private static GComponent _routeTabsInner;
        private static GComponent _overviewInner;

        private static readonly Dictionary<string, Vector2> ActiveNodeCenters = new Dictionary<string, Vector2>(StringComparer.Ordinal);
        private static readonly List<StoryNodeData> ActiveSubNodes = new List<StoryNodeData>();

        private static float Sc(float px1080) => Mathf.Round(px1080 * _uiScale);
        private static int Fs(int size1080) => Mathf.Max(13, Mathf.RoundToInt(size1080 * _uiScale));

        internal static bool IsOpen => _root != null && !_root.isDisposed && _root.visible;
        internal static int LastClosedFrame { get; private set; } = -100;

        internal static void Toggle()
        {
            if (IsOpen) Close();
            else Show();
        }

        internal static void Show()
        {
            if (!StoryGraphStore.IsLoaded) return;
            StoryTreeRuntime.SyncFromLiveSave();

            if (_root != null && !_root.isDisposed)
            {
                _root.visible = true;
                GRoot.inst.SetChildIndex(_root, GRoot.inst.numChildren - 1);
                RefreshAll();
                return;
            }

            _uiFont = DetectUiFont();
            BuildRootUi();

            if (!string.IsNullOrEmpty(StoryTreeRuntime.CurrentNodeId) &&
                StoryGraphStore.ById.TryGetValue(StoryTreeRuntime.CurrentNodeId, out var cur))
            {
                _activeRoute = cur.Route;
                _activeSubGroup = cur.SubGroup;
                _selectedNode = cur;
            }
            else
            {
                _activeRoute = "overview";
                _activeSubGroup = "";
                _selectedNode = StoryGraphStore.Graph.Nodes.FirstOrDefault();
            }

            RefreshAll();
            if (_activeRoute != "overview" && ActiveSubNodes.Count > 0)
            {
                FitAndCenterTopology();
            }
        }

        internal static void Close()
        {
            LastClosedFrame = Time.frameCount;
            if (_root != null && !_root.isDisposed)
            {
                _root.visible = false;
            }
        }

        internal static void Dispose()
        {
            if (_root != null && !_root.isDisposed)
            {
                _root.RemoveFromParent();
                _root.Dispose();
            }
            _root = null;
            _minimapPosInitialized = false;
        }

        internal static void RefreshIfOpen()
        {
            if (IsOpen) RefreshAll();
        }

        private static void BuildRootUi()
        {
            float sw = Mathf.Max(1280f, GRoot.inst.width);
            float sh = Mathf.Max(720f, GRoot.inst.height);
            _uiScale = Mathf.Clamp(Mathf.Min(sw / 1920f, sh / 1080f), 0.72f, 1.20f);

            _minimapW = Sc(256f);
            _minimapFullH = Sc(208f);
            _minimapHeaderH = Sc(36f);

            _root = new GComponent { name = "L1nkO_StoryTreeOverlay" };
            _root.SetSize(sw, sh);
            _root.SetXY(0f, 0f);
            _root.AddRelation(GRoot.inst, RelationType.Size);

            var bg = MakeRect(sw, sh, ColBackdrop, Color.clear, 0);
            bg.AddRelation(_root, RelationType.Size);
            _root.AddChild(bg);

            float pad = Sc(14f);
            float fw = sw - pad * 2f;
            float fh = sh - pad * 2f;
            var frame = new GComponent { x = pad, y = pad };
            frame.SetSize(fw, fh);
            frame.AddChild(MakeRect(fw, fh, ColCream, ColBorder, 3));
            _root.AddChild(frame);

            // 1. Top Header Bar (68px @1080p, 27px title, 20px progress, 18px buttons)
            float headerH = Sc(68f);
            var header = new GComponent { x = 3f, y = 3f };
            header.SetSize(fw - 6f, headerH);
            header.AddChild(MakeRect(fw - 6f, headerH, ColSlate, ColBorder, 0));
            frame.AddChild(header);

            var titleBadge = MakeRect(Sc(10f), Sc(34f), ColOrange, Color.clear, 0);
            titleBadge.SetXY(Sc(16f), (headerH - Sc(34f)) * 0.5f);
            header.AddChild(titleBadge);

            _headerTitle = MakeLabel(Sc(36f), Sc(12f), Sc(430f), Sc(44f), Fs(27), ColLightText, AlignType.Left, true);
            header.AddChild(_headerTitle);

            _headerProgress = MakeLabel(Sc(474f), Sc(18f), Sc(340f), Sc(34f), Fs(20), ColAmber, AlignType.Left, true);
            header.AddChild(_headerProgress);

            float btnH = Sc(44f);
            float btnY = (headerH - btnH) * 0.5f;
            float rightCursor = fw - Sc(18f);

            float closeW = Sc(50f);
            _btnCloseTop = MakeButton("×", closeW, btnH, ColCrimson, ColLightText, Fs(26), Close);
            rightCursor -= closeW;
            _btnCloseTop.SetXY(rightCursor, btnY);
            header.AddChild(_btnCloseTop);

            rightCursor -= Sc(12f);
            float forceW = Sc(208f);
            _btnForceJump = MakeButton("", forceW, btnH, ColSlateLight, ColLightText, Fs(18), () =>
            {
                _allowForceJump = !_allowForceJump;
                RefreshHeader();
                RefreshDetailCard();
            });
            rightCursor -= forceW;
            _btnForceJump.SetXY(rightCursor, btnY);
            header.AddChild(_btnForceJump);

            rightCursor -= Sc(10f);
            float spoilerW = Sc(196f);
            _btnSpoiler = MakeButton("", spoilerW, btnH, ColSlateLight, ColLightText, Fs(18), () =>
            {
                _spoilerMask = !_spoilerMask;
                RefreshAll();
            });
            rightCursor -= spoilerW;
            _btnSpoiler.SetXY(rightCursor, btnY);
            header.AddChild(_btnSpoiler);

            rightCursor -= Sc(10f);
            float locateW = Sc(146f);
            _btnLocate = MakeButton("", locateW, btnH, ColOrange, ColLightText, Fs(18), LocateCurrentNode);
            rightCursor -= locateW;
            _btnLocate.SetXY(rightCursor, btnY);
            header.AddChild(_btnLocate);

            // Body 3-Pane Dimensions
            float bodyY = headerH + Sc(10f);
            float bodyH = fh - bodyY - Sc(10f);
            float gap = Sc(12f);
            float innerX = Sc(10f);
            float innerW = fw - Sc(20f);

            float leftW = Mathf.Clamp(innerW * 0.246f, Sc(350f), Sc(472f));
            float rightW = Mathf.Clamp(innerW * 0.204f, Sc(286f), Sc(394f));
            float centerW = innerW - leftW - rightW - gap * 2f;

            BuildLeftCard(frame, innerX, bodyY, leftW, bodyH);
            BuildCenterPane(frame, innerX + leftW + gap, bodyY, centerW, bodyH);
            BuildRightSidebar(frame, innerX + leftW + gap + centerW + gap, bodyY, rightW, bodyH);

            GRoot.inst.AddChild(_root);
        }

        private static void BuildLeftCard(GComponent parent, float x, float y, float w, float h)
        {
            _leftCard = new GComponent { x = x, y = y };
            _leftCard.SetSize(w, h);
            _leftCard.AddChild(MakeRect(w, h, ColCreamDark, ColBorder, 2));
            parent.AddChild(_leftCard);

            float pad = Sc(12f);
            float cw = w - pad * 2f;
            float cy = Sc(12f);

            // Node Title Pill (66px @1080p: 22px title + 15px meta)
            float pillH = Sc(66f);
            var titlePill = MakeRect(cw, pillH, ColCream, ColBorder, 2);
            titlePill.SetXY(pad, cy);
            _leftCard.AddChild(titlePill);

            _detailTitle = MakeLabel(pad + Sc(12f), cy + Sc(6f), cw - Sc(24f), Sc(30f), Fs(22), ColDarkText, AlignType.Left, true);
            _leftCard.AddChild(_detailTitle);

            _detailMeta = MakeLabel(pad + Sc(12f), cy + Sc(38f), cw - Sc(24f), Sc(22f), Fs(15), new Color(0.34f, 0.37f, 0.42f, 1f), AlignType.Left, true);
            _leftCard.AddChild(_detailMeta);
            cy += pillH + Sc(10f);

            // Aspect-Correct Portrait Stage Frame
            float previewH = Mathf.Clamp(h * 0.25f, Sc(178f), Sc(240f));
            _detailPortraitBox = new GComponent { x = pad, y = cy };
            _detailPortraitBox.SetSize(cw, previewH);
            _detailPortraitBox.AddChild(MakeRect(cw, previewH, ColSlate, ColBorder, 2));
            ClipComponent(_detailPortraitBox);

            var mat = MakeRect(cw - Sc(12f), previewH - Sc(12f), new Color(0.11f, 0.13f, 0.16f, 1f), new Color(0.24f, 0.27f, 0.32f, 1f), 1);
            mat.SetXY(Sc(6f), Sc(6f));
            _detailPortraitBox.AddChild(mat);

            var topAccent = MakeRect(cw - 4f, Sc(4f), ColOrange, Color.clear, 0);
            topAccent.SetXY(2f, 2f);
            _detailPortraitBox.AddChild(topAccent);

            _detailPortraitImg = new GImage();
            _detailPortraitImg.fillMethod = FillMethod.None;
            _detailPortraitBox.AddChild(_detailPortraitImg);

            _detailPortraitFallback = MakeLabel(Sc(14f), previewH * 0.35f, cw - Sc(28f), Sc(54f), Fs(22), ColCream, AlignType.Center, false);
            _detailPortraitBox.AddChild(_detailPortraitFallback);

            float capH = Sc(28f);
            var capBg = MakeRect(cw - Sc(12f), capH, new Color(0.08f, 0.10f, 0.13f, 0.80f), Color.clear, 0);
            capBg.SetXY(Sc(6f), previewH - capH - Sc(6f));
            _detailPortraitBox.AddChild(capBg);

            _detailPortraitCaption = MakeLabel(Sc(14f), previewH - capH - Sc(6f), cw - Sc(28f), capH, Fs(16), ColCream, AlignType.Right, true);
            _detailPortraitBox.AddChild(_detailPortraitCaption);

            _leftCard.AddChild(_detailPortraitBox);
            cy += previewH + Sc(10f);

            // Dialogue Excerpt Box (20px @1080p, crisp lineSpacing=5)
            float jumpAreaH = Sc(92f);
            float remainingH = Mathf.Max(Sc(160f), h - cy - jumpAreaH - Sc(12f));
            float excerptH = Mathf.Clamp(remainingH * 0.34f, Sc(106f), Sc(178f));

            var excerptBg = MakeRect(cw, excerptH, ColCream, ColBorder, 2);
            excerptBg.SetXY(pad, cy);
            _leftCard.AddChild(excerptBg);

            _detailExcerpt = MakeLabel(pad + Sc(14f), cy + Sc(10f), cw - Sc(28f), excerptH - Sc(20f), Fs(20), ColDarkText, AlignType.Left, false);
            _detailExcerpt.verticalAlign = VertAlignType.Top;
            _detailExcerpt.autoSize = AutoSizeType.None;
            var exFmt = _detailExcerpt.textFormat;
            exFmt.lineSpacing = Mathf.Max(3, Mathf.RoundToInt(5 * _uiScale));
            _detailExcerpt.textFormat = exFmt;
            _leftCard.AddChild(_detailExcerpt);
            cy += excerptH + Sc(10f);

            // Branch Choices Section (generous height, 17px multi-line wrapped rows)
            float choicesH = Mathf.Max(Sc(96f), h - cy - jumpAreaH - Sc(12f));
            var choicesFrame = MakeRect(cw, choicesH, ColCream, ColBorder, 2);
            choicesFrame.SetXY(pad, cy);
            _leftCard.AddChild(choicesFrame);

            _choicesContainer = new GComponent { x = pad + Sc(4f), y = cy + Sc(4f) };
            _choicesContainer.SetSize(cw - Sc(8f), choicesH - Sc(8f));
            ClipComponent(_choicesContainer);
            _choicesInner = new GComponent();
            _choicesContainer.AddChild(_choicesInner);
            _leftCard.AddChild(_choicesContainer);

            // Bottom Snapshot Hint & Dual CTA (Primary: Independent Save-Safe Viewer, Optional Secondary: Snapshot Rewind)
            float jumpY = h - jumpAreaH;
            _detailSnapHint = MakeLabel(pad, jumpY, cw, Sc(24f), Fs(15), ColDarkText, AlignType.Center, true);
            _leftCard.AddChild(_detailSnapHint);

            _btnJump = MakeButton("", cw, Sc(56f), ColOrange, ColLightText, Fs(21), OnBrowseSceneClicked);
            _btnJump.SetXY(pad, jumpY + Sc(28f));
            _leftCard.AddChild(_btnJump);

            _btnRewind = MakeButton("", Sc(128f), Sc(56f), ColTeal, ColLightText, Fs(17), OnRewindSnapshotClicked);
            _btnRewind.SetXY(pad + cw - Sc(128f), jumpY + Sc(28f));
            _btnRewind.visible = false;
            _leftCard.AddChild(_btnRewind);
        }

        private static void BuildCenterPane(GComponent parent, float x, float y, float w, float h)
        {
            _centerPane = new GComponent { x = x, y = y };
            _centerPane.SetSize(w, h);
            _centerPane.AddChild(MakeRect(w, h, ColCanvasBg, ColBorder, 2));
            parent.AddChild(_centerPane);

            // Sub-group / character switcher bar (70px @1080p: portrait thumbnail + name + progress badge)
            float barH = Sc(70f);
            var barBg = MakeRect(w - 4f, barH, ColSlate, ColBorder, 0);
            barBg.SetXY(2f, 2f);
            _centerPane.AddChild(barBg);

            float scrollBtnW = Sc(40f);
            float scrollBtnH = Sc(50f);
            float scrollBtnY = (barH - scrollBtnH) * 0.5f + 2f;

            _btnSubLeft = MakeButton("◀", scrollBtnW, scrollBtnH, ColSlateLight, ColLightText, Fs(18), () => ScrollSubBar(-Sc(320f)));
            _btnSubLeft.SetXY(w - scrollBtnW * 2f - Sc(14f), scrollBtnY);
            _centerPane.AddChild(_btnSubLeft);

            _btnSubRight = MakeButton("▶", scrollBtnW, scrollBtnH, ColSlateLight, ColLightText, Fs(18), () => ScrollSubBar(Sc(320f)));
            _btnSubRight.SetXY(w - scrollBtnW - Sc(8f), scrollBtnY);
            _centerPane.AddChild(_btnSubRight);

            _subGroupBar = new GComponent { x = Sc(10f), y = Sc(7f) };
            _subGroupBar.SetSize(w - scrollBtnW * 2f - Sc(32f), barH - Sc(10f));
            ClipComponent(_subGroupBar);
            _subGroupInner = new GComponent();
            _subGroupBar.AddChild(_subGroupInner);
            _centerPane.AddChild(_subGroupBar);

            float navW = Sc(40f);
            float vpY = barH + 4f;
            float vpW = w - navW - 6f;
            float vpH = h - vpY - 4f;

            _viewportClip = new GComponent { x = 2f, y = vpY };
            _viewportClip.SetSize(vpW, vpH);
            ClipComponent(_viewportClip);
            _centerPane.AddChild(_viewportClip);

            var hitBg = MakeRect(vpW, vpH, ColCanvasBg, Color.clear, 0);
            _viewportClip.AddChild(hitBg);

            _graphLayer = new GComponent { x = 0f, y = 0f };
            _viewportClip.AddChild(_graphLayer);

            _overviewLayer = new GComponent { x = 0f, y = 0f };
            _overviewLayer.SetSize(vpW, vpH);
            ClipComponent(_overviewLayer);
            _overviewInner = new GComponent();
            _overviewLayer.AddChild(_overviewInner);
            _viewportClip.AddChild(_overviewLayer);

            // Floating Freely-Draggable Mini-Map INSIDE the Flowchart Viewport
            BuildFloatingMinimap(_viewportClip, vpW, vpH);

            _viewportClip.onTouchBegin.Add(ctx =>
            {
                if (_activeRoute == "overview" || _isDraggingMinimap) return;
                _isDragging = true;
                _dragStartMouse = Stage.inst.touchPosition;
                _dragStartPan = _pan;
                ctx.CaptureTouch();
            });
            _viewportClip.onTouchMove.Add(_ =>
            {
                if (!_isDragging || _isDraggingMinimap || _activeRoute == "overview") return;
                var delta = Stage.inst.touchPosition - _dragStartMouse;
                _pan = _dragStartPan + delta;
                ApplyPanZoom();
            });
            _viewportClip.onTouchEnd.Add(_ => { _isDragging = false; });

            Stage.inst.onMouseWheel.Add(OnStageMouseWheel);

            // Right-edge Yuzusoft Vertical Navigation Track
            float navX = w - navW - 2f;
            var navBg = MakeRect(navW, vpH, ColSlate, ColBorder, 1);
            navBg.SetXY(navX, vpY);
            _centerPane.AddChild(navBg);

            float nbW = navW - Sc(6f);
            float nbH = Sc(32f);
            float nbX = navX + Sc(3f);

            var btnTop = MakeButton("▲", nbW, nbH, ColSlateLight, ColLightText, Fs(14), () => { _pan.y = 20f; ApplyPanZoom(); });
            btnTop.SetXY(nbX, vpY + Sc(6f));
            _centerPane.AddChild(btnTop);

            var btnUp = MakeButton("△", nbW, nbH, ColSlateLight, ColLightText, Fs(14), () => { _pan.y += 200f; ApplyPanZoom(); });
            btnUp.SetXY(nbX, vpY + Sc(42f));
            _centerPane.AddChild(btnUp);

            var btnCenter = MakeButton("◎", nbW, nbH, ColOrange, ColLightText, Fs(16), FitAndCenterTopology);
            btnCenter.SetXY(nbX, vpY + Sc(80f));
            _centerPane.AddChild(btnCenter);

            var btnDown = MakeButton("▽", nbW, nbH, ColSlateLight, ColLightText, Fs(14), () => { _pan.y -= 200f; ApplyPanZoom(); });
            btnDown.SetXY(nbX, vpY + vpH - Sc(76f));
            _centerPane.AddChild(btnDown);

            var btnBottom = MakeButton("▼", nbW, nbH, ColSlateLight, ColLightText, Fs(14), () =>
            {
                _pan.y = -Mathf.Max(0f, _graphContentH * _zoom - _viewportClip.height + 40f);
                ApplyPanZoom();
            });
            btnBottom.SetXY(nbX, vpY + vpH - Sc(40f));
            _centerPane.AddChild(btnBottom);

            _scrollTrackY = vpY + Sc(120f);
            _scrollTrackH = Mathf.Max(Sc(60f), vpH - Sc(206f));
            var trackLine = MakeRect(Sc(4f), _scrollTrackH, ColBorder, Color.clear, 0);
            trackLine.SetXY(navX + (navW - Sc(4f)) * 0.5f, _scrollTrackY);
            _centerPane.AddChild(trackLine);

            _scrollThumb = MakeRect(Sc(16f), Sc(32f), ColOrange, ColBorder, 1);
            _scrollThumb.SetXY(navX + (navW - Sc(16f)) * 0.5f, _scrollTrackY);
            _centerPane.AddChild(_scrollThumb);
        }

        private static void BuildFloatingMinimap(GComponent parentViewport, float vpW, float vpH)
        {
            if (!_minimapPosInitialized)
            {
                _minimapPos = new Vector2(Mathf.Max(10f, vpW - _minimapW - Sc(14f)), Sc(14f));
                _minimapPosInitialized = true;
            }

            _minimapBox = new GComponent { x = _minimapPos.x, y = _minimapPos.y };
            _minimapBox.SetSize(_minimapW, _minimapCollapsed ? _minimapHeaderH : _minimapFullH);

            _minimapBodyBg = MakeRect(_minimapW, _minimapFullH, ColSlateAlpha, ColOrange, 2);
            _minimapBox.AddChild(_minimapBodyBg);

            _minimapHeader = new GComponent { x = 0f, y = 0f };
            _minimapHeader.SetSize(_minimapW, _minimapHeaderH);
            _minimapHeader.AddChild(MakeRect(_minimapW, _minimapHeaderH, ColSlate, ColOrange, 2));

            var mmTitle = MakeLabel(Sc(10f), Sc(4f), _minimapW - Sc(50f), _minimapHeaderH - Sc(8f), Fs(16), ColAmber, AlignType.Left, true);
            mmTitle.name = "mm_title";
            _minimapHeader.AddChild(mmTitle);

            float colBtnW = Sc(30f);
            float colBtnH = Sc(26f);
            _btnMinimapCollapse = MakeButton(_minimapCollapsed ? "+" : "-", colBtnW, colBtnH, ColSlateLight, ColLightText, Fs(18), ToggleMinimapCollapse);
            _btnMinimapCollapse.SetXY(_minimapW - colBtnW - Sc(5f), (_minimapHeaderH - colBtnH) * 0.5f);
            _btnMinimapCollapse.onTouchBegin.Add(ctx => ctx.StopPropagation());
            _minimapHeader.AddChild(_btnMinimapCollapse);

            _minimapHeader.onTouchBegin.Add(ctx =>
            {
                ctx.StopPropagation();
                _isDraggingMinimap = true;
                _mmDragStartMouse = Stage.inst.touchPosition;
                _mmDragStartPos = new Vector2(_minimapBox.x, _minimapBox.y);
                ctx.CaptureTouch();
            });
            _minimapHeader.onTouchMove.Add(ctx =>
            {
                if (!_isDraggingMinimap) return;
                ctx.StopPropagation();
                var delta = Stage.inst.touchPosition - _mmDragStartMouse;
                float curH = _minimapCollapsed ? _minimapHeaderH : _minimapFullH;
                float nx = Mathf.Clamp(_mmDragStartPos.x + delta.x, 6f, Mathf.Max(6f, _viewportClip.width - _minimapW - 6f));
                float ny = Mathf.Clamp(_mmDragStartPos.y + delta.y, 6f, Mathf.Max(6f, _viewportClip.height - curH - 6f));
                _minimapBox.SetXY(nx, ny);
                _minimapPos = new Vector2(nx, ny);
            });
            _minimapHeader.onTouchEnd.Add(ctx =>
            {
                ctx.StopPropagation();
                _isDraggingMinimap = false;
            });

            _minimapBox.AddChild(_minimapHeader);

            _minimapDotsLayer = new GComponent { x = Sc(6f), y = _minimapHeaderH + Sc(4f) };
            _minimapDotsLayer.SetSize(_minimapW - Sc(12f), _minimapFullH - _minimapHeaderH - Sc(10f));
            ClipComponent(_minimapDotsLayer);
            _minimapBox.AddChild(_minimapDotsLayer);

            var dotsHit = MakeRect(_minimapDotsLayer.width, _minimapDotsLayer.height, new Color(0f, 0f, 0f, 0.01f), Color.clear, 0);
            dotsHit.name = "mm_hit";
            _minimapDotsLayer.AddChild(dotsHit);

            _minimapViewportRect = MakeRect(40f, 30f, new Color(ColOrange.r, ColOrange.g, ColOrange.b, 0.24f), ColOrangeBright, 1);
            _minimapDotsLayer.AddChild(_minimapViewportRect);

            _minimapDotsLayer.onTouchBegin.Add(ctx =>
            {
                ctx.StopPropagation();
                ctx.CaptureTouch();
                OnMinimapClick(ctx);
            });
            _minimapDotsLayer.onTouchMove.Add(ctx =>
            {
                ctx.StopPropagation();
                OnMinimapClick(ctx);
            });

            ApplyMinimapCollapseVisual();
            parentViewport.AddChild(_minimapBox);
        }

        private static void ToggleMinimapCollapse()
        {
            _minimapCollapsed = !_minimapCollapsed;
            ApplyMinimapCollapseVisual();
        }

        private static void ApplyMinimapCollapseVisual()
        {
            if (_minimapBox == null) return;
            float curH = _minimapCollapsed ? _minimapHeaderH : _minimapFullH;
            _minimapBox.SetSize(_minimapW, curH);
            if (_minimapBodyBg != null) _minimapBodyBg.visible = !_minimapCollapsed;
            if (_minimapDotsLayer != null) _minimapDotsLayer.visible = !_minimapCollapsed;
            SetButtonText(_btnMinimapCollapse, _minimapCollapsed ? "+" : "-");

            if (_viewportClip != null)
            {
                float nx = Mathf.Clamp(_minimapBox.x, 6f, Mathf.Max(6f, _viewportClip.width - _minimapW - 6f));
                float ny = Mathf.Clamp(_minimapBox.y, 6f, Mathf.Max(6f, _viewportClip.height - curH - 6f));
                _minimapBox.SetXY(nx, ny);
                _minimapPos = new Vector2(nx, ny);
            }
        }

        private static void ScrollSubBar(float deltaX)
        {
            if (_subGroupBar == null || _subGroupInner == null) return;
            float maxScroll = Mathf.Max(0f, _subBarContentW - _subGroupBar.width);
            _subBarScrollX = Mathf.Clamp(_subBarScrollX + deltaX, 0f, maxScroll);
            _subGroupInner.x = -_subBarScrollX;
        }

        private static void BuildRightSidebar(GComponent parent, float x, float y, float w, float h)
        {
            _rightSidebar = new GComponent { x = x, y = y };
            _rightSidebar.SetSize(w, h);
            _rightSidebar.AddChild(MakeRect(w, h, ColCreamDark, ColBorder, 2));
            parent.AddChild(_rightSidebar);

            float pad = Sc(12f);
            float cw = w - pad * 2f;
            float returnH = Sc(56f);
            float tabsH = Mathf.Max(Sc(260f), h - returnH - Sc(34f));

            _routeTabsContainer = new GComponent { x = pad, y = Sc(12f) };
            _routeTabsContainer.SetSize(cw, tabsH);
            ClipComponent(_routeTabsContainer);
            _routeTabsInner = new GComponent();
            _routeTabsContainer.AddChild(_routeTabsInner);
            _rightSidebar.AddChild(_routeTabsContainer);

            _btnReturnBottom = MakeButton("", cw, returnH, ColSlate, ColLightText, Fs(22), Close);
            _btnReturnBottom.SetXY(pad, h - returnH - Sc(12f));
            _rightSidebar.AddChild(_btnReturnBottom);
        }

        private static void OnStageMouseWheel(EventContext ctx)
        {
            if (!IsOpen) return;
            float delta = ctx.inputEvent.mouseWheelDelta;
            if (Mathf.Approximately(delta, 0f)) return;
            var mouse = Stage.inst.touchPosition;

            if (IsMouseInside(_choicesContainer, mouse))
            {
                float maxScroll = Mathf.Max(0f, _choicesContentH - _choicesContainer.height);
                _choicesScrollY = Mathf.Clamp(_choicesScrollY + delta * Sc(48f), 0f, maxScroll);
                if (_choicesInner != null) _choicesInner.y = -_choicesScrollY;
                return;
            }
            if (IsMouseInside(_subGroupBar, mouse))
            {
                ScrollSubBar(delta * Sc(96f));
                return;
            }
            if (IsMouseInside(_routeTabsContainer, mouse))
            {
                float maxScroll = Mathf.Max(0f, _tabsContentH - _routeTabsContainer.height);
                _tabsScrollY = Mathf.Clamp(_tabsScrollY + delta * Sc(48f), 0f, maxScroll);
                if (_routeTabsInner != null) _routeTabsInner.y = -_tabsScrollY;
                return;
            }
            if (_activeRoute == "overview" && IsMouseInside(_overviewLayer, mouse))
            {
                float maxScroll = Mathf.Max(0f, _overviewContentH - _overviewLayer.height);
                _overviewScrollY = Mathf.Clamp(_overviewScrollY + delta * Sc(60f), 0f, maxScroll);
                if (_overviewInner != null) _overviewInner.y = -_overviewScrollY;
                return;
            }
            if (_activeRoute == "overview" || _viewportClip == null) return;
            if (IsMouseInside(_minimapBox, mouse)) return;

            var pos = _viewportClip.GlobalToLocal(mouse);
            if (pos.x < 0f || pos.y < 0f || pos.x > _viewportClip.width || pos.y > _viewportClip.height) return;

            float oldZoom = _zoom;
            _zoom = Mathf.Clamp(_zoom - delta * 0.08f, 0.45f, 1.45f);
            if (Mathf.Approximately(oldZoom, _zoom)) return;

            Vector2 graphPt = (pos - _pan) / oldZoom;
            _pan = pos - graphPt * _zoom;
            ApplyPanZoom();
        }

        private static bool IsMouseInside(GComponent comp, Vector2 stagePos)
        {
            if (comp == null || !comp.visible) return false;
            var local = comp.GlobalToLocal(stagePos);
            return local.x >= 0f && local.y >= 0f && local.x <= comp.width && local.y <= comp.height;
        }

        private static void OnMinimapClick(EventContext ctx)
        {
            if (_activeRoute == "overview" || _minimapDotsLayer == null || _viewportClip == null) return;
            var local = _minimapDotsLayer.GlobalToLocal(Stage.inst.touchPosition);
            float targetGraphX = (local.x - _mmOffX) / Mathf.Max(0.001f, _mmScale);
            float targetGraphY = (local.y - _mmOffY) / Mathf.Max(0.001f, _mmScale);
            _pan.x = _viewportClip.width * 0.5f - targetGraphX * _zoom;
            _pan.y = _viewportClip.height * 0.5f - targetGraphY * _zoom;
            ApplyPanZoom();
        }

        private static void RefreshAll()
        {
            if (_root == null || _root.isDisposed || !StoryGraphStore.IsLoaded) return;
            StoryTreeRuntime.SyncFromLiveSave();

            // Enforce spoiler-mask visibility on active route & sub-group
            if (_activeRoute != "overview")
            {
                var visibleRoutes = StoryTreeRuntime.GetVisibleRoutes(_spoilerMask);
                var activeRInfo = visibleRoutes.FirstOrDefault(r => r.Id == _activeRoute);
                if (activeRInfo == null)
                {
                    _activeRoute = "overview";
                    _activeSubGroup = "";
                }
                else
                {
                    var visSgs = StoryTreeRuntime.GetVisibleSubGroups(activeRInfo, _spoilerMask);
                    if (visSgs.Count == 0)
                    {
                        _activeRoute = "overview";
                        _activeSubGroup = "";
                    }
                    else if (!visSgs.Any(s => s.Id == _activeSubGroup))
                    {
                        _activeSubGroup = visSgs[0].Id;
                    }
                }
            }

            RefreshHeader();
            RefreshRouteTabs();
            RefreshSubGroupBar();
            RefreshCenterContent();
            RefreshDetailCard();
        }

        private static List<StoryNodeData> CollectVisibleNodesForRoute(StoryRouteInfo route)
        {
            var list = new List<StoryNodeData>();
            if (route == null) return list;
            foreach (var sg in StoryTreeRuntime.GetVisibleSubGroups(route, _spoilerMask))
            {
                if (StoryGraphStore.ByRouteSubGroup.TryGetValue(route.Id + "|" + sg.Id, out var sgNodes) && sgNodes != null)
                {
                    list.AddRange(sgNodes);
                }
            }
            return list;
        }

        private static List<StoryNodeData> CollectAllVisibleNodes()
        {
            var list = new List<StoryNodeData>();
            foreach (var r in StoryTreeRuntime.GetVisibleRoutes(_spoilerMask))
            {
                list.AddRange(CollectVisibleNodesForRoute(r));
            }
            return list;
        }

        private static void RefreshHeader()
        {
            _headerTitle.text = StoryTreeLocalization.Get("window_title");
            var scopeNodes = _spoilerMask ? CollectAllVisibleNodes() : StoryGraphStore.Graph.Nodes;
            int total = scopeNodes.Count;
            int visited = StoryTreeRuntime.CountVisitedIn(scopeNodes, currentSaveOnly: _spoilerMask);
            int pct = total > 0 ? Mathf.RoundToInt(visited * 100f / total) : 0;
            _headerProgress.text = string.Format(StoryTreeLocalization.Get("progress"), visited, total, pct);

            SetButtonText(_btnSpoiler, StoryTreeLocalization.Get(_spoilerMask ? "spoiler_on" : "spoiler_off"));
            SetButtonBg(_btnSpoiler, _spoilerMask ? ColSlateLight : ColAmber);

            SetButtonText(_btnForceJump, StoryTreeLocalization.Get(_allowForceJump ? "force_on" : "force_off"));
            SetButtonBg(_btnForceJump, _allowForceJump ? ColCrimson : ColSlateLight);

            SetButtonText(_btnLocate, StoryTreeLocalization.Get("locate_current"));
            SetButtonText(_btnReturnBottom, "↩ " + StoryTreeLocalization.Get("return_btn"));
            if (_minimapHeader?.GetChild("mm_title") is GTextField mmTitle)
            {
                mmTitle.text = "⠿ ★ " + StoryTreeLocalization.Get("minimap");
            }
        }

        private static void RefreshRouteTabs()
        {
            _routeTabsInner.RemoveChildren(0, -1, true);
            float w = _routeTabsContainer.width - 2f;
            float y = Sc(2f);
            float btnH = Sc(78f);
            float gap = Sc(9f);

            var visibleRoutes = StoryTreeRuntime.GetVisibleRoutes(_spoilerMask);
            var scopeAll = _spoilerMask ? CollectAllVisibleNodes() : StoryGraphStore.Graph.Nodes;

            // Overview button (66px @1080p)
            AddRouteTab("overview", StoryTreeLocalization.RouteName("overview"), "",
                StoryTreeRuntime.CountVisitedIn(scopeAll, currentSaveOnly: _spoilerMask),
                scopeAll.Count, ColOrange, w, Sc(66f), ref y, gap);

            // Section 1: Main Story & Core Cast (only appeared routes when spoiler mask is ON)
            var mainRoutes = visibleRoutes.Where(rt => rt.Tier == "main").ToList();
            if (mainRoutes.Count > 0)
            {
                y += Sc(6f);
                AddSidebarSectionHeader(StoryTreeLocalization.Get("tier_main"), w, ref y);
                foreach (var r in mainRoutes)
                {
                    var rnodes = CollectVisibleNodesForRoute(r);
                    int v = StoryTreeRuntime.CountVisitedIn(rnodes, currentSaveOnly: _spoilerMask);
                    AddRouteTab(r.Id, StoryTreeLocalization.RouteName(r.Id), r.IconChar, v, rnodes.Count, RouteAccentColor(r.Id), w, btnH, ref y, gap);
                }
            }

            // Section 2: Featured & Minor Cast (only appeared routes when spoiler mask is ON)
            var sideRoutes = visibleRoutes.Where(rt => rt.Tier != "main").ToList();
            if (sideRoutes.Count > 0)
            {
                y += Sc(10f);
                AddSidebarSectionHeader(StoryTreeLocalization.Get("tier_side"), w, ref y);
                foreach (var r in sideRoutes)
                {
                    var rnodes = CollectVisibleNodesForRoute(r);
                    int v = StoryTreeRuntime.CountVisitedIn(rnodes, currentSaveOnly: _spoilerMask);
                    // Pick first appeared character's portrait for side routes when spoiler mask is ON
                    string badgeChar = r.IconChar;
                    if (_spoilerMask)
                    {
                        var firstVisSg = StoryTreeRuntime.GetVisibleSubGroups(r, true).FirstOrDefault();
                        if (firstVisSg != null && !string.IsNullOrEmpty(firstVisSg.Character))
                            badgeChar = firstVisSg.Character;
                    }
                    AddRouteTab(r.Id, StoryTreeLocalization.RouteName(r.Id), badgeChar, v, rnodes.Count, RouteAccentColor(r.Id), w, btnH, ref y, gap);
                }
            }

            _tabsContentH = y + Sc(6f);
            _tabsScrollY = Mathf.Clamp(_tabsScrollY, 0f, Mathf.Max(0f, _tabsContentH - _routeTabsContainer.height));
            _routeTabsInner.y = -_tabsScrollY;
        }

        private static void AddSidebarSectionHeader(string text, float w, ref float y)
        {
            var lbl = MakeLabel(Sc(4f), y, w - Sc(8f), Sc(28f), Fs(17), new Color(0.24f, 0.27f, 0.32f, 1f), AlignType.Left, true);
            lbl.text = text;
            _routeTabsInner.AddChild(lbl);
            y += Sc(32f);
        }

        private static void AddRouteTab(string routeId, string label, string iconChar, int visited, int total, Color accent, float w, float h, ref float y, float gap)
        {
            bool active = _activeRoute == routeId;
            var tab = new GComponent { x = 0f, y = y };
            tab.SetSize(w, h);
            tab.AddChild(MakeRect(w, h, active ? ColOrange : ColCream, ColBorder, 2));

            var strip = MakeRect(Sc(8f), h - 4f, active ? ColGoldRing : accent, Color.clear, 0);
            strip.SetXY(2f, 2f);
            tab.AddChild(strip);

            float rightPad = Sc(12f);
            if (!string.IsNullOrEmpty(iconChar))
            {
                Sprite sp = StoryTreeRuntime.ResolveCharacterPortrait(iconChar);
                if (sp != null && sp.texture != null)
                {
                    float badgeSize = h - Sc(14f);
                    float bx = w - badgeSize - Sc(8f);
                    var badgeBg = MakeRect(badgeSize, badgeSize, ColSlate, ColBorder, 1);
                    badgeBg.SetXY(bx, Sc(7f));
                    tab.AddChild(badgeBg);

                    var img = new GImage();
                    ApplyPortraitAspectFit(img, sp, bx + Sc(3f), Sc(10f), badgeSize - Sc(6f), badgeSize - Sc(6f));
                    tab.AddChild(img);
                    rightPad = badgeSize + Sc(18f);
                }
            }

            string prefix = active ? "▶ " : "";
            float textW = Mathf.Max(Sc(90f), w - rightPad - Sc(22f));
            var tf = MakeLabel(Sc(18f), Sc(9f), textW, Sc(32f), Fs(21), active ? ColLightText : ColDarkText, AlignType.Left, true);
            tf.text = prefix + label;
            tab.AddChild(tf);

            int pct = total > 0 ? Mathf.RoundToInt(visited * 100f / total) : 0;
            var cnt = MakeLabel(Sc(18f), h - Sc(30f), textW, Sc(22f), Fs(16), active ? ColCream : new Color(0.34f, 0.37f, 0.42f, 1f), AlignType.Left, true);
            cnt.text = $"{visited} / {total}  ({pct}%)";
            tab.AddChild(cnt);

            tab.onClick.Add(() => SelectRoute(routeId, null));
            _routeTabsInner.AddChild(tab);
            y += h + gap;
        }

        private static void SelectRoute(string routeId, string subGroupId)
        {
            _activeRoute = routeId;
            if (routeId == "overview")
            {
                _activeSubGroup = "";
            }
            else
            {
                var rInfo = StoryGraphStore.Graph.Routes.FirstOrDefault(r => r.Id == routeId);
                var visSgs = StoryTreeRuntime.GetVisibleSubGroups(rInfo, _spoilerMask);
                if (!string.IsNullOrEmpty(subGroupId) && visSgs.Any(s => s.Id == subGroupId))
                {
                    _activeSubGroup = subGroupId;
                }
                else
                {
                    _activeSubGroup = visSgs.FirstOrDefault()?.Id ?? "";
                }
            }
            _zoom = 1f;
            _pan = new Vector2(20f, 20f);
            RefreshRouteTabs();
            RefreshSubGroupBar();
            RefreshCenterContent();
            if (_activeRoute != "overview" && ActiveSubNodes.Count > 0)
            {
                if (_selectedNode == null || _selectedNode.Route != _activeRoute || _selectedNode.SubGroup != _activeSubGroup)
                {
                    _selectedNode = ActiveSubNodes.FirstOrDefault(StoryTreeRuntime.IsCurrentNode)
                                    ?? ActiveSubNodes.FirstOrDefault(n => !n.IsSideLeaf && n.Kind == "entry")
                                    ?? ActiveSubNodes.FirstOrDefault(n => !n.IsSideLeaf)
                                    ?? ActiveSubNodes[0];
                }
                FitAndCenterTopology();
                RefreshDetailCard();
            }
        }

        private static void RefreshSubGroupBar()
        {
            _subGroupInner.RemoveChildren(0, -1, true);
            _subBarScrollX = 0f;
            _subGroupInner.x = 0f;
            if (_activeRoute == "overview")
            {
                var tip = MakeLabel(Sc(8f), Sc(6f), _subGroupBar.width - Sc(16f), Sc(34f), Fs(18), ColCream, AlignType.Left, true);
                tip.text = StoryTreeLocalization.Get("overview_tip");
                _subGroupInner.AddChild(tip);
                _subBarContentW = _subGroupBar.width;
                if (_btnSubLeft != null) _btnSubLeft.visible = false;
                if (_btnSubRight != null) _btnSubRight.visible = false;
                return;
            }

            var rInfo = StoryGraphStore.Graph.Routes.FirstOrDefault(r => r.Id == _activeRoute);
            if (rInfo == null) return;

            var visSubGroups = StoryTreeRuntime.GetVisibleSubGroups(rInfo, _spoilerMask);
            float x = Sc(2f);
            float activePillStartX = -1f;
            float activePillEndX = -1f;
            float pillH = Sc(54f);
            int nameFs = Fs(18);
            int cntFs = Fs(14);
            float thumbSize = Sc(40f);
            Color routeAccent = RouteAccentColor(_activeRoute);

            foreach (var sg in visSubGroups)
            {
                bool active = sg.Id == _activeSubGroup;
                string key = _activeRoute + "|" + sg.Id;
                StoryGraphStore.ByRouteSubGroup.TryGetValue(key, out var sgNodes);
                int v = StoryTreeRuntime.CountVisitedIn(sgNodes, currentSaveOnly: _spoilerMask);
                bool hasProgress = v > 0;

                string display = StoryTreeRuntime.ResolveSubGroupDisplayName(sg.Id);
                string countText = $"{v}/{sg.Count}";
                string charTech = !string.IsNullOrEmpty(sg.Character) ? sg.Character : sg.Id;
                Sprite sp = StoryTreeRuntime.ResolveCharacterPortrait(charTech);
                bool hasThumb = sp != null && sp.texture != null;

                float nameW = LocalizedText.EstimateTextWidth(display, nameFs);
                float cntW = LocalizedText.EstimateTextWidth(countText, cntFs);
                float contentTextW = Mathf.Max(nameW, cntW + Sc(12f));
                float leftPad = Sc(14f) + (hasThumb ? (thumbSize + Sc(10f)) : 0f);
                float pillW = Mathf.Clamp(leftPad + contentTextW + Sc(22f), hasThumb ? Sc(152f) : Sc(124f), Sc(320f));

                Color bgCol = active
                    ? ColOrange
                    : (hasProgress ? new Color(0.245f, 0.285f, 0.355f, 1f) : new Color(0.145f, 0.172f, 0.218f, 1f));
                Color borderCol = active
                    ? ColGoldRing
                    : (hasProgress ? new Color(0.50f, 0.58f, 0.70f, 1f) : new Color(0.30f, 0.35f, 0.43f, 1f));
                Color stripCol = active ? ColGoldRing : (hasProgress ? ColTeal : routeAccent);
                Color nameCol = active ? ColLightText : (hasProgress ? ColLightText : new Color(0.74f, 0.78f, 0.84f, 1f));
                Color cntCol = active ? ColCream : (hasProgress ? ColAmber : ColMutedText);

                var pill = new GComponent { x = x, y = Sc(1f) };
                pill.SetSize(pillW, pillH);
                pill.AddChild(MakeRect(pillW, pillH, bgCol, borderCol, active ? 2 : 1));

                var strip = MakeRect(Sc(5f), pillH - 4f, stripCol, Color.clear, 0);
                strip.SetXY(2f, 2f);
                pill.AddChild(strip);

                if (hasThumb)
                {
                    float tx = Sc(11f);
                    float ty = (pillH - thumbSize) * 0.5f;
                    var thumbBg = MakeRect(thumbSize, thumbSize, ColSlate, active ? ColGoldRing : ColBorder, 1);
                    thumbBg.SetXY(tx, ty);
                    pill.AddChild(thumbBg);

                    var thumbImg = new GImage();
                    ApplyPortraitAspectFit(thumbImg, sp, tx + Sc(2f), ty + Sc(2f), thumbSize - Sc(4f), thumbSize - Sc(4f));
                    pill.AddChild(thumbImg);
                }

                float textW = Mathf.Max(Sc(60f), pillW - leftPad - Sc(10f));
                var nameTf = MakeLabel(leftPad, Sc(5f), textW, Sc(24f), nameFs, nameCol, AlignType.Left, true);
                nameTf.text = display;
                pill.AddChild(nameTf);

                var cntTf = MakeLabel(leftPad, pillH - Sc(22f), textW, Sc(18f), cntFs, cntCol, AlignType.Left, true);
                cntTf.text = countText;
                pill.AddChild(cntTf);

                string targetSg = sg.Id;
                pill.onRollOver.Add(() => { pill.alpha = 0.90f; });
                pill.onRollOut.Add(() => { pill.alpha = 1f; });
                pill.onClick.Add(() => SelectRoute(_activeRoute, targetSg));

                _subGroupInner.AddChild(pill);
                if (active)
                {
                    activePillStartX = x;
                    activePillEndX = x + pillW;
                }
                x += pillW + Sc(10f);
            }
            _subBarContentW = x + Sc(14f);
            bool overflow = _subBarContentW > _subGroupBar.width;
            if (_btnSubLeft != null) _btnSubLeft.visible = overflow;
            if (_btnSubRight != null) _btnSubRight.visible = overflow;
            if (overflow && activePillEndX > _subGroupBar.width)
            {
                float maxScroll = Mathf.Max(0f, _subBarContentW - _subGroupBar.width);
                _subBarScrollX = Mathf.Clamp(activePillStartX - Sc(24f), 0f, maxScroll);
                _subGroupInner.x = -_subBarScrollX;
            }
        }

        private static void RefreshCenterContent()
        {
            _graphLayer.RemoveChildren(0, -1, true);
            _overviewInner.RemoveChildren(0, -1, true);
            ActiveNodeCenters.Clear();
            ActiveSubNodes.Clear();

            if (_activeRoute == "overview")
            {
                _graphLayer.visible = false;
                _overviewLayer.visible = true;
                if (_minimapBox != null) _minimapBox.visible = false;
                BuildOverviewCards();
                RefreshMinimap();
                return;
            }

            _graphLayer.visible = true;
            _overviewLayer.visible = false;
            if (_minimapBox != null)
            {
                _minimapBox.visible = true;
                _viewportClip.SetChildIndex(_minimapBox, _viewportClip.numChildren - 1);
            }

            string key = _activeRoute + "|" + _activeSubGroup;
            if (!StoryGraphStore.ByRouteSubGroup.TryGetValue(key, out var nodes) || nodes == null || nodes.Count == 0)
            {
                RefreshMinimap();
                return;
            }

            ActiveSubNodes.AddRange(nodes);

            StorySubGroupLayout layout = null;
            StoryGraphStore.Graph.Layouts?.TryGetValue(key, out layout);

            _graphContentW = Mathf.Max(_viewportClip.width, layout != null ? layout.Width : 800f);
            _graphContentH = Mathf.Max(_viewportClip.height, layout != null ? layout.Height : 600f);

            float offsetX = layout != null && layout.Width < _viewportClip.width
                ? (_viewportClip.width - layout.Width) * 0.5f
                : 0f;

            _topoMinX = float.MaxValue;
            _topoMaxX = float.MinValue;
            _topoMinY = float.MaxValue;
            _topoMaxY = float.MinValue;
            foreach (var n in nodes)
            {
                float w = n.W > 1f ? n.W : (n.IsSideLeaf ? 212f : 236f);
                float h = n.H > 1f ? n.H : (n.IsSideLeaf ? 42f : 60f);
                float nx = offsetX + n.X;
                float ny = n.Y;
                ActiveNodeCenters[n.Id] = new Vector2(nx + w * 0.5f, ny + h * 0.5f);
                if (nx < _topoMinX) _topoMinX = nx;
                if (nx + w > _topoMaxX) _topoMaxX = nx + w;
                if (ny < _topoMinY) _topoMinY = ny;
                if (ny + h > _topoMaxY) _topoMaxY = ny + h;
            }
            if (_topoMinX > _topoMaxX)
            {
                _topoMinX = 0f; _topoMaxX = _graphContentW;
                _topoMinY = 0f; _topoMaxY = _graphContentH;
            }

            var edgeLayer = new GComponent();
            _graphLayer.AddChild(edgeLayer);

            if (layout?.RoutedEdges != null)
            {
                var normalEdges = new List<StoryRoutedEdge>();
                var hiEdges = new List<StoryRoutedEdge>();
                foreach (var e in layout.RoutedEdges)
                {
                    bool selectedTouch = _selectedNode != null && (_selectedNode.Id == e.From || _selectedNode.Id == e.To);
                    if (selectedTouch) hiEdges.Add(e);
                    else normalEdges.Add(e);
                }
                foreach (var e in normalEdges) DrawRoutedEdge(edgeLayer, e, offsetX, false);
                foreach (var e in hiEdges) DrawRoutedEdge(edgeLayer, e, offsetX, true);
            }

            foreach (var n in nodes)
            {
                var pill = BuildNodePill(n);
                pill.SetXY(offsetX + n.X, n.Y);
                _graphLayer.AddChild(pill);
            }

            ApplyPanZoom();
            RefreshMinimap();
        }

        private static void DrawRoutedEdge(GComponent layer, StoryRoutedEdge edge, float offsetX, bool isSelectedTouch)
        {
            if (edge?.Points == null || edge.Points.Count < 2) return;

            bool srcVis = StoryGraphStore.ById.TryGetValue(edge.From, out var sn) && StoryTreeRuntime.IsNodeVisited(sn, _spoilerMask);
            bool dstVis = StoryGraphStore.ById.TryGetValue(edge.To, out var dn) && StoryTreeRuntime.IsNodeVisited(dn, _spoilerMask);
            bool bothVis = srcVis && dstVis;
            bool isSide = edge.Kind == "side" || edge.Kind == "bundle_out";
            bool isBundleOut = edge.Kind == "bundle_out";

            Color col;
            float thickness;
            if (isSelectedTouch)
            {
                col = ColGoldRing;
                thickness = isSide ? 2.6f : 3.4f;
            }
            else if (bothVis)
            {
                col = isSide ? new Color(ColOrange.r, ColOrange.g, ColOrange.b, 0.82f) : ColOrange;
                thickness = isSide ? 2.0f : 2.8f;
            }
            else
            {
                col = isSide ? new Color(0.45f, 0.50f, 0.58f, 0.62f) : new Color(0.48f, 0.54f, 0.62f, 0.82f);
                thickness = isSide ? 1.6f : 2.2f;
            }

            for (int i = 0; i < edge.Points.Count - 1; i++)
            {
                var p1 = edge.Points[i];
                var p2 = edge.Points[i + 1];
                float x1 = offsetX + p1[0];
                float y1 = p1[1];
                float x2 = offsetX + p2[0];
                float y2 = p2[1];

                if (!isSide && i == edge.Points.Count - 2 && Mathf.Abs(x1 - x2) < 1f && y2 > y1 + 7f)
                {
                    y2 -= 6f;
                }
                AddSegment(layer, x1, y1, x2, y2, col, thickness);
            }

            var last = edge.Points[edge.Points.Count - 1];
            var prev = edge.Points[edge.Points.Count - 2];
            float ex = offsetX + last[0];
            float ey = last[1];
            if (isBundleOut)
            {
                var junc = MakeRect(5f, 5f, col, Color.clear, 0);
                junc.SetXY(ex - 2.5f, ey - 2.5f);
                layer.AddChild(junc);
            }
            else if (isSide)
            {
                var dot = MakeRect(6f, 6f, col, Color.clear, 0);
                float dx = prev[0] > last[0] ? ex - 1f : ex - 5f;
                dot.SetXY(dx, ey - 3f);
                layer.AddChild(dot);
            }
            else
            {
                AddArrowHeadDown(layer, ex, ey, col);
            }
        }

        private static void BuildOverviewCards()
        {
            float pad = Sc(18f);
            float gap = Sc(16f);
            float cardW = Mathf.Max(Sc(280f), (_overviewLayer.width - pad * 2f - gap) * 0.5f);

            var visibleRoutes = StoryTreeRuntime.GetVisibleRoutes(_spoilerMask);
            var mainRoutes = visibleRoutes.Where(r => r.Tier == "main").ToList();
            var sideRoutes = visibleRoutes.Where(r => r.Tier != "main").ToList();

            // Auto-fill viewport height cleanly so Overview looks balanced and generous on 1080p & 1440p
            int mainRows = (mainRoutes.Count + 1) / 2;
            int sideRows = (sideRoutes.Count + 1) / 2;
            int totalRows = Mathf.Max(1, mainRows + sideRows);
            float overheadH = pad * 2f + Sc(36f) * 2f + Sc(18f) + Mathf.Max(0, mainRows - 1) * gap + Mathf.Max(0, sideRows - 1) * gap;
            float idealCardH = (_overviewLayer.height - overheadH) / totalRows;
            float cardH = Mathf.Clamp(idealCardH, Sc(168f), Sc(210f));

            float curY = pad;
            curY = BuildOverviewSection(StoryTreeLocalization.Get("tier_main"), mainRoutes, pad, curY, cardW, cardH, gap);
            curY += Sc(16f);
            curY = BuildOverviewSection(StoryTreeLocalization.Get("tier_side"), sideRoutes, pad, curY, cardW, cardH, gap);

            _overviewContentH = curY + pad;
            _overviewScrollY = 0f;
            _overviewInner.y = 0f;
        }

        private static float BuildOverviewSection(string headerText, List<StoryRouteInfo> routes, float pad, float startY, float cardW, float cardH, float gap)
        {
            if (routes == null || routes.Count == 0) return startY;

            var secLabel = MakeLabel(pad, startY, _overviewLayer.width - pad * 2f, Sc(32f), Fs(22), ColAmber, AlignType.Left, true);
            secLabel.text = headerText;
            _overviewInner.AddChild(secLabel);
            float y = startY + Sc(38f);

            for (int i = 0; i < routes.Count; i++)
            {
                var r = routes[i];
                int col = i % 2;
                int row = i / 2;
                float cx = pad + col * (cardW + gap);
                float cy = y + row * (cardH + gap);

                var rnodes = CollectVisibleNodesForRoute(r);
                int visited = StoryTreeRuntime.CountVisitedIn(rnodes, currentSaveOnly: _spoilerMask);
                int routeTotal = rnodes.Count;
                int pct = routeTotal > 0 ? Mathf.RoundToInt(visited * 100f / routeTotal) : 0;
                Color accent = RouteAccentColor(r.Id);

                var card = new GComponent { x = cx, y = cy };
                card.SetSize(cardW, cardH);
                card.AddChild(MakeRect(cardW, cardH, ColCream, ColBorder, 2));

                var accentBar = MakeRect(cardW - 4f, Sc(8f), accent, Color.clear, 0);
                accentBar.SetXY(2f, 2f);
                card.AddChild(accentBar);

                float textX = Sc(16f);
                string cardIconChar = r.IconChar;
                if (_spoilerMask && r.Tier != "main")
                {
                    var firstVisSg = StoryTreeRuntime.GetVisibleSubGroups(r, true).FirstOrDefault();
                    if (firstVisSg != null && !string.IsNullOrEmpty(firstVisSg.Character))
                        cardIconChar = firstVisSg.Character;
                }
                Sprite sp = StoryTreeRuntime.ResolveCharacterPortrait(cardIconChar);
                if (sp != null && sp.texture != null)
                {
                    float thumbSize = Mathf.Clamp(cardH - Sc(54f), Sc(92f), Sc(122f));
                    float thumbY = Sc(24f) + (cardH - Sc(34f) - thumbSize) * 0.5f;
                    var thumbBg = MakeRect(thumbSize, thumbSize, ColSlate, ColBorder, 2);
                    thumbBg.SetXY(Sc(14f), thumbY);
                    card.AddChild(thumbBg);

                    var thumbImg = new GImage();
                    ApplyPortraitAspectFit(thumbImg, sp, Sc(18f), thumbY + Sc(4f), thumbSize - Sc(8f), thumbSize - Sc(8f));
                    card.AddChild(thumbImg);
                    textX = Sc(14f) + thumbSize + Sc(16f);
                }

                float textW = cardW - textX - Sc(14f);
                var title = MakeLabel(textX, Sc(18f), textW - Sc(104f), Sc(34f), Fs(25), ColDarkText, AlignType.Left, true);
                title.text = StoryTreeLocalization.RouteName(r.Id);
                card.AddChild(title);

                var countTf = MakeLabel(cardW - Sc(114f), Sc(22f), Sc(100f), Sc(28f), Fs(19), ColOrange, AlignType.Right, true);
                countTf.text = $"{visited} / {routeTotal}";
                card.AddChild(countTf);

                float barH = Sc(14f);
                var barTrack = MakeRect(textW, barH, ColSlate, ColBorder, 1);
                barTrack.SetXY(textX, Sc(58f));
                card.AddChild(barTrack);

                if (pct > 0)
                {
                    var barFill = MakeRect(Mathf.Max(Sc(8f), textW * pct / 100f), barH - 2f, accent, Color.clear, 0);
                    barFill.SetXY(textX + 1f, Sc(59f));
                    card.AddChild(barFill);
                }

                string fullRoster = StoryTreeRuntime.ResolveRouteCastSummary(r, _spoilerMask);
                var subTf = MakeLabel(textX, Sc(80f), textW, cardH - Sc(90f), Fs(17), new Color(0.24f, 0.27f, 0.32f, 1f), AlignType.Left, false);
                subTf.verticalAlign = VertAlignType.Top;
                subTf.autoSize = AutoSizeType.None;
                var sFmt = subTf.textFormat;
                sFmt.lineSpacing = Mathf.Max(3, Mathf.RoundToInt(4 * _uiScale));
                subTf.textFormat = sFmt;
                subTf.text = fullRoster;
                card.AddChild(subTf);

                string targetRoute = r.Id;
                card.onClick.Add(() => SelectRoute(targetRoute, null));
                _overviewInner.AddChild(card);
            }

            int rows = (routes.Count + 1) / 2;
            return y + rows * (cardH + gap);
        }

        private static GComponent BuildNodePill(StoryNodeData node)
        {
            bool visited = StoryTreeRuntime.IsNodeVisited(node, _spoilerMask);
            bool isCurrent = StoryTreeRuntime.IsCurrentNode(node);
            bool isSelected = _selectedNode != null && _selectedNode.Id == node.Id;
            bool hasSnap = StoryTreeRuntime.HasSnapshot(node);
            bool masked = _spoilerMask && !visited && !isCurrent;

            float nw = node.W > 1f ? node.W : (node.IsSideLeaf ? 212f : 236f);
            float nh = node.H > 1f ? node.H : (node.IsSideLeaf ? 42f : 60f);

            Color fill = isCurrent
                ? ColOrange
                : (visited ? (node.IsSideLeaf ? ColLeafVisited : ColCream) : (node.IsSideLeaf ? ColLeafBg : ColSlateLight));
            Color border = isSelected ? ColGoldRing : (isCurrent ? ColCream : ColBorder);
            int borderW = isSelected ? 3 : (node.IsSideLeaf ? 1 : 2);
            Color textCol = isCurrent ? ColLightText : (visited ? ColDarkText : ColMutedText);

            var pill = new GComponent();
            pill.SetSize(nw, nh);
            pill.AddChild(MakeRect(nw, nh, fill, border, borderW));

            Color kindCol = KindAccentColor(node.Kind);
            var strip = MakeRect(node.IsSideLeaf ? 5f : 7f, nh - 6f, kindCol, Color.clear, 0);
            strip.SetXY(3f, 3f);
            pill.AddChild(strip);

            string displayTitle = masked ? "???" : StoryTreeRuntime.ResolveNodeDisplayTitle(node, node.IsSideLeaf ? 12 : 13);

            if (node.IsSideLeaf)
            {
                var tf = MakeLabel(12f, 4f, nw - 26f, nh - 8f, 15, textCol, AlignType.Left, true);
                tf.text = displayTitle;
                pill.AddChild(tf);
            }
            else
            {
                var tf = MakeLabel(15f, 5f, nw - 32f, 28f, 17, textCol, AlignType.Left, true);
                tf.text = displayTitle;
                pill.AddChild(tf);

                string subText = StoryTreeLocalization.KindName(node.Kind);
                if (!masked && node.Day > 0) subText += $" · D{node.Day}";
                if (!masked && node.Choices.Count > 0) subText += $" · ⑂{node.Choices.Count}";
                var subTf = MakeLabel(15f, 35f, nw - 32f, 20f, 13, isCurrent ? ColCream : ColMutedText, AlignType.Left, true);
                subTf.text = subText;
                pill.AddChild(subTf);
            }

            if (hasSnap)
            {
                var dot = MakeRect(9f, 9f, ColTeal, ColCream, 1);
                dot.SetXY(nw - 14f, 6f);
                pill.AddChild(dot);
            }

            pill.onClick.Add(() =>
            {
                float now = Time.realtimeSinceStartup;
                bool isDouble = (_lastClickNodeId == node.Id && (now - _lastClickTime) < 0.35f);
                _lastClickNodeId = node.Id;
                _lastClickTime = now;

                _selectedNode = node;
                _statusBannerText = "";
                RefreshCenterContent();
                RefreshDetailCard();

                if (isDouble && (visited || _allowForceJump || !_spoilerMask))
                {
                    OnBrowseSceneClicked();
                }
            });

            return pill;
        }

        private static void AddSegment(GComponent layer, float x1, float y1, float x2, float y2, Color color, float thickness)
        {
            float minX = Mathf.Min(x1, x2);
            float minY = Mathf.Min(y1, y2);
            float w = Mathf.Abs(x2 - x1);
            float h = Mathf.Abs(y2 - y1);
            if (w < thickness) { w = thickness; minX -= thickness * 0.5f; }
            if (h < thickness) { h = thickness; minY -= thickness * 0.5f; }
            var seg = MakeRect(w, h, color, Color.clear, 0);
            seg.SetXY(minX, minY);
            layer.AddChild(seg);
        }

        private static void AddArrowHeadDown(GComponent layer, float tipX, float tipY, Color color)
        {
            var b1 = MakeRect(11f, 2f, color, Color.clear, 0); b1.SetXY(tipX - 5.5f, tipY - 7f); layer.AddChild(b1);
            var b2 = MakeRect(7f, 2f, color, Color.clear, 0); b2.SetXY(tipX - 3.5f, tipY - 5f); layer.AddChild(b2);
            var b3 = MakeRect(3f, 2f, color, Color.clear, 0); b3.SetXY(tipX - 1.5f, tipY - 3f); layer.AddChild(b3);
        }

        private static void ApplyPortraitAspectFit(GImage img, Sprite sprite, float boxX, float boxY, float boxW, float boxH)
        {
            if (img == null || sprite == null || sprite.texture == null) return;
            // FairyGUI NTexture(Sprite) maps UVs to sprite.textureRect (trimmed pixel bounds), NOT padded sprite.rect!
            // Using ntex.width / ntex.height preserves 1:1 square pixel aspect ratio with zero horizontal stretching.
            var ntex = new NTexture(sprite);
            img.texture = ntex;
            float sw = ntex.width > 0 ? ntex.width : (sprite.textureRect.width > 0f ? sprite.textureRect.width : sprite.rect.width);
            float sh = ntex.height > 0 ? ntex.height : (sprite.textureRect.height > 0f ? sprite.textureRect.height : sprite.rect.height);
            if (sw <= 0f || sh <= 0f)
            {
                img.SetXY(boxX, boxY);
                img.SetSize(boxW, boxH);
                return;
            }
            float scale = Mathf.Min(boxW / sw, boxH / sh);
            float dw = Mathf.Max(1f, sw * scale);
            float dh = Mathf.Max(1f, sh * scale);
            img.SetSize(dw, dh);
            img.SetXY(boxX + (boxW - dw) * 0.5f, boxY + (boxH - dh) * 0.5f);
        }

        private static void RefreshDetailCard()
        {
            var node = _selectedNode;
            if (node == null)
            {
                _detailTitle.text = "---";
                _detailMeta.text = "";
                _detailExcerpt.text = "";
                _detailPortraitCaption.text = "";
                _choicesInner.RemoveChildren(0, -1, true);
                SetButtonText(_btnJump, StoryTreeLocalization.Get("jump_locked"));
                SetButtonBg(_btnJump, ColSlateLight);
                return;
            }

            bool visited = StoryTreeRuntime.IsNodeVisited(node, _spoilerMask);
            bool isCurrent = StoryTreeRuntime.IsCurrentNode(node);
            bool hasSnap = StoryTreeRuntime.HasSnapshot(node);
            bool masked = _spoilerMask && !visited && !isCurrent;

            string charName = StoryTreeRuntime.ResolveCharacterDisplayName(node.Character);
            _detailTitle.text = masked ? "???" : StoryTreeRuntime.ResolveNodeDisplayTitle(node, 20);
            string meta = $"{StoryTreeLocalization.RouteName(node.Route)} · {StoryTreeRuntime.ResolveSubGroupDisplayName(node.SubGroup)} · {StoryTreeLocalization.KindName(node.Kind)}";
            if (!masked && node.Day > 0) meta += " · " + LocalizedText.Day(PersonaNameStore.GetCurrentLanguageCode(), node.Day);
            _detailMeta.text = meta;

            // Aspect-Correct Portrait Preview
            if (masked)
            {
                _detailPortraitImg.visible = false;
                _detailPortraitFallback.visible = true;
                _detailPortraitFallback.text = "LOCKED // ???";
                _detailPortraitCaption.text = "???";
            }
            else
            {
                Sprite sprite = StoryTreeRuntime.ResolveCharacterPortrait(node.Character);
                if (sprite != null && sprite.texture != null)
                {
                    ApplyPortraitAspectFit(_detailPortraitImg, sprite, Sc(14f), Sc(10f), _detailPortraitBox.width - Sc(28f), _detailPortraitBox.height - Sc(48f));
                    _detailPortraitImg.visible = true;
                    _detailPortraitFallback.visible = false;
                }
                else
                {
                    _detailPortraitImg.visible = false;
                    _detailPortraitFallback.visible = true;
                    _detailPortraitFallback.text = string.IsNullOrEmpty(charName) ? node.CleanLabel : $"[ {charName} ]";
                }
                _detailPortraitCaption.text = charName;
            }

            // Dialogue Excerpt (20px clean text, zero Yarn syntax leaks)
            if (masked)
            {
                _detailExcerpt.text = StoryTreeLocalization.Get("locked_hint");
            }
            else
            {
                string line = StoryTreeRuntime.ResolveLocalizedLine(node.PreviewLineId, node.PreviewFallback);
                string speaker = !string.IsNullOrEmpty(node.PreviewSpeaker)
                    ? StoryTreeRuntime.ResolveCharacterDisplayName(node.PreviewSpeaker)
                    : charName;
                if (string.IsNullOrEmpty(line))
                {
                    _detailExcerpt.text = string.IsNullOrEmpty(charName)
                        ? StoryTreeRuntime.ResolveNodeDisplayTitle(node, 40)
                        : $"【{charName}】\n{StoryTreeRuntime.ResolveNodeDisplayTitle(node, 40)}";
                }
                else
                {
                    _detailExcerpt.text = string.IsNullOrEmpty(speaker) ? $"「{line}」" : $"【{speaker}】\n「{line}」";
                }
            }

            // Multi-line wrapped Choices list (17px @1080p, generous padding & dynamic row height)
            _choicesInner.RemoveChildren(0, -1, true);
            _choicesScrollY = 0f;
            _choicesInner.y = 0f;
            float cw = _choicesContainer.width - Sc(8f);
            float cy = Sc(6f);

            var chHeader = MakeLabel(Sc(8f), cy, cw - Sc(16f), Sc(26f), Fs(18), ColOrange, AlignType.Left, true);
            chHeader.text = "▸ " + StoryTreeLocalization.Get("choices_header");
            _choicesInner.AddChild(chHeader);
            cy += Sc(32f);

            if (masked)
            {
                var l = MakeLabel(Sc(10f), cy, cw - Sc(20f), Sc(28f), Fs(17), ColMutedText, AlignType.Left, true);
                l.text = "???";
                _choicesInner.AddChild(l);
                cy += Sc(32f);
            }
            else if (node.Choices == null || node.Choices.Count == 0)
            {
                var l = MakeLabel(Sc(10f), cy, cw - Sc(20f), Sc(28f), Fs(17), ColMutedText, AlignType.Left, true);
                l.text = StoryTreeLocalization.Get("no_choices");
                _choicesInner.AddChild(l);
                cy += Sc(32f);
            }
            else
            {
                float rowW = cw - Sc(8f);
                float textAreaW = Mathf.Max(Sc(140f), rowW - Sc(42f));
                int choiceFs = Fs(17);
                float lineStep = Sc(25f);

                for (int i = 0; i < node.Choices.Count; i++)
                {
                    var ch = node.Choices[i];
                    string cText = StoryTreeRuntime.ResolveLocalizedLine(ch.LineId, ch.Fallback);
                    if (!string.IsNullOrEmpty(ch.Check)) cText = $"[{ch.Check}] " + cText;
                    string fullLine = $"{i + 1}. {cText}";

                    float estW = LocalizedText.EstimateTextWidth(fullLine, choiceFs) * 1.06f;
                    int estLines = Mathf.Clamp(Mathf.CeilToInt(estW / textAreaW), 1, 5);
                    float rowH = Sc(18f) + estLines * lineStep;

                    bool targetExists = !string.IsNullOrEmpty(ch.Target) && StoryGraphStore.ById.ContainsKey(ch.Target);
                    var row = new GComponent { x = Sc(4f), y = cy };
                    row.SetSize(rowW, rowH);
                    row.AddChild(MakeRect(rowW, rowH, targetExists ? ColCreamDark : ColCream, ColBorder, 1));

                    if (targetExists)
                    {
                        var bar = MakeRect(Sc(5f), rowH - 4f, ColOrange, Color.clear, 0);
                        bar.SetXY(2f, 2f);
                        row.AddChild(bar);
                    }

                    var tf = MakeLabel(Sc(12f), Sc(7f), textAreaW, rowH - Sc(14f), choiceFs, ColDarkText, AlignType.Left, false);
                    tf.verticalAlign = VertAlignType.Middle;
                    tf.autoSize = AutoSizeType.None;
                    var cf = tf.textFormat;
                    cf.lineSpacing = Mathf.Max(3, Mathf.RoundToInt(4 * _uiScale));
                    tf.textFormat = cf;
                    tf.text = fullLine;
                    row.AddChild(tf);

                    if (targetExists)
                    {
                        var arrow = MakeLabel(rowW - Sc(28f), 0f, Sc(24f), rowH, Fs(19), ColOrange, AlignType.Center, true);
                        arrow.text = "→";
                        row.AddChild(arrow);

                        string targetId = ch.Target;
                        row.onClick.Add(() => NavigateToNodeId(targetId));
                    }
                    _choicesInner.AddChild(row);
                    cy += rowH + Sc(7f);
                }
            }
            _choicesContentH = cy + Sc(12f);

            bool canBrowse = visited || _allowForceJump || !_spoilerMask;
            float pad = Sc(12f);
            float fullBtnW = _leftCard.width - pad * 2f;

            if (!string.IsNullOrEmpty(_statusBannerText))
            {
                _detailSnapHint.text = _statusBannerText;
                _detailSnapHint.color = ColCrimson;
            }
            else if (hasSnap)
            {
                _detailSnapHint.text = StoryTreeLocalization.Get("snap_ready");
                _detailSnapHint.color = ColTeal;
            }
            else if (canBrowse)
            {
                _detailSnapHint.text = StoryTreeLocalization.Get("viewer_badge");
                _detailSnapHint.color = ColTeal;
            }
            else
            {
                _detailSnapHint.text = StoryTreeLocalization.Get("viewer_locked_hint");
                _detailSnapHint.color = ColDarkText;
            }

            if (hasSnap && canBrowse)
            {
                float rw = Sc(132f);
                float gap = Sc(8f);
                ResizeButton(_btnJump, fullBtnW - rw - gap, Sc(56f));
                SetButtonText(_btnJump, "▶ " + StoryTreeLocalization.Get("viewer_open_btn"));
                SetButtonBg(_btnJump, ColOrange);

                _btnRewind.visible = true;
                _btnRewind.SetXY(pad + fullBtnW - rw, _btnJump.y);
                ResizeButton(_btnRewind, rw, Sc(56f));
                SetButtonText(_btnRewind, "↺ " + StoryTreeLocalization.Get("viewer_rewind_btn"));
                SetButtonBg(_btnRewind, ColTeal);
            }
            else if (canBrowse)
            {
                _btnRewind.visible = false;
                ResizeButton(_btnJump, fullBtnW, Sc(56f));
                SetButtonText(_btnJump, "▶ " + StoryTreeLocalization.Get("viewer_open_btn"));
                SetButtonBg(_btnJump, _allowForceJump && !visited ? ColCrimson : ColOrange);
            }
            else
            {
                _btnRewind.visible = false;
                ResizeButton(_btnJump, fullBtnW, Sc(56f));
                SetButtonText(_btnJump, StoryTreeLocalization.Get("jump_locked"));
                SetButtonBg(_btnJump, ColSlateLight);
            }
        }

        private static void OnBrowseSceneClicked()
        {
            if (_selectedNode == null) return;
            bool visited = StoryTreeRuntime.IsNodeVisited(_selectedNode, _spoilerMask);
            bool canBrowse = visited || _allowForceJump || !_spoilerMask;
            if (!canBrowse)
            {
                _statusBannerText = StoryTreeLocalization.Get("viewer_locked_hint");
                RefreshDetailCard();
                return;
            }

            var target = _selectedNode;
            Close();
            StorySceneViewerWindow.Open(target, pushHistory: false);
        }

        private static void OnRewindSnapshotClicked()
        {
            if (_selectedNode == null || StoryTreeRuntime.IsJumping) return;
            if (!StoryTreeRuntime.HasSnapshot(_selectedNode))
            {
                _statusBannerText = StoryTreeLocalization.Get("snap_missing");
                RefreshDetailCard();
                return;
            }

            var target = _selectedNode;
            Close();
            StoryTreeRuntime.TryJumpToNode(target, false, (ok, msg) =>
            {
                if (!ok)
                {
                    _statusBannerText = string.Format(StoryTreeLocalization.Get("jump_failed"), msg);
                    Show();
                }
            });
        }

        internal static void FocusNodeFromViewer(string nodeId)
        {
            if (!string.IsNullOrEmpty(nodeId))
            {
                NavigateToNodeId(nodeId);
            }
        }

        private static void LocateCurrentNode()
        {
            string curId = StoryTreeRuntime.CurrentNodeId;
            if (!string.IsNullOrEmpty(curId) && StoryGraphStore.ById.ContainsKey(curId))
            {
                NavigateToNodeId(curId);
            }
            else if (_selectedNode != null && _activeRoute != "overview")
            {
                CenterOnNode(_selectedNode.Id);
            }
        }

        private static void NavigateToNodeId(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId) || !StoryGraphStore.ById.TryGetValue(nodeId, out var target)) return;
            _selectedNode = target;
            _statusBannerText = "";
            if (_activeRoute != target.Route || _activeSubGroup != target.SubGroup)
            {
                _activeRoute = target.Route;
                _activeSubGroup = target.SubGroup;
                RefreshRouteTabs();
                RefreshSubGroupBar();
                RefreshCenterContent();
            }
            else
            {
                RefreshCenterContent();
            }
            CenterOnNode(target.Id);
            RefreshDetailCard();
        }

        private static void FitAndCenterTopology()
        {
            if (_viewportClip == null || ActiveSubNodes.Count == 0) return;
            float topoW = Mathf.Max(120f, _topoMaxX - _topoMinX);
            float topoH = Mathf.Max(80f, _topoMaxY - _topoMinY);
            float centerX = (_topoMinX + _topoMaxX) * 0.5f;
            float centerY = (_topoMinY + _topoMaxY) * 0.5f;

            float padX = Sc(76f);
            float padY = Sc(64f);
            float fitW = Mathf.Max(120f, _viewportClip.width - padX) / topoW;
            float fitH = Mathf.Max(120f, _viewportClip.height - padY) / topoH;
            _zoom = Mathf.Clamp(Mathf.Min(fitW, fitH), 0.48f, 1.38f);

            _pan.x = _viewportClip.width * 0.5f - centerX * _zoom;
            _pan.y = _viewportClip.height * 0.5f - centerY * _zoom;
            ApplyPanZoom();
        }

        private static void CenterOnNode(string nodeId)
        {
            if (_viewportClip == null || !ActiveNodeCenters.TryGetValue(nodeId, out var c)) return;
            _pan.x = _viewportClip.width * 0.5f - c.x * _zoom;
            _pan.y = _viewportClip.height * 0.42f - c.y * _zoom;
            ApplyPanZoom();
        }

        private static void ApplyPanZoom()
        {
            if (_graphLayer == null || _viewportClip == null) return;
            float topoW = Mathf.Max(1f, (_topoMaxX - _topoMinX) * _zoom);
            float topoH = Mathf.Max(1f, (_topoMaxY - _topoMinY) * _zoom);
            float vpW = _viewportClip.width;
            float vpH = _viewportClip.height;

            // Allow free geometric centering regardless of whether topology is smaller or larger than viewport
            float slackX = Mathf.Max(120f, vpW * 0.25f);
            float slackY = Mathf.Max(120f, vpH * 0.25f);
            float minPanX = vpW - _topoMaxX * _zoom - slackX;
            float maxPanX = -_topoMinX * _zoom + slackX;
            if (minPanX > maxPanX)
            {
                float midX = vpW * 0.5f - (_topoMinX + _topoMaxX) * 0.5f * _zoom;
                minPanX = midX - slackX;
                maxPanX = midX + slackX;
            }

            float minPanY = vpH - _topoMaxY * _zoom - slackY;
            float maxPanY = -_topoMinY * _zoom + slackY;
            if (minPanY > maxPanY)
            {
                float midY = vpH * 0.5f - (_topoMinY + _topoMaxY) * 0.5f * _zoom;
                minPanY = midY - slackY;
                maxPanY = midY + slackY;
            }

            _pan.x = Mathf.Clamp(_pan.x, minPanX, maxPanX);
            _pan.y = Mathf.Clamp(_pan.y, minPanY, maxPanY);

            _graphLayer.SetScale(_zoom, _zoom);
            _graphLayer.SetXY(_pan.x, _pan.y);

            UpdateScrollThumbAndMinimapRect();
        }

        private static void RefreshMinimap()
        {
            if (_minimapDotsLayer == null) return;
            for (int i = _minimapDotsLayer.numChildren - 1; i >= 0; i--)
            {
                var child = _minimapDotsLayer.GetChildAt(i);
                if (!ReferenceEquals(child, _minimapViewportRect) && child.name != "mm_hit")
                {
                    child.RemoveFromParent();
                    child.Dispose();
                }
            }

            if (_activeRoute == "overview" || ActiveSubNodes.Count == 0)
            {
                _minimapViewportRect.visible = false;
                return;
            }

            float mw = _minimapDotsLayer.width;
            float mh = _minimapDotsLayer.height;
            float pad = Sc(6f);
            _mmScale = Mathf.Min((mw - pad * 2f) / Mathf.Max(1f, _graphContentW), (mh - pad * 2f) / Mathf.Max(1f, _graphContentH));
            _mmOffX = (mw - _graphContentW * _mmScale) * 0.5f;
            _mmOffY = (mh - _graphContentH * _mmScale) * 0.5f;

            int insertIdx = 1;
            foreach (var n in ActiveSubNodes)
            {
                if (!ActiveNodeCenters.TryGetValue(n.Id, out var c)) continue;
                bool isCur = StoryTreeRuntime.IsCurrentNode(n);
                bool isVis = StoryTreeRuntime.IsNodeVisited(n, _spoilerMask);
                Color dotCol = isCur ? ColOrangeBright : (isVis ? ColTeal : (n.IsSideLeaf ? new Color(0.45f, 0.49f, 0.56f, 0.8f) : ColMutedText));
                float sz = isCur ? Sc(7f) : (n.IsSideLeaf ? Sc(4f) : Sc(5f));
                var dot = MakeRect(sz, sz, dotCol, Color.clear, 0);
                dot.SetXY(
                    Mathf.Clamp(_mmOffX + c.x * _mmScale - sz * 0.5f, 1f, mw - sz - 1f),
                    Mathf.Clamp(_mmOffY + c.y * _mmScale - sz * 0.5f, 1f, mh - sz - 1f));
                _minimapDotsLayer.AddChildAt(dot, Mathf.Min(insertIdx, _minimapDotsLayer.numChildren - 1));
                insertIdx++;
            }

            _minimapViewportRect.visible = true;
            UpdateScrollThumbAndMinimapRect();
        }

        private static void UpdateScrollThumbAndMinimapRect()
        {
            if (_viewportClip == null || _activeRoute == "overview") return;

            float scaledH = Mathf.Max(1f, _graphContentH * _zoom);
            float scrollableY = Mathf.Max(1f, scaledH - _viewportClip.height);
            float fracY = Mathf.Clamp01((-_pan.y + 40f) / scrollableY);
            if (_scrollThumb != null)
            {
                _scrollThumb.y = _scrollTrackY + fracY * Mathf.Max(0f, _scrollTrackH - _scrollThumb.height);
            }

            if (_minimapViewportRect != null && _minimapDotsLayer != null)
            {
                float mw = _minimapDotsLayer.width;
                float mh = _minimapDotsLayer.height;
                float vx = _mmOffX + (-_pan.x / _zoom) * _mmScale;
                float vy = _mmOffY + (-_pan.y / _zoom) * _mmScale;
                float vw = (_viewportClip.width / _zoom) * _mmScale;
                float vh = (_viewportClip.height / _zoom) * _mmScale;
                _minimapViewportRect.SetXY(Mathf.Clamp(vx, 0f, Mathf.Max(0f, mw - 12f)), Mathf.Clamp(vy, 0f, Mathf.Max(0f, mh - 12f)));
                _minimapViewportRect.SetSize(Mathf.Clamp(vw, 12f, mw), Mathf.Clamp(vh, 12f, mh));
            }
        }

        private static Color RouteAccentColor(string routeId)
        {
            switch (routeId)
            {
                case "main_story": return ColOrange;
                case "char_aistalt": return ColTeal;
                case "char_greta": return ColAmber;
                case "char_maogirl": return ColCrimson;
                case "char_overseer": return new Color(0.36f, 0.58f, 0.78f, 1f);
                case "char_major": return new Color(0.74f, 0.44f, 0.68f, 1f);
                case "char_minor": return new Color(0.54f, 0.58f, 0.66f, 1f);
                default: return ColOrange;
            }
        }

        private static Color KindAccentColor(string kind)
        {
            switch (kind)
            {
                case "entry": return ColTeal;
                case "choice": return ColAmber;
                case "hub": return ColOrange;
                case "ending": return ColCrimson;
                default: return new Color(0.38f, 0.60f, 0.78f, 1f);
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
            btn.onClick.Add(() => onClick?.Invoke());
            return btn;
        }

        private static void SetButtonText(GComponent btn, string text)
        {
            if (btn?.GetChild("label") is GTextField tf) tf.text = text ?? "";
        }

        private static void SetButtonBg(GComponent btn, Color color)
        {
            if (btn?.GetChild("bg") is GGraph g)
            {
                g.DrawRect(btn.width, btn.height, 2, ColBorder, color);
            }
        }

        private static void ResizeButton(GComponent btn, float w, float h)
        {
            if (btn == null) return;
            btn.SetSize(w, h);
            if (btn.GetChild("bg") is GGraph g) g.SetSize(w, h);
            if (btn.GetChild("label") is GTextField tf) tf.SetSize(Mathf.Max(10f, w - 12f), Mathf.Max(10f, h - 4f));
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
