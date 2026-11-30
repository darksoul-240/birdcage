using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Text;

namespace BirdcageCore
{
    public static class HostsFileEditor
    {
        public const string StartMarker = "# >>> BIRDCAGE-START >>>";
        public const string EndMarker = "# <<< BIRDCAGE-END <<<";

        public static bool IsBlocked(string content)
        {
            if (string.IsNullOrEmpty(content)) return false;
            return content.Contains(StartMarker) && content.Contains(EndMarker);
        }

        public static string RemovingBlock(string content)
        {
            if (string.IsNullOrEmpty(content)) return "";

            string newline = content.Contains("\r\n") ? "\r\n" : "\n";
            string normalized = content.Replace("\r\n", "\n");
            string[] lines = normalized.Split('\n');
            List<string> result = new List<string>();
            bool skipping = false;

            foreach (string line in lines)
            {
                string trimmed = line.Trim();
                if (trimmed == StartMarker)
                {
                    skipping = true;
                    continue;
                }
                if (skipping)
                {
                    if (trimmed == EndMarker)
                    {
                        skipping = false;
                    }
                    continue;
                }
                result.Add(line);
            }

            while (result.Count > 1 && result[result.Count - 1] == "" && result[result.Count - 2] == "")
            {
                result.RemoveAt(result.Count - 1);
            }

            string joined = string.Join(newline, result.ToArray());
            if (string.IsNullOrEmpty(joined))
            {
                return "";
            }
            return joined.EndsWith(newline, StringComparison.Ordinal) ? joined : joined + newline;
        }

        /// <summary>
        /// Windows hosts file has a ~9 hostname-per-line limit in WinSock/DNS Client.
        /// Writing one host per line guarantees every dynamic domain works reliably.
        /// </summary>
        public static string ApplyingBlock(string content, IEnumerable<string> hosts)
        {
            string cleaned = RemovingBlock(content ?? "");
            List<string> hostList = new List<string>();
            if (hosts != null)
            {
                foreach (string h in hosts)
                {
                    if (!string.IsNullOrWhiteSpace(h))
                    {
                        hostList.Add(h.Trim().ToLowerInvariant());
                    }
                }
            }

            if (hostList.Count == 0)
            {
                return cleaned;
            }

            string newline = (content ?? "").Contains("\r\n") ? "\r\n" : Environment.NewLine;
            StringBuilder sb = new StringBuilder();
            sb.Append(StartMarker).Append(newline);
            foreach (string host in hostList)
            {
                sb.Append("127.0.0.1 ").Append(host).Append(newline);
                sb.Append("::1 ").Append(host).Append(newline);
            }
            sb.Append(EndMarker);

            string blockText = sb.ToString();
            if (string.IsNullOrEmpty(cleaned))
            {
                return blockText + newline;
            }

            string prefix = cleaned.EndsWith(newline, StringComparison.Ordinal) ? cleaned : cleaned + newline;
            return prefix + newline + blockText + newline;
        }
    }

    public class HostsBlockerResult
    {
        public bool Success { get; set; }
        public bool CancelledByUser { get; set; }
        public string Message { get; set; }
    }

    public class HostsBlocker
    {
        public const string TaskName = "BirdcageAdminStartup";

        public static string WindowsHostsPath
        {
            get
            {
                string sys = Environment.GetFolderPath(Environment.SpecialFolder.System);
                return Path.Combine(sys, "drivers", "etc", "hosts");
            }
        }

        public string HostsPath { get; private set; }

        public HostsBlocker(string hostsPath)
        {
            HostsPath = string.IsNullOrEmpty(hostsPath) ? WindowsHostsPath : hostsPath;
        }

        public HostsBlocker() : this(WindowsHostsPath)
        {
        }

        public static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal principal = new WindowsPrincipal(id);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        public bool IsCurrentlyBlocked()
        {
            try
            {
                if (!File.Exists(HostsPath)) return false;
                string content = File.ReadAllText(HostsPath);
                return HostsFileEditor.IsBlocked(content);
            }
            catch
            {
                return false;
            }
        }

        public HostsBlockerResult ApplyBlock(IEnumerable<string> hosts)
        {
            List<string> list = new List<string>(hosts ?? new string[0]);
            if (IsAdministrator())
            {
                return ApplyDirect(true, list);
            }
            return RunElevatedAction(true, list);
        }

        public HostsBlockerResult RemoveBlock()
        {
            if (!IsCurrentlyBlocked())
            {
                return new HostsBlockerResult { Success = true, Message = "Hosts file already clean." };
            }
            if (IsAdministrator())
            {
                return ApplyDirect(false, null);
            }
            return RunElevatedAction(false, null);
        }

        public HostsBlockerResult ApplyDirect(bool block, IEnumerable<string> hosts)
        {
            try
            {
                string existing = File.Exists(HostsPath) ? File.ReadAllText(HostsPath) : "";
                string updated = block
                    ? HostsFileEditor.ApplyingBlock(existing, hosts)
                    : HostsFileEditor.RemovingBlock(existing);

                if (updated != existing)
                {
                    File.WriteAllText(HostsPath, updated, new UTF8Encoding(false));
                }

                FlushDnsCache();
                return new HostsBlockerResult
                {
                    Success = true,
                    Message = block ? "Windows hosts file locked and DNS flushed." : "Windows hosts file restored and DNS flushed."
                };
            }
            catch (Exception ex)
            {
                return new HostsBlockerResult
                {
                    Success = false,
                    Message = ex.Message
                };
            }
        }

        private HostsBlockerResult RunElevatedAction(bool block, List<string> hosts)
        {
            string tempHostsList = Path.Combine(Path.GetTempPath(), "birdcage-hosts-" + Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                if (block && hosts != null)
                {
                    File.WriteAllLines(tempHostsList, hosts.ToArray(), new UTF8Encoding(false));
                }
                else
                {
                    File.WriteAllText(tempHostsList, "", new UTF8Encoding(false));
                }

                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                string action = block ? "block" : "unblock";
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = string.Format("--hosts-action {0} \"{1}\"", action, tempHostsList),
                    UseShellExecute = true,
                    Verb = "runas",
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                using (Process proc = Process.Start(psi))
                {
                    if (proc == null)
                    {
                        return new HostsBlockerResult { Success = false, Message = "Failed to start elevated hosts helper." };
                    }
                    proc.WaitForExit(15000);
                    if (proc.ExitCode == 0)
                    {
                        return new HostsBlockerResult
                        {
                            Success = true,
                            Message = block ? "Windows hosts file locked and DNS flushed." : "Windows hosts file restored and DNS flushed."
                        };
                    }
                    return new HostsBlockerResult
                    {
                        Success = false,
                        Message = string.Format("Elevated hosts helper exited with code {0}.", proc.ExitCode)
                    };
                }
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                // ERROR_CANCELLED = 1223
                if (ex.NativeErrorCode == 1223)
                {
                    return new HostsBlockerResult
                    {
                        Success = false,
                        CancelledByUser = true,
                        Message = "UAC prompt declined — running with Browser & App Watchdog only (add websites/apps still works!)."
                    };
                }
                return new HostsBlockerResult { Success = false, Message = ex.Message };
            }
            catch (Exception ex)
            {
                return new HostsBlockerResult { Success = false, Message = ex.Message };
            }
            finally
            {
                try { if (File.Exists(tempHostsList)) File.Delete(tempHostsList); } catch { }
            }
        }

        public static bool IsAutoElevateTaskInstalled()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "schtasks.exe",
                    Arguments = string.Format("/Query /TN \"{0}\"", TaskName),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(3000);
                    return p.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public static HostsBlockerResult InstallAutoElevateTask(string exePath)
        {
            try
            {
                string user = WindowsIdentity.GetCurrent().Name;
                string args = string.Format(
                    "/Create /TN \"{0}\" /SC ONLOGON /TR \"\\\"{1}\\\"\" /RU \"{2}\" /RL HIGHEST /F",
                    TaskName,
                    exePath,
                    user
                );
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "schtasks.exe",
                    Arguments = args,
                    UseShellExecute = true,
                    Verb = IsAdministrator() ? "" : "runas",
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(10000);
                    if (p.ExitCode == 0)
                    {
                        return new HostsBlockerResult
                        {
                            Success = true,
                            Message = "1-Click Admin Mode enabled! Birdcage will start elevated with zero UAC prompts."
                        };
                    }
                    return new HostsBlockerResult
                    {
                        Success = false,
                        Message = string.Format("Could not create scheduled task (exit {0}).", p.ExitCode)
                    };
                }
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223)
                {
                    return new HostsBlockerResult { Success = false, CancelledByUser = true, Message = "UAC prompt cancelled." };
                }
                return new HostsBlockerResult { Success = false, Message = ex.Message };
            }
            catch (Exception ex)
            {
                return new HostsBlockerResult { Success = false, Message = ex.Message };
            }
        }

        public static void FlushDnsCache()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "ipconfig.exe",
                    Arguments = "/flushdns",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(3000);
                }
            }
            catch
            {
            }
        }
    }
}

