using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using BirdcageCore;

namespace BirdcageApp
{
    // ═══════════════════════════════════════════════════════════════════
    //  TrayPopoverWindow  —  Tactical Detention Control Panel
    //  "Panopticon HQ" aesthetic: recessed steel, hairline borders,
    //  status LEDs, tabular mono counters, hazard accents.
    // ═══════════════════════════════════════════════════════════════════
    public class TrayPopoverWindow : Window
    {
        private readonly AppController _controller;
        private bool _suppressDeactivate;
        private int _activeCageTab;   // 0 = Websites, 1 = Apps
        private bool _showPresets;
        private int _lockDurationMinutes; // 0 = indefinite (∞)

        // Header
        private readonly Ellipse _statusLed;
        private readonly TextBlock _statusBadgeText;
        private readonly Border _statusBadge;
        private readonly TextBlock _subtitleText;
        private readonly TextBlock _sessionOdometer;

        // Actions / banners
        private readonly StackPanel _actionPanel;
        private readonly StackPanel _bannerPanel;

        // Cage controls
        private readonly StackPanel _cageTabsPanel;
        private readonly TextBox _cageInputBox;
        private readonly TextBlock _cageInputPlaceholder;
        private readonly Button _cageAddBtn;
        private readonly StackPanel _cageToolsPanel;
        private readonly WrapPanel _presetsWrap;
        private readonly StackPanel _cageListPanel;

        // Goals
        private readonly TextBox _goalInputBox;
        private readonly TextBlock _goalInputPlaceholder;
        private readonly Button _goalAddBtn;
        private readonly Button _clearDoneBtn;
        private readonly StackPanel _goalsListPanel;

        // Stats
        private readonly TextBlock _statFocusVal;
        private readonly TextBlock _statCaughtVal;
        private readonly TextBlock _statResistedVal;
        private readonly TextBlock _statCowardVal;
        private readonly Border _cowardTile;

        // Footer
        private readonly StackPanel _footerRightPanel;

        // Odometer refresh
        private readonly DispatcherTimer _odoTimer;

        public TrayPopoverWindow(AppController controller)
        {
            _controller = controller;
            _lockDurationMinutes = _controller.Store.LastLockDurationMinutes;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            Width = 400;
            SizeToContent = SizeToContent.Height;

            Deactivated += (s, e) =>
            {
                if (!_suppressDeactivate && IsVisible) Hide();
            };
            PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape) Hide();
            };

            // ── Outer shell ───────────────────────────────────────────────────
            Border outerBorder = new Border
            {
                Background = UiTheme.BgWindow,
                BorderBrush = UiTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(0),
                Margin = new Thickness(8)
            };
            outerBorder.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 24,
                ShadowDepth = 6,
                Opacity = 0.65
            };

            StackPanel root = new StackPanel { Orientation = Orientation.Vertical };
            outerBorder.Child = root;
            Content = outerBorder;

            // ═══════════════════════════════════════════════════════════
            //  HEADER  — Lock Mechanism Header
            // ═══════════════════════════════════════════════════════════
            Border headerBar = new Border
            {
                Background = UiTheme.BgCard,
                BorderBrush = UiTheme.BorderSubtle,
                BorderThickness = new Thickness(0, 0, 0, 1),
                CornerRadius = new CornerRadius(5, 5, 0, 0),
                Padding = new Thickness(14, 10, 14, 10)
            };

            Grid headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });     // LED
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });     // icon+name
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });  // subtitle
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });     // badge + odometer

            // Status LED (glowing dot)
            _statusLed = new Ellipse
            {
                Width = 9,
                Height = 9,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            Grid.SetColumn(_statusLed, 0);
            headerGrid.Children.Add(_statusLed);

            // App name
            StackPanel titleStack = new StackPanel { Orientation = Orientation.Vertical };
            titleStack.Children.Add(new TextBlock
            {
                Text = "B I R D C A G E",
                Foreground = UiTheme.TextPrimary,
                FontFamily = UiTheme.MonoFont,
                FontSize = 12,
                FontWeight = FontWeights.Bold
            });
            _subtitleText = new TextBlock
            {
                Foreground = UiTheme.TextMuted,
                FontFamily = UiTheme.MonoFont,
                FontSize = 9.5,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            titleStack.Children.Add(_subtitleText);
            Grid.SetColumn(titleStack, 1);
            headerGrid.Children.Add(titleStack);

            // Odometer + badge stack
            StackPanel badgeStack = new StackPanel
            {
                Orientation = Orientation.Vertical,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            _sessionOdometer = new TextBlock
            {
                Foreground = UiTheme.Amber,
                FontFamily = UiTheme.MonoFont,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 0, 0, 2)
            };
            badgeStack.Children.Add(_sessionOdometer);

            _statusBadgeText = new TextBlock
            {
                FontFamily = UiTheme.MonoFont,
                FontSize = 9,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            _statusBadge = new Border
            {
                CornerRadius = new CornerRadius(2),
                Padding = new Thickness(7, 2, 7, 2),
                HorizontalAlignment = HorizontalAlignment.Right,
                Child = _statusBadgeText
            };
            badgeStack.Children.Add(_statusBadge);

            Grid.SetColumn(badgeStack, 3);
            headerGrid.Children.Add(badgeStack);

            headerBar.Child = headerGrid;
            root.Children.Add(headerBar);

            // ── Caution-stripe accent line (caged mode highlight) ─────────────
            // This is a 2px top-accent stripe, only shows when caged.
            // We re-render it via RefreshUI by setting BgStripe / Transparent.

            // ═══════════════════════════════════════════════════════════
            //  INNER CONTENT PADDING WRAPPER
            // ═══════════════════════════════════════════════════════════
            StackPanel inner = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Margin = new Thickness(14, 10, 14, 12)
            };
            root.Children.Add(inner);

            // Primary action panel
            _actionPanel = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 10) };
            inner.Children.Add(_actionPanel);

            // Banners
            _bannerPanel = new StackPanel { Orientation = Orientation.Vertical };
            inner.Children.Add(_bannerPanel);

            inner.Children.Add(UiTheme.MakeDivider());

            // ═══════════════════════════════════════════════════════════
            //  CAGED TARGETS — with HOSTS / WATCHDOG badges
            // ═══════════════════════════════════════════════════════════
            StackPanel cageSection = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 8) };

            Grid cageTitleRow = new Grid { Margin = new Thickness(0, 0, 0, 7) };
            cageTitleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cageTitleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            cageTitleRow.Children.Add(UiTheme.MakeSectionLabel("CAGED TARGETS"));

            _cageTabsPanel = new StackPanel { Orientation = Orientation.Horizontal };
            Grid.SetColumn(_cageTabsPanel, 1);
            cageTitleRow.Children.Add(_cageTabsPanel);
            cageSection.Children.Add(cageTitleRow);

            // Input row
            Grid cageInputGrid = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            cageInputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cageInputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Grid cageBoxWrap = new Grid();
            _cageInputBox = UiTheme.CreateDarkTextBox("", 11.5);
            _cageInputPlaceholder = new TextBlock
            {
                Text = "Add domain (reddit.com, youtube.com/shorts)...",
                Foreground = UiTheme.TextMuted,
                FontFamily = UiTheme.MonoFont,
                FontSize = 10.5,
                IsHitTestVisible = false,
                Margin = new Thickness(10, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _cageInputBox.TextChanged += (s, e) =>
            {
                _cageInputPlaceholder.Visibility =
                    string.IsNullOrEmpty(_cageInputBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            };
            _cageInputBox.KeyDown += (s, e) => { if (e.Key == Key.Enter) SubmitCageTarget(); };
            cageBoxWrap.Children.Add(_cageInputBox);
            cageBoxWrap.Children.Add(_cageInputPlaceholder);
            Grid.SetColumn(cageBoxWrap, 0);
            cageInputGrid.Children.Add(cageBoxWrap);

            _cageAddBtn = UiTheme.CreatePillButton(
                "+ LOCK",
                UiTheme.BgCard,
                UiTheme.AmberSoft,
                UiTheme.Amber,
                UiTheme.BorderSubtle,
                10, FontWeights.Bold,
                new Thickness(10, 5, 10, 5), 3);
            _cageAddBtn.Margin = new Thickness(6, 0, 0, 0);
            _cageAddBtn.Click += (s, e) => SubmitCageTarget();
            Grid.SetColumn(_cageAddBtn, 1);
            cageInputGrid.Children.Add(_cageAddBtn);
            cageSection.Children.Add(cageInputGrid);

            _cageToolsPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            cageSection.Children.Add(_cageToolsPanel);

            _presetsWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
            cageSection.Children.Add(_presetsWrap);

            ScrollViewer cageScroll = new ScrollViewer
            {
                MaxHeight = 112,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            _cageListPanel = new StackPanel { Orientation = Orientation.Vertical };
            cageScroll.Content = _cageListPanel;
            cageSection.Children.Add(cageScroll);

            inner.Children.Add(cageSection);
            inner.Children.Add(UiTheme.MakeDivider());

            // ═══════════════════════════════════════════════════════════
            //  TODAY'S GOALS
            // ═══════════════════════════════════════════════════════════
            StackPanel goalsSection = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 10) };
            Grid goalsTopRow = new Grid { Margin = new Thickness(0, 0, 0, 7) };
            goalsTopRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            goalsTopRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            goalsTopRow.Children.Add(UiTheme.MakeSectionLabel("MISSION OBJECTIVES"));

            _clearDoneBtn = UiTheme.CreatePillButton(
                "Clear done",
                Brushes.Transparent, UiTheme.BgCard, UiTheme.TextMuted, null,
                10, FontWeights.Normal, new Thickness(6, 2, 6, 2), 3);
            _clearDoneBtn.Click += (s, e) => _controller.Store.ClearCompletedGoals();
            Grid.SetColumn(_clearDoneBtn, 1);
            goalsTopRow.Children.Add(_clearDoneBtn);
            goalsSection.Children.Add(goalsTopRow);

            Grid goalInputGrid = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            goalInputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            goalInputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Grid goalBoxWrap = new Grid();
            _goalInputBox = UiTheme.CreateDarkTextBox("", 11.5);
            _goalInputPlaceholder = new TextBlock
            {
                Text = "What actually matters today?",
                Foreground = UiTheme.TextMuted,
                FontFamily = UiTheme.MonoFont,
                FontSize = 11,
                IsHitTestVisible = false,
                Margin = new Thickness(10, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _goalInputBox.TextChanged += (s, e) =>
            {
                _goalInputPlaceholder.Visibility =
                    string.IsNullOrEmpty(_goalInputBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            };
            _goalInputBox.KeyDown += (s, e) => { if (e.Key == Key.Enter) SubmitGoal(); };
            goalBoxWrap.Children.Add(_goalInputBox);
            goalBoxWrap.Children.Add(_goalInputPlaceholder);
            Grid.SetColumn(goalBoxWrap, 0);
            goalInputGrid.Children.Add(goalBoxWrap);

            _goalAddBtn = UiTheme.CreatePillButton(
                "+",
                UiTheme.BgCard, UiTheme.GreenSoft, UiTheme.Green, UiTheme.BorderSubtle,
                13, FontWeights.Bold, new Thickness(10, 4, 10, 4), 3);
            _goalAddBtn.Margin = new Thickness(6, 0, 0, 0);
            _goalAddBtn.Click += (s, e) => SubmitGoal();
            Grid.SetColumn(_goalAddBtn, 1);
            goalInputGrid.Children.Add(_goalAddBtn);
            goalsSection.Children.Add(goalInputGrid);

            ScrollViewer goalsScroll = new ScrollViewer
            {
                MaxHeight = 115,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            _goalsListPanel = new StackPanel { Orientation = Orientation.Vertical };
            goalsScroll.Content = _goalsListPanel;
            goalsSection.Children.Add(goalsScroll);
            inner.Children.Add(goalsSection);
            inner.Children.Add(UiTheme.MakeDivider());

            // ═══════════════════════════════════════════════════════════
            //  SCOREBOARD — Recessed instrumentation gauges
            // ═══════════════════════════════════════════════════════════
            inner.Children.Add(UiTheme.MakeSectionLabel("TELEMETRY"));
            Grid statsGrid = new Grid { Margin = new Thickness(0, 6, 0, 10) };
            for (int i = 0; i < 4; i++)
                statsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            statsGrid.Children.Add(UiTheme.MakeStatTile(0, "FOCUSED",   out _statFocusVal,    false));
            statsGrid.Children.Add(UiTheme.MakeStatTile(1, "CAUGHT",    out _statCaughtVal,   false));
            statsGrid.Children.Add(UiTheme.MakeStatTile(2, "RESISTED",  out _statResistedVal, false));
            Border cowardTileResult;
            cowardTileResult = UiTheme.MakeStatTile(3, "SHAME RECORD", out _statCowardVal,  true);
            _cowardTile = cowardTileResult;
            statsGrid.Children.Add(_cowardTile);
            inner.Children.Add(statsGrid);
            inner.Children.Add(UiTheme.MakeDivider());

            // ═══════════════════════════════════════════════════════════
            //  FOOTER
            // ═══════════════════════════════════════════════════════════
            Grid footerGrid = new Grid();
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel footerLeft = new StackPanel { Orientation = Orientation.Horizontal };
            Button previewBtn = UiTheme.CreatePillButton(
                "Focus Page",
                Brushes.Transparent, UiTheme.BgCard, UiTheme.TextMuted, null,
                10.5, FontWeights.Normal, new Thickness(6, 3, 6, 3), 3);
            previewBtn.Click += (s, e) => _controller.OpenBlockedPreview();
            footerLeft.Children.Add(previewBtn);

            if (!_controller.IsAdmin)
            {
                Button adminBtn = UiTheme.CreatePillButton(
                    _controller.IsAutoElevateInstalled ? "⬢ Admin Ready" : "⬢ Admin Mode",
                    Brushes.Transparent, UiTheme.BlueSoft, UiTheme.Blue, null,
                    10.5, FontWeights.SemiBold, new Thickness(6, 3, 6, 3), 3);
                adminBtn.Margin = new Thickness(4, 0, 0, 0);
                adminBtn.Click += (s, e) =>
                {
                    if (_controller.IsAutoElevateInstalled) _controller.RelaunchAsAdmin();
                    else _controller.InstallAutoElevateTask();
                };
                footerLeft.Children.Add(adminBtn);
            }
            Grid.SetColumn(footerLeft, 0);
            footerGrid.Children.Add(footerLeft);

            _footerRightPanel = new StackPanel { Orientation = Orientation.Horizontal };
            Grid.SetColumn(_footerRightPanel, 1);
            footerGrid.Children.Add(_footerRightPanel);
            inner.Children.Add(footerGrid);

            // ── Odometer live tick ────────────────────────────────────────────
            _odoTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _odoTimer.Tick += (s, e) =>
            {
                if (IsVisible && _controller.IsBlocked) UpdateOdometer();
            };
            _odoTimer.Start();

            _controller.StateChanged += () => Dispatcher.BeginInvoke((Action)RefreshUI);
            RefreshUI();
        }

        // ── Odometer ─────────────────────────────────────────────────────────
        private void UpdateOdometer()
        {
            if (_controller.IsBlocked)
            {
                double? cageRem = _controller.CageLockRemainingSeconds;
                if (cageRem.HasValue)
                {
                    TimeSpan remTs = TimeSpan.FromSeconds(Math.Ceiling(cageRem.Value));
                    _sessionOdometer.Text = string.Format("{0:D2}:{1:D2}:{2:D2}",
                        (int)remTs.TotalHours, remTs.Minutes, remTs.Seconds);
                    _sessionOdometer.Foreground = UiTheme.Green;
                    List<CageTarget> enabled = _controller.Store.GetEnabledTargets();
                    _subtitleText.Text = string.Format("{0} target{1} · unlocks in {2}",
                        enabled.Count, enabled.Count == 1 ? "" : "s", DurationFormatter.Short(cageRem.Value));
                }
                else
                {
                    double secs = _controller.Store.CurrentSessionDuration(null);
                    TimeSpan ts = TimeSpan.FromSeconds(secs);
                    _sessionOdometer.Text = string.Format("{0:D2}:{1:D2}:{2:D2}",
                        (int)ts.TotalHours, ts.Minutes, ts.Seconds);
                    _sessionOdometer.Foreground = UiTheme.Amber;
                }
            }
            else
            {
                _sessionOdometer.Text = "";
            }
        }

        // ── Main UI refresh ───────────────────────────────────────────────────
        public void RefreshUI()
        {
            bool blocked = _controller.IsBlocked;
            double? rem = _controller.RelockRemainingSeconds;

            // Status LED + badge
            if (blocked)
            {
                _statusLed.Fill = UiTheme.Green;
                _statusLed.Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = System.Windows.Media.Color.FromRgb(0x10, 0xB9, 0x81),
                    BlurRadius = 8, ShadowDepth = 0, Opacity = 1.0
                };
                _statusBadge.Background = UiTheme.GreenSoft;
                _statusBadge.BorderBrush = UiTheme.Green;
                _statusBadge.BorderThickness = new Thickness(1);
                _statusBadgeText.Text = "LOCKDOWN";
                _statusBadgeText.Foreground = UiTheme.Green;
            }
            else
            {
                _statusLed.Fill = UiTheme.Orange;
                _statusLed.Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = System.Windows.Media.Color.FromRgb(0xF9, 0x73, 0x16),
                    BlurRadius = 8, ShadowDepth = 0, Opacity = 0.8
                };
                _statusBadge.Background = UiTheme.OrangeSoft;
                _statusBadge.BorderBrush = UiTheme.Orange;
                _statusBadge.BorderThickness = new Thickness(1);
                _statusBadgeText.Text = "UNSECURED";
                _statusBadgeText.Foreground = UiTheme.Orange;
            }

            // Subtitle
            List<CageTarget> enabled = _controller.Store.GetEnabledTargets();
            if (blocked)
            {
                double? cageRem = _controller.CageLockRemainingSeconds;
                if (cageRem.HasValue)
                {
                    _subtitleText.Text = string.Format("{0} target{1} · unlocks in {2}",
                        enabled.Count, enabled.Count == 1 ? "" : "s", DurationFormatter.Short(cageRem.Value));
                }
                else
                {
                    _subtitleText.Text = string.Format("{0} target{1} in custody",
                        enabled.Count, enabled.Count == 1 ? "" : "s");
                }
            }
            else if (rem.HasValue && rem.Value > 0)
            {
                _subtitleText.Text = string.Format("Pass · relocks in {0}", DurationFormatter.Countdown(rem.Value));
            }
            else
            {
                _subtitleText.Text = string.Format("Disarmed · {0} target{1} standing by",
                    enabled.Count, enabled.Count == 1 ? "" : "s");
            }

            // Odometer
            UpdateOdometer();

            RebuildActions(blocked);
            RebuildBanners();
            RebuildCageControls(blocked);
            RebuildGoals();

            // Stats
            DailyStats stats = _controller.Store.TodayStats;
            StateSnapshot snap = _controller.Store.Snapshot(blocked);
            _statFocusVal.Text  = DurationFormatter.Short(snap.CurrentFocusSeconds(null));
            _statCaughtVal.Text = (stats.PeeksBlocked + stats.AppsArrested).ToString();
            _statResistedVal.Text = stats.UnblockAttemptsAbandoned.ToString();
            int cowardCount = stats.CowardPulls;
            _statCowardVal.Text = cowardCount.ToString();
            // Shame record pulses red when non-zero
            _cowardTile.BorderBrush = cowardCount > 0 ? UiTheme.Red : UiTheme.RedSoft;

            // Footer right
            _footerRightPanel.Children.Clear();
            if (blocked)
            {
                // Recessed breaker switch — subtle, low-visibility
                Button masterOff = UiTheme.CreatePillButton(
                    "⚡",
                    Brushes.Transparent,
                    UiTheme.RedSoft,
                    UiTheme.TextDim,
                    null,
                    10, FontWeights.Normal,
                    new Thickness(5, 2, 5, 2), 2);
                masterOff.ToolTip = "Emergency Master Switch — disarms all cages and exits Birdcage instantly. Logs a Coward Pull.";
                masterOff.IsEnabled = !_controller.IsBusy;
                masterOff.Click += (s, e) => _controller.MasterSwitchOff();
                _footerRightPanel.Children.Add(masterOff);

                _footerRightPanel.Children.Add(new TextBlock
                {
                    Text = "🔒",
                    Foreground = UiTheme.TextDim,
                    FontSize = 10,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(3, 0, 0, 0),
                    ToolTip = "Quit is locked while cage is active."
                });
            }
            else
            {
                Button quitBtn = UiTheme.CreatePillButton(
                    "Quit",
                    Brushes.Transparent, UiTheme.RedSoft, UiTheme.TextMuted, null,
                    10.5, FontWeights.Normal, new Thickness(8, 3, 8, 3), 3);
                quitBtn.Click += (s, e) => Program.AllowExitAndShutdown();
                _footerRightPanel.Children.Add(quitBtn);
            }
        }

        // ── Primary action button ─────────────────────────────────────────────
        private void RebuildActions(bool blocked)
        {
            _actionPanel.Children.Clear();
            if (blocked)
            {
                // Walk of Shame — caution stripe accent
                Border stripeAccent = new Border
                {
                    Height = 2,
                    Margin = new Thickness(0, 0, 0, 6),
                    Background = new LinearGradientBrush(
                        new GradientStopCollection
                        {
                            new GradientStop(System.Windows.Media.Color.FromArgb(0, 0xEF, 0x44, 0x44), 0),
                            new GradientStop(System.Windows.Media.Color.FromRgb(0xEF, 0x44, 0x44), 0.5),
                            new GradientStop(System.Windows.Media.Color.FromArgb(0, 0xEF, 0x44, 0x44), 1)
                        },
                        0)
                };
                _actionPanel.Children.Add(stripeAccent);

                Button shameBtn = UiTheme.CreatePillButton(
                    "▶  INITIATE WALK OF SHAME",
                    UiTheme.RedSoft,
                    new SolidColorBrush(System.Windows.Media.Color.FromArgb(0x50, 0xEF, 0x44, 0x44)),
                    UiTheme.Red,
                    new SolidColorBrush(System.Windows.Media.Color.FromArgb(0x80, 0xEF, 0x44, 0x44)),
                    12, FontWeights.Bold,
                    new Thickness(12, 10, 12, 10), 4);
                shameBtn.IsEnabled = !_controller.IsBusy;
                shameBtn.Click += (s, e) =>
                {
                    Hide();
                    _controller.RequestOpenGauntlet();
                };
                _actionPanel.Children.Add(shameBtn);
            }
            else
            {
                // Focus Timer duration selector
                Border timerBar = new Border
                {
                    Background = UiTheme.BgCard,
                    BorderBrush = UiTheme.BorderSubtle,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(8, 6, 8, 6),
                    Margin = new Thickness(0, 0, 0, 7)
                };

                Grid timerGrid = new Grid();
                timerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                timerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                timerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                TextBlock timerLbl = new TextBlock
                {
                    Text = "TIMER",
                    Foreground = UiTheme.TextMuted,
                    FontFamily = UiTheme.MonoFont,
                    FontSize = 9.5,
                    FontWeight = FontWeights.Bold,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 8, 0)
                };
                Grid.SetColumn(timerLbl, 0);
                timerGrid.Children.Add(timerLbl);

                StackPanel presetRow = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center
                };
                int[] presetMins = new[] { 30, 60, 120, 240, 0 };
                string[] presetLabels = new[] { "30m", "1h", "2h", "4h", "∞" };
                for (int i = 0; i < presetMins.Length; i++)
                {
                    int minsVal = presetMins[i];
                    bool active = _lockDurationMinutes == minsVal;
                    Button pBtn = UiTheme.CreatePillButton(
                        presetLabels[i],
                        active ? UiTheme.AmberSoft : UiTheme.BgDeep,
                        UiTheme.AmberSoft,
                        active ? UiTheme.Amber : UiTheme.TextMuted,
                        active ? UiTheme.Amber : UiTheme.BorderSubtle,
                        9.5, FontWeights.Bold,
                        new Thickness(6, 2, 6, 2), 2);
                    pBtn.Margin = new Thickness(0, 0, 4, 0);
                    pBtn.ToolTip = minsVal == 0
                        ? "Indefinite lock (Walk of Shame or Master Switch to unlock)"
                        : string.Format("Auto-unlock after {0}", presetLabels[i]);
                    pBtn.Click += (s, e) =>
                    {
                        _lockDurationMinutes = minsVal;
                        _controller.Store.LastLockDurationMinutes = minsVal;
                        RebuildActions(false);
                    };
                    presetRow.Children.Add(pBtn);
                }
                Grid.SetColumn(presetRow, 1);
                timerGrid.Children.Add(presetRow);

                // Custom minutes input
                StackPanel customPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center
                };
                bool isPreset = _lockDurationMinutes == 30 || _lockDurationMinutes == 60 ||
                                _lockDurationMinutes == 120 || _lockDurationMinutes == 240 || _lockDurationMinutes == 0;
                TextBox customBox = UiTheme.CreateDarkTextBox(isPreset ? "" : _lockDurationMinutes.ToString(), 10);
                customBox.Width = 40;
                customBox.Padding = new Thickness(4, 2, 4, 2);
                customBox.TextAlignment = TextAlignment.Center;
                customBox.ToolTip = "Custom focus minutes (press Enter)";
                customBox.KeyDown += (s, e) =>
                {
                    if (e.Key == Key.Enter)
                    {
                        int parsed;
                        if (int.TryParse(customBox.Text.Trim(), out parsed) && parsed > 0)
                        {
                            _lockDurationMinutes = Math.Min(parsed, 1440);
                            _controller.Store.LastLockDurationMinutes = _lockDurationMinutes;
                            RebuildActions(false);
                        }
                    }
                };
                customBox.LostFocus += (s, e) =>
                {
                    int parsed;
                    if (int.TryParse(customBox.Text.Trim(), out parsed) && parsed > 0)
                    {
                        int clamped = Math.Min(parsed, 1440);
                        if (clamped != _lockDurationMinutes)
                        {
                            _lockDurationMinutes = clamped;
                            _controller.Store.LastLockDurationMinutes = _lockDurationMinutes;
                            RebuildActions(false);
                        }
                    }
                };
                customPanel.Children.Add(customBox);
                customPanel.Children.Add(new TextBlock
                {
                    Text = "m",
                    Foreground = UiTheme.TextMuted,
                    FontFamily = UiTheme.MonoFont,
                    FontSize = 9.5,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(3, 0, 0, 0)
                });
                Grid.SetColumn(customPanel, 2);
                timerGrid.Children.Add(customPanel);

                timerBar.Child = timerGrid;
                _actionPanel.Children.Add(timerBar);

                string lockLabel = _lockDurationMinutes > 0
                    ? string.Format("🔒  ENGAGE LOCKDOWN ({0})", DurationFormatter.Short(_lockDurationMinutes * 60.0))
                    : "🔒  ENGAGE INDEFINITE LOCKDOWN";

                Button lockBtn = UiTheme.CreatePillButton(
                    _controller.IsBusy ? "ENGAGING LOCKDOWN..." : lockLabel,
                    UiTheme.Green,
                    new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x05, 0x96, 0x69)),
                    UiTheme.BgDeep,
                    null,
                    12.5, FontWeights.Bold,
                    new Thickness(12, 10, 12, 10), 4);
                lockBtn.IsEnabled = !_controller.IsBusy;
                lockBtn.Click += (s, e) =>
                {
                    int parsed;
                    if (int.TryParse(customBox.Text.Trim(), out parsed) && parsed > 0)
                    {
                        _lockDurationMinutes = Math.Min(parsed, 1440);
                    }
                    _controller.Store.LastLockDurationMinutes = _lockDurationMinutes;
                    double? durSecs = _lockDurationMinutes > 0 ? (double?)(_lockDurationMinutes * 60.0) : null;
                    _controller.BlockNow(durSecs);
                };
                _actionPanel.Children.Add(lockBtn);
            }
        }

        // ── Banners ───────────────────────────────────────────────────────────
        private void RebuildBanners()
        {
            _bannerPanel.Children.Clear();
            StatusBanner banner = _controller.Banner;
            if (banner == null) return;

            Brush bg = UiTheme.BlueSoft;
            Brush fg = UiTheme.Blue;
            if (banner.Kind == BannerKind.Success) { bg = UiTheme.GreenSoft;  fg = UiTheme.Green; }
            else if (banner.Kind == BannerKind.Warning) { bg = UiTheme.AmberSoft; fg = UiTheme.Amber; }
            else if (banner.Kind == BannerKind.Error)   { bg = UiTheme.RedSoft;   fg = UiTheme.Red; }

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock tb = new TextBlock
            {
                Text = banner.Text,
                Foreground = UiTheme.TextPrimary,
                FontFamily = UiTheme.MonoFont,
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetColumn(tb, 0);
            g.Children.Add(tb);

            Button closeBtn = UiTheme.CreatePillButton(
                "✕", Brushes.Transparent, UiTheme.BgCardHover, fg, null,
                10, FontWeights.Bold, new Thickness(5, 1, 5, 1), 2);
            closeBtn.VerticalAlignment = VerticalAlignment.Top;
            closeBtn.Click += (s, e) => _controller.ClearBanner();
            Grid.SetColumn(closeBtn, 1);
            g.Children.Add(closeBtn);

            Border box = new Border
            {
                Background = bg,
                BorderBrush = fg,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(9, 7, 7, 7),
                Margin = new Thickness(0, 0, 0, 8),
                Child = g
            };
            _bannerPanel.Children.Add(box);
        }

        // ── Cage controls (Websites / Apps tabs) ──────────────────────────────
        private void RebuildCageControls(bool blocked)
        {
            _cageTabsPanel.Children.Clear();
            Button webTab = MakeTabButton("SITES", _activeCageTab == 0, () =>
            {
                _activeCageTab = 0;
                _cageInputPlaceholder.Text = "Add domain (reddit.com, youtube.com/shorts)...";
                RefreshUI();
            });
            Button appTab = MakeTabButton("APPS", _activeCageTab == 1, () =>
            {
                _activeCageTab = 1;
                _cageInputPlaceholder.Text = "Add app (discord, steam.exe, title:Spotify)...";
                RefreshUI();
            });
            appTab.Margin = new Thickness(3, 0, 0, 0);
            _cageTabsPanel.Children.Add(webTab);
            _cageTabsPanel.Children.Add(appTab);

            // Tools row
            _cageToolsPanel.Children.Clear();
            Button presetToggle = UiTheme.CreatePillButton(
                _showPresets ? "▲ Hide" : "⚡ Presets",
                UiTheme.BgCard, UiTheme.AmberSoft, UiTheme.Amber, UiTheme.BorderSubtle,
                9.5, FontWeights.Bold, new Thickness(7, 3, 7, 3), 2);
            presetToggle.Click += (s, e) => { _showPresets = !_showPresets; RefreshUI(); };
            _cageToolsPanel.Children.Add(presetToggle);

            if (_activeCageTab == 1)
            {
                Button pickRunningBtn = UiTheme.CreatePillButton(
                    "🎯 Running",
                    UiTheme.BgCard, UiTheme.BgCardHover, UiTheme.TextSecondary, UiTheme.BorderSubtle,
                    9.5, FontWeights.SemiBold, new Thickness(7, 3, 7, 3), 2);
                pickRunningBtn.Margin = new Thickness(4, 0, 0, 0);
                pickRunningBtn.Click += ShowRunningAppsContextMenu;
                _cageToolsPanel.Children.Add(pickRunningBtn);

                Button browseBtn = UiTheme.CreatePillButton(
                    "Browse .exe",
                    UiTheme.BgCard, UiTheme.BgCardHover, UiTheme.TextSecondary, UiTheme.BorderSubtle,
                    9.5, FontWeights.SemiBold, new Thickness(7, 3, 7, 3), 2);
                browseBtn.Margin = new Thickness(4, 0, 0, 0);
                browseBtn.Click += BrowseForExe;
                _cageToolsPanel.Children.Add(browseBtn);
            }

            // Quick presets
            _presetsWrap.Children.Clear();
            _presetsWrap.Visibility = _showPresets ? Visibility.Visible : Visibility.Collapsed;
            if (_showPresets)
            {
                string[] presets = _activeCageTab == 0
                    ? new[] { "x.com", "reddit.com", "youtube.com/shorts", "instagram.com", "tiktok.com", "twitch.tv", "news.ycombinator.com" }
                    : new[] { "discord", "steam", "spotify", "telegram", "slack", "valorant", "whatsapp" };

                foreach (string p in presets)
                {
                    string presetVal = p;
                    Button chip = UiTheme.CreatePillButton(
                        "+ " + presetVal,
                        UiTheme.BgCard, UiTheme.RedSoft, UiTheme.TextSecondary, UiTheme.BorderSubtle,
                        9.5, FontWeights.Medium, new Thickness(6, 2, 6, 2), 999);
                    chip.Margin = new Thickness(0, 0, 4, 4);
                    chip.Click += (s, e) =>
                    {
                        if (_activeCageTab == 0) _controller.AddWebsiteTarget(presetVal, presetVal);
                        else _controller.AddApplicationTarget(presetVal, null);
                    };
                    _presetsWrap.Children.Add(chip);
                }
            }

            // Target list — hardware-tag pills
            _cageListPanel.Children.Clear();
            TargetKind activeKind = _activeCageTab == 0 ? TargetKind.Website : TargetKind.Application;
            List<CageTarget> targets = _controller.Store.GetTargets(activeKind);

            if (targets.Count == 0)
            {
                _cageListPanel.Children.Add(new TextBlock
                {
                    Text = _activeCageTab == 0
                        ? "No sites in custody. Add any domain above — even during lockdown."
                        : "No apps detained. Add discord, steam, spotify, or pick a running process.",
                    Foreground = UiTheme.TextMuted,
                    FontFamily = UiTheme.MonoFont,
                    FontSize = 10.5,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(2, 2, 2, 4)
                });
                return;
            }

            foreach (CageTarget t in targets)
            {
                CageTarget item = t;
                Grid row = new Grid { Margin = new Thickness(0, 1, 0, 2) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });  // checkbox
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });  // badge
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // name
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });  // status tag / remove

                CheckBox cb = new CheckBox
                {
                    IsChecked = item.Enabled,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 7, 0),
                    Cursor = Cursors.Hand
                };
                cb.Click += (s, e) =>
                {
                    bool want = cb.IsChecked == true;
                    _controller.ToggleTarget(item.Id, want);
                };
                Grid.SetColumn(cb, 0);
                row.Children.Add(cb);

                // HOSTS / WATCHDOG badge
                bool hostsBlocked = item.Kind == TargetKind.Website && !item.Pattern.Contains("/");
                string badgeText = hostsBlocked ? "HOSTS" : "WATCH";
                Brush badgeColor = hostsBlocked ? UiTheme.Amber : UiTheme.Blue;
                Border badge = new Border
                {
                    Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0x20, 0xF5, 0x9E, 0x0B)),
                    BorderBrush = hostsBlocked ? UiTheme.AmberSoft : UiTheme.BlueSoft,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(2),
                    Padding = new Thickness(4, 1, 4, 1),
                    Margin = new Thickness(0, 0, 6, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = badgeText,
                        Foreground = badgeColor,
                        FontFamily = UiTheme.MonoFont,
                        FontSize = 8,
                        FontWeight = FontWeights.Bold
                    }
                };
                Grid.SetColumn(badge, 1);
                row.Children.Add(badge);

                string labelText = item.Kind == TargetKind.Application && !item.Pattern.StartsWith("title:")
                    ? item.DisplayName + " (" + item.Pattern + ".exe)"
                    : item.Pattern;

                TextBlock nameTxt = new TextBlock
                {
                    Text = labelText,
                    Foreground = item.Enabled ? UiTheme.TextPrimary : UiTheme.TextMuted,
                    FontFamily = UiTheme.MonoFont,
                    FontSize = 11,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                Grid.SetColumn(nameTxt, 2);
                row.Children.Add(nameTxt);

                if (!blocked)
                {
                    Button del = UiTheme.CreatePillButton(
                        "✕",
                        Brushes.Transparent, UiTheme.RedSoft, UiTheme.TextMuted, null,
                        9, FontWeights.Bold, new Thickness(5, 1, 5, 1), 2);
                    del.Click += (s, e) => _controller.RemoveTarget(item.Id);
                    Grid.SetColumn(del, 3);
                    row.Children.Add(del);
                }
                else if (item.Enabled)
                {
                    TextBlock lockedTag = new TextBlock
                    {
                        Text = "⬛ HELD",
                        Foreground = UiTheme.Red,
                        FontFamily = UiTheme.MonoFont,
                        FontSize = 8.5,
                        FontWeight = FontWeights.Bold,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(5, 0, 2, 0)
                    };
                    Grid.SetColumn(lockedTag, 3);
                    row.Children.Add(lockedTag);
                }

                Border rowBorder = new Border
                {
                    Background = UiTheme.BgCard,
                    BorderBrush = item.Enabled && blocked ? UiTheme.BorderMid : UiTheme.BorderSubtle,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(3),
                    Padding = new Thickness(7, 4, 7, 4),
                    Child = row
                };
                _cageListPanel.Children.Add(rowBorder);
            }
        }

        private Button MakeTabButton(string label, bool active, Action onClick)
        {
            Button btn = UiTheme.CreatePillButton(
                label,
                active ? UiTheme.RedSoft : UiTheme.BgCard,
                active ? UiTheme.RedSoft : UiTheme.BgCardHover,
                active ? UiTheme.Red : UiTheme.TextMuted,
                active ? UiTheme.Red : UiTheme.BorderSubtle,
                9.5, FontWeights.Bold,
                new Thickness(7, 2, 7, 2), 2);
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private void ShowRunningAppsContextMenu(object sender, RoutedEventArgs e)
        {
            List<RunningAppOption> running = AppWatchdog.GetRunningUserApps();
            ContextMenu menu = new ContextMenu();
            if (running.Count == 0)
            {
                MenuItem empty = new MenuItem { Header = "No other desktop apps with windows found", IsEnabled = false };
                menu.Items.Add(empty);
            }
            else
            {
                foreach (RunningAppOption opt in running)
                {
                    RunningAppOption captured = opt;
                    MenuItem mi = new MenuItem { Header = captured.Label };
                    mi.Click += (s2, e2) => _controller.AddApplicationTarget(captured.ProcessName, null);
                    menu.Items.Add(mi);
                }
            }
            menu.PlacementTarget = sender as UIElement;
            _suppressDeactivate = true;
            menu.Closed += (s2, e2) => { _suppressDeactivate = false; };
            menu.IsOpen = true;
        }

        private void BrowseForExe(object sender, RoutedEventArgs e)
        {
            _suppressDeactivate = true;
            try
            {
                Microsoft.Win32.OpenFileDialog dlg = new Microsoft.Win32.OpenFileDialog
                {
                    Filter = "Executables (*.exe)|*.exe|All files (*.*)|*.*",
                    Title = "Pick an application to detain in the cage"
                };
                if (dlg.ShowDialog() == true)
                {
                    _controller.AddApplicationTarget(dlg.FileName, null);
                }
            }
            finally
            {
                _suppressDeactivate = false;
                Activate();
            }
        }

        private void RebuildGoals()
        {
            _goalsListPanel.Children.Clear();
            PersistedState state = _controller.Store.GetStateCopy();
            bool anyDone = false;
            foreach (DailyGoal g in state.Goals)
            {
                if (g.Done) { anyDone = true; break; }
            }
            _clearDoneBtn.Visibility = anyDone ? Visibility.Visible : Visibility.Collapsed;

            if (state.Goals.Count == 0)
            {
                _goalsListPanel.Children.Add(new TextBlock
                {
                    Text = "No objectives logged. Write 1–3 things. They'll stare back every time you try to escape.",
                    Foreground = UiTheme.TextMuted,
                    FontFamily = UiTheme.MonoFont,
                    FontSize = 10.5,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 2, 0, 2)
                });
                return;
            }

            foreach (DailyGoal goal in state.Goals)
            {
                DailyGoal item = goal;
                Grid row = new Grid { Margin = new Thickness(0, 2, 0, 2) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                CheckBox cb = new CheckBox
                {
                    IsChecked = item.Done,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 8, 0),
                    Cursor = Cursors.Hand
                };
                cb.Click += (s, e) => _controller.Store.ToggleGoal(item.Id);
                Grid.SetColumn(cb, 0);
                row.Children.Add(cb);

                TextBlock txt = new TextBlock
                {
                    Text = item.Text,
                    Foreground = item.Done ? UiTheme.TextMuted : UiTheme.TextPrimary,
                    FontFamily = UiTheme.PrimaryFont,
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center
                };
                if (item.Done) txt.TextDecorations = TextDecorations.Strikethrough;
                Grid.SetColumn(txt, 1);
                row.Children.Add(txt);

                Button del = UiTheme.CreatePillButton(
                    "✕",
                    Brushes.Transparent, UiTheme.RedSoft, UiTheme.TextMuted, null,
                    10, FontWeights.Bold, new Thickness(5, 1, 5, 1), 2);
                del.Click += (s, e) => _controller.Store.DeleteGoal(item.Id);
                Grid.SetColumn(del, 2);
                row.Children.Add(del);

                _goalsListPanel.Children.Add(row);
            }
        }

        public void ShowNearTray()
        {
            RefreshUI();
            UpdateLayout();

            Rect workArea = SystemParameters.WorkArea;
            double w = ActualWidth > 0 ? ActualWidth : Width;
            double h = ActualHeight > 0 ? ActualHeight : 560;

            Left = Math.Max(workArea.Left + 8, workArea.Right - w - 10);
            Top = Math.Max(workArea.Top + 8, workArea.Bottom - h - 8);

            Show();
            Activate();
        }

        private void SubmitCageTarget()
        {
            string val = _cageInputBox.Text;
            if (string.IsNullOrWhiteSpace(val)) return;
            _cageInputBox.Text = "";
            if (_activeCageTab == 0) _controller.AddWebsiteTarget(val, null);
            else _controller.AddApplicationTarget(val, null);
        }

        private void SubmitGoal()
        {
            string val = _goalInputBox.Text;
            if (string.IsNullOrWhiteSpace(val)) return;
            _goalInputBox.Text = "";
            _controller.Store.AddGoal(val);
        }
    }
}
