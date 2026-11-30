using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using BirdcageCore;

namespace BirdcageTests
{
    public static class Program
    {
        private static int _passed;
        private static int _failed;

        private static void Expect(bool condition, string message)
        {
            if (condition)
            {
                _passed++;
            }
            else
            {
                _failed++;
                Console.Error.WriteLine("FAIL: " + message);
            }
        }

        public static int Main()
        {
            TestUrlMatcher();
            TestHostsFileEditor();
            TestMathChallenge();
            TestStateStoreAndDynamicTargets();
            TestAppWatchdogMatchingAndSafety();
            TestLiveAppWatchdogArrest();
            TestBlockedPageServer();
            TestRoasts();

            if (_failed > 0)
            {
                Console.Error.WriteLine(string.Format("{0} test(s) failed ({1} passed)", _failed, _passed));
                return 1;
            }

            Console.WriteLine(string.Format("All {0} Birdcage Windows tests passed!", _passed));
            return 0;
        }

        private static void TestUrlMatcher()
        {
            Expect(URLMatcher.NormalizeWebsiteInput("https://www.reddit.com/") == "reddit.com", "Normalize full reddit URL");
            Expect(URLMatcher.NormalizeWebsiteInput("  X.COM  ") == "x.com", "Normalize uppercase x.com");
            Expect(URLMatcher.NormalizeWebsiteInput("https://www.youtube.com/shorts?foo=1") == "youtube.com/shorts", "Normalize path-specific rule");
            Expect(URLMatcher.NormalizeWebsiteInput("not a domain") == null, "Reject space-containing query");
            Expect(URLMatcher.NormalizeWebsiteInput("http://127.0.0.1:48912/blocked") == null, "Reject loopback");

            List<CageTarget> targets = new List<CageTarget>
            {
                new CageTarget(TargetKind.Website, "x.com", "X", true),
                new CageTarget(TargetKind.Website, "reddit.com", "Reddit", true),
                new CageTarget(TargetKind.Website, "youtube.com/shorts", "YouTube Shorts", true),
                new CageTarget(TargetKind.Website, "twitch.tv", "Twitch", false) // disabled
            };

            string[] blockedUrls = new[]
            {
                "https://x.com",
                "https://x.com/home",
                "x.com/home", // bare Chrome/Edge omnibox string!
                "https://TWITTER.COM/notifications",
                "www.reddit.com/r/programming",
                "https://old.reddit.com/r/all",
                "https://www.youtube.com/shorts/abc123",
                "youtube.com/shorts/xyz"
            };
            foreach (string u in blockedUrls)
            {
                Expect(URLMatcher.MatchWebsite(u, targets) != null, "Expected blocked: " + u);
            }

            string[] allowedUrls = new[]
            {
                "https://myx.com",
                "https://nottwitter.com",
                "https://www.youtube.com/watch?v=dQw4w9WgXcQ", // full youtube allowed when only /shorts is caged!
                "https://twitch.tv/stream", // disabled target
                "http://127.0.0.1:48912/blocked",
                "how to block x.com on windows", // Google search text in omnibox
                ""
            };
            foreach (string u in allowedUrls)
            {
                Expect(URLMatcher.MatchWebsite(u, targets) == null, "Expected allowed: " + u);
            }

            List<string> expanded = URLMatcher.ExpandHostsForBlocking(targets);
            Expect(expanded.Contains("x.com"), "Expanded hosts includes x.com");
            Expect(expanded.Contains("twitter.com"), "Expanded hosts includes twitter.com alias");
            Expect(expanded.Contains("reddit.com"), "Expanded hosts includes reddit.com");
            Expect(expanded.Contains("old.reddit.com"), "Expanded hosts includes old.reddit.com");
            Expect(!expanded.Contains("youtube.com"), "Path-only rule youtube.com/shorts must NOT block root youtube.com in hosts");
            Expect(!expanded.Contains("twitch.tv"), "Disabled target must NOT be in hosts");
        }

        private static void TestHostsFileEditor()
        {
            string original = "# Windows hosts\r\n127.0.0.1 localhost\r\n::1 localhost\r\n";
            Expect(!HostsFileEditor.IsBlocked(original), "Original hosts not blocked");

            string[] hosts = new[] { "x.com", "www.x.com", "reddit.com", "www.reddit.com" };
            string blockedOnce = HostsFileEditor.ApplyingBlock(original, hosts);
            Expect(HostsFileEditor.IsBlocked(blockedOnce), "Blocked hosts reports blocked");
            Expect(blockedOnce.Contains("127.0.0.1 x.com\r\n"), "One host per line IPv4 for Windows WinSock limit");
            Expect(blockedOnce.Contains("::1 reddit.com\r\n"), "One host per line IPv6");
            Expect(blockedOnce.Contains("127.0.0.1 localhost"), "Preserves localhost");

            string blockedTwice = HostsFileEditor.ApplyingBlock(blockedOnce, hosts);
            Expect(blockedTwice == blockedOnce, "ApplyingBlock is idempotent");

            string restored = HostsFileEditor.RemovingBlock(blockedOnce);
            Expect(!HostsFileEditor.IsBlocked(restored), "Restored hosts not blocked");
            Expect(restored == original, "Restored hosts matches original verbatim");
        }

        private static void TestMathChallenge()
        {
            Random rng = new Random(42);
            for (int i = 0; i < 25; i++)
            {
                MathChallenge ch = MathChallenge.Generate(rng);
                Expect(ch.IsCorrect(ch.Answer.ToString()), "Exact answer passes for " + ch.Prompt);
                Expect(ch.IsCorrect("  " + ch.Answer + " \n"), "Padded answer passes");
                Expect(!ch.IsCorrect((ch.Answer + 1).ToString()), "Off-by-one fails");
                Expect(!ch.IsCorrect("abc"), "Non-numeric fails");
            }
        }

        private static void TestStateStoreAndDynamicTargets()
        {
            string tmpDir = Path.Combine(Path.GetTempPath(), "birdcage-test-" + Guid.NewGuid().ToString("N"));
            string stateFile = Path.Combine(tmpDir, "state.json");
            try
            {
                StateStore store = new StateStore(stateFile);
                Expect(store.GetTargets(TargetKind.Website).Count == 1, "Default state includes x.com");

                // Add dynamic website & app
                TargetAddResult webRes = store.AddWebsite("https://www.reddit.com/r/all", "Reddit All");
                Expect(webRes.Added, "Should add dynamic website");
                Expect(webRes.Target.Pattern == "reddit.com/r/all", "Normalized pattern");

                TargetAddResult appRes = store.AddApplication(@"C:\Program Files\Discord\Discord.exe", null);
                Expect(appRes.Added, "Should add dynamic app from full exe path");
                Expect(appRes.Target.Pattern == "discord", "Normalized exe name");

                // Protected process guard
                TargetAddResult guardRes = store.AddApplication("explorer.exe", null);
                Expect(!guardRes.Added, "Must refuse caging explorer.exe");
                TargetAddResult selfGuard = store.AddApplication("Birdcage.exe", null);
                Expect(!selfGuard.Added, "Must refuse caging Birdcage itself");

                // Goals & stats
                store.AddGoal("   ");
                Expect(store.GetStateCopy().Goals.Count == 0, "Whitespace goal ignored");
                store.AddGoal("Ship Windows Birdcage");
                store.AddGoal("Test Master Switch");
                Expect(store.GetStateCopy().Goals.Count == 2, "2 goals saved");

                string goalId = store.GetStateCopy().Goals[0].Id;
                store.ToggleGoal(goalId);
                Expect(store.UnfinishedGoals.Count == 1, "1 unfinished goal remains");

                // Lock & prevent deletion while caged
                DateTime t0 = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
                store.RecordBlockStarted(t0);
                Expect(store.IsCaged, "Store should be caged");
                Expect(!store.RemoveTarget(appRes.Target.Id), "Cannot remove target while caged");

                // Adding while caged IS allowed!
                TargetAddResult steamRes = store.AddApplication("steam", null);
                Expect(steamRes.Added, "Can dynamically add new app while caged");

                store.RecordPeekBlocked(3, t0.ToLocalTime());
                store.RecordAppArrested(2, t0.ToLocalTime());
                store.RecordUnblockAttemptStarted(t0.ToLocalTime());
                store.RecordUnblockAttemptAbandoned(t0.ToLocalTime());
                store.RecordUnblockCompleted(null, true, t0.AddSeconds(600));

                // Reload from disk
                StateStore reloaded = new StateStore(stateFile);
                Expect(!reloaded.IsCaged, "Coward pull disarms cage");
                Expect(!reloaded.CageUnlockAtUtc.HasValue, "Unblock clears CageUnlockAtUtc");
                Expect(reloaded.GetStateCopy().Goals.Count == 2, "Goals persist across reload");
                Expect(reloaded.GetTargets(TargetKind.Application).Count == 2, "Dynamic apps persist");
                DailyStats stats = reloaded.TodayStats;
                Expect(stats.PeeksBlocked >= 3, "Peeks persist");
                Expect(stats.AppsArrested >= 2, "Apps arrested persist");
                Expect(stats.CowardPulls >= 1, "Coward pull persists");
                Expect(stats.UnblockAttemptsAbandoned >= 1, "Abandoned attempts persist");

                // Lock timer tests
                reloaded.LastLockDurationMinutes = 45;
                reloaded.RecordBlockStarted(2700, t0);
                Expect(reloaded.IsCaged, "Timed lock cages store");
                Expect(reloaded.CageUnlockAtUtc.HasValue, "Timed lock sets CageUnlockAtUtc");
                Expect(Math.Abs((reloaded.CageUnlockAtUtc.Value - t0.AddSeconds(2700)).TotalSeconds) < 1.0,
                    "CageUnlockAtUtc equals t0 + duration");

                StateStore reloadedTimed = new StateStore(stateFile);
                Expect(reloadedTimed.LastLockDurationMinutes == 45, "LastLockDurationMinutes persists");
                Expect(reloadedTimed.CageUnlockAtUtc.HasValue, "CageUnlockAtUtc persists across reload");
                reloadedTimed.EnsureBlockStartedOnResume();
                Expect(reloadedTimed.CageUnlockAtUtc.HasValue, "EnsureBlockStartedOnResume preserves CageUnlockAtUtc");

                reloadedTimed.ClearCageUnlockTimer();
                Expect(!reloadedTimed.CageUnlockAtUtc.HasValue, "ClearCageUnlockTimer clears timer");

                reloadedTimed.RecordBlockStarted(null, t0);
                Expect(!reloadedTimed.CageUnlockAtUtc.HasValue, "Indefinite lock keeps CageUnlockAtUtc null");
                reloadedTimed.RecordUnblockCompleted(null, false, t0.AddSeconds(120));
                Expect(!reloadedTimed.CageUnlockAtUtc.HasValue, "RecordUnblockCompleted clears CageUnlockAtUtc");
            }
            finally
            {
                try { if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true); } catch { }
            }
        }

        private static void TestAppWatchdogMatchingAndSafety()
        {
            List<CageTarget> apps = new List<CageTarget>
            {
                new CageTarget(TargetKind.Application, "discord", "Discord", true),
                new CageTarget(TargetKind.Application, "steam", "Steam", true),
                new CageTarget(TargetKind.Application, "title:YouTube Music", "YT Music", true),
                new CageTarget(TargetKind.Application, "spotify", "Spotify", false)
            };

            Expect(AppWatchdog.MatchProcess("Discord", "", apps) != null, "Matches Discord.exe");
            Expect(AppWatchdog.MatchProcess("DiscordPTB", "", apps) != null, "Matches DiscordPTB alias");
            Expect(AppWatchdog.MatchProcess("steamwebhelper", "", apps) != null, "Matches steamwebhelper alias");
            Expect(AppWatchdog.MatchProcess("msedge", "YouTube Music - Web Player", apps) != null, "Matches explicit title: rule");
            Expect(AppWatchdog.MatchProcess("Spotify", "", apps) == null, "Disabled app is not matched");
            Expect(AppWatchdog.MatchProcess("explorer", "YouTube Music", apps) == null, "Protected process explorer never matched");
            Expect(AppWatchdog.MatchProcess("birdcage", "", apps) == null, "Protected process birdcage never matched");
        }

        private static void TestLiveAppWatchdogArrest()
        {
            string tmpDir = Path.Combine(Path.GetTempPath(), "birdcage-live-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmpDir);
            string csPath = Path.Combine(tmpDir, "birdcage_dummy_slop.cs");
            string exePath = Path.Combine(tmpDir, "birdcage_dummy_slop.exe");
            File.WriteAllText(csPath, "public class P { public static void Main() { System.Threading.Thread.Sleep(20000); } }");

            string csc = @"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe";
            try
            {
                using (Process compile = Process.Start(new ProcessStartInfo
                {
                    FileName = csc,
                    Arguments = string.Format("/nologo /out:\"{0}\" \"{1}\"", exePath, csPath),
                    UseShellExecute = false,
                    CreateNoWindow = true
                }))
                {
                    compile.WaitForExit(10000);
                    Expect(compile.ExitCode == 0 && File.Exists(exePath), "Dummy target exe should compile");
                }

                using (Process dummy = Process.Start(new ProcessStartInfo
                {
                    FileName = exePath,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }))
                {
                    Expect(!dummy.HasExited, "Dummy target should be running before sweep");
                    List<CageTarget> targets = new List<CageTarget>
                    {
                        new CageTarget(TargetKind.Application, "birdcage_dummy_slop", "Dummy Slop App", true)
                    };
                    AppArrestEvent fired = null;
                    using (AppWatchdog wd = new AppWatchdog())
                    {
                        wd.Start(() => targets, evt => { fired = evt; });
                        bool exited = dummy.WaitForExit(3500);
                        wd.Stop();
                        Expect(exited, "Live AppWatchdog must dynamically kill newly running caged app");
                        Expect(fired != null && fired.ProcessName.Equals("birdcage_dummy_slop", StringComparison.OrdinalIgnoreCase), "AppArrestEvent should fire for killed app");
                    }
                }
            }
            finally
            {
                try { if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true); } catch { }
            }
        }

        private static void TestBlockedPageServer()
        {
            string goalId = Guid.NewGuid().ToString();
            string toggledId = null;

            using (BlockedPageServer server = new BlockedPageServer(
                () => new StateSnapshot
                {
                    Goals = new List<DailyGoal>
                    {
                        new DailyGoal { Id = goalId, Text = "Fix <script>alert(1)</script> & ship", Done = false }
                    },
                    Targets = new List<CageTarget>
                    {
                        new CageTarget(TargetKind.Website, "reddit.com", "Reddit", true),
                        new CageTarget(TargetKind.Application, "discord", "Discord", true)
                    },
                    Stats = new DailyStats { PeeksBlocked = 7, AppsArrested = 3, UnblockAttemptsAbandoned = 2 },
                    BlockedSince = DateTime.UtcNow.AddSeconds(-125),
                    IsBlocked = true
                },
                id => { toggledId = id; }
            ))
            {
                server.Start(0);
                Expect(server.Port > 0, "Server binds ephemeral port");

                using (WebClient wc = new WebClient())
                {
                    wc.Encoding = Encoding.UTF8;
                    string html = wc.DownloadString(server.BuildBlockedUrl("reddit.com"));
                    Expect(html.Contains("REDDIT.COM"), "Blocked page displays caught target");
                    Expect(html.Contains("Fix &lt;script&gt;alert(1)&lt;/script&gt; &amp; ship"), "Escapes XSS in goal");
                    Expect(!html.Contains("<script>alert(1)</script>"), "No raw script tag in HTML");
                    Expect(html.Contains("Apps arrested"), "Shows apps arrested tile");
                    Expect(html.Contains("Master Switch"), "Mentions Master Switch");

                    string postResp = wc.UploadString(
                        string.Format("http://127.0.0.1:{0}/toggle-goal?id={1}", server.Port, goalId),
                        "POST",
                        ""
                    );
                    Expect(postResp.Contains("\"ok\":true"), "POST /toggle-goal returns ok");
                    Expect(toggledId == goalId, "POST /toggle-goal invokes callback with goal ID");
                }
            }
        }

        private static void TestRoasts()
        {
            string formatted = Roasts.FormatTargetRoast("NOPE. {TARGET} IS IN THE CAGE.", "reddit.com");
            Expect(formatted == "NOPE. REDDIT.COM IS IN THE CAGE.", "Roast formats target uppercase");
            Expect(!string.IsNullOrEmpty(Roasts.SpecificSiteFlavor("youtube.com")), "Specific flavor exists for youtube");
            Expect(!string.IsNullOrEmpty(Roasts.Random(Roasts.MasterSwitchRoasts)), "Master switch roast exists");
        }
    }
}
