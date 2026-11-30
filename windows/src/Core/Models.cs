using System;
using System.Collections.Generic;

namespace BirdcageCore
{
    public enum TargetKind
    {
        Website = 0,
        Application = 1
    }

    public class CageTarget
    {
        public string Id { get; set; }
        public TargetKind Kind { get; set; }
        public string Pattern { get; set; }
        public string DisplayName { get; set; }
        public bool Enabled { get; set; }
        public string CreatedAt { get; set; }

        public CageTarget()
        {
            Id = Guid.NewGuid().ToString();
            Pattern = "";
            DisplayName = "";
            Enabled = true;
            CreatedAt = DateTime.UtcNow.ToString("o");
        }

        public CageTarget(TargetKind kind, string pattern, string displayName, bool enabled)
        {
            Id = Guid.NewGuid().ToString();
            Kind = kind;
            Pattern = pattern ?? "";
            DisplayName = string.IsNullOrEmpty(displayName) ? Pattern : displayName;
            Enabled = enabled;
            CreatedAt = DateTime.UtcNow.ToString("o");
        }
    }

    public class DailyGoal
    {
        public string Id { get; set; }
        public string Text { get; set; }
        public bool Done { get; set; }
        public string CreatedAt { get; set; }

        public DailyGoal()
        {
            Id = Guid.NewGuid().ToString();
            Text = "";
            Done = false;
            CreatedAt = DateTime.UtcNow.ToString("o");
        }

        public DailyGoal(string text)
        {
            Id = Guid.NewGuid().ToString();
            Text = text ?? "";
            Done = false;
            CreatedAt = DateTime.UtcNow.ToString("o");
        }
    }

    public class DailyStats
    {
        public int PeeksBlocked { get; set; }
        public int AppsArrested { get; set; }
        public int UnblockAttemptsStarted { get; set; }
        public int UnblockAttemptsAbandoned { get; set; }
        public int UnblocksCompleted { get; set; }
        public int CowardPulls { get; set; }
        public double TotalBlockedSeconds { get; set; }
    }

    public class PersistedState
    {
        public List<DailyGoal> Goals { get; set; }
        public List<CageTarget> Targets { get; set; }
        public bool IsCaged { get; set; }
        public string BlockedSince { get; set; }
        public string RelockAt { get; set; }
        /// <summary>ISO-8601 UTC time when the cage auto-unlocks. Null = indefinite lock.</summary>
        public string CageUnlockAt { get; set; }
        /// <summary>Last user-chosen lock duration in minutes (remembered for the UI picker).</summary>
        public int LastLockDurationMinutes { get; set; }
        public Dictionary<string, DailyStats> DailyStats { get; set; }
        public bool PlaySoundOnArrest { get; set; }

        public PersistedState()
        {
            Goals = new List<DailyGoal>();
            Targets = new List<CageTarget>();
            DailyStats = new Dictionary<string, DailyStats>();
            PlaySoundOnArrest = true;
            LastLockDurationMinutes = 60;
        }
    }

    public class StateSnapshot
    {
        public List<DailyGoal> Goals { get; set; }
        public List<CageTarget> Targets { get; set; }
        public DailyStats Stats { get; set; }
        public DateTime? BlockedSince { get; set; }
        public bool IsBlocked { get; set; }

        public StateSnapshot()
        {
            Goals = new List<DailyGoal>();
            Targets = new List<CageTarget>();
            Stats = new DailyStats();
        }

        public double CurrentFocusSeconds(DateTime? nowOverride)
        {
            DateTime now = nowOverride.HasValue ? nowOverride.Value : DateTime.UtcNow;
            double total = Stats != null ? Stats.TotalBlockedSeconds : 0;
            if (IsBlocked && BlockedSince.HasValue)
            {
                double delta = (now - BlockedSince.Value).TotalSeconds;
                if (delta > 0)
                {
                    total += delta;
                }
            }
            return total;
        }
    }

    public static class DurationFormatter
    {
        public static string Short(double seconds)
        {
            int total = Math.Max(0, (int)seconds);
            int hours = total / 3600;
            int minutes = (total % 3600) / 60;
            int secs = total % 60;
            if (hours > 0)
            {
                return string.Format("{0}h {1}m", hours, minutes);
            }
            if (minutes > 0)
            {
                return string.Format("{0}m {1}s", minutes, secs);
            }
            return string.Format("{0}s", secs);
        }

        public static string Countdown(double seconds)
        {
            int total = Math.Max(0, (int)Math.Ceiling(seconds));
            int minutes = total / 60;
            int secs = total % 60;
            return string.Format("{0}:{1:D2}", minutes, secs);
        }
    }
}

