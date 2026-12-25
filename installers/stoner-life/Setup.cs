// Installer for Stoner Life Src. Copies the StonerLifeSrc folder that sits beside it into Steam's sourcemods folder.
// Saves and settings of an existing install are kept. Built by tools/make_installer.py with the C# compiler that comes with Windows.
using System; using System.Collections.Generic; using System.Diagnostics; using System.Drawing; using System.IO; using System.Reflection; using System.Text.RegularExpressions; using System.Threading; using System.Windows.Forms; using Microsoft.Win32;
[assembly: AssemblyTitle("Stoner Life Src Setup")] [assembly: AssemblyProduct("Stoner Life Src")] [assembly: AssemblyVersion("1.0.0.0")] [assembly: AssemblyFileVersion("1.0.0.0")]

static class Core {
	public const string Name = "StonerLifeSrc";
	public static string Source { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Name); } }
	public static bool HasSource { get { return File.Exists(Path.Combine(Source, "gameinfo.txt")) && File.Exists(Path.Combine(Source, @"addons\stonerlife.dll")); } }
	static string Reg(RegistryKey root, string key, string val) { try { using (RegistryKey k = root.OpenSubKey(key)) { return k == null ? null : k.GetValue(val) as string; } } catch (Exception) { return null; } }
	public static string Steam() {
		foreach (string s in new string[] { Reg(Registry.CurrentUser, @"Software\Valve\Steam", "SteamPath"), Reg(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"), Reg(Registry.LocalMachine, @"SOFTWARE\Valve\Steam", "InstallPath") })
			if (!string.IsNullOrEmpty(s) && Directory.Exists(s)) return Path.GetFullPath(s);
		return null;
	}
	public static string SourceMods() {
		string s = Reg(Registry.CurrentUser, @"Software\Valve\Steam", "SourceModInstallPath"); if (!string.IsNullOrEmpty(s) && Directory.Exists(Path.GetDirectoryName(s.TrimEnd('\\', '/')))) return Path.GetFullPath(s);
		string st = Steam(); return st == null ? null : Path.Combine(st, @"steamapps\sourcemods");
	}
	/// <summary>the Half-Life 2 folder, looked for in every Steam library</summary>
	public static string HalfLife2() {
		string st = Steam(); if (st == null) return null; List<string> libs = new List<string>(); libs.Add(st);
		try { foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine(st, @"steamapps\libraryfolders.vdf")), "\"path\"\\s+\"([^\"]+)\"")) libs.Add(m.Groups[1].Value.Replace(@"\\", @"\")); } catch (Exception) { }
		foreach (string l in libs) { string d = Path.Combine(l, @"steamapps\common\Half-Life 2"); if (File.Exists(Path.Combine(d, "hl2.exe"))) return d; }
		return null;
	}
	public static bool HasHls(string hl2) { return hl2 != null && File.Exists(Path.Combine(hl2, @"hl1\hl1_pak_dir.vpk")); }
	public static bool GameRunning() { return Process.GetProcessesByName("hl2").Length > 0; }
	/// <summary>copies everything, then checks it. The player's own config.cfg and saves are never replaced, and nothing is deleted.</summary>
	public static int Install(string target, Action<int, int> progress) {
		string src = Source; string[] all = Directory.GetFiles(src, "*", SearchOption.AllDirectories); int n = 0;
		string a = Path.GetFullPath(src).TrimEnd('\\'), b = Path.GetFullPath(target).TrimEnd('\\'); if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) throw new IOException("This folder is the one you are installing from. Pick Steam's sourcemods folder.");
		foreach (string f in all) {
			string rel = f.Substring(src.Length).TrimStart('\\'), d = Path.Combine(target, rel); n++;
			bool mine = rel.Equals(@"cfg\config.cfg", StringComparison.OrdinalIgnoreCase) || rel.StartsWith(@"save\", StringComparison.OrdinalIgnoreCase); if (!(mine && File.Exists(d))) {
				Directory.CreateDirectory(Path.GetDirectoryName(d)); if (File.Exists(d)) File.SetAttributes(d, FileAttributes.Normal); File.Copy(f, d, true);
				if (new FileInfo(d).Length != new FileInfo(f).Length) throw new IOException("This file did not copy completely: " + rel);
			}
			if (progress != null) progress(n, all.Length);
		}
		return n;
	}
}

class Setup : Form {
	static readonly Color Bg = Color.FromArgb(24, 28, 24), Fg = Color.FromArgb(232, 236, 228), Green = Color.FromArgb(120, 214, 84), Amber = Color.FromArgb(255, 176, 32), Field = Color.FromArgb(40, 46, 40);
	TextBox dir; Button go, browse; ProgressBar bar; Label status; bool done; string hl2;
	Label L(string t, float size, Color c, FontStyle st) { Label l = new Label(); l.Text = t; l.AutoSize = true; l.ForeColor = c; l.Font = new Font("Segoe UI", size, st); l.Margin = new Padding(0, 0, 0, 6); l.MaximumSize = new Size(560, 0); return l; }
	Button B(string t, Color back, Color fore) { Button b = new Button(); b.Text = t; b.AutoSize = true; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0; b.BackColor = back; b.ForeColor = fore; b.Padding = new Padding(14, 4, 14, 4); b.Cursor = Cursors.Hand; return b; }
	public Setup() {
		Text = "Stoner Life Src Setup"; BackColor = Bg; ForeColor = Fg; Font = new Font("Segoe UI", 9.5f); AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96, 96);
		FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink; Padding = new Padding(26, 22, 26, 22);
		try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
		TableLayoutPanel p = new TableLayoutPanel(); p.AutoSize = true; p.AutoSizeMode = AutoSizeMode.GrowAndShrink; p.ColumnCount = 1; p.Dock = DockStyle.Fill; Controls.Add(p);
		p.Controls.Add(L("Stoner Life Src", 20, Green, FontStyle.Bold)); p.Controls.Add(L("A mod for Half-Life: Source. It installs as its own game and leaves your other games alone.", 9.5f, Fg, FontStyle.Regular));
		hl2 = Core.HalfLife2(); bool hls = Core.HasHls(hl2);
		p.Controls.Add(Check("Steam", Core.Steam() != null, "not found. Install Steam first, or pick the folder yourself.")); p.Controls.Add(Check("Half-Life 2", hl2 != null, "not found. The mod needs it to run."));
		p.Controls.Add(Check("Half-Life: Source", hls, "not found. The mod needs it to run."));
		Label w = L("Install to", 9.5f, Fg, FontStyle.Regular); w.Margin = new Padding(0, 14, 0, 4); p.Controls.Add(w);
		TableLayoutPanel row = new TableLayoutPanel(); row.AutoSize = true; row.AutoSizeMode = AutoSizeMode.GrowAndShrink; row.ColumnCount = 2; row.Margin = new Padding(0);
		dir = new TextBox(); dir.Width = 450; dir.BackColor = Field; dir.ForeColor = Fg; dir.BorderStyle = BorderStyle.FixedSingle; dir.Margin = new Padding(0, 4, 8, 0); dir.AccessibleName = "Install to"; string sm = Core.SourceMods(); dir.Text = sm == null ? "" : Path.Combine(sm, Core.Name);
		browse = B("Browse", Field, Fg); browse.Margin = new Padding(0); browse.Click += delegate { using (FolderBrowserDialog f = new FolderBrowserDialog()) { f.Description = "Pick Steam's sourcemods folder"; if (f.ShowDialog(this) == DialogResult.OK) dir.Text = Path.GetFileName(f.SelectedPath).Equals(Core.Name, StringComparison.OrdinalIgnoreCase) ? f.SelectedPath : Path.Combine(f.SelectedPath, Core.Name); } };
		row.Controls.Add(dir, 0, 0); row.Controls.Add(browse, 1, 0); p.Controls.Add(row);
		bar = new ProgressBar(); bar.Width = 560; bar.Height = 10; bar.Margin = new Padding(0, 16, 0, 8); p.Controls.Add(bar);
		status = L(File.Exists(Path.Combine(dir.Text == "" ? "?" : dir.Text, "gameinfo.txt").Replace("?", "_")) ? "Already installed. Installing again updates it and keeps your saves and settings." : "Ready to install.", 9.5f, Fg, FontStyle.Regular); p.Controls.Add(status);
		go = B("Install", Green, Color.Black); go.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold); go.Margin = new Padding(0, 8, 0, 0); go.Click += Go; p.Controls.Add(go); AcceptButton = go; ActiveControl = go;
	}
	Label Check(string what, bool ok, string bad) { Label l = L((ok ? "\u2713  " : "\u2717  ") + what + (ok ? " found" : " " + bad), 9.5f, ok ? Green : Amber, FontStyle.Regular); l.Margin = new Padding(0, 2, 0, 2); return l; }
	void Say(string t, Color c) { status.Text = t; status.ForeColor = c; }
	void Go(object o, EventArgs e) {
		if (done) { Close(); return; }
		string t = dir.Text.Trim(); if (t == "" || !Path.IsPathRooted(t)) { Say("Pick a folder first. It is usually Steam\\steamapps\\sourcemods.", Amber); return; }
		if (Core.GameRunning()) { Say("A Source game is open. Close it, then press Install again.", Amber); return; }
		go.Enabled = browse.Enabled = dir.Enabled = false; Say("Copying files...", Fg);
		Thread th = new Thread(delegate() {
			string err = null; try { Core.Install(t, delegate(int n, int all) { BeginInvoke((Action)delegate { bar.Maximum = all; bar.Value = n; }); }); }
			catch (UnauthorizedAccessException) { err = "Windows did not allow writing to that folder. Close this, right-click the installer and choose Run as administrator."; } catch (Exception x) { err = x.Message; }
			BeginInvoke((Action)delegate { go.Enabled = true;
				if (err != null) { browse.Enabled = dir.Enabled = true; bar.Value = 0; Say("Not installed. " + err, Amber); }
				else { int m = bar.Maximum; bar.Maximum = m + 1; bar.Value = m + 1; bar.Value = m; bar.Maximum = m;   // stepping back skips the bar's slow animation
					done = true; go.Text = "Close"; Say("Installed. Restart Steam once (Steam menu > Exit, then open it again).\nThen pick Stoner Life Src in your library." + (Core.HasHls(hl2) ? "" : "\nInstall Half-Life 2 and Half-Life: Source in Steam before you play."), Green); } });
		}); th.IsBackground = true; th.Start();
	}
	[STAThread] static int Main(string[] args) {
		string log = null, to = null; bool quiet = false; foreach (string a in args) { if (a == "/silent") quiet = true; else if (a.StartsWith("/dir=")) to = a.Substring(5); else if (a.StartsWith("/log=")) log = a.Substring(5); }
		if (quiet) {   // unattended:  /silent [/dir=folder] [/log=file]
			string r; int rc = 0; try { string sm = Core.SourceMods(); if (to == null && sm != null) to = Path.Combine(sm, Core.Name); r = "steam=" + Core.Steam() + "\r\nsourcemods=" + sm + "\r\nhl2=" + Core.HalfLife2() + "\r\nhls=" + Core.HasHls(Core.HalfLife2()) + "\r\ntarget=" + to + "\r\n";
				if (!Core.HasSource) throw new IOException("The StonerLifeSrc folder is missing beside the installer."); if (to == null) throw new IOException("Steam was not found."); if (Core.GameRunning()) throw new IOException("A Source game is open."); r += "installed " + Core.Install(to, null) + " files"; } catch (Exception x) { r = "error: " + x.Message; rc = 1; }
			if (log != null) File.WriteAllText(log, r); return rc;
		}
		Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
		if (!Core.HasSource) { MessageBox.Show("The mod files are missing.\n\nRight-click the zip, choose Extract All, then run the installer from the extracted folder.", "Stoner Life Src Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning); return 1; }
		Application.Run(new Setup()); return 0;
	}
}
