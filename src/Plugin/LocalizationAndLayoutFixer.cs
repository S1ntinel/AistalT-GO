using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using FairyGUI;
using HarmonyLib;

namespace L1nkO.PersonaRenamer
{
    internal static class LocalizationAndLayoutFixer
    {
        private static readonly string[] SaveComponents = { "tvri3leja1ab30", "tvri3lejc7c83", "tvri3leja1ab39", "tvri3leja1ab3a", "tvri3leja1ab31", "tvri3leja1ab33", "tvri3leja1ab34", "tvri3leja1ab38", "tvri3lej8buz2i" };
        private static readonly ConditionalWeakTable<object, string> Originals = new ConditionalWeakTable<object, string>();
        private static readonly List<WeakReference> Speakers = new List<WeakReference>();
        private static readonly FieldInfo Items = AccessTools.Field(typeof(Transition), "_items");
        private static string language;
        private static string Lang => language ?? PersonaNameStore.GetCurrentLanguageCode();
        internal static void LanguageChanged(string code)
        {
            language = PersonaNameStore.NormalizeLanguageCode(code);
            FixResources();
            for (int index = Speakers.Count - 1; index >= 0; index--)
            {
                if (Speakers[index].Target is GComponent panel && !panel.isDisposed) Transitions(panel);
                else Speakers.RemoveAt(index);
            }
        }
        private static void FixResources()
        {
            var strings = TranslationHelper.strings;
            if (strings == null) return;
            foreach (var component in SaveComponents)
            {
                if (!strings.TryGetValue(component, out var labels)) continue;
                foreach (var key in new List<string>(labels.Keys)) labels[key] = LocalizedText.Label(Lang, labels[key]);
            }
            if (Lang == "bg" && strings.TryGetValue("b4ubvdvueen29", out var clock))
            {
                clock["n28_yl71"] = "Временно напускане";
                clock["n30_yl71"] = clock["n30_yl71-texts_0"] = clock["n30_yl71-texts_1"] = "Рано (предупреждение)";
                clock["n30_yl71-texts_def"] = "Край на смяната";
            }
            if (!Lang.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
            {
                if (strings.TryGetValue("bc571c51c2nq1g", out var skillCheck) &&
                    skillCheck.TryGetValue("n27_937p", out var rollText) &&
                    rollText == "[点击投掷]")
                {
                    skillCheck["n27_937p"] = LocalizedText.RollDicePrompt(Lang);
                }
                if (strings.TryGetValue("ylh3z341g7fq0", out var loading) &&
                    loading.TryGetValue("n8_kfeq", out var loadText) &&
                    loadText == "加载中")
                {
                    loading["n8_kfeq"] = LocalizedText.LoadingLabel(Lang);
                }
            }
            if (Lang == "ja" && strings.TryGetValue("bc571c51z29ov", out var summary))
            {
                if (summary.TryGetValue("n0_z29o-texts_0", out var s0) && s0.Contains("本日直播收入")) summary["n0_z29o-texts_0"] = s0.Replace("本日直播收入", "本日の配信収入");
                if (summary.TryGetValue("n0_z29o-texts_1", out var s1) && s1.Contains("峰值观众")) summary["n0_z29o-texts_1"] = s1.Replace("峰值观众", "最大同時視聴者");
                if (summary.TryGetValue("n0_z29o-texts_2", out var s2) && s2.Contains("节目效果")) summary["n0_z29o-texts_2"] = s2.Replace("节目效果", "番組効果");
                if (summary.TryGetValue("n0_z29o-texts_3", out var s3) && s3.Contains("警告或故障")) summary["n0_z29o-texts_3"] = s3.Replace("警告或故障", "警告・障害");
                if (summary.TryGetValue("n0_z29o-texts_4", out var s4) && s4.Contains("加成倍率")) summary["n0_z29o-texts_4"] = s4.Replace("加成倍率", "ボーナス倍率");
            }
            if (strings.TryGetValue("tvri3lejfh6u1l", out var settingsStrings))
            {
                foreach (var key in new List<string>(settingsStrings.Keys))
                {
                    settingsStrings[key] = LocalizedText.SettingsLabel(Lang, key, settingsStrings[key]);
                }
            }
            if (Lang == "ko" && strings.TryGetValue("remzh9nwqc8o1", out var questTab) &&
                questTab.TryGetValue("n5_qc8o", out var inProg) && inProg == "진행_중")
            {
                questTab["n5_qc8o"] = "진행 중";
            }
            FguiLocalizationOverrides.Apply(Lang, strings);
        }
        internal static void Construct(GComponent panel)
        {
            switch (panel.packageItem?.id)
            {
                case "m13u0" when panel.packageItem.owner.id == "b4ubvdvu": Day(panel, 1); break;
                case "p67e55" when panel.packageItem.owner.id == "bc571c51":
                case "qfms1n" when panel.packageItem.owner.id == "bc571c51":
                    Speakers.RemoveAll(reference => !(reference.Target is GComponent live) || live.isDisposed);
                    Speakers.Add(new WeakReference(panel)); Transitions(panel); break;
                case "een29" when panel.packageItem.owner.id == "b4ubvdvu":
                    Clock(panel); panel.GetController("IsClockOut")?.onChanged.Add(() => Clock(panel)); break;
                case "een21" when panel.packageItem.owner.id == "bc571c51":
                    StreamTitle(panel); panel.onAddedToStage.Add(() => StreamTitle(panel)); break;
                case "rwwt2u" when panel.packageItem.owner.id == "b4ubvdvu":
                case "rwwt2v" when panel.packageItem.owner.id == "b4ubvdvu":
                    if (panel.GetChild("n1") is GTextField saving) Fit(saving, panel.width - saving.xMin - 12); break;
                case "wyo60" when panel.packageItem.owner.id == "awwv4e3p":
                    FixVersionInfo(panel);
                    break;
                case "j2oxw" when panel.packageItem.owner.id == "awwv4e3p":
                    FixVersionCredits(panel);
                    break;
                case "gi780" when panel.packageItem.owner.id == "2e734pgm":
                    FixSongPlayerLayout(panel);
                    panel.onAddedToStage.Add(() => FixSongPlayerLayout(panel));
                    break;
                case "qc8o4" when panel.packageItem.owner.id == "remzh9nw":
                    FixQuestListItem(panel);
                    break;
                case "qc8o0" when panel.packageItem.owner.id == "remzh9nw":
                    if (panel.GetChild("title") is GTextField questTitle)
                    {
                        Fit(questTitle, Math.Max(80f, panel.width - questTitle.xMin - 24f), true);
                    }
                    break;
                case "fh6u1l" when panel.packageItem.owner.id == "tvri3lej":
                    FixSettingsLayout(panel);
                    break;
                case "pk9r0" when panel.packageItem.owner.id == "e7hdgf9y":
                    if (panel.GetChild("frame") is GLabel mgrFrame && mgrFrame.title == "ColdPotPlayer.exe")
                    {
                        mgrFrame.title = "Manager.exe";
                    }
                    break;
                case "c2nq1g" when panel.packageItem.owner.id == "bc571c51":
                    if (!Lang.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (var child in panel.GetChildren())
                        {
                            if (child is GTextField rollField && rollField.text == "[点击投掷]")
                            {
                                rollField.text = LocalizedText.RollDicePrompt(Lang);
                            }
                        }
                    }
                    break;
                case "j2oxhq" when panel.packageItem.owner.id == "b4ubvdvu":
                    if (panel.GetChild("n3") is GTextField endNote)
                    {
                        endNote.autoSize = AutoSizeType.Shrink;
                        endNote.singleLine = false;
                    }
                    break;
                case "omv66t" when panel.packageItem.owner.id == "h1qoan9r":
                case "omv671" when panel.packageItem.owner.id == "h1qoan9r":
                    FitChildButtonsAndLabels(panel);
                    break;
                case "a1ab30" when panel.packageItem.owner.id == "tvri3lej":
                case "a1ab39" when panel.packageItem.owner.id == "tvri3lej":
                case "a1ab3a" when panel.packageItem.owner.id == "tvri3lej":
                case "c7c83" when panel.packageItem.owner.id == "tvri3lej":
                case "c7c80" when panel.packageItem.owner.id == "b4ubvdvu":
                    FitChildButtonsAndLabels(panel);
                    break;
            }
        }
        private static void FitChildButtonsAndLabels(GComponent panel)
        {
            if (panel == null) return;
            foreach (var child in panel.GetChildren())
            {
                if (child is GButton btn && btn.GetChild("title") is GTextField btnTitle && !string.IsNullOrEmpty(btnTitle.text))
                {
                    float maxW = Math.Max(40f, btn.width - btnTitle.xMin - 8f);
                    Fit(btnTitle, maxW, true);
                }
                else if (child is GTextField tf && !string.IsNullOrEmpty(tf.text) && tf.singleLine && tf.width > 40f)
                {
                    tf.autoSize = AutoSizeType.Shrink;
                }
            }
        }
        private static void FixVersionInfo(GComponent panel)
        {
            if (panel.GetChild("n23") is GTextField rights)
            {
                Fit(rights, Math.Min(rights.width, panel.width - 32), true);
                rights.xMin = Math.Min(rights.xMin, panel.width - rights.width - 16);
                rights.yMin = Math.Min(rights.yMin, panel.height - rights.height - 80);
            }
            if (panel.GetChild("n17") is GTextField note)
            {
                if (note.text.Contains("感谢") && LocalizedText.Demo(Lang).Length > 0)
                {
                    note.text = LocalizedText.Demo(Lang);
                }
                note.autoSize = AutoSizeType.Shrink;
                note.singleLine = false;
                float limitY = panel.height;
                foreach (string belowName in new[] { "Btn_Media", "Btn_Steam", "Btn_Group", "Btn_Bug", "Btn_Report", "Btn_Report_EN" })
                {
                    var below = panel.GetChild(belowName);
                    if (below != null && below.yMin > note.yMin + 30f && below.yMin - 12f < limitY)
                    {
                        limitY = below.yMin - 12f;
                    }
                }
                if (limitY > note.yMin + 30f && limitY < panel.height)
                {
                    note.height = Math.Max(40f, limitY - note.yMin);
                }
            }
        }
        private static void FixVersionCredits(GComponent panel)
        {
            GTextField header = panel.GetChild("n25") as GTextField;
            if (header == null)
            {
                foreach (var child in panel.GetChildren())
                {
                    if (child is GTextField tf && tf.yMin < 64f && !string.IsNullOrEmpty(tf.text))
                    {
                        header = tf;
                        break;
                    }
                }
            }
            if (header != null)
            {
                Fit(header, Math.Max(80f, panel.width - header.xMin - 16f), true);
            }
        }
        private static void FixSongPlayerLayout(GComponent panel)
        {
            if (!(panel.GetChild("title") is GTextField songTitle)) return;
            GTextField nowPlaying = panel.GetChild("n31") as GTextField;
            if (nowPlaying == null)
            {
                foreach (var child in panel.GetChildren())
                {
                    if (child is GTextField tf &&
                        !ReferenceEquals(tf, songTitle) &&
                        Math.Abs(tf.yMin - songTitle.yMin) <= 12f &&
                        tf.xMin < songTitle.xMin &&
                        !string.IsNullOrEmpty(tf.text))
                    {
                        nowPlaying = tf;
                        break;
                    }
                }
            }
            if (nowPlaying == null) return;

            float estimated = LocalizedText.EstimateTextWidth(nowPlaying.text, nowPlaying.textFormat.size);
            float measured = nowPlaying.textWidth > 1f ? nowPlaying.textWidth : estimated;
            float labelWidth = Math.Min(240f, Math.Max(measured, estimated));
            nowPlaying.singleLine = true;
            nowPlaying.autoSize = AutoSizeType.Shrink;
            nowPlaying.width = Math.Max(nowPlaying.width, labelWidth + 4f);

            float rightEdge = Math.Max(songTitle.xMin + songTitle.width, panel.width - 24f);
            float desiredX = Math.Max(songTitle.xMin, nowPlaying.xMin + labelWidth + 12f);
            if (desiredX < rightEdge - 60f)
            {
                songTitle.xMin = desiredX;
                Fit(songTitle, rightEdge - desiredX, true);
            }
            else
            {
                Fit(songTitle, Math.Max(60f, rightEdge - songTitle.xMin), true);
            }
        }
        private static void FixQuestListItem(GComponent panel)
        {
            var tf = (panel.GetChild("title") ?? panel.GetChild("n0")) as GTextField;
            if (tf == null)
            {
                foreach (var child in panel.GetChildren())
                {
                    if (child is GTextField candidate)
                    {
                        tf = candidate;
                        break;
                    }
                }
            }
            if (tf == null) return;

            // Quest_Item.xml (remzh9nwqc8o4) splits the orange highlight bar into n1 (rotation=180, pivot=0,0, behind title)
            // and n2 (placed AFTER title in displayList, covering long titles and leaving a 1px vertical seam at x=380),
            // with panel height bound to title height and n1 bound to middle-middle. When title resizes or switches to Shrink,
            // n1 drifts upward over the row above and detaches from n2.
            float itemW = panel.width > 100f ? panel.width : 471f;
            const float rowH = 52f;
            float splitX = Math.Min(380f, Math.Max(120f, itemW - 80f));

            panel.relations.ClearAll();
            panel.SetSize(itemW, rowH);

            var n1 = panel.GetChild("n1");
            var n2 = panel.GetChild("n2");
            var n3 = panel.GetChild("n3");

            if (n1 != null)
            {
                n1.relations.ClearAll();
                n1.SetPivot(0f, 0f, false);
                n1.rotation = 180f;
                // Overlap inner flat edge with n2 by 4px to eliminate the 1px dark vertical seam
                n1.SetSize(splitX + 4f, rowH);
                n1.SetXY(splitX + 4f, rowH);
            }
            if (n2 != null)
            {
                n2.relations.ClearAll();
                n2.SetPivot(0f, 0f, false);
                n2.rotation = 0f;
                n2.SetSize(Math.Max(40f, itemW - splitX), rowH);
                n2.SetXY(splitX, 0f);
            }

            tf.relations.ClearAll();
            tf.SetXY(48f, 0f);
            tf.verticalAlign = VertAlignType.Middle;
            Fit(tf, Math.Max(40f, itemW - 48f - 16f), true);
            tf.height = rowH;

            if (n3 != null)
            {
                n3.relations.ClearAll();
                n3.SetXY(18f, (rowH - n3.height) * 0.5f);
            }

            // Guarantee orange highlight bars always render strictly behind title text and bullet icon
            int bgIdx = 0;
            if (n1 != null) panel.SetChildIndex(n1, bgIdx++);
            if (n2 != null) panel.SetChildIndex(n2, bgIdx);
            if (panel.numChildren > 0)
            {
                panel.SetChildIndex(tf, panel.numChildren - 1);
                if (n3 != null) panel.SetChildIndex(n3, panel.numChildren - 1);
            }
        }
        private static void FixSettingsLayout(GComponent panel)
        {
            foreach (string comboName in new[] { "Btn_ScreenMode", "Btn_Resolution", "Btn_FPSCap", "Btn_StreamerOption" })
            {
                if (panel.GetChild(comboName) is GComboBox combo &&
                    combo.GetChild("title") is GTextField comboTitle)
                {
                    Fit(comboTitle, Math.Max(40f, combo.width - comboTitle.xMin - 28f), true);
                }
            }
        }
        private static void Fit(GTextField field, float width, bool single = true)
        {
            field.autoSize = AutoSizeType.Shrink;
            field.singleLine = single;
            field.width = Math.Max(1, width);
        }
        internal static void Day(GComponent overlay, int day)
        {
            if (!(overlay?.GetChild("DayCount") is GTextField field)) return;
            field.text = LocalizedText.Day(Lang, day);
            if (Lang == "zh-CN" || Lang == "zh-TW" || Lang == "en") return;
            float center = overlay.width / 2;
            Fit(field, overlay.width * 0.6f); field.xMin = center - field.width / 2;
            field.align = AlignType.Center;
            if (overlay.GetChild("DayCount_2") is GObject date && date.yMin > field.yMin)
                field.height = Math.Min(field.height, date.yMin - field.yMin);
        }
        private static void Clock(GComponent panel)
        {
            var card = panel.GetChild("Panel_ClockOut"); var icon = panel.GetChild("n44"); var time = panel.GetChild("Label_Time_ClockOut_Time");
            if (card == null || icon == null || time == null) return;
            if (panel.GetChild("Label_Time_ClockOut_Title") is GTextField title)
            {
                float left = icon.xMin + icon.width + 6;
                Fit(title, time.xMin - left - 6); title.xMin = left; title.align = AlignType.Right;
            }
            var leave = panel.GetChild("Btn_Leave") as GButton; var finish = panel.GetChild("Btn_ClockOut") as GButton;
            if (leave == null || finish == null) return;
            bool both = panel.GetController("IsClockOut")?.selectedIndex == 1;
            float available = card.width - 32;
            leave.width = both ? (available - 8) / 2 : available; leave.xMin = card.xMin + 16;
            if (both) { finish.width = leave.width; finish.xMin = leave.xMin + leave.width + 8; }
        }
        private static void StreamTitle(GComponent panel)
        {
            var frame = panel.GetChild("frame") as GComponent;
            var title = frame?.GetChild("title") as GTextField;
            var group = panel.GetChild("StateIndicator");
            if (title != null && group != null)
            {
                group.xMin = LocalizedText.ComputeStreamStateIndicatorX(
                    frame.xMin,
                    title.xMin,
                    title.textWidth,
                    title.text,
                    title.textFormat.size);
            }
        }
        private static void Transitions(GComponent panel)
        {
            foreach (string name in new[] { "OnEntry", "OnExit", "OnEntry_Success", "OnEntry_Fail" })
            {
                var transition = panel.GetTransition(name);
                if (transition == null || !(Items.GetValue(transition) is Array items)) continue;
                foreach (var item in items)
                {
                    if (AccessTools.Field(item.GetType(), "type").GetValue(item).ToString() != "Text") continue;
                    var value = AccessTools.Field(item.GetType(), "value").GetValue(item);
                    if (value == null || value.GetType().Name != "TValue_Text") continue;
                    var text = AccessTools.Field(value.GetType(), "text");
                    string original = Originals.GetValue(value, key => (string)text.GetValue(key) ?? "");
                    text.SetValue(value, LocalizedText.Frame(Lang, original));
                }
            }
            if (panel.GetChild("n48") is GTextField entry) { entry.text = LocalizedText.Frame(Lang, ">>> 初始化RTMPE……"); Fit(entry, Math.Min(390, panel.width - entry.xMin - 12)); }
            if (panel.GetChild("n54") is GTextField exit) { exit.text = LocalizedText.Frame(Lang, "2秒后退出……"); Fit(exit, exit.width); }
        }
    }
}
