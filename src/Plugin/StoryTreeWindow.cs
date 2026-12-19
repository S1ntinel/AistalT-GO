using System;
using System.Collections.Generic;
using System.Linq;
using FairyGUI;
using UnityEngine;

namespace L1nkO.PersonaRenamer
{
    /// <summary>
    /// Full-screen Yuzusoft-style 3-pane Flowchart UI dressed in Infant God's retro pixel OS aesthetic.
    /// Left: Node detail card (portrait preview, live-localized excerpt, clickable choices, Scene Jump button).
    /// Center: Interactive pan/zoom directed branch graph + sub-group pills + vertical nav track (or Overview grid).
    /// Right: Route tabs + interactive Mini-Map + Return button.
    /// </summary>
    internal static class StoryTreeWindow
    {
        // Retro Pixel OS Palette matching Infant God desktop
        private static readonly Color ColBackdrop = new Color(0.09f, 0.11f, 0.14f, 0.92f);
        private static readonly Color ColCream = new Color(0.925f, 0.902f, 0.831f, 1f);
        private static readonly Color ColCreamDark = new Color(0.84f, 0.81f, 0.73f, 1f);
        private static readonly Color ColSlate = new Color(0.165f, 0.188f, 0.227f, 1f);
        private static readonly Color ColSlateLight = new Color(0.227f, 0.255f, 0.306f, 1f);
        private static readonly Color ColCanvasBg = new Color(0.125f, 0.145f, 0.180f, 1f);
        private static readonly Color ColBorder = new Color(0.11f, 0.125f, 0.155f, 1f);
        private static readonly Color ColOrange = new Color(0.910f, 0.478f, 0.180f, 1f);
        private static readonly Color ColOrangeBright = new Color(0.98f, 0.62f, 0.28f, 1f);
        private static readonly Color ColTeal = new Color(0.243f, 0.620f, 0.510f, 1f);
        private static readonly Color ColAmber = new Color(0.851f, 0.643f, 0.255f, 1f);
        private static readonly Color ColCrimson = new Color(0.784f, 0.294f, 0.322f, 1f);
        private static readonly Color ColMutedText = new Color(0.62f, 0.65f, 0.70f, 1f);
        private static readonly Color ColDarkText = new Color(0.13f, 0.15f, 0.18f, 1f);
        private static readonly Color ColLightText = new Color(0.94f, 0.92f, 0.87f, 1f);
        private static readonly Color ColGoldRing = new Color(1f, 0.88f, 0.45f, 1f);

        private const float NodeW = 212f;
        private const float NodeH = 48f;
        private const float CellX = 252f;
        private const float CellY = 92f;
        private const float GraphPadX = 180f;
        private const float GraphPadY = 80f;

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
        private static GImage _detailPortraitImg;
        private static GTextField _detailPortraitFallback;
        private static GTextField _detailExcerpt;
        private static GComponent _choicesContainer;
        private static GTextField _detailSnapHint;
        private static GComponent _btnJump;

        private static GComponent _centerPane;
        private static GComponent _subGroupBar;
        private static GComponent _viewportClip;
        private static GComponent _graphLayer;
        private static GComponent _overviewLayer;
        private static GGraph _scrollThumb;
        private static float _scrollTrackY;
        private static float _scrollTrackH;
        private static float _graphContentW = 800f;
        private static float _graphContentH = 600f;

        private static GComponent _rightSidebar;
        private static GComponent _routeTabsContainer;
        private static GComponent _minimapBox;
        private static GComponent _minimapDotsLayer;
        private static GGraph _minimapViewportRect;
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
        private static readonly Dictionary<string, GComponent> ActiveNodeViews = new Dictionary<string, GComponent>(StringComparer.Ordinal);
        private static readonly List<StoryNodeData> ActiveSubNodes = new List<StoryNodeData>();

        internal static bool IsOpen => _root != null && !_root.isDisposed && _root.visible;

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

            // Focus current node's route/subgroup if available, else Overview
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
            if (_activeRoute != "overview" && _selectedNode != null)
            {
                CenterOnNode(_selectedNode.Id);
            }
        }

        internal static void Close()
        {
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
        }

        internal static void RefreshIfOpen()
        {
            if (IsOpen) RefreshAll();
        }

        private static void BuildRootUi()
        {
            float sw = Mathf.Max(1280f, GRoot.inst.width);
            float sh = Mathf.Max(720f, GRoot.inst.height);

            _root = new GComponent { name = "L1nkO_StoryTreeOverlay" };
            _root.SetSize(sw, sh);
            _root.SetXY(0f, 0f);
            _root.AddRelation(GRoot.inst, RelationType.Size);

            // Translucent full-screen dark backdrop (blocks clicks to desktop behind)
            var bg = MakeRect(sw, sh, ColBackdrop, Color.clear, 0);
            bg.AddRelation(_root, RelationType.Size);
            _root.AddChild(bg);

            // Outer framed OS shell
            float pad = 18f;
            float fw = sw - pad * 2f;
            float fh = sh - pad * 2f;
            var frame = new GComponent { x = pad, y = pad };
            frame.SetSize(fw, fh);
            frame.AddChild(MakeRect(fw, fh, ColCream, ColBorder, 3));
            _root.AddChild(frame);

            // 1. Top Header Bar
            float headerH = 52f;
            var header = new GComponent { x = 3f, y = 3f };
            header.SetSize(fw - 6f, headerH);
            header.AddChild(MakeRect(fw - 6f, headerH, ColSlate, ColBorder, 0));
            frame.AddChild(header);

            var titleBadge = MakeRect(10f, 26f, ColOrange, Color.clear, 0);
            titleBadge.SetXY(14f, 13f);
            header.AddChild(titleBadge);

            _headerTitle = MakeLabel(34f, 10f, 400f, 32f, 22, ColLightText, AlignType.Left, true);
            header.AddChild(_headerTitle);

            _headerProgress = MakeLabel(440f, 14f, 260f, 26f, 16, ColAmber, AlignType.Left, true);
            header.AddChild(_headerProgress);

            float rightCursor = fw - 16f;
            _btnCloseTop = MakeButton("×", 42f, 34f, ColCrimson, ColLightText, 20, Close);
            rightCursor -= 42f;
            _btnCloseTop.SetXY(rightCursor, 9f);
            header.AddChild(_btnCloseTop);

            rightCursor -= 10f;
            _btnForceJump = MakeButton("", 168f, 34f, ColSlateLight, ColLightText, 14, () =>
            {
                _allowForceJump = !_allowForceJump;
                RefreshHeader();
                RefreshDetailCard();
            });
            rightCursor -= 168f;
            _btnForceJump.SetXY(rightCursor, 9f);
            header.AddChild(_btnForceJump);

            rightCursor -= 8f;
            _btnSpoiler = MakeButton("", 158f, 34f, ColSlateLight, ColLightText, 14, () =>
            {
                _spoilerMask = !_spoilerMask;
                RefreshAll();
            });
            rightCursor -= 158f;
            _btnSpoiler.SetXY(rightCursor, 9f);
            header.AddChild(_btnSpoiler);

            rightCursor -= 8f;
            _btnLocate = MakeButton("", 116f, 34f, ColOrange, ColLightText, 14, LocateCurrentNode);
            rightCursor -= 116f;
            _btnLocate.SetXY(rightCursor, 9f);
            header.AddChild(_btnLocate);

            // Body 3-Pane Dimensions
            float bodyY = headerH + 10f;
            float bodyH = fh - bodyY - 12f;
            float gap = 10f;
            float innerX = 10f;
            float innerW = fw - 20f;

            float leftW = Mathf.Clamp(innerW * 0.265f, 310f, 440f);
            float rightW = Mathf.Clamp(innerW * 0.205f, 235f, 330f);
            float centerW = innerW - leftW - rightW - gap * 2f;

            // 2. Left Detail Card (Yuzusoft style)
            BuildLeftCard(frame, innerX, bodyY, leftW, bodyH);

            // 3. Center Interactive Flowchart Canvas
            BuildCenterPane(frame, innerX + leftW + gap, bodyY, centerW, bodyH);

            // 4. Right Route Tabs + Minimap Sidebar
            BuildRightSidebar(frame, innerX + leftW + gap + centerW + gap, bodyY, rightW, bodyH);

            GRoot.inst.AddChild(_root);
        }

        private static void BuildLeftCard(GComponent parent, float x, float y, float w, float h)
        {
            _leftCard = new GComponent { x = x, y = y };
            _leftCard.SetSize(w, h);
            _leftCard.AddChild(MakeRect(w, h, ColCreamDark, ColBorder, 2));
            parent.AddChild(_leftCard);

            float pad = 12f;
            float cw = w - pad * 2f;
            float cy = 12f;

            // Node Title Pill
            var titlePill = MakeRect(cw, 44f, ColCream, ColBorder, 2);
            titlePill.SetXY(pad, cy);
            _leftCard.AddChild(titlePill);

            _detailTitle = MakeLabel(pad + 10f, cy + 4f, cw - 20f, 22f, 17, ColDarkText, AlignType.Left, true);
            _leftCard.AddChild(_detailTitle);

            _detailMeta = MakeLabel(pad + 10f, cy + 25f, cw - 20f, 16f, 12, new Color(0.38f, 0.40f, 0.44f, 1f), AlignType.Left, true);
            _leftCard.AddChild(_detailMeta);
            cy += 52f;

            // Portrait / Scene Preview Frame
            float previewH = Mathf.Clamp(h * 0.27f, 145f, 210f);
            var previewFrame = new GComponent { x = pad, y = cy };
            previewFrame.SetSize(cw, previewH);
            previewFrame.AddChild(MakeRect(cw, previewH, ColSlate, ColBorder, 2));
            // Subtle accent top strip
            var topAccent = MakeRect(cw - 4f, 4f, ColOrange, Color.clear, 0);
            topAccent.SetXY(2f, 2f);
            previewFrame.AddChild(topAccent);

            _detailPortraitImg = new GImage();
            _detailPortraitImg.SetXY(6f, 8f);
            _detailPortraitImg.SetSize(cw - 12f, previewH - 14f);
            _detailPortraitImg.fillMethod = FillMethod.None;
            previewFrame.AddChild(_detailPortraitImg);

            _detailPortraitFallback = MakeLabel(12f, previewH * 0.36f, cw - 24f, 52f, 18, ColCream, AlignType.Center, false);
            previewFrame.AddChild(_detailPortraitFallback);
            _leftCard.AddChild(previewFrame);
            cy += previewH + 10f;

            // Dialogue Excerpt Box
            float jumpAreaH = 78f;
            float remainingH = Mathf.Max(120f, h - cy - jumpAreaH - 12f);
            float excerptH = Mathf.Clamp(remainingH * 0.40f, 74f, 140f);

            var excerptBg = MakeRect(cw, excerptH, ColCream, ColBorder, 2);
            excerptBg.SetXY(pad, cy);
            _leftCard.AddChild(excerptBg);

            _detailExcerpt = MakeLabel(pad + 10f, cy + 8f, cw - 20f, excerptH - 16f, 15, ColDarkText, AlignType.Left, false);
            _detailExcerpt.autoSize = AutoSizeType.Shrink;
            _leftCard.AddChild(_detailExcerpt);
            cy += excerptH + 8f;

            // Branch Choices Section (scrollable container)
            float choicesH = Mathf.Max(64f, h - cy - jumpAreaH - 12f);
            var choicesFrame = MakeRect(cw, choicesH, ColCream, ColBorder, 2);
            choicesFrame.SetXY(pad, cy);
            _leftCard.AddChild(choicesFrame);

            _choicesContainer = new GComponent { x = pad + 4f, y = cy + 4f };
            _choicesContainer.SetSize(cw - 8f, choicesH - 8f);
            ClipComponent(_choicesContainer);
            _choicesInner = new GComponent();
            _choicesContainer.AddChild(_choicesInner);
            _leftCard.AddChild(_choicesContainer);

            // Bottom Snapshot Status + Scene Jump CTA Button
            float jumpY = h - jumpAreaH;
            _detailSnapHint = MakeLabel(pad, jumpY, cw, 20f, 12, ColDarkText, AlignType.Center, true);
            _leftCard.AddChild(_detailSnapHint);

            _btnJump = MakeButton("", cw, 46f, ColOrange, ColLightText, 18, OnJumpClicked);
            _btnJump.SetXY(pad, jumpY + 24f);
            _leftCard.AddChild(_btnJump);
        }

        private static void BuildCenterPane(GComponent parent, float x, float y, float w, float h)
        {
            _centerPane = new GComponent { x = x, y = y };
            _centerPane.SetSize(w, h);
            _centerPane.AddChild(MakeRect(w, h, ColCanvasBg, ColBorder, 2));
            parent.AddChild(_centerPane);

            // Sub-group pill bar at top of center canvas
            float barH = 40f;
            var barBg = MakeRect(w - 4f, barH, ColSlate, ColBorder, 0);
            barBg.SetXY(2f, 2f);
            _centerPane.AddChild(barBg);

            _subGroupBar = new GComponent { x = 6f, y = 4f };
            _subGroupBar.SetSize(w - 12f, barH - 4f);
            ClipComponent(_subGroupBar);
            _subGroupInner = new GComponent();
            _subGroupBar.AddChild(_subGroupInner);
            _centerPane.AddChild(_subGroupBar);

            // Main Viewport Clip Area
            float navW = 34f;
            float vpY = barH + 4f;
            float vpW = w - navW - 6f;
            float vpH = h - vpY - 4f;

            _viewportClip = new GComponent { x = 2f, y = vpY };
            _viewportClip.SetSize(vpW, vpH);
            ClipComponent(_viewportClip);
            _centerPane.AddChild(_viewportClip);

            // Interactive hit background for drag-pan & wheel-zoom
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

            // Drag-pan & Mouse-wheel zoom handlers
            _viewportClip.onTouchBegin.Add(ctx =>
            {
                if (_activeRoute == "overview") return;
                _isDragging = true;
                _dragStartMouse = Stage.inst.touchPosition;
                _dragStartPan = _pan;
                ctx.CaptureTouch();
            });
            _viewportClip.onTouchMove.Add(_ =>
            {
                if (!_isDragging || _activeRoute == "overview") return;
                var delta = Stage.inst.touchPosition - _dragStartMouse;
                _pan = _dragStartPan + delta;
                ApplyPanZoom();
            });
            _viewportClip.onTouchEnd.Add(_ => { _isDragging = false; });

            _viewportClip.onRollOver.Add(_ => { });
            Stage.inst.onMouseWheel.Add(OnStageMouseWheel);

            // Right-edge Yuzusoft Vertical Navigation Track
            float navX = w - navW - 2f;
            var navBg = MakeRect(navW, vpH, ColSlate, ColBorder, 1);
            navBg.SetXY(navX, vpY);
            _centerPane.AddChild(navBg);

            var btnTop = MakeButton("▲", 28f, 26f, ColSlateLight, ColLightText, 12, () => { _pan.y = 20f; ApplyPanZoom(); });
            btnTop.SetXY(navX + 3f, vpY + 6f);
            _centerPane.AddChild(btnTop);

            var btnUp = MakeButton("△", 28f, 26f, ColSlateLight, ColLightText, 12, () => { _pan.y += 180f; ApplyPanZoom(); });
            btnUp.SetXY(navX + 3f, vpY + 36f);
            _centerPane.AddChild(btnUp);

            var btnCenter = MakeButton("◎", 28f, 26f, ColOrange, ColLightText, 14, LocateCurrentNode);
            btnCenter.SetXY(navX + 3f, vpY + 68f);
            _centerPane.AddChild(btnCenter);

            var btnDown = MakeButton("▽", 28f, 26f, ColSlateLight, ColLightText, 12, () => { _pan.y -= 180f; ApplyPanZoom(); });
            btnDown.SetXY(navX + 3f, vpY + vpH - 64f);
            _centerPane.AddChild(btnDown);

            var btnBottom = MakeButton("▼", 28f, 26f, ColSlateLight, ColLightText, 12, () =>
            {
                _pan.y = -Mathf.Max(0f, _graphContentH * _zoom - _viewportClip.height + 40f);
                ApplyPanZoom();
            });
            btnBottom.SetXY(navX + 3f, vpY + vpH - 34f);
            _centerPane.AddChild(btnBottom);

            _scrollTrackY = vpY + 102f;
            _scrollTrackH = Mathf.Max(60f, vpH - 174f);
            var trackLine = MakeRect(4f, _scrollTrackH, ColBorder, Color.clear, 0);
            trackLine.SetXY(navX + 15f, _scrollTrackY);
            _centerPane.AddChild(trackLine);

            _scrollThumb = MakeRect(14f, 28f, ColOrange, ColBorder, 1);
            _scrollThumb.SetXY(navX + 10f, _scrollTrackY);
            _centerPane.AddChild(_scrollThumb);
        }

        private static void BuildRightSidebar(GComponent parent, float x, float y, float w, float h)
        {
            _rightSidebar = new GComponent { x = x, y = y };
            _rightSidebar.SetSize(w, h);
            _rightSidebar.AddChild(MakeRect(w, h, ColCreamDark, ColBorder, 2));
            parent.AddChild(_rightSidebar);

            float pad = 10f;
            float cw = w - pad * 2f;

            // Route Tabs List (top ~56% of sidebar)
            float returnH = 44f;
            float minimapH = Mathf.Clamp(h * 0.28f, 150f, 220f);
            float tabsH = Mathf.Max(180f, h - minimapH - returnH - 36f);

            _routeTabsContainer = new GComponent { x = pad, y = 10f };
            _routeTabsContainer.SetSize(cw, tabsH);
            ClipComponent(_routeTabsContainer);
            _routeTabsInner = new GComponent();
            _routeTabsContainer.AddChild(_routeTabsInner);
            _rightSidebar.AddChild(_routeTabsContainer);

            // Mini-Map Box (Yuzusoft style)
            float mmY = 10f + tabsH + 8f;
            _minimapBox = new GComponent { x = pad, y = mmY };
            _minimapBox.SetSize(cw, minimapH);
            _minimapBox.AddChild(MakeRect(cw, minimapH, ColSlate, ColBorder, 2));

            var mmTitle = MakeLabel(8f, 4f, cw - 16f, 20f, 13, ColAmber, AlignType.Left, true);
            mmTitle.name = "mm_title";
            _minimapBox.AddChild(mmTitle);

            _minimapDotsLayer = new GComponent { x = 6f, y = 26f };
            _minimapDotsLayer.SetSize(cw - 12f, minimapH - 32f);
            ClipComponent(_minimapDotsLayer);
            _minimapBox.AddChild(_minimapDotsLayer);

            _minimapViewportRect = MakeRect(40f, 30f, new Color(ColOrange.r, ColOrange.g, ColOrange.b, 0.22f), ColOrange, 1);
            _minimapDotsLayer.AddChild(_minimapViewportRect);

            _minimapDotsLayer.onTouchBegin.Add(OnMinimapClick);
            _minimapDotsLayer.onTouchMove.Add(OnMinimapClick);
            _rightSidebar.AddChild(_minimapBox);

            // Bottom Return Button
            _btnReturnBottom = MakeButton("", cw, returnH, ColSlate, ColLightText, 16, Close);
            _btnReturnBottom.SetXY(pad, h - returnH - 10f);
            _rightSidebar.AddChild(_btnReturnBottom);
        }

        private static void OnStageMouseWheel(EventContext ctx)
        {
            if (!IsOpen) return;
            float delta = ctx.inputEvent.mouseWheelDelta;
            if (Mathf.Approximately(delta, 0f)) return;
            var mouse = Stage.inst.touchPosition;

            // 1. Scroll choices list on left card
            if (IsMouseInside(_choicesContainer, mouse))
            {
                float maxScroll = Mathf.Max(0f, _choicesContentH - _choicesContainer.height);
                _choicesScrollY = Mathf.Clamp(_choicesScrollY + delta * 36f, 0f, maxScroll);
                if (_choicesInner != null) _choicesInner.y = -_choicesScrollY;
                return;
            }
            // 2. Horizontal scroll sub-group pill bar (e.g., Day1..Day30)
            if (IsMouseInside(_subGroupBar, mouse))
            {
                float maxScroll = Mathf.Max(0f, _subBarContentW - _subGroupBar.width);
                _subBarScrollX = Mathf.Clamp(_subBarScrollX + delta * 70f, 0f, maxScroll);
                if (_subGroupInner != null) _subGroupInner.x = -_subBarScrollX;
                return;
            }
            // 3. Scroll route tabs on right sidebar
            if (IsMouseInside(_routeTabsContainer, mouse))
            {
                float maxScroll = Mathf.Max(0f, _tabsContentH - _routeTabsContainer.height);
                _tabsScrollY = Mathf.Clamp(_tabsScrollY + delta * 36f, 0f, maxScroll);
                if (_routeTabsInner != null) _routeTabsInner.y = -_tabsScrollY;
                return;
            }
            // 4. Scroll Overview grid
            if (_activeRoute == "overview" && IsMouseInside(_overviewLayer, mouse))
            {
                float maxScroll = Mathf.Max(0f, _overviewContentH - _overviewLayer.height);
                _overviewScrollY = Mathf.Clamp(_overviewScrollY + delta * 48f, 0f, maxScroll);
                if (_overviewInner != null) _overviewInner.y = -_overviewScrollY;
                return;
            }
            // 5. Zoom center flowchart canvas
            if (_activeRoute == "overview" || _viewportClip == null) return;
            var pos = _viewportClip.GlobalToLocal(mouse);
            if (pos.x < 0f || pos.y < 0f || pos.x > _viewportClip.width || pos.y > _viewportClip.height) return;

            float oldZoom = _zoom;
            _zoom = Mathf.Clamp(_zoom - delta * 0.08f, 0.50f, 1.45f);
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
            float mx = Mathf.Clamp01(local.x / Mathf.Max(1f, _minimapDotsLayer.width));
            float my = Mathf.Clamp01(local.y / Mathf.Max(1f, _minimapDotsLayer.height));

            float targetGraphX = mx * _graphContentW;
            float targetGraphY = my * _graphContentH;
            _pan.x = _viewportClip.width * 0.5f - targetGraphX * _zoom;
            _pan.y = _viewportClip.height * 0.5f - targetGraphY * _zoom;
            ApplyPanZoom();
        }

        private static void RefreshAll()
        {
            if (_root == null || _root.isDisposed || !StoryGraphStore.IsLoaded) return;
            StoryTreeRuntime.SyncFromLiveSave();
            RefreshHeader();
            RefreshRouteTabs();
            RefreshSubGroupBar();
            RefreshCenterContent();
            RefreshDetailCard();
        }

        private static void RefreshHeader()
        {
            _headerTitle.text = StoryTreeLocalization.Get("window_title");
            int total = StoryGraphStore.Graph.Nodes.Count;
            int visited = StoryTreeRuntime.CountVisitedIn(StoryGraphStore.Graph.Nodes);
            int pct = total > 0 ? Mathf.RoundToInt(visited * 100f / total) : 0;
            _headerProgress.text = string.Format(StoryTreeLocalization.Get("progress"), visited, total, pct);

            SetButtonText(_btnSpoiler, StoryTreeLocalization.Get(_spoilerMask ? "spoiler_on" : "spoiler_off"));
            SetButtonBg(_btnSpoiler, _spoilerMask ? ColSlateLight : ColAmber);

            SetButtonText(_btnForceJump, StoryTreeLocalization.Get(_allowForceJump ? "force_on" : "force_off"));
            SetButtonBg(_btnForceJump, _allowForceJump ? ColCrimson : ColSlateLight);

            SetButtonText(_btnLocate, StoryTreeLocalization.Get("locate_current"));
            SetButtonText(_btnReturnBottom, "↩ " + StoryTreeLocalization.Get("return_btn"));
            if (_minimapBox.GetChild("mm_title") is GTextField mmTitle)
            {
                mmTitle.text = "★ " + StoryTreeLocalization.Get("minimap");
            }
        }

        private static void RefreshRouteTabs()
        {
            _routeTabsInner.RemoveChildren(0, -1, true);
            float w = _routeTabsContainer.width - 4f;
            float y = 0f;
            float btnH = 38f;
            float gap = 5f;

            // Overview Tab
            AddRouteTab("overview", StoryTreeLocalization.RouteName("overview"),
                StoryTreeRuntime.CountVisitedIn(StoryGraphStore.Graph.Nodes),
                StoryGraphStore.Graph.Nodes.Count, ColOrange, w, btnH, ref y, gap);

            // 8 Route Tabs
            foreach (var r in StoryGraphStore.Graph.Routes)
            {
                StoryGraphStore.ByRoute.TryGetValue(r.Id, out var rnodes);
                int v = StoryTreeRuntime.CountVisitedIn(rnodes);
                AddRouteTab(r.Id, StoryTreeLocalization.RouteName(r.Id), v, r.Count, RouteAccentColor(r.Id), w, btnH, ref y, gap);
            }
            _tabsContentH = y;
            _tabsScrollY = Mathf.Clamp(_tabsScrollY, 0f, Mathf.Max(0f, _tabsContentH - _routeTabsContainer.height));
            _routeTabsInner.y = -_tabsScrollY;
        }

        private static void AddRouteTab(string routeId, string label, int visited, int total, Color accent, float w, float h, ref float y, float gap)
        {
            bool active = _activeRoute == routeId;
            var tab = new GComponent { x = 0f, y = y };
            tab.SetSize(w, h);
            tab.AddChild(MakeRect(w, h, active ? ColOrange : ColCream, ColBorder, 2));

            var strip = MakeRect(7f, h - 4f, active ? ColGoldRing : accent, Color.clear, 0);
            strip.SetXY(2f, 2f);
            tab.AddChild(strip);

            string prefix = active ? "▶ " : "";
            var tf = MakeLabel(14f, 6f, w - 76f, h - 12f, 15, active ? ColLightText : ColDarkText, AlignType.Left, true);
            tf.text = prefix + label;
            tab.AddChild(tf);

            var cnt = MakeLabel(w - 64f, 9f, 58f, h - 18f, 12, active ? ColLightText : new Color(0.35f, 0.38f, 0.42f, 1f), AlignType.Right, true);
            cnt.text = $"{visited}/{total}";
            tab.AddChild(cnt);

            tab.onClick.Add(() =>
            {
                SelectRoute(routeId, null);
            });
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
                if (!string.IsNullOrEmpty(subGroupId) && rInfo != null && rInfo.SubGroups.Any(s => s.Id == subGroupId))
                {
                    _activeSubGroup = subGroupId;
                }
                else
                {
                    _activeSubGroup = rInfo?.SubGroups.FirstOrDefault()?.Id ?? "";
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
                                    ?? ActiveSubNodes.FirstOrDefault(StoryTreeRuntime.IsNodeVisited)
                                    ?? ActiveSubNodes[0];
                }
                CenterOnNode(_selectedNode.Id);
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
                var tip = MakeLabel(8f, 6f, _subGroupBar.width - 16f, 24f, 14, ColCream, AlignType.Left, true);
                tip.text = StoryTreeLocalization.Get("overview_tip");
                _subGroupInner.AddChild(tip);
                _subBarContentW = _subGroupBar.width;
                return;
            }

            var rInfo = StoryGraphStore.Graph.Routes.FirstOrDefault(r => r.Id == _activeRoute);
            if (rInfo == null) return;

            float x = 2f;
            foreach (var sg in rInfo.SubGroups)
            {
                bool active = sg.Id == _activeSubGroup;
                string key = _activeRoute + "|" + sg.Id;
                StoryGraphStore.ByRouteSubGroup.TryGetValue(key, out var sgNodes);
                int v = StoryTreeRuntime.CountVisitedIn(sgNodes);

                string display = StoryTreeRuntime.ResolveCharacterDisplayName(sg.Id);
                string text = $"{display} ({v}/{sg.Count})";
                float pillW = Mathf.Clamp(LocalizedText.EstimateTextWidth(text, 13) + 22f, 84f, 220f);

                var pill = MakeButton(text, pillW, 30f, active ? ColOrange : ColSlateLight, ColLightText, 13, () =>
                {
                    SelectRoute(_activeRoute, sg.Id);
                });
                pill.SetXY(x, 2f);
                _subGroupInner.AddChild(pill);
                x += pillW + 6f;
            }
            _subBarContentW = x + 12f;
        }

        private static void RefreshCenterContent()
        {
            _graphLayer.RemoveChildren(0, -1, true);
            _overviewInner.RemoveChildren(0, -1, true);
            ActiveNodeCenters.Clear();
            ActiveNodeViews.Clear();
            ActiveSubNodes.Clear();

            if (_activeRoute == "overview")
            {
                _graphLayer.visible = false;
                _overviewLayer.visible = true;
                BuildOverviewCards();
                RefreshMinimap();
                return;
            }

            _graphLayer.visible = true;
            _overviewLayer.visible = false;

            string key = _activeRoute + "|" + _activeSubGroup;
            if (!StoryGraphStore.ByRouteSubGroup.TryGetValue(key, out var nodes) || nodes == null || nodes.Count == 0)
            {
                RefreshMinimap();
                return;
            }

            ActiveSubNodes.AddRange(nodes);

            // Compute normalized bounding coordinates
            float minCol = nodes.Min(n => n.Col);
            float maxCol = nodes.Max(n => n.Col);
            int maxRow = nodes.Max(n => n.Row);

            _graphContentW = Mathf.Max(_viewportClip.width, (maxCol - minCol + 1f) * CellX + GraphPadX * 2f);
            _graphContentH = Mathf.Max(_viewportClip.height, (maxRow + 1) * CellY + GraphPadY * 2f);

            foreach (var n in nodes)
            {
                float cx = GraphPadX + (n.Col - minCol) * CellX + NodeW * 0.5f;
                float cy = GraphPadY + n.Row * CellY + NodeH * 0.5f;
                ActiveNodeCenters[n.Id] = new Vector2(cx, cy);
            }

            // 1. Draw subtle grid dots / layer guide lines
            for (int r = 0; r <= maxRow; r++)
            {
                float ly = GraphPadY + r * CellY + NodeH * 0.5f;
                var guide = MakeRect(_graphContentW - 40f, 1f, new Color(1f, 1f, 1f, 0.045f), Color.clear, 0);
                guide.SetXY(20f, ly);
                _graphLayer.AddChild(guide);
            }

            // 2. Draw directed edges FIRST (behind node pills)
            var edgeLayer = new GComponent();
            _graphLayer.AddChild(edgeLayer);
            var idSet = new HashSet<string>(nodes.Select(n => n.Id), StringComparer.Ordinal);

            foreach (var n in nodes)
            {
                bool srcVisited = StoryTreeRuntime.IsNodeVisited(n);
                bool srcSelected = _selectedNode != null && _selectedNode.Id == n.Id;
                var pFrom = ActiveNodeCenters[n.Id];

                foreach (var e in n.Edges)
                {
                    if (!idSet.Contains(e.To)) continue;
                    var pTo = ActiveNodeCenters[e.To];
                    bool dstVisited = StoryGraphStore.ById.TryGetValue(e.To, out var dstNode) && StoryTreeRuntime.IsNodeVisited(dstNode);
                    bool highlight = srcSelected || (srcVisited && dstVisited);
                    Color lineCol = srcSelected ? ColGoldRing : (highlight ? ColOrange : new Color(0.40f, 0.45f, 0.52f, 0.72f));
                    float thickness = srcSelected ? 3f : (highlight ? 2.5f : 1.5f);

                    DrawOrthogonalArrow(edgeLayer, pFrom, pTo, lineCol, thickness);
                }
            }

            // 3. Draw node pills
            foreach (var n in nodes)
            {
                var c = ActiveNodeCenters[n.Id];
                var pill = BuildNodePill(n);
                pill.SetXY(c.x - NodeW * 0.5f, c.y - NodeH * 0.5f);
                _graphLayer.AddChild(pill);
                ActiveNodeViews[n.Id] = pill;
            }

            ApplyPanZoom();
            RefreshMinimap();
        }

        private static void BuildOverviewCards()
        {
            float pad = 16f;
            float gap = 14f;
            float cols = 2f;
            float cardW = Mathf.Max(220f, (_overviewLayer.width - pad * 2f - gap) / cols);
            float cardH = 122f;

            for (int i = 0; i < StoryGraphStore.Graph.Routes.Count; i++)
            {
                var r = StoryGraphStore.Graph.Routes[i];
                int col = i % 2;
                int row = i / 2;
                float cx = pad + col * (cardW + gap);
                float cy = pad + row * (cardH + gap);

                StoryGraphStore.ByRoute.TryGetValue(r.Id, out var rnodes);
                int visited = StoryTreeRuntime.CountVisitedIn(rnodes);
                int pct = r.Count > 0 ? Mathf.RoundToInt(visited * 100f / r.Count) : 0;
                Color accent = RouteAccentColor(r.Id);

                var card = new GComponent { x = cx, y = cy };
                card.SetSize(cardW, cardH);
                card.AddChild(MakeRect(cardW, cardH, ColCream, ColBorder, 2));

                var accentBar = MakeRect(cardW - 4f, 8f, accent, Color.clear, 0);
                accentBar.SetXY(2f, 2f);
                card.AddChild(accentBar);

                var title = MakeLabel(14f, 16f, cardW - 100f, 28f, 18, ColDarkText, AlignType.Left, true);
                title.text = StoryTreeLocalization.RouteName(r.Id);
                card.AddChild(title);

                var countTf = MakeLabel(cardW - 96f, 18f, 84f, 24f, 14, ColOrange, AlignType.Right, true);
                countTf.text = $"{visited} / {r.Count}";
                card.AddChild(countTf);

                // Progress Bar
                float barW = cardW - 28f;
                var barTrack = MakeRect(barW, 12f, ColSlate, ColBorder, 1);
                barTrack.SetXY(14f, 48f);
                card.AddChild(barTrack);

                if (pct > 0)
                {
                    var barFill = MakeRect(Mathf.Max(6f, barW * pct / 100f), 10f, accent, Color.clear, 0);
                    barFill.SetXY(15f, 49f);
                    card.AddChild(barFill);
                }

                // Sub-group preview summary
                string subs = string.Join(" · ", r.SubGroups.Take(5).Select(s => StoryTreeRuntime.ResolveCharacterDisplayName(s.Id)));
                if (r.SubGroups.Count > 5) subs += " …";
                var subTf = MakeLabel(14f, 68f, cardW - 28f, 42f, 13, new Color(0.32f, 0.35f, 0.40f, 1f), AlignType.Left, false);
                subTf.text = subs;
                card.AddChild(subTf);

                string targetRoute = r.Id;
                card.onClick.Add(() => SelectRoute(targetRoute, null));
                _overviewInner.AddChild(card);
            }
            int rows = (StoryGraphStore.Graph.Routes.Count + 1) / 2;
            _overviewContentH = pad * 2f + rows * (cardH + gap);
            _overviewScrollY = 0f;
            _overviewInner.y = 0f;
        }

        private static GComponent BuildNodePill(StoryNodeData node)
        {
            bool visited = StoryTreeRuntime.IsNodeVisited(node);
            bool isCurrent = StoryTreeRuntime.IsCurrentNode(node);
            bool isSelected = _selectedNode != null && _selectedNode.Id == node.Id;
            bool hasSnap = StoryTreeRuntime.HasSnapshot(node);
            bool masked = _spoilerMask && !visited && !isCurrent;

            Color fill = isCurrent ? ColOrange : (visited ? ColCream : ColSlateLight);
            Color border = isSelected ? ColGoldRing : (isCurrent ? ColCream : ColBorder);
            int borderW = isSelected ? 3 : 2;
            Color textCol = isCurrent ? ColLightText : (visited ? ColDarkText : ColMutedText);

            var pill = new GComponent();
            pill.SetSize(NodeW, NodeH);
            pill.AddChild(MakeRect(NodeW, NodeH, fill, border, borderW));

            // Left Kind Accent Strip
            Color kindCol = KindAccentColor(node.Kind);
            var strip = MakeRect(6f, NodeH - 6f, kindCol, Color.clear, 0);
            strip.SetXY(3f, 3f);
            pill.AddChild(strip);

            // Title text
            string displayTitle = masked ? "???" : FormatNodeTitle(node);
            var tf = MakeLabel(14f, 5f, NodeW - 36f, 22f, 14, textCol, AlignType.Left, true);
            tf.text = displayTitle;
            pill.AddChild(tf);

            // Subtitle (kind + day/choices badge)
            string subText = StoryTreeLocalization.KindName(node.Kind);
            if (!masked && node.Day > 0) subText += $" · D{node.Day}";
            if (!masked && node.Choices.Count > 0) subText += $" · ⑂{node.Choices.Count}";
            var subTf = MakeLabel(14f, 27f, NodeW - 36f, 16f, 11, isCurrent ? ColCream : ColMutedText, AlignType.Left, true);
            subTf.text = subText;
            pill.AddChild(subTf);

            // Snapshot indicator dot (top-right)
            if (hasSnap)
            {
                var dot = MakeRect(10f, 10f, ColTeal, ColCream, 1);
                dot.SetXY(NodeW - 16f, 6f);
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

                if (isDouble && (StoryTreeRuntime.HasSnapshot(node) || _allowForceJump))
                {
                    OnJumpClicked();
                }
            });

            return pill;
        }

        private static void DrawOrthogonalArrow(GComponent layer, Vector2 fromCenter, Vector2 toCenter, Color color, float thickness)
        {
            float sx = fromCenter.x;
            float sy = fromCenter.y + NodeH * 0.5f;
            float ex = toCenter.x;
            float ey = toCenter.y - NodeH * 0.5f;

            if (ey >= sy - 4f)
            {
                // Standard top-to-bottom Yuzusoft elbow connector
                float midY = (sy + ey) * 0.5f;
                AddSegment(layer, sx, sy, sx, midY, color, thickness);
                AddSegment(layer, sx, midY, ex, midY, color, thickness);
                AddSegment(layer, ex, midY, ex, ey - 6f, color, thickness);
                AddArrowHeadDown(layer, ex, ey, color);
            }
            else
            {
                // Back-edge / hub loop: subtle side arc along right side
                float sideX = Mathf.Max(sx, ex) + NodeW * 0.5f + 16f;
                AddSegment(layer, sx + NodeW * 0.5f, fromCenter.y, sideX, fromCenter.y, new Color(color.r, color.g, color.b, 0.45f), 1.5f);
                AddSegment(layer, sideX, fromCenter.y, sideX, toCenter.y, new Color(color.r, color.g, color.b, 0.45f), 1.5f);
                AddSegment(layer, sideX, toCenter.y, ex + NodeW * 0.5f, toCenter.y, new Color(color.r, color.g, color.b, 0.45f), 1.5f);
            }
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
            // Clean pixel arrowhead (3 stepped horizontal bars)
            var b1 = MakeRect(10f, 2f, color, Color.clear, 0); b1.SetXY(tipX - 5f, tipY - 6f); layer.AddChild(b1);
            var b2 = MakeRect(6f, 2f, color, Color.clear, 0); b2.SetXY(tipX - 3f, tipY - 4f); layer.AddChild(b2);
            var b3 = MakeRect(2f, 2f, color, Color.clear, 0); b3.SetXY(tipX - 1f, tipY - 2f); layer.AddChild(b3);
        }

        private static void RefreshDetailCard()
        {
            var node = _selectedNode;
            if (node == null)
            {
                _detailTitle.text = "---";
                _detailMeta.text = "";
                _detailExcerpt.text = "";
                _choicesInner.RemoveChildren(0, -1, true);
                SetButtonText(_btnJump, StoryTreeLocalization.Get("jump_locked"));
                SetButtonBg(_btnJump, ColSlateLight);
                return;
            }

            bool visited = StoryTreeRuntime.IsNodeVisited(node);
            bool isCurrent = StoryTreeRuntime.IsCurrentNode(node);
            bool hasSnap = StoryTreeRuntime.HasSnapshot(node);
            bool masked = _spoilerMask && !visited && !isCurrent;

            string charName = StoryTreeRuntime.ResolveCharacterDisplayName(node.Character);
            _detailTitle.text = masked ? "???" : FormatNodeTitle(node);
            string meta = $"{StoryTreeLocalization.RouteName(node.Route)} · {StoryTreeLocalization.KindName(node.Kind)}";
            if (!masked && !string.IsNullOrEmpty(charName)) meta += " · " + charName;
            if (!masked && node.Day > 0) meta += " · " + LocalizedText.Day(PersonaNameStore.GetCurrentLanguageCode(), node.Day);
            _detailMeta.text = meta;

            // Portrait preview
            if (masked)
            {
                _detailPortraitImg.visible = false;
                _detailPortraitFallback.visible = true;
                _detailPortraitFallback.text = "LOCKED // ???";
            }
            else
            {
                Sprite sprite = StoryTreeRuntime.ResolveCharacterPortrait(node.Character);
                if (sprite != null && sprite.texture != null)
                {
                    _detailPortraitImg.texture = new NTexture(sprite);
                    _detailPortraitImg.visible = true;
                    _detailPortraitFallback.visible = false;
                }
                else
                {
                    _detailPortraitImg.visible = false;
                    _detailPortraitFallback.visible = true;
                    _detailPortraitFallback.text = string.IsNullOrEmpty(charName) ? node.YarnTitle : $"[ {charName} ]";
                }
            }

            // Dialogue excerpt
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
                    _detailExcerpt.text = $"[{node.YarnTitle}]\n{node.File}";
                }
                else
                {
                    _detailExcerpt.text = string.IsNullOrEmpty(speaker) ? $"「{line}」" : $"【{speaker}】\n「{line}」";
                }
            }

            // Choices list (clickable to navigate to target branch!)
            _choicesInner.RemoveChildren(0, -1, true);
            _choicesScrollY = 0f;
            _choicesInner.y = 0f;
            float cw = _choicesContainer.width - 8f;
            float cy = 4f;

            var chHeader = MakeLabel(6f, cy, cw - 12f, 20f, 13, ColOrange, AlignType.Left, true);
            chHeader.text = "▸ " + StoryTreeLocalization.Get("choices_header");
            _choicesInner.AddChild(chHeader);
            cy += 24f;

            if (masked)
            {
                var l = MakeLabel(8f, cy, cw - 16f, 22f, 13, ColMutedText, AlignType.Left, true);
                l.text = "???";
                _choicesInner.AddChild(l);
                cy += 26f;
            }
            else if (node.Choices == null || node.Choices.Count == 0)
            {
                var l = MakeLabel(8f, cy, cw - 16f, 22f, 13, ColMutedText, AlignType.Left, true);
                l.text = StoryTreeLocalization.Get("no_choices");
                _choicesInner.AddChild(l);
                cy += 26f;
            }
            else
            {
                for (int i = 0; i < node.Choices.Count; i++)
                {
                    var ch = node.Choices[i];
                    string cText = StoryTreeRuntime.ResolveLocalizedLine(ch.LineId, ch.Fallback);
                    if (!string.IsNullOrEmpty(ch.Check)) cText = $"[{ch.Check}] " + cText;

                    var row = new GComponent { x = 4f, y = cy };
                    row.SetSize(cw - 8f, 34f);
                    bool targetExists = !string.IsNullOrEmpty(ch.Target) && StoryGraphStore.ById.ContainsKey(ch.Target);
                    row.AddChild(MakeRect(cw - 8f, 34f, targetExists ? ColCreamDark : ColCream, ColBorder, 1));

                    var tf = MakeLabel(8f, 4f, cw - 24f, 26f, 13, ColDarkText, AlignType.Left, true);
                    tf.text = $"{i + 1}. {cText}" + (targetExists ? "  →" : "");
                    row.AddChild(tf);

                    if (targetExists)
                    {
                        string targetId = ch.Target;
                        row.onClick.Add(() => NavigateToNodeId(targetId));
                    }
                    _choicesInner.AddChild(row);
                    cy += 38f;
                }
            }
            _choicesContentH = cy + 8f;

            // Snapshot Hint & Jump CTA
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
            else
            {
                _detailSnapHint.text = StoryTreeLocalization.Get("snap_missing");
                _detailSnapHint.color = ColDarkText;
            }

            if (hasSnap)
            {
                SetButtonText(_btnJump, "▶ " + StoryTreeLocalization.Get("jump_snapshot"));
                SetButtonBg(_btnJump, ColOrange);
            }
            else if (_allowForceJump)
            {
                SetButtonText(_btnJump, "⚡ " + StoryTreeLocalization.Get("jump_force"));
                SetButtonBg(_btnJump, ColCrimson);
            }
            else
            {
                SetButtonText(_btnJump, StoryTreeLocalization.Get("jump_locked"));
                SetButtonBg(_btnJump, ColSlateLight);
            }
        }

        private static void OnJumpClicked()
        {
            if (_selectedNode == null || StoryTreeRuntime.IsJumping) return;
            bool hasSnap = StoryTreeRuntime.HasSnapshot(_selectedNode);
            if (!hasSnap && !_allowForceJump)
            {
                _statusBannerText = StoryTreeLocalization.Get("snap_missing");
                RefreshDetailCard();
                return;
            }

            var target = _selectedNode;
            Close();
            StoryTreeRuntime.TryJumpToNode(target, _allowForceJump, (ok, msg) =>
            {
                if (!ok)
                {
                    _statusBannerText = string.Format(StoryTreeLocalization.Get("jump_failed"), msg);
                    Show();
                }
            });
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

        private static void CenterOnNode(string nodeId)
        {
            if (_viewportClip == null || !ActiveNodeCenters.TryGetValue(nodeId, out var c)) return;
            _pan.x = _viewportClip.width * 0.5f - c.x * _zoom;
            _pan.y = _viewportClip.height * 0.5f - c.y * _zoom;
            ApplyPanZoom();
        }

        private static void ApplyPanZoom()
        {
            if (_graphLayer == null || _viewportClip == null) return;
            float scaledW = _graphContentW * _zoom;
            float scaledH = _graphContentH * _zoom;

            float minPanX = Mathf.Min(40f, _viewportClip.width - scaledW - 40f);
            float maxPanX = 60f;
            float minPanY = Mathf.Min(40f, _viewportClip.height - scaledH - 40f);
            float maxPanY = 60f;

            _pan.x = Mathf.Clamp(_pan.x, minPanX, maxPanX);
            _pan.y = Mathf.Clamp(_pan.y, minPanY, maxPanY);

            _graphLayer.SetScale(_zoom, _zoom);
            _graphLayer.SetXY(_pan.x, _pan.y);

            UpdateScrollThumbAndMinimapRect();
        }

        private static void RefreshMinimap()
        {
            if (_minimapDotsLayer == null) return;
            // Remove all children except _minimapViewportRect
            for (int i = _minimapDotsLayer.numChildren - 1; i >= 0; i--)
            {
                var child = _minimapDotsLayer.GetChildAt(i);
                if (!ReferenceEquals(child, _minimapViewportRect))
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
            float sx = mw / Mathf.Max(1f, _graphContentW);
            float sy = mh / Mathf.Max(1f, _graphContentH);

            foreach (var n in ActiveSubNodes)
            {
                if (!ActiveNodeCenters.TryGetValue(n.Id, out var c)) continue;
                bool isCur = StoryTreeRuntime.IsCurrentNode(n);
                bool isVis = StoryTreeRuntime.IsNodeVisited(n);
                Color dotCol = isCur ? ColOrangeBright : (isVis ? ColTeal : ColMutedText);
                float sz = isCur ? 6f : 4f;
                var dot = MakeRect(sz, sz, dotCol, Color.clear, 0);
                dot.SetXY(Mathf.Clamp(c.x * sx - sz * 0.5f, 1f, mw - sz - 1f), Mathf.Clamp(c.y * sy - sz * 0.5f, 1f, mh - sz - 1f));
                _minimapDotsLayer.AddChildAt(dot, 0);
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
                float vx = (-_pan.x / _zoom) / Mathf.Max(1f, _graphContentW) * mw;
                float vy = (-_pan.y / _zoom) / Mathf.Max(1f, _graphContentH) * mh;
                float vw = (_viewportClip.width / _zoom) / Mathf.Max(1f, _graphContentW) * mw;
                float vh = (_viewportClip.height / _zoom) / Mathf.Max(1f, _graphContentH) * mh;
                _minimapViewportRect.SetXY(Mathf.Clamp(vx, 0f, Mathf.Max(0f, mw - 10f)), Mathf.Clamp(vy, 0f, Mathf.Max(0f, mh - 10f)));
                _minimapViewportRect.SetSize(Mathf.Clamp(vw, 14f, mw), Mathf.Clamp(vh, 14f, mh));
            }
        }

        private static string FormatNodeTitle(StoryNodeData node)
        {
            if (node == null) return "";
            string t = node.Id;
            if (t.Length > 26) t = t.Substring(0, 25) + "…";
            return t;
        }

        private static Color RouteAccentColor(string routeId)
        {
            switch (routeId)
            {
                case "main_days": return ColOrange;
                case "main_news": return ColCrimson;
                case "election": return ColAmber;
                case "desert": return new Color(0.76f, 0.52f, 0.30f, 1f);
                case "overseer": return ColTeal;
                case "leftwing": return new Color(0.80f, 0.32f, 0.28f, 1f);
                case "idol_report": return new Color(0.74f, 0.42f, 0.68f, 1f);
                case "minor": return new Color(0.42f, 0.58f, 0.78f, 1f);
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
                case "logic": return new Color(0.45f, 0.50f, 0.58f, 1f);
                default: return new Color(0.36f, 0.60f, 0.78f, 1f);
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
