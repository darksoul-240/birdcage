using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using BirdcageCore;

namespace BirdcageApp
{
    /// <summary>
    /// Dramatic floating roast popup whenever AppWatchdog catches and terminates a caged application.
    /// </summary>
    public class SmackdownWindow : Window
    {
        private readonly DispatcherTimer _autoCloseTimer;

        public SmackdownWindow(AppArrestEvent arrest, List<DailyGoal> unfinishedGoals)
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            ShowActivated = false;
            Width = 420;
            SizeToContent = SizeToContent.Height;

            Border outer = new Border
            {
                Background = UiTheme.BgWindow,
                BorderBrush = UiTheme.Red,
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(18),
                Margin = new Thickness(10)
            };
            outer.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 20,
                ShadowDepth = 4,
                Opacity = 0.65
            };

            StackPanel stack = new StackPanel { Orientation = Orientation.Vertical };
            outer.Child = stack;
            Content = outer;

            Border badge = new Border
            {
                Background = UiTheme.RedSoft,
                BorderBrush = UiTheme.Red,
                BorderThickness = new Thickness(0.8),
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(10, 3, 10, 3),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 10),
                Child = new TextBlock
                {
                    Text = "🚨 APP ARRESTED IN 4K",
                    Foreground = UiTheme.Red,
                    FontFamily = UiTheme.MonoFont,
                    FontSize = 10.5,
                    FontWeight = FontWeights.Bold
                }
            };
            stack.Children.Add(badge);

            string targetLabel = string.IsNullOrWhiteSpace(arrest.DisplayName) ? arrest.ProcessName : arrest.DisplayName;
            string headline = Roasts.FormatTargetRoast(Roasts.Random(Roasts.AppArrestHeadlines), targetLabel);
            string specific = Roasts.SpecificSiteFlavor(arrest.Pattern);
            string subtitle = !string.IsNullOrEmpty(specific)
                ? specific
                : Roasts.FormatTargetRoast(Roasts.Random(Roasts.AppArrestSubtitles), targetLabel);

            stack.Children.Add(new TextBlock
            {
                Text = headline,
                Foreground = UiTheme.TextPrimary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 19,
                FontWeight = FontWeights.Bold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            });

            stack.Children.Add(new TextBlock
            {
                Text = subtitle,
                Foreground = UiTheme.TextSecondary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12)
            });

            if (unfinishedGoals != null && unfinishedGoals.Count > 0)
            {
                StackPanel gStack = new StackPanel { Orientation = Orientation.Vertical };
                gStack.Children.Add(new TextBlock
                {
                    Text = "GO DO THIS INSTEAD:",
                    Foreground = UiTheme.TextSecondary,
                    FontFamily = UiTheme.PrimaryFont,
                    FontSize = 10,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, 0, 0, 5)
                });
                int limit = Math.Min(3, unfinishedGoals.Count);
                for (int i = 0; i < limit; i++)
                {
                    gStack.Children.Add(new TextBlock
                    {
                        Text = "○  " + unfinishedGoals[i].Text,
                        Foreground = UiTheme.TextPrimary,
                        FontFamily = UiTheme.PrimaryFont,
                        FontSize = 12.5,
                        Margin = new Thickness(0, 1, 0, 1),
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });
                }
                stack.Children.Add(new Border
                {
                    Background = UiTheme.BgCard,
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(12),
                    Margin = new Thickness(0, 0, 0, 12),
                    Child = gStack
                });
            }

            Button dismissBtn = UiTheme.CreatePillButton(
                "Back To Work (My Bad)",
                UiTheme.Green,
                new SolidColorBrush(Color.FromRgb(22, 163, 74)),
                UiTheme.BgDeep,
                null,
                12.5,
                FontWeights.Bold,
                new Thickness(12, 8, 12, 8),
                8
            );
            dismissBtn.Click += (s, e) => Close();
            stack.Children.Add(dismissBtn);

            Loaded += (s, e) =>
            {
                Rect work = SystemParameters.WorkArea;
                Left = work.Right - ActualWidth - 16;
                Top = work.Bottom - ActualHeight - 16;
            };

            _autoCloseTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
            _autoCloseTimer.Tick += (s, e) =>
            {
                _autoCloseTimer.Stop();
                Close();
            };
            _autoCloseTimer.Start();

            Closed += (s, e) => _autoCloseTimer.Stop();
        }
    }
}

