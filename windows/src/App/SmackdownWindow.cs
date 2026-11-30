using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using BirdcageCore;

namespace BirdcageApp
{
    // ═══════════════════════════════════════════════════════════════════
    //  SmackdownWindow  — Tactical Arrest Warrant / Bodycam Freeze-Frame
    //  Appears for 6 s when AppWatchdog catches and terminates a caged app.
    // ═══════════════════════════════════════════════════════════════════
    public class SmackdownWindow : Window
    {
        private readonly DispatcherTimer _autoCloseTimer;
        private const double AutoCloseSecs = 6.0;
        private double _elapsed;
        private Border _countdownFill;
        private Border _countdownTrack;

        private static readonly Random _rng = new Random();

        public SmackdownWindow(AppArrestEvent arrest, List<DailyGoal> unfinishedGoals)
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            ShowActivated = false;
            Width = 440;
            SizeToContent = SizeToContent.Height;

            // ── Outer shell: simulates a "police bodycam freeze-frame" ───────
            Border outer = new Border
            {
                Background = UiTheme.BgWindow,
                BorderBrush = UiTheme.Red,
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(4),     // blocky, not soft
                Padding = new Thickness(0),
                Margin = new Thickness(10)
            };
            outer.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = System.Windows.Media.Color.FromRgb(0xEF, 0x44, 0x44),
                BlurRadius = 24,
                ShadowDepth = 0,
                Opacity = 0.4
            };

            StackPanel root = new StackPanel { Orientation = Orientation.Vertical };
            outer.Child = root;
            Content = outer;

            // ── Top viewfinder bar ────────────────────────────────────────────
            Border topBar = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xEF, 0x44, 0x44)),
                Padding = new Thickness(12, 6, 12, 6)
            };
            Grid topGrid = new Grid();
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Corner bracket left
            topGrid.Children.Add(new TextBlock
            {
                Text = "[ ● REC  4K ]",
                Foreground = Brushes.White,
                FontFamily = UiTheme.MonoFont,
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            });

            // Centre: PROCESS TERMINATED stamp
            TextBlock stamp = new TextBlock
            {
                Text = "PROCESS TERMINATED",
                Foreground = Brushes.White,
                FontFamily = UiTheme.MonoFont,
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(stamp, 1);
            topGrid.Children.Add(stamp);

            // Case ID right
            int caseNum = _rng.Next(100, 999);
            TextBlock caseId = new TextBlock
            {
                Text = string.Format("CASE #{0:000}", caseNum),
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF)),
                FontFamily = UiTheme.MonoFont,
                FontSize = 10,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(caseId, 2);
            topGrid.Children.Add(caseId);

            topBar.Child = topGrid;
            root.Children.Add(topBar);

            // ── Main content area ─────────────────────────────────────────────
            StackPanel body = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Margin = new Thickness(16, 14, 16, 14)
            };

            // Arrested app name pill
            string targetLabel = string.IsNullOrWhiteSpace(arrest.DisplayName)
                ? arrest.ProcessName
                : arrest.DisplayName;

            Border namePill = new Border
            {
                Background = UiTheme.RedSoft,
                BorderBrush = UiTheme.Red,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(10, 4, 10, 4),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 10),
                Child = new TextBlock
                {
                    Text = targetLabel.ToUpperInvariant() + ".EXE",
                    Foreground = UiTheme.Red,
                    FontFamily = UiTheme.MonoFont,
                    FontSize = 10,
                    FontWeight = FontWeights.Bold
                }
            };
            body.Children.Add(namePill);

            // Headline arrest roast
            string headline = Roasts.FormatTargetRoast(Roasts.Random(Roasts.AppArrestHeadlines), targetLabel);
            body.Children.Add(new TextBlock
            {
                Text = headline,
                Foreground = UiTheme.TextPrimary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            });

            // Charge / specific roast
            string specific = Roasts.SpecificSiteFlavor(arrest.Pattern);
            string subtitle = !string.IsNullOrEmpty(specific)
                ? specific
                : Roasts.FormatTargetRoast(Roasts.Random(Roasts.AppArrestSubtitles), targetLabel);

            // "Charge" label
            Border chargeBox = new Border
            {
                Background = UiTheme.BgCard,
                BorderBrush = UiTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 10)
            };
            StackPanel chargeStack = new StackPanel { Orientation = Orientation.Vertical };
            chargeStack.Children.Add(new TextBlock
            {
                Text = "CHARGE:",
                Foreground = UiTheme.TextMuted,
                FontFamily = UiTheme.MonoFont,
                FontSize = 9,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 4)
            });
            chargeStack.Children.Add(new TextBlock
            {
                Text = subtitle,
                Foreground = UiTheme.TextSecondary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap
            });
            chargeBox.Child = chargeStack;
            body.Children.Add(chargeBox);

            // Unfinished goals — "OPEN VIOLATIONS"
            if (unfinishedGoals != null && unfinishedGoals.Count > 0)
            {
                Border goalsBox = new Border
                {
                    Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0x18, 0xF5, 0x9E, 0x0B)),
                    BorderBrush = UiTheme.Amber,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(3),
                    Padding = new Thickness(10, 8, 10, 8),
                    Margin = new Thickness(0, 0, 0, 10)
                };
                StackPanel gStack = new StackPanel { Orientation = Orientation.Vertical };
                gStack.Children.Add(new TextBlock
                {
                    Text = "OPEN VIOLATIONS (WHAT YOU SHOULD BE DOING):",
                    Foreground = UiTheme.Amber,
                    FontFamily = UiTheme.MonoFont,
                    FontSize = 9,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, 0, 0, 6)
                });
                int limit = Math.Min(3, unfinishedGoals.Count);
                for (int i = 0; i < limit; i++)
                {
                    gStack.Children.Add(new TextBlock
                    {
                        Text = "▶  " + unfinishedGoals[i].Text,
                        Foreground = UiTheme.TextPrimary,
                        FontFamily = UiTheme.PrimaryFont,
                        FontSize = 12,
                        Margin = new Thickness(0, 1, 0, 1),
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });
                }
                goalsBox.Child = gStack;
                body.Children.Add(goalsBox);
            }

            // Dismiss button
            Button dismissBtn = UiTheme.CreatePillButton(
                "Back To Work — Noted, Counsellor",
                UiTheme.Green,
                new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x05, 0x96, 0x69)),
                UiTheme.BgDeep,
                null,
                12,
                FontWeights.Bold,
                new Thickness(12, 7, 12, 7),
                4
            );
            dismissBtn.Click += (s, e) => Close();
            body.Children.Add(dismissBtn);

            root.Children.Add(body);

            // ── Auto-close countdown shrink bar ───────────────────────────────
            _countdownTrack = new Border
            {
                Height = 3,
                Background = UiTheme.BgCard,
                CornerRadius = new CornerRadius(0, 0, 4, 4)
            };
            _countdownFill = new Border
            {
                Background = UiTheme.Red,
                HorizontalAlignment = HorizontalAlignment.Left,
                Height = 3,
                Width = 440    // starts full width
            };
            Grid cGrid = new Grid();
            cGrid.Children.Add(_countdownFill);
            _countdownTrack.Child = cGrid;
            root.Children.Add(_countdownTrack);

            // Position bottom-right
            Loaded += (s, e) =>
            {
                Rect work = SystemParameters.WorkArea;
                Left = work.Right - ActualWidth - 16;
                Top = work.Bottom - ActualHeight - 16;
            };

            // Timer: 50ms tick, shrinks bar, then closes
            DispatcherTimer shrinkTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            shrinkTimer.Tick += (s, e) =>
            {
                _elapsed += 0.05;
                double pct = Math.Max(0, 1.0 - _elapsed / AutoCloseSecs);
                double w = _countdownFill.ActualWidth > 0 ? _countdownFill.ActualWidth : 440;
                // We track width of the track
                double trackW = _countdownTrack.ActualWidth > 0 ? _countdownTrack.ActualWidth : 440;
                _countdownFill.Width = trackW * pct;
                if (_elapsed >= AutoCloseSecs)
                {
                    shrinkTimer.Stop();
                    Close();
                }
            };
            shrinkTimer.Start();

            _autoCloseTimer = shrinkTimer;
            Closed += (s, e) => _autoCloseTimer.Stop();
        }
    }
}
