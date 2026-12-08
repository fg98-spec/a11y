using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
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
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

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

    public class PmBridge
    {
        public static readonly string[] ProgIds = { "PowerMill.Application", "PMill.Application", "PowerMill.Automation" };
        private dynamic app;
        public string ProgIdUsed = "";
        public bool Connected { get { return app != null; } }
        public void Disconnect() { app = null; }
        public static List<Process> PmProcesses() { return Process.GetProcessesByName("pmill").ToList(); }

        public string TryConnectOnce()
        {
            var errs = new List<string>();
            foreach (var id in ProgIds)
            {
                try
                {
                    Type t = Type.GetTypeFromProgID(id);
                    if (t == null) { errs.Add(id + ":未注册"); continue; }
                    object o = null;
                    try { o = Marshal.GetActiveObject(id); } catch { }
                    if (o == null) o = Activator.CreateInstance(t);
                    dynamic d = o;
                    d.ExecuteEx("print par terse '1+1'");
                    app = d; ProgIdUsed = id;
                    return null;
                }
                catch (Exception ex) { errs.Add(id + ":" + ex.Message); }
            }
            return string.Join(" | ", errs);
        }

        public string Exec(string cmd)
        {
            if (!Connected) throw new InvalidOperationException("尚未对接PowerMill");
            return Convert.ToString(app.ExecuteEx(cmd)).Trim();
        }

        public void RunMacro(string macroText, string pendingDir)
        {
            if (!Connected)
            {
                Directory.CreateDirectory(pendingDir);
                string f = Path.Combine(pendingDir, "pending_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".mac");
                File.WriteAllText(f, macroText, Encoding.Default);
                throw new InvalidOperationException("尚未对接。整批宏已保存到:\n" + f + "\n请先点[启动并对接]，或在PowerMill中手动运行该宏。");
            }
            if (!macroText.Contains("\n")) { app.Execute(macroText); return; }
            string tmp = Path.Combine(Path.GetTempPath(), "pmassist_" + Guid.NewGuid().ToString("N") + ".mac");
            File.WriteAllText(tmp, macroText, Encoding.Default);
            app.Execute("MACRO RUN \"" + tmp + "\"");
        }
    }

    public class MainForm : Form
    {
        Config cfg; PmBridge pm = new PmBridge();
        string cfgDir, currentProject = ""; bool connecting = false;
        Label lblStatus, lblProject, lblPreview;
        TextBox txtCustomer, txtName, txtRoot, txtSubs, txtCmd, txtLog,
                txtVc, txtD, txtZ, txtFz, txtN, txtF, txtNotes, txtExe, txtMacro, txtDiag,
                txtFolderName, txtStart, txtStep, txtCount, txtPad;
        ComboBox cmbRecent, cmbLib, cmbTemplate, cmbFolderType;
        CheckBox chkAutoStart, chkAutoToday, chkNumbered;
        DataGridView grid; BindingList<ToolItem> rows = new BindingList<ToolItem>();
        TabControl tabs;
        string PendingDir { get { return Path.Combine(cfgDir, "pending_macros"); } }

        public MainForm()
        {
            cfgDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PmAssistant");
            cfg = Config.Load(cfgDir);
            Text = "PM加工助手 v1.1 —— PowerMill 辅助模块";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(1030, 800);
            StartPosition = FormStartPosition.CenterScreen;

            lblStatus = new Label { Text = "未对接", ForeColor = Color.Gray, AutoSize = true, Margin = new Padding(3, 10, 3, 0) };
            lblProject = new Label { Text = "当前项目: (无)", AutoSize = true, Margin = new Padding(3, 6, 3, 0) };
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            top.Controls.Add(Row(lblStatus, B("启动并对接", (s, e) => StartAndConnect(), 140), B("重新对接", (s, e) => { pm.Disconnect(); StartAndConnect(); }, 100)));
            top.Controls.Add(Row(lblProject));

            tabs = new TabControl { Dock = DockStyle.Fill };
            BuildProjectTab(); BuildPmTab(); BuildToolTab(); BuildCalcTab(); BuildSettingsTab();
            Controls.Add(tabs); Controls.Add(top);
            FormClosing += (s, e) => { SaveUiToCfg(); cfg.Save(cfgDir); };
            Shown += (s, e) => { if (cfg.AutoToday) CreateProject(true); if (cfg.AutoStart) StartAndConnect(); };
        }

        static Button B(string text, EventHandler onClick, int w = 130)
        { var b = new Button { Text = text, Width = w, Height = 30, Margin = new Padding(3) }; b.Click += onClick; return b; }
        static TextBox T(int w, string text = "", bool multi = false, int h = 24)
        {
            var t = new TextBox { Width = w, Text = text, Multiline = multi, Height = h, Margin = new Padding(3) };
            if (multi) { t.ScrollBars = ScrollBars.Vertical; t.WordWrap = false; }
            return t;
        }
        static Label L(string text) { return new Label { Text = text, AutoSize = true, Margin = new Padding(3, 9, 3, 0) }; }
        static FlowLayoutPanel Row(params Control[] cs)
        { var f = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) }; f.Controls.AddRange(cs); return f; }
        static FlowLayoutPanel Page()
        { return new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(6) }; }
        TabPage NewTab(string title, out FlowLayoutPanel p)
        { p = Page(); var t = new TabPage(title); t.Controls.Add(p); tabs.TabPages.Add(t); return t; }

        void SetStatus(string s, Color c) { lblStatus.Text = s; lblStatus.ForeColor = c; }
        void Log(string s)
        {
            string line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + s + "\r\n";
            if (txtLog != null) txtLog.AppendText(line);
            try { File.AppendAllText(Path.Combine(cfgDir, "log.txt"), line, Encoding.UTF8); } catch { }
        }
        void OpenDir(string p) { if (Directory.Exists(p)) Process.Start("explorer.exe", p); else MessageBox.Show("目录不存在: " + p); }
        bool RequireProject()
        {
            if (currentProject == "" || !Directory.Exists(currentProject))
            { MessageBox.Show("请先在[项目/文件夹]页创建或选择项目。"); return false; }
            return true;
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

        // ---------- ① Windows项目文件夹(附加功能) ----------
        void BuildProjectTab()
        {
            FlowLayoutPanel p; NewTab("① 项目/文件夹", out p);
            txtCustomer = T(130); txtName = T(180); txtRoot = T(360, cfg.RootDir);
            txtSubs = T(320, string.Join("\r\n", cfg.SubFolders), true, 140);
            cmbRecent = new ComboBox { Width = 520, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3) };
            RefreshRecent();
            cmbRecent.SelectedIndexChanged += (s, e) => { var path = cmbRecent.SelectedItem as string; if (path != null) SetProject(path); };
            chkAutoToday = new CheckBox { Text = "启动助手时自动创建今日项目文件夹", AutoSize = true, Checked = cfg.AutoToday, Margin = new Padding(3, 8, 3, 3) };
            p.Controls.Add(Row(L("客户"), txtCustomer, L("项目名"), txtName));
            p.Controls.Add(Row(L("根目录"), txtRoot, B("浏览…", (s, e) => { using (var d = new FolderBrowserDialog()) { if (d.ShowDialog() == DialogResult.OK) txtRoot.Text = d.SelectedPath; } }, 80)));
            p.Controls.Add(Row(B("创建项目文件夹", (s, e) => CreateProject(false), 150), B("打开项目文件夹", (s, e) => OpenDir(currentProject), 150), B("备份项目(ZIP)", (s, e) => BackupProject(), 140)));
            p.Controls.Add(Row(chkAutoToday));
            p.Controls.Add(Row(L("最近项目"), cmbRecent));
            p.Controls.Add(Row(L("子文件夹模板(每行一个，创建时按此生成)")));
            p.Controls.Add(Row(txtSubs));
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

        // ---------- ② PM资源管理器批量建文件夹 + 对接 ----------
        void BuildPmTab()
        {
            FlowLayoutPanel p; NewTab("② PM建文件夹/对接", out p);
            cmbFolderType = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDown, Margin = new Padding(3) };
            cmbFolderType.Items.AddRange(new object[] { "NCProgram", "Toolpath", "Tool", "Boundary", "Pattern", "Workplane", "FeatureSet", "Model", "StockModel" });
            cmbFolderType.Text = cfg.FolderType;
            txtFolderName = T(170, cfg.FolderName);
            chkNumbered = new CheckBox { Text = "带编号", AutoSize = true, Checked = cfg.Numbered, Margin = new Padding(3, 8, 3, 3) };
            txtStart = T(55, cfg.NumStart.ToString());
            txtStep = T(55, cfg.NumStep.ToString());
            txtCount = T(55, cfg.NumCount.ToString());
            txtPad = T(40, cfg.NumPad.ToString());
            lblPreview = new Label { AutoSize = true, ForeColor = Color.DarkBlue, Margin = new Padding(3, 9, 3, 0) };
            txtCmd = T(560, "print par terse '1+1'");
            txtLog = T(930, "", true, 280); txtLog.ReadOnly = true;

            p.Controls.Add(Row(L("—— 在PM资源管理器中批量建文件夹（名字完全自定义）——")));
            p.Controls.Add(Row(L("类型(可手输)"), cmbFolderType, L("名字"), txtFolderName, chkNumbered));
            p.Controls.Add(Row(L("起始"), txtStart, L("增量"), txtStep, L("数量"), txtCount, L("编号位数(0=不补零)"), txtPad));
            p.Controls.Add(Row(B("在PM中创建", (s, e) => BatchCreateFolders(), 140), lblPreview));
            p.Controls.Add(Row(L("—— 其他PM操作 ——")));
            p.Controls.Add(Row(B("保存PM项目", (s, e) => RunSimple("保存项目"), 130), B("PM另存到项目…", (s, e) => SaveAsToProject(), 150), B("导入模型…", (s, e) => ImportModel(), 120), B("读取刀路→程序单", (s, e) => ReadToolpaths(), 170)));
            p.Controls.Add(Row(L("命令"), txtCmd, B("发送", (s, e) => SendConsole(), 80)));
            p.Controls.Add(Row(txtLog));

            txtFolderName.TextChanged += (s, e) => UpdatePreview();
            txtStart.TextChanged += (s, e) => UpdatePreview();
            txtStep.TextChanged += (s, e) => UpdatePreview();
            txtCount.TextChanged += (s, e) => UpdatePreview();
            txtPad.TextChanged += (s, e) => UpdatePreview();
            chkNumbered.CheckedChanged += (s, e) => UpdatePreview();
            UpdatePreview();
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
            if (lblPreview == null) return;
            string name = txtFolderName.Text.Trim();
            if (name == "") { lblPreview.Text = "预览: (先输入名字)"; return; }
            int start, step, count, pad; ReadNumParams(out start, out step, out count, out pad);
            var names = BuildNames(name, start, step, count, pad, chkNumbered.Checked);
            lblPreview.Text = "预览: " + string.Join(", ", names.Take(6)) + (names.Count > 6 ? " … 共" + names.Count + "个" : "");
        }

        void BatchCreateFolders()
        {
            string type = cmbFolderType.Text.Trim();
            string name = txtFolderName.Text.Trim();
            if (type == "") { MessageBox.Show("请填写类型，如 NCProgram / Toolpath"); return; }
            if (name == "") { MessageBox.Show("请先输入文件夹名字"); return; }
            int start, step, count, pad; ReadNumParams(out start, out step, out count, out pad);
            var names = BuildNames(name, start, step, count, pad, chkNumbered.Checked);
            var tpl = cfg.Macros["建文件夹"];
            var lines = names.Select(n => tpl.Replace("{TYPE}", type).Replace("{NAME}", n)).ToList();
            try
            {
                if (!pm.Connected)
                {
                    pm.RunMacro(string.Join("\r\n", lines), PendingDir); // 未对接→整批存成.mac并提示
                    return;
                }
                foreach (var line in lines) pm.RunMacro(line, PendingDir);
                Log("已在PM[" + type + "]下创建 " + names.Count + " 个文件夹: " +
                    string.Join(", ", names.Take(8)) + (names.Count > 8 ? " …" : ""));
                SaveUiToCfg(); cfg.Save(cfgDir);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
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
                if (!ok) { MessageBox.Show("未收到刀路数据。请到[设置]检查\"读刀路\"宏模板是否与你的PowerMill版本语法一致。"); return; }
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
            FlowLayoutPanel p; NewTab("③ 刀具/程序单", out p);
            grid = new DataGridView
            {
                Width = 940, Height = 430, DataSource = rows, Margin = new Padding(3),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, AllowUserToAddRows = true
            };
            cmbLib = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3) };
            RefreshLib();
            p.Controls.Add(Row(cmbLib, B("从刀具库添加", (s, e) => AddFromLib(), 130), B("删除选中行", (s, e) => DelRows(), 110), B("选中行存入刀具库", (s, e) => SaveToLib(), 150)));
            p.Controls.Add(Row(B("导出程序单(HTML)", (s, e) => ExportSheet(false), 170), B("导出CSV", (s, e) => ExportSheet(true), 110), B("清空表格", (s, e) => rows.Clear(), 100)));
            p.Controls.Add(Row(grid));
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
                    sb.Append("<html><head><meta charset='utf-8'><style>body{font-family:'Microsoft YaHei'}table{border-collapse:collapse}td,th{border:1px solid #888;padding:6px 10px}th{background:#eee}</style></head><body>");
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
            FlowLayoutPanel p; NewTab("④ 计算/工具", out p);
            txtVc = T(70, "200"); txtD = T(70, "10"); txtZ = T(50, "3"); txtFz = T(70, "0.08");
            txtN = T(90); txtN.ReadOnly = true; txtF = T(90); txtF.ReadOnly = true;
            txtNotes = T(600, "", true, 150);
            var cmbMat = new ComboBox { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3) };
            var mats = new Dictionary<string, double[]> {
                { "铝合金(参考)", new double[]{300, 0.12} }, { "45钢(参考)", new double[]{120, 0.06} },
                { "不锈钢(参考)", new double[]{80, 0.05} }, { "铸铁(参考)", new double[]{100, 0.08} }, { "铜(参考)", new double[]{200, 0.10} }
            };
            foreach (var k in mats.Keys) cmbMat.Items.Add(k);
            cmbMat.SelectedIndex = 0;
            p.Controls.Add(Row(L("线速度Vc(m/min)"), txtVc, L("直径D(mm)"), txtD, L("齿数z"), txtZ, L("每齿进给fz"), txtFz));
            p.Controls.Add(Row(B("计算转速/进给", (s, e) => Calc(), 140), L("转速n"), txtN, L("进给F"), txtF));
            p.Controls.Add(Row(L("材料参考(硬质合金,需按实际调整)"), cmbMat, B("套用参考值", (s, e) => { var v = mats[(string)cmbMat.SelectedItem]; txtVc.Text = v[0].ToString(); txtFz.Text = v[1].ToString(); Calc(); }, 110)));
            p.Controls.Add(Row(B("屏幕截图→06_截图", (s, e) => Screenshot(), 170), B("打开NC目录", (s, e) => OpenSub("03_NC程序"), 130), B("打开图档目录", (s, e) => OpenSub("01_原始图档"), 130), B("打开程序单目录", (s, e) => OpenSub("04_程序单"), 140)));
            p.Controls.Add(Row(L("工艺备注(存入项目02_工艺文件)"), B("保存备注", (s, e) => SaveNotes(), 100)));
            p.Controls.Add(Row(txtNotes));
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
                    bmp.Save(f, System.Drawing.Imaging.ImageFormat.Png);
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

        // ---------- ⑤ 设置/诊断 ----------
        void BuildSettingsTab()
        {
            FlowLayoutPanel p; NewTab("⑤ 设置/诊断", out p);
            txtExe = T(480, cfg.PmExe);
            chkAutoStart = new CheckBox { Text = "启动助手时自动打开PM并对接", AutoSize = true, Checked = cfg.AutoStart, Margin = new Padding(3, 8, 3, 3) };
            cmbTemplate = new ComboBox { Width = 200, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3) };
            txtMacro = T(940, "", true, 240);
            txtDiag = T(940, "", true, 150); txtDiag.ReadOnly = true;
            foreach (var k in cfg.Macros.Keys) cmbTemplate.Items.Add(k);
            cmbTemplate.SelectedIndexChanged += (s, e) => { var k = cmbTemplate.SelectedItem as string; if (k != null) txtMacro.Text = cfg.Macros[k]; };
            p.Controls.Add(Row(L("PowerMill程序路径"), txtExe, B("浏览…", (s, e) => BrowseExe(), 80), B("自动检测", (s, e) => Detect(), 100)));
            p.Controls.Add(Row(chkAutoStart));
            p.Controls.Add(Row(B("对接诊断", (s, e) => Diagnostics(), 120), B("打开配置目录", (s, e) => OpenDir(cfgDir), 140), B("保存设置", (s, e) => { SaveUiToCfg(); cfg.Save(cfgDir); MessageBox.Show("已保存"); }, 110)));
            p.Controls.Add(Row(L("宏命令模板({TYPE}/{NAME}等为占位符)"), cmbTemplate, B("保存此模板", (s, e) => SaveTpl(), 120)));
            p.Controls.Add(Row(txtMacro));
            p.Controls.Add(Row(txtDiag));
            if (cmbTemplate.Items.Count > 0) cmbTemplate.SelectedIndex = 0;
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
            string probe = Path.Combine(cfgDir, "probe.txt");
            await Task.Run(() =>
            {
                foreach (var id in PmBridge.ProgIds)
                {
                    var t = Type.GetTypeFromProgID(id);
                    sb.AppendLine("3) COM " + id + " 已注册: " + (t != null));
                    if (t == null) continue;
                    try { Marshal.GetActiveObject(id); sb.AppendLine("   GetActiveObject: 成功"); }
                    catch (Exception ex) { sb.AppendLine("   GetActiveObject: " + ex.Message); }
                }
                string err = pm.TryConnectOnce();
                sb.AppendLine("4) 连接测试: " + (err == null ? "成功 (" + pm.ProgIdUsed + ")" : err));
                if (pm.Connected)
                {
                    try { sb.AppendLine("   1+1 = " + pm.Exec("print par terse '1+1'")); }
                    catch (Exception ex) { sb.AppendLine("   ExecuteEx异常: " + ex.Message); }
                    try
                    {
                        if (File.Exists(probe)) File.Delete(probe);
                        pm.RunMacro("FILE OPEN \"" + probe + "\" FOR WRITE AS out\r\nFILE WRITE \"ok\" TO out\r\nFILE CLOSE out", PendingDir);
                        for (int i = 0; i < 10 && !File.Exists(probe); i++) Thread.Sleep(400);
                        sb.AppendLine("5) 宏文件读写测试: " + (File.Exists(probe) ? "成功" : "失败(需调整宏模板语法)"));
                    }
                    catch (Exception ex) { sb.AppendLine("5) 宏测试异常: " + ex.Message); }
                }
            });
            sb.AppendLine("把以上输出发给开发者即可校准对接。");
            txtDiag.Text = sb.ToString();
            if (pm.Connected) SetStatus("已对接 PowerMill ✔ (" + pm.ProgIdUsed + ")", Color.Green);
        }

        // ---------- 启动并对接（不再自动乱建任何文件夹） ----------
        async void StartAndConnect()
        {
            if (connecting) return; connecting = true;
            try
            {
                SetStatus("正在查找PowerMill…", Color.DarkOrange);
                string exe = PmFinder.Find(cfg.PmExe);
                if (exe != null) { cfg.PmExe = exe; txtExe.Text = exe; }
                if (PmBridge.PmProcesses().Count == 0)
                {
                    if (exe == null) { SetStatus("未找到PowerMill，请到[设置]指定路径", Color.Red); return; }
                    Process.Start(exe);
                    SetStatus("已启动PowerMill，等待其加载…", Color.DarkOrange);
                }
                else SetStatus("检测到PowerMill已在运行，正在对接…", Color.DarkOrange);
                string err = "";
                await Task.Run(() =>
                {
                    var sw = Stopwatch.StartNew();
                    while (sw.Elapsed.TotalSeconds < 150)
                    {
                        err = pm.TryConnectOnce();
                        if (err == null) return;
                        Thread.Sleep(2500);
                    }
                });
                if (pm.Connected)
                {
                    SetStatus("已对接 PowerMill ✔ (" + pm.ProgIdUsed + ")", Color.Green);
                    Log("对接成功。建文件夹请到②页输入名字后点[在PM中创建]。");
                }
                else { SetStatus("对接失败：请到[设置]运行对接诊断", Color.Red); Log("对接失败: " + err); }
            }
            catch (Exception ex) { SetStatus("启动异常: " + ex.Message, Color.Red); }
            finally { connecting = false; }
        }
    }
}
