using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows;
using BirdcageCore;
using Forms = System.Windows.Forms;

namespace BirdcageApp
{
    public static class Program
    {
        private static Mutex _singleInstanceMutex;
        private static bool _allowExit;
        private static AppController _controller;
        private static TrayPopoverWindow _popover;
        private static UnblockGauntletWindow _gauntlet;
        private static Forms.NotifyIcon _trayIcon;
        private static Icon _cagedIcon;
        private static Icon _openIcon;
        private static Icon _passIcon;
        private static Application _wpfApp;

        [STAThread]
        public static int Main(string[] args)
        {
            if (args != null && args.Length >= 2 && args[0] == "--hosts-action")
            {
                return RunElevatedHostsAction(args);
            }

            bool createdNew;
            _singleInstanceMutex = new Mutex(true, "Local\\Birdcage_Windows_SingleInstance", out createdNew);
            if (!createdNew)
            {
                Forms.MessageBox.Show(
                    "Birdcage is already running in your Windows system tray (bottom-right ^ arrow).",
                    "Birdcage",
                    Forms.MessageBoxButtons.OK,
                    Forms.MessageBoxIcon.Information
                );
                return 0;
            }

            try
            {
                RunWpfTrayApp();
                return 0;
            }
            finally
            {
                if (_singleInstanceMutex != null)
                {
                    try { _singleInstanceMutex.ReleaseMutex(); } catch { }
                    _singleInstanceMutex.Dispose();
                }
            }
        }

        private static int RunElevatedHostsAction(string[] args)
        {
            string action = args[1].ToLowerInvariant();
            string listFile = args.Length >= 3 ? args[2] : null;
            HostsBlocker blocker = new HostsBlocker();

            if (action == "block")
            {
                string[] hosts = (!string.IsNullOrEmpty(listFile) && File.Exists(listFile))
                    ? File.ReadAllLines(listFile)
                    : new string[0];
                HostsBlockerResult res = blocker.ApplyDirect(true, hosts);
                return res.Success ? 0 : 1;
            }
            if (action == "unblock")
            {
                HostsBlockerResult res = blocker.ApplyDirect(false, null);
                return res.Success ? 0 : 1;
            }
            return 2;
        }

        private static void RunWpfTrayApp()
        {
            _wpfApp = new Application
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown
            };

            _controller = new AppController(_wpfApp.Dispatcher);
            _popover = new TrayPopoverWindow(_controller);

            _cagedIcon = TrayIconFactory.CreateBirdIcon(true, false);
            _openIcon = TrayIconFactory.CreateBirdIcon(false, false);
            _passIcon = TrayIconFactory.CreateBirdIcon(false, true);

            _trayIcon = new Forms.NotifyIcon
            {
                Visible = true,
                Icon = _openIcon,
                Text = "Birdcage"
            };

            _trayIcon.MouseClick += (s, e) =>
            {
                if (e.Button == Forms.MouseButtons.Left)
                {
                    _wpfApp.Dispatcher.BeginInvoke((Action)(() =>
                    {
                        if (_popover.IsVisible) _popover.Hide();
                        else _popover.ShowNearTray();
                    }));
                }
            };

            _trayIcon.ContextMenuStrip = BuildTrayContextMenu();

            _controller.StateChanged += () => _wpfApp.Dispatcher.BeginInvoke((Action)UpdateTrayAppearance);
            _controller.OpenGauntletRequested += () => _wpfApp.Dispatcher.BeginInvoke((Action)OpenGauntletWindow);
            _controller.CloseGauntletRequested += () => _wpfApp.Dispatcher.BeginInvoke((Action)CloseGauntletWindow);
            _controller.ShutdownRequested += () => _wpfApp.Dispatcher.BeginInvoke((Action)AllowExitAndShutdown);
            _controller.AppArrested += evt => _wpfApp.Dispatcher.BeginInvoke((Action)(() =>
            {
                if (_controller.Store.PlaySoundOnArrest)
                {
                    System.Media.SystemSounds.Exclamation.Play();
                }
                SmackdownWindow sw = new SmackdownWindow(evt, _controller.Store.UnfinishedGoals);
                sw.Show();
            }));

            UpdateTrayAppearance();

            // Show popover on first launch so user immediately sees Birdcage!
            _wpfApp.Dispatcher.BeginInvoke((Action)(() => _popover.ShowNearTray()));
            _wpfApp.Run();

            Cleanup();
        }

        private static Forms.ContextMenuStrip BuildTrayContextMenu()
        {
            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();

            Forms.ToolStripMenuItem openItem = new Forms.ToolStripMenuItem("Open Birdcage Control Panel");
            openItem.Click += (s, e) => _wpfApp.Dispatcher.BeginInvoke((Action)(() => _popover.ShowNearTray()));
            menu.Items.Add(openItem);

            Forms.ToolStripMenuItem toggleLockItem = new Forms.ToolStripMenuItem("Lock Everything Now");
            toggleLockItem.Click += (s, e) => _wpfApp.Dispatcher.BeginInvoke((Action)(() =>
            {
                if (_controller.IsBlocked) OpenGauntletWindow();
                else _controller.BlockNow();
            }));
            menu.Items.Add(toggleLockItem);

            Forms.ToolStripMenuItem masterOffItem = new Forms.ToolStripMenuItem("⚡ Master Switch: Turn Off Completely (No Steps)");
            masterOffItem.Click += (s, e) => _wpfApp.Dispatcher.BeginInvoke((Action)(() => _controller.MasterSwitchOff()));
            menu.Items.Add(masterOffItem);

            menu.Items.Add(new Forms.ToolStripSeparator());

            Forms.ToolStripMenuItem focusPageItem = new Forms.ToolStripMenuItem("Open Focus Page");
            focusPageItem.Click += (s, e) => _wpfApp.Dispatcher.BeginInvoke((Action)(() => _controller.OpenBlockedPreview()));
            menu.Items.Add(focusPageItem);

            Forms.ToolStripMenuItem quitItem = new Forms.ToolStripMenuItem("Quit Birdcage");
            quitItem.Click += (s, e) => _wpfApp.Dispatcher.BeginInvoke((Action)(() =>
            {
                if (_controller.IsBlocked)
                {
                    System.Media.SystemSounds.Beep.Play();
                    _controller.SetBanner(BannerKind.Warning, "Quit locked while caged! Pull the ⚡ Master Switch Off first if you want out.");
                    _popover.ShowNearTray();
                }
                else
                {
                    AllowExitAndShutdown();
                }
            }));
            menu.Items.Add(quitItem);

            menu.Opening += (s, e) =>
            {
                toggleLockItem.Text = _controller.IsBlocked ? "Unblock (Walk of Shame)..." : "Lock Everything Now";
                masterOffItem.Visible = _controller.IsBlocked || _controller.RelockRemainingSeconds.HasValue;
                quitItem.Text = _controller.IsBlocked ? "Quit (Locked — use Master Off)" : "Quit Birdcage";
            };

            return menu;
        }

        private static void UpdateTrayAppearance()
        {
            if (_trayIcon == null || _controller == null) return;
            bool blocked = _controller.IsBlocked;
            double? rem = _controller.RelockRemainingSeconds;
            bool passActive = !blocked && rem.HasValue && rem.Value > 0;

            _trayIcon.Icon = blocked ? _cagedIcon : (passActive ? _passIcon : _openIcon);

            string tip;
            if (blocked)
            {
                double? cageRem = _controller.CageLockRemainingSeconds;
                if (cageRem.HasValue)
                {
                    tip = string.Format("Birdcage — CAGED ({0} left)", DurationFormatter.Short(cageRem.Value));
                }
                else
                {
                    tip = string.Format("Birdcage — CAGED ({0})", DurationFormatter.Short(_controller.Store.CurrentSessionDuration(null)));
                }
            }
            else if (passActive)
            {
                tip = string.Format("Birdcage — Pass ({0} left)", DurationFormatter.Countdown(rem.Value));
            }
            else
            {
                tip = "Birdcage — Disarmed (Click to Lock)";
            }

            // NotifyIcon.Text max length is 63 chars on older WinForms versions
            _trayIcon.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
        }

        private static void OpenGauntletWindow()
        {
            if (_gauntlet != null && _gauntlet.IsVisible)
            {
                _gauntlet.Activate();
                return;
            }
            _controller.RecordGauntletStarted();
            _gauntlet = new UnblockGauntletWindow(_controller);
            _gauntlet.Closed += (s, e) => _gauntlet = null;
            _gauntlet.Show();
            _gauntlet.Activate();
        }

        private static void CloseGauntletWindow()
        {
            if (_gauntlet != null)
            {
                try { _gauntlet.Close(); } catch { }
                _gauntlet = null;
            }
        }

        public static void AllowExitAndShutdown()
        {
            _allowExit = true;
            if (_wpfApp != null)
            {
                _wpfApp.Shutdown();
            }
        }

        private static void Cleanup()
        {
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            if (_cagedIcon != null) _cagedIcon.Dispose();
            if (_openIcon != null) _openIcon.Dispose();
            if (_passIcon != null) _passIcon.Dispose();
            if (_controller != null) _controller.Dispose();
            if (_allowExit) { }
        }
    }
}

