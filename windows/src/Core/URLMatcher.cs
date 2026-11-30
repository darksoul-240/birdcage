using System;
using System.Collections.Generic;
using System.Linq;

namespace BirdcageCore
{
    public static class URLMatcher
    {
        public static readonly string[] DefaultTwitterDomains = new[]
        {
            "x.com",
            "twitter.com"
        };

        private static readonly string[] CommonSubdomainPrefixes = new[]
        {
            "www",
            "m",
            "mobile",
            "api",
            "pro",
            "old",
            "new"
        };

        /// <summary>
        /// Normalizes user input such as "https://www.reddit.com/r/all?sort=top" or "x.com"
        /// into a clean rule pattern:
        /// - Domain rule: "reddit.com"
        /// - Path-specific rule (when user intentionally includes a non-root path): "youtube.com/shorts"
        /// Returns null if invalid.
        /// </summary>
        public static string NormalizeWebsiteInput(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            string trimmed = raw.Trim();
            if (trimmed.IndexOf(' ') >= 0)
            {
                return null;
            }

            string withScheme = trimmed;
            if (!withScheme.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !withScheme.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                withScheme = "https://" + withScheme;
            }

            Uri uri;
            if (!Uri.TryCreate(withScheme, UriKind.Absolute, out uri))
            {
                return null;
            }

            string host = (uri.Host ?? "").Trim().Trim('.').ToLowerInvariant();
            if (string.IsNullOrEmpty(host) || host.IndexOf('.') < 0)
            {
                return null;
            }

            if (host == "localhost" || host == "127.0.0.1" || host == "::1")
            {
                return null;
            }

            if (host.StartsWith("www."))
            {
                host = host.Substring(4);
            }

            string path = (uri.AbsolutePath ?? "").TrimEnd('/').ToLowerInvariant();
            if (!string.IsNullOrEmpty(path) && path != "/")
            {
                return host + path;
            }

            return host;
        }

        public static bool IsDomainOnlyPattern(string pattern)
        {
            return !string.IsNullOrWhiteSpace(pattern) && pattern.IndexOf('/') < 0;
        }

        public static string ExtractHostFromPattern(string pattern)
        {
            if (string.IsNullOrWhiteSpace(pattern))
            {
                return "";
            }
            string lower = pattern.Trim().ToLowerInvariant();
            int slash = lower.IndexOf('/');
            return slash >= 0 ? lower.Substring(0, slash) : lower;
        }

        /// <summary>
        /// Expands domain-only website targets into host entries for the Windows hosts file.
        /// </summary>
        public static List<string> ExpandHostsForBlocking(IEnumerable<CageTarget> targets)
        {
            HashSet<string> hosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (targets == null)
            {
                return new List<string>();
            }

            foreach (CageTarget t in targets)
            {
                if (t == null || !t.Enabled || t.Kind != TargetKind.Website)
                {
                    continue;
                }

                string norm = NormalizeWebsiteInput(t.Pattern);
                if (string.IsNullOrEmpty(norm) || !IsDomainOnlyPattern(norm))
                {
                    // Path-specific rules (e.g. youtube.com/shorts) are enforced by BrowserWatchdog,
                    // not /etc/hosts (which would block all of youtube.com).
                    continue;
                }

                AddHostAndVariants(hosts, norm);

                if (string.Equals(norm, "x.com", StringComparison.OrdinalIgnoreCase))
                {
                    AddHostAndVariants(hosts, "twitter.com");
                    hosts.Add("tweetdeck.x.com");
                    hosts.Add("tweetdeck.twitter.com");
                    hosts.Add("syndication.twitter.com");
                    hosts.Add("abs.twimg.com");
                    hosts.Add("pbs.twimg.com");
                }
                else if (string.Equals(norm, "twitter.com", StringComparison.OrdinalIgnoreCase))
                {
                    AddHostAndVariants(hosts, "x.com");
                    hosts.Add("tweetdeck.x.com");
                    hosts.Add("tweetdeck.twitter.com");
                    hosts.Add("syndication.twitter.com");
                    hosts.Add("abs.twimg.com");
                    hosts.Add("pbs.twimg.com");
                }
                else if (string.Equals(norm, "youtube.com", StringComparison.OrdinalIgnoreCase))
                {
                    hosts.Add("youtu.be");
                    hosts.Add("music.youtube.com");
                    hosts.Add("studio.youtube.com");
                }
                else if (string.Equals(norm, "reddit.com", StringComparison.OrdinalIgnoreCase))
                {
                    hosts.Add("redd.it");
                    hosts.Add("sh.reddit.com");
                }
            }

            List<string> sorted = hosts.ToList();
            sorted.Sort(StringComparer.OrdinalIgnoreCase);
            return sorted;
        }

        private static void AddHostAndVariants(HashSet<string> hosts, string rootDomain)
        {
            hosts.Add(rootDomain);
            foreach (string prefix in CommonSubdomainPrefixes)
            {
                hosts.Add(prefix + "." + rootDomain);
            }
        }

        /// <summary>
        /// Checks whether a URL or browser address-bar string matches any enabled website target.
        /// Handles both full URLs ("https://x.com/home") and bare Chrome/Edge/Firefox omnibox strings ("x.com/home").
        /// </summary>
        public static CageTarget MatchWebsite(string rawUrlOrAddressBar, IEnumerable<CageTarget> targets)
        {
            if (string.IsNullOrWhiteSpace(rawUrlOrAddressBar) || targets == null)
            {
                return null;
            }

            string trimmed = rawUrlOrAddressBar.Trim();
            // Reject search queries or sentences with whitespace so Googling "x.com" doesn't get flagged unless it's actually on x.com.
            if (trimmed.IndexOf(' ') >= 0)
            {
                return null;
            }

            // Never block our own local focus page!
            if (trimmed.StartsWith("http://127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("http://localhost", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("localhost", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            string candidate = trimmed;
            if (candidate.IndexOf("://", StringComparison.Ordinal) < 0)
            {
                // Must contain a dot to look like a domain in a bare omnibox string
                string hostPart = candidate.Split('/')[0];
                if (hostPart.IndexOf('.') < 0)
                {
                    return null;
                }
                candidate = "https://" + candidate;
            }

            Uri uri;
            if (!Uri.TryCreate(candidate, UriKind.Absolute, out uri))
            {
                return null;
            }

            string scheme = (uri.Scheme ?? "").ToLowerInvariant();
            if (scheme != "http" && scheme != "https")
            {
                return null;
            }

            string host = (uri.Host ?? "").Trim().Trim('.').ToLowerInvariant();
            if (string.IsNullOrEmpty(host))
            {
                return null;
            }

            string pathAndQuery = ((uri.AbsolutePath ?? "/") + (uri.Query ?? "")).ToLowerInvariant();

            foreach (CageTarget t in targets)
            {
                if (t == null || !t.Enabled || t.Kind != TargetKind.Website)
                {
                    continue;
                }

                string norm = NormalizeWebsiteInput(t.Pattern);
                if (string.IsNullOrEmpty(norm))
                {
                    continue;
                }

                if (IsDomainOnlyPattern(norm))
                {
                    if (HostMatchesRoot(host, norm))
                    {
                        return t;
                    }
                    // Linked aliases
                    if (norm == "x.com" && HostMatchesRoot(host, "twitter.com")) return t;
                    if (norm == "twitter.com" && HostMatchesRoot(host, "x.com")) return t;
                    if (norm == "youtube.com" && HostMatchesRoot(host, "youtu.be")) return t;
                    if (norm == "reddit.com" && HostMatchesRoot(host, "redd.it")) return t;
                }
                else
                {
                    int slash = norm.IndexOf('/');
                    string targetHost = norm.Substring(0, slash);
                    string targetPath = norm.Substring(slash);
                    if (HostMatchesRoot(host, targetHost) &&
                        pathAndQuery.StartsWith(targetPath, StringComparison.OrdinalIgnoreCase))
                    {
                        return t;
                    }
                }
            }

            return null;
        }

        public static bool HostMatchesRoot(string host, string root)
        {
            if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(root))
            {
                return false;
            }
            string h = host.Trim().Trim('.').ToLowerInvariant();
            string r = root.Trim().Trim('.').ToLowerInvariant();
            return h == r || h.EndsWith("." + r, StringComparison.OrdinalIgnoreCase);
        }
    }
}

