using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using FairyGUI;
using UnityEngine;

namespace L1nkO.PersonaRenamer
{
    public static class SettingsPanelInjector
    {
        private const string RowName = "L1nkO_PersonaRenameRow";
        private const float RowHeight = 52f;
        private const float ShiftAmount = 60f;

        private static readonly Dictionary<string, Texture2D> IconCache = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        private static WeakReference<GComponent> _activeRowRef;
        private static volatile bool _pendingRefresh;

        public static void PollRefreshOnMainThread()
        {
            if (!_pendingRefresh) return;
            _pendingRefresh = false;
            if (_activeRowRef != null && _activeRowRef.TryGetTarget(out var row) && row != null && !row.isDisposed)
            {
                RefreshRowInputs(row);
            }
        }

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
                    _activeRowRef = new WeakReference<GComponent>(existing);
                    RefreshRowInputs(existing);
                    return;
                }

                // 寻找左侧标题样本（与“主播模式”同行或与“屏蔽词表”同行的文本）
                var streamerLabel = FindRowLabel(container, streamerSwitch);
                var optionLabel = FindRowLabel(container, streamerOption);
                var sampleLabel = streamerLabel ?? optionLabel;
                var showcaseObj = FindChildRecursive(container, "ShowcaseText");

                float leftX = sampleLabel != null ? sampleLabel.x : (streamerSwitch.x - 320f);
                float rightEdge = Math.Max(streamerOption.x + streamerOption.width, streamerSwitch.x + streamerSwitch.width);
                if (showcaseObj != null)
                {
                    rightEdge = Math.Max(rightEdge, showcaseObj.x + showcaseObj.width);
                }

                // 与 Btn_StreamerOption 同页的下方控件整体下移，腾出插入行空间
                ShiftLowerControls(container, streamerOption, ShiftAmount);

                // 构建整行容器
                float rowY = streamerSwitch.y + streamerSwitch.height + 14f;
                float rowWidth = Math.Max(520f, rightEdge - leftX);
                var row = new GComponent
                {
                    name = RowName,
                    x = leftX,
                    y = rowY,
                    width = rowWidth,
                    height = RowHeight
                };

                CopyDisplayGear(streamerOption, row);

                string fontName = sampleLabel != null ? sampleLabel.textFormat.font : null;
                int fontSize = sampleLabel != null && sampleLabel.textFormat.size > 0 ? sampleLabel.textFormat.size : 20;
                Color textColor = sampleLabel != null ? sampleLabel.textFormat.color : new Color(0.18f, 0.18f, 0.18f, 1f);

                // 左侧标签
                var titleField = new GTextField
                {
                    name = "Lbl_PersonaTitle",
                    x = 0f,
                    y = (RowHeight - 30f) * 0.5f,
                    width = 128f,
                    height = 30f,
                    autoSize = AutoSizeType.None,
                    verticalAlign = VertAlignType.Middle,
                    text = "人格名称"
                };
                var tf = titleField.textFormat;
                if (!string.IsNullOrEmpty(fontName)) tf.font = fontName;
                tf.size = fontSize;
                tf.color = textColor;
                titleField.textFormat = tf;
                row.AddChild(titleField);

                // 右侧：4 组 [头像 + 命名框] + [安全弹窗编辑] + [重置]
                float actionAreaWidth = 96f;
                float slotsStartX = 128f;
                float slotsTotalWidth = Math.Max(300f, rowWidth - slotsStartX - actionAreaWidth - 8f);
                float slotGap = 8f;
                float slotWidth = (slotsTotalWidth - slotGap * 3f) / 4f;
                float iconSize = 32f;

                for (int i = 0; i < PersonaNameStore.Slots.Length; i++)
                {
                    var slot = PersonaNameStore.Slots[i];
                    float sx = slotsStartX + i * (slotWidth + slotGap);
                    float sy = (RowHeight - iconSize) * 0.5f;

                    // 头像底框
                    var iconBg = new GGraph();
                    iconBg.SetXY(sx, sy);
                    iconBg.SetSize(iconSize, iconSize);
                    iconBg.DrawRect(iconSize, iconSize, 2, new Color(0.20f, 0.20f, 0.20f, 1f), new Color(0.86f, 0.84f, 0.74f, 1f));
                    row.AddChild(iconBg);

                    // 人格头像
                    var loader = new GLoader
                    {
                        name = "Icon_" + slot.TechName,
                        x = sx + 2f,
                        y = sy + 2f,
                        width = iconSize - 4f,
                        height = iconSize - 4f,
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

                    // 输入框背景
                    float inputX = sx + iconSize + 4f;
                    float inputW = Math.Max(46f, slotWidth - iconSize - 4f);
                    var inputBg = new GGraph();
                    inputBg.SetXY(inputX, sy);
                    inputBg.SetSize(inputW, iconSize);
                    inputBg.DrawRect(inputW, iconSize, 2, new Color(0.20f, 0.20f, 0.20f, 1f), new Color(0.95f, 0.93f, 0.84f, 1f));
                    row.AddChild(inputBg);

                    // 命名输入框
                    var input = new GTextInput
                    {
                        name = "Input_" + slot.TechName,
                        x = inputX + 4f,
                        y = sy + 2f,
                        width = inputW - 8f,
                        height = iconSize - 4f,
                        autoSize = AutoSizeType.None,
                        singleLine = true,
                        maxLength = 12,
                        verticalAlign = VertAlignType.Middle,
                        promptText = slot.DefaultZhName,
                        text = PersonaNameStore.GetCustomName(slot.TechName)
                    };
                    var itf = input.textFormat;
                    if (!string.IsNullOrEmpty(fontName)) itf.font = fontName;
                    itf.size = Math.Max(14, fontSize - 3);
                    itf.color = new Color(0.12f, 0.12f, 0.12f, 1f);
                    input.textFormat = itf;

                    string capturedTech = slot.TechName;
                    input.onFocusOut.Add(() =>
                    {
                        PersonaNameStore.SetCustomName(capturedTech, input.text);
                    });
                    input.onSubmit.Add(() =>
                    {
                        PersonaNameStore.SetCustomName(capturedTech, input.text);
                    });
                    row.AddChild(input);
                }

                // [改] 安全中文弹窗编辑按钮（绕过游戏主窗口第三方输入法闪退）
                float btnY = (RowHeight - 32f) * 0.5f;
                float editBtnX = slotsStartX + slotsTotalWidth + 8f;
                var safeEditBtn = CreatePixelButton("Btn_SafeEdit", "中文", editBtnX, btnY, 46f, 32f, fontName, Math.Max(13, fontSize - 4));
                safeEditBtn.onClick.Add(() =>
                {
                    OpenSafeWinFormsEditor(row, log);
                });
                row.AddChild(safeEditBtn);

                // [重置] 按钮
                var resetBtn = CreatePixelButton("Btn_ResetNames", "重置", editBtnX + 50f, btnY, 46f, 32f, fontName, Math.Max(13, fontSize - 4));
                resetBtn.onClick.Add(() =>
                {
                    PersonaNameStore.ResetAll();
                    RefreshRowInputs(row);
                });
                row.AddChild(resetBtn);

                container.AddChild(row);
                _activeRowRef = new WeakReference<GComponent>(row);
                log?.Invoke($"[SettingsInjector] 已注入自定义人格名称栏 (x={leftX:F0}, y={rowY:F0}, w={rowWidth:F0})。");
            }
            catch (Exception ex)
            {
                log?.Invoke("[SettingsInjector] 注入设置界面异常: " + ex);
            }
        }

        public static void RefreshRowInputs(GComponent row)
        {
            if (row == null) return;
            foreach (var slot in PersonaNameStore.Slots)
            {
                if (row.GetChild("Input_" + slot.TechName) is GTextInput input)
                {
                    input.text = PersonaNameStore.GetCustomName(slot.TechName);
                }
            }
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

            var bg = new GGraph();
            bg.SetSize(w, h);
            bg.DrawRect(w, h, 2, new Color(0.20f, 0.20f, 0.20f, 1f), new Color(0.84f, 0.81f, 0.70f, 1f));
            btn.AddChild(bg);

            var txt = new GTextField
            {
                x = 0f,
                y = 0f,
                width = w,
                height = h,
                autoSize = AutoSizeType.None,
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

            btn.onRollOver.Add(() =>
            {
                bg.DrawRect(w, h, 2, new Color(0.12f, 0.12f, 0.12f, 1f), new Color(0.93f, 0.78f, 0.45f, 1f));
            });
            btn.onRollOut.Add(() =>
            {
                bg.DrawRect(w, h, 2, new Color(0.20f, 0.20f, 0.20f, 1f), new Color(0.84f, 0.81f, 0.70f, 1f));
            });

            return btn;
        }

        private static void OpenSafeWinFormsEditor(GComponent row, Action<string> log)
        {
            // 启动独立操作系统进程打开原生 Win32 中文编辑窗，彻底与 Unity 主窗口 IME 物理隔离
            string cfgPath = PersonaNameStore.ConfigPath;
            if (string.IsNullOrEmpty(cfgPath)) return;

            var t = new Thread(() =>
            {
                try
                {
                    string scriptPath = Path.Combine(Path.GetDirectoryName(cfgPath) ?? Path.GetTempPath(), "edit_persona_names.ps1");
                    string psScript =
@"param([string]$CfgPath)
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
$data = @{ Empathy=''; Tech=''; Troll=''; Kitsch='' }
if (Test-Path -LiteralPath $CfgPath) {
    try {
        $j = Get-Content -LiteralPath $CfgPath -Raw -Encoding UTF8 | ConvertFrom-Json
        foreach ($k in @('Empathy','Tech','Troll','Kitsch')) {
            if ($null -ne $j.$k) { $data[$k] = [string]$j.$k }
        }
    } catch {}
}
$form = New-Object System.Windows.Forms.Form
$form.Text = 'L1nkO MoD - ' + [char]0x81EA + [char]0x5B9A + [char]0x4E49 + [char]0x4EBA + [char]0x683C + [char]0x540D + [char]0x79F0
$form.Width = 420; $form.Height = 250
$form.FormBorderStyle = 'FixedDialog'
$form.StartPosition = 'CenterScreen'
$form.MaximizeBox = $false; $form.MinimizeBox = $false; $form.TopMost = $true
$defs = @(
    @('Empathy', ([string][char]0x5171 + [char]0x60C5)),
    @('Tech',    ([string][char]0x6280 + [char]0x672F)),
    @('Troll',   ([string][char]0x952E + [char]0x653F)),
    @('Kitsch',  ([string][char]0x5A9A + [char]0x4FD7))
)
$boxes = @{}
for ($i = 0; $i -lt $defs.Count; $i++) {
    $k = $defs[$i][0]; $zh = $defs[$i][1]; $y = 18 + $i * 38
    $lbl = New-Object System.Windows.Forms.Label
    $lbl.Text = ""$zh ($k):"" ; $lbl.Left = 18; $lbl.Top = $y + 4; $lbl.Width = 145
    $tb = New-Object System.Windows.Forms.TextBox
    $tb.Left = 168; $tb.Top = $y; $tb.Width = 215; $tb.MaxLength = 12; $tb.Text = $data[$k]
    $boxes[$k] = $tb
    $form.Controls.Add($lbl); $form.Controls.Add($tb)
}
$ok = New-Object System.Windows.Forms.Button
$ok.Text = 'OK'; $ok.Left = 198; $ok.Top = 172; $ok.Width = 90; $ok.DialogResult = 'OK'
$ca = New-Object System.Windows.Forms.Button
$ca.Text = 'Cancel'; $ca.Left = 294; $ca.Top = 172; $ca.Width = 88; $ca.DialogResult = 'Cancel'
$form.AcceptButton = $ok; $form.CancelButton = $ca
$form.Controls.Add($ok); $form.Controls.Add($ca)
if ($form.ShowDialog() -eq 'OK') {
    $out = [ordered]@{
        Empathy = $boxes['Empathy'].Text.Trim()
        Tech    = $boxes['Tech'].Text.Trim()
        Troll   = $boxes['Troll'].Text.Trim()
        Kitsch  = $boxes['Kitsch'].Text.Trim()
    }
    $json = $out | ConvertTo-Json
    [System.IO.File]::WriteAllText($CfgPath, $json, [System.Text.UTF8Encoding]::new($false))
}
";
                    File.WriteAllText(scriptPath, psScript, new System.Text.UTF8Encoding(false));

                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = $"-NoProfile -STA -WindowStyle Hidden -ExecutionPolicy Bypass -File \"{scriptPath}\" -CfgPath \"{cfgPath}\"",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    using (var proc = System.Diagnostics.Process.Start(psi))
                    {
                        proc?.WaitForExit();
                    }

                    PersonaNameStore.Reload();
                    _pendingRefresh = true;
                }
                catch (Exception ex)
                {
                    log?.Invoke("[SettingsInjector] 安全编辑弹窗失败: " + ex.Message);
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private static void ShiftLowerControls(GComponent container, GObject anchorOption, float shiftY)
        {
            float thresholdY = anchorOption.y - 14f;
            var anchorGd = anchorOption.GetGear(0) as GearDisplay;
            var anchorCtrl = anchorGd != null ? anchorGd.controller : null;
            var anchorPages = anchorGd != null ? anchorGd.pages : null;

            int count = container.numChildren;
            for (int i = 0; i < count; i++)
            {
                var child = container.GetChildAt(i);
                if (child == null || child.name == RowName || child.name == "Btn_ReturntoHub") continue;
                if (child.y < thresholdY) continue;
                if (child.height > 260f) continue; // 不移动外框背景底板

                if (anchorCtrl != null && !SharesDisplayPage(child, anchorCtrl, anchorPages))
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
            float bestDy = 24f;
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
