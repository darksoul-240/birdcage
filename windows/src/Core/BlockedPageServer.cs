using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace BirdcageCore
{
    public class BlockedPageServer : IDisposable
    {
        private readonly Func<StateSnapshot> _snapshotProvider;
        private readonly Action<string> _onToggleGoal;
        private TcpListener _listener;
        private Thread _acceptThread;
        private volatile bool _running;

        public int Port { get; private set; }

        public string BlockedBaseUrl
        {
            get { return string.Format("http://127.0.0.1:{0}/blocked", Port); }
        }

        public string BuildBlockedUrl(string caughtTarget)
        {
            if (string.IsNullOrWhiteSpace(caughtTarget))
            {
                return BlockedBaseUrl;
            }
            return BlockedBaseUrl + "?target=" + Uri.EscapeDataString(caughtTarget.Trim());
        }

        public BlockedPageServer(Func<StateSnapshot> snapshotProvider, Action<string> onToggleGoal)
        {
            _snapshotProvider = snapshotProvider;
            _onToggleGoal = onToggleGoal;
        }

        public void Start(int preferredPort)
        {
            Stop();

            TcpListener created = null;
            if (preferredPort > 0)
            {
                try
                {
                    created = new TcpListener(IPAddress.Loopback, preferredPort);
                    created.Start();
                }
                catch
                {
                    created = null;
                }
            }

            if (created == null)
            {
                created = new TcpListener(IPAddress.Loopback, 0);
                created.Start();
            }

            _listener = created;
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            _running = true;

            _acceptThread = new Thread(AcceptLoop);
            _acceptThread.IsBackground = true;
            _acceptThread.Name = "Birdcage.BlockedPageServer";
            _acceptThread.Start();
        }

        public void Stop()
        {
            _running = false;
            try
            {
                if (_listener != null)
                {
                    _listener.Stop();
                    _listener = null;
                }
            }
            catch
            {
            }
        }

        public void Dispose()
        {
            Stop();
        }

        private void AcceptLoop()
        {
            while (_running && _listener != null)
            {
                try
                {
                    TcpClient client = _listener.AcceptTcpClient();
                    ThreadPool.QueueUserWorkItem(HandleClient, client);
                }
                catch
                {
                    if (!_running) break;
                }
            }
        }

        private void HandleClient(object state)
        {
            TcpClient client = state as TcpClient;
            if (client == null) return;

            try
            {
                using (client)
                {
                    client.ReceiveTimeout = 2000;
                    client.SendTimeout = 2000;
                    using (NetworkStream stream = client.GetStream())
                    {
                        byte[] buf = new byte[16384];
                        int read = stream.Read(buf, 0, buf.Length);
                        if (read <= 0) return;

                        string raw = Encoding.UTF8.GetString(buf, 0, read);
                        string response = Route(raw);
                        byte[] respBytes = Encoding.UTF8.GetBytes(response);
                        stream.Write(respBytes, 0, respBytes.Length);
                        stream.Flush();
                    }
                }
            }
            catch
            {
            }
        }

        private string Route(string rawRequest)
        {
            string[] lines = rawRequest.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            string firstLine = lines.Length > 0 ? lines[0] : "";
            string[] parts = firstLine.Split(' ');
            string method = parts.Length > 0 ? parts[0].ToUpperInvariant() : "GET";
            string target = parts.Length > 1 ? parts[1] : "/blocked";

            if (method == "POST" && target.StartsWith("/toggle-goal", StringComparison.OrdinalIgnoreCase))
            {
                string id = ExtractQueryParam(target, "id");
                if (!string.IsNullOrEmpty(id) && _onToggleGoal != null)
                {
                    _onToggleGoal(id);
                }
                return BuildHttpResponse("200 OK", "application/json; charset=utf-8", "{\"ok\":true}");
            }

            string caughtTarget = ExtractQueryParam(target, "target");
            if (string.IsNullOrWhiteSpace(caughtTarget))
            {
                caughtTarget = "DISTRACTIONS";
            }

            StateSnapshot snapshot = _snapshotProvider != null ? _snapshotProvider() : new StateSnapshot();
            string html = RenderHtml(snapshot, caughtTarget);
            return BuildHttpResponse("200 OK", "text/html; charset=utf-8", html);
        }

        public static string ExtractQueryParam(string pathAndQuery, string key)
        {
            int qIndex = pathAndQuery.IndexOf('?');
            if (qIndex < 0) return null;
            string query = pathAndQuery.Substring(qIndex + 1);
            string[] pairs = query.Split('&');
            foreach (string pair in pairs)
            {
                int eq = pair.IndexOf('=');
                if (eq < 0) continue;
                string k = Uri.UnescapeDataString(pair.Substring(0, eq).Replace("+", " "));
                if (string.Equals(k, key, StringComparison.OrdinalIgnoreCase))
                {
                    return Uri.UnescapeDataString(pair.Substring(eq + 1).Replace("+", " "));
                }
            }
            return null;
        }

        private static string BuildHttpResponse(string status, string contentType, string body)
        {
            byte[] bodyBytes = Encoding.UTF8.GetBytes(body ?? "");
            StringBuilder sb = new StringBuilder();
            sb.Append("HTTP/1.1 ").Append(status).Append("\r\n");
            sb.Append("Content-Type: ").Append(contentType).Append("\r\n");
            sb.Append("Content-Length: ").Append(bodyBytes.Length).Append("\r\n");
            sb.Append("Cache-Control: no-store\r\n");
            sb.Append("Connection: close\r\n");
            sb.Append("\r\n");
            sb.Append(body);
            return sb.ToString();
        }

        public static string HtmlEscape(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return text
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;")
                .Replace("'", "&#39;");
        }

        public static string RenderHtml(StateSnapshot snapshot, string caughtTarget)
        {
            string targetLabel = string.IsNullOrWhiteSpace(caughtTarget) ? "DISTRACTIONS" : caughtTarget.Trim();
            string headlineRaw = Roasts.FormatTargetRoast(Roasts.Random(Roasts.BlockedPageHeadlines), targetLabel);
            string specific = Roasts.SpecificSiteFlavor(targetLabel);
            string subtitleRaw = !string.IsNullOrEmpty(specific)
                ? specific
                : Roasts.FormatTargetRoast(Roasts.Random(Roasts.BlockedPageSubtitles), targetLabel);

            string headline = HtmlEscape(headlineRaw);
            string subtitle = HtmlEscape(subtitleRaw);
            string targetEscaped = HtmlEscape(targetLabel.ToUpperInvariant());
            string focusTime = HtmlEscape(DurationFormatter.Short(snapshot.CurrentFocusSeconds(null)));
            int peeks = snapshot.Stats != null ? snapshot.Stats.PeeksBlocked : 0;
            int appsArrested = snapshot.Stats != null ? snapshot.Stats.AppsArrested : 0;
            int resisted = snapshot.Stats != null ? snapshot.Stats.UnblockAttemptsAbandoned : 0;

            StringBuilder goalsMarkup = new StringBuilder();
            if (snapshot.Goals == null || snapshot.Goals.Count == 0)
            {
                goalsMarkup.Append("<div class=\"empty-goals\">No goals added yet. Click the Birdcage icon in your Windows system tray and write down what actually matters today.</div>");
            }
            else
            {
                goalsMarkup.Append("<div class=\"goal-list\">");
                foreach (DailyGoal goal in snapshot.Goals)
                {
                    string checkAttr = goal.Done ? "checked" : "";
                    string doneClass = goal.Done ? "done" : "";
                    string escapedText = HtmlEscape(goal.Text);
                    string escapedId = HtmlEscape(goal.Id);
                    goalsMarkup.AppendFormat(
                        "<label class=\"goal {0}\"><input type=\"checkbox\" {1} onchange=\"toggleGoal('{2}', this)\" /><span>{3}</span></label>",
                        doneClass,
                        checkAttr,
                        escapedId,
                        escapedText
                    );
                }
                goalsMarkup.Append("</div>");
            }

            StringBuilder cagedPills = new StringBuilder();
            if (snapshot.Targets != null)
            {
                foreach (CageTarget t in snapshot.Targets)
                {
                    if (!t.Enabled) continue;
                    string kindTag = t.Kind == TargetKind.Application ? "APP" : "WEB";
                    cagedPills.AppendFormat(
                        "<span class=\"cage-pill\"><span class=\"kind\">{0}</span> {1}</span>",
                        kindTag,
                        HtmlEscape(t.Pattern)
                    );
                }
            }

            StringBuilder html = new StringBuilder();
            html.Append("<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\" />");
            html.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />");
            html.AppendFormat("<title>Birdcage — {0} is blocked</title>", targetEscaped);
            html.Append("<style>");
            html.Append(":root{color-scheme:dark;--bg:#0b0b0d;--card:#141418;--border:#26262e;--text:#f4f4f6;--muted:#9a9aa6;--accent:#ef4444;--green:#22c55e;}");
            html.Append("*{box-sizing:border-box;}");
            html.Append("body{margin:0;min-height:100vh;background:radial-gradient(circle at top,#1b1114 0%,var(--bg) 52%);color:var(--text);font-family:'Segoe UI Variable','Segoe UI','Inter',system-ui,sans-serif;display:flex;align-items:center;justify-content:center;padding:32px;}");
            html.Append(".wrap{width:100%;max-width:680px;}");
            html.Append(".badge{display:inline-flex;align-items:center;gap:8px;font-size:12px;font-weight:700;letter-spacing:0.1em;text-transform:uppercase;color:#fca5a5;background:rgba(239,68,68,0.14);border:1px solid rgba(239,68,68,0.35);padding:6px 12px;border-radius:999px;margin-bottom:18px;}");
            html.Append("h1{margin:0 0 12px;font-size:clamp(28px,5vw,42px);line-height:1.08;letter-spacing:-0.03em;}");
            html.Append(".subtitle{margin:0 0 24px;font-size:17px;line-height:1.5;color:var(--muted);}");
            html.Append(".card{background:var(--card);border:1px solid var(--border);border-radius:16px;padding:22px 24px;margin-bottom:16px;}");
            html.Append(".card-title{font-size:12px;font-weight:700;letter-spacing:0.08em;text-transform:uppercase;color:var(--muted);margin:0 0 14px;}");
            html.Append(".goal-list{display:flex;flex-direction:column;gap:10px;}");
            html.Append(".goal{display:flex;align-items:flex-start;gap:12px;padding:10px 12px;border-radius:10px;background:rgba(255,255,255,0.03);border:1px solid rgba(255,255,255,0.05);cursor:pointer;font-size:16px;line-height:1.4;transition:background 0.15s ease;}");
            html.Append(".goal:hover{background:rgba(255,255,255,0.06);}");
            html.Append(".goal input{margin-top:3px;width:18px;height:18px;accent-color:var(--green);cursor:pointer;}");
            html.Append(".goal.done span{text-decoration:line-through;color:var(--muted);}");
            html.Append(".empty-goals{color:var(--muted);font-size:15px;line-height:1.5;}");
            html.Append(".stats{display:grid;grid-template-columns:repeat(4,1fr);gap:12px;margin-bottom:16px;}");
            html.Append(".stat{background:var(--card);border:1px solid var(--border);border-radius:14px;padding:16px;text-align:center;}");
            html.Append(".stat-value{font-size:24px;font-weight:700;letter-spacing:-0.02em;margin-bottom:4px;}");
            html.Append(".stat-label{font-size:12px;color:var(--muted);}");
            html.Append(".pills{display:flex;flex-wrap:wrap;gap:8px;}");
            html.Append(".cage-pill{display:inline-flex;align-items:center;gap:6px;padding:5px 10px;border-radius:999px;background:rgba(255,255,255,0.04);border:1px solid var(--border);font-size:12px;color:#d4d4d8;}");
            html.Append(".cage-pill .kind{font-size:10px;font-weight:800;color:#fca5a5;letter-spacing:0.06em;}");
            html.Append(".footer{margin-top:20px;font-size:13px;color:#6b6b76;text-align:center;}");
            html.Append("</style></head><body><main class=\"wrap\">");
            html.AppendFormat("<div class=\"badge\">Birdcage Active · {0}</div>", targetEscaped);
            html.AppendFormat("<h1>{0}</h1>", headline);
            html.AppendFormat("<p class=\"subtitle\">{0}</p>", subtitle);
            html.Append("<section class=\"card\"><div class=\"card-title\">Your Actual Goals For Today</div>");
            html.Append(goalsMarkup.ToString());
            html.Append("</section>");
            html.Append("<section class=\"stats\">");
            html.AppendFormat("<div class=\"stat\"><div class=\"stat-value\">{0}</div><div class=\"stat-label\">Focused today</div></div>", focusTime);
            html.AppendFormat("<div class=\"stat\"><div class=\"stat-value\">{0}</div><div class=\"stat-label\">Peeks caught</div></div>", peeks);
            html.AppendFormat("<div class=\"stat\"><div class=\"stat-value\">{0}</div><div class=\"stat-label\">Apps arrested</div></div>", appsArrested);
            html.AppendFormat("<div class=\"stat\"><div class=\"stat-value\">{0}</div><div class=\"stat-label\">Urges defeated</div></div>", resisted);
            html.Append("</section>");
            if (cagedPills.Length > 0)
            {
                html.Append("<section class=\"card\"><div class=\"card-title\">Currently Locked In The Cage</div><div class=\"pills\">");
                html.Append(cagedPills.ToString());
                html.Append("</div></section>");
            }
            html.Append("<p class=\"footer\">Close this tab (Ctrl+W) and get back to what you were doing. Really desperate? Face the Walk of Shame or pull the Master Switch in the system tray.</p>");
            html.Append("</main><script>");
            html.Append("async function toggleGoal(id, el){el.closest('.goal').classList.toggle('done', el.checked);try{await fetch('/toggle-goal?id='+encodeURIComponent(id),{method:'POST'});}catch(_){}}");
            html.Append("</script></body></html>");
            return html.ToString();
        }
    }
}

