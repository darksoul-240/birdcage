using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using BirdcageCore;

namespace BirdcageApp
{
    // ═══════════════════════════════════════════════════════════════════
    //  UnblockGauntletWindow  —  Security Clearance / Walk of Shame
    //  Tactical Detention aesthetic: incident case numbers, warden
    //  citations, biometric hold plates, radar arenas.
    // ═══════════════════════════════════════════════════════════════════
    public class UnblockGauntletWindow : Window
    {
        private readonly AppController _controller;
        private readonly Random _rng = new Random();
        private readonly DispatcherTimer _secondTimer;
        private readonly DispatcherTimer _holdTimer;

        private int _stage = 1;
        private bool _isWindowActive = true;
        private readonly int _incidentNumber;

        // Header
        private readonly TextBlock _stageTitleText;
        private readonly StackPanel _progressPillsPanel;
        private readonly TextBlock _dignityLabel;
        private readonly ContentControl _stageHost;

        // Stage 1
        private readonly string _stage1Roast;
        private int? _selectedExcuseIndex;
        private int _stage1Remaining = 10;
        private TextBlock _stage1TimerLabel;
        private Button _stage1ContinueBtn;
        private readonly List<Border> _excuseCards = new List<Border>();
        private readonly List<TextBlock> _excuseCircles = new List<TextBlock>();

        // Stage 2
        private readonly string _targetConfession;
        private string _typedConfession = "";
        private int _pasteAttempts;
        private TextBlock _confessionDisplay;
        private Border _pasteBannerBox;
        private TextBlock _pasteBannerText;
        private TextBox _confessionInput;
        private TextBlock _charCountText;
        private Button _stage2ContinueBtn;

        // Stage 3
        private int _dodgeClicks;
        private int _dodgesLeftForTarget = 2;
        private double _targetX = 220;
        private double _targetY = 95;
        private TextBlock _dodgeTauntText;
        private TextBlock _dodgeCounterText;
        private Canvas _dodgeArena;
        private Button _dodgeTargetBtn;
        private Button _stage3ContinueBtn;

        // Stage 4
        private int _mathSolved;
        private MathChallenge _currentMath = MathChallenge.Generate();
        private string _mathFeedback;
        private TextBlock _mathPromptText;
        private TextBox _mathInputBox;
        private TextBlock _mathFeedbackText;
        private StackPanel _mathPillsPanel;
        private StackPanel _mathBoxPanel;
        private Button _stage4ContinueBtn;

        // Stage 5
        private const double HoldTargetSeconds = 15.0;
        private bool _isHolding;
        private double _holdElapsed;
        private bool _holdCompleted;
        private string _earlyReleaseNote;
        private TextBlock _holdTickerText;
        private TextBlock _earlyReleaseText;
        private Border _holdProgressFill;
        private Border _holdTrack;
        private TextBlock _holdLabelText;
        private TextBlock _holdMsText;
        private StackPanel _holdChoicePanel;
        private TextBlock _unblockErrorText;

        public UnblockGauntletWindow(AppController controller)
        {
            _controller = controller;
            _stage1Roast = Roasts.Random(Roasts.Stage1Roasts);
            _targetConfession = Roasts.Random(Roasts.Confessions);
            _incidentNumber = new Random().Next(100, 999);

            Title = "Birdcage — INCIDENT #" + _incidentNumber + " — ATTEMPTED ESCAPE";
            Width = 660;
            Height = 680;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Topmost = true;
            Background = UiTheme.BgWindow;
            Foreground = UiTheme.TextPrimary;
            BorderBrush = UiTheme.Red;
            BorderThickness = new Thickness(1);

            Activated += (s, e) =>
            {
                _isWindowActive = true;
                UpdateStage1TimerUi();
            };
            Deactivated += (s, e) =>
            {
                _isWindowActive = false;
                _isHolding = false;
                UpdateStage1TimerUi();
            };

            Grid mainGrid = new Grid();
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // header
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // sub-header / stepper
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // stage host
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // bail footer

            // ── Top Header Bar ────────────────────────────────────────────────
            Border topBar = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xEF, 0x44, 0x44)),
                Padding = new Thickness(20, 8, 20, 8)
            };
            Grid topGrid = new Grid();
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            topGrid.Children.Add(new TextBlock
            {
                Text = string.Format("INCIDENT #{0:000} — ATTEMPTED ESCAPE", _incidentNumber),
                Foreground = Brushes.White,
                FontFamily = UiTheme.MonoFont,
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            });

            TextBlock walkLabel = new TextBlock
            {
                Text = "THE WALK OF SHAME",
                Foreground = new SolidColorBrush(Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF)),
                FontFamily = UiTheme.MonoFont,
                FontSize = 10,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(walkLabel, 1);
            topGrid.Children.Add(walkLabel);

            _dignityLabel = new TextBlock
            {
                Foreground = Brushes.White,
                FontFamily = UiTheme.MonoFont,
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_dignityLabel, 2);
            topGrid.Children.Add(_dignityLabel);

            topBar.Child = topGrid;
            Grid.SetRow(topBar, 0);
            mainGrid.Children.Add(topBar);

            // ── Shame Stepper bar ────────────────────────────────────────────
            Border stepperBar = new Border
            {
                Background = UiTheme.BgCard,
                BorderBrush = UiTheme.BorderSubtle,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(20, 12, 20, 12)
            };
            Grid stepperGrid = new Grid();
            stepperGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            stepperGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _stageTitleText = new TextBlock
            {
                Foreground = UiTheme.TextPrimary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_stageTitleText, 0);
            stepperGrid.Children.Add(_stageTitleText);

            _progressPillsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_progressPillsPanel, 1);
            stepperGrid.Children.Add(_progressPillsPanel);

            stepperBar.Child = stepperGrid;
            Grid.SetRow(stepperBar, 1);
            mainGrid.Children.Add(stepperBar);

            // ── Stage Host ────────────────────────────────────────────────────
            _stageHost = new ContentControl { Margin = new Thickness(22) };
            Grid.SetRow(_stageHost, 2);
            mainGrid.Children.Add(_stageHost);

            // ── Bail Footer ───────────────────────────────────────────────────
            Border footer = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0x1A, 0x10, 0xB9, 0x81)),
                BorderBrush = UiTheme.Green,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(20, 12, 20, 12)
            };
            Grid footerGrid = new Grid();
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            footerGrid.Children.Add(new TextBlock
            {
                Text = "🛡  Dignity still recoverable. Bail now.",
                Foreground = UiTheme.Green,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            });

            Button bailBtn = UiTheme.CreatePillButton(
                "NEVER MIND — BACK TO WORK",
                UiTheme.Green,
                new SolidColorBrush(Color.FromRgb(0x05, 0x96, 0x69)),
                UiTheme.BgDeep,
                null,
                13, FontWeights.Bold,
                new Thickness(18, 9, 18, 9), 4);
            bailBtn.Click += (s, e) =>
            {
                _controller.RecordGauntletAbandoned();
                Close();
            };
            Grid.SetColumn(bailBtn, 1);
            footerGrid.Children.Add(bailBtn);
            footer.Child = footerGrid;

            Grid.SetRow(footer, 3);
            mainGrid.Children.Add(footer);
            Content = mainGrid;

            // Timers
            _secondTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _secondTimer.Tick += (s, e) =>
            {
                if (_stage == 1 && _isWindowActive && _stage1Remaining > 0)
                {
                    _stage1Remaining--;
                    UpdateStage1TimerUi();
                }
            };
            _secondTimer.Start();

            _holdTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            _holdTimer.Tick += OnHoldTick;
            _holdTimer.Start();

            Closed += (s, e) =>
            {
                _secondTimer.Stop();
                _holdTimer.Stop();
            };

            RenderStage(1);
        }

        private void RenderStage(int newStage)
        {
            _stage = newStage;

            string[] stageTitles = new[]
            {
                "CELL 1 / 5  —  CONFRONT YOUR GOALS",
                "CELL 2 / 5  —  SIGN YOUR CONFESSION",
                "CELL 3 / 5  —  CHASE YOUR DIGNITY",
                "CELL 4 / 5  —  COGNITIVE OVERRIDE",
                "CELL 5 / 5  —  BIOMETRIC HOLD OF SHAME"
            };
            _stageTitleText.Text = stageTitles[_stage - 1];

            // Dignity meter (5 → 1 as stages progress)
            int dignity = 6 - _stage;
            _dignityLabel.Text = string.Format("DIGNITY: {0}/5", dignity);

            // 5-node security clearance stepper
            _progressPillsPanel.Children.Clear();
            for (int i = 1; i <= 5; i++)
            {
                bool done = i < _stage;
                bool current = i == _stage;

                Border node = new Border
                {
                    Width = current ? 32 : 18,
                    Height = 18,
                    CornerRadius = new CornerRadius(2),
                    Margin = new Thickness(3, 0, 3, 0),
                    Background = done ? UiTheme.GreenSoft
                                : current ? UiTheme.RedSoft
                                : UiTheme.BgCard,
                    BorderBrush = done ? UiTheme.Green
                                 : current ? UiTheme.Red
                                 : UiTheme.BorderSubtle,
                    BorderThickness = new Thickness(1)
                };
                if (current || done)
                {
                    node.Child = new TextBlock
                    {
                        Text = done ? "✓" : i.ToString(),
                        Foreground = done ? UiTheme.Green : UiTheme.Red,
                        FontFamily = UiTheme.MonoFont,
                        FontSize = 9,
                        FontWeight = FontWeights.Bold,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                }
                _progressPillsPanel.Children.Add(node);
            }

            switch (_stage)
            {
                case 1: _stageHost.Content = BuildStage1(); break;
                case 2: _stageHost.Content = BuildStage2(); break;
                case 3: _stageHost.Content = BuildStage3(); break;
                case 4: _stageHost.Content = BuildStage4(); break;
                default: _stageHost.Content = BuildStage5(); break;
            }
        }

        // ═══════════════════════════════════════════════════════════════
        //  STAGE 1 — Warden's Citation: Confront Your Goals
        // ═══════════════════════════════════════════════════════════════
        private UIElement BuildStage1()
        {
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Warden's Citation (roast box with glowing ember border)
            Border roastCard = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0x20, 0xF9, 0x73, 0x16)),
                BorderBrush = UiTheme.Orange,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 12)
            };
            roastCard.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = Color.FromRgb(0xF9, 0x73, 0x16),
                BlurRadius = 10,
                ShadowDepth = 0,
                Opacity = 0.3
            };
            StackPanel roastStack = new StackPanel { Orientation = Orientation.Vertical };
            roastStack.Children.Add(new TextBlock
            {
                Text = "WARDEN'S CITATION",
                Foreground = UiTheme.Orange,
                FontFamily = UiTheme.MonoFont,
                FontSize = 9,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 6)
            });
            roastStack.Children.Add(new TextBlock
            {
                Text = _stage1Roast,
                Foreground = UiTheme.TextPrimary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap
            });
            string lasted = DurationFormatter.Short(_controller.Store.CurrentSessionDuration(null));
            DailyStats stats = _controller.Store.TodayStats;
            int totalCaught = stats.PeeksBlocked + stats.AppsArrested;
            roastStack.Children.Add(new TextBlock
            {
                Text = string.Format("SESSION: {0}  ·  VIOLATIONS TODAY: {1}", lasted, totalCaught),
                Foreground = UiTheme.TextMuted,
                FontFamily = UiTheme.MonoFont,
                FontSize = 10,
                Margin = new Thickness(0, 8, 0, 0)
            });
            roastCard.Child = roastStack;
            Grid.SetRow(roastCard, 0);
            g.Children.Add(roastCard);

            // Unfinished goals — official record
            Border goalsCard = new Border
            {
                Background = UiTheme.BgCard,
                BorderBrush = UiTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 12)
            };
            StackPanel goalsStack = new StackPanel { Orientation = Orientation.Vertical };
            goalsStack.Children.Add(new TextBlock
            {
                Text = "OPEN VIOLATIONS — WHAT YOU SAID YOU'D DO TODAY:",
                Foreground = UiTheme.TextMuted,
                FontFamily = UiTheme.MonoFont,
                FontSize = 9.5,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 8)
            });
            List<DailyGoal> unfinished = _controller.Store.UnfinishedGoals;
            if (unfinished.Count == 0)
            {
                goalsStack.Children.Add(new TextBlock
                {
                    Text = "No objectives logged. Zero goals set and already trying to escape. Impressive audacity.",
                    Foreground = UiTheme.TextSecondary,
                    FontStyle = FontStyles.Italic,
                    FontFamily = UiTheme.PrimaryFont,
                    FontSize = 12.5,
                    TextWrapping = TextWrapping.Wrap
                });
            }
            else
            {
                int limit = Math.Min(4, unfinished.Count);
                for (int i = 0; i < limit; i++)
                {
                    goalsStack.Children.Add(new TextBlock
                    {
                        Text = "▶  " + unfinished[i].Text,
                        Foreground = UiTheme.TextPrimary,
                        FontFamily = UiTheme.PrimaryFont,
                        FontSize = 13,
                        FontWeight = FontWeights.Medium,
                        Margin = new Thickness(0, 2, 0, 2),
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });
                }
            }
            goalsCard.Child = goalsStack;
            Grid.SetRow(goalsCard, 1);
            g.Children.Add(goalsCard);

            // Excuses
            StackPanel excuseStack = new StackPanel { Orientation = Orientation.Vertical };
            excuseStack.Children.Add(new TextBlock
            {
                Text = "SELECT YOUR PATHETIC EXCUSE (REQUIRED):",
                Foreground = UiTheme.TextMuted,
                FontFamily = UiTheme.MonoFont,
                FontSize = 9.5,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 7)
            });

            _excuseCards.Clear();
            _excuseCircles.Clear();
            for (int i = 0; i < Roasts.Excuses.Length; i++)
            {
                int idx = i;
                Grid row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                TextBlock circle = new TextBlock
                {
                    Text = "○",
                    Foreground = UiTheme.TextMuted,
                    FontFamily = UiTheme.MonoFont,
                    FontSize = 13,
                    Margin = new Thickness(0, 0, 10, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                _excuseCircles.Add(circle);
                Grid.SetColumn(circle, 0);
                row.Children.Add(circle);

                TextBlock txt = new TextBlock
                {
                    Text = Roasts.Excuses[i],
                    Foreground = UiTheme.TextPrimary,
                    FontFamily = UiTheme.PrimaryFont,
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(txt, 1);
                row.Children.Add(txt);

                Border card = new Border
                {
                    Background = UiTheme.BgCard,
                    BorderBrush = UiTheme.BorderSubtle,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(3),
                    Padding = new Thickness(10, 7, 10, 7),
                    Margin = new Thickness(0, 0, 0, 5),
                    Cursor = Cursors.Hand,
                    Child = row
                };
                card.MouseLeftButtonUp += (s, e) =>
                {
                    _selectedExcuseIndex = idx;
                    RefreshExcuseSelection();
                    UpdateStage1TimerUi();
                };
                _excuseCards.Add(card);
                excuseStack.Children.Add(card);
            }
            Grid.SetRow(excuseStack, 2);
            g.Children.Add(excuseStack);

            // Bottom: radial timer ring + continue button
            Grid bottomRow = new Grid { Margin = new Thickness(0, 10, 0, 0) };
            bottomRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bottomRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottomRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Simple timer circle placeholder (WPF arc via Path is complex; use a text ring)
            Border timerBox = new Border
            {
                Width = 48, Height = 48,
                CornerRadius = new CornerRadius(24),
                Background = UiTheme.BgCard,
                BorderBrush = UiTheme.Red,
                BorderThickness = new Thickness(2),
                VerticalAlignment = VerticalAlignment.Center
            };
            _stage1TimerLabel = new TextBlock
            {
                Text = "10",
                Foreground = UiTheme.Red,
                FontFamily = UiTheme.MonoFont,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            timerBox.Child = _stage1TimerLabel;
            Grid.SetColumn(timerBox, 0);
            bottomRow.Children.Add(timerBox);

            // Status text
            TextBlock statusTxt = new TextBlock
            {
                Foreground = UiTheme.TextMuted,
                FontFamily = UiTheme.MonoFont,
                FontSize = 10.5,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0)
            };
            // We'll update via UpdateStage1TimerUi; store a ref  
            // (using Tag trick to find it later is fragile, so just track as _timerStatusTxt)
            Grid.SetColumn(statusTxt, 1);
            bottomRow.Children.Add(statusTxt);

            _stage1ContinueBtn = UiTheme.CreatePillButton(
                "WAIT 10s...",
                UiTheme.Red,
                UiTheme.RedDeep,
                Brushes.White,
                null,
                12, FontWeights.Bold,
                new Thickness(16, 9, 16, 9), 4);
            _stage1ContinueBtn.Click += (s, e) => RenderStage(2);
            Grid.SetColumn(_stage1ContinueBtn, 2);
            bottomRow.Children.Add(_stage1ContinueBtn);

            Grid.SetRow(bottomRow, 3);
            g.Children.Add(bottomRow);

            RefreshExcuseSelection();
            UpdateStage1TimerUi();
            return g;
        }

        private void RefreshExcuseSelection()
        {
            for (int i = 0; i < _excuseCards.Count; i++)
            {
                bool sel = _selectedExcuseIndex.HasValue && _selectedExcuseIndex.Value == i;
                _excuseCards[i].Background = sel ? UiTheme.RedSoft : UiTheme.BgCard;
                _excuseCards[i].BorderBrush = sel ? UiTheme.Red : UiTheme.BorderSubtle;
                _excuseCircles[i].Text = sel ? "◉" : "○";
                _excuseCircles[i].Foreground = sel ? UiTheme.Red : UiTheme.TextMuted;
            }
        }

        private void UpdateStage1TimerUi()
        {
            if (_stage != 1 || _stage1TimerLabel == null || _stage1ContinueBtn == null) return;

            if (!_isWindowActive && _stage1Remaining > 0)
            {
                _stage1TimerLabel.Text = "👁";
                _stage1TimerLabel.Foreground = UiTheme.Amber;
                _stage1ContinueBtn.Content = "EYES ON WINDOW";
                _stage1ContinueBtn.IsEnabled = false;
            }
            else if (_stage1Remaining > 0)
            {
                _stage1TimerLabel.Text = _stage1Remaining.ToString();
                _stage1TimerLabel.Foreground = UiTheme.Red;
                _stage1ContinueBtn.Content = string.Format("WAIT {0}s...", _stage1Remaining);
                _stage1ContinueBtn.IsEnabled = false;
            }
            else
            {
                _stage1TimerLabel.Text = "✓";
                _stage1TimerLabel.Foreground = UiTheme.Green;
                _stage1ContinueBtn.Content = "CONTINUE DOWNFALL →";
                _stage1ContinueBtn.IsEnabled = _selectedExcuseIndex.HasValue;
            }
        }

        // ═══════════════════════════════════════════════════════════════
        //  STAGE 2 — Official Affidavit: Type Your Confession
        // ═══════════════════════════════════════════════════════════════
        private UIElement BuildStage2()
        {
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            TextBlock intro = new TextBlock
            {
                Text = "Type every character of the official affidavit below, verbatim. Paste is disabled. Each correct character lights up green; mistakes flash red.",
                Foreground = UiTheme.TextSecondary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            };
            Grid.SetRow(intro, 0);
            g.Children.Add(intro);

            // Perforated "Official Affidavit" plate
            Border targetBox = new Border
            {
                Background = UiTheme.BgDeep,
                BorderBrush = UiTheme.BorderMid,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(14, 10, 14, 10),
                Margin = new Thickness(0, 0, 0, 10)
            };
            StackPanel affidavitStack = new StackPanel { Orientation = Orientation.Vertical };
            affidavitStack.Children.Add(new TextBlock
            {
                Text = "— OFFICIAL AFFIDAVIT —",
                Foreground = UiTheme.TextMuted,
                FontFamily = UiTheme.MonoFont,
                FontSize = 9,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 7)
            });
            _confessionDisplay = new TextBlock
            {
                FontFamily = UiTheme.MonoFont,
                FontSize = 13.5,
                LineHeight = 22,
                TextWrapping = TextWrapping.Wrap
            };
            affidavitStack.Children.Add(_confessionDisplay);
            targetBox.Child = affidavitStack;
            Grid.SetRow(targetBox, 1);
            g.Children.Add(targetBox);

            // "NICE TRY, CHEATER" paste stamp banner
            _pasteBannerText = new TextBlock
            {
                Foreground = UiTheme.Red,
                FontFamily = UiTheme.MonoFont,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                TextWrapping = TextWrapping.Wrap
            };
            _pasteBannerBox = new Border
            {
                Background = UiTheme.RedSoft,
                BorderBrush = UiTheme.Red,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 0, 10),
                Visibility = Visibility.Collapsed,
                Child = _pasteBannerText
            };
            Grid.SetRow(_pasteBannerBox, 2);
            g.Children.Add(_pasteBannerBox);

            // Confession input
            StackPanel editorStack = new StackPanel { Orientation = Orientation.Vertical };
            editorStack.Children.Add(new TextBlock
            {
                Text = "YOUR TYPED CONFESSION:",
                Foreground = UiTheme.TextMuted,
                FontFamily = UiTheme.MonoFont,
                FontSize = 9.5,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 6)
            });

            _confessionInput = new TextBox
            {
                Height = 110,
                AcceptsReturn = false,
                TextWrapping = TextWrapping.Wrap,
                Background = UiTheme.BgCard,
                Foreground = UiTheme.TextPrimary,
                CaretBrush = UiTheme.Amber,
                BorderBrush = UiTheme.BorderSubtle,
                BorderThickness = new Thickness(1.5),
                FontFamily = UiTheme.MonoFont,
                FontSize = 13.5,
                Padding = new Thickness(10),
                AllowDrop = false,
                ContextMenu = null
            };
            DataObject.AddPastingHandler(_confessionInput, (s, e) =>
            {
                e.CancelCommand();
                OnPasteAttempt();
            });
            _confessionInput.PreviewKeyDown += (s, e) =>
            {
                if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control && e.Key == Key.V)
                {
                    e.Handled = true;
                    OnPasteAttempt();
                }
                else if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift && e.Key == Key.Insert)
                {
                    e.Handled = true;
                    OnPasteAttempt();
                }
            };
            _confessionInput.PreviewDragEnter += (s, e) =>
            {
                e.Effects = DragDropEffects.None;
                e.Handled = true;
                OnPasteAttempt();
            };
            _confessionInput.TextChanged += (s, e) =>
            {
                _typedConfession = _confessionInput.Text ?? "";
                RefreshConfessionHighlights();
            };
            editorStack.Children.Add(_confessionInput);
            Grid.SetRow(editorStack, 3);
            g.Children.Add(editorStack);

            Grid bottomRow = new Grid { Margin = new Thickness(0, 10, 0, 0) };
            bottomRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottomRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _charCountText = new TextBlock
            {
                FontFamily = UiTheme.MonoFont,
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_charCountText, 0);
            bottomRow.Children.Add(_charCountText);

            _stage2ContinueBtn = UiTheme.CreatePillButton(
                "AFFIDAVIT SIGNED →",
                UiTheme.Red, UiTheme.RedDeep, Brushes.White, null,
                12, FontWeights.Bold,
                new Thickness(16, 9, 16, 9), 4);
            _stage2ContinueBtn.Click += (s, e) => RenderStage(3);
            Grid.SetColumn(_stage2ContinueBtn, 1);
            bottomRow.Children.Add(_stage2ContinueBtn);

            Grid.SetRow(bottomRow, 4);
            g.Children.Add(bottomRow);

            RefreshConfessionHighlights();
            Dispatcher.BeginInvoke((Action)(() => _confessionInput.Focus()));
            return g;
        }

        private void OnPasteAttempt()
        {
            _pasteAttempts++;
            System.Media.SystemSounds.Beep.Play();
            _pasteBannerBox.Visibility = Visibility.Visible;
            _pasteBannerText.Text = _pasteAttempts == 1
                ? "🚫  NICE TRY, CHEATER — Ctrl+V is a banned substance. Use your fingers."
                : string.Format("🚫  PASTE ATTEMPT #{0} — Absolutely shameless. Type every letter.", _pasteAttempts);
        }

        private void RefreshConfessionHighlights()
        {
            _confessionDisplay.Inlines.Clear();
            bool mismatch = false;
            for (int i = 0; i < _targetConfession.Length; i++)
            {
                string ch = _targetConfession[i].ToString();
                Run run = new Run(ch);
                if (i < _typedConfession.Length)
                {
                    if (!mismatch && _typedConfession[i] == _targetConfession[i])
                    {
                        run.Foreground = UiTheme.Green;
                    }
                    else
                    {
                        mismatch = true;
                        run.Foreground = UiTheme.Red;
                        run.Background = UiTheme.RedSoft;
                    }
                }
                else
                {
                    run.Foreground = UiTheme.TextSecondary;
                }
                _confessionDisplay.Inlines.Add(run);
            }

            bool exact = (_typedConfession == _targetConfession);
            _charCountText.Text = string.Format("{0} / {1} chars", _typedConfession.Length, _targetConfession.Length);
            _charCountText.Foreground = exact ? UiTheme.Green : UiTheme.TextMuted;
            _confessionInput.BorderBrush = exact ? UiTheme.Green : UiTheme.BorderSubtle;
            _stage2ContinueBtn.IsEnabled = exact;
        }

        // ═══════════════════════════════════════════════════════════════
        //  STAGE 3 — Radar/Containment Grid: Chase Your Dignity
        // ═══════════════════════════════════════════════════════════════
        private UIElement BuildStage3()
        {
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid headerRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _dodgeTauntText = new TextBlock
            {
                Text = Roasts.DodgeTaunts[0],
                Foreground = UiTheme.TextPrimary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetColumn(_dodgeTauntText, 0);
            headerRow.Children.Add(_dodgeTauntText);

            _dodgeCounterText = new TextBlock
            {
                Text = "0 / 5",
                Foreground = UiTheme.Red,
                FontFamily = UiTheme.MonoFont,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0)
            };
            Grid.SetColumn(_dodgeCounterText, 1);
            headerRow.Children.Add(_dodgeCounterText);

            Grid.SetRow(headerRow, 0);
            g.Children.Add(headerRow);

            // Radar/containment grid arena
            Border arenaBorder = new Border
            {
                Height = 260,
                Background = new SolidColorBrush(Color.FromRgb(0x0A, 0x0C, 0x11)),
                BorderBrush = UiTheme.Red,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Margin = new Thickness(0, 0, 0, 12),
                ClipToBounds = true
            };

            Grid arenaGrid = new Grid();

            // Grid overlay (tactical radar look)
            Canvas gridCanvas = new Canvas { IsHitTestVisible = false };
            gridCanvas.Loaded += (s, e) =>
            {
                double w = gridCanvas.ActualWidth;
                double h = gridCanvas.ActualHeight;
                // Draw vertical lines
                for (int x = 0; x < w; x += 40)
                {
                    Line vLine = new Line
                    {
                        X1 = x, Y1 = 0, X2 = x, Y2 = h,
                        Stroke = new SolidColorBrush(Color.FromArgb(0x14, 0xEF, 0x44, 0x44)),
                        StrokeThickness = 0.5
                    };
                    gridCanvas.Children.Add(vLine);
                }
                // Horizontal lines
                for (int y = 0; y < h; y += 40)
                {
                    Line hLine = new Line
                    {
                        X1 = 0, Y1 = y, X2 = w, Y2 = y,
                        Stroke = new SolidColorBrush(Color.FromArgb(0x14, 0xEF, 0x44, 0x44)),
                        StrokeThickness = 0.5
                    };
                    gridCanvas.Children.Add(hLine);
                }
                // Crosshair centre
                Line cH = new Line { X1 = 0, Y1 = h / 2, X2 = w, Y2 = h / 2, Stroke = new SolidColorBrush(Color.FromArgb(0x20, 0xEF, 0x44, 0x44)), StrokeThickness = 1 };
                Line cV = new Line { X1 = w / 2, Y1 = 0, X2 = w / 2, Y2 = h, Stroke = new SolidColorBrush(Color.FromArgb(0x20, 0xEF, 0x44, 0x44)), StrokeThickness = 1 };
                gridCanvas.Children.Add(cH);
                gridCanvas.Children.Add(cV);
            };
            arenaGrid.Children.Add(gridCanvas);

            _dodgeArena = new Canvas { ClipToBounds = true };

            _dodgeTargetBtn = UiTheme.CreatePillButton(
                Roasts.DodgeButtonLabels[0],
                UiTheme.Red,
                UiTheme.RedDeep,
                Brushes.White,
                null,
                11.5, FontWeights.Bold,
                new Thickness(12, 6, 12, 6), 999);
            Canvas.SetLeft(_dodgeTargetBtn, _targetX);
            Canvas.SetTop(_dodgeTargetBtn, _targetY);

            _dodgeTargetBtn.MouseEnter += (s, e) =>
            {
                if (_dodgeClicks < 5 && _dodgesLeftForTarget > 0)
                {
                    _dodgesLeftForTarget--;
                    _dodgeTauntText.Text = "Too slow! Chasing dopamine around a containment box.";
                    MoveDodgeTargetAnimated();
                }
            };
            _dodgeTargetBtn.Click += (s, e) =>
            {
                _dodgeClicks++;
                _dodgeCounterText.Text = string.Format("{0} / 5", _dodgeClicks);
                _dodgeTauntText.Text = Roasts.DodgeTaunts[Math.Min(_dodgeClicks, Roasts.DodgeTaunts.Length - 1)];

                if (_dodgeClicks < 5)
                {
                    _dodgesLeftForTarget = _dodgeClicks >= 2 ? 2 : 1;
                    _dodgeTargetBtn.Content = Roasts.DodgeButtonLabels[Math.Min(_dodgeClicks, Roasts.DodgeButtonLabels.Length - 1)];
                    MoveDodgeTargetAnimated();
                }
                else
                {
                    _dodgeArena.Children.Clear();
                    TextBlock doneMsg = new TextBlock
                    {
                        Text = "TARGET ACQUIRED x5. Impressive focus. If only you used this on your actual work.",
                        Foreground = UiTheme.Amber,
                        FontFamily = UiTheme.MonoFont,
                        FontSize = 12,
                        FontWeight = FontWeights.SemiBold,
                        TextWrapping = TextWrapping.Wrap
                    };
                    Canvas.SetLeft(doneMsg, 40);
                    Canvas.SetTop(doneMsg, 110);
                    _dodgeArena.Children.Add(doneMsg);
                    _stage3ContinueBtn.IsEnabled = true;
                }
            };
            _dodgeArena.Children.Add(_dodgeTargetBtn);
            arenaGrid.Children.Add(_dodgeArena);
            arenaBorder.Child = arenaGrid;
            Grid.SetRow(arenaBorder, 1);
            g.Children.Add(arenaBorder);

            StackPanel bottom = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            _stage3ContinueBtn = UiTheme.CreatePillButton(
                "PROCEED TO COGNITIVE OVERRIDE →",
                UiTheme.Red, UiTheme.RedDeep, Brushes.White, null,
                12, FontWeights.Bold,
                new Thickness(14, 9, 14, 9), 4);
            _stage3ContinueBtn.IsEnabled = false;
            _stage3ContinueBtn.Click += (s, e) => RenderStage(4);
            bottom.Children.Add(_stage3ContinueBtn);
            Grid.SetRow(bottom, 2);
            g.Children.Add(bottom);

            return g;
        }

        private void MoveDodgeTargetAnimated()
        {
            double arenaW = _dodgeArena.ActualWidth > 100 ? _dodgeArena.ActualWidth : 580;
            double arenaH = _dodgeArena.ActualHeight > 100 ? _dodgeArena.ActualHeight : 260;
            double minX = 16;
            double maxX = Math.Max(minX + 20, arenaW - 160);
            double minY = 16;
            double maxY = Math.Max(minY + 20, arenaH - 48);

            double nx = _targetX;
            double ny = _targetY;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                double cx = minX + _rng.NextDouble() * (maxX - minX);
                double cy = minY + _rng.NextDouble() * (maxY - minY);
                double dist = Math.Sqrt(Math.Pow(cx - _targetX, 2) + Math.Pow(cy - _targetY, 2));
                nx = cx;
                ny = cy;
                if (dist > 130) break;
            }
            _targetX = nx;
            _targetY = ny;

            Duration dur = new Duration(TimeSpan.FromMilliseconds(140));
            DoubleAnimation animX = new DoubleAnimation(nx, dur) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
            DoubleAnimation animY = new DoubleAnimation(ny, dur) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
            _dodgeTargetBtn.BeginAnimation(Canvas.LeftProperty, animX);
            _dodgeTargetBtn.BeginAnimation(Canvas.TopProperty, animY);
        }

        // ═══════════════════════════════════════════════════════════════
        //  STAGE 4 — Terminal Security Override: Math
        // ═══════════════════════════════════════════════════════════════
        private UIElement BuildStage4()
        {
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            TextBlock intro = new TextBlock
            {
                Text = "COGNITIVE OVERRIDE — Solve 3 mental arithmetic problems in a row to prove your prefrontal cortex still responds to stimuli other than dopamine.",
                Foreground = UiTheme.TextMuted,
                FontFamily = UiTheme.MonoFont,
                FontSize = 10.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12)
            };
            Grid.SetRow(intro, 0);
            g.Children.Add(intro);

            // 3-node streak indicator
            _mathPillsPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
            Grid.SetRow(_mathPillsPanel, 1);
            g.Children.Add(_mathPillsPanel);

            // Terminal card
            Border terminalCard = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x07, 0x09, 0x0E)),
                BorderBrush = UiTheme.Green,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(24)
            };
            _mathBoxPanel = new StackPanel
            {
                Orientation = Orientation.Vertical,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            // Terminal prompt header
            _mathBoxPanel.Children.Add(new TextBlock
            {
                Text = "BIRDCAGE@DETENTION:~$ cognitive_override.exe",
                Foreground = UiTheme.Green,
                FontFamily = UiTheme.MonoFont,
                FontSize = 10,
                Margin = new Thickness(0, 0, 0, 14)
            });

            _mathPromptText = new TextBlock
            {
                Foreground = UiTheme.TextPrimary,
                FontFamily = UiTheme.MonoFont,
                FontSize = 38,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 16)
            };
            _mathBoxPanel.Children.Add(_mathPromptText);

            StackPanel inputRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            _mathInputBox = UiTheme.CreateDarkTextBox("", 18);
            _mathInputBox.Width = 150;
            _mathInputBox.FontFamily = UiTheme.MonoFont;
            _mathInputBox.HorizontalContentAlignment = HorizontalAlignment.Center;
            _mathInputBox.KeyDown += (s, e) => { if (e.Key == Key.Enter) SubmitMathAnswer(); };
            inputRow.Children.Add(_mathInputBox);

            Button subBtn = UiTheme.CreatePillButton(
                "SUBMIT",
                UiTheme.Green,
                new SolidColorBrush(Color.FromRgb(0x05, 0x96, 0x69)),
                UiTheme.BgDeep, null,
                12, FontWeights.Bold,
                new Thickness(14, 9, 14, 9), 4);
            subBtn.Margin = new Thickness(10, 0, 0, 0);
            subBtn.Click += (s, e) => SubmitMathAnswer();
            inputRow.Children.Add(subBtn);
            _mathBoxPanel.Children.Add(inputRow);

            _mathFeedbackText = new TextBlock
            {
                Foreground = UiTheme.Red,
                FontFamily = UiTheme.MonoFont,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 12, 0, 0),
                TextWrapping = TextWrapping.Wrap
            };
            _mathBoxPanel.Children.Add(_mathFeedbackText);
            terminalCard.Child = _mathBoxPanel;
            Grid.SetRow(terminalCard, 2);
            g.Children.Add(terminalCard);

            StackPanel bottom = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            _stage4ContinueBtn = UiTheme.CreatePillButton(
                "ENTER BIOMETRIC HOLD →",
                UiTheme.Red, UiTheme.RedDeep, Brushes.White, null,
                12, FontWeights.Bold,
                new Thickness(14, 9, 14, 9), 4);
            _stage4ContinueBtn.Click += (s, e) => RenderStage(5);
            bottom.Children.Add(_stage4ContinueBtn);
            Grid.SetRow(bottom, 3);
            g.Children.Add(bottom);

            RefreshMathUi();
            Dispatcher.BeginInvoke((Action)(() => _mathInputBox.Focus()));
            return g;
        }

        private void SubmitMathAnswer()
        {
            if (_mathSolved >= 3) return;
            if (_currentMath.IsCorrect(_mathInputBox.Text))
            {
                _mathSolved++;
                _mathInputBox.Text = "";
                _mathFeedback = null;
                if (_mathSolved < 3) _currentMath = MathChallenge.Generate();
            }
            else
            {
                _mathFeedback = "WRONG. " + Roasts.Random(Roasts.MathWrongRoasts);
                _mathInputBox.Text = "";
                _currentMath = MathChallenge.Generate();
            }
            RefreshMathUi();
        }

        private void RefreshMathUi()
        {
            _mathPillsPanel.Children.Clear();
            for (int i = 0; i < 3; i++)
            {
                bool solved = i < _mathSolved;
                Border pill = new Border
                {
                    Background = solved ? UiTheme.GreenSoft : UiTheme.BgCard,
                    BorderBrush = solved ? UiTheme.Green : UiTheme.BorderSubtle,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(3),
                    Padding = new Thickness(14, 6, 14, 6),
                    Margin = new Thickness(0, 0, 8, 0),
                    Child = new TextBlock
                    {
                        Text = (solved ? "✓  SOLVED" : "○  PROBLEM ") + (solved ? "" : (i + 1).ToString()),
                        Foreground = solved ? UiTheme.Green : UiTheme.TextMuted,
                        FontFamily = UiTheme.MonoFont,
                        FontSize = 10,
                        FontWeight = FontWeights.Bold
                    }
                };
                _mathPillsPanel.Children.Add(pill);
            }

            if (_mathSolved < 3)
            {
                _mathPromptText.Text = _currentMath.Prompt;
                _mathFeedbackText.Text = _mathFeedback ?? "";
                _stage4ContinueBtn.IsEnabled = false;
            }
            else
            {
                _mathBoxPanel.Children.Clear();
                _mathBoxPanel.Children.Add(new TextBlock
                {
                    Text = "COGNITIVE OVERRIDE: ACCEPTED",
                    Foreground = UiTheme.Green,
                    FontFamily = UiTheme.MonoFont,
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 8)
                });
                _mathBoxPanel.Children.Add(new TextBlock
                {
                    Text = "Brain function confirmed. Still want to waste it on that?",
                    Foreground = UiTheme.TextSecondary,
                    FontFamily = UiTheme.PrimaryFont,
                    FontSize = 13,
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                _stage4ContinueBtn.IsEnabled = true;
            }
        }

        // ═══════════════════════════════════════════════════════════════
        //  STAGE 5 — Biometric Hydraulic Pressure Plate: Hold of Shame
        // ═══════════════════════════════════════════════════════════════
        private UIElement BuildStage5()
        {
            StackPanel stack = new StackPanel { Orientation = Orientation.Vertical };

            // Stare at goals
            List<DailyGoal> unfinished = _controller.Store.UnfinishedGoals;
            if (unfinished.Count > 0)
            {
                Border goalsBox = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(0x18, 0xF5, 0x9E, 0x0B)),
                    BorderBrush = UiTheme.Amber,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(12),
                    Margin = new Thickness(0, 0, 0, 12)
                };
                StackPanel gStack = new StackPanel { Orientation = Orientation.Vertical };
                gStack.Children.Add(new TextBlock
                {
                    Text = "STARE AT THESE WHILE YOU HOLD:",
                    Foreground = UiTheme.Amber,
                    FontFamily = UiTheme.MonoFont,
                    FontSize = 9,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, 0, 0, 7)
                });
                int limit = Math.Min(3, unfinished.Count);
                for (int i = 0; i < limit; i++)
                {
                    gStack.Children.Add(new TextBlock
                    {
                        Text = "▶  " + unfinished[i].Text,
                        Foreground = UiTheme.TextPrimary,
                        FontFamily = UiTheme.PrimaryFont,
                        FontSize = 13,
                        FontWeight = FontWeights.SemiBold,
                        Margin = new Thickness(0, 2, 0, 2)
                    });
                }
                goalsBox.Child = gStack;
                stack.Children.Add(goalsBox);
            }

            // Ticker
            _holdTickerText = new TextBlock
            {
                Foreground = UiTheme.TextSecondary,
                FontFamily = UiTheme.MonoFont,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            };
            stack.Children.Add(_holdTickerText);

            // Early-release flash message
            _earlyReleaseText = new TextBlock
            {
                Foreground = UiTheme.Red,
                FontFamily = UiTheme.MonoFont,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8),
                Visibility = Visibility.Collapsed
            };
            stack.Children.Add(_earlyReleaseText);

            // ms readout above bar
            _holdMsText = new TextBlock
            {
                Text = "00.00s / 15.00s",
                Foreground = UiTheme.TextMuted,
                FontFamily = UiTheme.MonoFont,
                FontSize = 10.5,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 0, 0, 4)
            };
            stack.Children.Add(_holdMsText);

            // Full-width biometric pressure plate
            _holdTrack = new Border
            {
                Height = 72,
                CornerRadius = new CornerRadius(4),
                Background = new SolidColorBrush(Color.FromArgb(0x20, 0xEF, 0x44, 0x44)),
                BorderBrush = UiTheme.Red,
                BorderThickness = new Thickness(1),
                ClipToBounds = true,
                Cursor = Cursors.Hand
            };
            Grid holdGrid = new Grid();
            _holdProgressFill = new Border
            {
                Background = new LinearGradientBrush(
                    new GradientStopCollection
                    {
                        new GradientStop(Color.FromRgb(0xEF, 0x44, 0x44), 0),
                        new GradientStop(Color.FromRgb(0xDC, 0x26, 0x26), 1)
                    }, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 0,
                CornerRadius = new CornerRadius(4)
            };
            _holdLabelText = new TextBlock
            {
                Text = "PRESS AND HOLD — BIOMETRIC AUTHENTICATION",
                Foreground = UiTheme.TextPrimary,
                FontFamily = UiTheme.MonoFont,
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            holdGrid.Children.Add(_holdProgressFill);
            holdGrid.Children.Add(_holdLabelText);
            _holdTrack.Child = holdGrid;

            _holdTrack.PreviewMouseLeftButtonDown += (s, e) =>
            {
                if (_holdCompleted) return;
                _earlyReleaseNote = null;
                _isHolding = true;
                _holdTrack.CaptureMouse();
                UpdateStage5Ui();
            };
            _holdTrack.PreviewMouseLeftButtonUp += (s, e) =>
            {
                _isHolding = false;
                if (_holdTrack.IsMouseCaptured) _holdTrack.ReleaseMouseCapture();
            };
            stack.Children.Add(_holdTrack);

            // Post-hold unlock choices
            _holdChoicePanel = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Visibility = Visibility.Collapsed,
                Margin = new Thickness(0, 10, 0, 0)
            };
            _holdChoicePanel.Children.Add(new TextBlock
            {
                Text = "AUTHENTICATION PASSED. Select containment clearance level:",
                Foreground = UiTheme.TextSecondary,
                FontFamily = UiTheme.MonoFont,
                FontSize = 11,
                Margin = new Thickness(0, 0, 0, 10)
            });

            Grid btnGrid = new Grid();
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Button passBtn = UiTheme.CreatePillButton(
                "15-MIN PASS\n(Auto-relocks. Responsible.)",
                UiTheme.Amber,
                new SolidColorBrush(Color.FromRgb(0xD9, 0x77, 0x06)),
                UiTheme.BgDeep, null,
                12, FontWeights.Bold,
                new Thickness(12, 12, 12, 12), 4);
            passBtn.Click += (s, e) => PerformUnblock(15 * 60);
            Grid.SetColumn(passBtn, 0);
            btnGrid.Children.Add(passBtn);

            Button fullBtn = UiTheme.CreatePillButton(
                "FULL UNBLOCK\n(Manual relock. Coward mode.)",
                UiTheme.RedSoft,
                new SolidColorBrush(Color.FromArgb(0x50, 0xEF, 0x44, 0x44)),
                UiTheme.Red,
                UiTheme.Red,
                12, FontWeights.Bold,
                new Thickness(12, 12, 12, 12), 4);
            fullBtn.Click += (s, e) => PerformUnblock(null);
            Grid.SetColumn(fullBtn, 2);
            btnGrid.Children.Add(fullBtn);
            _holdChoicePanel.Children.Add(btnGrid);

            _unblockErrorText = new TextBlock
            {
                Foreground = UiTheme.Red,
                FontFamily = UiTheme.MonoFont,
                FontSize = 11.5,
                Margin = new Thickness(0, 10, 0, 0)
            };
            _holdChoicePanel.Children.Add(_unblockErrorText);
            stack.Children.Add(_holdChoicePanel);

            UpdateStage5Ui();
            return stack;
        }

        private void OnHoldTick(object sender, EventArgs e)
        {
            if (_stage != 5 || _holdCompleted) return;

            if (_isHolding && _isWindowActive)
            {
                _holdElapsed = Math.Min(HoldTargetSeconds, _holdElapsed + 0.05);
                if (_holdElapsed >= HoldTargetSeconds)
                {
                    _holdCompleted = true;
                    _isHolding = false;
                    _earlyReleaseNote = null;
                }
                UpdateStage5Ui();
            }
            else if (_holdElapsed > 0)
            {
                _earlyReleaseNote = _isWindowActive
                    ? string.Format("⚡ Released at {0:F2}s — reset to 0.00s. Hold it.", _holdElapsed)
                    : string.Format("⚡ Switched windows at {0:F2}s — reset to 0.00s. Eyes here.", _holdElapsed);
                _holdElapsed = 0;
                _isHolding = false;
                UpdateStage5Ui();
            }
        }

        private void UpdateStage5Ui()
        {
            if (_stage != 5 || _holdTickerText == null) return;

            string ticker = "Press and hold the plate for 15 unbroken seconds while staring at your failures.";
            foreach (string entry in Roasts.HoldTickerThresholds)
            {
                int sep = entry.IndexOf('|');
                double threshold;
                if (sep > 0 && double.TryParse(entry.Substring(0, sep),
                    System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out threshold))
                {
                    if (_holdElapsed >= threshold) ticker = entry.Substring(sep + 1);
                }
            }
            _holdTickerText.Text = ticker;
            _holdTickerText.Foreground = _holdCompleted ? UiTheme.Amber : UiTheme.TextSecondary;

            if (!string.IsNullOrEmpty(_earlyReleaseNote))
            {
                _earlyReleaseText.Text = _earlyReleaseNote;
                _earlyReleaseText.Visibility = Visibility.Visible;
            }
            else
            {
                _earlyReleaseText.Visibility = Visibility.Collapsed;
            }

            // ms readout
            if (_holdMsText != null)
                _holdMsText.Text = string.Format("{0:F2}s / {1:F2}s", _holdElapsed, HoldTargetSeconds);

            if (!_holdCompleted)
            {
                _holdTrack.Visibility = Visibility.Visible;
                _holdChoicePanel.Visibility = Visibility.Collapsed;
                double w = _holdTrack.ActualWidth > 50 ? _holdTrack.ActualWidth : 600;
                double pct = Math.Min(1.0, _holdElapsed / HoldTargetSeconds);
                _holdProgressFill.Width = w * pct;
                _holdLabelText.Text = _isHolding
                    ? string.Format("HOLDING... {0:F2}s / {1:F0}s — DO NOT LET GO", _holdElapsed, HoldTargetSeconds)
                    : "PRESS AND HOLD — BIOMETRIC AUTHENTICATION";
                // Pulse border while holding
                _holdTrack.BorderBrush = _isHolding ? UiTheme.Red : UiTheme.RedSoft;
            }
            else
            {
                _holdTrack.Visibility = Visibility.Collapsed;
                _holdChoicePanel.Visibility = Visibility.Visible;
            }
        }

        private void PerformUnblock(double? relockAfterSeconds)
        {
            _unblockErrorText.Text = "";
            _controller.CompleteUnblock(relockAfterSeconds, (ok, err) =>
            {
                if (ok) Close();
                else _unblockErrorText.Text = err ?? "ERROR: Unblock failed.";
            });
        }
    }
}
