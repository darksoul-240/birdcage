using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;

namespace BirdcageCore
{
    public class BrowserSweepResult
    {
        public int RedirectedCount { get; set; }
        public List<string> CaughtTargets { get; set; }

        public BrowserSweepResult()
        {
            CaughtTargets = new List<string>();
        }
    }

    public class BrowserWatchdog : IDisposable
    {
        private static readonly HashSet<string> SupportedBrowserProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "chrome",
            "msedge",
            "brave",
            "firefox",
            "opera",
            "opera_gx",
            "vivaldi",
            "arc",
            "zen",
            "librewolf",
            "waterfox",
            "floorp",
            "thorium",
            "chromium",
            "sidekick",
            "comet",
            "duckduckgo"
        };

        private static readonly HashSet<string> KnownOmniboxClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "OmniboxViewViews"
        };

        private static readonly HashSet<string> KnownOmniboxIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "urlbar-input",
            "addressbar"
        };

        private readonly object _sync = new object();
        private readonly Dictionary<IntPtr, DateTime> _redirectCooldowns = new Dictionary<IntPtr, DateTime>();
        private Thread _workerThread;
        private volatile bool _running;
        private volatile bool _isSweeping;

        private Func<List<CageTarget>> _targetsProvider;
        private Func<string, string> _redirectUrlBuilder;
        private Action<BrowserSweepResult> _onResult;

        public void Start(
            Func<List<CageTarget>> targetsProvider,
            Func<string, string> redirectUrlBuilder,
            Action<BrowserSweepResult> onResult)
        {
            Stop();
            _targetsProvider = targetsProvider;
            _redirectUrlBuilder = redirectUrlBuilder;
            _onResult = onResult;
            _running = true;

            _workerThread = new Thread(WorkerLoop);
            _workerThread.IsBackground = true;
            _workerThread.SetApartmentState(ApartmentState.STA);
            _workerThread.Name = "Birdcage.BrowserWatchdog";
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

                for (int i = 0; i < 7 && _running; i++)
                {
                    Thread.Sleep(100);
                }
            }
        }

        public BrowserSweepResult SweepOnce()
        {
            if (_isSweeping) return new BrowserSweepResult();
            _isSweeping = true;
            try
            {
                List<CageTarget> allTargets = _targetsProvider != null ? _targetsProvider() : new List<CageTarget>();
                List<CageTarget> webTargets = new List<CageTarget>();
                foreach (CageTarget t in allTargets)
                {
                    if (t != null && t.Enabled && t.Kind == TargetKind.Website)
                    {
                        webTargets.Add(t);
                    }
                }

                BrowserSweepResult result = new BrowserSweepResult();
                if (webTargets.Count == 0)
                {
                    return result;
                }

                Dictionary<int, string> browserPidNames = GetRunningBrowserProcessNames();
                if (browserPidNames.Count == 0)
                {
                    return result;
                }

                List<BrowserWindowInfo> windows = EnumerateBrowserWindows(browserPidNames);
                foreach (BrowserWindowInfo win in windows)
                {
                    if (!_running && _workerThread != null) break;

                    if (IsOnCooldown(win.Hwnd))
                    {
                        continue;
                    }

                    string url;
                    bool hasKeyboardFocus;
                    AutomationElement omnibox = FindOmniboxAndUrl(win.Hwnd, out url, out hasKeyboardFocus);

                    if (omnibox == null && string.IsNullOrWhiteSpace(url))
                    {
                        // Chromeless browser window (e.g. Chrome/Edge PWA for X or YouTube):
                        // match cautiously against enabled domain names in the window title.
                        CageTarget pwaMatch = MatchPwaWindowTitle(win.Title, webTargets);
                        if (pwaMatch != null)
                        {
                            string redirectUrl = _redirectUrlBuilder != null
                                ? _redirectUrlBuilder(pwaMatch.Pattern)
                                : "http://127.0.0.1:48912/blocked";
                            PostMessage(win.Hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                            try
                            {
                                Process.Start(new ProcessStartInfo { FileName = redirectUrl, UseShellExecute = true });
                            }
                            catch { }
                            MarkCooldown(win.Hwnd);
                            result.RedirectedCount += 1;
                            result.CaughtTargets.Add(pwaMatch.Pattern);
                        }
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(url))
                    {
                        continue;
                    }

                    CageTarget matched = URLMatcher.MatchWebsite(url, webTargets);
                    if (matched == null)
                    {
                        continue;
                    }

                    // If user is currently typing inside the address bar and the page hasn't navigated yet,
                    // wait unless the window title already shows they've landed on a page or they paused.
                    if (hasKeyboardFocus && !LooksLikeNavigatedPage(url, win.Title))
                    {
                        continue;
                    }

                    string targetRedirectUrl = _redirectUrlBuilder != null
                        ? _redirectUrlBuilder(matched.Pattern)
                        : "http://127.0.0.1:48912/blocked";

                    if (RedirectBrowserTab(win.Hwnd, omnibox, targetRedirectUrl))
                    {
                        MarkCooldown(win.Hwnd);
                        result.RedirectedCount += 1;
                        result.CaughtTargets.Add(matched.Pattern);
                    }
                }

                if (result.RedirectedCount > 0 && _onResult != null)
                {
                    _onResult(result);
                }
                return result;
            }
            finally
            {
                _isSweeping = false;
            }
        }

        private static bool LooksLikeNavigatedPage(string url, string windowTitle)
        {
            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            // If window title isn't just "New Tab" and URL has a slash path, it's likely loaded.
            if (!string.IsNullOrEmpty(windowTitle) &&
                !windowTitle.StartsWith("New Tab", StringComparison.OrdinalIgnoreCase) &&
                !windowTitle.StartsWith("Untitled", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return false;
        }

        private bool IsOnCooldown(IntPtr hwnd)
        {
            lock (_sync)
            {
                DateTime until;
                if (_redirectCooldowns.TryGetValue(hwnd, out until))
                {
                    if (DateTime.UtcNow < until) return true;
                    _redirectCooldowns.Remove(hwnd);
                }
                return false;
            }
        }

        private void MarkCooldown(IntPtr hwnd)
        {
            lock (_sync)
            {
                _redirectCooldowns[hwnd] = DateTime.UtcNow.AddMilliseconds(1300);
            }
        }

        private static Dictionary<int, string> GetRunningBrowserProcessNames()
        {
            Dictionary<int, string> map = new Dictionary<int, string>();
            Process[] procs = Process.GetProcesses();
            foreach (Process p in procs)
            {
                try
                {
                    if (SupportedBrowserProcesses.Contains(p.ProcessName))
                    {
                        map[p.Id] = p.ProcessName;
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
            return map;
        }

        private class BrowserWindowInfo
        {
            public IntPtr Hwnd;
            public string ProcessName;
            public string Title;
        }

        private static List<BrowserWindowInfo> EnumerateBrowserWindows(Dictionary<int, string> browserPids)
        {
            List<BrowserWindowInfo> list = new List<BrowserWindowInfo>();
            EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
            {
                if (!IsWindowVisible(hwnd)) return true;
                uint pid;
                GetWindowThreadProcessId(hwnd, out pid);
                string procName;
                if (!browserPids.TryGetValue((int)pid, out procName)) return true;

                RECT rect;
                if (!GetWindowRect(hwnd, out rect)) return true;
                if ((rect.Right - rect.Left) < 120 || (rect.Bottom - rect.Top) < 80) return true;

                string title = GetWindowTitle(hwnd);
                if (string.IsNullOrWhiteSpace(title)) return true;

                list.Add(new BrowserWindowInfo
                {
                    Hwnd = hwnd,
                    ProcessName = procName,
                    Title = title
                });
                return true;
            }, IntPtr.Zero);
            return list;
        }

        private static AutomationElement FindOmniboxAndUrl(IntPtr hwnd, out string url, out bool hasKeyboardFocus)
        {
            url = null;
            hasKeyboardFocus = false;
            try
            {
                AutomationElement root = AutomationElement.FromHandle(hwnd);
                if (root == null) return null;

                // BFS limited to browser UI chrome, explicitly skipping Document / web render panes!
                Queue<TreeNode> queue = new Queue<TreeNode>();
                queue.Enqueue(new TreeNode { Element = root, Depth = 0 });
                TreeWalker walker = TreeWalker.ControlViewWalker;
                int visited = 0;

                AutomationElement fallbackEdit = null;
                string fallbackVal = null;
                bool fallbackFocus = false;

                while (queue.Count > 0 && visited < 260)
                {
                    TreeNode node = queue.Dequeue();
                    visited++;
                    AutomationElement el = node.Element;

                    ControlType ct = null;
                    string className = "";
                    string autoId = "";
                    string name = "";
                    try
                    {
                        ct = el.Current.ControlType;
                        className = el.Current.ClassName ?? "";
                        autoId = el.Current.AutomationId ?? "";
                        name = el.Current.Name ?? "";
                    }
                    catch
                    {
                        continue;
                    }

                    // Never descend into web page content!
                    if (ct == ControlType.Document ||
                        string.Equals(className, "Chrome_RenderWidgetHostHWND", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(className, "GeckoFPSandboxChildWindow", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (ct == ControlType.Edit)
                    {
                        object vpObj;
                        if (el.TryGetCurrentPattern(ValuePattern.Pattern, out vpObj))
                        {
                            ValuePattern vp = (ValuePattern)vpObj;
                            string val = vp.Current.Value ?? "";
                            bool focused = false;
                            try { focused = el.Current.HasKeyboardFocus; } catch { }

                            if (KnownOmniboxClasses.Contains(className) ||
                                KnownOmniboxIds.Contains(autoId) ||
                                name.IndexOf("address", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                name.IndexOf("omnibox", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                name.IndexOf("search or enter", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                url = val;
                                hasKeyboardFocus = focused;
                                return el;
                            }

                            if (fallbackEdit == null && LooksLikeAddressBarValue(val))
                            {
                                fallbackEdit = el;
                                fallbackVal = val;
                                fallbackFocus = focused;
                            }
                        }
                    }

                    if (node.Depth < 9)
                    {
                        AutomationElement child = null;
                        try { child = walker.GetFirstChild(el); } catch { child = null; }
                        int siblings = 0;
                        while (child != null && siblings < 40)
                        {
                            queue.Enqueue(new TreeNode { Element = child, Depth = node.Depth + 1 });
                            siblings++;
                            try { child = walker.GetNextSibling(child); } catch { child = null; }
                        }
                    }
                }

                if (fallbackEdit != null)
                {
                    url = fallbackVal;
                    hasKeyboardFocus = fallbackFocus;
                    return fallbackEdit;
                }
            }
            catch
            {
            }
            return null;
        }

        private class TreeNode
        {
            public AutomationElement Element;
            public int Depth;
        }

        private static bool LooksLikeAddressBarValue(string val)
        {
            if (string.IsNullOrWhiteSpace(val)) return false;
            string s = val.Trim();
            if (s.IndexOf(' ') >= 0) return false;
            if (s.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                s.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            string hostPart = s.Split('/')[0];
            return hostPart.IndexOf('.') > 0;
        }

        private static CageTarget MatchPwaWindowTitle(string title, List<CageTarget> webTargets)
        {
            if (string.IsNullOrWhiteSpace(title) || webTargets == null) return null;
            foreach (CageTarget t in webTargets)
            {
                string host = URLMatcher.ExtractHostFromPattern(t.Pattern);
                if (string.IsNullOrEmpty(host)) continue;

                if (host == "x.com" || host == "twitter.com")
                {
                    if (title.EndsWith(" / X", StringComparison.OrdinalIgnoreCase) ||
                        title.Equals("X", StringComparison.OrdinalIgnoreCase) ||
                        title.IndexOf("Twitter", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return t;
                    }
                }

                int dot = host.IndexOf('.');
                string brand = dot > 0 ? host.Substring(0, dot) : host;
                if (brand.Length >= 4 && title.IndexOf(brand, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return t;
                }
            }
            return null;
        }

        private static bool RedirectBrowserTab(IntPtr hwnd, AutomationElement omnibox, string redirectUrl)
        {
            try
            {
                ForceForegroundWindow(hwnd);
                Thread.Sleep(35);

                // Focus & select the omnibox uniformly across Chrome, Edge, Brave, Firefox, Opera, Vivaldi, Arc
                SendCtrlL();
                Thread.Sleep(35);

                if (omnibox != null)
                {
                    try
                    {
                        object vpObj;
                        if (omnibox.TryGetCurrentPattern(ValuePattern.Pattern, out vpObj))
                        {
                            ValuePattern vp = (ValuePattern)vpObj;
                            if (!vp.Current.IsReadOnly)
                            {
                                vp.SetValue(redirectUrl);
                                Thread.Sleep(25);
                                SendKey(VK_RETURN);
                                return true;
                            }
                        }
                    }
                    catch
                    {
                    }
                }

                // Fallback: type Unicode URL directly into focused address bar (never touches Clipboard)
                SendUnicodeText(redirectUrl);
                Thread.Sleep(25);
                SendKey(VK_RETURN);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void ForceForegroundWindow(IntPtr hwnd)
        {
            if (IsIconic(hwnd))
            {
                ShowWindow(hwnd, SW_RESTORE);
            }
            IntPtr fg = GetForegroundWindow();
            if (fg == hwnd) return;

            uint fgThread = fg != IntPtr.Zero ? GetWindowThreadProcessId(fg, IntPtr.Zero) : 0;
            uint curThread = GetCurrentThreadId();
            bool attached = false;
            if (fgThread != 0 && fgThread != curThread)
            {
                attached = AttachThreadInput(curThread, fgThread, true);
            }
            try
            {
                BringWindowToTop(hwnd);
                SetForegroundWindow(hwnd);
            }
            finally
            {
                if (attached)
                {
                    AttachThreadInput(curThread, fgThread, false);
                }
            }
        }

        private static string GetWindowTitle(IntPtr hwnd)
        {
            int len = GetWindowTextLength(hwnd);
            if (len <= 0) return "";
            StringBuilder sb = new StringBuilder(len + 1);
            GetWindowText(hwnd, sb, sb.Capacity);
            return sb.ToString();
        }

        // --- Win32 Interop ---

        private const int SW_RESTORE = 9;
        private const uint WM_CLOSE = 0x0010;
        private const ushort VK_CONTROL = 0x11;
        private const ushort VK_L = 0x4C;
        private const ushort VK_RETURN = 0x0D;
        private const uint INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_UNICODE = 0x0004;

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, IntPtr processId);

        [DllImport("user32.dll")]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion u;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        private static void SendKey(ushort vk)
        {
            INPUT[] inputs = new INPUT[2];
            inputs[0] = new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion { ki = new KEYBDINPUT { wVk = vk } }
            };
            inputs[1] = new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion { ki = new KEYBDINPUT { wVk = vk, dwFlags = KEYEVENTF_KEYUP } }
            };
            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        private static void SendCtrlL()
        {
            INPUT[] inputs = new INPUT[4];
            inputs[0] = new INPUT { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wVk = VK_CONTROL } } };
            inputs[1] = new INPUT { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wVk = VK_L } } };
            inputs[2] = new INPUT { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wVk = VK_L, dwFlags = KEYEVENTF_KEYUP } } };
            inputs[3] = new INPUT { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wVk = VK_CONTROL, dwFlags = KEYEVENTF_KEYUP } } };
            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        private static void SendUnicodeText(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            List<INPUT> inputs = new List<INPUT>(text.Length * 2);
            foreach (char ch in text)
            {
                inputs.Add(new INPUT
                {
                    type = INPUT_KEYBOARD,
                    u = new InputUnion { ki = new KEYBDINPUT { wScan = ch, dwFlags = KEYEVENTF_UNICODE } }
                });
                inputs.Add(new INPUT
                {
                    type = INPUT_KEYBOARD,
                    u = new InputUnion { ki = new KEYBDINPUT { wScan = ch, dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP } }
                });
            }
            SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf(typeof(INPUT)));
        }
    }
}
