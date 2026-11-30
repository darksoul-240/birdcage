using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace BirdcageCore
{
    public class AppArrestEvent
    {
        public string Pattern { get; set; }
        public string DisplayName { get; set; }
        public string ProcessName { get; set; }
        public int KilledCount { get; set; }
    }

    public class RunningAppOption
    {
        public string ProcessName { get; set; }
        public string WindowTitle { get; set; }

        public string Label
        {
            get
            {
                if (string.IsNullOrWhiteSpace(WindowTitle))
                {
                    return ProcessName + ".exe";
                }
                string shortTitle = WindowTitle.Length > 34 ? WindowTitle.Substring(0, 34) + "..." : WindowTitle;
                return string.Format("{0}.exe — {1}", ProcessName, shortTitle);
            }
        }
    }

    public class AppWatchdog : IDisposable
    {
        private readonly object _sync = new object();
        private readonly Dictionary<string, DateTime> _arrestAlertCooldowns = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        private Thread _workerThread;
        private volatile bool _running;
        private volatile bool _isSweeping;

        private Func<List<CageTarget>> _targetsProvider;
        private Action<AppArrestEvent> _onAppArrested;

        public void Start(
            Func<List<CageTarget>> targetsProvider,
            Action<AppArrestEvent> onAppArrested)
        {
            Stop();
            _targetsProvider = targetsProvider;
            _onAppArrested = onAppArrested;
            _running = true;

            _workerThread = new Thread(WorkerLoop);
            _workerThread.IsBackground = true;
            _workerThread.Name = "Birdcage.AppWatchdog";
            _workerThread.Start();
        }

        public void Stop()
        {
            _running = false;
            Thread t = _workerThread;
            _workerThread = null;
            if (t != null && t.IsAlive && Thread.CurrentThread != t)
            {
                t.Join(1000);
            }
        }

        public void Dispose()
        {
            Stop();
        }

        private void WorkerLoop()
        {
            while (_running)
            {
                try
                {
                    SweepOnce();
                }
                catch
                {
                }

                for (int i = 0; i < 6 && _running; i++)
                {
                    Thread.Sleep(100);
                }
            }
        }

        public List<AppArrestEvent> SweepOnce()
        {
            List<AppArrestEvent> events = new List<AppArrestEvent>();
            if (_isSweeping) return events;
            _isSweeping = true;

            try
            {
                List<CageTarget> allTargets = _targetsProvider != null ? _targetsProvider() : new List<CageTarget>();
                List<CageTarget> appTargets = new List<CageTarget>();
                foreach (CageTarget t in allTargets)
                {
                    if (t != null && t.Enabled && t.Kind == TargetKind.Application)
                    {
                        appTargets.Add(t);
                    }
                }

                if (appTargets.Count == 0)
                {
                    return events;
                }

                int selfPid = Process.GetCurrentProcess().Id;
                Dictionary<string, AppArrestEvent> killedThisSweep = new Dictionary<string, AppArrestEvent>(StringComparer.OrdinalIgnoreCase);

                Process[] processes = Process.GetProcesses();
                foreach (Process proc in processes)
                {
                    try
                    {
                        if (proc.Id == selfPid) continue;
                        string procName = proc.ProcessName ?? "";
                        if (string.IsNullOrEmpty(procName) || StateStore.ProtectedProcessNames.Contains(procName))
                        {
                            continue;
                        }

                        string title = "";
                        try { title = proc.MainWindowTitle ?? ""; } catch { }

                        CageTarget matched = MatchProcess(procName, title, appTargets);
                        if (matched == null)
                        {
                            continue;
                        }

                        bool killed = false;
                        try
                        {
                            proc.Kill();
                            killed = true;
                        }
                        catch
                        {
                        }

                        if (killed)
                        {
                            AppArrestEvent evt;
                            if (!killedThisSweep.TryGetValue(matched.Pattern, out evt))
                            {
                                evt = new AppArrestEvent
                                {
                                    Pattern = matched.Pattern,
                                    DisplayName = matched.DisplayName,
                                    ProcessName = procName,
                                    KilledCount = 0
                                };
                                killedThisSweep[matched.Pattern] = evt;
                            }
                            evt.KilledCount += 1;
                        }
                    }
                    catch
                    {
                    }
                    finally
                    {
                        proc.Dispose();
                    }
                }

                foreach (AppArrestEvent evt in killedThisSweep.Values)
                {
                    events.Add(evt);
                    if (ShouldEmitAlert(evt.Pattern) && _onAppArrested != null)
                    {
                        _onAppArrested(evt);
                    }
                }

                return events;
            }
            finally
            {
                _isSweeping = false;
            }
        }

        public static CageTarget MatchProcess(string processName, string windowTitle, IEnumerable<CageTarget> appTargets)
        {
            if (string.IsNullOrWhiteSpace(processName) || appTargets == null)
            {
                return null;
            }

            if (StateStore.ProtectedProcessNames.Contains(processName))
            {
                return null;
            }

            foreach (CageTarget t in appTargets)
            {
                if (t == null || !t.Enabled || t.Kind != TargetKind.Application)
                {
                    continue;
                }

                string pattern = (t.Pattern ?? "").Trim();
                if (string.IsNullOrEmpty(pattern)) continue;

                // Optional explicit window-title match: "title:YouTube"
                if (pattern.StartsWith("title:", StringComparison.OrdinalIgnoreCase))
                {
                    string kw = pattern.Substring(6).Trim();
                    if (!string.IsNullOrEmpty(kw) &&
                        !string.IsNullOrEmpty(windowTitle) &&
                        windowTitle.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return t;
                    }
                    continue;
                }

                string norm = StateStore.NormalizeAppPattern(pattern);
                if (string.IsNullOrEmpty(norm)) continue;

                if (string.Equals(processName, norm, StringComparison.OrdinalIgnoreCase))
                {
                    return t;
                }

                // Helpful aliases for multi-executable desktop apps
                if (IsAliasMatch(norm, processName))
                {
                    return t;
                }
            }

            return null;
        }

        private static bool IsAliasMatch(string normTarget, string actualProcessName)
        {
            string p = actualProcessName.ToLowerInvariant();
            if (normTarget == "discord")
            {
                return p == "discordptb" || p == "discordcanary" || p == "discorddevelopment";
            }
            if (normTarget == "valorant" || normTarget == "riot")
            {
                return p == "valorant" || p == "valorant-win64-shipping" || p == "riotclientservices" || p == "riotclientux";
            }
            if (normTarget == "league" || normTarget == "leagueoflegends")
            {
                return p == "leagueclient" || p == "leagueclientux" || p == "league of legends";
            }
            if (normTarget == "steam")
            {
                return p == "steam" || p == "steamwebhelper";
            }
            if (normTarget == "epicgameslauncher" || normTarget == "epic")
            {
                return p == "epicgameslauncher" || p == "epicwebhelper";
            }
            if (normTarget == "whatsapp")
            {
                return p == "whatsapp" || p == "whatsapp.root";
            }
            return false;
        }

        private bool ShouldEmitAlert(string pattern)
        {
            lock (_sync)
            {
                DateTime until;
                if (_arrestAlertCooldowns.TryGetValue(pattern, out until))
                {
                    if (DateTime.UtcNow < until) return false;
                }
                _arrestAlertCooldowns[pattern] = DateTime.UtcNow.AddSeconds(2.5);
                return true;
            }
        }

        public static List<RunningAppOption> GetRunningUserApps()
        {
            Dictionary<string, RunningAppOption> seen = new Dictionary<string, RunningAppOption>(StringComparer.OrdinalIgnoreCase);
            int selfPid = Process.GetCurrentProcess().Id;

            Process[] procs = Process.GetProcesses();
            foreach (Process p in procs)
            {
                try
                {
                    if (p.Id == selfPid) continue;
                    string name = p.ProcessName ?? "";
                    if (string.IsNullOrEmpty(name) || StateStore.ProtectedProcessNames.Contains(name)) continue;
                    if (p.MainWindowHandle == IntPtr.Zero) continue;
                    string title = "";
                    try { title = p.MainWindowTitle ?? ""; } catch { }
                    if (string.IsNullOrWhiteSpace(title)) continue;

                    if (!seen.ContainsKey(name))
                    {
                        seen[name] = new RunningAppOption
                        {
                            ProcessName = name,
                            WindowTitle = title
                        };
                    }
                }
                catch
                {
                }
                finally
                {
                    p.Dispose();
                }
            }

            List<RunningAppOption> result = seen.Values.ToList();
            result.Sort((a, b) => string.Compare(a.ProcessName, b.ProcessName, StringComparison.OrdinalIgnoreCase));
            return result;
        }
    }
}

