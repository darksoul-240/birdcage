using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using BirdcageCore;

namespace BirdcageApp
{
    public class TrayPopoverWindow : Window
    {
        private readonly AppController _controller;
        private bool _suppressDeactivate;
        private int _activeCageTab; // 0 = Websites, 1 = Apps
        private bool _showPresets = false;

        private readonly Ellipse _statusDot;
        private readonly TextBlock _subtitleText;
        private readonly Border _statusBadge;
        private readonly TextBlock _statusBadgeText;

        private readonly StackPanel _actionPanel;
        private readonly StackPanel _bannerPanel;
        private readonly StackPanel _cageTabsPanel;
        private readonly TextBox _cageInputBox;
        private readonly TextBlock _cageInputPlaceholder;
        private readonly Button _cageAddBtn;
        private readonly StackPanel _cageToolsPanel;
        private readonly WrapPanel _presetsWrap;
        private readonly StackPanel _cageListPanel;

        private readonly TextBox _goalInputBox;
        private readonly TextBlock _goalInputPlaceholder;
        private readonly Button _goalAddBtn;
        private readonly Button _clearDoneBtn;
        private readonly StackPanel _goalsListPanel;

        private readonly TextBlock _statFocusVal;
        private readonly TextBlock _statCaughtVal;
        private readonly TextBlock _statResistedVal;
        private readonly TextBlock _statCowardVal;

        private readonly StackPanel _footerRightPanel;

        public TrayPopoverWindow(AppController controller)
        {
            _controller = controller;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            Width = 396;
            SizeToContent = SizeToContent.Height;

            Deactivated += (s, e) =>
            {
                if (!_suppressDeactivate && IsVisible)
                {
                    Hide();
                }
            };

            PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    Hide();
                }
            };

            Border outerBorder = new Border
            {
                Background = UiTheme.BgWindow,
                BorderBrush = UiTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(16),
                Margin = new Thickness(8)
            };
            outerBorder.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 18,
                ShadowDepth = 4,
                Opacity = 0.55
            };

            StackPanel root = new StackPanel { Orientation = Orientation.Vertical };
            outerBorder.Child = root;
            Content = outerBorder;

            // --- Header ---
            Grid headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _statusDot = new Ellipse
            {
                Width = 10,
                Height = 10,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            Grid.SetColumn(_statusDot, 0);
            headerGrid.Children.Add(_statusDot);

            StackPanel titleStack = new StackPanel { Orientation = Orientation.Vertical };
            titleStack.Children.Add(new TextBlock
            {
                Text = "Birdcage",
                Foreground = UiTheme.TextPrimary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 15,
                FontWeight = FontWeights.Bold
            });
            _subtitleText = new TextBlock
            {
                Foreground = UiTheme.TextSecondary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 11.5,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            titleStack.Children.Add(_subtitleText);
            Grid.SetColumn(titleStack, 1);
            headerGrid.Children.Add(titleStack);

            _statusBadgeText = new TextBlock
            {
                FontFamily = UiTheme.MonoFont,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold
            };
            _statusBadge = new Border
            {
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(9, 4, 9, 4),
                VerticalAlignment = VerticalAlignment.Center,
                Child = _statusBadgeText
            };
            Grid.SetColumn(_statusBadge, 2);
            headerGrid.Children.Add(_statusBadge);
            root.Children.Add(headerGrid);

            // --- Primary Actions + Master Switch ---
            _actionPanel = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 10) };
            root.Children.Add(_actionPanel);

            // --- Banners ---
            _bannerPanel = new StackPanel { Orientation = Orientation.Vertical };
            root.Children.Add(_bannerPanel);

            root.Children.Add(MakeDivider());

            // --- Dynamic Cages (Websites + Apps) ---
            StackPanel cageHeader = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 8) };
            Grid cageTitleRow = new Grid { Margin = new Thickness(0, 0, 0, 7) };
            cageTitleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cageTitleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            cageTitleRow.Children.Add(new TextBlock
            {
                Text = "CAGED TARGETS (DYNAMIC)",
                Foreground = UiTheme.TextSecondary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            });

            _cageTabsPanel = new StackPanel { Orientation = Orientation.Horizontal };
            Grid.SetColumn(_cageTabsPanel, 1);
            cageTitleRow.Children.Add(_cageTabsPanel);
            cageHeader.Children.Add(cageTitleRow);

            // Input row for dynamic website or app
            Grid cageInputGrid = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            cageInputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cageInputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Grid cageBoxWrap = new Grid();
            _cageInputBox = UiTheme.CreateDarkTextBox("", 12);
            _cageInputPlaceholder = new TextBlock
            {
                Text = "Add domain (reddit.com, youtube.com/shorts)...",
                Foreground = UiTheme.TextMuted,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 11.5,
                IsHitTestVisible = false,
                Margin = new Thickness(10, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _cageInputBox.TextChanged += (s, e) =>
            {
                _cageInputPlaceholder.Visibility = string.IsNullOrEmpty(_cageInputBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            };
            _cageInputBox.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) SubmitCageTarget();
            };
            cageBoxWrap.Children.Add(_cageInputBox);
            cageBoxWrap.Children.Add(_cageInputPlaceholder);
            Grid.SetColumn(cageBoxWrap, 0);
            cageInputGrid.Children.Add(cageBoxWrap);

            _cageAddBtn = UiTheme.CreatePillButton(
                "+ Lock",
                UiTheme.BgCard,
                UiTheme.BgCardHover,
                UiTheme.TextPrimary,
                UiTheme.BorderSubtle,
                11.5,
                FontWeights.SemiBold,
                new Thickness(10, 5, 10, 5),
                7
            );
            _cageAddBtn.Margin = new Thickness(6, 0, 0, 0);
            _cageAddBtn.Click += (s, e) => SubmitCageTarget();
            Grid.SetColumn(_cageAddBtn, 1);
            cageInputGrid.Children.Add(_cageAddBtn);
            cageHeader.Children.Add(cageInputGrid);

            _cageToolsPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            cageHeader.Children.Add(_cageToolsPanel);

            _presetsWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
            cageHeader.Children.Add(_presetsWrap);

            ScrollViewer cageScroll = new ScrollViewer
            {
                MaxHeight = 112,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            _cageListPanel = new StackPanel { Orientation = Orientation.Vertical };
            cageScroll.Content = _cageListPanel;
            cageHeader.Children.Add(cageScroll);

            root.Children.Add(cageHeader);
            root.Children.Add(MakeDivider());

            // --- Today's Goals ---
            StackPanel goalsSection = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 10) };
            Grid goalsTopRow = new Grid { Margin = new Thickness(0, 0, 0, 7) };
            goalsTopRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            goalsTopRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            goalsTopRow.Children.Add(new TextBlock
            {
                Text = "TODAY'S GOALS",
                Foreground = UiTheme.TextSecondary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold
            });

            _clearDoneBtn = UiTheme.CreatePillButton(
                "Clear done",
                Brushes.Transparent,
                UiTheme.BgCard,
                UiTheme.TextSecondary,
                null,
                11,
                FontWeights.Normal,
                new Thickness(6, 2, 6, 2),
                5
            );
            _clearDoneBtn.Click += (s, e) => _controller.Store.ClearCompletedGoals();
            Grid.SetColumn(_clearDoneBtn, 1);
            goalsTopRow.Children.Add(_clearDoneBtn);
            goalsSection.Children.Add(goalsTopRow);

            Grid goalInputGrid = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            goalInputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            goalInputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Grid goalBoxWrap = new Grid();
            _goalInputBox = UiTheme.CreateDarkTextBox("", 12);
            _goalInputPlaceholder = new TextBlock
            {
                Text = "What actually matters today?",
                Foreground = UiTheme.TextMuted,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 12,
                IsHitTestVisible = false,
                Margin = new Thickness(10, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _goalInputBox.TextChanged += (s, e) =>
            {
                _goalInputPlaceholder.Visibility = string.IsNullOrEmpty(_goalInputBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            };
            _goalInputBox.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) SubmitGoal();
            };
            goalBoxWrap.Children.Add(_goalInputBox);
            goalBoxWrap.Children.Add(_goalInputPlaceholder);
            Grid.SetColumn(goalBoxWrap, 0);
            goalInputGrid.Children.Add(goalBoxWrap);

            _goalAddBtn = UiTheme.CreatePillButton(
                "+",
                UiTheme.BgCard,
                UiTheme.BgCardHover,
                UiTheme.TextPrimary,
                UiTheme.BorderSubtle,
                13,
                FontWeights.Bold,
                new Thickness(10, 4, 10, 4),
                7
            );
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
            root.Children.Add(goalsSection);

            root.Children.Add(MakeDivider());

            // --- Scoreboard Tiles ---
            Grid statsGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            for (int i = 0; i < 4; i++)
            {
                statsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }

            statsGrid.Children.Add(BuildStatTile(0, "Focused", out _statFocusVal));
            statsGrid.Children.Add(BuildStatTile(1, "Caught", out _statCaughtVal));
            statsGrid.Children.Add(BuildStatTile(2, "Resisted", out _statResistedVal));
            statsGrid.Children.Add(BuildStatTile(3, "Coward Pulls", out _statCowardVal));
            root.Children.Add(statsGrid);

            root.Children.Add(MakeDivider());

            // --- Footer ---
            Grid footerGrid = new Grid();
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel footerLeft = new StackPanel { Orientation = Orientation.Horizontal };
            Button previewBtn = UiTheme.CreatePillButton(
                "Focus Page",
                Brushes.Transparent,
                UiTheme.BgCard,
                UiTheme.TextSecondary,
                null,
                11.5,
                FontWeights.Normal,
                new Thickness(6, 3, 6, 3),
                6
            );
            previewBtn.Click += (s, e) => _controller.OpenBlockedPreview();
            footerLeft.Children.Add(previewBtn);

            if (!_controller.IsAdmin)
            {
                Button adminBtn = UiTheme.CreatePillButton(
                    _controller.IsAutoElevateInstalled ? "Admin Ready" : "1-Click Admin",
                    Brushes.Transparent,
                    UiTheme.BlueSoft,
                    UiTheme.Blue,
                    null,
                    11.5,
                    FontWeights.SemiBold,
                    new Thickness(6, 3, 6, 3),
                    6
                );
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
            root.Children.Add(footerGrid);

            _controller.StateChanged += () => Dispatcher.BeginInvoke((Action)RefreshUI);
            RefreshUI();
        }

        private Border BuildStatTile(int col, string label, out TextBlock valBlock)
        {
            valBlock = new TextBlock
            {
                Text = "0",
                Foreground = UiTheme.TextPrimary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            TextBlock lbl = new TextBlock
            {
                Text = label,
                Foreground = UiTheme.TextSecondary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 9.5,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            StackPanel stack = new StackPanel { Orientation = Orientation.Vertical };
            stack.Children.Add(valBlock);
            stack.Children.Add(lbl);

            Border tile = new Border
            {
                Background = UiTheme.BgCard,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(4, 7, 4, 7),
                Margin = new Thickness(col == 0 ? 0 : 3, 0, col == 3 ? 0 : 3, 0),
                Child = stack
            };
            Grid.SetColumn(tile, col);
            return tile;
        }

        private static Border MakeDivider()
        {
            return new Border
            {
                Height = 1,
                Background = UiTheme.BorderSubtle,
                Margin = new Thickness(0, 4, 0, 10)
            };
        }

        public void ShowNearTray()
        {
            RefreshUI();
            UpdateLayout();

            Rect workArea = SystemParameters.WorkArea;
            double w = ActualWidth > 0 ? ActualWidth : Width;
            double h = ActualHeight > 0 ? ActualHeight : 540;

            Left = Math.Max(workArea.Left + 8, workArea.Right - w - 10);
            Top = Math.Max(workArea.Top + 8, workArea.Bottom - h - 8);

            Show();
            Activate();
        }

        public void RefreshUI()
        {
            bool blocked = _controller.IsBlocked;
            double? rem = _controller.RelockRemainingSeconds;

            _statusDot.Fill = blocked ? UiTheme.Green : UiTheme.Orange;
            _statusBadge.Background = blocked ? UiTheme.GreenSoft : UiTheme.OrangeSoft;
            _statusBadgeText.Foreground = blocked ? UiTheme.Green : UiTheme.Orange;
            _statusBadgeText.Text = blocked ? "CAGED" : "OPEN";

            List<CageTarget> enabled = _controller.Store.GetEnabledTargets();
            if (blocked)
            {
                string elapsed = DurationFormatter.Short(_controller.Store.CurrentSessionDuration(null));
                _subtitleText.Text = string.Format("{0} target{1} caged · {2}", enabled.Count, enabled.Count == 1 ? "" : "s", elapsed);
            }
            else if (rem.HasValue && rem.Value > 0)
            {
                _subtitleText.Text = string.Format("Pass active · auto-relocks in {0}", DurationFormatter.Countdown(rem.Value));
            }
            else
            {
                _subtitleText.Text = string.Format("Disarmed · {0} target{1} ready to lock", enabled.Count, enabled.Count == 1 ? "" : "s");
            }

            RebuildActions(blocked);
            RebuildBanners();
            RebuildCageControls(blocked);
            RebuildGoals();

            DailyStats stats = _controller.Store.TodayStats;
            StateSnapshot snap = _controller.Store.Snapshot(blocked);
            _statFocusVal.Text = DurationFormatter.Short(snap.CurrentFocusSeconds(null));
            _statCaughtVal.Text = (stats.PeeksBlocked + stats.AppsArrested).ToString();
            _statResistedVal.Text = stats.UnblockAttemptsAbandoned.ToString();
            _statCowardVal.Text = stats.CowardPulls.ToString();

            _footerRightPanel.Children.Clear();
            if (blocked)
            {
                Button masterOffLink = UiTheme.CreatePillButton(
                    "⚡ Emergency Off",
                    Brushes.Transparent,
                    UiTheme.OrangeSoft,
                    UiTheme.TextMuted,
                    null,
                    10.5,
                    FontWeights.Normal,
                    new Thickness(6, 3, 6, 3),
                    5
                );
                masterOffLink.ToolTip = "Master Switch: immediately turn off all cages with zero steps";
                masterOffLink.IsEnabled = !_controller.IsBusy;
                masterOffLink.Click += (s, e) => _controller.MasterSwitchOff();
                _footerRightPanel.Children.Add(masterOffLink);

                _footerRightPanel.Children.Add(new TextBlock
                {
                    Text = "· 🔒 Quit locked",
                    Foreground = UiTheme.TextMuted,
                    FontFamily = UiTheme.PrimaryFont,
                    FontSize = 10.5,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(4, 0, 0, 0)
                });
            }
            else
            {
                Button quitBtn = UiTheme.CreatePillButton(
                    "Quit Birdcage",
                    Brushes.Transparent,
                    UiTheme.RedSoft,
                    UiTheme.TextSecondary,
                    null,
                    11.5,
                    FontWeights.Normal,
                    new Thickness(8, 3, 8, 3),
                    6
                );
                quitBtn.Click += (s, e) => Program.AllowExitAndShutdown();
                _footerRightPanel.Children.Add(quitBtn);
            }
        }

        private void RebuildActions(bool blocked)
        {
            _actionPanel.Children.Clear();
            if (blocked)
            {
                Button shameBtn = UiTheme.CreatePillButton(
                    "Unblock via Walk of Shame...",
                    UiTheme.RedSoft,
                    new SolidColorBrush(Color.FromArgb(72, 239, 68, 68)),
                    UiTheme.Red,
                    new SolidColorBrush(Color.FromArgb(110, 239, 68, 68)),
                    13,
                    FontWeights.SemiBold,
                    new Thickness(12, 9, 12, 9),
                    9
                );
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
                Button lockBtn = UiTheme.CreatePillButton(
                    _controller.IsBusy ? "Locking Everything..." : "🔒 Lock Everything Now",
                    UiTheme.Green,
                    new SolidColorBrush(Color.FromRgb(22, 163, 74)),
                    UiTheme.BgDeep,
                    null,
                    13.5,
                    FontWeights.Bold,
                    new Thickness(12, 9, 12, 9),
                    9
                );
                lockBtn.IsEnabled = !_controller.IsBusy;
                lockBtn.Click += (s, e) => _controller.BlockNow();
                _actionPanel.Children.Add(lockBtn);
            }
        }

        private void RebuildBanners()
        {
            _bannerPanel.Children.Clear();
            StatusBanner banner = _controller.Banner;
            if (banner == null) return;

            Brush bg = UiTheme.BlueSoft;
            Brush fg = UiTheme.Blue;
            if (banner.Kind == BannerKind.Success) { bg = UiTheme.GreenSoft; fg = UiTheme.Green; }
            else if (banner.Kind == BannerKind.Warning) { bg = UiTheme.OrangeSoft; fg = UiTheme.Orange; }
            else if (banner.Kind == BannerKind.Error) { bg = UiTheme.RedSoft; fg = UiTheme.Red; }

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock tb = new TextBlock
            {
                Text = banner.Text,
                Foreground = UiTheme.TextPrimary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetColumn(tb, 0);
            g.Children.Add(tb);

            Button closeBtn = UiTheme.CreatePillButton(
                "✕",
                Brushes.Transparent,
                UiTheme.BgCardHover,
                fg,
                null,
                10,
                FontWeights.Bold,
                new Thickness(5, 1, 5, 1),
                4
            );
            closeBtn.VerticalAlignment = VerticalAlignment.Top;
            closeBtn.Click += (s, e) => _controller.ClearBanner();
            Grid.SetColumn(closeBtn, 1);
            g.Children.Add(closeBtn);

            Border box = new Border
            {
                Background = bg,
                BorderBrush = fg,
                BorderThickness = new Thickness(0.8),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(9, 7, 7, 7),
                Margin = new Thickness(0, 0, 0, 8),
                Child = g
            };
            _bannerPanel.Children.Add(box);
        }

        private void RebuildCageControls(bool blocked)
        {
            _cageTabsPanel.Children.Clear();
            Button webTab = MakeTabButton("Websites", _activeCageTab == 0, () =>
            {
                _activeCageTab = 0;
                _cageInputPlaceholder.Text = "Add domain (reddit.com, youtube.com/shorts)...";
                RefreshUI();
            });
            Button appTab = MakeTabButton("Apps", _activeCageTab == 1, () =>
            {
                _activeCageTab = 1;
                _cageInputPlaceholder.Text = "Add app (discord, steam.exe, title:Spotify)...";
                RefreshUI();
            });
            appTab.Margin = new Thickness(4, 0, 0, 0);
            _cageTabsPanel.Children.Add(webTab);
            _cageTabsPanel.Children.Add(appTab);

            // Tools row
            _cageToolsPanel.Children.Clear();
            Button presetToggle = UiTheme.CreatePillButton(
                _showPresets ? "Hide Presets" : "⚡ Quick Presets",
                UiTheme.BgCard,
                UiTheme.BgCardHover,
                UiTheme.TextSecondary,
                UiTheme.BorderSubtle,
                10.5,
                FontWeights.SemiBold,
                new Thickness(8, 3, 8, 3),
                6
            );
            presetToggle.Click += (s, e) => { _showPresets = !_showPresets; RefreshUI(); };
            _cageToolsPanel.Children.Add(presetToggle);

            if (_activeCageTab == 1)
            {
                Button pickRunningBtn = UiTheme.CreatePillButton(
                    "🎯 Pick Running App",
                    UiTheme.BgCard,
                    UiTheme.BgCardHover,
                    UiTheme.TextSecondary,
                    UiTheme.BorderSubtle,
                    10.5,
                    FontWeights.SemiBold,
                    new Thickness(8, 3, 8, 3),
                    6
                );
                pickRunningBtn.Margin = new Thickness(5, 0, 0, 0);
                pickRunningBtn.Click += ShowRunningAppsContextMenu;
                _cageToolsPanel.Children.Add(pickRunningBtn);

                Button browseBtn = UiTheme.CreatePillButton(
                    "Browse .exe",
                    UiTheme.BgCard,
                    UiTheme.BgCardHover,
                    UiTheme.TextSecondary,
                    UiTheme.BorderSubtle,
                    10.5,
                    FontWeights.SemiBold,
                    new Thickness(8, 3, 8, 3),
                    6
                );
                browseBtn.Margin = new Thickness(5, 0, 0, 0);
                browseBtn.Click += BrowseForExe;
                _cageToolsPanel.Children.Add(browseBtn);
            }

            // Presets chips
            _presetsWrap.Children.Clear();
            _presetsWrap.Visibility = _showPresets ? Visibility.Visible : Visibility.Collapsed;
            if (_showPresets)
            {
                string[] presets = _activeCageTab == 0
                    ? new[] { "x.com", "reddit.com", "youtube.com", "instagram.com", "tiktok.com", "twitch.tv", "news.ycombinator.com" }
                    : new[] { "discord", "steam", "spotify", "telegram", "slack", "valorant", "whatsapp" };

                foreach (string p in presets)
                {
                    string presetVal = p;
                    Button chip = UiTheme.CreatePillButton(
                        "+ " + presetVal,
                        UiTheme.BgCard,
                        UiTheme.RedSoft,
                        UiTheme.TextPrimary,
                        UiTheme.BorderSubtle,
                        10.5,
                        FontWeights.Medium,
                        new Thickness(7, 3, 7, 3),
                        999
                    );
                    chip.Margin = new Thickness(0, 0, 4, 4);
                    chip.Click += (s, e) =>
                    {
                        if (_activeCageTab == 0) _controller.AddWebsiteTarget(presetVal, presetVal);
                        else _controller.AddApplicationTarget(presetVal, null);
                    };
                    _presetsWrap.Children.Add(chip);
                }
            }

            // Target list
            _cageListPanel.Children.Clear();
            TargetKind activeKind = _activeCageTab == 0 ? TargetKind.Website : TargetKind.Application;
            List<CageTarget> targets = _controller.Store.GetTargets(activeKind);

            if (targets.Count == 0)
            {
                _cageListPanel.Children.Add(new TextBlock
                {
                    Text = _activeCageTab == 0
                        ? "No websites caged. Add any domain above (even while locked!)."
                        : "No apps caged yet. Add discord, steam, spotify, or pick a running app!",
                    Foreground = UiTheme.TextMuted,
                    FontFamily = UiTheme.PrimaryFont,
                    FontSize = 11,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(2, 2, 2, 4)
                });
                return;
            }

            foreach (CageTarget t in targets)
            {
                CageTarget item = t;
                Grid row = new Grid { Margin = new Thickness(0, 1, 0, 2) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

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

                string labelText = item.Kind == TargetKind.Application && !item.Pattern.StartsWith("title:")
                    ? item.DisplayName + " (" + item.Pattern + ".exe)"
                    : item.Pattern;

                TextBlock nameTxt = new TextBlock
                {
                    Text = labelText,
                    Foreground = item.Enabled ? UiTheme.TextPrimary : UiTheme.TextMuted,
                    FontFamily = UiTheme.PrimaryFont,
                    FontSize = 12,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                Grid.SetColumn(nameTxt, 1);
                row.Children.Add(nameTxt);

                if (!blocked)
                {
                    Button del = UiTheme.CreatePillButton(
                        "✕",
                        Brushes.Transparent,
                        UiTheme.RedSoft,
                        UiTheme.TextMuted,
                        null,
                        10,
                        FontWeights.Bold,
                        new Thickness(5, 1, 5, 1),
                        4
                    );
                    del.Click += (s, e) => _controller.RemoveTarget(item.Id);
                    Grid.SetColumn(del, 2);
                    row.Children.Add(del);
                }
                else if (item.Enabled)
                {
                    TextBlock lockedTag = new TextBlock
                    {
                        Text = "LOCKED",
                        Foreground = UiTheme.Red,
                        FontFamily = UiTheme.MonoFont,
                        FontSize = 9.5,
                        FontWeight = FontWeights.Bold,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(6, 0, 2, 0)
                    };
                    Grid.SetColumn(lockedTag, 2);
                    row.Children.Add(lockedTag);
                }

                Border rowBorder = new Border
                {
                    Background = UiTheme.BgCard,
                    CornerRadius = new CornerRadius(6),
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
                active ? UiTheme.Red : UiTheme.TextSecondary,
                active ? UiTheme.Red : UiTheme.BorderSubtle,
                10.5,
                FontWeights.Bold,
                new Thickness(8, 2, 8, 2),
                6
            );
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
                    Title = "Pick an application to lock in the cage"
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
                    Text = "Write down 1–3 goals. They'll stare back at you whenever you Alt-Tab to a distraction.",
                    Foreground = UiTheme.TextMuted,
                    FontFamily = UiTheme.PrimaryFont,
                    FontSize = 11.5,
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
                    Brushes.Transparent,
                    UiTheme.RedSoft,
                    UiTheme.TextMuted,
                    null,
                    10,
                    FontWeights.Bold,
                    new Thickness(5, 1, 5, 1),
                    4
                );
                del.Click += (s, e) => _controller.Store.DeleteGoal(item.Id);
                Grid.SetColumn(del, 2);
                row.Children.Add(del);

                _goalsListPanel.Children.Add(row);
            }
        }

        private void SubmitCageTarget()
        {
            string val = _cageInputBox.Text;
            if (string.IsNullOrWhiteSpace(val)) return;
            _cageInputBox.Text = "";
            if (_activeCageTab == 0)
            {
                _controller.AddWebsiteTarget(val, null);
            }
            else
            {
                _controller.AddApplicationTarget(val, null);
            }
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

