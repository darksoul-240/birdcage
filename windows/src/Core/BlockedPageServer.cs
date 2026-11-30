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
            double focusSecondsVal = snapshot.CurrentFocusSeconds(null);
            string focusTime = HtmlEscape(DurationFormatter.Short(focusSecondsVal));
            int peeks = snapshot.Stats != null ? snapshot.Stats.PeeksBlocked : 0;
            int appsArrested = snapshot.Stats != null ? snapshot.Stats.AppsArrested : 0;
            int resisted = snapshot.Stats != null ? snapshot.Stats.UnblockAttemptsAbandoned : 0;
            int cowardPulls = snapshot.Stats != null ? snapshot.Stats.CowardPulls : 0;
            long estimatedSavedSeconds = (long)(focusSecondsVal + (peeks + appsArrested) * 180 + resisted * 300);

            StringBuilder goalsMarkup = new StringBuilder();
            if (snapshot.Goals == null || snapshot.Goals.Count == 0)
            {
                goalsMarkup.Append("<div class=\"empty-goals\">[ NO OBJECTIVES LOGGED ] Click the Birdcage tray icon and record what actually matters today.</div>");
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
                        "<label class=\"goal {0}\"><input type=\"checkbox\" {1} onchange=\"toggleGoal('{2}', this)\" /><span class=\"goal-text\">{3}</span><span class=\"goal-status\">{4}</span></label>",
                        doneClass,
                        checkAttr,
                        escapedId,
                        escapedText,
                        goal.Done ? "CLEARED" : "OPEN"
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
                    string kindTag = t.Kind == TargetKind.Application ? "APP" : (t.Pattern.Contains("/") ? "WATCH" : "HOSTS");
                    string kindClass = t.Kind == TargetKind.Application ? "kind-app" : (t.Pattern.Contains("/") ? "kind-watch" : "kind-hosts");
                    cagedPills.AppendFormat(
                        "<span class=\"cage-pill\"><span class=\"kind {0}\">{1}</span><span>{2}</span></span>",
                        kindClass,
                        kindTag,
                        HtmlEscape(t.Pattern)
                    );
                }
            }

            StringBuilder html = new StringBuilder();
            html.Append("<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\" />");
            html.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />");
            html.AppendFormat("<title>BIRDCAGE PANOPTICON // {0} INTERCEPTED</title>", targetEscaped);
            html.Append("<style>");
            html.Append(":root{color-scheme:dark;--bg:#0B0C0E;--panel:#13151A;--panel2:#0F1014;--border:#2A2D34;--text:#F0F2F5;--muted:#9A9EAF;--dim:#555968;--red:#EF4444;--amber:#F59E0B;--green:#10B981;--blue:#38BDF8;--mono:'Cascadia Mono','Consolas','Courier New',monospace;--sans:'Segoe UI Variable','Segoe UI',system-ui,sans-serif;}");
            html.Append("*{box-sizing:border-box;}");
            html.Append("@keyframes gridDrift{0%{background-position:0 0,0 0;}100%{background-position:48px 48px,48px 48px;}}");
            html.Append("@keyframes pulseLed{0%,100%{opacity:1;box-shadow:0 0 10px var(--red);}50%{opacity:.45;box-shadow:0 0 3px var(--red);}}");
            html.Append("body{margin:0;min-height:100vh;background-color:var(--bg);background-image:radial-gradient(circle at 50% 0%,rgba(239,68,68,0.16) 0%,rgba(11,12,14,0) 55%),linear-gradient(to right,rgba(255,255,255,0.025) 1px,transparent 1px),linear-gradient(to bottom,rgba(255,255,255,0.025) 1px,transparent 1px);background-size:100% 100%,48px 48px,48px 48px;animation:gridDrift 24s linear infinite;color:var(--text);font-family:var(--sans);display:flex;align-items:center;justify-content:center;padding:28px;position:relative;overflow-x:hidden;}");
            html.Append("body::after{content:'';position:fixed;inset:0;pointer-events:none;background:repeating-linear-gradient(0deg,rgba(0,0,0,0.18) 0px,rgba(0,0,0,0.18) 1px,transparent 1px,transparent 3px);opacity:.45;}");
            html.Append(".wrap{width:100%;max-width:780px;position:relative;z-index:1;border:1px solid var(--border);background:rgba(19,21,26,0.92);border-radius:6px;box-shadow:0 24px 80px rgba(0,0,0,0.75);overflow:hidden;}");
            html.Append(".top-strip{display:flex;align-items:center;justify-content:space-between;gap:12px;padding:10px 18px;background:repeating-linear-gradient(-45deg,rgba(239,68,68,0.16),rgba(239,68,68,0.16) 10px,rgba(11,12,14,0.9) 10px,rgba(11,12,14,0.9) 20px);border-bottom:1px solid rgba(239,68,68,0.45);font-family:var(--mono);font-size:11px;font-weight:700;letter-spacing:0.12em;text-transform:uppercase;}");
            html.Append(".top-left{display:flex;align-items:center;gap:8px;color:#FCA5A5;}");
            html.Append(".led{width:8px;height:8px;border-radius:50%;background:var(--red);animation:pulseLed 1.4s infinite;}");
            html.Append(".offending{background:rgba(239,68,68,0.18);border:1px solid var(--red);color:#FFF;padding:3px 10px;border-radius:3px;font-family:var(--mono);font-size:11px;max-width:340px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;}");
            html.Append(".inner{padding:26px 28px 22px;}");
            html.Append("h1{margin:0 0 10px;font-size:clamp(26px,4.5vw,38px);line-height:1.08;letter-spacing:-0.025em;font-weight:800;}");
            html.Append(".subtitle{margin:0 0 22px;font-size:15.5px;line-height:1.55;color:var(--muted);}");
            html.Append(".telemetry{display:grid;grid-template-columns:repeat(4,1fr);gap:10px;margin-bottom:18px;}");
            html.Append(".stat{background:var(--panel2);border:1px solid var(--border);border-radius:4px;padding:12px 10px;text-align:center;}");
            html.Append(".stat.shame{border-color:rgba(239,68,68,0.4);background:rgba(239,68,68,0.08);}");
            html.Append(".stat-value{font-family:var(--mono);font-size:20px;font-weight:700;color:var(--amber);margin-bottom:4px;font-variant-numeric:tabular-nums;}");
            html.Append(".stat.green .stat-value{color:var(--green);}");
            html.Append(".stat.shame .stat-value{color:var(--red);}");
            html.Append(".stat-label{font-family:var(--mono);font-size:9.5px;letter-spacing:0.08em;text-transform:uppercase;color:var(--dim);}");
            html.Append(".card{background:var(--panel2);border:1px solid var(--border);border-radius:4px;padding:16px 18px;margin-bottom:14px;}");
            html.Append(".card-title{font-family:var(--mono);font-size:10px;font-weight:700;letter-spacing:0.12em;text-transform:uppercase;color:var(--dim);margin:0 0 12px;display:flex;justify-content:space-between;align-items:center;}");
            html.Append(".goal-list{display:flex;flex-direction:column;gap:8px;}");
            html.Append(".goal{display:flex;align-items:center;gap:12px;padding:10px 12px;border-radius:3px;background:rgba(255,255,255,0.02);border:1px solid var(--border);cursor:pointer;font-size:14.5px;transition:border-color .15s,background .15s;}");
            html.Append(".goal:hover{background:rgba(255,255,255,0.045);border-color:#3A3F4B;}");
            html.Append(".goal input{width:17px;height:17px;accent-color:var(--green);cursor:pointer;margin:0;}");
            html.Append(".goal-text{flex:1;}");
            html.Append(".goal-status{font-family:var(--mono);font-size:9.5px;font-weight:700;padding:2px 6px;border-radius:2px;background:rgba(245,158,11,0.14);color:var(--amber);}");
            html.Append(".goal.done .goal-text{text-decoration:line-through;color:var(--dim);}");
            html.Append(".goal.done .goal-status{background:rgba(16,185,129,0.14);color:var(--green);}");
            html.Append(".empty-goals{font-family:var(--mono);color:var(--muted);font-size:12.5px;line-height:1.5;}");
            html.Append(".pills{display:flex;flex-wrap:wrap;gap:7px;}");
            html.Append(".cage-pill{display:inline-flex;align-items:center;gap:6px;padding:4px 9px;border-radius:3px;background:var(--panel);border:1px solid var(--border);font-family:var(--mono);font-size:11px;color:var(--text);}");
            html.Append(".cage-pill .kind{font-size:9px;font-weight:800;letter-spacing:0.06em;padding:1px 4px;border-radius:2px;}");
            html.Append(".kind-hosts{background:rgba(245,158,11,0.18);color:var(--amber);}");
            html.Append(".kind-watch{background:rgba(56,189,248,0.18);color:var(--blue);}");
            html.Append(".kind-app{background:rgba(239,68,68,0.18);color:var(--red);}");
            html.Append(".footer{padding:12px 18px;border-top:1px solid var(--border);background:var(--panel);font-family:var(--mono);font-size:11px;color:var(--dim);display:flex;justify-content:space-between;align-items:center;gap:12px;flex-wrap:wrap;}");
            html.Append("@media(max-width:620px){.telemetry{grid-template-columns:repeat(2,1fr);}}");
            html.Append("</style></head><body><main class=\"wrap\">");
            html.Append("<div class=\"top-strip\"><div class=\"top-left\"><span class=\"led\"></span><span>PANOPTICON CONTAINMENT // INTERCEPTED</span></div>");
            html.AppendFormat("<div class=\"offending\" title=\"{0}\">TARGET: {0}</div></div>", targetEscaped);
            html.Append("<div class=\"inner\">");
            html.AppendFormat("<h1>{0}</h1>", headline);
            html.AppendFormat("<p class=\"subtitle\">{0}</p>", subtitle);
            html.Append("<section class=\"telemetry\">");
            html.AppendFormat("<div class=\"stat green\"><div class=\"stat-value\" id=\"liveFocus\" data-sec=\"{1}\">{0}</div><div class=\"stat-label\">Locked Focus</div></div>", focusTime, (long)focusSecondsVal);
            html.AppendFormat("<div class=\"stat\"><div class=\"stat-value\" id=\"liveSaved\" data-sec=\"{0}\">0m</div><div class=\"stat-label\">Est. Time Saved</div></div>", estimatedSavedSeconds);
            html.AppendFormat("<div class=\"stat\"><div class=\"stat-value\">{0} / {1}</div><div class=\"stat-label\">Peeks / Apps arrested</div></div>", peeks, appsArrested);
            html.AppendFormat("<div class=\"stat shame\"><div class=\"stat-value\">{0} / {1}</div><div class=\"stat-label\">Resisted / Coward</div></div>", resisted, cowardPulls);
            html.Append("</section>");
            html.Append("<section class=\"card\"><div class=\"card-title\"><span>MISSION OBJECTIVES (CLICK TO UPDATE)</span><span>SYNCED LIVE</span></div>");
            html.Append(goalsMarkup.ToString());
            html.Append("</section>");
            if (cagedPills.Length > 0)
            {
                html.Append("<section class=\"card\"><div class=\"card-title\"><span>ACTIVE CONTAINMENT PERIMETER</span><span>ARMED</span></div><div class=\"pills\">");
                html.Append(cagedPills.ToString());
                html.Append("</div></section>");
            }
            html.Append("</div>");
            html.Append("<div class=\"footer\"><span>CLOSE TAB [CTRL+W] AND RETURN TO WORK</span><span>Tray: Walk of Shame or Master Switch</span></div>");
            html.Append("</main><script>");
            html.Append("function fmt(s){s=Math.max(0,Math.floor(s));var h=Math.floor(s/3600),m=Math.floor((s%3600)/60),sec=s%60;return h>0?h+'h '+String(m).padStart(2,'0')+'m '+String(sec).padStart(2,'0')+'s':m+'m '+String(sec).padStart(2,'0')+'s';}");
            html.Append("var fEl=document.getElementById('liveFocus'),sEl=document.getElementById('liveSaved');");
            html.Append("var fSec=parseInt(fEl.getAttribute('data-sec')||'0',10),sSec=parseInt(sEl.getAttribute('data-sec')||'0',10);");
            html.Append("function tick(){fEl.textContent=fmt(fSec);sEl.textContent=fmt(sSec);fSec++;sSec++;}tick();setInterval(tick,1000);");
            html.Append("async function toggleGoal(id,el){var lbl=el.closest('.goal');lbl.classList.toggle('done',el.checked);var st=lbl.querySelector('.goal-status');if(st)st.textContent=el.checked?'CLEARED':'OPEN';try{await fetch('/toggle-goal?id='+encodeURIComponent(id),{method:'POST'});}catch(_){}}");
            html.Append("</script></body></html>");
            return html.ToString();
        }
    }
}

