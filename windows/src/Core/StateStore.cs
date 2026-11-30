using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace BirdcageCore
{
    public class TargetAddResult
    {
        public bool Added { get; set; }
        public string Message { get; set; }
        public CageTarget Target { get; set; }
    }

    public class StateStore
    {
        private readonly object _sync = new object();
        private readonly string _filePath;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private PersistedState _state;

        public event Action StateChanged;

        public static string DefaultFilePath
        {
            get
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return Path.Combine(localAppData, "Birdcage", "state.json");
            }
        }

        public static readonly HashSet<string> ProtectedProcessNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "system",
            "idle",
            "smss",
            "csrss",
            "wininit",
            "services",
            "lsass",
            "svchost",
            "winlogon",
            "dwm",
            "explorer",
            "fontdrvhost",
            "sihost",
            "taskhostw",
            "ctfmon",
            "conhost",
            "runtimebroker",
            "searchhost",
            "shellexperiencehost",
            "startmenuexperiencehost",
            "taskmgr",
            "audiodg",
            "registry",
            "memory compression",
            "birdcage",
            "birdcagetests"
        };

        public StateStore(string filePath)
        {
            _filePath = string.IsNullOrEmpty(filePath) ? DefaultFilePath : filePath;
            _state = Load(_filePath);
            if (_state == null)
            {
                _state = CreateDefaultState();
                SaveLocked();
            }
            EnsureCollectionsLocked();
        }

        public StateStore() : this(DefaultFilePath)
        {
        }

        private static PersistedState CreateDefaultState()
        {
            PersistedState st = new PersistedState();
            st.Targets.Add(new CageTarget(TargetKind.Website, "x.com", "X / Twitter (x.com)", true));
            return st;
        }

        private void EnsureCollectionsLocked()
        {
            if (_state.Goals == null) _state.Goals = new List<DailyGoal>();
            if (_state.Targets == null) _state.Targets = new List<CageTarget>();
            if (_state.DailyStats == null) _state.DailyStats = new Dictionary<string, DailyStats>();
        }

        public string TodayKey(DateTime? dateOverride)
        {
            DateTime dt = dateOverride.HasValue ? dateOverride.Value : DateTime.Now;
            return dt.ToString("yyyy-MM-dd");
        }

        public PersistedState GetStateCopy()
        {
            lock (_sync)
            {
                string raw = _json.Serialize(_state);
                return _json.Deserialize<PersistedState>(raw);
            }
        }

        public bool IsCaged
        {
            get
            {
                lock (_sync)
                {
                    return _state.IsCaged;
                }
            }
        }

        public bool PlaySoundOnArrest
        {
            get
            {
                lock (_sync)
                {
                    return _state.PlaySoundOnArrest;
                }
            }
            set
            {
                lock (_sync)
                {
                    _state.PlaySoundOnArrest = value;
                    SaveLocked();
                }
                NotifyChanged();
            }
        }

        public DateTime? RelockAtUtc
        {
            get
            {
                lock (_sync)
                {
                    return ParseIso(_state.RelockAt);
                }
            }
        }

        public DateTime? CageUnlockAtUtc
        {
            get
            {
                lock (_sync)
                {
                    return ParseIso(_state.CageUnlockAt);
                }
            }
        }

        public int LastLockDurationMinutes
        {
            get
            {
                lock (_sync)
                {
                    return _state.LastLockDurationMinutes;
                }
            }
            set
            {
                lock (_sync)
                {
                    _state.LastLockDurationMinutes = Math.Max(0, value);
                    SaveLocked();
                }
            }
        }

        public DateTime? BlockedSinceUtc
        {
            get
            {
                lock (_sync)
                {
                    return ParseIso(_state.BlockedSince);
                }
            }
        }

        public DailyStats TodayStats
        {
            get
            {
                lock (_sync)
                {
                    string key = TodayKey(null);
                    DailyStats stats;
                    if (_state.DailyStats.TryGetValue(key, out stats) && stats != null)
                    {
                        return CloneStats(stats);
                    }
                    return new DailyStats();
                }
            }
        }

        public List<DailyGoal> UnfinishedGoals
        {
            get
            {
                lock (_sync)
                {
                    return _state.Goals.Where(g => !g.Done).ToList();
                }
            }
        }

        public List<CageTarget> GetTargets(TargetKind? kindFilter)
        {
            lock (_sync)
            {
                IEnumerable<CageTarget> q = _state.Targets;
                if (kindFilter.HasValue)
                {
                    TargetKind k = kindFilter.Value;
                    q = q.Where(t => t.Kind == k);
                }
                return q.Select(CloneTarget).ToList();
            }
        }

        public List<CageTarget> GetEnabledTargets()
        {
            lock (_sync)
            {
                return _state.Targets.Where(t => t.Enabled).Select(CloneTarget).ToList();
            }
        }

        public StateSnapshot Snapshot(bool isBlocked)
        {
            lock (_sync)
            {
                string key = TodayKey(null);
                DailyStats stats;
                if (!_state.DailyStats.TryGetValue(key, out stats) || stats == null)
                {
                    stats = new DailyStats();
                }
                return new StateSnapshot
                {
                    Goals = _state.Goals.Select(CloneGoal).ToList(),
                    Targets = _state.Targets.Select(CloneTarget).ToList(),
                    Stats = CloneStats(stats),
                    BlockedSince = ParseIso(_state.BlockedSince),
                    IsBlocked = isBlocked
                };
            }
        }

        public void AddGoal(string rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText)) return;
            string trimmed = rawText.Trim();
            lock (_sync)
            {
                _state.Goals.Add(new DailyGoal(trimmed));
                SaveLocked();
            }
            NotifyChanged();
        }

        public void ToggleGoal(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            lock (_sync)
            {
                DailyGoal goal = _state.Goals.FirstOrDefault(g => g.Id == id);
                if (goal == null) return;
                goal.Done = !goal.Done;
                SaveLocked();
            }
            NotifyChanged();
        }

        public void DeleteGoal(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            lock (_sync)
            {
                _state.Goals.RemoveAll(g => g.Id == id);
                SaveLocked();
            }
            NotifyChanged();
        }

        public void ClearCompletedGoals()
        {
            lock (_sync)
            {
                _state.Goals.RemoveAll(g => g.Done);
                SaveLocked();
            }
            NotifyChanged();
        }

        public TargetAddResult AddWebsite(string rawInput, string displayName)
        {
            string norm = URLMatcher.NormalizeWebsiteInput(rawInput);
            if (string.IsNullOrEmpty(norm))
            {
                return new TargetAddResult
                {
                    Added = false,
                    Message = "Enter a valid domain or URL like reddit.com or youtube.com/shorts."
                };
            }

            lock (_sync)
            {
                CageTarget existing = _state.Targets.FirstOrDefault(
                    t => t.Kind == TargetKind.Website && string.Equals(t.Pattern, norm, StringComparison.OrdinalIgnoreCase)
                );
                if (existing != null)
                {
                    if (!existing.Enabled)
                    {
                        existing.Enabled = true;
                        SaveLocked();
                        NotifyChangedAsyncSafe();
                    }
                    return new TargetAddResult
                    {
                        Added = true,
                        Target = CloneTarget(existing),
                        Message = string.Format("{0} is already in your cage (enabled).", norm)
                    };
                }

                string label = string.IsNullOrWhiteSpace(displayName) ? norm : displayName.Trim();
                CageTarget target = new CageTarget(TargetKind.Website, norm, label, true);
                _state.Targets.Add(target);
                SaveLocked();
                NotifyChanged();
                return new TargetAddResult
                {
                    Added = true,
                    Target = CloneTarget(target),
                    Message = string.Format("Added {0} to the cage.", norm)
                };
            }
        }

        public static string NormalizeAppPattern(string rawInput)
        {
            if (string.IsNullOrWhiteSpace(rawInput)) return null;
            string trimmed = rawInput.Trim().Trim('"');
            if (trimmed.StartsWith("title:", StringComparison.OrdinalIgnoreCase))
            {
                string kw = trimmed.Substring(6).Trim();
                if (string.IsNullOrEmpty(kw)) return null;
                return "title:" + kw;
            }
            if (trimmed.Contains("\\") || trimmed.Contains("/"))
            {
                trimmed = Path.GetFileName(trimmed);
            }
            if (trimmed.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                trimmed = trimmed.Substring(0, trimmed.Length - 4);
            }
            trimmed = trimmed.Trim();
            if (string.IsNullOrEmpty(trimmed)) return null;
            return trimmed.ToLowerInvariant();
        }

        public TargetAddResult AddApplication(string rawInput, string displayName)
        {
            string norm = NormalizeAppPattern(rawInput);
            if (string.IsNullOrEmpty(norm))
            {
                return new TargetAddResult
                {
                    Added = false,
                    Message = "Enter an app name, .exe (e.g. discord, steam.exe), or title:Keyword."
                };
            }

            bool isTitleRule = norm.StartsWith("title:", StringComparison.OrdinalIgnoreCase);
            if (!isTitleRule && ProtectedProcessNames.Contains(norm))
            {
                return new TargetAddResult
                {
                    Added = false,
                    Message = norm == "birdcage"
                        ? "Nice try. Caging Birdcage itself violates the laws of thermodynamics."
                        : string.Format("Nice try, genius. Caging '{0}.exe' would break Windows itself.", norm)
                };
            }

            string suffix = isTitleRule ? "" : ".exe";

            lock (_sync)
            {
                CageTarget existing = _state.Targets.FirstOrDefault(
                    t => t.Kind == TargetKind.Application && string.Equals(t.Pattern, norm, StringComparison.OrdinalIgnoreCase)
                );
                if (existing != null)
                {
                    if (!existing.Enabled)
                    {
                        existing.Enabled = true;
                        SaveLocked();
                    }
                    NotifyChanged();
                    return new TargetAddResult
                    {
                        Added = true,
                        Target = CloneTarget(existing),
                        Message = string.Format("{0}{1} is already in your cage (enabled).", norm, suffix)
                    };
                }

                string label = string.IsNullOrWhiteSpace(displayName)
                    ? (isTitleRule ? norm : char.ToUpperInvariant(norm[0]) + (norm.Length > 1 ? norm.Substring(1) : ""))
                    : displayName.Trim();
                CageTarget target = new CageTarget(TargetKind.Application, norm, label, true);
                _state.Targets.Add(target);
                SaveLocked();
                NotifyChanged();
                return new TargetAddResult
                {
                    Added = true,
                    Target = CloneTarget(target),
                    Message = string.Format("Added {0}{1} to the cage.", norm, suffix)
                };
            }
        }

        public bool SetTargetEnabled(string id, bool enabled)
        {
            lock (_sync)
            {
                CageTarget t = _state.Targets.FirstOrDefault(x => x.Id == id);
                if (t == null) return false;
                if (!enabled && _state.IsCaged)
                {
                    return false;
                }
                t.Enabled = enabled;
                SaveLocked();
            }
            NotifyChanged();
            return true;
        }

        public bool RemoveTarget(string id)
        {
            lock (_sync)
            {
                if (_state.IsCaged)
                {
                    return false;
                }
                int removed = _state.Targets.RemoveAll(x => x.Id == id);
                if (removed > 0)
                {
                    SaveLocked();
                    NotifyChanged();
                    return true;
                }
                return false;
            }
        }

        public void RecordBlockStarted(DateTime? atOverride)
        {
            RecordBlockStarted(null, atOverride);
        }

        public void RecordBlockStarted(double? lockDurationSeconds, DateTime? atOverride)
        {
            DateTime at = atOverride.HasValue ? atOverride.Value : DateTime.UtcNow;
            lock (_sync)
            {
                _state.IsCaged = true;
                if (string.IsNullOrEmpty(_state.BlockedSince))
                {
                    _state.BlockedSince = at.ToString("o");
                }
                _state.RelockAt = null;
                _state.CageUnlockAt = (lockDurationSeconds.HasValue && lockDurationSeconds.Value > 0)
                    ? at.AddSeconds(lockDurationSeconds.Value).ToString("o")
                    : null;
                SaveLocked();
            }
            NotifyChanged();
        }

        public void EnsureBlockStartedOnResume()
        {
            lock (_sync)
            {
                _state.IsCaged = true;
                if (string.IsNullOrEmpty(_state.BlockedSince))
                {
                    _state.BlockedSince = DateTime.UtcNow.ToString("o");
                }
                _state.RelockAt = null;
                SaveLocked();
            }
            NotifyChanged();
        }

        public void RecordUnblockCompleted(double? relockAfterSeconds, bool wasCowardPull, DateTime? atOverride)
        {
            DateTime at = atOverride.HasValue ? atOverride.Value : DateTime.UtcNow;
            lock (_sync)
            {
                string key = TodayKey(at.ToLocalTime());
                DailyStats stats = GetOrCreateStatsLocked(key);
                DateTime? since = ParseIso(_state.BlockedSince);
                if (since.HasValue)
                {
                    double delta = (at - since.Value).TotalSeconds;
                    if (delta > 0)
                    {
                        stats.TotalBlockedSeconds += delta;
                    }
                }
                if (wasCowardPull)
                {
                    stats.CowardPulls += 1;
                }
                else
                {
                    stats.UnblocksCompleted += 1;
                }

                _state.IsCaged = false;
                _state.BlockedSince = null;
                _state.CageUnlockAt = null;
                _state.RelockAt = relockAfterSeconds.HasValue
                    ? at.AddSeconds(relockAfterSeconds.Value).ToString("o")
                    : null;
                SaveLocked();
            }
            NotifyChanged();
        }

        public void ClearRelockTimer()
        {
            lock (_sync)
            {
                if (string.IsNullOrEmpty(_state.RelockAt)) return;
                _state.RelockAt = null;
                SaveLocked();
            }
            NotifyChanged();
        }

        public void ClearCageUnlockTimer()
        {
            lock (_sync)
            {
                if (string.IsNullOrEmpty(_state.CageUnlockAt)) return;
                _state.CageUnlockAt = null;
                SaveLocked();
            }
            NotifyChanged();
        }

        public void RecordPeekBlocked(int count, DateTime? atOverride)
        {
            if (count <= 0) return;
            DateTime at = atOverride.HasValue ? atOverride.Value : DateTime.Now;
            lock (_sync)
            {
                DailyStats stats = GetOrCreateStatsLocked(TodayKey(at));
                stats.PeeksBlocked += count;
                SaveLocked();
            }
            NotifyChanged();
        }

        public void RecordAppArrested(int count, DateTime? atOverride)
        {
            if (count <= 0) return;
            DateTime at = atOverride.HasValue ? atOverride.Value : DateTime.Now;
            lock (_sync)
            {
                DailyStats stats = GetOrCreateStatsLocked(TodayKey(at));
                stats.AppsArrested += count;
                SaveLocked();
            }
            NotifyChanged();
        }

        public void RecordUnblockAttemptStarted(DateTime? atOverride)
        {
            DateTime at = atOverride.HasValue ? atOverride.Value : DateTime.Now;
            lock (_sync)
            {
                DailyStats stats = GetOrCreateStatsLocked(TodayKey(at));
                stats.UnblockAttemptsStarted += 1;
                SaveLocked();
            }
            NotifyChanged();
        }

        public void RecordUnblockAttemptAbandoned(DateTime? atOverride)
        {
            DateTime at = atOverride.HasValue ? atOverride.Value : DateTime.Now;
            lock (_sync)
            {
                DailyStats stats = GetOrCreateStatsLocked(TodayKey(at));
                stats.UnblockAttemptsAbandoned += 1;
                SaveLocked();
            }
            NotifyChanged();
        }

        public double CurrentSessionDuration(DateTime? nowOverride)
        {
            DateTime now = nowOverride.HasValue ? nowOverride.Value : DateTime.UtcNow;
            lock (_sync)
            {
                if (!_state.IsCaged) return 0;
                DateTime? since = ParseIso(_state.BlockedSince);
                if (!since.HasValue) return 0;
                return Math.Max(0, (now - since.Value).TotalSeconds);
            }
        }

        private DailyStats GetOrCreateStatsLocked(string key)
        {
            DailyStats stats;
            if (!_state.DailyStats.TryGetValue(key, out stats) || stats == null)
            {
                stats = new DailyStats();
                _state.DailyStats[key] = stats;
            }
            return stats;
        }

        private static DateTime? ParseIso(string iso)
        {
            if (string.IsNullOrEmpty(iso)) return null;
            DateTime dt;
            if (DateTime.TryParse(iso, null, System.Globalization.DateTimeStyles.RoundtripKind, out dt))
            {
                return dt.ToUniversalTime();
            }
            return null;
        }

        private void SaveLocked()
        {
            try
            {
                string dir = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                string json = _json.Serialize(_state);
                string tmp = _filePath + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(_filePath))
                {
                    File.Replace(tmp, _filePath, null);
                }
                else
                {
                    File.Move(tmp, _filePath);
                }
            }
            catch
            {
                // Keep running even if disk write fails.
            }
        }

        private PersistedState Load(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string raw = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(raw)) return null;
                return _json.Deserialize<PersistedState>(raw);
            }
            catch
            {
                return null;
            }
        }

        private void NotifyChanged()
        {
            Action handler = StateChanged;
            if (handler != null) handler();
        }

        private void NotifyChangedAsyncSafe()
        {
            NotifyChanged();
        }

        private static DailyGoal CloneGoal(DailyGoal g)
        {
            return new DailyGoal
            {
                Id = g.Id,
                Text = g.Text,
                Done = g.Done,
                CreatedAt = g.CreatedAt
            };
        }

        private static CageTarget CloneTarget(CageTarget t)
        {
            return new CageTarget
            {
                Id = t.Id,
                Kind = t.Kind,
                Pattern = t.Pattern,
                DisplayName = t.DisplayName,
                Enabled = t.Enabled,
                CreatedAt = t.CreatedAt
            };
        }

        private static DailyStats CloneStats(DailyStats s)
        {
            return new DailyStats
            {
                PeeksBlocked = s.PeeksBlocked,
                AppsArrested = s.AppsArrested,
                UnblockAttemptsStarted = s.UnblockAttemptsStarted,
                UnblockAttemptsAbandoned = s.UnblockAttemptsAbandoned,
                UnblocksCompleted = s.UnblocksCompleted,
                CowardPulls = s.CowardPulls,
                TotalBlockedSeconds = s.TotalBlockedSeconds
            };
        }
    }
}
