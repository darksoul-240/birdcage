using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MediaColor = System.Windows.Media.Color;
using MediaBrush = System.Windows.Media.Brush;
using MediaBrushes = System.Windows.Media.Brushes;

namespace BirdcageApp
{
    // ═══════════════════════════════════════════════════════════════════
    //  BIRDCAGE  —  Tactical Detention / High-Security Panopticon Theme
    //  "High-Security Digital Solitary meets brutalist telemetry."
    // ═══════════════════════════════════════════════════════════════════
    public static class UiTheme
    {
        // ── Surfaces ──────────────────────────────────────────────────
        public static readonly MediaBrush BgWindow     = FreezeBrush(0x0B, 0x0C, 0x0E);  // obsidian matte
        public static readonly MediaBrush BgDeep       = FreezeBrush(0x07, 0x08, 0x09);  // void
        public static readonly MediaBrush BgCard       = FreezeBrush(0x13, 0x15, 0x1A);  // recessed steel
        public static readonly MediaBrush BgCardHover  = FreezeBrush(0x1C, 0x1F, 0x27);  // slightly lifted
        public static readonly MediaBrush BgInput      = FreezeBrush(0x0F, 0x10, 0x14);  // terminal input
        public static readonly MediaBrush BgStripe     = FreezeBrushAlpha(0x18, 0xF5, 0x9E, 0x0B); // caution stripe overlay

        // ── Hairline borders ──────────────────────────────────────────
        public static readonly MediaBrush BorderSubtle = FreezeBrush(0x2A, 0x2D, 0x34);  // 1 px hairline
        public static readonly MediaBrush BorderMid    = FreezeBrush(0x38, 0x3C, 0x48);
        public static readonly MediaBrush BorderHot    = FreezeBrush(0xF5, 0x9E, 0x0B);  // hazard amber edge

        // ── Typography ───────────────────────────────────────────────
        public static readonly MediaBrush TextPrimary   = FreezeBrush(0xF0, 0xF2, 0xF5);
        public static readonly MediaBrush TextSecondary = FreezeBrush(0x9A, 0x9E, 0xAF);
        public static readonly MediaBrush TextMuted     = FreezeBrush(0x55, 0x59, 0x68);
        public static readonly MediaBrush TextDim       = FreezeBrush(0x38, 0x3C, 0x48);

        // ── Lockdown Emerald (armed / caged) ──────────────────────────
        public static readonly MediaBrush Green         = FreezeBrush(0x10, 0xB9, 0x81);
        public static readonly MediaBrush GreenSoft     = FreezeBrushAlpha(0x28, 0x10, 0xB9, 0x81);
        public static readonly MediaBrush GreenGlow     = FreezeBrushAlpha(0x50, 0x10, 0xB9, 0x81);

        // ── Siren Crimson (violation / arrest / shame) ────────────────
        public static readonly MediaBrush Red           = FreezeBrush(0xEF, 0x44, 0x44);
        public static readonly MediaBrush RedSoft       = FreezeBrushAlpha(0x28, 0xEF, 0x44, 0x44);
        public static readonly MediaBrush RedGlow       = FreezeBrushAlpha(0x55, 0xEF, 0x44, 0x44);
        public static readonly MediaBrush RedDeep       = FreezeBrush(0xDC, 0x26, 0x26);

        // ── Hazard Amber (caged mode accent / warnings) ───────────────
        public static readonly MediaBrush Amber         = FreezeBrush(0xF5, 0x9E, 0x0B);
        public static readonly MediaBrush AmberSoft     = FreezeBrushAlpha(0x28, 0xF5, 0x9E, 0x0B);
        public static readonly MediaBrush AmberGlow     = FreezeBrushAlpha(0x50, 0xF5, 0x9E, 0x0B);

        // ── Exposed Warning Orange (unlocked / vulnerable) ────────────
        public static readonly MediaBrush Orange        = FreezeBrush(0xF9, 0x73, 0x16);
        public static readonly MediaBrush OrangeSoft    = FreezeBrushAlpha(0x28, 0xF9, 0x73, 0x16);

        // ── Status Blue ───────────────────────────────────────────────
        public static readonly MediaBrush Blue          = FreezeBrush(0x38, 0xBD, 0xF8);
        public static readonly MediaBrush BlueSoft      = FreezeBrushAlpha(0x22, 0x38, 0xBD, 0xF8);

        // ── Helpers ───────────────────────────────────────────────────
        private static MediaBrush FreezeBrush(byte r, byte g, byte b)
        {
            SolidColorBrush brush = new SolidColorBrush(MediaColor.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        private static MediaBrush FreezeBrushAlpha(byte a, byte r, byte g, byte b)
        {
            SolidColorBrush brush = new SolidColorBrush(MediaColor.FromArgb(a, r, g, b));
            brush.Freeze();
            return brush;
        }

        // ── Typography ───────────────────────────────────────────────
        /// <summary>Geometric sans-serif for UI labels.</summary>
        public static FontFamily PrimaryFont
        {
            get { return new FontFamily("Segoe UI Variable, Segoe UI, Arial"); }
        }

        /// <summary>Tabular mono for timers, counters, hostnames, case IDs.</summary>
        public static FontFamily MonoFont
        {
            get { return new FontFamily("Cascadia Mono, Consolas, Courier New"); }
        }

        // ── Button factory ────────────────────────────────────────────
        public static Button CreatePillButton(
            string text,
            MediaBrush bg,
            MediaBrush hoverBg,
            MediaBrush fg,
            MediaBrush border,
            double fontSize,
            FontWeight weight,
            Thickness padding,
            double cornerRadius)
        {
            Button btn = new Button
            {
                Content = text,
                Foreground = fg,
                Background = bg,
                BorderBrush = border ?? MediaBrushes.Transparent,
                BorderThickness = new Thickness(border != null ? 1 : 0),
                FontFamily = PrimaryFont,
                FontSize = fontSize,
                FontWeight = weight,
                Padding = padding,
                Cursor = System.Windows.Input.Cursors.Hand,
                FocusVisualStyle = null
            };

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.Name = "bd";
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            borderFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            borderFactory.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(cornerRadius));
            borderFactory.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            FrameworkElementFactory cpFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            cpFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cpFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(cpFactory);
            template.VisualTree = borderFactory;

            Trigger hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, hoverBg, "bd"));
            template.Triggers.Add(hoverTrigger);

            Trigger disabledTrigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabledTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.38));
            template.Triggers.Add(disabledTrigger);

            btn.Template = template;
            return btn;
        }

        public static TextBox CreateDarkTextBox(string placeholder, double fontSize)
        {
            TextBox tb = new TextBox
            {
                Background = BgInput,
                Foreground = TextPrimary,
                CaretBrush = Amber,
                BorderBrush = BorderSubtle,
                BorderThickness = new Thickness(1),
                FontFamily = MonoFont,
                FontSize = fontSize,
                Padding = new Thickness(8, 6, 8, 6),
                VerticalContentAlignment = VerticalAlignment.Center,
                Tag = placeholder
            };
            return tb;
        }

        // ── Recessed stat tile (instrumentation gauge look) ──────────
        public static Border MakeStatTile(int col, string label, out TextBlock valBlock, bool shame = false)
        {
            MediaBrush valColor = shame ? Red : Amber;
            valBlock = new TextBlock
            {
                Text = "0",
                Foreground = valColor,
                FontFamily = MonoFont,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            TextBlock lbl = new TextBlock
            {
                Text = label,
                Foreground = TextMuted,
                FontFamily = PrimaryFont,
                FontSize = 9,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            StackPanel stack = new StackPanel { Orientation = Orientation.Vertical };
            stack.Children.Add(valBlock);
            stack.Children.Add(lbl);

            MediaBrush tileBg = shame
                ? FreezeBrushAlpha(0x20, 0xEF, 0x44, 0x44)
                : BgCard;
            MediaBrush tileBorder = shame ? RedSoft : BorderSubtle;

            Border tile = new Border
            {
                Background = tileBg,
                BorderBrush = tileBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(4, 8, 4, 8),
                Margin = new Thickness(col == 0 ? 0 : 3, 0, col == 3 ? 0 : 3, 0),
                Child = stack
            };
            Grid.SetColumn(tile, col);
            return tile;
        }

        // ── Hairline divider ─────────────────────────────────────────
        public static Border MakeDivider()
        {
            return new Border
            {
                Height = 1,
                Background = BorderSubtle,
                Margin = new Thickness(0, 5, 0, 10)
            };
        }

        // ── Section label (e.g. "CAGED TARGETS") ─────────────────────
        public static TextBlock MakeSectionLabel(string text)
        {
            return new TextBlock
            {
                Text = text,
                Foreground = TextMuted,
                FontFamily = MonoFont,
                FontSize = 9.5,
                FontWeight = FontWeights.Bold
            };
        }

        // ── Status LED dot ───────────────────────────────────────────
        public static System.Windows.Shapes.Ellipse MakeStatusLed(MediaBrush color)
        {
            var led = new System.Windows.Shapes.Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = color,
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = ((SolidColorBrush)color).Color,
                    BlurRadius = 7,
                    ShadowDepth = 0,
                    Opacity = 0.9
                }
            };
            return led;
        }
    }
}
