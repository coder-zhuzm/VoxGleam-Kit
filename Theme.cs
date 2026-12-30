using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Yuyin {
internal static class Theme {
    static Color Hex(string value) {
        return (Color)ColorConverter.ConvertFromString(value);
    }

    internal static readonly Dictionary<string, Color> Light = new Dictionary<string, Color> {
        { "AppBackground", Hex("#F7F8F4") },
        { "Surface", Hex("#FFFFFF") },
        { "SurfaceSubtle", Hex("#EDF0EA") },
        { "SurfaceHover", Hex("#E4EAE3") },
        { "Divider", Hex("#E2E7DF") },
        { "TextPrimary", Hex("#182C2B") },
        { "TextSecondary", Hex("#6C7B77") },
        { "Brand", Hex("#146D59") },
        { "BrandSoft", Hex("#E6F4EC") },
        { "BrandBorder", Hex("#BCE0CE") },
        { "Sidebar", Hex("#122A29") },
        { "SidebarSelected", Hex("#28534A") },
        { "SidebarHover", Hex("#1C3D3B") },
        { "SidebarText", Hex("#D6E8E3") },
        { "SidebarMuted", Hex("#7CA099") },
        { "SidebarDivider", Hex("#234240") },
        { "Highlight", Hex("#CCFA72") },
        { "SelectionSurface", Hex("#E6F3EA") },
        { "PrimaryButton", Hex("#0C483F") },
        { "PrimaryButtonHover", Hex("#125D52") },
        { "PrimaryButtonText", Hex("#F3FAF5") },
        { "Warning", Hex("#A06B15") },
        { "WarningSurface", Hex("#FAF2DF") },
        { "WarningBorder", Hex("#EAD5A3") },
        { "Danger", Hex("#B83B3B") },
        { "DangerSurface", Hex("#FDECEC") },
        { "HeroStart", Hex("#0F4A40") },
        { "HeroEnd", Hex("#1C6958") },
        { "InputBackground", Hex("#FFFFFF") },
        { "InputBorder", Hex("#D5DDD6") },
        { "ScrollThumb", Hex("#C5D0CB") },
        { "CheckBoxBorder", Hex("#B6C6C0") },
        { "BadgeNeutralBg", Hex("#EEF2EE") },
        { "BadgeNeutralText", Hex("#5E706C") },
        { "RowHover", Hex("#F2F7F4") }
    };

    internal static readonly Dictionary<string, Color> Dark = new Dictionary<string, Color> {
        { "AppBackground", Hex("#141A1B") },
        { "Surface", Hex("#1D2627") },
        { "SurfaceSubtle", Hex("#222E2E") },
        { "SurfaceHover", Hex("#293737") },
        { "Divider", Hex("#344242") },
        { "TextPrimary", Hex("#E3EEEA") },
        { "TextSecondary", Hex("#99ADA8") },
        { "Brand", Hex("#9DE0B8") },
        { "BrandSoft", Hex("#1F3831") },
        { "BrandBorder", Hex("#2E5548") },
        { "Sidebar", Hex("#101718") },
        { "SidebarSelected", Hex("#28443C") },
        { "SidebarHover", Hex("#1A2B29") },
        { "SidebarText", Hex("#CFE1DC") },
        { "SidebarMuted", Hex("#6F8782") },
        { "SidebarDivider", Hex("#213030") },
        { "Highlight", Hex("#C9FC77") },
        { "SelectionSurface", Hex("#233931") },
        { "PrimaryButton", Hex("#92DCB1") },
        { "PrimaryButtonHover", Hex("#A7E6C1") },
        { "PrimaryButtonText", Hex("#13291E") },
        { "Warning", Hex("#E8C36C") },
        { "WarningSurface", Hex("#3A3221") },
        { "WarningBorder", Hex("#5B4B28") },
        { "Danger", Hex("#F08A8A") },
        { "DangerSurface", Hex("#3B2224") },
        { "HeroStart", Hex("#123C36") },
        { "HeroEnd", Hex("#1F5B4F") },
        { "InputBackground", Hex("#182122") },
        { "InputBorder", Hex("#344444") },
        { "ScrollThumb", Hex("#3B4D4C") },
        { "CheckBoxBorder", Hex("#4A5E5D") },
        { "BadgeNeutralBg", Hex("#273535") },
        { "BadgeNeutralText", Hex("#9DB3AE") },
        { "RowHover", Hex("#223030") }
    };

    internal static ResourceDictionary LoadDictionary() {
        ResourceDictionary dict;
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Themes.xaml")) {
            if (stream == null) throw new InvalidOperationException("Missing embedded resource Themes.xaml.");
            dict = (ResourceDictionary)XamlReader.Load(stream);
        }
        // Ensure all palette brushes are unfrozen so ColorAnimation can transition them in place.
        foreach (var kv in Light) {
            var existing = dict.Contains(kv.Key) ? dict[kv.Key] as SolidColorBrush : null;
            if (existing == null || existing.IsFrozen) {
                dict[kv.Key] = new SolidColorBrush(kv.Value);
            }
        }
        return dict;
    }

    static ResourceDictionary FindTargetDictionary(ResourceDictionary res) {
        if (res == null) return null;
        if (res.Contains("AppBackground")) return res;
        foreach (var merged in res.MergedDictionaries) {
            if (merged.Contains("AppBackground")) return merged;
        }
        return res;
    }

    internal static void Apply(ResourceDictionary res, bool dark, bool animate) {
        var target = FindTargetDictionary(res);
        if (target == null) return;
        var palette = dark ? Dark : Light;
        bool runAnim = animate && Motion.Enabled;
        var dur = new Duration(TimeSpan.FromMilliseconds(280));

        foreach (var kv in palette) {
            var existing = target.Contains(kv.Key) ? target[kv.Key] as SolidColorBrush : null;
            if (!runAnim) {
                target[kv.Key] = new SolidColorBrush(kv.Value);
            } else {
                Color fromColor = existing != null ? existing.Color : kv.Value;
                if (existing != null && !existing.IsFrozen) {
                    var anim = new ColorAnimation(kv.Value, dur);
                    anim.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
                    existing.BeginAnimation(SolidColorBrush.ColorProperty, anim);
                } else {
                    var fresh = new SolidColorBrush(fromColor);
                    var anim = new ColorAnimation(fromColor, kv.Value, dur);
                    anim.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
                    fresh.BeginAnimation(SolidColorBrush.ColorProperty, anim);
                    target[kv.Key] = fresh;
                }
            }
        }
    }

    internal static bool LoadPreference(string dataDir) {
        if (String.IsNullOrEmpty(dataDir)) return false;
        try {
            string path = Path.Combine(dataDir, "ui-theme.txt");
            if (!File.Exists(path) || Core.IsLinked(path)) return false;
            var info = new FileInfo(path);
            if (info.Length > 64) return false;
            string text = File.ReadAllText(path, Encoding.UTF8).Trim();
            return String.Equals(text, "dark", StringComparison.OrdinalIgnoreCase);
        } catch (IOException) {
            return false;
        } catch (UnauthorizedAccessException) {
            return false;
        }
    }

    internal static void SavePreference(string dataDir, bool dark) {
        if (String.IsNullOrEmpty(dataDir)) return;
        try {
            if (Core.IsLinked(dataDir)) return;
            Directory.CreateDirectory(dataDir);
            string path = Path.Combine(dataDir, "ui-theme.txt");
            if (Core.IsLinked(path)) return;
            File.WriteAllText(path, dark ? "dark" : "light", new UTF8Encoding(false));
        } catch (IOException) {
        } catch (UnauthorizedAccessException) {
        }
    }
}
}
