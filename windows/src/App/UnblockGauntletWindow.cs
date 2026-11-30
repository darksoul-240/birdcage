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
    public class UnblockGauntletWindow : Window
    {
        private readonly AppController _controller;
        private readonly Random _rng = new Random();
        private readonly DispatcherTimer _secondTimer;
        private readonly DispatcherTimer _holdTimer;

        private int _stage = 1;
        private bool _isWindowActive = true;

        // Top bar
        private readonly TextBlock _stageTitleText;
        private readonly StackPanel _progressPillsPanel;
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
        private StackPanel _holdChoicePanel;
        private TextBlock _unblockErrorText;

        public UnblockGauntletWindow(AppController controller)
        {
            _controller = controller;
            _stage1Roast = Roasts.Random(Roasts.Stage1Roasts);
            _targetConfession = Roasts.Random(Roasts.Confessions);

            Title = "Birdcage — Walk of Shame";
            Width = 640;
            Height = 650;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Topmost = true;
            Background = UiTheme.BgWindow;
            Foreground = UiTheme.TextPrimary;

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
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Top Bar
            Border topBar = new Border
            {
                BorderBrush = UiTheme.BorderSubtle,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(24, 16, 24, 16)
            };
            Grid topGrid = new Grid();
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titleStack = new StackPanel { Orientation = Orientation.Vertical };
            titleStack.Children.Add(new TextBlock
            {
                Text = "THE WALK OF SHAME",
                Foreground = UiTheme.Red,
                FontFamily = UiTheme.MonoFont,
                FontSize = 11,
                FontWeight = FontWeights.Bold
            });
            _stageTitleText = new TextBlock
            {
                Foreground = UiTheme.TextPrimary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 2, 0, 0)
            };
            titleStack.Children.Add(_stageTitleText);
            Grid.SetColumn(titleStack, 0);
            topGrid.Children.Add(titleStack);

            _progressPillsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_progressPillsPanel, 1);
            topGrid.Children.Add(_progressPillsPanel);

            topBar.Child = topGrid;
            Grid.SetRow(topBar, 0);
            mainGrid.Children.Add(topBar);

            // Stage Host
            _stageHost = new ContentControl { Margin = new Thickness(24) };
            Grid.SetRow(_stageHost, 1);
            mainGrid.Children.Add(_stageHost);

            // Bailout Footer (Always Easy, Always Inviting)
            Border footer = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(20, 34, 197, 94)),
                BorderBrush = UiTheme.BorderSubtle,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(24, 14, 24, 14)
            };
            Grid footerGrid = new Grid();
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            footerGrid.Children.Add(new TextBlock
            {
                Text = "Still time to keep your dignity.",
                Foreground = UiTheme.TextSecondary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 12.5,
                VerticalAlignment = VerticalAlignment.Center
            });

            Button bailBtn = UiTheme.CreatePillButton(
                "🛡 Never Mind — Back To Work",
                UiTheme.Green,
                new SolidColorBrush(Color.FromRgb(22, 163, 74)),
                UiTheme.BgDeep,
                null,
                13,
                FontWeights.Bold,
                new Thickness(14, 8, 14, 8),
                8
            );
            bailBtn.Click += (s, e) =>
            {
                _controller.RecordGauntletAbandoned();
                Close();
            };
            Grid.SetColumn(bailBtn, 1);
            footerGrid.Children.Add(bailBtn);
            footer.Child = footerGrid;

            Grid.SetRow(footer, 2);
            mainGrid.Children.Add(footer);
            Content = mainGrid;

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
            switch (_stage)
            {
                case 1: _stageTitleText.Text = "Step 1 of 5: Confront Your Goals"; break;
                case 2: _stageTitleText.Text = "Step 2 of 5: Type Your Confession"; break;
                case 3: _stageTitleText.Text = "Step 3 of 5: Chase Your Dignity"; break;
                case 4: _stageTitleText.Text = "Step 4 of 5: Wake Up Your Prefrontal Cortex"; break;
                default: _stageTitleText.Text = "Step 5 of 5: The 15-Second Hold of Shame"; break;
            }

            _progressPillsPanel.Children.Clear();
            for (int i = 1; i <= 5; i++)
            {
                _progressPillsPanel.Children.Add(new Border
                {
                    Width = (i == _stage) ? 28 : 14,
                    Height = 6,
                    CornerRadius = new CornerRadius(3),
                    Background = (i <= _stage) ? UiTheme.Red : UiTheme.BorderSubtle,
                    Margin = new Thickness(3, 0, 3, 0)
                });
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

        // ================= STAGE 1 =================
        private UIElement BuildStage1()
        {
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Roast card
            StackPanel roastStack = new StackPanel { Orientation = Orientation.Vertical };
            roastStack.Children.Add(new TextBlock
            {
                Text = "🔥 " + _stage1Roast,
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
                Text = string.Format("You lasted {0}. Caught slipping today: {1} {2}.", lasted, totalCaught, totalCaught == 1 ? "time" : "times"),
                Foreground = UiTheme.TextSecondary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 12,
                Margin = new Thickness(0, 5, 0, 0)
            });

            Border roastCard = new Border
            {
                Background = UiTheme.OrangeSoft,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14),
                Margin = new Thickness(0, 0, 0, 14),
                Child = roastStack
            };
            Grid.SetRow(roastCard, 0);
            g.Children.Add(roastCard);

            // Unfinished goals card
            StackPanel goalsStack = new StackPanel { Orientation = Orientation.Vertical };
            goalsStack.Children.Add(new TextBlock
            {
                Text = "WHAT YOU SAID YOU'D ACTUALLY DO TODAY:",
                Foreground = UiTheme.TextSecondary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 6)
            });

            List<DailyGoal> unfinished = _controller.Store.UnfinishedGoals;
            if (unfinished.Count == 0)
            {
                goalsStack.Children.Add(new TextBlock
                {
                    Text = "You didn't even write down any goals yet, and you're already trying to open the cage. Bold strategy.",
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
                        Text = "➔  " + unfinished[i].Text,
                        Foreground = UiTheme.TextPrimary,
                        FontFamily = UiTheme.PrimaryFont,
                        FontSize = 13,
                        FontWeight = FontWeights.Medium,
                        Margin = new Thickness(0, 2, 0, 2),
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });
                }
            }

            Border goalsCard = new Border
            {
                Background = UiTheme.BgCard,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 14),
                Child = goalsStack
            };
            Grid.SetRow(goalsCard, 1);
            g.Children.Add(goalsCard);

            // Excuses
            StackPanel excuseStack = new StackPanel { Orientation = Orientation.Vertical };
            excuseStack.Children.Add(new TextBlock
            {
                Text = "PICK YOUR PATHETIC EXCUSE:",
                Foreground = UiTheme.TextSecondary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 6)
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
                    Foreground = UiTheme.TextSecondary,
                    FontSize = 14,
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
                    FontSize = 12.5,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(txt, 1);
                row.Children.Add(txt);

                Border card = new Border
                {
                    Background = UiTheme.BgCard,
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 8, 10, 8),
                    Margin = new Thickness(0, 0, 0, 6),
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

            // Bottom row
            Grid bottomRow = new Grid();
            bottomRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottomRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _stage1TimerLabel = new TextBlock
            {
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_stage1TimerLabel, 0);
            bottomRow.Children.Add(_stage1TimerLabel);

            _stage1ContinueBtn = UiTheme.CreatePillButton(
                "Wait 10s...",
                UiTheme.Red,
                new SolidColorBrush(Color.FromRgb(220, 38, 38)),
                Brushes.White,
                null,
                13,
                FontWeights.Bold,
                new Thickness(14, 8, 14, 8),
                8
            );
            _stage1ContinueBtn.Click += (s, e) => RenderStage(2);
            Grid.SetColumn(_stage1ContinueBtn, 1);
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
                _excuseCircles[i].Text = sel ? "◉" : "○";
                _excuseCircles[i].Foreground = sel ? UiTheme.Red : UiTheme.TextSecondary;
            }
        }

        private void UpdateStage1TimerUi()
        {
            if (_stage != 1 || _stage1TimerLabel == null || _stage1ContinueBtn == null) return;

            if (!_isWindowActive && _stage1Remaining > 0)
            {
                _stage1TimerLabel.Text = "👁 Hey! Eyes on the shame window! Timer paused.";
                _stage1TimerLabel.Foreground = UiTheme.Orange;
                _stage1TimerLabel.FontWeight = FontWeights.SemiBold;
            }
            else if (_stage1Remaining > 0)
            {
                _stage1TimerLabel.Text = string.Format("Sit with your choices for {0}s...", _stage1Remaining);
                _stage1TimerLabel.Foreground = UiTheme.TextSecondary;
                _stage1TimerLabel.FontWeight = FontWeights.Normal;
            }
            else
            {
                _stage1TimerLabel.Text = _selectedExcuseIndex.HasValue ? "Timer served." : "Pick your pathetic excuse above.";
                _stage1TimerLabel.Foreground = UiTheme.TextSecondary;
                _stage1TimerLabel.FontWeight = FontWeights.Normal;
            }

            _stage1ContinueBtn.Content = _stage1Remaining > 0
                ? string.Format("Wait {0}s...", _stage1Remaining)
                : "Continue My Downfall →";
            _stage1ContinueBtn.IsEnabled = (_stage1Remaining == 0 && _selectedExcuseIndex.HasValue);
        }

        // ================= STAGE 2 =================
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
                Text = "Type the exact confession below, character for character. Copy-paste is disabled.",
                Foreground = UiTheme.TextSecondary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 13,
                Margin = new Thickness(0, 0, 0, 12)
            };
            Grid.SetRow(intro, 0);
            g.Children.Add(intro);

            _confessionDisplay = new TextBlock
            {
                FontFamily = UiTheme.MonoFont,
                FontSize = 14,
                LineHeight = 22,
                TextWrapping = TextWrapping.Wrap
            };
            Border targetBox = new Border
            {
                Background = UiTheme.BgCard,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14),
                Margin = new Thickness(0, 0, 0, 10),
                Child = _confessionDisplay
            };
            Grid.SetRow(targetBox, 1);
            g.Children.Add(targetBox);

            _pasteBannerText = new TextBlock
            {
                Foreground = UiTheme.Red,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap
            };
            _pasteBannerBox = new Border
            {
                Background = UiTheme.RedSoft,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 0, 10),
                Visibility = Visibility.Collapsed,
                Child = _pasteBannerText
            };
            Grid.SetRow(_pasteBannerBox, 2);
            g.Children.Add(_pasteBannerBox);

            StackPanel editorStack = new StackPanel { Orientation = Orientation.Vertical };
            editorStack.Children.Add(new TextBlock
            {
                Text = "YOUR CONFESSION:",
                Foreground = UiTheme.TextSecondary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 6)
            });

            _confessionInput = new TextBox
            {
                Height = 120,
                AcceptsReturn = false,
                TextWrapping = TextWrapping.Wrap,
                Background = UiTheme.BgDeep,
                Foreground = UiTheme.TextPrimary,
                CaretBrush = UiTheme.TextPrimary,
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

            Grid bottomRow = new Grid();
            bottomRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottomRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _charCountText = new TextBlock
            {
                FontFamily = UiTheme.MonoFont,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_charCountText, 0);
            bottomRow.Children.Add(_charCountText);

            _stage2ContinueBtn = UiTheme.CreatePillButton(
                "I Have Signed My Shame →",
                UiTheme.Red,
                new SolidColorBrush(Color.FromRgb(220, 38, 38)),
                Brushes.White,
                null,
                13,
                FontWeights.Bold,
                new Thickness(14, 8, 14, 8),
                8
            );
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
                ? "🚫 Caught trying to Ctrl+V your dignity away. Type every shameful letter."
                : string.Format("🚫 Attempt #{0} to paste! Truly shameless. Use your fingers.", _pasteAttempts);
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
            _charCountText.Text = string.Format("{0} / {1} characters", _typedConfession.Length, _targetConfession.Length);
            _charCountText.Foreground = exact ? UiTheme.Green : UiTheme.TextSecondary;
            _confessionInput.BorderBrush = exact ? UiTheme.Green : UiTheme.BorderSubtle;
            _stage2ContinueBtn.IsEnabled = exact;
        }

        // ================= STAGE 3 =================
        private UIElement BuildStage3()
        {
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid headerRow = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _dodgeTauntText = new TextBlock
            {
                Text = Roasts.DodgeTaunts[0],
                Foreground = UiTheme.TextPrimary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 13.5,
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
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0)
            };
            Grid.SetColumn(_dodgeCounterText, 1);
            headerRow.Children.Add(_dodgeCounterText);

            Grid.SetRow(headerRow, 0);
            g.Children.Add(headerRow);

            Border arenaBorder = new Border
            {
                Height = 250,
                Background = UiTheme.BgCard,
                BorderBrush = UiTheme.BorderSubtle,
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(12),
                Margin = new Thickness(0, 0, 0, 14)
            };

            _dodgeArena = new Canvas { ClipToBounds = true };
            _dodgeTargetBtn = UiTheme.CreatePillButton(
                Roasts.DodgeButtonLabels[0],
                UiTheme.Red,
                new SolidColorBrush(Color.FromRgb(220, 38, 38)),
                Brushes.White,
                null,
                12,
                FontWeights.Bold,
                new Thickness(14, 7, 14, 7),
                999
            );
            Canvas.SetLeft(_dodgeTargetBtn, _targetX);
            Canvas.SetTop(_dodgeTargetBtn, _targetY);

            _dodgeTargetBtn.MouseEnter += (s, e) =>
            {
                if (_dodgeClicks < 5 && _dodgesLeftForTarget > 0)
                {
                    _dodgesLeftForTarget--;
                    _dodgeTauntText.Text = "Too slow! Chasing slop around a box like a cat with a laser pointer.";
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
                        Text = "👎 You caught all 5. Truly inspiring dedication to avoiding real work.",
                        Foreground = UiTheme.Orange,
                        FontFamily = UiTheme.PrimaryFont,
                        FontSize = 13.5,
                        FontWeight = FontWeights.SemiBold
                    };
                    Canvas.SetLeft(doneMsg, 60);
                    Canvas.SetTop(doneMsg, 110);
                    _dodgeArena.Children.Add(doneMsg);
                    _stage3ContinueBtn.IsEnabled = true;
                }
            };
            _dodgeArena.Children.Add(_dodgeTargetBtn);
            arenaBorder.Child = _dodgeArena;
            Grid.SetRow(arenaBorder, 1);
            g.Children.Add(arenaBorder);

            StackPanel bottom = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            _stage3ContinueBtn = UiTheme.CreatePillButton(
                "Proceed To Math Punishment →",
                UiTheme.Red,
                new SolidColorBrush(Color.FromRgb(220, 38, 38)),
                Brushes.White,
                null,
                13,
                FontWeights.Bold,
                new Thickness(14, 8, 14, 8),
                8
            );
            _stage3ContinueBtn.IsEnabled = false;
            _stage3ContinueBtn.Click += (s, e) => RenderStage(4);
            bottom.Children.Add(_stage3ContinueBtn);
            Grid.SetRow(bottom, 2);
            g.Children.Add(bottom);

            return g;
        }

        private void MoveDodgeTargetAnimated()
        {
            double arenaW = _dodgeArena.ActualWidth > 100 ? _dodgeArena.ActualWidth : 560;
            double arenaH = _dodgeArena.ActualHeight > 100 ? _dodgeArena.ActualHeight : 250;
            double minX = 16;
            double maxX = Math.Max(minX + 20, arenaW - 150);
            double minY = 16;
            double maxY = Math.Max(minY + 20, arenaH - 52);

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

            Duration dur = new Duration(TimeSpan.FromMilliseconds(160));
            DoubleAnimation animX = new DoubleAnimation(nx, dur) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
            DoubleAnimation animY = new DoubleAnimation(ny, dur) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
            _dodgeTargetBtn.BeginAnimation(Canvas.LeftProperty, animX);
            _dodgeTargetBtn.BeginAnimation(Canvas.TopProperty, animY);
        }

        // ================= STAGE 4 =================
        private UIElement BuildStage4()
        {
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            TextBlock intro = new TextBlock
            {
                Text = "Solve 3 mental arithmetic problems in a row to prove you're awake and not running on pure lizard-brain autopilot.",
                Foreground = UiTheme.TextSecondary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 14)
            };
            Grid.SetRow(intro, 0);
            g.Children.Add(intro);

            _mathPillsPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 16) };
            Grid.SetRow(_mathPillsPanel, 1);
            g.Children.Add(_mathPillsPanel);

            _mathBoxPanel = new StackPanel
            {
                Orientation = Orientation.Vertical,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            _mathPromptText = new TextBlock
            {
                Foreground = UiTheme.TextPrimary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 36,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 14)
            };
            _mathBoxPanel.Children.Add(_mathPromptText);

            StackPanel inputRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            _mathInputBox = UiTheme.CreateDarkTextBox("", 18);
            _mathInputBox.Width = 140;
            _mathInputBox.FontFamily = UiTheme.MonoFont;
            _mathInputBox.HorizontalContentAlignment = HorizontalAlignment.Center;
            _mathInputBox.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) SubmitMathAnswer();
            };
            inputRow.Children.Add(_mathInputBox);

            Button subBtn = UiTheme.CreatePillButton(
                "Submit",
                UiTheme.Red,
                new SolidColorBrush(Color.FromRgb(220, 38, 38)),
                Brushes.White,
                null,
                13,
                FontWeights.Bold,
                new Thickness(14, 8, 14, 8),
                8
            );
            subBtn.Margin = new Thickness(10, 0, 0, 0);
            subBtn.Click += (s, e) => SubmitMathAnswer();
            inputRow.Children.Add(subBtn);
            _mathBoxPanel.Children.Add(inputRow);

            _mathFeedbackText = new TextBlock
            {
                Foreground = UiTheme.Orange,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 12.5,
                FontWeight = FontWeights.Medium,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 12, 0, 0),
                TextWrapping = TextWrapping.Wrap
            };
            _mathBoxPanel.Children.Add(_mathFeedbackText);

            Border mathCard = new Border
            {
                Background = UiTheme.BgCard,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(24),
                Child = _mathBoxPanel
            };
            Grid.SetRow(mathCard, 2);
            g.Children.Add(mathCard);

            StackPanel bottom = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            _stage4ContinueBtn = UiTheme.CreatePillButton(
                "Final Step: The Hold of Shame →",
                UiTheme.Red,
                new SolidColorBrush(Color.FromRgb(220, 38, 38)),
                Brushes.White,
                null,
                13,
                FontWeights.Bold,
                new Thickness(14, 8, 14, 8),
                8
            );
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
                if (_mathSolved < 3)
                {
                    _currentMath = MathChallenge.Generate();
                }
            }
            else
            {
                _mathFeedback = Roasts.Random(Roasts.MathWrongRoasts);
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
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 6, 10, 6),
                    Margin = new Thickness(0, 0, 8, 0),
                    Child = new TextBlock
                    {
                        Text = (solved ? "✓ " : "○ ") + "Problem " + (i + 1),
                        Foreground = solved ? UiTheme.Green : UiTheme.TextSecondary,
                        FontFamily = UiTheme.PrimaryFont,
                        FontSize = 12,
                        FontWeight = FontWeights.SemiBold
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
                    Text = "🧠 Congrats, your brain works. Still want to waste it?",
                    Foreground = UiTheme.Green,
                    FontFamily = UiTheme.PrimaryFont,
                    FontSize = 15,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                _stage4ContinueBtn.IsEnabled = true;
            }
        }

        // ================= STAGE 5 =================
        private UIElement BuildStage5()
        {
            StackPanel stack = new StackPanel { Orientation = Orientation.Vertical };

            List<DailyGoal> unfinished = _controller.Store.UnfinishedGoals;
            if (unfinished.Count > 0)
            {
                StackPanel gStack = new StackPanel { Orientation = Orientation.Vertical };
                gStack.Children.Add(new TextBlock
                {
                    Text = "STARE AT YOUR UNFINISHED GOALS WHILE YOU HOLD:",
                    Foreground = UiTheme.TextSecondary,
                    FontFamily = UiTheme.PrimaryFont,
                    FontSize = 10.5,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, 0, 0, 6)
                });
                int limit = Math.Min(3, unfinished.Count);
                for (int i = 0; i < limit; i++)
                {
                    gStack.Children.Add(new TextBlock
                    {
                        Text = "•  " + unfinished[i].Text,
                        Foreground = UiTheme.TextPrimary,
                        FontFamily = UiTheme.PrimaryFont,
                        FontSize = 13,
                        FontWeight = FontWeights.SemiBold,
                        Margin = new Thickness(0, 2, 0, 2)
                    });
                }
                stack.Children.Add(new Border
                {
                    Background = UiTheme.BgCard,
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(12),
                    Margin = new Thickness(0, 0, 0, 14),
                    Child = gStack
                });
            }

            _holdTickerText = new TextBlock
            {
                Foreground = UiTheme.TextPrimary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8)
            };
            stack.Children.Add(_holdTickerText);

            _earlyReleaseText = new TextBlock
            {
                Foreground = UiTheme.Red,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10),
                Visibility = Visibility.Collapsed
            };
            stack.Children.Add(_earlyReleaseText);

            // Hold bar
            _holdTrack = new Border
            {
                Height = 68,
                CornerRadius = new CornerRadius(12),
                Background = UiTheme.RedSoft,
                ClipToBounds = true,
                Cursor = Cursors.Hand
            };
            Grid holdGrid = new Grid();
            _holdProgressFill = new Border
            {
                Background = UiTheme.Red,
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 0,
                CornerRadius = new CornerRadius(12)
            };
            _holdLabelText = new TextBlock
            {
                Text = "PRESS AND HOLD FOR 15 SECONDS",
                Foreground = UiTheme.TextPrimary,
                FontFamily = UiTheme.MonoFont,
                FontSize = 14,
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
                Margin = new Thickness(0, 8, 0, 0)
            };
            _holdChoicePanel.Children.Add(new TextBlock
            {
                Text = "Fine. You survived all 5 stages. Choose how much damage you want to do:",
                Foreground = UiTheme.TextSecondary,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 13,
                Margin = new Thickness(0, 0, 0, 12)
            });

            Grid btnGrid = new Grid();
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Button passBtn = UiTheme.CreatePillButton(
                "15-Minute Pass\n(Auto-relocks in 15 min)",
                UiTheme.Orange,
                new SolidColorBrush(Color.FromRgb(217, 119, 6)),
                UiTheme.BgDeep,
                null,
                13,
                FontWeights.Bold,
                new Thickness(12, 12, 12, 12),
                10
            );
            passBtn.Click += (s, e) => PerformUnblock(15 * 60);
            Grid.SetColumn(passBtn, 0);
            btnGrid.Children.Add(passBtn);

            Button fullBtn = UiTheme.CreatePillButton(
                "Full Unblock\n(Coward mode — manual relock)",
                UiTheme.RedSoft,
                new SolidColorBrush(Color.FromArgb(75, 239, 68, 68)),
                UiTheme.Red,
                UiTheme.Red,
                13,
                FontWeights.Bold,
                new Thickness(12, 12, 12, 12),
                10
            );
            fullBtn.Click += (s, e) => PerformUnblock(null);
            Grid.SetColumn(fullBtn, 2);
            btnGrid.Children.Add(fullBtn);
            _holdChoicePanel.Children.Add(btnGrid);

            _unblockErrorText = new TextBlock
            {
                Foreground = UiTheme.Red,
                FontFamily = UiTheme.PrimaryFont,
                FontSize = 12,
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
                    ? string.Format("Let go at {0:F1}s! Almost showed self-control. Back to zero.", _holdElapsed)
                    : string.Format("Switched windows at {0:F1}s! Eyes on the shame button. Back to zero.", _holdElapsed);
                _holdElapsed = 0;
                _isHolding = false;
                UpdateStage5Ui();
            }
        }

        private void UpdateStage5Ui()
        {
            if (_stage != 5 || _holdTickerText == null) return;

            string ticker = "Hold the button for 15 unbroken seconds while staring at your unfinished goals.";
            foreach (string entry in Roasts.HoldTickerThresholds)
            {
                int sep = entry.IndexOf('|');
                double threshold;
                if (sep > 0 && double.TryParse(entry.Substring(0, sep), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out threshold))
                {
                    if (_holdElapsed >= threshold)
                    {
                        ticker = entry.Substring(sep + 1);
                    }
                }
            }
            _holdTickerText.Text = ticker;
            _holdTickerText.Foreground = _holdCompleted ? UiTheme.Orange : UiTheme.TextPrimary;

            if (!string.IsNullOrEmpty(_earlyReleaseNote))
            {
                _earlyReleaseText.Text = _earlyReleaseNote;
                _earlyReleaseText.Visibility = Visibility.Visible;
            }
            else
            {
                _earlyReleaseText.Visibility = Visibility.Collapsed;
            }

            if (!_holdCompleted)
            {
                _holdTrack.Visibility = Visibility.Visible;
                _holdChoicePanel.Visibility = Visibility.Collapsed;
                double w = _holdTrack.ActualWidth > 50 ? _holdTrack.ActualWidth : 580;
                double pct = Math.Min(1.0, _holdElapsed / HoldTargetSeconds);
                _holdProgressFill.Width = w * pct;
                _holdLabelText.Text = _isHolding
                    ? string.Format("HOLDING... {0:F1}s / {1:F0}s (don't let go)", _holdElapsed, HoldTargetSeconds)
                    : "PRESS AND HOLD FOR 15 SECONDS";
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
                else _unblockErrorText.Text = err ?? "Failed to unblock.";
            });
        }
    }
}
