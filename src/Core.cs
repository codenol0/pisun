// pisun core: settings (DPAPI-encrypted), subscription parsing.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

namespace Pisun
{
    public class Settings
    {
        public string Source = "";                 // subscription URL or pasted links
        public string SelectedServer = "";
        public bool RuDirect = true;
        public List<string> Excluded = new List<string> { "Discord.exe" };
        public List<ServerInfo> Servers = new List<ServerInfo>();
        public string TrafficInfo = "";            // from #subscription-userinfo
        public string RuleSetMirror = "";          // "https://host/geo/" if the subscription server mirrors rule-sets

        public static string Dir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "pisun"); }
        }
        // Settings hold the subscription link and server keys, so they are encrypted with Windows DPAPI
        // (CurrentUser scope): only this Windows account on this PC can read them.
        static string FilePath { get { return Path.Combine(Dir, "settings.dat"); } }
        static readonly byte[] Entropy = Encoding.UTF8.GetBytes("pisun-settings-v1");

        static Settings Parse(string json)
        {
            var s = new JavaScriptSerializer().Deserialize<Settings>(json);
            if (s == null) return null;
            if (s.Excluded == null) s.Excluded = new List<string>();
            if (s.Servers == null) s.Servers = new List<ServerInfo>();
            return s;
        }

        public static Settings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    byte[] plain = System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(FilePath), Entropy,
                        System.Security.Cryptography.DataProtectionScope.CurrentUser);
                    var s = Parse(Encoding.UTF8.GetString(plain));
                    if (s != null) return s;
                }
            }
            catch { }
            // migrate plaintext settings from older builds, then delete them
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            foreach (var old in new[] { Path.Combine(Dir, "settings.json"), Path.Combine(appData, "MyVPN", "settings.json") })
            {
                try
                {
                    if (!File.Exists(old)) continue;
                    var s = Parse(File.ReadAllText(old, Encoding.UTF8));
                    if (s == null) continue;
                    s.Save();
                    foreach (var o in new[] { Path.Combine(Dir, "settings.json"), Path.Combine(appData, "MyVPN", "settings.json") })
                        try { File.Delete(o); } catch { }
                    try { Directory.Delete(Path.Combine(appData, "MyVPN"), true); } catch { }
                    return s;
                }
                catch { }
            }
            return new Settings();
        }

        // Made-up data for screenshots (203.0.113.0/24 is a documentation-only range).
        public static Settings Demo()
        {
            return new Settings
            {
                Source = "https://example.com/sub/demo",
                SelectedServer = "Amsterdam",
                Excluded = new List<string> { "Discord.exe", "steam.exe", "qbittorrent.exe" },
                Servers = new List<ServerInfo>
                {
                    new ServerInfo { Name = "Amsterdam", Type = "vless", Host = "203.0.113.24" },
                    new ServerInfo { Name = "Amsterdam UDP", Type = "hysteria2", Host = "203.0.113.24" },
                },
                TrafficInfo = "Всего через VPN: 41,7 ГБ (↓ 39,2 ГБ, ↑ 2,5 ГБ)",
            };
        }

        public void Save()
        {
            Directory.CreateDirectory(Dir);
            byte[] enc = System.Security.Cryptography.ProtectedData.Protect(
                Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(this)), Entropy,
                System.Security.Cryptography.DataProtectionScope.CurrentUser);
            string tmp = FilePath + ".tmp";
            File.WriteAllBytes(tmp, enc);
            if (File.Exists(FilePath)) File.Delete(FilePath);
            File.Move(tmp, FilePath);
        }
    }

    public class ServerInfo
    {
        public string Name = "";
        public string Type = "";       // vless | hysteria2
        public string Host = "";
        public int Port = 443;
        public string Secret = "";     // uuid or password
        public string Sni = "";
        public string Flow = "";
        public string Fingerprint = "";
        public string PublicKey = "";
        public string ShortId = "";
        public string Security = "";
        public bool Insecure = false;

        public override string ToString() { return Name + "  (" + Type + ")"; }
    }

    public static class Subscription
    {
        public class Result
        {
            public List<ServerInfo> Servers = new List<ServerInfo>();
            public string TrafficInfo = "";
        }

        public static Result Load(string source)
        {
            source = (source ?? "").Trim();
            string body;
            if (source.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                source.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288;
                var req = (HttpWebRequest)WebRequest.Create(source);
                req.UserAgent = "pisun/1.0";
                req.Timeout = 20000;
                // Fetch directly (not through a possibly half-configured system proxy).
                req.Proxy = null;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    body = sr.ReadToEnd();
                    string hdr = resp.Headers["subscription-userinfo"];
                    if (!string.IsNullOrEmpty(hdr)) body = "#subscription-userinfo: " + hdr + "\n" + body;
                }
            }
            else body = source;

            if (!body.Contains("://"))
            {
                try { body = Encoding.UTF8.GetString(Convert.FromBase64String(body.Trim())); } catch { }
            }

            var res = new Result();
            foreach (var raw in body.Split('\n'))
            {
                string line = raw.Trim();
                if (line.StartsWith("#subscription-userinfo:", StringComparison.OrdinalIgnoreCase))
                {
                    res.TrafficInfo = FormatUserInfo(line.Substring(line.IndexOf(':') + 1));
                    continue;
                }
                ServerInfo s = null;
                try { s = ParseLink(line); } catch { }
                if (s != null) res.Servers.Add(s);
            }
            return res;
        }

        static string FormatUserInfo(string v)
        {
            long up = 0, down = 0, total = 0;
            foreach (var part in v.Split(';'))
            {
                var kv = part.Split('=');
                if (kv.Length != 2) continue;
                long n; long.TryParse(kv[1].Trim(), out n);
                switch (kv[0].Trim().ToLowerInvariant())
                {
                    case "upload": up = n; break;
                    case "download": down = n; break;
                    case "total": total = n; break;
                }
            }
            string s = "Всего через VPN: " + Fmt.Bytes(up + down) + " (↓ " + Fmt.Bytes(down) + ", ↑ " + Fmt.Bytes(up) + ")";
            if (total > 0) s += " из " + Fmt.Bytes(total);
            return s;
        }

        static Dictionary<string, string> Query(string q)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in q.TrimStart('?').Split('&'))
            {
                if (p.Length == 0) continue;
                int i = p.IndexOf('=');
                if (i < 0) d[Uri.UnescapeDataString(p)] = "";
                else d[Uri.UnescapeDataString(p.Substring(0, i))] = Uri.UnescapeDataString(p.Substring(i + 1).Replace('+', ' '));
            }
            return d;
        }

        static string Get(Dictionary<string, string> d, string k)
        {
            string v; return d.TryGetValue(k, out v) ? v : "";
        }

        public static ServerInfo ParseLink(string link)
        {
            string scheme;
            if (link.StartsWith("vless://")) scheme = "vless";
            else if (link.StartsWith("hysteria2://")) scheme = "hysteria2";
            else if (link.StartsWith("hy2://")) scheme = "hysteria2";
            else return null;

            string rest = link.Substring(link.IndexOf("://") + 3);
            string name = "";
            int hash = rest.IndexOf('#');
            if (hash >= 0) { name = Uri.UnescapeDataString(rest.Substring(hash + 1)); rest = rest.Substring(0, hash); }
            string query = "";
            int qm = rest.IndexOf('?');
            if (qm >= 0) { query = rest.Substring(qm + 1); rest = rest.Substring(0, qm); }
            rest = rest.TrimEnd('/');
            int at = rest.LastIndexOf('@');
            if (at < 0) return null;
            string user = Uri.UnescapeDataString(rest.Substring(0, at));
            string hostport = rest.Substring(at + 1);
            string host; int port = 443;
            if (hostport.StartsWith("["))
            {
                int rb = hostport.IndexOf(']');
                host = hostport.Substring(1, rb - 1);
                if (rb + 2 < hostport.Length) port = int.Parse(hostport.Substring(rb + 2).Split(',')[0]);
            }
            else
            {
                int c = hostport.LastIndexOf(':');
                if (c >= 0) { host = hostport.Substring(0, c); port = int.Parse(hostport.Substring(c + 1).Split(',')[0]); }
                else host = hostport;
            }
            var q = Query(query);
            var s = new ServerInfo
            {
                Type = scheme, Host = host, Port = port, Secret = user,
                Sni = Get(q, "sni"), Flow = Get(q, "flow"), Fingerprint = Get(q, "fp"),
                PublicKey = Get(q, "pbk"), ShortId = Get(q, "sid"), Security = Get(q, "security"),
                Insecure = Get(q, "insecure") == "1",
            };
            if (s.Sni == "") s.Sni = Get(q, "peer");
            s.Name = name != "" ? name : (scheme + " " + host);
            return s;
        }
    }

    public static class Fmt
    {
        public static string Bytes(long b)
        {
            if (b >= 1L << 30) return (b / (double)(1L << 30)).ToString("0.00") + " ГБ";
            if (b >= 1L << 20) return (b / (double)(1L << 20)).ToString("0.0") + " МБ";
            if (b >= 1L << 10) return (b / 1024.0).ToString("0") + " КБ";
            return b + " Б";
        }
    }
}
