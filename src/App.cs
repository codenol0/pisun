// pisun — WPF shell: window, tray, engines (sing-box + xray), exit-IP check, exclusions.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using WF = System.Windows.Forms;
using SD = System.Drawing;

namespace Pisun
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            // Self-test: pisun.exe --gen <source> <out.json> <tun:0|1>
            if (args.Length == 4 && args[0] == "--gen")
            {
                var r = Subscription.Load(args[1]);
                if (r.Servers.Count == 0) { Console.Error.WriteLine("no servers"); return 1; }
                foreach (var s in r.Servers)
                {
                    string path = args[2].Replace(".json", "-" + s.Type + ".json");
                    File.WriteAllText(path, Engine.SingBoxConfig(s, new List<string> { "Discord.exe" }, true,
                        Engine.RuleSetBase(args[1]), "test", args[3] == "1"));
                    Console.WriteLine(path);
                    if (Engine.NeedsXray(s)) File.WriteAllText(args[2].Replace(".json", "-xray.json"), Engine.XrayConfig(s));
                }
                return 0;
            }
            if (args.Length == 2 && args[0] == "--make-icon") { Brand.SaveIco(args[1]); return 0; }
            if (args.Length == 2 && args[0] == "--logo") { Brand.SavePreview(args[1]); return 0; }
            // Design check: pisun.exe --snapshot <dir>  -> renders every page/state to PNG
            if (args.Length == 2 && args[0] == "--snapshot")
            {
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.Resources = (ResourceDictionary)XamlReader.Parse(Theme.Resources);
                var w = new MainWindow(true);
                foreach (var shot in new[] { "home-off", "home-connecting", "home-on", "home-error", "excl", "sub" })
                    w.Snapshot(shot, System.IO.Path.Combine(args[1], shot + ".png"));
                return 0;
            }
            bool created;
            using (new Mutex(true, "pisun-single-instance", out created))
            {
                if (!created) { MessageBox.Show("pisun уже запущен — значок в трее.", "pisun"); return 0; }
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.Resources = (ResourceDictionary)XamlReader.Parse(Theme.Resources);
                var w = new MainWindow();
                w.Show();
                app.Run();
            }
            return 0;
        }
    }

    public class ExclItem
    {
        public string Name { get; set; }
        public string Title { get; set; }
        public string Initial { get; set; }
    }

    public class MainWindow : Window
    {
        readonly Settings settings;
        readonly string clashSecret = Guid.NewGuid().ToString("N");
        readonly bool motion = SystemParameters.ClientAreaAnimation;
        Process sb, xr;
        bool userStopped, quitting;
        int connectGen, tunRetries;
        volatile bool tunBusy;
        enum St { Off, Connecting, On, Error }
        St state = St.Off;

        readonly FrameworkElement root;
        WF.NotifyIcon tray;
        readonly DispatcherTimer statsTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        Storyboard orbitSpin, haloPulse;
        readonly StringBuilder logBuf = new StringBuilder();

        T N<T>(string name) where T : class { return (T)root.FindName(name); }

        static string BinDir { get { return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "bin"); } }
        static string SingBoxExe { get { return System.IO.Path.Combine(BinDir, "sing-box.exe"); } }
        static string XrayExe { get { return System.IO.Path.Combine(BinDir, "xray.exe"); } }
        static string WorkDir { get { return System.IO.Path.Combine(Settings.Dir, "run"); } }

        readonly bool snapshotMode;

        public void Snapshot(string shot, string file)
        {
            string tab = shot.StartsWith("home") ? "TabHome" : shot == "excl" ? "TabExcl" : "TabSub";
            N<RadioButton>(tab).IsChecked = true;
            if (shot == "home-off") SetState(St.Off, null);
            if (shot == "home-connecting") { SetState(St.Connecting, null); N<RotateTransform>("OrbitRot").Angle = 35; }
            if (shot == "home-on") { SetState(St.On, "Выход через 203.0.113.24"); ShowSession(155400000, 13000000); }
            if (shot == "home-error") SetState(St.Error, null);
            orbitSpin.Stop(); haloPulse.Stop();
            if (shot == "home-on") N<Ellipse>("Halo").Opacity = 0.2;
            if (shot == "sub") Log("Подписка обновлена, серверов: 2");
            root.Measure(new Size(Width, Height));
            root.Arrange(new Rect(0, 0, Width, Height));
            root.UpdateLayout();
            var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap((int)Width, (int)Height, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(root);
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
            using (var f = File.Create(file)) enc.Save(f);
        }

        public MainWindow() : this(false) { }

        public MainWindow(bool snapshot)
        {
            snapshotMode = snapshot;
            // screenshots for the README use made-up data, never the real settings
            settings = snapshot ? Settings.Demo() : Settings.Load();
            Title = "pisun";
            Width = 400; Height = 720;
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
            ResizeMode = ResizeMode.CanMinimize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            Icon = Brand.WindowIcon(false);

            root = (FrameworkElement)XamlReader.Parse(Layout.Main);
            Content = root;

            N<Grid>("TitleBar").MouseLeftButtonDown += (s, e) => DragMove();
            N<Button>("BtnMin").Click += (s, e) => HideToTray();
            N<Button>("BtnClose").Click += (s, e) => { if (sb != null) HideToTray(); else Quit(); };

            foreach (var t in new[] { "TabHome", "TabExcl", "TabSub" })
                N<RadioButton>(t).Checked += (s, e) => ShowPage(((FrameworkElement)s).Name);

            var power = N<Button>("BtnPower");
            power.Click += (s, e) => { if (sb != null || tunRetries > 0) Disconnect(); else Connect(); };
            power.GotKeyboardFocus += (s, e) => N<Ellipse>("FocusMark").Opacity = 1;
            power.LostKeyboardFocus += (s, e) => N<Ellipse>("FocusMark").Opacity = 0;
            power.MouseEnter += (s, e) => { if (state != St.On) N<Shape>("Track").Stroke = Res("Dim"); };
            power.MouseLeave += (s, e) => { if (state != St.On) N<Shape>("Track").Stroke = Res("Line"); };

            var ru = N<CheckBox>("ChkRu");
            ru.IsChecked = settings.RuDirect;
            ru.Checked += (s, e) => SetRu(true);
            ru.Unchecked += (s, e) => SetRu(false);

            var lst = N<ListBox>("LstExcl");
            lst.ItemTemplate = (DataTemplate)XamlReader.Parse(Layout.ExclRow);
            lst.AddHandler(Button.ClickEvent, new RoutedEventHandler((s, e) =>
            {
                var b = e.OriginalSource as Button;
                if (b != null && b.Tag is string) RemoveExcluded((string)b.Tag);
            }));
            N<Button>("BtnAddExe").Click += (s, e) => AddExe();
            N<Button>("BtnAddRunning").Click += (s, e) => AddRunning();

            N<TextBox>("TxtSource").Text = settings.Source;
            N<Button>("BtnRefresh").Click += (s, e) => RefreshSubscription(true);

            statsTimer.Tick += (s, e) => PollStats();
            BuildAnimations();
            FillServers();
            FillExcluded();
            N<TextBlock>("TxtTotal").Text = ShortTotal(settings.TrafficInfo);
            SetState(St.Off, null);
            if (snapshotMode) return;
            SetupTray();

            Loaded += (s, e) =>
            {
                KillStale();
                if (!File.Exists(SingBoxExe)) Log("Нет " + SingBoxExe + " — рядом с программой нужна папка bin с движками.");
                if (settings.Source.Trim() != "") RefreshSubscription(false);
            };
            Closing += (s, e) => { if (!quitting) { e.Cancel = true; if (sb != null) HideToTray(); else Quit(); } };
        }

        Brush Res(string key) { return (Brush)Application.Current.Resources[key]; }

        void ShowPage(string tab)
        {
            N<Grid>("PageHome").Visibility = tab == "TabHome" ? Visibility.Visible : Visibility.Collapsed;
            N<Grid>("PageExcl").Visibility = tab == "TabExcl" ? Visibility.Visible : Visibility.Collapsed;
            N<Grid>("PageSub").Visibility = tab == "TabSub" ? Visibility.Visible : Visibility.Collapsed;
        }

        // ---------- motion ----------
        void BuildAnimations()
        {
            var rot = N<RotateTransform>("OrbitRot");
            var spin = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1.1)) { RepeatBehavior = RepeatBehavior.Forever };
            orbitSpin = new Storyboard();
            Storyboard.SetTarget(spin, N<System.Windows.Shapes.Path>("Orbit"));
            Storyboard.SetTargetProperty(spin, new PropertyPath("RenderTransform.Angle"));
            orbitSpin.Children.Add(spin);

            var pulse = new DoubleAnimation(0.10, 0.24, TimeSpan.FromSeconds(2.4))
            { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() };
            haloPulse = new Storyboard();
            Storyboard.SetTarget(pulse, N<Ellipse>("Halo"));
            Storyboard.SetTargetProperty(pulse, new PropertyPath("Opacity"));
            haloPulse.Children.Add(pulse);
        }

        void Fade(UIElement el, double to, double ms)
        {
            if (!motion) { el.BeginAnimation(OpacityProperty, null); el.Opacity = to; return; }
            el.BeginAnimation(OpacityProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase() });
        }

        void SetState(St st, string sub)
        {
            state = st;
            var txt = N<TextBlock>("TxtState");
            var subT = N<TextBlock>("TxtSub");
            var orbit = N<System.Windows.Shapes.Path>("Orbit");
            var halo = N<Ellipse>("Halo");
            var track = N<Shape>("Track");
            var icon = N<System.Windows.Shapes.Path>("PowerIcon");
            var core = N<Ellipse>("Core");

            orbitSpin.Stop(); haloPulse.Stop();
            track.StrokeDashArray = null;
            switch (st)
            {
                case St.Off:
                    txt.Text = "Отключено"; txt.Foreground = Res("Text");
                    subT.Text = sub ?? "Нажмите на кольцо, чтобы включить";
                    Fade(orbit, 0, 150); Fade(halo, 0, 250);
                    track.Stroke = Res("Line"); icon.Stroke = Res("Muted"); core.Fill = Res("Surface");
                    N<TextBlock>("TxtDown").Text = "—"; N<TextBlock>("TxtUp").Text = "скачано / отправлено";
                    break;
                case St.Connecting:
                    txt.Text = "Подключение…"; txt.Foreground = Res("Text");
                    subT.Text = sub ?? "Запускаю движок и проверяю выход";
                    orbit.Opacity = 1; if (motion) orbitSpin.Begin();
                    Fade(halo, 0.12, 300);
                    track.Stroke = Res("Line"); icon.Stroke = Res("Accent"); core.Fill = Res("Surface");
                    break;
                case St.On:
                    txt.Text = "Подключено"; txt.Foreground = Res("Accent");
                    subT.Text = sub ?? "";
                    Fade(orbit, 0, 200);
                    track.Stroke = Res("Accent"); icon.Stroke = Res("Bg"); core.Fill = Res("Accent");
                    if (motion) haloPulse.Begin(); else halo.Opacity = 0.18;
                    break;
                case St.Error:
                    txt.Text = "Не подключено"; txt.Foreground = Res("Danger");
                    subT.Text = sub ?? "Подробности — вкладка «Подписка», журнал";
                    Fade(orbit, 0, 150); Fade(halo, 0, 250);
                    // monochrome: the error ring is dashed instead of red
                    track.Stroke = Res("Danger"); track.StrokeDashArray = new DoubleCollection { 1.2, 1.4 };
                    icon.Stroke = Res("Danger"); core.Fill = Res("Surface");
                    break;
            }
            var logo = st == St.On ? Res("Accent") : st == St.Error ? Res("Muted") : Res("Dim");
            N<System.Windows.Shapes.Path>("LogoBody").Stroke = logo;
            N<System.Windows.Shapes.Path>("LogoLine").Stroke = logo;
            bool on = st == St.On;
            if (tray != null)
            {
                tray.Icon = Brand.TrayIcon(on);
                tray.Text = on ? "pisun — подключено" : "pisun — отключено";
            }
            Icon = Brand.WindowIcon(on);
        }

        // ---------- log ----------
        // The log lives only in memory, and key material never shows up in it.
        string Redact(string line)
        {
            var secrets = new List<string>();
            foreach (var s in settings.Servers)
                secrets.AddRange(new[] { s.Secret, s.PublicKey, s.ShortId });
            string src = (settings.Source ?? "").Trim();
            secrets.Add(src);
            Uri u;
            if (Uri.TryCreate(src, UriKind.Absolute, out u) && u.AbsolutePath.Length > 1) secrets.Add(u.AbsolutePath.Trim('/'));
            foreach (var x in secrets.Where(x => !string.IsNullOrEmpty(x) && x.Length >= 6).Distinct().OrderByDescending(x => x.Length))
                line = line.Replace(x, "•••");
            return line;
        }

        void Log(string line)
        {
            if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke((Action)(() => Log(line))); return; }
            if (logBuf.Length > 60000) logBuf.Remove(0, 30000);
            logBuf.Append(DateTime.Now.ToString("HH:mm:ss ")).Append(Redact(line)).Append('\n');
            var t = N<TextBox>("TxtLog");
            t.Text = logBuf.ToString();
            t.ScrollToEnd();
        }

        // ---------- subscription ----------
        void RefreshSubscription(bool manual)
        {
            string src = N<TextBox>("TxtSource").Text.Trim();
            var status = N<TextBlock>("TxtSubStatus");
            if (src == "") { status.Text = "Вставьте ссылку выше."; return; }
            var btn = N<Button>("BtnRefresh");
            btn.IsEnabled = false; status.Text = "Обновляю…";
            ThreadPool.QueueUserWorkItem(_ =>
            {
                Subscription.Result r = null; string err = null, mirror = "";
                try { r = Subscription.Load(src); mirror = Engine.ProbeMirror(src); } catch (Exception ex) { err = ex.Message; }
                Dispatcher.BeginInvoke((Action)(() =>
                {
                    btn.IsEnabled = true;
                    if (err != null) { status.Text = "Не загрузилась: " + err; Log("Ошибка подписки: " + err); return; }
                    if (r.Servers.Count == 0) { status.Text = "В ссылке нет серверов."; return; }
                    settings.Source = src; settings.Servers = r.Servers; settings.RuleSetMirror = mirror;
                    if (r.TrafficInfo != "") settings.TrafficInfo = r.TrafficInfo;
                    settings.Save();
                    FillServers();
                    N<TextBlock>("TxtTotal").Text = ShortTotal(settings.TrafficInfo);
                    status.Text = "Серверов: " + r.Servers.Count + ". Обновлено в " + DateTime.Now.ToString("HH:mm");
                    if (manual) Log("Подписка обновлена, серверов: " + r.Servers.Count);
                }));
            });
        }

        static string ShortTotal(string info)
        {
            // "Всего через VPN: 86,6 МБ (↓ …)" -> "86,6 МБ"
            if (string.IsNullOrEmpty(info)) return "—";
            int c = info.IndexOf(':'), p = info.IndexOf('(');
            if (c < 0) return info;
            return (p > c ? info.Substring(c + 1, p - c - 1) : info.Substring(c + 1)).Trim();
        }

        void FillServers()
        {
            var panel = N<StackPanel>("ServerList");
            panel.Children.Clear();
            N<TextBlock>("TxtNoServers").Visibility = settings.Servers.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            int idx = Math.Max(0, settings.Servers.FindIndex(s => s.Name == settings.SelectedServer));
            for (int i = 0; i < settings.Servers.Count; i++)
            {
                var srv = settings.Servers[i];
                var sp = new StackPanel();
                sp.Children.Add(new TextBlock { Text = srv.Name, FontSize = 13.5 });
                sp.Children.Add(new TextBlock
                {
                    Text = srv.Type == "vless" ? "TCP · Reality — основной" : "UDP · Hysteria2 — быстрый запасной",
                    FontSize = 11.5, Foreground = Res("Muted"), Margin = new Thickness(0, 2, 0, 0)
                });
                var rb = new RadioButton
                {
                    Style = (Style)Application.Current.Resources["Pill"], GroupName = "srv", Content = sp,
                    Tag = srv, IsChecked = i == idx
                };
                AutomationPropertiesHelper(rb, srv.Name);
                rb.Checked += (s, e) =>
                {
                    var chosen = (ServerInfo)((RadioButton)s).Tag;
                    if (settings.SelectedServer == chosen.Name) return;
                    settings.SelectedServer = chosen.Name; settings.Save(); RestartIfConnected();
                };
                panel.Children.Add(rb);
            }
            if (settings.Servers.Count > 0 && settings.SelectedServer == "") settings.SelectedServer = settings.Servers[0].Name;
        }

        static void AutomationPropertiesHelper(DependencyObject d, string name)
        {
            System.Windows.Automation.AutomationProperties.SetName(d, name);
        }

        ServerInfo SelectedServer()
        {
            var s = settings.Servers.FirstOrDefault(x => x.Name == settings.SelectedServer);
            return s ?? settings.Servers.FirstOrDefault();
        }

        void SetRu(bool on)
        {
            if (settings.RuDirect == on) return;
            settings.RuDirect = on; settings.Save(); RestartIfConnected();
        }

        // ---------- exclusions ----------
        void FillExcluded()
        {
            var items = settings.Excluded.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).Select(n =>
            {
                string t = System.IO.Path.GetFileNameWithoutExtension(n);
                return new ExclItem
                {
                    Name = n,
                    Title = t.Length > 0 ? char.ToUpperInvariant(t[0]) + t.Substring(1) : n,
                    Initial = t.Length > 0 ? char.ToUpperInvariant(t[0]).ToString() : "?"
                };
            }).ToList();
            N<ListBox>("LstExcl").ItemsSource = items;
            N<TextBlock>("TxtExclEmpty").Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        void AddExcluded(IEnumerable<string> names)
        {
            bool changed = false;
            foreach (var n in names)
            {
                string name = System.IO.Path.GetFileName((n ?? "").Trim());
                if (name == "") continue;
                if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name += ".exe";
                if (settings.Excluded.Any(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase))) continue;
                settings.Excluded.Add(name); changed = true;
                Log("Исключение добавлено: " + name);
            }
            if (!changed) return;
            settings.Save(); FillExcluded(); RestartIfConnected();
        }

        void RemoveExcluded(string name)
        {
            settings.Excluded.RemoveAll(x => x == name);
            Log("Исключение убрано: " + name);
            settings.Save(); FillExcluded(); RestartIfConnected();
        }

        void AddExe()
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Программы (*.exe)|*.exe", Multiselect = true, Title = "Какие программы пускать мимо VPN" };
            if (dlg.ShowDialog(this) == true) AddExcluded(dlg.FileNames);
        }

        void AddRunning()
        {
            var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (p.SessionId == 0) continue;
                    string n = null;
                    try { n = System.IO.Path.GetFileName(p.MainModule.FileName); } catch { }
                    if (n == null) n = p.ProcessName + ".exe";
                    var low = n.ToLowerInvariant();
                    if (low == "sing-box.exe" || low == "xray.exe" || low == "pisun.exe") continue;
                    names.Add(n);
                }
                catch { }
            }
            var w = new Window
            {
                Owner = this, Width = 360, Height = 520, WindowStyle = WindowStyle.None, AllowsTransparency = true,
                Background = Brushes.Transparent, WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, UseLayoutRounding = true
            };
            var pr = (FrameworkElement)XamlReader.Parse(Layout.Picker);
            w.Content = pr;
            var filter = (TextBox)pr.FindName("PickFilter");
            var list = (ListBox)pr.FindName("PickList");
            Action fill = () =>
            {
                list.Items.Clear();
                foreach (var n in names)
                    if (n.IndexOf(filter.Text, StringComparison.OrdinalIgnoreCase) >= 0
                        && !settings.Excluded.Any(x => string.Equals(x, n, StringComparison.OrdinalIgnoreCase)))
                        list.Items.Add(n);
            };
            filter.TextChanged += (s, e) => fill();
            ((Grid)pr.FindName("PickBar")).MouseLeftButtonDown += (s, e) => w.DragMove();
            ((Button)pr.FindName("PickClose")).Click += (s, e) => w.Close();
            ((Button)pr.FindName("PickOk")).Click += (s, e) => { w.DialogResult = true; };
            list.MouseDoubleClick += (s, e) => { if (list.SelectedItem != null) w.DialogResult = true; };
            w.KeyDown += (s, e) => { if (e.Key == Key.Escape) w.Close(); };
            w.Loaded += (s, e) => filter.Focus();
            fill();
            if (w.ShowDialog() == true) AddExcluded(list.SelectedItems.Cast<string>().ToList());
        }

        // ---------- engines ----------
        void KillStale()
        {
            foreach (var name in new[] { "sing-box", "xray" })
                foreach (var p in Process.GetProcessesByName(name))
                {
                    try
                    {
                        string f = p.MainModule.FileName;
                        if (string.Equals(f, SingBoxExe, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(f, XrayExe, StringComparison.OrdinalIgnoreCase))
                        {
                            Log("Останавливаю оставшийся с прошлого раза " + name);
                            if (!SendCtrlC(p, 5000)) { p.Kill(); p.WaitForExit(3000); }
                        }
                    }
                    catch { }
                }
        }

        Process StartEngine(string exe, string args, string tag, string stdinConfig)
        {
            var psi = new ProcessStartInfo(exe, args)
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
                WorkingDirectory = WorkDir,
            };
            var p = new Process { StartInfo = psi, EnableRaisingEvents = true };
            DataReceivedEventHandler onLine = (s, e) =>
            {
                if (e.Data == null) return;
                // Windows has not released the previous TUN adapter yet -> retried in OnEngineExited
                if (e.Data.Contains("configure tun interface") || e.Data.Contains("create adapter")) tunBusy = true;
                Log("[" + tag + "] " + e.Data);
            };
            p.OutputDataReceived += onLine;
            p.ErrorDataReceived += onLine;
            p.Exited += (s, e) => Dispatcher.BeginInvoke((Action)(() => OnEngineExited(p, tag)));
            p.Start();
            p.BeginOutputReadLine(); p.BeginErrorReadLine();
            // the config (it holds the server keys) goes through stdin — it is never written to disk
            using (var w = new StreamWriter(p.StandardInput.BaseStream, new UTF8Encoding(false))) w.Write(stdinConfig);
            return p;
        }

        void Connect()
        {
            var srv = SelectedServer();
            if (srv == null) { N<RadioButton>("TabSub").IsChecked = true; N<TextBlock>("TxtSubStatus").Text = "Сначала добавьте подписку."; return; }
            bool needXray = Engine.NeedsXray(srv);
            foreach (var exe in needXray ? new[] { SingBoxExe, XrayExe } : new[] { SingBoxExe })
                if (!File.Exists(exe)) { SetState(St.Error, "Нет файла " + System.IO.Path.GetFileName(exe) + " в папке bin"); return; }
            try
            {
                Directory.CreateDirectory(WorkDir);
                userStopped = false;
                tunBusy = false;
                if (tunRetries == 0) SetState(St.Connecting, null);
                // old versions wrote configs with keys to disk — remove them
                foreach (var f in new[] { "config.json", "xray.json" })
                    try { File.Delete(System.IO.Path.Combine(WorkDir, f)); } catch { }
                if (needXray)
                    xr = StartEngine(XrayExe, "run -config stdin:", "xray", Engine.XrayConfig(srv));
                string json = Engine.SingBoxConfig(srv, settings.Excluded, settings.RuDirect,
                    string.IsNullOrEmpty(settings.RuleSetMirror) ? null : settings.RuleSetMirror, clashSecret, true);
                string lvl = Environment.GetEnvironmentVariable("PISUN_LOG");   // troubleshooting: PISUN_LOG=info|debug
                if (!string.IsNullOrEmpty(lvl)) json = json.Replace("\"level\":\"warn\"", "\"level\":\"" + lvl + "\"");
                sb = StartEngine(SingBoxExe, "run -c stdin -D \"" + WorkDir + "\" --disable-color", "sing-box", json);
                Log("Подключаюсь: " + srv.Name + ", исключений: " + settings.Excluded.Count + (settings.RuDirect ? ", RU напрямую" : ""));
                CheckExit(++connectGen, srv);
            }
            catch (Exception ex)
            {
                Log("Не удалось запустить: " + ex.Message);
                StopEngines();
                SetState(St.Error, "Не удалось запустить движок");
            }
        }

        // "Connected" is shown only once traffic really leaves through the tunnel.
        void CheckExit(int gen, ServerInfo srv)
        {
            IPAddress hostIp;
            bool hostIsIp = IPAddress.TryParse(srv.Host, out hostIp);
            ThreadPool.QueueUserWorkItem(_ =>
            {
                string ip = null, seen = null;
                for (int i = 0; i < 30 && ip == null; i++)   // up to ~45 s: a fresh TUN adapter can be slow
                {
                    Thread.Sleep(1500);
                    if (gen != connectGen) return;
                    try
                    {
                        var req = (HttpWebRequest)WebRequest.Create("https://ifconfig.me/ip");
                        req.Proxy = null; req.Timeout = 5000; req.UserAgent = "curl/8";
                        using (var resp = req.GetResponse())
                        using (var r = new StreamReader(resp.GetResponseStream()))
                        {
                            string t = r.ReadToEnd().Trim();
                            IPAddress a;
                            if (IPAddress.TryParse(t, out a))
                            {
                                seen = t;
                                // before TUN is up the request leaves directly: wait for the server's IP
                                if (!hostIsIp ? i >= 2 : t == srv.Host) ip = t;
                            }
                        }
                    }
                    catch { }
                }
                if (ip == null && seen != null)
                    Log("Выход " + seen + " — это не IP сервера, трафик идёт мимо туннеля.");
                Dispatcher.BeginInvoke((Action)(() =>
                {
                    if (gen != connectGen || sb == null) return;
                    if (ip != null)
                    {
                        tunRetries = 0;
                        SetState(St.On, "Выход через " + ip);
                        Log("Выход проверен: " + ip);
                        statsTimer.Start();
                    }
                    else
                    {
                        Log("За 45 секунд интернет через туннель не ответил.");
                        userStopped = true; StopEngines();
                        SetState(St.Error, "Сервер не отвечает. Попробуйте другой сервер");
                    }
                }));
            });
        }

        void OnEngineExited(Process p, string tag)
        {
            if (p != sb && p != xr) return;
            int code = 0; try { code = p.ExitCode; } catch { }
            if (userStopped) return;
            Log(tag + " завершился (код " + code + ").");
            StopEngines();
            if (tag == "sing-box" && tunBusy && tunRetries < 3)
            {
                tunRetries++;
                SetState(St.Connecting, "Windows освобождает сетевой адаптер, повтор " + tunRetries + " из 3");
                Log("Сетевой адаптер ещё занят, повторяю через 3 с (" + tunRetries + "/3)");
                var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
                t.Tick += (s, e) => { t.Stop(); if (sb == null && !userStopped) Connect(); };
                t.Start();
                return;
            }
            tunRetries = 0;
            SetState(St.Error, tunBusy ? "Сетевой адаптер занят. Подождите полминуты и попробуйте снова" : null);
        }

        // --- graceful stop: Ctrl+C lets sing-box remove its TUN adapter (a hard kill leaves it behind) ---
        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)] static extern bool AttachConsole(uint pid);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool FreeConsole();
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool SetConsoleCtrlHandler(IntPtr handler, bool add);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool GenerateConsoleCtrlEvent(uint ev, uint group);

        static bool SendCtrlC(Process p, int waitMs)
        {
            try
            {
                if (p.HasExited) return true;
                FreeConsole();
                if (!AttachConsole((uint)p.Id)) return false;
                SetConsoleCtrlHandler(IntPtr.Zero, true);   // don't let Ctrl+C reach pisun itself
                GenerateConsoleCtrlEvent(0, 0);
                bool done = p.WaitForExit(waitMs);
                FreeConsole();
                Thread.Sleep(50);
                SetConsoleCtrlHandler(IntPtr.Zero, false);
                return done;
            }
            catch { return false; }
        }

        void StopEngines()
        {
            connectGen++;
            statsTimer.Stop();
            var s1 = sb; var x1 = xr;
            sb = null; xr = null;
            foreach (var p in new[] { s1, x1 })
            {
                if (p == null) continue;
                try
                {
                    if (p.HasExited) continue;
                    if (!SendCtrlC(p, 5000)) { p.Kill(); p.WaitForExit(5000); }
                }
                catch { }
            }
        }

        void Disconnect()
        {
            userStopped = true;
            tunRetries = 0;
            StopEngines();
            SetState(St.Off, null);
            Log("Отключено");
        }

        void RestartIfConnected()
        {
            if (sb == null) return;
            Log("Настройки изменились — переподключаюсь");
            userStopped = true; StopEngines();
            Connect();
        }

        void PollStats()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + Engine.ClashPort + "/connections");
                    req.Proxy = null; req.Timeout = 1500;
                    req.Headers["Authorization"] = "Bearer " + clashSecret;
                    using (var resp = req.GetResponse())
                    using (var r = new StreamReader(resp.GetResponseStream()))
                    {
                        var d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(r.ReadToEnd());
                        long down = Convert.ToInt64(d["downloadTotal"]), up = Convert.ToInt64(d["uploadTotal"]);
                        Dispatcher.BeginInvoke((Action)(() =>
                        {
                            if (state == St.On) ShowSession(down, up);
                        }));
                    }
                }
                catch { }
            });
        }

        void ShowSession(long down, long up)
        {
            N<TextBlock>("TxtDown").Text = "↓ " + Fmt.Bytes(down);
            N<TextBlock>("TxtUp").Text = "↑ " + Fmt.Bytes(up) + " отправлено";
        }

        // ---------- tray / lifetime ----------
        void SetupTray()
        {
            tray = new WF.NotifyIcon { Icon = Brand.TrayIcon(false), Text = "pisun — отключено", Visible = true };
            var menu = new WF.ContextMenuStrip();
            menu.Items.Add("Открыть", null, (s, e) => ShowFromTray());
            menu.Items.Add("Подключить / отключить", null, (s, e) => { if (sb != null) Disconnect(); else Connect(); });
            menu.Items.Add("Выход", null, (s, e) => Quit());
            tray.ContextMenuStrip = menu;
            tray.MouseClick += (s, e) => { if (e.Button == WF.MouseButtons.Left) ShowFromTray(); };
        }

        void HideToTray()
        {
            Hide();
            if (sb != null) tray.ShowBalloonTip(2000, "pisun", "VPN работает в фоне. Выход — правой кнопкой по значку.", WF.ToolTipIcon.Info);
        }

        void ShowFromTray() { Show(); WindowState = WindowState.Normal; Activate(); }

        void Quit()
        {
            quitting = true;
            userStopped = true;
            StopEngines();
            tray.Visible = false; tray.Dispose();
            Close();
            Application.Current.Shutdown();
        }
    }

    // Brand mark: the pisun glyph (shaft + two circles), same geometry as LogoBody/LogoLine in Theme.cs (24x24 grid).
    static class Brand
    {
        static SD.Icon trayOn, trayOff;
        static ImageSource winOn, winOff;

        static SD.Drawing2D.GraphicsPath Glyph(float k, float ox, float oy)
        {
            var g = new SD.Drawing2D.GraphicsPath(SD.Drawing2D.FillMode.Winding);
            float x = ox + 9 * k, y = oy + 2 * k, w = 6 * k, h = 15.5f * k, r = 3 * k;
            g.AddArc(x, y, 2 * r, 2 * r, 180, 180);
            g.AddLine(x + w, y + r, x + w, y + h);
            g.AddLine(x + w, y + h, x, y + h);
            g.CloseFigure();
            g.AddEllipse(ox + (8.3f - 3.6f) * k, oy + (18.4f - 3.6f) * k, 7.2f * k, 7.2f * k);
            g.AddEllipse(ox + (15.7f - 3.6f) * k, oy + (18.4f - 3.6f) * k, 7.2f * k, 7.2f * k);
            return g;
        }

        // mode: 0 tray off (grey glyph), 1 tray on (white glyph), 2 app icon (white glyph on black tile)
        static SD.Bitmap Draw(int size, int mode)
        {
            var bmp = new SD.Bitmap(size, size);
            using (var gr = SD.Graphics.FromImage(bmp))
            {
                gr.SmoothingMode = SD.Drawing2D.SmoothingMode.AntiAlias;
                var ink = mode == 0 ? SD.Color.FromArgb(255, 0x9A, 0x9A, 0x9A) : SD.Color.White;
                var cut = SD.Color.FromArgb(255, 0x0A, 0x0A, 0x0A);
                float pad = mode == 2 ? size * 0.16f : size * 0.02f;
                float k = (size - 2 * pad) / 24f;
                if (mode == 2)
                    using (var tile = new SD.SolidBrush(cut))
                    using (var rr = Rounded(0, 0, size, size, size * 0.22f)) gr.FillPath(tile, rr);
                using (var b = new SD.SolidBrush(ink))
                using (var gp = Glyph(k, pad, pad)) gr.FillPath(b, gp);
                // the head line is cut out of the fill (transparent on tray, black on the tile)
                using (var pen = new SD.Pen(mode == 2 ? cut : SD.Color.Transparent, Math.Max(1f, 1.5f * k)))
                {
                    pen.StartCap = pen.EndCap = SD.Drawing2D.LineCap.Round;
                    if (mode != 2) gr.CompositingMode = SD.Drawing2D.CompositingMode.SourceCopy;
                    gr.DrawBezier(pen, pad + 9.4f * k, pad + 6.6f * k, pad + 11.1f * k, pad + 7.7f * k,
                                       pad + 12.9f * k, pad + 7.7f * k, pad + 14.6f * k, pad + 6.6f * k);
                }
            }
            return bmp;
        }

        static SD.Drawing2D.GraphicsPath Rounded(float x, float y, float w, float h, float r)
        {
            var p = new SD.Drawing2D.GraphicsPath();
            p.AddArc(x, y, 2 * r, 2 * r, 180, 90);
            p.AddArc(x + w - 2 * r, y, 2 * r, 2 * r, 270, 90);
            p.AddArc(x + w - 2 * r, y + h - 2 * r, 2 * r, 2 * r, 0, 90);
            p.AddArc(x, y + h - 2 * r, 2 * r, 2 * r, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static SD.Icon TrayIcon(bool on)
        {
            if (on && trayOn != null) return trayOn;
            if (!on && trayOff != null) return trayOff;
            var ic = SD.Icon.FromHandle(Draw(32, on ? 1 : 0).GetHicon());
            if (on) trayOn = ic; else trayOff = ic;
            return ic;
        }

        public static ImageSource WindowIcon(bool on)
        {
            if (on && winOn != null) return winOn;
            if (!on && winOff != null) return winOff;
            using (var bmp = Draw(64, 2))
            using (var ms = new MemoryStream())
            {
                bmp.Save(ms, SD.Imaging.ImageFormat.Png);   // PNG keeps the transparent corners
                ms.Position = 0;
                var src = System.Windows.Media.Imaging.BitmapFrame.Create(ms,
                    System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
                src.Freeze();
                if (on) winOn = src; else winOff = src;
                return src;
            }
        }

        // pisun.exe --make-icon <path>: multi-size .ico (16..256) with PNG frames.
        public static void SaveIco(string path)
        {
            var sizes = new[] { 16, 24, 32, 48, 64, 256 };
            var pngs = sizes.Select(s => { using (var b = Draw(s, 2)) using (var ms = new MemoryStream()) { b.Save(ms, SD.Imaging.ImageFormat.Png); return ms.ToArray(); } }).ToList();
            using (var f = new BinaryWriter(File.Create(path)))
            {
                f.Write((short)0); f.Write((short)1); f.Write((short)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    f.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i])); f.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                    f.Write((byte)0); f.Write((byte)0); f.Write((short)1); f.Write((short)32);
                    f.Write(pngs[i].Length); f.Write(offset); offset += pngs[i].Length;
                }
                foreach (var p in pngs) f.Write(p);
            }
        }

        // pisun.exe --logo <png>: large preview of the mark
        public static void SavePreview(string path) { using (var b = Draw(256, 2)) b.Save(path, SD.Imaging.ImageFormat.Png); }
    }
}
