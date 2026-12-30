using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Yuyin {
internal static class Motion {
    internal static bool Enabled {
        get { return SystemParameters.ClientAreaAnimation; }
    }

    internal static void FadeSlideIn(UIElement el, double fromOpacity, double fromY, int ms) {
        if (el == null) return;
        var tt = el.RenderTransform as TranslateTransform;
        if (tt == null || tt.IsFrozen) {
            tt = new TranslateTransform(0, 0);
            el.RenderTransform = tt;
        }
        if (!Enabled || ms <= 0) {
            el.BeginAnimation(UIElement.OpacityProperty, null);
            el.Opacity = 1.0;
            tt.BeginAnimation(TranslateTransform.YProperty, null);
            tt.Y = 0.0;
            return;
        }
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var dur = new Duration(TimeSpan.FromMilliseconds(ms));
        var opAnim = new DoubleAnimation(fromOpacity, 1.0, dur);
        opAnim.EasingFunction = ease;
        var yAnim = new DoubleAnimation(fromY, 0.0, dur);
        yAnim.EasingFunction = ease;
        el.BeginAnimation(UIElement.OpacityProperty, opAnim);
        tt.BeginAnimation(TranslateTransform.YProperty, yAnim);
    }

    internal static void FadeIn(UIElement el, double fromOpacity, int ms) {
        if (el == null) return;
        if (!Enabled || ms <= 0) {
            el.BeginAnimation(UIElement.OpacityProperty, null);
            el.Opacity = 1.0;
            return;
        }
        var anim = new DoubleAnimation(fromOpacity, 1.0, new Duration(TimeSpan.FromMilliseconds(ms)));
        anim.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
        el.BeginAnimation(UIElement.OpacityProperty, anim);
    }

    internal static void FadeOut(UIElement el, int ms, Action onCompleted) {
        if (el == null) {
            if (onCompleted != null) onCompleted();
            return;
        }
        if (!Enabled || ms <= 0) {
            el.BeginAnimation(UIElement.OpacityProperty, null);
            el.Opacity = 0.0;
            if (onCompleted != null) onCompleted();
            return;
        }
        var anim = new DoubleAnimation(el.Opacity, 0.0, new Duration(TimeSpan.FromMilliseconds(ms)));
        anim.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
        if (onCompleted != null) {
            anim.Completed += (s, e) => onCompleted();
        }
        el.BeginAnimation(UIElement.OpacityProperty, anim);
    }

    static Window CreateDialog(Window owner, string title, double width, out StackPanel body) {
        var rootBorder = new Border { Padding = new Thickness(24, 20, 24, 20) };
        body = new StackPanel();
        rootBorder.Child = body;

        var w = new Window {
            Title = String.IsNullOrEmpty(title) ? "声熠工具箱" : title,
            Width = width,
            MinWidth = 360,
            MaxHeight = Math.Max(360, SystemParameters.WorkArea.Height * 0.82),
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            UseLayoutRounding = true,
            FontFamily = owner != null ? owner.FontFamily : new FontFamily("Microsoft YaHei UI"),
            FontSize = 13,
            Content = rootBorder
        };
        TextOptions.SetTextFormattingMode(w, TextFormattingMode.Display);

        if (owner != null && owner.IsVisible) {
            w.Owner = owner;
            w.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        } else {
            w.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        if (owner != null && owner.Resources != null && owner.Resources.MergedDictionaries.Count > 0) {
            foreach (var dict in owner.Resources.MergedDictionaries) {
                w.Resources.MergedDictionaries.Add(dict);
            }
        } else {
            w.Resources.MergedDictionaries.Add(Theme.LoadDictionary());
        }
        w.SetResourceReference(Control.BackgroundProperty, "AppBackground");
        w.SetResourceReference(Control.ForegroundProperty, "TextPrimary");

        w.Loaded += (s, e) => FadeSlideIn(rootBorder, 0.25, 8, 220);
        return w;
    }

    static UIElement BuildDialogHeader(string title, bool isWarning) {
        var row = new StackPanel {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 14)
        };
        var badge = new Border {
            Width = 34,
            Height = 34,
            CornerRadius = new CornerRadius(9),
            Margin = new Thickness(0, 0, 12, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        badge.SetResourceReference(Border.BackgroundProperty, isWarning ? "WarningSurface" : "BrandSoft");
        var icon = new TextBlock {
            Text = isWarning ? "\uE7BA" : "\uE946",
            FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 16,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        icon.SetResourceReference(TextBlock.ForegroundProperty, isWarning ? "Warning" : "Brand");
        badge.Child = icon;
        row.Children.Add(badge);

        var heading = new TextBlock {
            Text = title,
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 360
        };
        heading.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
        row.Children.Add(heading);
        return row;
    }

    static ScrollViewer BuildScrollableMessage(string message) {
        var tb = new TextBlock {
            Text = message ?? "",
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 22,
            FontSize = 13
        };
        tb.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
        return new ScrollViewer {
            Content = tb,
            MaxHeight = 320,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(0, 0, 4, 0)
        };
    }

    internal static bool ShowConfirm(Window owner, string title, string message, string confirmText, string cancelText, bool isWarning) {
        string dlgTitle = String.IsNullOrEmpty(title) ? "确认操作" : title;
        string okLabel = String.IsNullOrEmpty(confirmText) ? "确定" : confirmText;
        string cancelLabel = String.IsNullOrEmpty(cancelText) ? "取消" : cancelText;

        StackPanel body;
        var w = CreateDialog(owner, dlgTitle, 476, out body);
        body.Children.Add(BuildDialogHeader(dlgTitle, isWarning));
        body.Children.Add(BuildScrollableMessage(message));

        bool confirmed = false;
        var footer = new StackPanel {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 20, 0, 0)
        };

        var cancelBtn = new Button {
            Content = cancelLabel,
            MinWidth = 88,
            IsCancel = true,
            Margin = new Thickness(0, 0, 10, 0)
        };
        cancelBtn.SetResourceReference(FrameworkElement.StyleProperty, "SecondaryBtn");
        cancelBtn.Click += (s, e) => { confirmed = false; w.Close(); };

        var okBtn = new Button {
            Content = okLabel,
            MinWidth = 96,
            Margin = new Thickness(0)
        };
        okBtn.SetResourceReference(FrameworkElement.StyleProperty, "PrimaryBtn");
        okBtn.Click += (s, e) => { confirmed = true; w.Close(); };

        footer.Children.Add(cancelBtn);
        footer.Children.Add(okBtn);
        body.Children.Add(footer);

        // Safety default: focus stays on Cancel so accidental Enter/Space never triggers destructive actions.
        w.Loaded += (s, e) => cancelBtn.Focus();
        w.ShowDialog();
        return confirmed;
    }

    internal static void ShowNotice(Window owner, string title, string message, bool isWarning) {
        string dlgTitle = String.IsNullOrEmpty(title) ? "声熠工具箱" : title;
        StackPanel body;
        var w = CreateDialog(owner, dlgTitle, 464, out body);
        body.Children.Add(BuildDialogHeader(dlgTitle, isWarning));
        body.Children.Add(BuildScrollableMessage(message));

        var footer = new StackPanel {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 20, 0, 0)
        };
        var okBtn = new Button {
            Content = "确定",
            MinWidth = 96,
            IsDefault = true,
            IsCancel = true,
            Margin = new Thickness(0)
        };
        okBtn.SetResourceReference(FrameworkElement.StyleProperty, "PrimaryBtn");
        okBtn.Click += (s, e) => w.Close();
        footer.Children.Add(okBtn);
        body.Children.Add(footer);

        w.Loaded += (s, e) => okBtn.Focus();
        w.ShowDialog();
    }

    internal static int ShowChoice(Window owner, string title, string prompt, string[] choices) {
        string dlgTitle = String.IsNullOrEmpty(title) ? "选择操作" : title;
        StackPanel body;
        var w = CreateDialog(owner, dlgTitle, 486, out body);
        body.Children.Add(BuildDialogHeader(dlgTitle, false));
        body.Children.Add(BuildScrollableMessage(prompt));

        int answer = -1;
        var list = new StackPanel { Margin = new Thickness(0, 18, 0, 0) };
        if (choices != null) {
            for (int i = 0; i < choices.Length; i++) {
                int idx = i;
                var btn = new Button {
                    Content = choices[i],
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    Margin = new Thickness(0, 0, 0, 8)
                };
                btn.SetResourceReference(FrameworkElement.StyleProperty, i == 0 ? "PrimaryBtn" : "SecondaryBtn");
                btn.Click += (s, e) => { answer = idx; w.Close(); };
                list.Children.Add(btn);
            }
        }

        var cancelBtn = new Button {
            Content = "取消",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsCancel = true,
            Margin = new Thickness(0, 2, 0, 0)
        };
        cancelBtn.SetResourceReference(FrameworkElement.StyleProperty, "SubtleBtn");
        cancelBtn.Click += (s, e) => { answer = -1; w.Close(); };
        list.Children.Add(cancelBtn);
        body.Children.Add(list);

        w.Loaded += (s, e) => cancelBtn.Focus();
        w.ShowDialog();
        return answer;
    }
}
}
