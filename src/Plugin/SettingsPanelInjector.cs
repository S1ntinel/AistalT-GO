using System;
using System.Collections.Generic;
using System.IO;
using FairyGUI;
using UnityEngine;

namespace L1nkO.PersonaRenamer
{
    public static class SettingsPanelInjector
    {
        private const string RowName = "L1nkO_PersonaRenameRow";

        private static readonly Dictionary<string, Texture2D> IconCache =
            new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);

        public static void TryInject(GComponent panel, Action<string> log)
        {
            if (panel == null) return;

            try
            {
                var streamerSwitch = FindChildRecursive(panel, "Btn_SwitchStreamer");
                var streamerOption = FindChildRecursive(panel, "Btn_StreamerOption");
                if (streamerSwitch == null || streamerOption == null)
                {
                    log?.Invoke("[SettingsInjector] 未找到 Btn_SwitchStreamer 或 Btn_StreamerOption，跳过注入。");
                    return;
                }

                var container = streamerOption.parent ?? panel;
                var existing = container.GetChild(RowName) as GComponent;
                if (existing != null)
                {
                    RefreshRowInputs(existing);
                    return;
                }

                // 读取原版控件几何与字体参数，按当前设计分辨率自适应
                var streamerLabel = FindRowLabel(container, streamerSwitch);
                var optionLabel = FindRowLabel(container, streamerOption);
                var sampleLabel = streamerLabel ?? optionLabel;
                var showcaseBg = FindChildRecursive(container, "BG_ShowCase");
                var gameplayGroup = streamerSwitch.group ?? (container.GetChild("Gameplay") as GGroup);

                string fontName = sampleLabel != null ? sampleLabel.textFormat.font : null;
                int baseFontSize = (sampleLabel != null && sampleLabel.textFormat.size > 0) ? sampleLabel.textFormat.size : 34;
                Color textColor = sampleLabel != null ? sampleLabel.textFormat.color : new Color(0.18f, 0.18f, 0.18f, 1f);

                // 左右边界严格对齐「主播模式 / 屏蔽词表」正文主列，绝不以超宽背景图算右边缘
                float leftX = sampleLabel != null ? sampleLabel.x : (streamerSwitch.x - 420f);
                float rightEdge = Math.Max(streamerSwitch.x + streamerSwitch.width, streamerOption.x + streamerOption.width);

                // 防止在异常分辨率下超出面板外框
                float panelMaxRight = container.width > 200f ? container.width - 120f : rightEdge;
                rightEdge = Math.Min(rightEdge, panelMaxRight);

                float rowWidth = Math.Max(680f, rightEdge - leftX);
                float controlH = Mathf.Clamp(streamerSwitch.height > 10f ? streamerSwitch.height : 50f, 44f, 58f);
                float rowH = controlH + 8f;

                // 计算合理下移量，让「主播模式 → 人格名称 → 屏蔽词表」三行等距，同时避免预览框撞底边
                float origGap = Math.Max(64f, streamerOption.y - streamerSwitch.y);
                float shiftY = Mathf.Clamp(origGap * 0.85f, controlH + 22f, 92f);
                ShiftLowerControls(container, streamerOption, gameplayGroup, shiftY);

                // 将新增行放在「主播模式」与下移后的「屏蔽词表」正中
                float swBottom = streamerSwitch.y + streamerSwitch.height;
                float optTop = streamerOption.y;
                float rowY = swBottom + Math.Max(8f, (optTop - swBottom - rowH) * 0.5f);

                var row = new GComponent
                {
                    name = RowName,
                    x = leftX,
                    y = rowY,
                    width = rowWidth,
                    height = rowH
                };

                // 仅跟随 Gameplay 标签页显示，不受主播模式开关 IsStreamer 影响
                if (gameplayGroup != null)
                {
                    row.group = gameplayGroup;
                }
                else
                {
                    CopyDisplayGear(streamerSwitch, row);
                }

                // 1. 左侧标签（按当前语言本地化并自适应宽/字号，绝不裁切）
                string titleText = PersonaNameStore.GetSettingsRowTitle();
                string resetLabel = PersonaNameStore.GetSettingsResetLabel();
                int btnFontSize = Mathf.Clamp((int)Math.Round(baseFontSize * 0.72f), 18, 28);

                float estTitleW = EstimateTextWidth(titleText, baseFontSize) + 14f;
                float titleW = Mathf.Clamp(Math.Max(baseFontSize * 4.6f, estTitleW), 148f, rowWidth * 0.28f);
                int titleFontSize = FitFontSize(titleText, titleW - 8f, baseFontSize, 18);

                var titleField = new GTextField
                {
                    name = "Lbl_PersonaTitle",
                    x = 0f,
                    y = 0f,
                    width = titleW,
                    height = rowH,
                    autoSize = AutoSizeType.Shrink,
                    singleLine = true,
                    align = AlignType.Left,
                    verticalAlign = VertAlignType.Middle,
                    text = titleText
                };
                var tf = titleField.textFormat;
                if (!string.IsNullOrEmpty(fontName)) tf.font = fontName;
                tf.size = titleFontSize;
                tf.color = textColor;
                titleField.textFormat = tf;
                row.AddChild(titleField);

                // 2. 右侧：[4 组 头像+命名框] + [重置] 像素按钮（全程游戏内静默操作，无外部弹窗）
                float estResetW = EstimateTextWidth(resetLabel, btnFontSize) + 24f;
                float resetW = Mathf.Clamp(Math.Max(baseFontSize * 2.3f, estResetW), 68f, 148f);
                int resetFontSize = FitFontSize(resetLabel, resetW - 12f, btnFontSize, 14);
                float resetGap = 10f;
                float slotsStartX = titleW + 10f;
                float slotsTotalW = Math.Max(360f, rowWidth - slotsStartX - resetW - resetGap);
                float slotGap = 10f;
                float slotW = (slotsTotalW - slotGap * 3f) / 4f;
                float iconSize = Math.Min(controlH, Math.Max(38f, slotW * 0.30f));
                float ctrlY = (rowH - controlH) * 0.5f;
                float iconY = (rowH - iconSize) * 0.5f;
                int inputFontSize = btnFontSize;

                var borderCol = new Color(0.18f, 0.18f, 0.18f, 1f);
                var iconFillCol = new Color(0.86f, 0.84f, 0.74f, 1f);
                var inputFillCol = new Color(0.95f, 0.93f, 0.85f, 1f);
                var focusFillCol = new Color(0.99f, 0.98f, 0.92f, 1f);

                for (int i = 0; i < PersonaNameStore.Slots.Length; i++)
                {
                    var slot = PersonaNameStore.Slots[i];
                    float sx = slotsStartX + i * (slotW + slotGap);

                    // 头像底框
                    var iconBg = new GGraph();
                    iconBg.SetXY(sx, iconY);
                    iconBg.SetSize(iconSize, iconSize);
                    iconBg.DrawRect(iconSize, iconSize, 2, borderCol, iconFillCol);
                    row.AddChild(iconBg);

                    // 人格头像
                    var loader = new GLoader
                    {
                        name = "Icon_" + slot.TechName,
                        x = sx + 3f,
                        y = iconY + 3f,
                        width = iconSize - 6f,
                        height = iconSize - 6f,
                        fill = FillType.Scale,
                        align = AlignType.Center,
                        verticalAlign = VertAlignType.Middle
                    };
                    var tex = LoadPersonaIcon(slot);
                    if (tex != null)
                    {
                        loader.texture = new NTexture(tex);
                    }
                    row.AddChild(loader);

                    // 命名输入框底框
                    float inputX = sx + iconSize + 4f;
                    float inputW = Math.Max(70f, slotW - iconSize - 4f);
                    var inputBg = new GGraph();
                    inputBg.SetXY(inputX, ctrlY);
                    inputBg.SetSize(inputW, controlH);
                    inputBg.DrawRect(inputW, controlH, 2, borderCol, inputFillCol);
                    row.AddChild(inputBg);

                    // 命名输入框（垂直留足行高，居中显示不裁字）
                    var input = new GTextInput
                    {
                        name = "Input_" + slot.TechName,
                        x = inputX + 6f,
                        y = ctrlY + 2f,
                        width = inputW - 12f,
                        height = controlH - 4f,
                        autoSize = AutoSizeType.None,
                        singleLine = true,
                        maxLength = 10,
                        align = AlignType.Left,
                        verticalAlign = VertAlignType.Middle,
                        promptText = PersonaNameStore.GetDefaultPersonaName(slot.Index),
                        text = PersonaNameStore.GetCustomName(slot.TechName)
                    };
                    var itf = input.textFormat;
                    if (!string.IsNullOrEmpty(fontName)) itf.font = fontName;
                    itf.size = inputFontSize;
                    itf.color = new Color(0.12f, 0.12f, 0.12f, 1f);
                    input.textFormat = itf;

                    string capturedTech = slot.TechName;
                    GGraph capturedBg = inputBg;
                    float capturedW = inputW;
                    float capturedH = controlH;

                    input.onFocusIn.Add(() =>
                    {
                        capturedBg.DrawRect(capturedW, capturedH, 2, new Color(0.82f, 0.44f, 0.16f, 1f), focusFillCol);
                    });
                    input.onChanged.Add(() =>
                    {
                        // 实时静默更新内存映射（不频繁刷盘）
                        PersonaNameStore.SetCustomName(capturedTech, input.text, persistToDisk: false);
                    });
                    input.onFocusOut.Add(() =>
                    {
                        capturedBg.DrawRect(capturedW, capturedH, 2, borderCol, inputFillCol);
                        PersonaNameStore.SetCustomName(capturedTech, input.text, persistToDisk: true);
                    });
                    input.onSubmit.Add(() =>
                    {
                        PersonaNameStore.SetCustomName(capturedTech, input.text, persistToDisk: true);
                        Stage.inst.focus = null;
                    });
                    row.AddChild(input);
                }

                // 3. 最右侧 [重置] 像素按钮（严格贴齐 rightEdge）
                float resetX = rowWidth - resetW;
                var resetBtn = CreatePixelButton(
                    "Btn_ResetNames",
                    resetLabel,
                    resetX,
                    ctrlY,
                    resetW,
                    controlH,
                    fontName,
                    resetFontSize);
                resetBtn.onClick.Add(() =>
                {
                    PersonaNameStore.ResetAll();
                    RefreshRowInputs(row);
                });
                row.AddChild(resetBtn);

                // 插在 Panel_ModManager 之下，避免遮挡 Mod 管理器弹窗
                var modMgr = container.GetChild("Panel_ModManager");
                if (modMgr != null)
                {
                    int idx = container.GetChildIndex(modMgr);
                    container.AddChildAt(row, idx);
                }
                else
                {
                    container.AddChild(row);
                }

                log?.Invoke(
                    $"[SettingsInjector] 已注入人格名称栏: row=({leftX:F0},{rowY:F0},{rowWidth:F0}x{rowH:F0}), " +
                    $"sw=({streamerSwitch.x:F0},{streamerSwitch.y:F0},{streamerSwitch.width:F0}x{streamerSwitch.height:F0}), " +
                    $"opt=({streamerOption.x:F0},{streamerOption.y:F0},{streamerOption.width:F0}x{streamerOption.height:F0}), " +
                    $"lblFont={baseFontSize}, inputFont={inputFontSize}, shiftY={shiftY:F0}, " +
                    $"showcase={(showcaseBg != null ? $"{showcaseBg.x:F0},{showcaseBg.y:F0},{showcaseBg.width:F0}x{showcaseBg.height:F0}" : "null")}");
            }
            catch (Exception ex)
            {
                log?.Invoke("[SettingsInjector] 注入设置界面异常: " + ex);
            }
        }

        public static void RefreshRowInputs(GComponent row)
        {
            if (row == null) return;

            if (row.GetChild("Lbl_PersonaTitle") is GTextField titleLbl)
            {
                titleLbl.text = PersonaNameStore.GetSettingsRowTitle();
            }

            if (row.GetChild("Btn_ResetNames") is GComponent resetBtn &&
                resetBtn.GetChild("Lbl_ResetText") is GTextField resetLbl)
            {
                resetLbl.text = PersonaNameStore.GetSettingsResetLabel();
            }

            foreach (var slot in PersonaNameStore.Slots)
            {
                if (row.GetChild("Input_" + slot.TechName) is GTextInput input)
                {
                    input.promptText = PersonaNameStore.GetDefaultPersonaName(slot.Index);
                    input.text = PersonaNameStore.GetCustomName(slot.TechName);
                }
            }
        }

        private static float EstimateTextWidth(string text, int fontSize)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            float units = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                units += c > 0x2E7F ? 1.05f : 0.62f;
            }
            return units * fontSize;
        }

        private static int FitFontSize(string text, float maxWidth, int preferredSize, int minSize)
        {
            float est = EstimateTextWidth(text, preferredSize);
            if (est <= maxWidth || est <= 1f) return preferredSize;
            int scaled = (int)Math.Floor(preferredSize * (maxWidth / est));
            return Mathf.Clamp(scaled, minSize, preferredSize);
        }

        private static GComponent CreatePixelButton(string name, string label, float x, float y, float w, float h, string fontName, int fontSize)
        {
            var btn = new GComponent
            {
                name = name,
                x = x,
                y = y,
                width = w,
                height = h,
                touchable = true
            };

            var borderCol = new Color(0.18f, 0.18f, 0.18f, 1f);
            var normalCol = new Color(0.86f, 0.84f, 0.74f, 1f);
            var hoverCol = new Color(0.94f, 0.78f, 0.44f, 1f);

            var bg = new GGraph();
            bg.SetSize(w, h);
            bg.DrawRect(w, h, 2, borderCol, normalCol);
            btn.AddChild(bg);

            var txt = new GTextField
            {
                name = "Lbl_ResetText",
                x = 0f,
                y = 0f,
                width = w,
                height = h,
                autoSize = AutoSizeType.Shrink,
                singleLine = true,
                align = AlignType.Center,
                verticalAlign = VertAlignType.Middle,
                text = label
            };
            var tf = txt.textFormat;
            if (!string.IsNullOrEmpty(fontName)) tf.font = fontName;
            tf.size = fontSize;
            tf.color = new Color(0.14f, 0.14f, 0.14f, 1f);
            txt.textFormat = tf;
            btn.AddChild(txt);

            btn.onRollOver.Add(() => bg.DrawRect(w, h, 2, borderCol, hoverCol));
            btn.onRollOut.Add(() => bg.DrawRect(w, h, 2, borderCol, normalCol));

            return btn;
        }

        private static void ShiftLowerControls(GComponent container, GObject anchorOption, GGroup gameplayGroup, float shiftY)
        {
            float thresholdY = anchorOption.y - 20f;
            var anchorGd = anchorOption.GetGear(0) as GearDisplay;
            var anchorCtrl = anchorGd != null ? anchorGd.controller : null;
            var anchorPages = anchorGd != null ? anchorGd.pages : null;

            int count = container.numChildren;
            for (int i = 0; i < count; i++)
            {
                var child = container.GetChildAt(i);
                if (child == null || child is GGroup) continue;
                if (child.name == RowName || child.name == "Btn_ReturntoHub" || child.name == "Panel_ModManager" || child.name == "bg") continue;
                if (child.y < thresholdY) continue;
                if (child.height > 260f) continue;

                if (gameplayGroup != null)
                {
                    if (child.group != gameplayGroup) continue;
                }
                else if (anchorCtrl != null && !SharesDisplayPage(child, anchorCtrl, anchorPages))
                {
                    continue;
                }

                child.y += shiftY;
            }
        }

        private static bool SharesDisplayPage(GObject obj, Controller targetCtrl, string[] targetPages)
        {
            var gd = obj.GetGear(0) as GearDisplay;
            if (gd == null || gd.controller == null || gd.controller != targetCtrl) return false;
            if (targetPages == null || gd.pages == null) return true;

            foreach (var p in gd.pages)
            {
                foreach (var tp in targetPages)
                {
                    if (string.Equals(p, tp, StringComparison.Ordinal)) return true;
                }
            }
            return false;
        }

        private static void CopyDisplayGear(GObject source, GObject target)
        {
            var srcGd = source != null ? source.GetGear(0) as GearDisplay : null;
            if (srcGd == null || srcGd.controller == null) return;

            var dstGd = target.GetGear(0) as GearDisplay;
            if (dstGd == null) return;
            dstGd.controller = srcGd.controller;
            if (srcGd.pages != null)
            {
                var copy = new string[srcGd.pages.Length];
                Array.Copy(srcGd.pages, copy, srcGd.pages.Length);
                dstGd.pages = copy;
            }
            dstGd.Apply();
        }

        private static GTextField FindRowLabel(GComponent container, GObject rightControl)
        {
            GTextField best = null;
            float bestDy = 36f;
            float centerY = rightControl.y + rightControl.height * 0.5f;

            for (int i = 0; i < container.numChildren; i++)
            {
                var child = container.GetChildAt(i);
                if (child is GTextField tf && child.x < rightControl.x - 40f)
                {
                    float cy = child.y + child.height * 0.5f;
                    float dy = Math.Abs(cy - centerY);
                    if (dy < bestDy)
                    {
                        bestDy = dy;
                        best = tf;
                    }
                }
            }
            return best;
        }

        private static GObject FindChildRecursive(GComponent root, string childName)
        {
            if (root == null) return null;
            var direct = root.GetChild(childName);
            if (direct != null) return direct;

            for (int i = 0; i < root.numChildren; i++)
            {
                if (root.GetChildAt(i) is GComponent sub)
                {
                    var found = FindChildRecursive(sub, childName);
                    if (found != null) return found;
                }
            }
            return null;
        }

        private static Texture2D LoadPersonaIcon(PersonaSlot slot)
        {
            if (IconCache.TryGetValue(slot.TechName, out var cached) && cached != null)
            {
                return cached;
            }

            string fullPath = Path.Combine(
                Application.streamingAssetsPath,
                "Mods",
                "SODefines",
                slot.IconRelativePath);

            if (!File.Exists(fullPath)) return null;

            try
            {
                byte[] bytes = File.ReadAllBytes(fullPath);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (ImageConversion.LoadImage(tex, bytes, false))
                {
                    tex.filterMode = FilterMode.Point;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    IconCache[slot.TechName] = tex;
                    return tex;
                }
            }
            catch
            {
                // Ignore icon load failure; slot stays usable without image.
            }
            return null;
        }
    }
}
