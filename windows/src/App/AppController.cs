using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using BirdcageCore;

namespace BirdcageApp
{
    public enum BannerKind
    {
        Info,
        Success,
        Warning,
        Error
    }

    public class StatusBanner
    {
        public BannerKind Kind { get; set; }
        public string Text { get; set; }
    }

    public class AppController : IDisposable
    {
        public StateStore Store { get; private set; }
        public HostsBlocker HostsBlocker { get; private set; }
        private readonly BrowserWatchdog _browserWatchdog;
        private readonly AppWatchdog _appWatchdog;
        private readonly BlockedPageServer _pageServer;
        private readonly DispatcherTimer _tickTimer;
        private readonly Dispatcher _dispatcher;

        public bool IsBlocked { get; private set; }
        public bool IsBusy { get; private set; }
        public bool IsAdmin { get; private set; }
        public bool IsAutoElevateInstalled { get; private set; }
        public StatusBanner Banner { get; private set; }

        public event Action StateChanged;
        public event Action OpenGauntletRequested;
        public event Action CloseGauntletRequested;
        public event Action ShutdownRequested;
        public event Action<AppArrestEvent> AppArrested;

        public string BlockedPageUrl
        {
            get
            {
                return _pageServer != null ? _pageServer.BlockedBaseUrl : "http://127.0.0.1:48912/blocked";
            }
        }

        public double? RelockRemainingSeconds
        {
            get
            {
                if (IsBlocked) return null;
                DateTime? relockAt = Store.RelockAtUtc;
                if (!relockAt.HasValue) return null;
                double rem = (relockAt.Value - DateTime.UtcNow).TotalSeconds;
                return rem > 0 ? rem : 0;
            }
        }

        public double? CageLockRemainingSeconds
        {
            get
            {
                if (!IsBlocked) return null;
                DateTime? unlockAt = Store.CageUnlockAtUtc;
                if (!unlockAt.HasValue) return null;
                double rem = (unlockAt.Value - DateTime.UtcNow).TotalSeconds;
                return rem > 0 ? rem : 0;
            }
        }

        public AppController(Dispatcher dispatcher)
        {
            _dispatcher = dispatcher;
            Store = new StateStore();
            HostsBlocker = new HostsBlocker();
            _browserWatchdog = new BrowserWatchdog();
            _appWatchdog = new AppWatchdog();

            IsAdmin = HostsBlocker.IsAdministrator();
            IsAutoElevateInstalled = HostsBlocker.IsAutoElevateTaskInstalled();

            // Resume caged state if either state.json says IsCaged OR hosts block is active on disk.
            IsBlocked = Store.IsCaged || HostsBlocker.IsCurrentlyBlocked();

            _pageServer = new BlockedPageServer(
                () => Store.Snapshot(IsBlocked),
                goalId =>
                {
                    _dispatcher.BeginInvoke((Action)(() =>
                    {
                        Store.ToggleGoal(goalId);
                        NotifyChanged();
                    }));
                }
            );
            try
            {
                _pageServer.Start(48912);
            }
            catch
            {
                Banner = new StatusBanner
                {
                    Kind = BannerKind.Warning,
                    Text = "Local focus page server failed to bind port 48912."
                };
            }

            if (IsBlocked)
            {
                Store.EnsureBlockStartedOnResume();
                StartWatchdogs();
            }

            _tickTimer = new DispatcherTimer(DispatcherPriority.Normal, _dispatcher);
            _tickTimer.Interval = TimeSpan.FromSeconds(1);
            _tickTimer.Tick += OnTick;
            _tickTimer.Start();
        }

        public void Dispose()
        {
            _tickTimer.Stop();
            _browserWatchdog.Dispose();
            _appWatchdog.Dispose();
            _pageServer.Dispose();
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (IsBlocked)
            {
                DateTime? unlockAt = Store.CageUnlockAtUtc;
                if (unlockAt.HasValue && DateTime.UtcNow >= unlockAt.Value)
                {
                    AutoUnlockExpired();
                    return;
                }
            }
            else
            {
                DateTime? relockAt = Store.RelockAtUtc;
                if (relockAt.HasValue && DateTime.UtcNow >= relockAt.Value)
                {
                    Store.ClearRelockTimer();
                    BlockNow();
                    return;
                }
            }
            NotifyChanged();
        }

        public void ClearBanner()
        {
            Banner = null;
            NotifyChanged();
        }

        public void SetBanner(BannerKind kind, string text)
        {
            Banner = new StatusBanner { Kind = kind, Text = text };
            NotifyChanged();
        }

        public void BlockNow()
        {
            int mins = Store.LastLockDurationMinutes;
            double? durationSeconds = mins > 0 ? (double?)(mins * 60.0) : null;
            BlockNow(durationSeconds);
        }

        public void BlockNow(double? lockDurationSeconds)
        {
            if (IsBusy) return;
            List<CageTarget> enabled = Store.GetEnabledTargets();
            if (enabled.Count == 0)
            {
                SetBanner(BannerKind.Warning, "Add at least one website or app to lock first!");
                return;
            }

            IsBusy = true;
            Banner = null;
            NotifyChanged();

            List<string> hosts = URLMatcher.ExpandHostsForBlocking(enabled);
            ThreadPool.QueueUserWorkItem(_ =>
            {
                HostsBlockerResult res = new HostsBlockerResult { Success = true, Message = "" };
                if (hosts.Count > 0)
                {
                    res = HostsBlocker.ApplyBlock(hosts);
                }
                else
                {
                    HostsBlocker.RemoveBlock();
                }

                _dispatcher.BeginInvoke((Action)(() =>
                {
                    IsBusy = false;
                    IsBlocked = true;
                    Store.RecordBlockStarted(lockDurationSeconds, null);
                    StartWatchdogs();
                    TriggerImmediateSweeps();

                    if (res.Success)
                    {
                        string timerNote = (lockDurationSeconds.HasValue && lockDurationSeconds.Value > 0)
                            ? string.Format(" for {0}", DurationFormatter.Short(lockDurationSeconds.Value))
                            : "";
                        Banner = new StatusBanner
                        {
                            Kind = BannerKind.Success,
                            Text = string.Format("Cage SLAMMED SHUT{0} ({1} active rule{2}). Go crush your goals.",
                                timerNote, enabled.Count, enabled.Count == 1 ? "" : "s")
                        };
                    }
                    else
                    {
                        Banner = new StatusBanner
                        {
                            Kind = BannerKind.Warning,
                            Text = "Active Watchdogs LOCKED (" + res.Message + ")"
                        };
                    }
                    NotifyChanged();
                }));
            });
        }

        private void AutoUnlockExpired()
        {
            if (IsBusy) return;
            IsBusy = true;
            NotifyChanged();

            if (CloseGauntletRequested != null)
            {
                CloseGauntletRequested();
            }

            ThreadPool.QueueUserWorkItem(_ =>
            {
                HostsBlockerResult res = HostsBlocker.RemoveBlock();
                _dispatcher.BeginInvoke((Action)(() =>
                {
                    IsBusy = false;
                    IsBlocked = false;
                    StopWatchdogs();
                    Store.RecordUnblockCompleted(null, false, null);

                    if (!res.Success && HostsBlocker.IsCurrentlyBlocked())
                    {
                        Banner = new StatusBanner
                        {
                            Kind = BannerKind.Warning,
                            Text = "Focus timer complete! Watchdogs released, but UAC was cancelled so hosts entries remain."
                        };
                    }
                    else
                    {
                        Banner = new StatusBanner
                        {
                            Kind = BannerKind.Success,
                            Text = "Focus timer complete! Cage released automatically. Set a new lockdown when ready."
                        };
                    }
                    NotifyChanged();
                }));
            });
        }

        public void CompleteUnblock(double? relockAfterSeconds, Action<bool, string> onFinished)
        {
            if (IsBusy) return;
            IsBusy = true;
            NotifyChanged();

            ThreadPool.QueueUserWorkItem(_ =>
            {
                HostsBlockerResult res = HostsBlocker.RemoveBlock();
                _dispatcher.BeginInvoke((Action)(() =>
                {
                    IsBusy = false;
                    if (!res.Success && !res.CancelledByUser)
                    {
                        if (onFinished != null) onFinished(false, res.Message);
                        NotifyChanged();
                        return;
                    }

                    IsBlocked = false;
                    StopWatchdogs();
                    Store.RecordUnblockCompleted(relockAfterSeconds, false, null);

                    if (relockAfterSeconds.HasValue)
                    {
                        int mins = (int)(relockAfterSeconds.Value / 60);
                        Banner = new StatusBanner
                        {
                            Kind = BannerKind.Warning,
                            Text = string.Format("Unblocked for {0} minutes. Cage slams shut automatically.", mins)
                        };
                    }
                    else
                    {
                        Banner = new StatusBanner
                        {
                            Kind = BannerKind.Warning,
                            Text = Roasts.Random(Roasts.PartingShots)
                        };
                    }

                    NotifyChanged();
                    if (onFinished != null) onFinished(true, null);
                }));
            });
        }

        /// <summary>
        /// Master Off Switch: Instantly disarms the entire blocker with ZERO humiliating steps.
        /// </summary>
        public void MasterSwitchOff()
        {
            if (IsBusy) return;
            IsBusy = true;
            NotifyChanged();

            if (CloseGauntletRequested != null)
            {
                CloseGauntletRequested();
            }

            ThreadPool.QueueUserWorkItem(_ =>
            {
                HostsBlockerResult res = HostsBlocker.RemoveBlock();
                _dispatcher.BeginInvoke((Action)(() =>
                {
                    IsBusy = false;
                    IsBlocked = false;
                    StopWatchdogs();
                    Store.ClearRelockTimer();
                    Store.ClearCageUnlockTimer();
                    Store.RecordUnblockCompleted(null, true, null);

                    if (!res.Success && HostsBlocker.IsCurrentlyBlocked())
                    {
                        Banner = new StatusBanner
                        {
                            Kind = BannerKind.Warning,
                            Text = "Master Off disarmed watchdogs, but UAC was cancelled so hosts file still has entries. Click Master Off again & approve UAC to clear hosts and exit."
                        };
                        NotifyChanged();
                        return;
                    }

                    NotifyChanged();
                    if (ShutdownRequested != null)
                    {
                        ShutdownRequested();
                    }
                }));
            });
        }

        public void AddWebsiteTarget(string rawInput, string displayName)
        {
            TargetAddResult res = Store.AddWebsite(rawInput, displayName);
            if (!res.Added)
            {
                SetBanner(BannerKind.Warning, res.Message);
                return;
            }

            if (IsBlocked)
            {
                SyncDynamicHostsBlock();
                TriggerImmediateSweeps();
                SetBanner(BannerKind.Success, res.Message + " Dynamically locked IMMEDIATELY!");
            }
            else
            {
                SetBanner(BannerKind.Info, res.Message);
            }
        }

        public void AddApplicationTarget(string rawInput, string displayName)
        {
            TargetAddResult res = Store.AddApplication(rawInput, displayName);
            if (!res.Added)
            {
                SetBanner(BannerKind.Warning, res.Message);
                return;
            }

            if (IsBlocked)
            {
                TriggerImmediateSweeps();
                SetBanner(BannerKind.Success, res.Message + " App Watchdog is now hunting it!");
            }
            else
            {
                SetBanner(BannerKind.Info, res.Message);
            }
        }

        public void ToggleTarget(string id, bool enabled)
        {
            if (!enabled && IsBlocked)
            {
                SetBanner(BannerKind.Warning, "Nice try, escape artist. Unlock via Walk of Shame or Master Off to disable caged items.");
                return;
            }
            if (Store.SetTargetEnabled(id, enabled))
            {
                if (IsBlocked)
                {
                    SyncDynamicHostsBlock();
                    TriggerImmediateSweeps();
                }
                NotifyChanged();
            }
        }

        public void RemoveTarget(string id)
        {
            if (IsBlocked)
            {
                SetBanner(BannerKind.Warning, "Cannot delete caged items while locked! You can ADD more traps anytime, or use Master Off.");
                return;
            }
            if (Store.RemoveTarget(id))
            {
                NotifyChanged();
            }
        }

        private void SyncDynamicHostsBlock()
        {
            List<string> hosts = URLMatcher.ExpandHostsForBlocking(Store.GetEnabledTargets());
            ThreadPool.QueueUserWorkItem(_ =>
            {
                if (HostsBlocker.IsAdministrator())
                {
                    if (hosts.Count > 0) HostsBlocker.ApplyBlock(hosts);
                    else HostsBlocker.RemoveBlock();
                }
                else
                {
                    // If non-admin and hosts block is currently applied, update via UAC;
                    // otherwise BrowserWatchdog enforces the new site dynamically right away!
                    if (HostsBlocker.IsCurrentlyBlocked() && hosts.Count > 0)
                    {
                        HostsBlocker.ApplyBlock(hosts);
                    }
                }
            });
        }

        public void InstallAutoElevateTask()
        {
            if (IsBusy) return;
            IsBusy = true;
            NotifyChanged();

            string exePath = Process.GetCurrentProcess().MainModule.FileName;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                HostsBlockerResult res = HostsBlocker.InstallAutoElevateTask(exePath);
                _dispatcher.BeginInvoke((Action)(() =>
                {
                    IsBusy = false;
                    IsAutoElevateInstalled = HostsBlocker.IsAutoElevateTaskInstalled();
                    SetBanner(res.Success ? BannerKind.Success : BannerKind.Warning, res.Message);
                }));
            });
        }

        public void RelaunchAsAdmin()
        {
            if (IsBlocked)
            {
                SetBanner(BannerKind.Warning, "Use Master Off before relaunching, or wait until unblocked.");
                return;
            }
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = "--relaunch",
                    UseShellExecute = true,
                    Verb = "runas"
                };
                Process.Start(psi);
                Application.Current.Shutdown();
            }
            catch (Exception ex)
            {
                SetBanner(BannerKind.Warning, "Admin relaunch cancelled: " + ex.Message);
            }
        }

        public void RequestOpenGauntlet()
        {
            if (OpenGauntletRequested != null) OpenGauntletRequested();
        }

        public void RecordGauntletStarted()
        {
            Store.RecordUnblockAttemptStarted(null);
            NotifyChanged();
        }

        public void RecordGauntletAbandoned()
        {
            Store.RecordUnblockAttemptAbandoned(null);
            SetBanner(BannerKind.Success, Roasts.Random(Roasts.BailoutPraise));
        }

        public void OpenBlockedPreview()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = BlockedPageUrl,
                    UseShellExecute = true
                });
            }
            catch
            {
            }
        }

        private void StartWatchdogs()
        {
            _browserWatchdog.Start(
                () => Store.GetEnabledTargets(),
                caught => _pageServer != null ? _pageServer.BuildBlockedUrl(caught) : BlockedPageUrl,
                res =>
                {
                    if (res.RedirectedCount > 0)
                    {
                        _dispatcher.BeginInvoke((Action)(() =>
                        {
                            Store.RecordPeekBlocked(res.RedirectedCount, null);
                            NotifyChanged();
                        }));
                    }
                }
            );

            _appWatchdog.Start(
                () => Store.GetEnabledTargets(),
                evt =>
                {
                    _dispatcher.BeginInvoke((Action)(() =>
                    {
                        Store.RecordAppArrested(1, null);
                        if (AppArrested != null) AppArrested(evt);
                        NotifyChanged();
                    }));
                }
            );
        }

        private void StopWatchdogs()
        {
            _browserWatchdog.Stop();
            _appWatchdog.Stop();
        }

        private void TriggerImmediateSweeps()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { _appWatchdog.SweepOnce(); } catch { }
                try { _browserWatchdog.SweepOnce(); } catch { }
            });
        }

        public void NotifyChanged()
        {
            if (StateChanged != null) StateChanged();
        }
    }
}

