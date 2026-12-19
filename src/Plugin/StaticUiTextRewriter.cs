using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using FairyGUI;

namespace L1nkO.PersonaRenamer
{
    /// <summary>
    /// Rewrites static text baked into FairyGUI .fui templates (such as Day1 ChoosePersonal cards
    /// and AISTALT.exe MindMap tabs/headers) including GearText controller pages, while caching
    /// original templates via ConditionalWeakTable so subsequent renames and resets remain lossless.
    /// </summary>
    public static class StaticUiTextRewriter
    {
        private const string IgnoredRowName = "L1nkO_PersonaRenameRow";
        private const int GearTextIndex = 6;

        // Fast item-id pre-filter + full (ownerId + itemId) allowlist for FairyGUI components with baked persona text
        private static readonly HashSet<string> TrackedItemIds = new HashSet<string>(StringComparer.Ordinal)
        {
            "sy512p", // LiveStreamWindow.UI_Panel_InitialPersona (Day1 persona cards + taglines)
            "p67e54", // LiveStreamWindow.UI_Panel_LinePresenter (Attr_Name)
            "qc8o4b", // LiveStreamWindow Speaker_Name
            "qr822g", // LiveStreamWindow DialogueLog speaker_Attr
            "qfms1n", // LiveStreamWindow SkillCheck banner title
            "mmcwt",  // MindMapWindow.UI_MindMapInfo
            "mmcwu",  // MindMapWindow.UI_Btn_Attr
            "omv66h", // MindMapWindow.UI_Btn_Filter_Attr
            "omv66w", // MindMapWindow shard label
        };

        private static readonly HashSet<string> TrackedComponentKeys = new HashSet<string>(StringComparer.Ordinal)
        {
            "bc571c51sy512p",
            "bc571c51p67e54",
            "bc571c51qc8o4b",
            "bc571c51qr822g",
            "bc571c51qfms1n",
            "h1qoan9rmmcwt",
            "h1qoan9rmmcwu",
            "h1qoan9romv66h",
            "h1qoan9romv66w",
        };

        public static bool ShouldTrackPackageItem(PackageItem item)
        {
            if (item == null || string.IsNullOrEmpty(item.id) || !TrackedItemIds.Contains(item.id))
            {
                return false;
            }
            string ownerId = item.owner != null ? item.owner.id : null;
            return !string.IsNullOrEmpty(ownerId) && TrackedComponentKeys.Contains(ownerId + item.id);
        }

        private static readonly FieldInfo GearsField =
            typeof(GObject).GetField("_gears", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo GearTextStorageField =
            typeof(GearText).GetField("_storage", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo GearTextDefaultField =
            typeof(GearText).GetField("_default", BindingFlags.Instance | BindingFlags.NonPublic);

        private sealed class GearSnapshot
        {
            public string DefaultText;
            public Dictionary<string, string> Storage;
        }

        private static readonly ConditionalWeakTable<GObject, string> OriginalTextCache =
            new ConditionalWeakTable<GObject, string>();
        private static readonly ConditionalWeakTable<GearText, GearSnapshot> OriginalGearCache =
            new ConditionalWeakTable<GearText, GearSnapshot>();

        private static readonly object TrackSync = new object();
        private static readonly List<WeakReference<GComponent>> TrackedRoots = new List<WeakReference<GComponent>>();

        public static void TrackAndApply(GComponent root)
        {
            if (root == null || root.isDisposed) return;

            lock (TrackSync)
            {
                bool exists = false;
                for (int i = TrackedRoots.Count - 1; i >= 0; i--)
                {
                    if (!TrackedRoots[i].TryGetTarget(out var target) || target == null || target.isDisposed)
                    {
                        TrackedRoots.RemoveAt(i);
                        continue;
                    }
                    if (ReferenceEquals(target, root))
                    {
                        exists = true;
                    }
                }
                if (!exists)
                {
                    TrackedRoots.Add(new WeakReference<GComponent>(root));
                }
            }

            ApplyToTree(root);
        }

        public static void RefreshAllTracked()
        {
            List<GComponent> alive = null;
            lock (TrackSync)
            {
                for (int i = TrackedRoots.Count - 1; i >= 0; i--)
                {
                    if (!TrackedRoots[i].TryGetTarget(out var target) || target == null || target.isDisposed)
                    {
                        TrackedRoots.RemoveAt(i);
                        continue;
                    }
                    if (alive == null) alive = new List<GComponent>();
                    alive.Add(target);
                }
            }

            if (alive == null) return;
            foreach (var root in alive)
            {
                ApplyToTree(root);
            }
        }

        public static void ClearTracking()
        {
            lock (TrackSync)
            {
                TrackedRoots.Clear();
            }
        }

        public static void ApplyToTree(GObject obj)
        {
            if (obj == null || obj.isDisposed) return;
            if (obj.name == IgnoredRowName) return;
            if (obj is GTextInput) return;

            try
            {
                bool handledByGear = RewriteGearTextIfPresent(obj);

                if (!handledByGear && (obj is GTextField || obj is GButton || obj is GLabel))
                {
                    RewriteObjectText(obj);
                }

                if (obj is GComponent comp)
                {
                    int count = comp.numChildren;
                    for (int i = 0; i < count; i++)
                    {
                        ApplyToTree(comp.GetChildAt(i));
                    }
                }
            }
            catch
            {
                // Keep UI traversal fault-tolerant against transient disposed FairyGUI nodes.
            }
        }

        private static bool NeedsRewrite(string text)
        {
            return !string.IsNullOrEmpty(text) &&
                   (PersonaNameStore.MatchOriginalTagline(text) >= 0 || PersonaNameStore.ContainsAnyUiPersonaLabel(text));
        }

        private static string Rewrite(string template)
        {
            if (string.IsNullOrEmpty(template)) return template;
            int tagSlot = PersonaNameStore.MatchOriginalTagline(template);
            if (tagSlot >= 0)
            {
                return PersonaNameStore.GetEffectiveTagline(tagSlot);
            }
            return PersonaNameStore.ReplaceUiPersonaLabel(template);
        }

        private static void RewriteObjectText(GObject obj)
        {
            string current = obj.text;
            if (!OriginalTextCache.TryGetValue(obj, out var template))
            {
                if (!NeedsRewrite(current))
                {
                    return;
                }
                template = current;
                OriginalTextCache.Add(obj, template);
            }
            else if (NeedsRewrite(current) && !string.Equals(current, template, StringComparison.Ordinal) &&
                     !string.Equals(current, Rewrite(template), StringComparison.Ordinal))
            {
                // Dynamic list item was recycled or re-populated by game code with fresh source text.
                OriginalTextCache.Remove(obj);
                template = current;
                OriginalTextCache.Add(obj, template);
            }

            string rewritten = Rewrite(template);
            if (!string.Equals(obj.text, rewritten, StringComparison.Ordinal))
            {
                obj.text = rewritten;
            }
        }

        private static bool RewriteGearTextIfPresent(GObject obj)
        {
            if (GearsField == null || GearTextStorageField == null || GearTextDefaultField == null) return false;

            var gears = GearsField.GetValue(obj) as GearBase[];
            if (gears == null || gears.Length <= GearTextIndex) return false;

            var gearText = gears[GearTextIndex] as GearText;
            if (gearText == null) return false;

            if (!OriginalGearCache.TryGetValue(gearText, out var snapshot))
            {
                var def = GearTextDefaultField.GetValue(gearText) as string;
                var storage = GearTextStorageField.GetValue(gearText) as Dictionary<string, string>;

                bool hasMatch = NeedsRewrite(def);
                if (!hasMatch && storage != null)
                {
                    foreach (var v in storage.Values)
                    {
                        if (NeedsRewrite(v))
                        {
                            hasMatch = true;
                            break;
                        }
                    }
                }
                if (!hasMatch) return false;

                snapshot = new GearSnapshot
                {
                    DefaultText = def,
                    Storage = storage != null ? new Dictionary<string, string>(storage) : null
                };
                OriginalGearCache.Add(gearText, snapshot);
            }

            if (snapshot.DefaultText != null)
            {
                GearTextDefaultField.SetValue(gearText, Rewrite(snapshot.DefaultText));
            }

            if (snapshot.Storage != null && GearTextStorageField.GetValue(gearText) is Dictionary<string, string> liveStorage)
            {
                foreach (var kv in snapshot.Storage)
                {
                    liveStorage[kv.Key] = Rewrite(kv.Value);
                }
            }

            if (gearText.controller != null)
            {
                gearText.Apply();
            }
            return true;
        }
    }
}
