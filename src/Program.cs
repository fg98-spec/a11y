using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PmAssistant
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => Report(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Report(e.ExceptionObject as Exception);
            try
            {
                Application.Run(new MainForm(args.Length > 0 ? args[0] : ""));
            }
            catch (Exception ex) { Report(ex); }
        }

        static void Report(Exception ex)
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PmAssistant");
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "crash.log"),
                    DateTime.Now.ToString() + "\r\n" + (ex == null ? "null" : ex.ToString()), Encoding.UTF8);
            }
            catch { }
            MessageBox.Show(ex == null ? "未知错误" : ex.ToString(), "PM助手启动崩溃",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ================= 新拟物化视觉系统 =================
    static class Neu
    {
        public static readonly Color Base = Color.FromArgb(228, 233, 242);
        public static readonly Color Light = Color.FromArgb(255, 255, 255);
        public static readonly Color Dark = Color.FromArgb(163, 177, 198);
        public static readonly Color Ink = Color.FromArgb(51, 65, 92);
        public static readonly Color Muted = Color.FromArgb(124, 139, 163);
        public static readonly Color Accent = Color.FromArgb(47, 107, 255);
        public static readonly Color Amber = Color.FromArgb(245, 158, 11);
        public static readonly Color Green = Color.FromArgb(34, 160, 107);
        public static readonly Color Red = Color.FromArgb(229, 72, 77);
        public static readonly Color Teal = Color.FromArgb(14, 165, 165);
        public static readonly Font F = new Font("Microsoft YaHei UI", 9F);
        public static readonly Font FB = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
        public static readonly Font FS = new Font("Microsoft YaHei UI", 8.5F);
        public static readonly Font FT = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);

        public static GraphicsPath Round(Rectangle r, int rad)
        {
            var p = new GraphicsPath();
            int d = Math.Max(2, rad * 2);
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Raised(Graphics g, Rectangle r, int rad, int dist, float boost)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            const int steps = 5;
            for (int i = steps; i >= 1; i--)
            {
                int off = (int)Math.Ceiling((double)dist * i / steps);
                int a = (int)((18 + boost) * (steps - i + 1) / (float)steps);
                using (var p = Round(new Rectangle(r.X + off, r.Y + off, r.Width, r.Height), rad))
                using (var b = new SolidBrush(Color.FromArgb(Math.Min(a, 60), Dark))) g.FillPath(b, p);
                using (var p = Round(new Rectangle(r.X - off, r.Y - off, r.Width, r.Height), rad))
                using (var b = new SolidBrush(Color.FromArgb(Math.Min(a + 12, 95), Light))) g.FillPath(b, p);
            }
            using (var p = Round(r, rad)) using (var b = new SolidBrush(Base)) g.FillPath(b, p);
        }

        public static void Inset(Graphics g, Rectangle r, int rad)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = Round(r, rad)) using (var b = new SolidBrush(Base)) g.FillPath(b, p);
            for (int i = 0; i < 3; i++)
            {
                var rr = Rectangle.Inflate(r, -(i + 1), -(i + 1));
                if (rr.Width < 6 || rr.Height < 6) break;
                int a = 58 - i * 17;
                using (var p = Round(rr, Math.Max(2, rad - i)))
                using (var br = new LinearGradientBrush(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2),
                    Color.FromArgb(a, Dark), Color.FromArgb(a, Light), LinearGradientMode.ForwardDiagonal))
                using (var pen = new Pen(br, 1.6f)) g.DrawPath(pen, p);
            }
        }

        public static void Db(Control c)
        {
            var m = typeof(Control).GetMethod("SetStyle",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            m.Invoke(c, new object[] {
                ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true });
        }
    }

    class NeuButton : Control
    {
        public string Kind = "";
        bool pressed, hover;
        public NeuButton(string text)
        {
            Text = text; Neu.Db(this);
            Size = new Size(130, 38); Cursor = Cursors.Hand;
            Font = Neu.F; ForeColor = Neu.Ink; Margin = new Padding(4);
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var r = new Rectangle(3, 3, Width - 7, Height - 7);
            if (pressed) Neu.Inset(g, r, 12);
            else Neu.Raised(g, r, 12, hover ? 7 : 5, hover ? 8 : 0);
            Color tc = Kind == "primary" ? Neu.Accent : Kind == "danger" ? Neu.Red : Neu.Ink;
            TextRenderer.DrawText(g, Text, Kind == "" ? Neu.F : Neu.FB, r, tc,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if (Kind == "primary")
                using (var b = new SolidBrush(Color.FromArgb(140, Neu.Accent)))
                using (var p = Neu.Round(new Rectangle(r.X + r.Width / 2 - 14, r.Bottom - 7, 28, 3), 2)) g.FillPath(b, p);
            if (Focused)
                using (var p = Neu.Round(r, 12))
                using (var pen = new Pen(Color.FromArgb(90, Neu.Accent), 1.5f)) g.DrawPath(pen, p);
        }
    }

    class NeuCheck : Control
    {
        bool ck;
        public event EventHandler CheckedChanged;
        public bool Checked
        {
            get { return ck; }
            set { if (ck != value) { ck = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
        }
        public NeuCheck(string text)
        {
            Text = text; Neu.Db(this); Font = Neu.F; Cursor = Cursors.Hand; Margin = new Padding(4, 6, 4, 4);
            SizeTo();
        }
        void SizeTo()
        {
            var w = TextRenderer.MeasureText(Text, Neu.F).Width;
            Size = new Size(52 + w + 6, 30);
        }
        protected override void OnTextChanged(EventArgs e) { SizeTo(); base.OnTextChanged(e); }
        protected override void OnMouseClick(MouseEventArgs e) { Checked = !Checked; base.OnMouseClick(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            int pw = 44, ph = 22, y = (Height - ph) / 2;
            var groove = new Rectangle(0, y, pw, ph);
            Neu.Inset(g, groove, ph / 2);
            if (ck)
                using (var p = Neu.Round(Rectangle.Inflate(groove, -2, -2), ph / 2))
                using (var b = new SolidBrush(Color.FromArgb(70, Neu.Accent))) g.FillPath(b, p);
            int kx = ck ? pw - 21 : 3;
            var knob = new Rectangle(kx, y + 2, 18, 18);
            using (var p = Neu.Round(knob, 9))
            using (var b = new SolidBrush(ck ? Neu.Accent : Neu.Light)) g.FillPath(b, p);
            using (var p = Neu.Round(knob, 9))
            using (var pen = new Pen(Color.FromArgb(70, Neu.Dark), 1f)) g.DrawPath(pen, p);
            TextRenderer.DrawText(g, Text, Neu.F, new Rectangle(pw + 8, 0, Width - pw - 8, Height), Neu.Ink,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }
    }

    class NeuText : Panel
    {
        public TextBox Inner = new TextBox();
        public NeuText(int w, string text = "", bool multi = false, int h = 32)
        {
            Neu.Db(this); BackColor = Neu.Base; Size = new Size(w, h);
            Padding = new Padding(11, 7, 11, 6); Margin = new Padding(4);
            Inner.BorderStyle = BorderStyle.None; Inner.BackColor = Neu.Base;
            Inner.ForeColor = Neu.Ink; Inner.Font = Neu.F; Inner.Dock = DockStyle.Fill;
            Inner.Multiline = multi;
            if (multi) { Inner.ScrollBars = ScrollBars.Vertical; Inner.WordWrap = false; }
            Inner.Text = text;
            Controls.Add(Inner);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Neu.Inset(e.Graphics, new Rectangle(1, 1, Width - 3, Height - 3), 10);
            base.OnPaint(e);
        }
        public override string Text { get { return Inner.Text; } set { Inner.Text = value; } }
        public string[] Lines { get { return Inner.Lines; } set { Inner.Lines = value; } }
        public bool ReadOnly { get { return Inner.ReadOnly; } set { Inner.ReadOnly = value; Inner.ForeColor = Neu.Muted; } }
        public void AppendText(string s) { Inner.AppendText(s); }
        public new event EventHandler TextChanged { add { Inner.TextChanged += value; } remove { Inner.TextChanged -= value; } }
    }

    class NeuCombo : Panel
    {
        public ComboBox Inner = new ComboBox();
        public NeuCombo(int w)
        {
            Neu.Db(this); BackColor = Neu.Base; Size = new Size(w, 34);
            Padding = new Padding(9, 5, 6, 5); Margin = new Padding(4);
            Inner.FlatStyle = FlatStyle.Flat; Inner.BackColor = Neu.Base; Inner.ForeColor = Neu.Ink;
            Inner.Font = Neu.F; Inner.Dock = DockStyle.Fill;
            Inner.DrawMode = DrawMode.OwnerDrawFixed; Inner.ItemHeight = 26;
            Inner.DrawItem += (s, e) =>
            {
                if (e.Index < 0) return;
                bool sel = (e.State & DrawItemState.Selected) != 0;
                using (var b = new SolidBrush(sel ? Color.FromArgb(36, Neu.Accent) : Neu.Base)) e.Graphics.FillRectangle(b, e.Bounds);
                TextRenderer.DrawText(e.Graphics, Convert.ToString(Inner.Items[e.Index]), Neu.F, e.Bounds, Neu.Ink,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            };
            Controls.Add(Inner);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Neu.Inset(e.Graphics, new Rectangle(1, 1, Width - 3, Height - 3), 10);
            base.OnPaint(e);
        }
        public ComboBox.ObjectCollection Items { get { return Inner.Items; } }
        public object SelectedItem { get { return Inner.SelectedItem; } set { Inner.SelectedItem = value; } }
        public int SelectedIndex { get { return Inner.SelectedIndex; } set { Inner.SelectedIndex = value; } }
        public override string Text { get { return Inner.Text; } set { Inner.Text = value; } }
        public ComboBoxStyle DropDownStyle { get { return Inner.DropDownStyle; } set { Inner.DropDownStyle = value; } }
        public event EventHandler SelectedIndexChanged { add { Inner.SelectedIndexChanged += value; } remove { Inner.SelectedIndexChanged -= value; } }
        public new event EventHandler TextChanged { add { Inner.TextChanged += value; } remove { Inner.TextChanged -= value; } }
    }

    class NeuSlider : Control
    {
        int min = 1, max = 200, val = 10; bool drag;
        public event EventHandler ValueChanged;
        public int Minimum { get { return min; } set { min = value; Invalidate(); } }
        public int Maximum { get { return max; } set { max = value; Invalidate(); } }
        public int Value
        {
            get { return val; }
            set { int v = Math.Max(min, Math.Min(max, value)); if (v != val) { val = v; Invalidate(); if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); } }
        }
        public NeuSlider() { Neu.Db(this); Size = new Size(260, 30); Cursor = Cursors.Hand; Margin = new Padding(4, 6, 4, 4); }
        int KnobX() { return 10 + (int)((Width - 20) * (val - min) / (float)Math.Max(1, max - min)); }
        void FromMouse(int x) { Value = min + (int)Math.Round((Math.Max(10, Math.Min(Width - 10, x)) - 10) / (float)(Width - 20) * (max - min)); }
        protected override void OnMouseDown(MouseEventArgs e) { drag = true; FromMouse(e.X); base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { if (drag) FromMouse(e.X); base.OnMouseMove(e); }
        protected override void OnMouseUp(MouseEventArgs e) { drag = false; base.OnMouseUp(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            var groove = new Rectangle(8, Height / 2 - 4, Width - 16, 8);
            Neu.Inset(g, groove, 4);
            int kx = KnobX();
            using (var p = Neu.Round(new Rectangle(groove.X, groove.Y, Math.Max(4, kx - groove.X), groove.Height), 4))
            using (var b = new SolidBrush(Color.FromArgb(130, Neu.Accent))) g.FillPath(b, p);
            var knob = new Rectangle(kx - 10, Height / 2 - 10, 20, 20);
            using (var p = Neu.Round(knob, 10)) using (var b = new SolidBrush(Neu.Light)) g.FillPath(b, p);
            using (var p = Neu.Round(knob, 10)) using (var pen = new Pen(drag ? Neu.Accent : Neu.Dark, 1.6f)) g.DrawPath(pen, p);
        }
    }

    class NeuChip : Control
    {
        public NeuChip(string t)
        {
            Text = t; Neu.Db(this); Font = Neu.FS;
            Size = new Size(TextRenderer.MeasureText(t, Neu.FS).Width + 18, 26);
            Margin = new Padding(3);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Neu.Raised(e.Graphics, new Rectangle(2, 2, Width - 5, Height - 5), 12, 3, 0);
            TextRenderer.DrawText(e.Graphics, Text, Neu.FS, ClientRectangle, Neu.Ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    class NeuCard : Panel
    {
        public FlowLayoutPanel Body = new FlowLayoutPanel();
        public NeuCard(string title, int w)
        {
            Neu.Db(this); BackColor = Neu.Base; Width = w; AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink; Margin = new Padding(0, 0, 0, 16);
            Body.FlowDirection = FlowDirection.TopDown; Body.WrapContents = true;
            Body.AutoSize = true; Body.Dock = DockStyle.Top; Body.BackColor = Neu.Base;
            Body.Padding = new Padding(16, 12, 16, 14);
            if (title != "")
            {
                var t = new Label { Text = title, Font = Neu.FB, ForeColor = Neu.Ink, AutoSize = true, Margin = new Padding(0, 0, 0, 8) };
                Body.Controls.Add(t);
            }
            Controls.Add(Body);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Neu.Raised(e.Graphics, new Rectangle(4, 4, Width - 9, Height - 9), 16, 6, 0);
            base.OnPaint(e);
        }
    }

    class NeuStatus : Control
    {
        Color led = Neu.Muted; string msg = "未对接";
        public NeuStatus() { Neu.Db(this); Size = new Size(360, 36); Margin = new Padding(6, 4, 6, 4); }
        public void Set(string m, Color c) { msg = m; led = c; Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Neu.Inset(g, new Rectangle(1, 1, Width - 3, Height - 3), 16);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Color.FromArgb(60, led))) g.FillEllipse(b, 12, 10, 16, 16);
            using (var b = new SolidBrush(led)) g.FillEllipse(b, 16, 14, 8, 8);
            TextRenderer.DrawText(g, msg, Neu.F, new Rectangle(36, 0, Width - 42, Height), Neu.Ink,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }
    }

    class NeuLogo : Control
    {
        public NeuLogo() { Neu.Db(this); Size = new Size(46, 46); Margin = new Padding(4, 2, 8, 2); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Neu.Raised(g, new Rectangle(3, 3, 40, 40), 14, 5, 0);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Neu.Accent)) g.FillRectangle(b, 20, 10, 6, 16);
            using (var p = new Pen(Neu.Teal, 2f)) { g.DrawLine(p, 20, 14, 26, 18); g.DrawLine(p, 20, 19, 26, 23); }
            using (var b = new SolidBrush(Neu.Amber)) g.FillPolygon(b, new Point[] { new Point(20, 26), new Point(26, 26), new Point(23, 33) });
        }
    }

    class NeuTabs : Control
    {
        public class TabCollection
        {
            NeuTabs o; List<Panel> list = new List<Panel>();
            public TabCollection(NeuTabs owner) { o = owner; }
            public void Add(Panel p) { list.Add(p); o.Register(p); }
            public int Count { get { return list.Count; } }
            public Panel this[int i] { get { return list[i]; } }
        }
        public TabCollection TabPages;
        Panel content = new Panel();
        List<Rectangle> hits = new List<Rectangle>();
        int sel = -1; const int HH = 54;
        public NeuTabs()
        {
            Neu.Db(this); BackColor = Neu.Base; TabPages = new TabCollection(this);
            Padding = new Padding(0, HH, 0, 0);
            content.Dock = DockStyle.Fill; content.BackColor = Neu.Base;
            Controls.Add(content);
        }
        public void Register(Panel p)
        {
            p.Dock = DockStyle.Fill; p.BackColor = Neu.Base; p.Visible = false;
            content.Controls.Add(p);
            if (sel < 0) SelectedIndex = 0;
            Invalidate();
        }
        public int SelectedIndex
        {
            get { return sel; }
            set
            {
                if (value < 0 || value >= TabPages.Count) return;
                sel = value;
                for (int i = 0; i < TabPages.Count; i++) TabPages[i].Visible = i == sel;
                Invalidate();
            }
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            for (int i = 0; i < hits.Count; i++) if (hits[i].Contains(e.Location)) { SelectedIndex = i; break; }
            base.OnMouseDown(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; hits.Clear();
            int x = 10;
            for (int i = 0; i < TabPages.Count; i++)
            {
                string t = TabPages[i].Text;
                int w = TextRenderer.MeasureText(t, Neu.FB).Width + 34;
                var r = new Rectangle(x, 10, w, 36); hits.Add(r);
                if (i == sel)
                {
                    Neu.Raised(g, r, 14, 5, 4);
                    TextRenderer.DrawText(g, t, Neu.FB, r, Neu.Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    using (var b = new SolidBrush(Neu.Accent))
                    using (var p = Neu.Round(new Rectangle(r.X + r.Width / 2 - 12, r.Bottom - 6, 24, 3), 2)) g.FillPath(b, p);
                }
                else
                {
                    TextRenderer.DrawText(g, t, Neu.F, r, Neu.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                x += w + 8;
            }
            using (var b = new SolidBrush(Color.FromArgb(50, Neu.Dark))) g.FillRectangle(b, 0, HH - 2, Width, 1);
        }
    }

    // ================= 数据 =================
    public class ToolItem
    {
        public string 刀具 { get; set; }
        public double 直径 { get; set; }
        public double R角 { get; set; }
        public double 刃长 { get; set; }
        public int 转速S { get; set; }
        public int 进给F { get; set; }
        public double 余量 { get; set; }
        public string 备注 { get; set; }
        public ToolItem() { 刀具 = "新刀具"; 直径 = 10; 刃长 = 20; 转速S = 8000; 进给F = 2000; 备注 = ""; }
    }

    public class Config
    {
        public string PmExe { get; set; }
        public string RootDir { get; set; }
        public bool AutoStart { get; set; }
        public bool AutoToday { get; set; }
        public List<string> SubFolders { get; set; }
        public List<string> Recent { get; set; }
        public List<ToolItem> ToolLib { get; set; }
        public Dictionary<string, string> Macros { get; set; }
        public string FolderType { get; set; }
        public string FolderName { get; set; }
        public int NumStart { get; set; }
        public int NumStep { get; set; }
        public int NumCount { get; set; }
        public int NumPad { get; set; }
        public bool Numbered { get; set; }
        public Config()
        {
            PmExe = ""; RootDir = @"D:\CNC项目";
            AutoStart = true; AutoToday = false;
            SubFolders = new List<string> { "01_原始图档", "02_工艺文件", "03_NC程序", "04_程序单", "05_刀路备份", "06_截图", "07_修改记录" };
            Recent = new List<string>();
            ToolLib = new List<ToolItem> {
                new ToolItem{刀具="D16R0.8圆鼻",直径=16,R角=0.8,刃长=35,转速S=6000,进给F=3000},
                new ToolItem{刀具="D10平刀",直径=10,刃长=25,转速S=8000,进给F=2500},
                new ToolItem{刀具="D8平刀",直径=8,刃长=20,转速S=9000,进给F=2200},
                new ToolItem{刀具="D6平刀",直径=6,刃长=15,转速S=10000,进给F=2000},
                new ToolItem{刀具="D4平刀",直径=4,刃长=12,转速S=12000,进给F=1500},
                new ToolItem{刀具="R5球刀",直径=10,R角=5,刃长=25,转速S=10000,进给F=3000},
                new ToolItem{刀具="R3球刀",直径=6,R角=3,刃长=15,转速S=12000,进给F=2500},
                new ToolItem{刀具="R1球刀",直径=2,R角=1,刃长=6,转速S=15000,进给F=1200}
            };
            Macros = new Dictionary<string, string> {
                { "保存项目", "PROJECT SAVE" },
                { "另存项目", "PROJECT SAVE AS \"{PATH}\"" },
                { "导入模型", "IMPORT MODEL \"{FILE}\"" },
                { "建文件夹", "CREATE FOLDER \"{TYPE}\" \"{NAME}\"" },
                { "打开项目", "PROJECT OPEN \"{DIR}\"" },
                { "读刀路", "FILE OPEN \"{OUT}\" FOR WRITE AS out\r\nFOREACH $tp IN folder('Toolpath') {\r\nFILE WRITE $tp.Name TO out\r\n}\r\nFILE CLOSE out" }
            };
            FolderType = "NCProgram"; FolderName = "";
            NumStart = 1; NumStep = 1; NumCount = 10; NumPad = 0; Numbered = true;
        }
        public static Config Load(string dir)
        {
            Directory.CreateDirectory(dir);
            string f = Path.Combine(dir, "config.json");
            if (File.Exists(f))
            {
                try { return new JavaScriptSerializer().Deserialize<Config>(File.ReadAllText(f, Encoding.UTF8)) ?? new Config(); }
                catch { }
            }
            return new Config();
        }
        public void Save(string dir)
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "config.json"), new JavaScriptSerializer().Serialize(this), Encoding.UTF8);
        }
    }

    public static class PmFinder
    {
        public static string Find(string configured)
        {
            if (!string.IsNullOrEmpty(configured) && File.Exists(configured)) return configured;
            try
            {
                var p = Process.GetProcessesByName("pmill").FirstOrDefault();
                if (p != null) { try { return p.MainModule.FileName; } catch { } }
            }
            catch { }
            var found = new List<string>();
            string[] roots = { @"C:\Program Files\Autodesk", @"C:\Program Files\Delcam", @"D:\Program Files\Autodesk", @"E:\Program Files\Autodesk", @"C:\Program Files (x86)\Autodesk" };
            foreach (var r in roots)
            {
                if (!Directory.Exists(r)) continue;
                foreach (var d in Directory.GetDirectories(r))
                {
                    if (Path.GetFileName(d).IndexOf("PowerMill", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    string exe = Path.Combine(d, @"sys\exec64\pmill.exe");
                    if (File.Exists(exe)) found.Add(exe);
                }
            }
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"))
                {
                    if (k != null) foreach (var s in k.GetSubKeyNames())
                    {
                        using (var sk = k.OpenSubKey(s))
                        {
                            if (sk == null) continue;
                            string name = Convert.ToString(sk.GetValue("DisplayName"));
                            string loc = Convert.ToString(sk.GetValue("InstallLocation"));
                            if (name.IndexOf("PowerMill", StringComparison.OrdinalIgnoreCase) >= 0 && Directory.Exists(loc))
                            {
                                string exe = Path.Combine(loc, @"sys\exec64\pmill.exe");
                                if (File.Exists(exe)) found.Add(exe);
                            }
                        }
                    }
                }
            }
            catch { }
            return found.OrderByDescending(x => x).FirstOrDefault();
        }
    }

    // ================= 常驻STA COM工作线程 =================
    static class ComThread
    {
        static readonly BlockingCollection<Action> queue = new BlockingCollection<Action>();
        static ComThread()
        {
            var th = new Thread(Pump);
            th.SetApartmentState(ApartmentState.STA);
            th.IsBackground = true;
            th.Start();
        }
        static void Pump()
        {
            try { foreach (var a in queue.GetConsumingEnumerable()) { try { a(); } catch { } } } catch { }
        }
        public static void Run(Action a)
        {
            var tcs = new TaskCompletionSource<object>();
            queue.Add(() => { try { a(); tcs.SetResult(null); } catch (Exception ex) { tcs.SetException(ex); } });
            tcs.Task.GetAwaiter().GetResult();
        }
        public static T Run<T>(Func<T> f)
        {
            var tcs = new TaskCompletionSource<T>();
            queue.Add(() => { try { tcs.SetResult(f()); } catch (Exception ex) { tcs.SetException(ex); } });
            return tcs.Task.GetAwaiter().GetResult();
        }
    }

    // ================= PowerMill 对接 =================
    public class PmBridge
    {
        public static readonly string[] ProgIds = { "PowerMill.Application", "PMill.Application", "PowerMill.Automation" };
        object appObj;
        public string ProgIdUsed = "";
        public bool Connected { get { return appObj != null; } }
        public void Disconnect() { ComThread.Run(() => { appObj = null; }); }
        public static List<Process> PmProcesses() { return Process.GetProcessesByName("pmill").ToList(); }

        static List<string> cachedIds;
        public static List<string> CandidateProgIds()
        {
            if (cachedIds != null) return cachedIds;
            var list = new List<string>(ProgIds);
            try
            {
                foreach (var name in Registry.ClassesRoot.GetSubKeyNames())
                {
                    if (name.IndexOf("PowerMill", StringComparison.OrdinalIgnoreCase) < 0 &&
                        name.IndexOf("PMill", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (name.IndexOf('.') < 0) continue;
                    try
                    {
                        using (var k = Registry.ClassesRoot.OpenSubKey(name))
                        {
                            if (k == null) continue;
                            using (var c = k.OpenSubKey("CLSID"))
                            { if (c != null && !list.Contains(name)) list.Add(name); }
                        }
                    }
                    catch { }
                }
            }
            catch { }
            cachedIds = list;
            return list;
        }

        static bool Probe(dynamic d)
        {
            try { d.ExecuteEx("print par terse '1+1'"); return true; } catch { }
            try { d.Execute("print par terse '1+1'"); return true; } catch { }
            try { object v = d.Version; return true; } catch { }
            return false;
        }

        string TryConnectOnceCore()
        {
            var errs = new List<string>();
            object weak = null; string weakId = "";
            foreach (var id in CandidateProgIds())
            {
                try
                {
                    Type t = Type.GetTypeFromProgID(id);
                    if (t == null) continue;
                    object o = null;
                    try { o = Marshal.GetActiveObject(id); } catch { }
                    if (o == null) o = Activator.CreateInstance(t);
                    dynamic d = o;
                    if (Probe(d)) { appObj = o; ProgIdUsed = id; return null; }
                    if (weak == null) { weak = o; weakId = id; }
                    errs.Add(id + ":对象已创建但探针未通过(按弱连接处理)");
                }
                catch (Exception ex) { errs.Add(id + ":" + ex.Message); }
            }
            if (weak != null) { appObj = weak; ProgIdUsed = weakId; return null; }
            return string.Join(" | ", errs);
        }
        public string TryConnectOnce() { return ComThread.Run(TryConnectOnceCore); }

        string ExecCore(string cmd)
        {
            if (appObj == null) throw new InvalidOperationException("尚未对接PowerMill");
            dynamic d = appObj;
            return Convert.ToString(d.ExecuteEx(cmd)).Trim();
        }
        public string Exec(string cmd) { return ComThread.Run(() => ExecCore(cmd)); }

        void RunMacroCore(string macroText, string pendingDir)
        {
            if (appObj == null)
            {
                Directory.CreateDirectory(pendingDir);
                string f = Path.Combine(pendingDir, "pending_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".mac");
                File.WriteAllText(f, macroText, Encoding.Default);
                throw new InvalidOperationException("尚未对接。整批宏已保存到:\n" + f + "\n请先点[启动并对接]，或在PowerMill中手动运行该宏。");
            }
            dynamic d = appObj;
            if (!macroText.Contains("\n")) { d.Execute(macroText); return; }
            string tmp = Path.Combine(Path.GetTempPath(), "pmassist_" + Guid.NewGuid().ToString("N") + ".mac");
            File.WriteAllText(tmp, macroText, Encoding.Default);
            d.Execute("MACRO RUN \"" + tmp + "\"");
        }
        public void RunMacro(string macroText, string pendingDir) { ComThread.Run(() => RunMacroCore(macroText, pendingDir)); }
    }

    // ================= 主窗体 =================
    public class MainForm : Form
    {
        Config cfg; PmBridge pm = new PmBridge();
        string cfgDir, currentProject = ""; bool connecting = false, syncingCount = false; string openArg = "";
        Thread connectThread;
        NeuStatus status; Label lblProject, lblTotal;
        NeuText txtCustomer, txtName, txtRoot, txtSubs, txtCmd, txtLog,
                txtVc, txtD, txtZ, txtFz, txtN, txtF, txtNotes, txtExe, txtMacro, txtDiag,
                txtFolderName, txtStart, txtStep, txtCount, txtPad;
        NeuCombo cmbRecent, cmbLib, cmbTemplate, cmbFolderType;
        NeuCheck chkAutoStart, chkAutoToday, chkNumbered;
        NeuSlider sldCount;
        FlowLayoutPanel previewFlow;
        DataGridView grid; BindingList<ToolItem> rows = new BindingList<ToolItem>();
        NeuTabs tabs;
        string PendingDir { get { return Path.Combine(cfgDir, "pending_macros"); } }

        static readonly string[] ProjectProbes = {
            "print par terse 'project_pathname(0)'",
            "print par terse 'project_pathname()'",
            "print par terse 'dirname(project_pathname(0))'"
        };

        public MainForm(string arg)
        {
            openArg = arg;
            cfgDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PmAssistant");
            cfg = Config.Load(cfgDir);
            if (!cfg.Macros.ContainsKey("打开项目")) cfg.Macros["打开项目"] = "PROJECT OPEN \"{DIR}\"";
            Text = "PM 加工助手 · 新拟物化控制台";
            Font = Neu.F; BackColor = Neu.Base;
            Size = new Size(1080, 840); MinimumSize = new Size(960, 660);
            StartPosition = FormStartPosition.CenterScreen;

            status = new NeuStatus();
            lblProject = new Label { Text = "当前项目: (无)", AutoSize = true, ForeColor = Neu.Muted, Font = Neu.FS, Margin = new Padding(6, 8, 4, 4) };
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Neu.Base, Padding = new Padding(10, 8, 10, 4) };
            var head = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Neu.Base };
            head.Controls.Add(new NeuLogo());
            head.Controls.Add(new Label { Text = "PM 加工助手", Font = Neu.FT, ForeColor = Neu.Ink, AutoSize = true, Margin = new Padding(0, 10, 16, 0) });
            head.Controls.Add(status);
            head.Controls.Add(B("启动并对接", (s, e) => StartAndConnect(), 140, "primary"));
            head.Controls.Add(B("重新对接", (s, e) => { pm.Disconnect(); StartAndConnect(); }, 110));
            head.Controls.Add(B("同步PM项目", (s, e) => SyncPmProject(), 120));
            top.Controls.Add(head);
            top.Controls.Add(Row(lblProject));

            tabs = new NeuTabs { Dock = DockStyle.Fill };
            BuildProjectTab(); BuildPmTab(); BuildToolTab(); BuildCalcTab(); BuildSettingsTab();
            Controls.Add(tabs); Controls.Add(top);
            FormClosing += (s, e) => { SaveUiToCfg(); cfg.Save(cfgDir); };
            Shown += (s, e) => { if (cfg.AutoToday) CreateProject(true); if (cfg.AutoStart || openArg != "") StartAndConnect(); };
        }

        static NeuButton B(string text, EventHandler onClick, int w = 130, string kind = "")
        { var b = new NeuButton(text) { Kind = kind, Width = w }; b.Click += onClick; return b; }
        static NeuText T(int w, string text = "", bool multi = false, int h = 32) { return new NeuText(w, text, multi, h); }
        static Label L(string text) { return new Label { Text = text, AutoSize = true, ForeColor = Neu.Muted, Margin = new Padding(4, 10, 4, 0) }; }
        static FlowLayoutPanel Row(params Control[] cs)
        { var f = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = new Padding(0), BackColor = Neu.Base }; f.Controls.AddRange(cs); return f; }
        static FlowLayoutPanel Page()
        { return new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(14, 12, 14, 12), BackColor = Neu.Base }; }
        Panel NewTab(string title, out FlowLayoutPanel p)
        { p = Page(); var t = new Panel { Text = title }; t.Controls.Add(p); tabs.TabPages.Add(t); return t; }
        NeuCard Card(FlowLayoutPanel page, string title)
        { var c = new NeuCard(title, 990); page.Controls.Add(c); return c; }
        Control Stepper(NeuText box, int min, int max)
        {
            var p = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0), BackColor = Neu.Base };
            var minus = new NeuButton("−") { Size = new Size(32, 32), Margin = new Padding(2, 4, 2, 4) };
            var plus = new NeuButton("+") { Size = new Size(32, 32), Margin = new Padding(2, 4, 2, 4) };
            minus.Click += (s, e) => { int v; int.TryParse(box.Text, out v); box.Text = Math.Max(min, v - 1).ToString(); };
            plus.Click += (s, e) => { int v; int.TryParse(box.Text, out v); box.Text = Math.Min(max, v + 1).ToString(); };
            p.Controls.Add(minus); p.Controls.Add(box); p.Controls.Add(plus);
            return p;
        }

        void SetStatus(string s, Color c) { status.Set(s, c); }
        void Log(string s)
        {
            string line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + s + "\r\n";
            if (txtLog != null) txtLog.AppendText(line);
            try { File.AppendAllText(Path.Combine(cfgDir, "log.txt"), line, Encoding.UTF8); } catch { }
        }
        void OpenDir(string p) { if (Directory.Exists(p)) Process.Start("explorer.exe", p); else MessageBox.Show("目录不存在: " + p); }

        string ProbeProjectPath()
        {
            foreach (var cmd in ProjectProbes)
            {
                try
                {
                    string r = pm.Exec(cmd);
                    if (string.IsNullOrEmpty(r)) continue;
                    var lines = r.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    if (lines.Length == 0) continue;
                    string p = lines[0].Trim().Trim('"');
                    if (p.IndexOfAny(new[] { '\\', '/' }) < 0) continue;
                    if (Directory.Exists(p)) return p;
                    if (File.Exists(p)) { var d2 = Path.GetDirectoryName(p); if (Directory.Exists(d2)) return d2; }
                }
                catch { }
            }
            return "";
        }

        void ApplyProject(string f)
        {
            SetProject(f);
            cfg.Recent.Remove(f); cfg.Recent.Insert(0, f);
            if (cfg.Recent.Count > 15) cfg.Recent.RemoveRange(15, cfg.Recent.Count - 15);
            cfg.Save(cfgDir); RefreshRecent();
            SetStatus("当前项目: " + Path.GetFileName(f), Neu.Teal);
            Log("当前项目: " + f);
        }

        void SyncPmProject()
        {
            if (!pm.Connected) { MessageBox.Show("尚未对接PowerMill"); return; }
            string f = ProbeProjectPath();
            if (f == "") { SetStatus("未读到PM项目路径，可手动指定", Neu.Amber); Log("同步PM项目失败：探针无有效路径"); return; }
            ApplyProject(f);
        }

        void ManualProject()
        {
            using (var d = new FolderBrowserDialog())
            {
                if (d.ShowDialog() == DialogResult.OK)
                {
                    ApplyProject(d.SelectedPath);
                    Log("手动指定当前项目: " + d.SelectedPath);
                }
            }
        }

        bool RequireProject()
        {
            if (currentProject != "" && Directory.Exists(currentProject)) return true;
            if (pm.Connected)
            {
                string f = ProbeProjectPath();
                if (f != "") { ApplyProject(f); return true; }
            }
            ManualProject();
            return currentProject != "" && Directory.Exists(currentProject);
        }

        void SetProject(string path)
        {
            currentProject = path; lblProject.Text = "当前项目: " + path;
            if (txtNotes != null)
            {
                string f = Path.Combine(path, "02_工艺文件", "工艺备注.txt");
                txtNotes.Text = File.Exists(f) ? File.ReadAllText(f, Encoding.UTF8) : "";
            }
        }
        void RefreshRecent() { cmbRecent.Items.Clear(); foreach (var r in cfg.Recent) cmbRecent.Items.Add(r); }
        void RefreshLib()
        {
            cmbLib.Items.Clear();
            foreach (var t in cfg.ToolLib) cmbLib.Items.Add(t.刀具 + " (D" + t.直径 + ")");
            if (cmbLib.Items.Count > 0) cmbLib.SelectedIndex = 0;
        }
        void SaveUiToCfg()
        {
            cfg.PmExe = txtExe.Text.Trim(); cfg.RootDir = txtRoot.Text.Trim();
            cfg.AutoStart = chkAutoStart.Checked; cfg.AutoToday = chkAutoToday.Checked;
            cfg.SubFolders = txtSubs.Lines.Where(x => x.Trim() != "").Select(x => x.Trim()).ToList();
            cfg.FolderType = cmbFolderType.Text.Trim(); cfg.FolderName = txtFolderName.Text;
            int v;
            if (int.TryParse(txtStart.Text, out v)) cfg.NumStart = v;
            if (int.TryParse(txtStep.Text, out v)) cfg.NumStep = v;
            if (int.TryParse(txtCount.Text, out v)) cfg.NumCount = v;
            if (int.TryParse(txtPad.Text, out v)) cfg.NumPad = v;
            cfg.Numbered = chkNumbered.Checked;
        }

        // ---------- ① 项目 ----------
        void BuildProjectTab()
        {
            FlowLayoutPanel p; NewTab("① 项目", out p);
            var card = Card(p, "Windows 项目文件夹");
            txtCustomer = T(130); txtName = T(180); txtRoot = T(360, cfg.RootDir);
            cmbRecent = new NeuCombo(520); cmbRecent.DropDownStyle = ComboBoxStyle.DropDownList;
            RefreshRecent();
            cmbRecent.SelectedIndexChanged += (s, e) => { var path = cmbRecent.SelectedItem as string; if (path != null) SetProject(path); };
            chkAutoToday = new NeuCheck("启动时自动创建今日项目文件夹") { Checked = cfg.AutoToday };
            card.Body.Controls.Add(Row(L("客户"), txtCustomer, L("项目名"), txtName));
            card.Body.Controls.Add(Row(L("根目录"), txtRoot, B("浏览…", (s, e) => { using (var d = new FolderBrowserDialog()) { if (d.ShowDialog() == DialogResult.OK) txtRoot.Text = d.SelectedPath; } }, 90)));
            card.Body.Controls.Add(Row(B("创建项目文件夹", (s, e) => CreateProject(false), 160, "primary"), B("打开项目文件夹", (s, e) => OpenDir(currentProject), 150), B("备份项目(ZIP)", (s, e) => BackupProject(), 140)));
            card.Body.Controls.Add(Row(B("同步PM当前项目", (s, e) => SyncPmProject(), 160), B("手动指定项目…", (s, e) => ManualProject(), 150)));
            card.Body.Controls.Add(Row(chkAutoToday));
            card.Body.Controls.Add(Row(L("最近项目"), cmbRecent));
            var card2 = Card(p, "子文件夹模板（每行一个）");
            txtSubs = T(340, string.Join("\r\n", cfg.SubFolders), true, 150);
            card2.Body.Controls.Add(Row(txtSubs));
        }

        void CreateProject(bool silent)
        {
            try
            {
                string root = txtRoot.Text.Trim();
                if (root == "") { MessageBox.Show("请填写根目录"); return; }
                Directory.CreateDirectory(root);
                string name = (txtCustomer.Text.Trim() + "_" + txtName.Text.Trim()).Trim('_');
                if (name == "") name = "项目";
                foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
                string path = Path.Combine(root, DateTime.Now.ToString("yyyy-MM-dd") + "_" + name);
                Directory.CreateDirectory(path);
                var subs = txtSubs.Lines.Where(x => x.Trim() != "").Select(x => x.Trim()).ToList();
                foreach (var s in subs) Directory.CreateDirectory(Path.Combine(path, s));
                File.WriteAllText(Path.Combine(path, "项目信息.txt"),
                    "客户: " + txtCustomer.Text + "\r\n项目: " + txtName.Text + "\r\n日期: " + DateTime.Now + "\r\n编程软件: PowerMill 2020\r\n", Encoding.UTF8);
                cfg.RootDir = root; cfg.SubFolders = subs;
                cfg.Recent.Remove(path); cfg.Recent.Insert(0, path);
                if (cfg.Recent.Count > 15) cfg.Recent.RemoveRange(15, cfg.Recent.Count - 15);
                cfg.Save(cfgDir); RefreshRecent(); SetProject(path);
                Log("已创建项目文件夹: " + path);
                if (!silent) { MessageBox.Show("项目文件夹已创建:\n" + path); Process.Start("explorer.exe", path); }
            }
            catch (Exception ex) { MessageBox.Show("创建失败: " + ex.Message); }
        }

        void BackupProject()
        {
            if (!RequireProject()) return;
            try
            {
                string dir = Path.Combine(cfg.RootDir, "_备份"); Directory.CreateDirectory(dir);
                string zip = Path.Combine(dir, Path.GetFileName(currentProject) + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".zip");
                ZipFile.CreateFromDirectory(currentProject, zip);
                Log("备份完成: " + zip); MessageBox.Show("备份完成:\n" + zip);
            }
            catch (Exception ex) { MessageBox.Show("备份失败: " + ex.Message); }
        }

        // ---------- ② PM 批量建文件夹 ----------
        void BuildPmTab()
        {
            FlowLayoutPanel p; NewTab("② PM建文件夹", out p);
            var card = Card(p, "在 PowerMill 资源管理器中批量建文件夹 · 名字完全自定义");
            cmbFolderType = new NeuCombo(160);
            cmbFolderType.Items.AddRange(new object[] { "NCProgram", "Toolpath", "Tool", "Boundary", "Pattern", "Workplane", "FeatureSet", "Model", "StockModel" });
            cmbFolderType.Text = cfg.FolderType;
            txtFolderName = T(180, cfg.FolderName);
            chkNumbered = new NeuCheck("带编号") { Checked = cfg.Numbered };
            txtStart = T(56, cfg.NumStart.ToString());
            txtStep = T(56, cfg.NumStep.ToString());
            txtCount = T(56, cfg.NumCount.ToString());
            txtPad = T(44, cfg.NumPad.ToString());
            sldCount = new NeuSlider { Minimum = 1, Maximum = 200, Value = Math.Max(1, Math.Min(200, cfg.NumCount)) };
            previewFlow = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Width = 940, BackColor = Neu.Base, Margin = new Padding(4, 6, 4, 4) };
            lblTotal = new Label { AutoSize = true, ForeColor = Neu.Amber, Font = Neu.FB, Margin = new Padding(6, 10, 4, 0) };

            card.Body.Controls.Add(Row(L("类型(可手输)"), cmbFolderType, L("名字"), txtFolderName, chkNumbered));
            card.Body.Controls.Add(Row(L("起始"), Stepper(txtStart, -9999, 99999), L("增量"), Stepper(txtStep, -999, 9999), L("数量"), Stepper(txtCount, 1, 500), L("位数"), Stepper(txtPad, 0, 6)));
            card.Body.Controls.Add(Row(L("数量滑杆"), sldCount, lblTotal));
            card.Body.Controls.Add(Row(B("在 PM 中创建", (s, e) => BatchCreateFolders(), 150, "primary"), B("重置参数", (s, e) => ResetBatch(), 110), B("导出 .mac", (s, e) => ExportBatchMacro(), 120)));
            card.Body.Controls.Add(Row(previewFlow));

            txtFolderName.TextChanged += (s, e) => UpdatePreview();
            txtStart.TextChanged += (s, e) => UpdatePreview();
            txtStep.TextChanged += (s, e) => UpdatePreview();
            txtPad.TextChanged += (s, e) => UpdatePreview();
            chkNumbered.CheckedChanged += (s, e) => UpdatePreview();
            txtCount.TextChanged += (s, e) =>
            {
                if (!syncingCount) { syncingCount = true; int v; if (int.TryParse(txtCount.Text, out v)) sldCount.Value = Math.Max(1, Math.Min(200, v)); syncingCount = false; }
                UpdatePreview();
            };
            sldCount.ValueChanged += (s, e) => { if (!syncingCount) { syncingCount = true; txtCount.Text = sldCount.Value.ToString(); syncingCount = false; } };
            UpdatePreview();

            var card2 = Card(p, "其他 PM 操作");
            card2.Body.Controls.Add(Row(B("保存PM项目", (s, e) => RunSimple("保存项目"), 130), B("PM另存到项目…", (s, e) => SaveAsToProject(), 160), B("导入模型…", (s, e) => ImportModel(), 120), B("读取刀路→程序单", (s, e) => ReadToolpaths(), 170)));
            var card3 = Card(p, "宏命令台");
            txtCmd = T(560, "print par terse '1+1'");
            txtLog = T(940, "", true, 260); txtLog.ReadOnly = true;
            card3.Body.Controls.Add(Row(L("命令"), txtCmd, B("发送", (s, e) => SendConsole(), 90, "primary")));
            card3.Body.Controls.Add(Row(txtLog));
        }

        static List<string> BuildNames(string name, int start, int step, int count, int pad, bool numbered)
        {
            var list = new List<string>();
            if (!numbered) { list.Add(name); return list; }
            for (int i = 0; i < count; i++)
            {
                int v = start + i * step;
                list.Add(name + (pad > 0 ? v.ToString("D" + pad) : v.ToString()));
            }
            return list;
        }

        void ReadNumParams(out int start, out int step, out int count, out int pad)
        {
            if (!int.TryParse(txtStart.Text, out start)) start = 1;
            if (!int.TryParse(txtStep.Text, out step)) step = 1;
            if (!int.TryParse(txtCount.Text, out count) || count < 1) count = 1;
            if (count > 500) count = 500;
            if (!int.TryParse(txtPad.Text, out pad) || pad < 0) pad = 0;
            if (pad > 6) pad = 6;
        }

        void UpdatePreview()
        {
            if (previewFlow == null) return;
            while (previewFlow.Controls.Count > 0)
            {
                var c = previewFlow.Controls[0];
                previewFlow.Controls.RemoveAt(0);
                c.Dispose();
            }
            string name = txtFolderName.Text.Trim();
            if (name == "")
            {
                previewFlow.Controls.Add(new NeuChip("先输入名字…"));
                lblTotal.Text = "";
                return;
            }
            int start, step, count, pad; ReadNumParams(out start, out step, out count, out pad);
            var names = BuildNames(name, start, step, count, pad, chkNumbered.Checked);
            foreach (var n in names.Take(10)) previewFlow.Controls.Add(new NeuChip(n));
            if (names.Count > 10) previewFlow.Controls.Add(new NeuChip("+" + (names.Count - 10)));
            lblTotal.Text = "共 " + names.Count + " 个";
        }

        List<string> BatchLines()
        {
            string type = cmbFolderType.Text.Trim();
            string name = txtFolderName.Text.Trim();
            int start, step, count, pad; ReadNumParams(out start, out step, out count, out pad);
            var names = BuildNames(name, start, step, count, pad, chkNumbered.Checked);
            var tpl = cfg.Macros.ContainsKey("建文件夹") ? cfg.Macros["建文件夹"] : "CREATE FOLDER \"{TYPE}\" \"{NAME}\"";
            return names.Select(n => tpl.Replace("{TYPE}", type).Replace("{NAME}", n)).ToList();
        }

        async void BatchCreateFolders()
        {
            if (cmbFolderType.Text.Trim() == "") { MessageBox.Show("请填写类型，如 NCProgram / Toolpath"); return; }
            if (txtFolderName.Text.Trim() == "") { MessageBox.Show("请先输入文件夹名字"); return; }
            var lines = BatchLines();
            try
            {
                if (!pm.Connected) { pm.RunMacro(string.Join("\r\n", lines), PendingDir); return; }
                await Task.Run(() => { foreach (var line in lines) pm.RunMacro(line, PendingDir); });
                Log("已在PM[" + cmbFolderType.Text.Trim() + "]下创建 " + lines.Count + " 个文件夹。");
                SetStatus("已创建 " + lines.Count + " 个文件夹", Neu.Green);
                SaveUiToCfg(); cfg.Save(cfgDir);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        void ResetBatch()
        {
            txtStart.Text = "1"; txtStep.Text = "1"; txtCount.Text = "10"; txtPad.Text = "0"; chkNumbered.Checked = true;
        }

        void ExportBatchMacro()
        {
            if (txtFolderName.Text.Trim() == "") { MessageBox.Show("请先输入文件夹名字"); return; }
            using (var d = new SaveFileDialog { Filter = "PowerMill宏|*.mac", FileName = "batch_folders.mac" })
            {
                if (d.ShowDialog() != DialogResult.OK) return;
                File.WriteAllLines(d.FileName, BatchLines(), Encoding.Default);
                Log("宏已导出: " + d.FileName);
            }
        }

        void RunSimple(string key)
        {
            try { pm.RunMacro(cfg.Macros[key], PendingDir); Log("已发送: " + key); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        void SaveAsToProject()
        {
            if (!RequireProject()) return;
            try
            {
                string path = Path.Combine(currentProject, "05_刀路备份", "PM项目");
                pm.RunMacro(cfg.Macros["另存项目"].Replace("{PATH}", path), PendingDir);
                Log("已发送另存项目: " + path);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        void ImportModel()
        {
            using (var d = new OpenFileDialog { Filter = "模型文件|*.stp;*.step;*.igs;*.iges;*.x_t;*.x_b;*.stl;*.prt;*.dxf|所有文件|*.*" })
            {
                if (d.ShowDialog() != DialogResult.OK) return;
                try
                {
                    if (currentProject != "" && Directory.Exists(currentProject))
                    {
                        string arch = Path.Combine(currentProject, "01_原始图档"); Directory.CreateDirectory(arch);
                        string dst = Path.Combine(arch, Path.GetFileName(d.FileName));
                        if (!File.Exists(dst)) File.Copy(d.FileName, dst);
                    }
                    pm.RunMacro(cfg.Macros["导入模型"].Replace("{FILE}", d.FileName), PendingDir);
                    Log("已导入模型: " + d.FileName);
                }
                catch (Exception ex) { MessageBox.Show(ex.Message); }
            }
        }

        async void ReadToolpaths()
        {
            string outF = Path.Combine(cfgDir, "toolpaths.txt");
            try
            {
                if (File.Exists(outF)) File.Delete(outF);
                pm.RunMacro(cfg.Macros["读刀路"].Replace("{OUT}", outF), PendingDir);
                Log("已发送读取刀路宏，等待结果…");
                bool ok = false;
                await Task.Run(() => { for (int i = 0; i < 30; i++) { if (File.Exists(outF)) { ok = true; break; } Thread.Sleep(500); } });
                if (!ok) { MessageBox.Show("未收到刀路数据。请到[设置]检查\"读刀路\"宏模板。"); return; }
                await Task.Delay(400);
                int n = 0;
                foreach (var line in File.ReadAllLines(outF, Encoding.Default))
                { var t = line.Trim(); if (t != "") { rows.Add(new ToolItem { 刀具 = t }); n++; } }
                tabs.SelectedIndex = 2; Log("已读取 " + n + " 条刀路到程序单表格。");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        void SendConsole()
        {
            try { var r = pm.Exec(txtCmd.Text); Log("> " + txtCmd.Text + (r == "" ? "" : "\r\n   " + r)); }
            catch (Exception ex) { Log("错误: " + ex.Message); }
        }

        // ---------- ③ 刀具/程序单 ----------
        void BuildToolTab()
        {
            FlowLayoutPanel p; NewTab("③ 程序单", out p);
            var card = Card(p, "刀具表 / NC 程序单");
            grid = new DataGridView
            {
                Width = 940, Height = 400, DataSource = rows, Margin = new Padding(4),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, AllowUserToAddRows = true,
                BackgroundColor = Neu.Base, BorderStyle = BorderStyle.None,
                RowHeadersVisible = false, EnableHeadersVisualStyles = false,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = Color.FromArgb(205, 214, 228)
            };
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(214, 221, 234);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Neu.Ink;
            grid.ColumnHeadersDefaultCellStyle.Font = Neu.FB;
            grid.ColumnHeadersHeight = 36;
            grid.DefaultCellStyle.BackColor = Neu.Base;
            grid.DefaultCellStyle.ForeColor = Neu.Ink;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(60, Neu.Accent);
            grid.DefaultCellStyle.SelectionForeColor = Neu.Ink;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(222, 228, 239);
            cmbLib = new NeuCombo(230); cmbLib.DropDownStyle = ComboBoxStyle.DropDownList;
            RefreshLib();
            card.Body.Controls.Add(Row(cmbLib, B("从刀具库添加", (s, e) => AddFromLib(), 140), B("删除选中行", (s, e) => DelRows(), 120, "danger"), B("选中行存入刀具库", (s, e) => SaveToLib(), 160)));
            card.Body.Controls.Add(Row(B("导出程序单(HTML)", (s, e) => ExportSheet(false), 180, "primary"), B("导出CSV", (s, e) => ExportSheet(true), 110), B("清空表格", (s, e) => rows.Clear(), 110)));
            card.Body.Controls.Add(Row(grid));
        }

        void AddFromLib()
        {
            int i = cmbLib.SelectedIndex; if (i < 0) return;
            var t = cfg.ToolLib[i];
            rows.Add(new ToolItem { 刀具 = t.刀具, 直径 = t.直径, R角 = t.R角, 刃长 = t.刃长, 转速S = t.转速S, 进给F = t.进给F, 余量 = t.余量, 备注 = t.备注 });
        }
        void DelRows() { foreach (DataGridViewRow r in grid.SelectedRows) if (!r.IsNewRow) grid.Rows.Remove(r); }
        void SaveToLib()
        {
            var t = grid.CurrentRow != null ? grid.CurrentRow.DataBoundItem as ToolItem : null;
            if (t == null) return;
            cfg.ToolLib.Add(new ToolItem { 刀具 = t.刀具, 直径 = t.直径, R角 = t.R角, 刃长 = t.刃长, 转速S = t.转速S, 进给F = t.进给F, 余量 = t.余量, 备注 = t.备注 });
            cfg.Save(cfgDir); RefreshLib(); Log("已存入刀具库: " + t.刀具);
        }

        void ExportSheet(bool csv)
        {
            if (!RequireProject()) return;
            try
            {
                string dir = Path.Combine(currentProject, "04_程序单"); Directory.CreateDirectory(dir);
                string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string file;
                if (csv)
                {
                    file = Path.Combine(dir, "程序单_" + stamp + ".csv");
                    var sb = new StringBuilder();
                    sb.AppendLine("序号,刀具,直径,R角,刃长,转速S,进给F,余量,备注");
                    int i = 1;
                    foreach (var t in rows)
                        sb.AppendLine((i++) + ",\"" + t.刀具 + "\"," + t.直径 + "," + t.R角 + "," + t.刃长 + "," + t.转速S + "," + t.进给F + "," + t.余量 + ",\"" + (t.备注 ?? "").Replace("\"", "\"\"") + "\"");
                    File.WriteAllText(file, sb.ToString(), new UTF8Encoding(true));
                }
                else
                {
                    file = Path.Combine(dir, "程序单_" + stamp + ".html");
                    var sb = new StringBuilder();
                    sb.Append("<html><head><meta charset='utf-8'><style>body{font-family:'Microsoft YaHei';background:#e4e9f2;color:#33415c}table{border-collapse:collapse}td,th{border:1px solid #b8c4d6;padding:6px 10px}th{background:#d6ddea}</style></head><body>");
                    sb.Append("<h2>NC程序单</h2><p>项目: " + Path.GetFileName(currentProject) + " | 客户: " + txtCustomer.Text + " | 日期: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "</p>");
                    sb.Append("<table><tr><th>序号</th><th>刀具</th><th>直径</th><th>R角</th><th>刃长</th><th>转速S</th><th>进给F</th><th>余量</th><th>备注</th></tr>");
                    int i = 1;
                    foreach (var t in rows)
                        sb.Append("<tr><td>" + (i++) + "</td><td>" + t.刀具 + "</td><td>" + t.直径 + "</td><td>" + t.R角 + "</td><td>" + t.刃长 + "</td><td>" + t.转速S + "</td><td>" + t.进给F + "</td><td>" + t.余量 + "</td><td>" + t.备注 + "</td></tr>");
                    sb.Append("</table></body></html>");
                    File.WriteAllText(file, sb.ToString(), new UTF8Encoding(true));
                }
                Log("程序单已导出: " + file);
                Process.Start(file);
            }
            catch (Exception ex) { MessageBox.Show("导出失败: " + ex.Message); }
        }

        // ---------- ④ 计算/工具 ----------
        void BuildCalcTab()
        {
            FlowLayoutPanel p; NewTab("④ 计算", out p);
            var card = Card(p, "转速 / 进给计算");
            txtVc = T(70, "200"); txtD = T(70, "10"); txtZ = T(50, "3"); txtFz = T(70, "0.08");
            txtN = T(90); txtN.ReadOnly = true; txtF = T(90); txtF.ReadOnly = true;
            var cmbMat = new NeuCombo(190); cmbMat.DropDownStyle = ComboBoxStyle.DropDownList;
            var mats = new Dictionary<string, double[]> {
                { "铝合金(参考)", new double[]{300, 0.12} }, { "45钢(参考)", new double[]{120, 0.06} },
                { "不锈钢(参考)", new double[]{80, 0.05} }, { "铸铁(参考)", new double[]{100, 0.08} }, { "铜(参考)", new double[]{200, 0.10} }
            };
            foreach (var k in mats.Keys) cmbMat.Items.Add(k);
            cmbMat.SelectedIndex = 0;
            card.Body.Controls.Add(Row(L("线速度Vc(m/min)"), txtVc, L("直径D(mm)"), txtD, L("齿数z"), txtZ, L("每齿进给fz"), txtFz));
            card.Body.Controls.Add(Row(B("计算", (s, e) => Calc(), 100, "primary"), L("转速n"), txtN, L("进给F"), txtF));
            card.Body.Controls.Add(Row(L("材料参考(需按实际调整)"), cmbMat, B("套用参考值", (s, e) => { var v = mats[(string)cmbMat.SelectedItem]; txtVc.Text = v[0].ToString(); txtFz.Text = v[1].ToString(); Calc(); }, 120)));

            var card2 = Card(p, "现场工具");
            card2.Body.Controls.Add(Row(B("屏幕截图→06_截图", (s, e) => Screenshot(), 180), B("打开NC目录", (s, e) => OpenSub("03_NC程序"), 130), B("打开图档目录", (s, e) => OpenSub("01_原始图档"), 140), B("打开程序单目录", (s, e) => OpenSub("04_程序单"), 150)));
            var card3 = Card(p, "工艺备注");
            txtNotes = T(640, "", true, 150);
            card3.Body.Controls.Add(Row(B("保存备注", (s, e) => SaveNotes(), 120, "primary")));
            card3.Body.Controls.Add(Row(txtNotes));
        }

        void Calc()
        {
            double vc, d, z, fz;
            if (!double.TryParse(txtVc.Text, out vc) || !double.TryParse(txtD.Text, out d) || d <= 0)
            { MessageBox.Show("Vc/直径输入有误"); return; }
            double.TryParse(txtZ.Text, out z); double.TryParse(txtFz.Text, out fz);
            double n = 1000.0 * vc / (Math.PI * d);
            txtN.Text = ((int)Math.Round(n)).ToString();
            txtF.Text = ((int)Math.Round(n * z * fz)).ToString();
        }

        async void Screenshot()
        {
            if (!RequireProject()) return;
            try
            {
                string dir = Path.Combine(currentProject, "06_截图"); Directory.CreateDirectory(dir);
                WindowState = FormWindowState.Minimized;
                await Task.Delay(500);
                var b = SystemInformation.VirtualScreen;
                using (var bmp = new Bitmap(b.Width, b.Height))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(b.X, b.Y, 0, 0, b.Size);
                    string f = Path.Combine(dir, "截图_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
                    bmp.Save(f, ImageFormat.Png);
                    Log("截图已保存: " + f);
                }
                WindowState = FormWindowState.Normal;
            }
            catch (Exception ex) { WindowState = FormWindowState.Normal; MessageBox.Show("截图失败: " + ex.Message); }
        }

        void OpenSub(string name) { if (RequireProject()) OpenDir(Path.Combine(currentProject, name)); }
        void SaveNotes()
        {
            if (!RequireProject()) return;
            string dir = Path.Combine(currentProject, "02_工艺文件"); Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "工艺备注.txt"), txtNotes.Text, Encoding.UTF8);
            Log("工艺备注已保存。");
        }

        // ---------- 双击打开 + 文件关联 ----------
        void OpenProjectFile(string file)
        {
            try
            {
                if (!File.Exists(file) && !Directory.Exists(file)) { Log("双击的文件不存在: " + file); return; }
                string dir = Directory.Exists(file) ? file : Path.GetDirectoryName(file);
                var tpl = cfg.Macros.ContainsKey("打开项目") ? cfg.Macros["打开项目"] : "PROJECT OPEN \"{DIR}\"";
                pm.RunMacro(tpl.Replace("{DIR}", dir).Replace("{FILE}", file), PendingDir);
                Log("已发送打开项目: " + dir);
                ApplyProject(dir);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        void PickAssoc(NeuText txtExt)
        {
            using (var d = new OpenFileDialog { Filter = "所有文件|*.*" })
            {
                if (d.ShowDialog() == DialogResult.OK)
                {
                    txtExt.Text = Path.GetExtension(d.FileName);
                    RegisterAssoc(txtExt.Text);
                }
            }
        }

        void RegisterAssoc(string ext)
        {
            try
            {
                ext = ext.Trim().ToLowerInvariant();
                if (ext == "") { MessageBox.Show("请先填写扩展名"); return; }
                if (!ext.StartsWith(".")) ext = "." + ext;
                string exe = Application.ExecutablePath;
                string prog = "PmAssistant.Project";
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + ext)) k.SetValue("", prog);
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + prog)) k.SetValue("", "PowerMill 项目 (PM助手双击打开)");
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + prog + @"\DefaultIcon")) k.SetValue("", exe + ",0");
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + prog + @"\shell\open\command")) k.SetValue("", "\"" + exe + "\" \"%1\"");
                Log("已注册双击打开关联: " + ext);
                MessageBox.Show("已关联 " + ext + "\n现在双击该类型文件会启动PM助手并联动打开PowerMill。");
            }
            catch (Exception ex) { MessageBox.Show("注册失败: " + ex.Message); }
        }

        void UnregisterAssoc(string ext)
        {
            try
            {
                ext = ext.Trim().ToLowerInvariant();
                if (!ext.StartsWith(".")) ext = "." + ext;
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\" + ext, true))
                { if (k != null && Convert.ToString(k.GetValue("")) == "PmAssistant.Project") k.SetValue("", ""); }
                Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\PmAssistant.Project", false);
                Log("已解除关联: " + ext);
                MessageBox.Show("已解除关联。");
            }
            catch (Exception ex) { MessageBox.Show("解除失败: " + ex.Message); }
        }

        // ---------- ⑤ 设置/诊断 ----------
        void BuildSettingsTab()
        {
            FlowLayoutPanel p; NewTab("⑤ 设置", out p);
            var card = Card(p, "连接");
            txtExe = T(480, cfg.PmExe);
            chkAutoStart = new NeuCheck("启动助手时自动打开PM并对接") { Checked = cfg.AutoStart };
            card.Body.Controls.Add(Row(L("PowerMill路径"), txtExe, B("浏览…", (s, e) => BrowseExe(), 90), B("自动检测", (s, e) => Detect(), 110)));
            card.Body.Controls.Add(Row(chkAutoStart));
            card.Body.Controls.Add(Row(B("对接诊断", (s, e) => Diagnostics(), 120, "primary"), B("打开配置目录", (s, e) => OpenDir(cfgDir), 140), B("保存设置", (s, e) => { SaveUiToCfg(); cfg.Save(cfgDir); MessageBox.Show("已保存"); }, 110)));
            var card2 = Card(p, "宏命令模板（{TYPE}/{NAME}/{DIR} 等为占位符）");
            cmbTemplate = new NeuCombo(210); cmbTemplate.DropDownStyle = ComboBoxStyle.DropDownList;
            txtMacro = T(940, "", true, 220);
            txtDiag = T(940, "", true, 150); txtDiag.ReadOnly = true;
            foreach (var k in cfg.Macros.Keys) cmbTemplate.Items.Add(k);
            cmbTemplate.SelectedIndexChanged += (s, e) => { var k = cmbTemplate.SelectedItem as string; if (k != null) txtMacro.Text = cfg.Macros[k]; };
            card2.Body.Controls.Add(Row(cmbTemplate, B("保存此模板", (s, e) => SaveTpl(), 130)));
            card2.Body.Controls.Add(Row(txtMacro));
            card2.Body.Controls.Add(Row(txtDiag));
            if (cmbTemplate.Items.Count > 0) cmbTemplate.SelectedIndex = 0;

            var card3 = Card(p, "双击打开关联");
            var txtExt = T(120, ".prj");
            var btnPick = B("选择样例文件并关联", null, 180, "primary");
            btnPick.Click += (s, e) => PickAssoc(txtExt);
            var btnReg = B("注册此扩展名", null, 140);
            btnReg.Click += (s, e) => RegisterAssoc(txtExt.Text);
            var btnUn = B("解除关联", null, 120, "danger");
            btnUn.Click += (s, e) => UnregisterAssoc(txtExt.Text);
            card3.Body.Controls.Add(Row(L("扩展名"), txtExt, btnPick, btnReg, btnUn));
            card3.Body.Controls.Add(Row(L("选择你平时在PM里打开的项目文件，关联后双击即联动启动。")));
        }

        void BrowseExe()
        {
            using (var d = new OpenFileDialog { Filter = "pmill.exe|pmill.exe|可执行文件|*.exe" })
            { if (d.ShowDialog() == DialogResult.OK) txtExe.Text = d.FileName; }
        }
        void Detect()
        {
            string exe = PmFinder.Find(txtExe.Text);
            if (exe == null) { MessageBox.Show("未找到PowerMill，请手动浏览选择pmill.exe"); return; }
            txtExe.Text = exe; cfg.PmExe = exe; cfg.Save(cfgDir);
            MessageBox.Show("已找到:\n" + exe);
        }
        void SaveTpl()
        {
            var k = cmbTemplate.SelectedItem as string; if (k == null) return;
            cfg.Macros[k] = txtMacro.Text; cfg.Save(cfgDir);
            MessageBox.Show("模板已保存: " + k);
        }

        async void Diagnostics()
        {
            txtDiag.Text = "诊断中…";
            var sb = new StringBuilder();
            string exe = PmFinder.Find(cfg.PmExe);
            sb.AppendLine("1) PowerMill路径: " + (exe ?? "未找到"));
            sb.AppendLine("2) pmill进程数: " + PmBridge.PmProcesses().Count);
            sb.AppendLine("3) 注册表发现的ProgID: " + string.Join(", ", PmBridge.CandidateProgIds()));
            string probe = Path.Combine(cfgDir, "probe.txt");
            await Task.Run(() =>
            {
                foreach (var id in PmBridge.CandidateProgIds())
                {
                    var t = Type.GetTypeFromProgID(id);
                    sb.AppendLine("4) COM " + id + " 类型: " + (t != null ? "OK" : "null"));
                    if (t == null) continue;
                    try { Marshal.GetActiveObject(id); sb.AppendLine("   GetActiveObject: 成功"); }
                    catch (Exception ex) { sb.AppendLine("   GetActiveObject: " + ex.Message); }
                }
                string err = pm.TryConnectOnce();
                sb.AppendLine("5) 连接测试: " + (err == null ? "成功 (" + pm.ProgIdUsed + ")" : err));
                if (pm.Connected)
                {
                    try { sb.AppendLine("   探针ExecuteEx: " + pm.Exec("print par terse '1+1'")); }
                    catch (Exception ex) { sb.AppendLine("   ExecuteEx异常(不影响弱连接): " + ex.Message); }
                    try
                    {
                        foreach (var pc in ProjectProbes)
                        {
                            try { sb.AppendLine("   项目探针[" + pc + "] = " + pm.Exec(pc)); }
                            catch (Exception ex) { sb.AppendLine("   项目探针[" + pc + "] 异常: " + ex.Message); }
                        }
                    }
                    catch { }
                    try
                    {
                        if (File.Exists(probe)) File.Delete(probe);
                        pm.RunMacro("FILE OPEN \"" + probe + "\" FOR WRITE AS out\r\nFILE WRITE \"ok\" TO out\r\nFILE CLOSE out", PendingDir);
                        for (int i = 0; i < 10 && !File.Exists(probe); i++) Thread.Sleep(400);
                        sb.AppendLine("6) 宏文件读写测试: " + (File.Exists(probe) ? "成功" : "失败(需调整宏模板语法)"));
                    }
                    catch (Exception ex) { sb.AppendLine("6) 宏测试异常: " + ex.Message); }
                }
            });
            sb.AppendLine("把以上输出发给开发者即可校准对接。");
            txtDiag.Text = sb.ToString();
            if (pm.Connected) SetStatus("已对接 PowerMill ✔ (" + pm.ProgIdUsed + ")", Neu.Green);
        }

        // ---------- 启动并对接 ----------
        void TryInvoke(Action a)
        {
            try { if (IsHandleCreated) BeginInvoke(a); else a(); } catch { }
        }

        void StartAndConnect()
        {
            if (connecting) return; connecting = true;
            try
            {
                pm.Disconnect();
                SetStatus("正在检测PowerMill组件…", Neu.Amber);
                var ids = PmBridge.CandidateProgIds();
                if (ids.Count == 0)
                {
                    SetStatus("注册表未找到PowerMill COM组件，请运行[对接诊断]", Neu.Red);
                    connecting = false; return;
                }
                bool pmRunning = PmBridge.PmProcesses().Count > 0;
                SetStatus(pmRunning ? "检测到PM运行中，对接中…" : "对接中(必要时自动启动PM)…", Neu.Amber);
                connectThread = new Thread(ConnectLoop);
                connectThread.IsBackground = true;
                connectThread.Start();
            }
            catch (Exception ex) { SetStatus("启动异常: " + ex.Message, Neu.Red); connecting = false; }
        }

        void ConnectLoop()
        {
            var sw = Stopwatch.StartNew();
            int n = 0; string err = "";
            while (sw.Elapsed.TotalSeconds < 240 && !pm.Connected)
            {
                n++;
                err = pm.TryConnectOnce();
                if (err == null) break;
                int nn = n;
                string ee = err.Length > 60 ? err.Substring(0, 60) : err;
                TryInvoke(() => SetStatus("对接中 第" + nn + "次：" + ee, Neu.Amber));
                Thread.Sleep(2000);
            }
            string finalErr = err;
            TryInvoke(() => FinishConnect(finalErr));
        }

        void FinishConnect(string err)
        {
            connecting = false;
            if (pm.Connected)
            {
                SetStatus("已对接 PowerMill ✔ (" + pm.ProgIdUsed + ")", Neu.Green);
                Log("对接成功：" + pm.ProgIdUsed);
                if (openArg != "") { var f = openArg; openArg = ""; OpenProjectFile(f); }
                else { try { SyncPmProject(); } catch { } }
            }
            else
            {
                SetStatus("对接失败：请到[设置]运行对接诊断", Neu.Red);
                Log("对接失败: " + err);
            }
        }
    }
}
