using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Linq;

namespace Squad44Installer
{
    public static class Dpi
    {
        public static float Scale = 1.0F;

        public static void Init(Form f)
        {
            try
            {
                using (var g = f.CreateGraphics()) { Scale = g.DpiX / 96.0F; }
            }
            catch { Scale = 1.0F; }
            if (Scale < 1.0F) Scale = 1.0F;
            if (Scale > 3.0F) Scale = 3.0F;
            Theme.SetScale(Scale);
        }

        public static int S(int v) { return (int)Math.Round(v * Scale); }
        public static Point P(int x, int y) { return new Point(S(x), S(y)); }
        public static Size Z(int w, int h) { return new Size(S(w), S(h)); }
    }

    // v5.0 调色板：跟随系统深浅色（AppsUseLightTheme）
    public static class Theme
    {
        public static bool Dark;
        public static float Scale = 1.0F;

        public static Color Bg, Card, CardEdge, Hover, SelBg, Divider, Hi, Box;
        public static Color Gold, ArmyGreen, OnAccent;
        public static Color TextMain, TextDim, WarnAmber, ErrRed, Disabled, DisabledText;

        static Theme() { Apply(SystemIsDark()); }

        public static bool SystemIsDark()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("AppsUseLightTheme");
                        if (v is int) return ((int)v) == 0;
                    }
                }
            }
            catch { }
            return false;
        }

        public static void Apply(bool dark)
        {
            Dark = dark;
            if (dark)
            {
                Bg = Color.FromArgb(31, 32, 36);
                Card = Color.FromArgb(42, 45, 51);
                CardEdge = Color.FromArgb(59, 64, 72);
                Hover = Color.FromArgb(52, 56, 63);
                SelBg = Color.FromArgb(24, 52, 76);
                Divider = Color.FromArgb(52, 56, 62);
                Hi = Color.FromArgb(36, 255, 255, 255);
                Box = Color.FromArgb(52, 56, 63);
                TextMain = Color.FromArgb(255, 255, 255);
                TextDim = Color.FromArgb(158, 158, 158);
                Gold = Color.FromArgb(76, 194, 255);
                ArmyGreen = Color.FromArgb(108, 203, 95);
                OnAccent = Color.FromArgb(8, 34, 52);
                WarnAmber = Color.FromArgb(255, 184, 77);
                ErrRed = Color.FromArgb(255, 153, 164);
                Disabled = Color.FromArgb(46, 46, 46);
                DisabledText = Color.FromArgb(120, 120, 120);
            }
            else
            {
                Bg = Color.FromArgb(243, 243, 243);
                Card = Color.FromArgb(251, 252, 253);
                CardEdge = Color.FromArgb(227, 230, 234);
                Hover = Color.FromArgb(245, 247, 249);
                SelBg = Color.FromArgb(234, 243, 251);
                Divider = Color.FromArgb(236, 238, 241);
                Hi = Color.FromArgb(150, 255, 255, 255);
                Box = Color.FromArgb(255, 255, 255);
                TextMain = Color.FromArgb(27, 27, 27);
                TextDim = Color.FromArgb(107, 107, 107);
                Gold = Color.FromArgb(0, 103, 192);
                ArmyGreen = Color.FromArgb(16, 124, 16);
                OnAccent = Color.FromArgb(255, 255, 255);
                WarnAmber = Color.FromArgb(157, 93, 0);
                ErrRed = Color.FromArgb(196, 43, 28);
                Disabled = Color.FromArgb(240, 240, 240);
                DisabledText = Color.FromArgb(160, 160, 160);
            }
        }

        public static Color Blend(Color a, Color b, double k)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * k),
                (int)(a.G + (b.G - a.G) * k),
                (int)(a.B + (b.B - a.B) * k));
        }

        public static void SetScale(float s)
        {
            Scale = (s < 1.0F) ? 1.0F : s;
            _f16 = null; _f15 = null; _f12 = null; _f11 = null; _f10 = null; _f9 = null; _f8 = null;
        }

        static Font MakeFont(float pt, FontStyle st)
        {
            string fam = "Microsoft YaHei UI";
            try
            {
                using (var probe = new Font(fam, pt, st, GraphicsUnit.Point))
                    if (probe.Name != fam) fam = "Segoe UI";
            }
            catch { fam = "Segoe UI"; }
            return new Font(fam, pt * Scale, st, GraphicsUnit.Point);
        }

        static Font _f16, _f15, _f12, _f11, _f10, _f9, _f8;
        public static Font F16 { get { return _f16 ?? (_f16 = MakeFont(16F, FontStyle.Bold)); } }
        public static Font F15 { get { return _f15 ?? (_f15 = MakeFont(15F, FontStyle.Bold)); } }
        public static Font F12 { get { return _f12 ?? (_f12 = MakeFont(12F, FontStyle.Bold)); } }
        public static Font F11 { get { return _f11 ?? (_f11 = MakeFont(11F, FontStyle.Bold)); } }
        public static Font F10 { get { return _f10 ?? (_f10 = MakeFont(10F, FontStyle.Regular)); } }
        public static Font F9 { get { return _f9 ?? (_f9 = MakeFont(9F, FontStyle.Regular)); } }
        public static Font F8 { get { return _f8 ?? (_f8 = MakeFont(8F, FontStyle.Regular)); } }
    }

    public static class Sql
    {
        public const string PK998 = "pakchunk998-WindowsNoEditor.pak";
        public const string PK999 = "pakchunk999-WindowsNoEditor.pak";
        public const string RECORD = "Squad44CN安装记录.txt";

        static byte[] _exe;

        static byte[] ExeBytes()
        {
            if (_exe != null) return _exe;
            lock (typeof(Sql))
            {
                if (_exe == null)
                    _exe = File.ReadAllBytes(System.Reflection.Assembly.GetExecutingAssembly().Location);
            }
            return _exe;
        }

        // 资源表 v2：nameLen + name + storedSize + rawSize + data（stored<raw 表示 deflate）
        public static byte[] GetResource(string name)
        {
            byte[] exe = ExeBytes();
            byte[] magic = Encoding.ASCII.GetBytes("CNPDATA2");
            int m = FindLastHelper(exe, magic);
            if (m < 0) throw new FileNotFoundException("资源表缺失");
            int off = m + 8;
            int cnt = BitConverter.ToInt32(exe, off); off += 4;
            for (int i = 0; i < cnt; i++)
            {
                int nlen = BitConverter.ToInt32(exe, off); off += 4;
                string nm = Encoding.UTF8.GetString(exe, off, nlen); off += nlen;
                long stored = BitConverter.ToInt64(exe, off); off += 8;
                long raw = BitConverter.ToInt64(exe, off); off += 8;
                if (nm == name)
                {
                    if (raw == stored)
                    {
                        byte[] d = new byte[stored];
                        Array.Copy(exe, off, d, 0, stored);
                        return d;
                    }
                    using (var ms = new MemoryStream(exe, off, (int)stored, false))
                    using (var ds = new System.IO.Compression.DeflateStream(ms, System.IO.Compression.CompressionMode.Decompress))
                    using (var outMs = new MemoryStream((int)raw))
                    {
                        ds.CopyTo(outMs);
                        return outMs.ToArray();
                    }
                }
                off += (int)stored;
            }
            throw new FileNotFoundException("资源不存在: " + name);
        }

        static int FindLastHelper(byte[] arr, byte[] pat)
        {
            for (int i = arr.Length - pat.Length; i >= 0; i--)
            {
                bool ok = true;
                for (int j = 0; j < pat.Length; j++) if (arr[i + j] != pat[j]) { ok = false; break; }
                if (ok) return i;
            }
            return -1;
        }

        public static string FindPaksDir(string manual)
        {
            if (!string.IsNullOrWhiteSpace(manual))
            {
                string cand = TryPaks(manual);
                if (cand != null) return cand;
            }
            List<string> roots = new List<string>();
            string steamPath = RegGet(@"SOFTWARE\Valve\Steam", "SteamPath")
                            ?? RegGet(@"SOFTWARE\WOW6432Node\Valve\Steam", "SteamPath");
            if (!string.IsNullOrWhiteSpace(steamPath) && Directory.Exists(steamPath))
                roots.Add(steamPath);
            foreach (string r in roots.ToList())
            {
                string lvf = Path.Combine(r, "steamapps", "libraryfolders.vdf");
                if (File.Exists(lvf))
                {
                    try
                    {
                        foreach (string line in File.ReadAllLines(lvf, Encoding.UTF8))
                        {
                            string t = line.Trim();
                            int i = t.IndexOf('"');
                            if (i < 0) continue;
                            int j = t.IndexOf('"', i + 1);
                            if (j < 0) continue;
                            string key = t.Substring(i + 1, j - i - 1);
                            if (key == "path" || key == "contentstatsid") continue;
                            int k = t.IndexOf('"', j + 1);
                            if (k < 0) continue;
                            int m = t.IndexOf('"', k + 1);
                            if (m < 0) continue;
                            string p = t.Substring(k + 1, m - k - 1).Replace("\\\\", "\\");
                            if (Directory.Exists(p)) roots.Add(p);
                        }
                    }
                    catch { }
                }
            }
            foreach (string r in roots.Distinct())
            {
                foreach (string sub in new[] { "steamapps\\common\\Squad 44", "steamapps\\common\\Squad44", "steamapps\\common\\squad44_client", "steamapps\\common\\Post Scriptum", "steamapps\\common\\PostScriptum" })
                {
                    string cand = TryPaks(Path.Combine(r, sub));
                    if (cand != null) return cand;
                }
            }
            foreach (string drive in new[] { "C:\\", "D:\\", "E:\\", "F:\\", "G:\\" })
            {
                if (!Directory.Exists(drive)) continue;
                foreach (string sub in new[] {
                    "SteamLibrary", "Steam", "Steam Games", "Program Files (x86)\\Steam", "Program Files\\Steam" })
                {
                    string cand = TryPaks(Path.Combine(drive, sub, "steamapps", "common", "Squad 44"));
                    if (cand != null) return cand;
                    cand = TryPaks(Path.Combine(drive, sub, "steamapps", "common", "squad44_client"));
                    if (cand != null) return cand;
                }
            }
            return null;
        }

        public static string TryPaks(string gameRoot)
        {
            if (string.IsNullOrWhiteSpace(gameRoot)) return null;
            string paks0 = Path.Combine(gameRoot.Trim(), "PostScriptum", "Content", "Paks");
            if (Directory.Exists(paks0)) return Path.GetFullPath(paks0);
            string paks1 = Path.Combine(gameRoot.Trim(), "Content", "Paks");
            if (Directory.Exists(paks1)) return Path.GetFullPath(paks1);
            return null;
        }

        static string RegGet(string sub, string name)
        {
            try { using (var k = Registry.LocalMachine.OpenSubKey(sub)) { if (k != null) { var v = k.GetValue(name); return v as string; } } }
            catch { }
            return null;
        }
    }

    // 边框内缩 1px：ClientRectangle 的 Right/Bottom 比可绘制区域大 1
    public static class Border
    {
        public static Rectangle InnerRect(Control c)
        {
            int w = c.Width - 1, h = c.Height - 1;
            if (w < 1) w = 1;
            if (h < 1) h = 1;
            return new Rectangle(0, 0, w, h);
        }
    }

    public static class Round
    {
        public static GraphicsPath Of(Rectangle r, int rad)
        {
            var p = new GraphicsPath();
            int d = rad * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // 面板容器：亚克力卡片（圆角 + 细边 + 顶部高光）
    public class FCard : Panel
    {
        public FCard()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);

            var r = Border.InnerRect(this);
            using (var path = Round.Of(r, Dpi.S(8)))
            {
                using (var b = new SolidBrush(Theme.Card)) g.FillPath(b, path);
                g.SetClip(path);
                using (var hp = new Pen(Theme.Hi)) g.DrawLine(hp, r.X, r.Y + 1, r.Right, r.Y + 1);
                g.ResetClip();
                using (var pen = new Pen(Theme.CardEdge)) g.DrawPath(pen, path);
            }
        }
    }

    // 可选任务行
    public class FTaskRow : Control
    {
        public string Title = "";
        public string Meta = "";
        public bool ShowDivider = true;
        public bool OnCard = true;
        public event EventHandler CheckedChanged;

        bool _on, _hover;
        public bool Checked
        {
            get { return _on; }
            set { if (_on != value) { _on = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
        }

        public FTaskRow()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseClick(MouseEventArgs e) { if (Enabled) Checked = !Checked; base.OnMouseClick(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color bg = OnCard ? Theme.Card : Theme.Bg;
            g.Clear(bg);

            bool en = Enabled;
            if (en && _hover)
            {
                using (var hp = Round.Of(new Rectangle(0, 0, Width - 1, Height - 1), Dpi.S(6)))
                {
                    using (var hb = new SolidBrush(Theme.Blend(bg, Theme.TextMain, 0.05))) g.FillPath(hb, hp);
                }
            }

            int box = Dpi.S(16);
            var r = new Rectangle(Dpi.S(4), (Height - box) / 2, box, box);
            using (var path = Round.Of(r, Dpi.S(4)))
            {
                if (_on)
                {
                    using (var b = new SolidBrush(en ? Theme.Gold : Theme.CardEdge)) g.FillPath(b, path);
                    TextRenderer.DrawText(g, "✓", Theme.F8, r, en ? Theme.OnAccent : Theme.DisabledText,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
                else
                {
                    using (var b = new SolidBrush(Theme.Box)) g.FillPath(b, path);
                    using (var pen = new Pen(en ? Theme.CardEdge : Theme.Divider, 1.5F)) g.DrawPath(pen, path);
                }
            }

            int tx = Dpi.S(28);
            int ty = (Height - Dpi.S(36)) / 2;
            TextRenderer.DrawText(g, Title, Theme.F10, new Point(tx, ty),
                en ? Theme.TextMain : Theme.DisabledText, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, Meta, Theme.F8, new Point(tx, ty + Dpi.S(21)),
                en ? Theme.TextDim : Theme.DisabledText, TextFormatFlags.NoPadding);

            if (ShowDivider)
            {
                using (var pen = new Pen(Theme.Divider))
                    g.DrawLine(pen, tx, Height - 1, Width - Dpi.S(4), Height - 1);
            }
        }
    }

    public class FButton : Control
    {
        public string Text { get { return _text; } set { _text = value; Invalidate(); } }
        string _text = "";
        public Color MainColor = Theme.Gold;
        public bool Outline;      // true = 次要按钮（浅底 + 细边）
        int _hover, _down;

        public FButton()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            BackColor = Theme.Bg;
        }
        protected override void OnMouseEnter(EventArgs e) { _hover = 1; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = 0; _down = 0; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = 1; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = 0; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);

            Color fill, edge, text;
            if (!Enabled) { fill = Theme.Disabled; edge = Theme.CardEdge; text = Theme.DisabledText; }
            else if (Outline)
            {
                fill = _hover == 1 ? Theme.Hover : Theme.Card;
                edge = _hover == 1 ? Theme.Gold : Theme.CardEdge;
                text = Theme.TextMain;
            }
            else
            {
                fill = _down == 1 ? Mix(MainColor, Color.Black, 0.12)
                     : (_hover == 1 ? Mix(MainColor, Color.White, 0.12) : MainColor);
                edge = fill;
                text = Theme.OnAccent;
            }

            using (var path = Round.Of(Border.InnerRect(this), Dpi.S(6)))
            {
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                using (var pen = new Pen(edge, 1F)) g.DrawPath(pen, path);
            }
            TextRenderer.DrawText(g, _text, Theme.F10, Border.InnerRect(this), text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        static Color Mix(Color a, Color b, double k)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * k),
                (int)(a.G + (b.G - a.G) * k),
                (int)(a.B + (b.B - a.B) * k));
        }
    }

    public class FCheck : CheckBox
    {
        public bool OnCard = true;
        public FCheck()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            ForeColor = Theme.TextMain;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(OnCard ? Theme.Card : Theme.Bg);

            int box = Dpi.S(18);
            var r = new Rectangle(0, (Height - box) / 2, box, box);
            using (var path = Round.Of(r, Dpi.S(4)))
            {
                if (Checked)
                {
                    using (var b = new SolidBrush(Enabled ? Theme.Gold : Theme.CardEdge)) g.FillPath(b, path);
                    TextRenderer.DrawText(g, "✓", Theme.F8, r, Enabled ? Theme.OnAccent : Theme.DisabledText,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
                else
                {
                    using (var b = new SolidBrush(Theme.Box)) g.FillPath(b, path);
                    using (var pen = new Pen(Theme.CardEdge, 1.5F)) g.DrawPath(pen, path);
                }
            }
            var tr = new Rectangle(box + Dpi.S(8), 0, Width - box - Dpi.S(8), Height);
            TextRenderer.DrawText(g, Text, Font, tr, Enabled ? Theme.TextDim : Theme.DisabledText,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
        }
    }

    public class FBar : Control
    {
        int _val, _max = 100;
        public int Maximum { get { return _max; } set { _max = value < 1 ? 1 : value; Invalidate(); } }
        public int Value
        {
            get { return _val; }
            set { int v = value < 0 ? 0 : (value > _max ? _max : value); if (v != _val) { _val = v; Invalidate(); } }
        }
        public FBar()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);

            int h = Height - 1;
            using (var track = Round.Of(new Rectangle(0, 0, Width - 1, h), h / 2))
            {
                using (var b = new SolidBrush(Theme.Dark ? Color.FromArgb(58, 58, 58) : Color.FromArgb(222, 222, 222)))
                    g.FillPath(b, track);
                int w = (int)Math.Round((Width - 1) * (_val / (double)_max));
                if (w > 2)
                {
                    using (var fill = Round.Of(new Rectangle(0, 0, w, h), h / 2))
                    using (var b2 = new SolidBrush(Theme.Gold))
                        g.FillPath(b2, fill);
                }
            }
        }
    }

    public class MainForm : Form
    {
        public string PaksDir;
        Label lblTitle, lblSub, lblPath, lblStat, lblProg, lblVer;
        FCard cardTasks;
        FTaskRow row999, row998, rowComp;
        FButton btnGo, btnRestore, btnCompRestore, btnOpen;
        FBar progBar;
        FCheck chkBackup;
        LinkLabel lnkChange;
        bool _busy;
        bool _quietInstall;

        CompressEngine _eng;      // 运行中的引擎（非 null 表示可取消）
        bool _compBusy;
        int _cpDone, _cpTot;      // 压缩包计数，供进度文案用

        public MainForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            Text = "Squad44 汉化补丁 v5.0";
            Dpi.Init(this);
            ClientSize = Dpi.Z(420, 590);
            Font = Theme.F10;
            ForeColor = Theme.TextMain;
            Icon = IconFromResource();
            BuildUI();
            ApplyTheme();
            AutoDetect();
            StartUpdateCheck();

            FormClosing += delegate (object s, FormClosingEventArgs e)
            {
                if (!_compBusy) return;
                var r = MessageBox.Show(this,
                    "压缩进行中，关闭会中断本次运行。\n已完成的 pak 保留，下次可续跑。\n\n确定关闭？",
                    "压缩进行中", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (r != DialogResult.Yes) { e.Cancel = true; return; }
                if (_eng != null) _eng.Abort = true;
            };
        }

        // ---------- 深色标题栏 + Win11 圆角 ----------
        [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyChrome();
        }

        void ApplyChrome()
        {
            try
            {
                int dark = Theme.Dark ? 1 : 0;
                DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int));   // 标题栏深色
                int round = 2;                                              // DWMWCP_ROUND
                DwmSetWindowAttribute(Handle, 33, ref round, sizeof(int));   // Win11 圆角
                int backdrop = 2;                                            // DWMSBT_MAINWINDOW = Mica
                DwmSetWindowAttribute(Handle, 38, ref backdrop, sizeof(int));
            }
            catch { }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x001A)   // WM_SETTINGCHANGE：系统切换深浅色
            {
                bool dark = Theme.SystemIsDark();
                if (dark != Theme.Dark)
                {
                    Theme.Apply(dark);
                    ApplyTheme();
                    ApplyChrome();
                }
            }
            base.WndProc(ref m);
        }

        void ApplyTheme()
        {
            BackColor = Theme.Bg;
            ForeColor = Theme.TextMain;
            if (lblTitle != null) lblTitle.ForeColor = Theme.TextMain;
            if (lblSub != null) lblSub.ForeColor = Theme.TextDim;
            if (lblVer != null) lblVer.ForeColor = Theme.TextDim;
            if (lblPath != null) lblPath.ForeColor = Theme.TextDim;
            if (lblProg != null) lblProg.ForeColor = Theme.TextDim;
            if (lblStat != null) lblStat.ForeColor = Theme.TextDim;
            if (lnkChange != null)
            {
                lnkChange.LinkColor = Theme.Gold;
                lnkChange.ActiveLinkColor = Theme.Gold;
                lnkChange.VisitedLinkColor = Theme.TextDim;
            }
            foreach (Control c in Controls)
            {
                c.BackColor = Theme.Bg;
                c.Invalidate();
            }
            if (cardTasks != null) cardTasks.Invalidate(true);
            Invalidate(true);
        }

        Icon IconFromResource()
        {
            string r = Path.Combine(Path.GetTempPath(), "sq44cn_" + Process.GetCurrentProcess().Id + ".ico");
            if (File.Exists(r)) return new Icon(r);
            try
            {
                string dir = Path.GetDirectoryName(typeof(MainForm).Assembly.Location);
                string ico = Path.Combine(dir, "app.ico");
                if (File.Exists(ico)) return new Icon(ico);
            }
            catch { }
            return null;
        }

        void BuildUI()
        {
            int L0 = 22, CW = 376;
            int BW = 120, BGA = 8;
            int BX1 = L0, BX2 = L0 + BW + BGA, BX3 = L0 + (BW + BGA) * 2;

            lblTitle = new Label { Text = "SQUAD 44 中文汉化补丁", Font = Theme.F16, ForeColor = Theme.TextMain, Location = Dpi.P(L0, 22), AutoSize = true, BackColor = Theme.Bg };
            Controls.Add(lblTitle);

            lblVer = new Label { Text = "v5.0", Font = Theme.F9, ForeColor = Theme.TextDim, Location = Dpi.P(L0 + CW - 40, 30), Size = Dpi.Z(40, 18), TextAlign = ContentAlignment.MiddleRight, AutoSize = false, BackColor = Theme.Bg };
            Controls.Add(lblVer);

            lblSub = new Label { Text = "勾选任务，点下方「开始」", Font = Theme.F9, ForeColor = Theme.TextDim, Location = Dpi.P(L0, 52), AutoSize = true, BackColor = Theme.Bg };
            Controls.Add(lblSub);

            cardTasks = new FCard { Location = Dpi.P(L0, 82), Size = Dpi.Z(CW, 258) };
            Controls.Add(cardTasks);

            row999 = new FTaskRow
            {
                Title = "汉化文本补丁",
                Meta = "pakchunk999 · 7.9 MB · 支持在线更新",
                Checked = true,
                ShowDivider = true,
                Location = Dpi.P(1, 6),
                Size = Dpi.Z(CW - 2, 70)
            };
            row999.CheckedChanged += delegate { RefreshPath(); };
            cardTasks.Controls.Add(row999);

            row998 = new FTaskRow
            {
                Title = "CJK 字体包",
                Meta = "pakchunk998 · 92.3 MB · 中文字体",
                Checked = true,
                ShowDivider = true,
                Location = Dpi.P(1, 76),
                Size = Dpi.Z(CW - 2, 70)
            };
            row998.CheckedChanged += delegate { RefreshPath(); };
            cardTasks.Controls.Add(row998);

            rowComp = new FTaskRow
            {
                Title = "仓库压缩",
                Meta = "Zlib 重压 · 约省一半空间 · 可还原",
                Checked = false,
                ShowDivider = false,
                Location = Dpi.P(1, 146),
                Size = Dpi.Z(CW - 2, 70)
            };
            rowComp.CheckedChanged += delegate { RefreshPath(); };
            cardTasks.Controls.Add(rowComp);

            chkBackup = new FCheck { Text = "压缩前备份原 pak（建议开启）", Font = Theme.F8, Location = Dpi.P(28, 222), Size = Dpi.Z(CW - 40, 24), AutoSize = false, Checked = false };
            cardTasks.Controls.Add(chkBackup);

            progBar = new FBar { Location = Dpi.P(L0, 348), Size = Dpi.Z(CW, 6), Visible = false, Value = 0 };
            Controls.Add(progBar);

            lblProg = new Label { Font = Theme.F8, ForeColor = Theme.TextDim, Location = Dpi.P(L0, 362), AutoSize = false, Size = Dpi.Z(CW, 18), TextAlign = ContentAlignment.MiddleLeft, BackColor = Theme.Bg };
            Controls.Add(lblProg);

            lblPath = new Label { ForeColor = Theme.TextDim, Font = Theme.F8, Location = Dpi.P(L0 + 1, 392), AutoSize = false, Size = Dpi.Z(CW - 60, 20), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, BackColor = Theme.Bg };
            Controls.Add(lblPath);

            lnkChange = new LinkLabel { Text = "更改目录", Font = Theme.F8, Location = Dpi.P(L0 + CW - 56, 393), AutoSize = false, Size = Dpi.Z(56, 18), TextAlign = ContentAlignment.MiddleRight, BackColor = Theme.Bg };
            lnkChange.LinkClicked += (s, e) => PickDir();
            Controls.Add(lnkChange);

            btnGo = new FButton { Text = "开始", MainColor = Theme.Gold, Location = Dpi.P(L0, 428), Size = Dpi.Z(CW, 50) };
            btnGo.Click += (s, e) => RunSelected();
            Controls.Add(btnGo);

            btnRestore = new FButton { Text = "还原汉化", Outline = true, Location = Dpi.P(BX1, 490), Size = Dpi.Z(BW, 38) };
            btnRestore.Click += (s, e) => Restore();
            Controls.Add(btnRestore);

            btnCompRestore = new FButton { Text = "还原压缩", Outline = true, Location = Dpi.P(BX2, 490), Size = Dpi.Z(BW, 38) };
            btnCompRestore.Click += (s, e) => RestoreCompress();
            Controls.Add(btnCompRestore);

            btnOpen = new FButton { Text = "打开目录", Outline = true, Location = Dpi.P(BX3, 490), Size = Dpi.Z(BW, 38) };
            btnOpen.Click += (s, e) => { try { Process.Start("explorer.exe", PaksDir); } catch { } };
            Controls.Add(btnOpen);

            lblStat = new Label { Font = Theme.F8, ForeColor = Theme.TextDim, Dock = DockStyle.Bottom, Height = Dpi.S(30), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(Dpi.S(22), 0, Dpi.S(22), 0), BackColor = Theme.Bg };
            Controls.Add(lblStat);
        }

        bool AnyTask()
        {
            return row999.Checked || row998.Checked || rowComp.Checked;
        }

        // 统一入口：按勾选顺序执行
        void RunSelected()
        {
            if (_compBusy && _eng != null)
            {
                _eng.Abort = true;
                btnGo.Enabled = false;
                lblProg.Text = "正在取消：当前的包处理完即停止（已完成部分保留）…";
                return;
            }
            bool doHan = row999.Checked, doFont = row998.Checked, doComp = rowComp.Checked;
            if (!doHan && !doFont && !doComp) return;

            if (doHan || doFont)
            {
                _quietInstall = doComp;          // 后面还要压缩时，不弹"安装完成"打断流程
                bool ok = Install(true, doHan, doFont);
                _quietInstall = false;
                if (!ok) return;
            }
            if (doComp) RunCompress();
        }

        void PickDir()
        {
            using (var d = new FolderBrowserDialog())
            {
                d.Description = "请选择 Squad44 游戏目录（可选游戏根目录 / PostScriptum / Content / Paks 任一层）";
                d.ShowNewFolderButton = false;
                if (Directory.Exists(PaksDir)) d.SelectedPath = PaksDir;
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    string t = d.SelectedPath;
                    // v4.8T: 允许选任意一层目录, 自动归一化到真正的 Paks 目录
                    string norm = NormalizeToPaks(t);
                    if (norm == null)
                    {
                        if (!Program.CLI) MessageBox.Show(this,
                            "该目录不是有效的 Squad44 路径。\n" +
                            "请选择以下任一层:\n" +
                            "  · 游戏根目录 (含 PostScriptum 文件夹)\n" +
                            "  · ...\\PostScriptum\n" +
                            "  · ...\\PostScriptum\\Content\n" +
                            "  · ...\\PostScriptum\\Content\\Paks  (含 pakchunk0-WindowsNoEditor.pak)",
                            "目录不正确", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    PaksDir = norm;
                    // v4.8T 修复: 无论自动探测还是手动选择, 一律走 RefreshPath 统一刷新按钮状态
                    RefreshPath();
                    MigrateWorkRoot();
                }
            }
        }

        // 把用户选的目录归一化成 Paks 目录; 失败返回 null
        string NormalizeToPaks(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            try
            {
                string p = Path.GetFullPath(input.Trim().TrimEnd('\\'));
                // 1) 本身已是 Paks 目录
                if (File.Exists(Path.Combine(p, "pakchunk0-WindowsNoEditor.pak"))) return p;
                // 2) 之下是否有 Paks
                string p2 = Path.Combine(p, "Paks");
                if (File.Exists(Path.Combine(p2, "pakchunk0-WindowsNoEditor.pak"))) return p2;
                // 3) 之下是否有 PostScriptum\\Content\\Paks
                string p3 = Path.Combine(p, "PostScriptum", "Content", "Paks");
                if (File.Exists(Path.Combine(p3, "pakchunk0-WindowsNoEditor.pak"))) return p3;
                // 4) 用既有 Sql.TryPaks 兜底 (兼容 Content / gameRoot 两种布局)
                string viaSql = Sql.TryPaks(p);
                if (viaSql != null) return viaSql;
                // 5) Paks 存在但缺 pakchunk0 (可能是残缺安装) —— 只要目录叫 Paks 也接受
                if (string.Equals(Path.GetFileName(p), "Paks", StringComparison.OrdinalIgnoreCase) && Directory.Exists(p)) return p;
            }
            catch { }
            return null;
        }

        // 按钮状态的唯一权威来源: 任何路径变更都走这里
        void RefreshPath()
        {
            bool ok = PaksDir != null && Directory.Exists(PaksDir);
            lblPath.Text = ok ? ("游戏目录: " + PaksDir) : "游戏目录: (未找到)";

            bool hasRec = ok && File.Exists(Path.Combine(PaksDir, Sql.RECORD));
            btnRestore.Enabled = ok && hasRec && !_busy;
            btnCompRestore.Enabled = ok && CompBackupCount() > 0 && !_busy;
            btnOpen.Enabled = ok && !_busy;
            btnGo.Enabled = ok && !_busy && AnyTask();
            chkBackup.Enabled = !_busy && rowComp.Checked;
            chkBackup.Invalidate();

            if (!ok)
            {
                lblStat.Text = "未检测到游戏，请点击「更改目录」手动选择。";
                return;
            }
            if (hasRec)
            {
                string line = File.ReadLines(Path.Combine(PaksDir, Sql.RECORD), Encoding.UTF8).FirstOrDefault();
                lblStat.Text = "已检测到安装记录 ✓（" + (line ?? "") + "）";
            }
            else
            {
                lblStat.Text = "已检测到 Squad44 目录 ✓ · 尚未安装汉化";
            }
        }

        void AutoDetect()
        {
            try
            {
                PaksDir = Sql.FindPaksDir(null);
                // v4.8T 修复: 探测失败也不再永久禁用按钮, 统一交给 RefreshPath 判定
                RefreshPath();
                MigrateWorkRoot();
            }
            catch (Exception ex)
            {
                PaksDir = null;
                RefreshPath();
                lblStat.Text = "自动探测失败: " + ex.Message + " —— 请点击「更改目录」手动选择。";
            }
        }

        // ---------- 在线更新：后台校验，任何失败一律静默 ----------
        void StartUpdateCheck()
        {
            if (Program.CLI) return;
            try
            {
                var th = new System.Threading.Thread(new System.Threading.ThreadStart(CheckUpdateWorker));
                th.IsBackground = true;
                th.Name = "s44cn-update-check";
                th.Start();
            }
            catch { }
        }

        void CheckUpdateWorker()
        {
            try
            {
                var info = Updater.Fetch();
                if (info == null || string.IsNullOrEmpty(info.Sha256)) return;

                // 当前实际会用到的 pak：优先已缓存的新版，否则内嵌
                string cur;
                string cached = Updater.CachePath(Sql.PK999);
                if (File.Exists(cached))
                {
                    try { cur = Updater.Sha256File(cached); }
                    catch { cur = Updater.Sha256Hex(Sql.GetResource(Sql.PK999)); }
                }
                else
                {
                    cur = Updater.Sha256Hex(Sql.GetResource(Sql.PK999));
                }

                if (string.Equals(cur, info.Sha256, StringComparison.OrdinalIgnoreCase)) return;   // 已是最新

                int wait = 0;
                while (!IsHandleCreated && wait < 100) { System.Threading.Thread.Sleep(50); wait++; }
                if (!IsHandleCreated) return;

                BeginInvoke(new MethodInvoker(delegate
                {
                    try
                    {
                        using (var dlg = new UpdateForm(info))
                        {
                            if (dlg.ShowDialog(this) == DialogResult.OK && dlg.Applied)
                            {
                                lblStat.Text = "已下载新版汉化文本（" + info.Version + "），安装时将使用新版。";
                            }
                        }
                    }
                    catch { }
                }));
            }
            catch { }
        }

        void SetBusy(bool busy)
        {
            _busy = busy;
            row999.Enabled = row998.Enabled = rowComp.Enabled = !busy;
            chkBackup.Enabled = !busy && rowComp.Checked;
            lnkChange.Enabled = !busy;
            if (busy)
            {
                btnGo.Enabled = btnRestore.Enabled = btnCompRestore.Enabled = btnOpen.Enabled = false;
            }
            else
            {
                RefreshPath();
            }
        }

        // 压缩总日志：优先 exe 同目录，不可写则退到工作目录
        string CompLogPath()
        {
            try
            {
                string dir = Path.GetDirectoryName(Application.ExecutablePath);
                string p = Path.Combine(dir, "sq44cn_compress.log");
                using (var fs = new FileStream(p, FileMode.Append, FileAccess.Write, FileShare.ReadWrite)) { }
                return p;
            }
            catch
            {
                try
                {
                    string d = Path.Combine(CompWorkRoot(), "logs");
                    Directory.CreateDirectory(d);
                    return Path.Combine(d, "run-" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".log");
                }
                catch { return null; }
            }
        }

        // ================= 仓库压缩 =================
        string CompWorkRoot()
        {
            // 路径长度决定成败：解包路径 = 工作区前缀 + pak 内相对路径，超过 259 就一定失败
            // 优先放**盘根** —— 无论游戏装在多深的目录，前缀都是 F:\.s44c（7 字符）
            string p = PaksDir;
            if (string.IsNullOrEmpty(p)) return Path.Combine(Path.GetTempPath(), ".s44c");

            string root = Path.GetPathRoot(p);
            if (!string.IsNullOrEmpty(root))
            {
                string a = Path.Combine(root, ".s44c");
                if (CanUseDir(a)) return a;
            }

            // 盘根不可写（企业策略/只读盘）就退回 Paks 上一级
            string parent = Path.GetDirectoryName(p.TrimEnd('\\'));
            if (string.IsNullOrEmpty(parent)) parent = root;
            return Path.Combine(parent ?? "C:\\", ".s44c");
        }

        static bool CanUseDir(string dir)
        {
            try
            {
                if (Directory.Exists(dir)) return true;
                Directory.CreateDirectory(dir);
                return true;
            }
            catch { return false; }
        }

        // 旧版工作区位置：Content\.s44c（v5.0.1 之前的短名）→ Content\.squad44_compress_work → 盘根
        string LegacyWorkRoot()
        {
            try
            {
                if (!string.IsNullOrEmpty(PaksDir))
                {
                    string parent = Path.GetDirectoryName(PaksDir.TrimEnd('\\'));
                    if (!string.IsNullOrEmpty(parent))
                    {
                        string a = Path.Combine(parent, ".s44c");
                        if (Directory.Exists(a)) return a;
                        string b = Path.Combine(parent, ".squad44_compress_work");
                        if (Directory.Exists(b)) return b;
                    }
                }
                string root = Path.GetPathRoot(PaksDir ?? "C:\\");
                if (string.IsNullOrEmpty(root)) return null;
                return Path.Combine(root, ".squad44_compress_work");
            }
            catch { return null; }
        }

        void MigrateWorkRoot()
        {
            try
            {
                if (string.IsNullOrEmpty(PaksDir)) return;
                string neu = CompWorkRoot();
                string old = LegacyWorkRoot();
                if (string.IsNullOrEmpty(neu) || string.IsNullOrEmpty(old)) return;
                if (string.Equals(neu.TrimEnd('\\'), old.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return;
                if (!Directory.Exists(old)) return;
                // CompWorkRoot() 探测盘根可写时会建出空目录，空目录要先清掉再搬
                if (Directory.Exists(neu))
                {
                    try
                    {
                        if (Directory.GetFileSystemEntries(neu).Length > 0) return;
                        Directory.Delete(neu, true);
                    }
                    catch { return; }
                }
                Directory.CreateDirectory(Path.GetDirectoryName(neu));
                Directory.Move(old, neu);
            }
            catch { }
        }

        string CompBackupDir()
        {
            // 对齐 RecompressPaks.bat: 备份放游戏 Paks 下 _original_uncompressed
            return Path.Combine(PaksDir ?? "C:\\", "_original_uncompressed");
        }

        int CompBackupCount()
        {
            string d = CompBackupDir();
            if (!Directory.Exists(d)) return 0;
            return Directory.GetFiles(d, "*.pak").Length;
        }

        public bool CliCompress()
        {
            try
            {
                MigrateWorkRoot();
                string logPath = CompLogPath();
                var eng = new CompressEngine
                {
                    PaksDir = PaksDir,
                    WorkRoot = CompWorkRoot(),
                    BackupDir = CompBackupDir(),
                    WithBackup = true,
                    Jobs = 2,
                    RunLogPath = logPath
                };
                eng.RunSync();
                if (logPath != null)
                    File.AppendAllText(logPath, "\r\n===== 汇总 =====\r\n" + eng.BuildSummary() +
                        "saved=" + eng.TotalSavedBytes + "\r\n", new UTF8Encoding(false));
                return true;
            }
            catch (Exception ex)
            {
                File.WriteAllText("sq44cn_cli_error.txt", ex.ToString());
                return false;
            }
        }

        public bool CliCompressRestore()
        {
            try
            {
                var eng = new CompressEngine
                {
                    PaksDir = PaksDir,
                    WorkRoot = CompWorkRoot(),
                    BackupDir = CompBackupDir()
                };
                eng.RestoreSync();
                return true;
            }
            catch (Exception ex)
            {
                File.WriteAllText("sq44cn_cli_error.txt", ex.ToString());
                return false;
            }
        }

        void RunCompress()
        {
            // 运行中再点 = 取消
            if (_compBusy && _eng != null)
            {
                _eng.Abort = true;
                btnGo.Enabled = false;
                lblProg.Text = "正在取消：当前 pak 处理完即停止（已完成部分保留，下次续跑）…";
                return;
            }

            if (PaksDir == null || !Directory.Exists(PaksDir))
            {
                MessageBox.Show(this, "未找到游戏目录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            foreach (var proc in Process.GetProcessesByName("PostScriptum"))
            {
                MessageBox.Show(this, "检测到游戏正在运行，请先退出游戏再压缩。", "游戏运行中", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            MigrateWorkRoot();
            string logPath = CompLogPath();
            var eng = new CompressEngine
            {
                PaksDir = PaksDir,
                WorkRoot = CompWorkRoot(),
                BackupDir = CompBackupDir(),
                WithBackup = chkBackup.Checked,
                Jobs = 2,
                RunLogPath = logPath
            };

            string dmsg;
            long need;
            bool spaceOk = eng.DiskPlan(out dmsg, out need);
            if (!spaceOk)
            {
                var r = MessageBox.Show(this,
                    "空间预检未通过\n\n" + dmsg + "\n\n" +
                    "【是】关闭备份后继续（不可回档）\n" +
                    "【否】取消（推荐先清理磁盘）\n" +
                    "【取消】仍然继续",
                    "空间不足", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
                if (r == DialogResult.No) return;
                if (r == DialogResult.Yes)
                {
                    eng.WithBackup = false;
                    chkBackup.Checked = false;
                    spaceOk = eng.DiskPlan(out dmsg, out need);
                    if (!spaceOk)
                    {
                        if (MessageBox.Show(this, "关闭备份后空间仍偏紧：\n\n" + dmsg +
                            "\n\n仍要继续？", "空间仍然不足",
                            MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                    }
                }
            }

            string msg = string.Format(
                "即将压缩:\n\n{0}\n\n工作目录: {1}\n备份: {2}\n日志: {3}\n\n" +
                "· 可随时点「取消压缩」，已完成部分保留、下次续跑。\n" +
                "· 运行中勿关机 / 休眠。{4}",
                dmsg, eng.WorkRoot, eng.WithBackup ? "已开启" : "【未开启】", logPath ?? "(不可写)",
                eng.WithBackup ? "" : "\n· ⚠ 未开启备份：异常时只能靠 Steam 验证文件完整性重下。");

            if (MessageBox.Show(this, msg, "开始压缩？", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
                return;

            SetBusy(true);
            _compBusy = true;
            _eng = eng;
            btnGo.Enabled = true;
            btnGo.MainColor = Theme.ErrRed;
            btnGo.Text = "取消";
            btnGo.Invalidate();
            progBar.Visible = true;
            progBar.Value = 0;
            lblProg.Text = "准备中（解出压缩工具、清理上次残留）…";

            var t = new System.Threading.Thread(delegate ()
            {
                string summary = null;
                try
                {
                    eng.Line += (l) => { try { if (IsHandleCreated) BeginInvoke((Action)(() => lblProg.Text = l)); } catch { } };
                    eng.Tick += (done, tot, tail) =>
                    {
                        try
                        {
                            if (!IsHandleCreated) return;
                            BeginInvoke((Action)(() =>
                            {
                                _cpDone = done; _cpTot = tot;
                                int pct = tot == 0 ? 0 : (int)(done * 100L / tot);
                                progBar.Value = pct > 100 ? 100 : pct;
                                lblProg.Text = string.Format("压缩 [{0}/{1}] {2}", done, tot, tail);
                                lblStat.Text = "压缩进行中… 本次已节省 ~" + (eng.TotalSavedBytes / 1048576) + " MB";
                            }));
                        }
                        catch { }
                    };
                    // 单个大包内部的真实进度（解包按源偏移、压缩按新包体积），否则 10GB 包会看起来像卡死
                    eng.Stage += (pct, txt) =>
                    {
                        try
                        {
                            if (!IsHandleCreated) return;
                            BeginInvoke((Action)(() =>
                            {
                                if (pct < 0) pct = 0; if (pct > 99) pct = 99;
                                progBar.Value = pct;
                                lblProg.Text = string.Format("压缩 [{0}/{1}] {2} {3}%", _cpDone, _cpTot, txt, pct);
                            }));
                        }
                        catch { }
                    };
                    eng.RunSync();
                    summary = eng.BuildSummary();
                }
                catch (Exception ex)
                {
                    summary = "压缩异常: " + ex.Message + "\n\n日志: " + logPath;
                }
                finally
                {
                    try
                    {
                        if (IsHandleCreated)
                            BeginInvoke((Action)(() =>
                            {
                                _compBusy = false; _eng = null;
                                btnGo.MainColor = Theme.Gold; btnGo.Text = "开始";
                                progBar.Value = 100;
                                long mb = eng.TotalSavedBytes / 1048576;
                                lblStat.Text = eng.Abort
                                    ? "已取消（已完成部分保留，可再次点「开始」续跑）"
                                    : "完成，本次共节省 " + mb + " MB";
                                lblProg.Text = eng.Abort ? "已取消" : "完成";
                                SetBusy(false);
                                MessageBox.Show(this, summary ?? "完成。", eng.Abort ? "已取消" : "压缩完成",
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                            }));
                    }
                    catch { }
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        void RestoreCompress()
        {
            if (PaksDir == null || !Directory.Exists(PaksDir))
            {
                MessageBox.Show(this, "未找到游戏目录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            foreach (var proc in Process.GetProcessesByName("PostScriptum"))
            {
                MessageBox.Show(this, "检测到游戏正在运行，请先退出游戏再还原。", "游戏运行中", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int n = CompBackupCount();
            if (n == 0)
            {
                MessageBox.Show(this, "没有找到压缩备份。\n可使用 Steam 验证游戏文件完整性恢复官方文件。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var r = MessageBox.Show(this, "将还原 " + n + " 个被压缩的原 pak。\n\n继续？", "还原压缩", MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
            if (r != DialogResult.OK) return;
            SetBusy(true);
            var t = new System.Threading.Thread(delegate ()
            {
                try
                {
                    var eng = new CompressEngine
                    {
                        PaksDir = PaksDir,
                        WorkRoot = CompWorkRoot(),
                        BackupDir = CompBackupDir()
                    };
                    eng.RestoreSync();
                    BeginInvoke((Action)(() =>
                    {
                        lblStat.Text = "压缩备份已还原。";
                        MessageBox.Show(this, "还原完成。\n\n工作目录可安全删除: " + eng.WorkRoot, "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        SetBusy(false);
                    }));
                }
                catch (Exception ex)
                {
                    BeginInvoke((Action)(() =>
                    {
                        lblStat.Text = "还原异常: " + ex.Message;
                        SetBusy(false);
                    }));
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        public bool Install(bool writeRecord, bool doHan, bool doFont)
        {
            if (PaksDir == null || !Directory.Exists(PaksDir))
            {
                if (!Program.CLI) MessageBox.Show(this, "未找到游戏目录，请先手动选择。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            foreach (var proc in Process.GetProcessesByName("PostScriptum"))
            {
                if (Program.CLI) File.WriteAllText("sq44cn_cli_error.txt", "game running");
                else MessageBox.Show(this, "检测到游戏正在运行，请先退出游戏再安装。", "游戏运行中", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            bool hasRec = File.Exists(Path.Combine(PaksDir, Sql.RECORD));
            if (hasRec)
            {
                if (!Program.CLI)
                {
                    var r = MessageBox.Show(this, "检测到已有安装记录。\n继续安装会按当前状态重新备份？\n（已有的 .bak 备份不会被覆盖）", "重复安装", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (r != DialogResult.Yes) return false;
                }
            }
            var files = new List<string>();
            if (doHan) files.Add(Sql.PK999);
            if (doFont) files.Add(Sql.PK998);
            if (files.Count == 0) return false;
            SetBusy(true);
            int done = 0, total = files.Count * 2 + (writeRecord ? 1 : 0);
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("mode=" + ((doHan && doFont) ? "all" : (doHan ? "han" : "font")));
                sb.AppendLine("time=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                foreach (var pk in files)
                {
                    string dst = Path.Combine(PaksDir, pk);
                    if (File.Exists(dst + ".md5")) File.Delete(dst + ".md5");   // 清理历史校验残留
                    bool existed = File.Exists(dst);
                    sb.AppendLine(pk + "|existed=" + (existed ? "1" : "0"));
                    if (existed && !File.Exists(dst + ".bak"))
                    {
                        File.Copy(dst, dst + ".bak");
                    }
                    done++;
                    UpdateStat(string.Format("备忘 {0} 原状态… ({1}/{2})", pk.Substring(8, 3), done, total));
                    WriteBuffer(pk, ResourceBytes(pk));
                    done++;
                    UpdateStat(string.Format("写入 {0} 完成… ({1}/{2})", pk.Substring(8, 3), done, total));
                }
                if (writeRecord)
                {
                    File.WriteAllText(Path.Combine(PaksDir, Sql.RECORD), sb.ToString(), new UTF8Encoding(false));
                    done++;
                    UpdateStat(string.Format("写入安装记录… ({0}/{1})", done, total));
                }
                lblStat.Text = "✅ 安装完成，重启游戏后生效。";
                if (!Program.CLI && !_quietInstall) MessageBox.Show(this, "安装完成！\n\n重启游戏即可看到效果。\n若文字显示异常，可点「还原备份」一步回滚。", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                RefreshPath();
                return true;
            }
            catch (Exception ex)
            {
                lblStat.Text = "✗ " + ex.Message;
                if (Program.CLI) File.WriteAllText("sq44cn_cli_error.txt", ex.ToString());
                else MessageBox.Show(this, "安装失败: " + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally { SetBusy(false); }
        }

        public bool Restore()
        {
            if (PaksDir == null) return false;
            foreach (var proc in Process.GetProcessesByName("PostScriptum"))
            {
                if (Program.CLI) File.WriteAllText("sq44cn_cli_error.txt", "game running");
                else MessageBox.Show(this, "检测到游戏正在运行，请先退出游戏再还原。", "游戏运行中", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            string recp = Path.Combine(PaksDir, Sql.RECORD);
            if (!File.Exists(recp)) { btnRestore.Enabled = false; return false; }
            var targets = new List<string>();
            try
            {
                foreach (var l in File.ReadAllLines(recp, Encoding.UTF8))
                {
                    if (l.StartsWith("mode=") || l.StartsWith("time=")) continue;
                    string nm = l.Split('|')[0].Trim();
                    if (nm.StartsWith("pakchunk")) targets.Add(nm);
                }
            }
            catch { }
            if (targets.Count == 0) { targets.Add(Sql.PK999); targets.Add(Sql.PK998); }
            SetBusy(true);
            try
            {
                foreach (var pk in targets)
                {
                    string cur = Path.Combine(PaksDir, pk);
                    string bak = cur + ".bak";
                    if (File.Exists(cur)) File.Delete(cur);          // 删除安装的
                    if (File.Exists(cur + ".md5")) File.Delete(cur + ".md5");   // 清理校验残留
                    if (File.Exists(bak)) File.Move(bak, cur);      // 恢复原备份
                    // 若无bak(原本不存在) -> 保持删除, 即「还原=移除新增文件」
                }
                lblStat.Text = "↺ 已完成还原。";
                File.Delete(recp);
                if (!Program.CLI) MessageBox.Show(this, "已还原到安装前状态。", "还原完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                RefreshPath();
                return true;
            }
            catch (Exception ex)
            {
                lblStat.Text = "✗ " + ex.Message;
                if (Program.CLI) File.WriteAllText("sq44cn_cli_error.txt", ex.ToString());
                else MessageBox.Show(this, "还原失败: " + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally { SetBusy(false); }
        }

        void UpdateStat(string s) { lblStat.Text = s; if (!Program.CLI) Application.DoEvents(); }

        byte[] ResourceBytes(string pk)
        {
            // 优先用在线更新缓存（仅 pak999），失败回退内嵌
            if (pk == Sql.PK999)
            {
                try
                {
                    string cached = Updater.CachePath(pk);
                    if (File.Exists(cached))
                    {
                        byte[] c = File.ReadAllBytes(cached);
                        if (c.Length > 1024)
                        {
                            Program.Log("use cached pak999 len=" + c.Length);
                            return c;
                        }
                    }
                }
                catch (Exception ex) { Program.Log("cache pak999 unusable: " + ex.Message); }
            }
            // 内嵌段读取统一走 Sql.GetResource（资源表 v2 的唯一实现，避免两处格式各自演进）
            return Sql.GetResource(pk);
        }

        void WriteBuffer(string pk, byte[] data)
        {
            string dst = Path.Combine(PaksDir, pk);
            Program.Log("WriteBuffer start: " + dst + " len=" + data.Length);
            File.WriteAllBytes(dst, data);
            // 写后读回校验 (不留 .md5 垃圾文件)
            byte[] back = File.ReadAllBytes(dst);
            if (back.Length != data.Length)
                throw new IOException(string.Format("文件 {0} 写入校验失败: 读回长度 {1} != 预期 {2}", pk, back.Length, data.Length));
            byte[] h1, h2;
            using (var m = MD5.Create()) { h1 = m.ComputeHash(data); }
            using (var m = MD5.Create()) { h2 = m.ComputeHash(back); }
            for (int i = 0; i < h1.Length; i++)
                if (h1[i] != h2[i])
                    throw new IOException("文件 " + pk + " 写入校验失败: MD5 不一致");
            Program.Log("WriteBuffer ok: " + pk);
        }

        static int FindLast(byte[] arr, byte[] pat)
        {
            for (int i = arr.Length - pat.Length; i >= 0; i--)
            {
                bool ok = true;
                for (int j = 0; j < pat.Length; j++) if (arr[i + j] != pat[j]) { ok = false; break; }
                if (ok) return i;
            }
            return -1;
        }

    }

    // =========================================================================
    // 在线更新
    //   启动后台拉取 manifest.json（超时 5s）→ 与当前 pak999 的 SHA256 比对
    //   → 不一致才提示下载；下载后强制校验 size + SHA256 才写入缓存
    //   → 安装时优先用缓存，否则回退内嵌资源
    //   任何失败 / 断网 / 超时一律静默，绝不阻塞安装
    //   注意：exe 内只允许出现域名，禁止硬编码 IP（家宽 DDNS 会漂移）
    // =========================================================================
    public static class Updater
    {
        public const string Version = "5.0";
        public const string ManifestUrl = "https://pan.gt730.top:1234/s44/manifest.json";
        public const int TimeoutMs = 5000;
        public const string UserAgent = "Squad44CN-Installer/5.0";

        public class Info
        {
            public string Version = "";
            public string File = "";
            public string Url = "";
            public long Size = 0;
            public string Sha256 = "";
            public string Changelog = "";
            public string MinInstaller = "";
            public string InstallerVersion = "";
            public string InstallerPage = "";
        }

        public static string CacheDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Squad44CN", "cache");
            }
        }

        public static string CachePath(string name)
        {
            return Path.Combine(CacheDir, name);
        }

        // WebClient 没有 Timeout 属性，必须重写 GetWebRequest，否则默认 100 秒才超时
        class TWebClient : System.Net.WebClient
        {
            public int Timeout = Updater.TimeoutMs;
            protected override System.Net.WebRequest GetWebRequest(Uri address)
            {
                System.Net.WebRequest r = base.GetWebRequest(address);
                if (r != null) r.Timeout = Timeout;
                return r;
            }
        }

        public static System.Net.WebClient NewClient()
        {
            // .NET 4.x 默认可能不启用 TLS1.2，而服务器只开 TLS1.2/1.3 —— 不设会握手失败
            try { System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; }
            catch { }
            var wc = new TWebClient();
            wc.Encoding = Encoding.UTF8;
            wc.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
            wc.Headers.Add("User-Agent", UserAgent);
            return wc;
        }

        public static Info Fetch()
        {
            using (var wc = NewClient())
            {
                string json = wc.DownloadString(ManifestUrl);
                return Parse(json);
            }
        }

        public static string Sha256Hex(byte[] data)
        {
            using (var sha = SHA256.Create())
            {
                return Hex(sha.ComputeHash(data));
            }
        }

        public static string Sha256File(string path)
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var sha = SHA256.Create())
            {
                return Hex(sha.ComputeHash(fs));
            }
        }

        static string Hex(byte[] h)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < h.Length; i++) sb.Append(h[i].ToString("x2"));
            return sb.ToString();
        }

        // ---------- 极简 JSON 解析（只取固定结构的字段，避免新增依赖） ----------
        public static Info Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            string pak = Section(json, "pak999");
            if (pak == null) return null;
            var inf = new Info();
            inf.Version = Field(pak, "version");
            inf.File = Field(pak, "file");
            inf.Url = Field(pak, "url");
            inf.Size = FieldLong(pak, "size");
            inf.Sha256 = Field(pak, "sha256");
            inf.Changelog = Field(pak, "changelog");
            inf.MinInstaller = Field(pak, "min_installer");
            string ins = Section(json, "installer");
            if (ins != null)
            {
                inf.InstallerVersion = Field(ins, "version");
                inf.InstallerPage = Field(ins, "page");
            }
            if (string.IsNullOrEmpty(inf.Sha256)) return null;
            if (string.IsNullOrEmpty(inf.Url)) inf.Url = "https://pan.gt730.top:1234/s44/" + inf.File;
            return inf;
        }

        // 取 "name": { ... } 的内部文本，正确处理字符串内的花括号
        static string Section(string json, string name)
        {
            int k = json.IndexOf("\"" + name + "\"", StringComparison.Ordinal);
            if (k < 0) return null;
            int s = json.IndexOf('{', k);
            if (s < 0) return null;
            int depth = 0;
            bool instr = false, esc = false;
            for (int i = s; i < json.Length; i++)
            {
                char c = json[i];
                if (instr)
                {
                    if (esc) esc = false;
                    else if (c == '\\') esc = true;
                    else if (c == '"') instr = false;
                    continue;
                }
                if (c == '"') { instr = true; continue; }
                if (c == '{') depth++;
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0) return json.Substring(s + 1, i - s - 1);
                }
            }
            return null;
        }

        static string Field(string sec, string key)
        {
            int k = sec.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
            if (k < 0) return "";
            int c = sec.IndexOf(':', k);
            if (c < 0) return "";
            int i = c + 1;
            while (i < sec.Length && char.IsWhiteSpace(sec[i])) i++;
            if (i >= sec.Length) return "";
            if (sec[i] == '"')
            {
                i++;
                var sb = new StringBuilder();
                while (i < sec.Length)
                {
                    char ch = sec[i];
                    if (ch == '\\' && i + 1 < sec.Length)
                    {
                        char n = sec[i + 1];
                        if (n == 'n') { sb.Append('\n'); i += 2; continue; }
                        if (n == 't') { sb.Append('\t'); i += 2; continue; }
                        if (n == 'r') { sb.Append('\r'); i += 2; continue; }
                        sb.Append(n); i += 2; continue;
                    }
                    if (ch == '"') break;
                    sb.Append(ch); i++;
                }
                return sb.ToString();
            }
            int e = i;
            while (e < sec.Length && sec[e] != ',' && sec[e] != '}') e++;
            return sec.Substring(i, e - i).Trim();
        }

        static long FieldLong(string sec, string key)
        {
            long n = 0;
            long.TryParse(Field(sec, key), out n);
            return n;
        }
    }

    // 轻量进度条（与面板风格一致）
    public class UBar : Control
    {
        int _v;
        public int Value { get { return _v; } set { _v = value; if (_v < 0) _v = 0; if (_v > 100) _v = 100; Invalidate(); } }
        public UBar()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Card);
            int h = Height - 1;
            using (var track = Round.Of(new Rectangle(0, 0, Width - 1, h), h / 2))
            {
                using (var b = new SolidBrush(Theme.Dark ? Color.FromArgb(58, 58, 58) : Color.FromArgb(222, 222, 222)))
                    g.FillPath(b, track);
                if (_v > 0)
                {
                    int w = (int)Math.Round((Width - 1) * (_v / 100.0));
                    if (w > 2)
                        using (var fill = Round.Of(new Rectangle(0, 0, w, h), h / 2))
                        using (var b2 = new SolidBrush(Theme.Gold)) g.FillPath(b2, fill);
                }
            }
        }
    }

    // 发现新版的提示窗体
    public class UpdateForm : Form
    {
        public bool Applied = false;
        Updater.Info _info;
        UBar _bar;
        Label _lbStat;
        FButton _btnDl, _btnSkip;
        System.Net.WebClient _wc;
        string _tmp;

        public UpdateForm(Updater.Info info)
        {
            _info = info;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            Font = Theme.F10;
            ForeColor = Theme.TextMain;
            Dpi.Init(this);
            ClientSize = Dpi.Z(430, 256);
            Text = "发现新版汉化文本";
            BuildUI();
        }

        void BuildUI()
        {
            var lbTitle = new Label
            {
                Text = "发现新版汉化文本",
                Font = Theme.F15,
                ForeColor = Theme.Gold,
                Location = Dpi.P(20, 16),
                AutoSize = true
            };
            Controls.Add(lbTitle);

            string ver = string.IsNullOrEmpty(_info.Version) ? "未知" : _info.Version;
            string mb = (_info.Size / 1048576.0).ToString("F1") + " MB";
            var lbInfo = new Label
            {
                Text = "服务器版本：" + ver + "    大小：" + mb + "\n" +
                       "安装后将使用服务器上的新版汉化文本。",
                Font = Theme.F10,
                ForeColor = Theme.TextMain,
                Location = Dpi.P(20, 50),
                Size = Dpi.Z(390, 40)
            };
            Controls.Add(lbInfo);

            string chg = string.IsNullOrEmpty(_info.Changelog) ? "（服务器未提供更新说明）" : _info.Changelog;
            var lbChg = new Label
            {
                Text = chg,
                Font = Theme.F9,
                ForeColor = Theme.TextDim,
                Location = Dpi.P(20, 92),
                Size = Dpi.Z(390, 46)
            };
            Controls.Add(lbChg);

            // 若服务器要求更新的安装器版本，给一个打开网盘的入口
            if (!string.IsNullOrEmpty(_info.MinInstaller) &&
                !string.Equals(_info.MinInstaller, Updater.Version, StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrEmpty(_info.InstallerPage))
            {
                var lbNew = new Label
                {
                    Text = "另有新版安装器 " + _info.InstallerVersion + "，点此打开网盘下载",
                    Font = Theme.F9,
                    ForeColor = Theme.WarnAmber,
                    Cursor = Cursors.Hand,
                    Location = Dpi.P(20, 138),
                    Size = Dpi.Z(390, 18)
                };
                lbNew.Click += (s, e) =>
                {
                    try { Process.Start(_info.InstallerPage); }
                    catch { }
                };
                Controls.Add(lbNew);
            }

            _bar = new UBar { Location = Dpi.P(20, 162), Size = Dpi.Z(390, 10), Visible = false };
            Controls.Add(_bar);

            _lbStat = new Label
            {
                Text = "当前内置版本与服务器不一致。",
                Font = Theme.F9,
                ForeColor = Theme.TextDim,
                Location = Dpi.P(20, 178),
                Size = Dpi.Z(390, 18)
            };
            Controls.Add(_lbStat);

            _btnDl = new FButton
            {
                Text = "下载更新",
                MainColor = Theme.ArmyGreen,
                Location = Dpi.P(20, 204),
                Size = Dpi.Z(180, 40)
            };
            _btnDl.Click += (s, e) => StartDownload();
            Controls.Add(_btnDl);

            _btnSkip = new FButton
            {
                Text = "使用内置版本",
                Outline = true,
                MainColor = Theme.TextDim,
                Location = Dpi.P(230, 204),
                Size = Dpi.Z(180, 40)
            };
            _btnSkip.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(_btnSkip);
        }

        void StartDownload()
        {
            try { Directory.CreateDirectory(Updater.CacheDir); }
            catch (Exception ex) { _lbStat.Text = "无法创建缓存目录: " + ex.Message; return; }

            _tmp = Updater.CachePath(Sql.PK999 + ".tmp");
            if (File.Exists(_tmp)) { try { File.Delete(_tmp); } catch { } }

            _btnDl.Enabled = false;
            _bar.Visible = true;
            _bar.Value = 0;
            _lbStat.Text = "正在下载…";

            _wc = Updater.NewClient();
            _wc.DownloadProgressChanged += OnProgress;
            _wc.DownloadFileCompleted += OnDone;
            try { _wc.DownloadFileAsync(new Uri(_info.Url), _tmp); }
            catch (Exception ex)
            {
                _lbStat.Text = "下载失败: " + ex.Message;
                _btnDl.Enabled = true;
            }
        }

        void OnProgress(object sender, System.Net.DownloadProgressChangedEventArgs e)
        {
            int pct = e.ProgressPercentage;
            if (pct < 0) pct = 0;
            if (pct > 100) pct = 100;
            _bar.Value = pct;
            _lbStat.Text = string.Format("正在下载… {0}%  ({1:N0} / {2:N0} KB)",
                pct, e.BytesReceived / 1024, e.TotalBytesToReceive / 1024);
        }

        void OnDone(object sender, System.ComponentModel.AsyncCompletedEventArgs e)
        {
            if (e.Cancelled) { _lbStat.Text = "已取消"; _btnDl.Enabled = true; return; }
            if (e.Error != null)
            {
                _lbStat.Text = "下载失败: " + e.Error.Message;
                _btnDl.Enabled = true;
                return;
            }
            try
            {
                var fi = new FileInfo(_tmp);
                if (_info.Size > 0 && fi.Length != _info.Size)
                    throw new IOException(string.Format("大小不符: 实得 {0:N0}，应为 {1:N0}", fi.Length, _info.Size));
                string sha = Updater.Sha256File(_tmp);
                if (!string.Equals(sha, _info.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("校验失败: SHA256 与服务器不一致，已丢弃");

                string dst = Updater.CachePath(Sql.PK999);
                if (File.Exists(dst)) File.Delete(dst);
                File.Move(_tmp, dst);

                _bar.Value = 100;
                Applied = true;
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                _lbStat.Text = ex.Message;
                _btnDl.Enabled = true;
            }
            finally
            {
                if (_wc != null) { try { _wc.Dispose(); } catch { } _wc = null; }
            }
        }
    }

    static class Program
    {
        public static bool CLI = false;
        public static void Log(string msg)
        {
            if (!CLI) return;
            try { System.IO.File.AppendAllText(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "sq44cn_diag.log"), msg + "\n"); } catch { }
        }
        [STAThread]
        static void Main(string[] args)
        {
            Application.ThreadException += (s, e) => { try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "sq44cn_crash.txt"), e.Exception.ToString()); } catch { } };
            AppDomain.CurrentDomain.UnhandledException += (s, e) => { try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "sq44cn_crash.txt"), "DOMAIN: " + e.ExceptionObject); } catch { } };
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // 静默参数解析
            string dir = null, mode = "gui";
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i].StartsWith("/dir=", StringComparison.OrdinalIgnoreCase)) dir = args[i].Substring(5);
                else if (args[i].StartsWith("/mode=", StringComparison.OrdinalIgnoreCase)) mode = args[i].Substring(6).ToLower();
            }
            if (mode != "gui")
            {
                // 命令行模式: 供自测
                CLI = true;
                try
                {
                    // CLI 安全性: 只接受精确目录, 不做全盘兜底扫描(避免误伤其他客户端)
                    string paks = null;
                    if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                    {
                        File.WriteAllText("sq44cn_cli_error.txt", "bad /dir=" + dir);
                        return;
                    }
                    if (File.Exists(Path.Combine(dir, "pakchunk0-WindowsNoEditor.pak")))
                        paks = Path.GetFullPath(dir);                                   // dir 直接就是 Paks
                    else if (File.Exists(Path.Combine(dir, "PostScriptum", "Content", "Paks", "pakchunk0-WindowsNoEditor.pak")))
                        paks = Path.GetFullPath(Path.Combine(dir, "PostScriptum", "Content", "Paks"));
                    else if (File.Exists(Path.Combine(dir, "Content", "Paks", "pakchunk0-WindowsNoEditor.pak")))
                        paks = Path.GetFullPath(Path.Combine(dir, "Content", "Paks"));
                    if (paks == null) { File.WriteAllText("sq44cn_cli_error.txt", "PaksDir not found for " + dir); return; }
                    var f = new MainForm();
                    f.PaksDir = paks;
                    bool ok = false;
                    switch (mode)
                    {
                        case "all": ok = f.Install(true, true, true); break;
                        case "han": ok = f.Install(true, true, false); break;
                        case "restore": ok = f.Restore(); break;
                        case "compress": ok = f.CliCompress(); break;
                        case "compressrestore": ok = f.CliCompressRestore(); break;
                    }
                    if (ok) File.WriteAllText("sq44cn_cli_done.txt", "ok " + DateTime.Now.ToString("s"));
                    else if (!File.Exists("sq44cn_cli_error.txt")) File.WriteAllText("sq44cn_cli_error.txt", "failed " + mode);
                }
                catch (Exception ex) { File.WriteAllText("sq44cn_cli_error.txt", ex.ToString()); }
                return;
            }
            Application.Run(new MainForm());
        }
    }
}
