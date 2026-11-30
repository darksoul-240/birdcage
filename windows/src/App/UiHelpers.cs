using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MediaColor = System.Windows.Media.Color;
using MediaBrush = System.Windows.Media.Brush;
using MediaBrushes = System.Windows.Media.Brushes;

namespace BirdcageApp
{
    public static class UiTheme
    {
        public static readonly MediaBrush BgWindow = FreezeBrush(18, 18, 22);
        public static readonly MediaBrush BgDeep = FreezeBrush(11, 11, 13);
        public static readonly MediaBrush BgCard = FreezeBrush(26, 26, 33);
        public static readonly MediaBrush BgCardHover = FreezeBrush(35, 35, 44);
        public static readonly MediaBrush BgInput = FreezeBrush(20, 20, 26);
        public static readonly MediaBrush BorderSubtle = FreezeBrush(44, 44, 54);
        public static readonly MediaBrush TextPrimary = FreezeBrush(244, 244, 246);
        public static readonly MediaBrush TextSecondary = FreezeBrush(154, 154, 166);
        public static readonly MediaBrush TextMuted = FreezeBrush(106, 106, 118);

        public static readonly MediaBrush Green = FreezeBrush(34, 197, 94);
        public static readonly MediaBrush GreenSoft = FreezeBrushAlpha(38, 34, 197, 94);
        public static readonly MediaBrush Red = FreezeBrush(239, 68, 68);
        public static readonly MediaBrush RedSoft = FreezeBrushAlpha(38, 239, 68, 68);
        public static readonly MediaBrush Orange = FreezeBrush(245, 158, 11);
        public static readonly MediaBrush OrangeSoft = FreezeBrushAlpha(38, 245, 158, 11);
        public static readonly MediaBrush Blue = FreezeBrush(59, 130, 246);
        public static readonly MediaBrush BlueSoft = FreezeBrushAlpha(34, 59, 130, 246);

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

        public static FontFamily PrimaryFont
        {
            get { return new FontFamily("Segoe UI Variable, Segoe UI, Arial"); }
        }

        public static FontFamily MonoFont
        {
            get { return new FontFamily("Cascadia Mono, Consolas, Courier New"); }
        }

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
            disabledTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.42));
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
                CaretBrush = TextPrimary,
                BorderBrush = BorderSubtle,
                BorderThickness = new Thickness(1),
                FontFamily = PrimaryFont,
                FontSize = fontSize,
                Padding = new Thickness(8, 6, 8, 6),
                VerticalContentAlignment = VerticalAlignment.Center,
                Tag = placeholder
            };
            return tb;
        }
    }
}

