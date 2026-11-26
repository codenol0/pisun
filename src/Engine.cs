// MyVPN engine configs.
//   sing-box: TUN, per-process exclusions, RU rules, DNS, Hysteria2.
//   xray:     VLESS-Reality (sing-box's Reality client is not compatible with Xray 26 servers),
//             sing-box hands proxy traffic to xray over a local SOCKS port.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;

namespace Pisun
{
    public static class Engine
    {
        public const int XraySocksPort = 10870;
        public const int ClashPort = 9097;
        const string GitHubRuleSets = "https://raw.githubusercontent.com/SagerNet/";

        static Dictionary<string, object> D(params object[] kv)
        {
            var d = new Dictionary<string, object>();
            for (int i = 0; i < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1];
            return d;
        }

        static string Json(object o) { return new JavaScriptSerializer().Serialize(o); }

        public static bool NeedsXray(ServerInfo s) { return s.Type == "vless"; }

        // Rule sets are mirrored on our own server next to the subscription (/geo/*.srs);
        // fall back to GitHub through the proxy for foreign subscriptions.
        public static string RuleSetBase(string source)
        {
            Uri u;
            if (Uri.TryCreate((source ?? "").Trim(), UriKind.Absolute, out u) && u.Scheme == "https")
                return "https://" + u.Authority + "/geo/";
            return null;
        }

        // Returns the mirror base URL only if it really serves the rule-sets, else "" (then GitHub via the proxy is used).
        public static string ProbeMirror(string source)
        {
            string b = RuleSetBase(source);
            if (b == null) return "";
            try
            {
                var req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(b + "geoip-ru.srs");
                req.Method = "HEAD"; req.Proxy = null; req.Timeout = 6000; req.UserAgent = "pisun/1.0";
                using (var r = (System.Net.HttpWebResponse)req.GetResponse())
                    return r.StatusCode == System.Net.HttpStatusCode.OK ? b : "";
            }
            catch { return ""; }
        }

        public static string XrayConfig(ServerInfo s)
        {
            var reality = D("serverName", s.Sni == "" ? s.Host : s.Sni,
                            "fingerprint", s.Fingerprint == "" ? "safari" : s.Fingerprint,
                            "publicKey", s.PublicKey, "shortId", s.ShortId);
            var stream = D("network", "tcp", "security", s.Security == "" ? "none" : s.Security);
            if (s.Security == "reality") stream["realitySettings"] = reality;
            else if (s.Security == "tls") stream["tlsSettings"] = D("serverName", reality["serverName"], "fingerprint", reality["fingerprint"]);
            var user = D("id", s.Secret, "encryption", "none");
            if (s.Flow != "") user["flow"] = s.Flow;
            var cfg = D(
                "log", D("loglevel", "warning", "access", "none"),
                "inbounds", new object[] { D("listen", "127.0.0.1", "port", XraySocksPort, "protocol", "socks",
                                             "settings", D("udp", true, "auth", "noauth")) },
                "outbounds", new object[] { D("protocol", "vless", "tag", "proxy",
                    "settings", D("vnext", new object[] { D("address", s.Host, "port", s.Port, "users", new object[] { user }) }),
                    "streamSettings", stream) });
            return Json(cfg);
        }

        static object SingBoxProxyOutbound(ServerInfo s)
        {
            if (NeedsXray(s))
                return D("type", "socks", "tag", "proxy", "server", "127.0.0.1", "server_port", XraySocksPort, "version", "5");
            var tls = D("enabled", true, "server_name", s.Sni == "" ? s.Host : s.Sni, "alpn", new[] { "h3" });
            if (s.Insecure) tls["insecure"] = true;
            return D("type", "hysteria2", "tag", "proxy", "server", s.Host, "server_port", s.Port,
                     "password", s.Secret, "tls", tls);
        }

        // tun=false gives a local mixed proxy on 127.0.0.1:2080 instead of TUN (used for self-tests).
        public static string SingBoxConfig(ServerInfo s, IList<string> excluded, bool ruDirect,
                                           string ruleSetBase, string clashSecret, bool tun)
        {
            // Windows process names are case-insensitive, sing-box compares exactly: add common casings.
            var procMatch = new List<string>();
            foreach (var raw in excluded)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string p = raw.Trim();
                foreach (var v in new[] { p, p.ToLowerInvariant(), char.ToUpperInvariant(p[0]) + p.Substring(1).ToLowerInvariant() })
                    if (!procMatch.Contains(v)) procMatch.Add(v);
            }

            var routeRules = new List<object>
            {
                D("action", "sniff"),
                D("protocol", "dns", "action", "hijack-dns"),
            };
            // Never loop the engine's own connections to the server back into the tunnel.
            var self = new List<string> { "xray.exe", "sing-box.exe" };
            routeRules.Add(D("process_name", self, "outbound", "direct"));
            if (System.Net.IPAddress.TryParse(s.Host, out _ip))
                routeRules.Add(D("ip_cidr", new[] { s.Host + (s.Host.Contains(":") ? "/128" : "/32") }, "outbound", "direct"));
            else
                routeRules.Add(D("domain", new[] { s.Host }, "outbound", "direct"));
            routeRules.Add(D("ip_is_private", true, "outbound", "direct"));

            var dnsRules = new List<object>();
            if (procMatch.Count > 0)
            {
                dnsRules.Add(D("process_name", procMatch, "server", "local"));
                routeRules.Add(D("process_name", procMatch, "outbound", "direct"));
            }

            var ruleSets = new List<object>();
            if (ruDirect)
            {
                bool own = ruleSetBase != null;
                string ip = own ? ruleSetBase + "geoip-ru.srs" : GitHubRuleSets + "sing-geoip/rule-set/geoip-ru.srs";
                string site = own ? ruleSetBase + "geosite-category-ru.srs" : GitHubRuleSets + "sing-geosite/rule-set/geosite-category-ru.srs";
                foreach (var rs in new[] { new[] { "geoip-ru", ip }, new[] { "geosite-category-ru", site } })
                    ruleSets.Add(D("type", "remote", "tag", rs[0], "format", "binary", "url", rs[1],
                                   "download_detour", own ? "direct" : "proxy", "update_interval", "24h"));
                dnsRules.Add(D("rule_set", new[] { "geosite-category-ru" }, "server", "local"));
                routeRules.Add(D("rule_set", new[] { "geoip-ru", "geosite-category-ru" }, "outbound", "direct"));
            }

            object inbound = tun
                ? D("type", "tun", "tag", "tun-in", "interface_name", "pisun",
                    "address", new[] { "172.19.0.1/30", "fdfe:dcba:9876::1/126" },
                    "mtu", 1400, "auto_route", true, "strict_route", true, "stack", "mixed")
                : D("type", "mixed", "tag", "mixed-in", "listen", "127.0.0.1", "listen_port", 2080);

            var route = D("rules", routeRules, "final", "proxy", "auto_detect_interface", true,
                          "find_process", true, "default_domain_resolver", "local");
            if (ruleSets.Count > 0) route["rule_set"] = ruleSets;

            var cfg = D(
                "log", D("level", "warn", "timestamp", true),
                "dns", D(
                    "servers", new object[]
                    {
                        D("type", "https", "tag", "remote", "server", "1.1.1.1", "detour", "proxy"),
                        D("type", "udp", "tag", "local", "server", "77.88.8.8"),
                    },
                    "rules", dnsRules, "final", "remote", "strategy", "ipv4_only"),
                "inbounds", new[] { inbound },
                "outbounds", new[] { SingBoxProxyOutbound(s), D("type", "direct", "tag", "direct") },
                "route", route,
                "experimental", D(
                    "cache_file", D("enabled", true, "path", "cache.db"),
                    "clash_api", D("external_controller", "127.0.0.1:" + ClashPort, "secret", clashSecret)));
            return Json(cfg);
        }

        static System.Net.IPAddress _ip;
    }
}
