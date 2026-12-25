// Installer for the Mario 64 builds. It holds no game data: the player picks their own ROM and the game is built from it on their PC.
// make_installers.py compiles this once per game, with that game's name and patch inside.
using System; using System.Collections.Generic; using System.ComponentModel; using System.Diagnostics; using System.Drawing; using System.IO; using System.IO.Compression; using System.Net; using System.Reflection; using System.Security.Cryptography; using System.Text; using System.Threading; using System.Windows.Forms;
[assembly: AssemblyTitle(Game.Name + " Setup")] [assembly: AssemblyProduct(Game.Name)] [assembly: AssemblyVersion("1.0.0.0")] [assembly: AssemblyFileVersion("1.0.0.0")]

class Stop : Exception { public Stop(string m) : base(m) { } }

class Job {
	const string RomSha1 = "9bef1128717f958171a4afac3ed78ee2bb4e86ce";
	const string SourceUrl = "https://github.com/sm64pc/sm64ex/archive/d7ca2c04364a6dd0dac58b47151e04e26887e6f0.zip";
	const string ToolsUrl = "https://github.com/msys2/msys2-installer/releases/download/2026-12-16/msys2-base-x86_64-20261216.sfx.exe";
	const string ToolsSha256 = "a05733f07e50a41649316ed7d850f50ecaf1750b2a1bfba3fd31f9d9dfe41024";
	const string Packages = "make diffutils python mingw-w64-x86_64-gcc mingw-w64-x86_64-pkgconf mingw-w64-x86_64-glew mingw-w64-x86_64-sdl2-compat";
	public string Rom, Target, Tools, Source, LogFile; public bool Shortcuts = true; public Action<string, int> Step = delegate { }; public volatile bool Cancel;
	Process running; StreamWriter log; int lines;

	static string Hex(byte[] b) { return BitConverter.ToString(b).Replace("-", "").ToLowerInvariant(); }
	/// <summary>reads a ROM in any of the three common byte orders and checks that it is the right one</summary>
	public static byte[] ReadRom(string path) {
		FileInfo f = new FileInfo(path); if (!f.Exists) throw new Stop("That file isn't there any more. Pick your ROM again.");
		byte[] d = null;
		if (f.Extension.ToLowerInvariant() == ".zip") {
			try { using (ZipArchive z = ZipFile.OpenRead(path)) foreach (ZipArchiveEntry e in z.Entries) if (e.Length == RomSize && IsRom(e.Name)) { using (Stream i = e.Open()) using (MemoryStream m = new MemoryStream()) { i.CopyTo(m); d = m.ToArray(); } break; } } catch (InvalidDataException) { }
			if (d == null) throw new Stop("There's no Super Mario 64 (USA) ROM in that zip.");
		} else { if (f.Length != RomSize) throw new Stop("That isn't the Super Mario 64 (USA) ROM: the file should be exactly 8 MB."); d = File.ReadAllBytes(path); }
		if (d[0] == 0x37) for (int i = 0; i < d.Length; i += 2) { byte t = d[i]; d[i] = d[i + 1]; d[i + 1] = t; }
		else if (d[0] == 0x40) for (int i = 0; i < d.Length; i += 4) Array.Reverse(d, i, 4);
		using (SHA1 h = SHA1.Create()) if (Hex(h.ComputeHash(d)) != RomSha1) throw new Stop("That isn't an unchanged Super Mario 64 (USA) ROM. Other regions, the Shindou version and modified ROMs don't work.");
		return d;
	}
	const int RomSize = 8388608;
	static bool IsRom(string n) { string x = Path.GetExtension(n).ToLowerInvariant(); return x == ".z64" || x == ".n64" || x == ".v64"; }
	static string Look(string dir, int depth, bool zips, HashSet<string> seen, Func<bool> stop) {
		if (stop() || !seen.Add(dir.TrimEnd('\\').ToLowerInvariant() + depth)) return null;
		try {
			foreach (FileInfo f in new DirectoryInfo(dir).GetFiles()) {
				if (stop()) return null; bool zip = zips && f.Extension.ToLowerInvariant() == ".zip" && f.Length < 3 * RomSize && f.Length > RomSize / 4;
				if (zip || (f.Length == RomSize && IsRom(f.Name))) try { ReadRom(f.FullName); return f.FullName; } catch (Exception) { }
			}
			if (depth > 0) foreach (DirectoryInfo d in new DirectoryInfo(dir).GetDirectories()) {
				if ((d.Attributes & (FileAttributes.ReparsePoint | FileAttributes.System)) != 0 || (d.Attributes & FileAttributes.Hidden) != 0) continue;
				string n = d.Name.ToLowerInvariant(); if (n == "windows" || n == "node_modules" || n.StartsWith("$")) continue;
				string r = Look(d.FullName, depth - 1, zips, seen, stop); if (r != null) return r;
			}
		} catch (Exception) { }
		return null;
	}
	/// <summary>looks for the player's ROM: beside the installer, in their own folders, then near the top of each drive</summary>
	public static string FindRom(Func<bool> stop) {
		HashSet<string> seen = new HashSet<string>(); string me = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
		string r = Look(AppDomain.CurrentDomain.BaseDirectory, 0, true, seen, stop);
		foreach (string d in new string[] { Path.Combine(me, "Downloads"), Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), me }) if (r == null && d != "" && Directory.Exists(d)) r = Look(d, 4, true, seen, stop);
		foreach (DriveInfo v in DriveInfo.GetDrives()) if (r == null && v.DriveType == DriveType.Fixed && v.IsReady) r = Look(v.RootDirectory.FullName, 4, false, seen, stop);
		return r;
	}
	void Log(string s) { lock (log) { log.WriteLine(s); log.Flush(); } }
	void Check() { if (Cancel) throw new Stop("Cancelled."); }
	void Download(string url, string to, string what, int from, int upto) {
		for (int go = 1; ; go++) {
			try {
				Check(); HttpWebRequest q = (HttpWebRequest)WebRequest.Create(url); q.UserAgent = "game-setup"; q.Timeout = 30000; q.ReadWriteTimeout = 30000;
				using (WebResponse r = q.GetResponse()) using (Stream i = r.GetResponseStream()) using (FileStream o = File.Create(to)) {
					byte[] b = new byte[65536]; long all = r.ContentLength, n = 0; int k, last = -1;
					while ((k = i.Read(b, 0, b.Length)) > 0) { Check(); o.Write(b, 0, k); n += k; int mb = (int)(n >> 20); if (mb != last) { last = mb; Step(what + " (" + mb + (all > 0 ? " of " + (all >> 20) : "") + " MB)", all > 0 ? from + (int)((upto - from) * n / all) : from); } }
					if (all > 0 && n != all) throw new IOException("the download stopped early");
				}
				return;
			} catch (Stop) { throw; } catch (Exception x) { Log("download failed: " + x.Message); if (go == 3) throw new Stop("Couldn't download the " + what.Substring(what.IndexOf(' ') + 1) + ". Check your internet connection and try again.\n" + x.Message); Thread.Sleep(2000); }
		}
	}
	int Run(string exe, string args, string dir, Action<string> seen) {
		Check(); Log("> " + Path.GetFileName(exe) + " " + args); ProcessStartInfo s = new ProcessStartInfo(exe, args); s.UseShellExecute = false; s.CreateNoWindow = true; s.RedirectStandardOutput = s.RedirectStandardError = s.RedirectStandardInput = true; s.WorkingDirectory = dir; s.StandardOutputEncoding = s.StandardErrorEncoding = Encoding.UTF8;
		s.EnvironmentVariables["CHERE_INVOKING"] = "1"; s.EnvironmentVariables["MSYSTEM"] = "MINGW64"; foreach (string k in new string[] { "MAKEFLAGS", "CC", "CXX", "CFLAGS", "CPPFLAGS", "LDFLAGS", "C_INCLUDE_PATH", "CPATH", "LIBRARY_PATH", "PYTHONPATH", "PYTHONHOME", "BASH_ENV", "SHELLOPTS", "MSYS", "MSYS2_ARG_CONV_EXCL", "MSYS2_ENV_CONV_EXCL", "MSYS_NO_PATHCONV", "MSYS2_PATH_TYPE", "OLDPWD", "PWD" }) s.EnvironmentVariables.Remove(k);
		string tmp = Path.Combine(work, "tmp"); Directory.CreateDirectory(tmp); foreach (string k in new string[] { "TMP", "TEMP", "TMPDIR" }) s.EnvironmentVariables[k] = tmp;
		using (Process p = new Process()) {
			p.StartInfo = s; DataReceivedEventHandler h = delegate(object o, DataReceivedEventArgs e) { if (e.Data != null) { Log(e.Data); if (seen != null) seen(e.Data); } }; p.OutputDataReceived += h; p.ErrorDataReceived += h;
			p.Start(); running = p; p.StandardInput.Close(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
			while (!p.WaitForExit(200)) if (Cancel) { KillUnder(work); try { p.Kill(); } catch (Exception) { } }
			if (!Cancel) p.WaitForExit(); running = null; Check(); return p.ExitCode;
		}
	}
	/// <summary>stops programs that run from inside the given folder: the build tools leave a few helpers behind</summary>
	static void KillUnder(string dir) {
		if (dir == null) return; string d = dir.TrimEnd('\\') + "\\";
		foreach (Process p in Process.GetProcesses()) using (p) try { if (p.MainModule.FileName.StartsWith(d, StringComparison.OrdinalIgnoreCase)) { p.Kill(); p.WaitForExit(3000); } } catch (Exception) { }
	}
	static void Clean(string dir) {
		KillUnder(dir); for (int i = 0; i < 5 && Directory.Exists(dir); i++) try { foreach (string f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories)) if ((File.GetAttributes(f) & FileAttributes.ReadOnly) != 0) File.SetAttributes(f, FileAttributes.Normal); Directory.Delete(dir, true); } catch (Exception) { Thread.Sleep(700); }
	}
	static void Resource(string name, string to) { using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) using (FileStream o = File.Create(to)) s.CopyTo(o); }
	static void Shortcut(string folder, string exe) {
		Type t = Type.GetTypeFromProgID("WScript.Shell"); object sh = Activator.CreateInstance(t); object l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { Path.Combine(folder, Game.Name + ".lnk") }); Type k = l.GetType();
		k.InvokeMember("TargetPath", BindingFlags.SetProperty, null, l, new object[] { exe }); k.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, l, new object[] { Path.GetDirectoryName(exe) }); k.InvokeMember("Save", BindingFlags.InvokeMethod, null, l, null);
	}
	string work;
	public string Go() {
		ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; string exe = Path.Combine(Target, Game.File + ".exe");
		if (LogFile == null) LogFile = Path.Combine(Path.GetTempPath(), Game.File + "-setup.log"); log = new StreamWriter(LogFile, false, new UTF8Encoding(false));
		try {
			if (!Environment.Is64BitOperatingSystem) throw new Stop("This needs 64-bit Windows 10 or 11.");
			Step("Checking your ROM", 1); byte[] rom = ReadRom(Rom);
			foreach (Process p in Process.GetProcessesByName(Game.File)) using (p) { string f = null; try { f = p.MainModule.FileName; } catch (Exception) { } if (string.Equals(f, exe, StringComparison.OrdinalIgnoreCase)) throw new Stop("The game is open. Close it and try again."); }
			// the build tools can't handle spaces in folder names, so the work happens here and not in the user's own folder
			string root = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData); if (root.Contains(" ")) throw new Stop("The Windows ProgramData folder has a space in its name, which the build tools can't handle.");
			if (new DriveInfo(Path.GetPathRoot(root)).AvailableFreeSpace < 4L << 30) throw new Stop("Drive " + Path.GetPathRoot(root) + " needs 4 GB of free space while the game is built. Most of it is given back afterwards.");
			work = Path.Combine(root, "sm64-setup-" + Guid.NewGuid().ToString("N").Substring(0, 8)); Directory.CreateDirectory(work);
			Directory.CreateDirectory(Target); string probe = Path.Combine(Target, "setup-test.tmp"); File.WriteAllText(probe, ""); File.Delete(probe);
			File.WriteAllBytes(Path.Combine(work, "rom.z64"), rom);
			foreach (string r in new string[] { "game.patch", "build.sh", "apply_patch.py", "make_button.py" }) Resource(r, Path.Combine(work, r));

			string zip = Source; if (zip == null) { zip = Path.Combine(work, "source.zip"); Download(SourceUrl, zip, "Downloading the game's source code", 2, 8); }
			Step("Unpacking the source code", 8); string un = Path.Combine(work, "un"); ZipFile.ExtractToDirectory(zip, un); Directory.Move(Directory.GetDirectories(un)[0], Path.Combine(work, "src")); Check();

			string ms = Tools;
			if (ms == null) {
				string sfx = Path.Combine(work, "tools.exe"); Download(ToolsUrl, sfx, "Downloading the build tools", 9, 20);
				using (SHA256 h = SHA256.Create()) using (FileStream f = File.OpenRead(sfx)) if (Hex(h.ComputeHash(f)) != ToolsSha256) throw new Stop("The build tools download was damaged. Try again.");
				Step("Unpacking the build tools", 20); if (Run(sfx, "-y -o" + work, work, null) != 0) throw new Stop("Couldn't unpack the build tools."); ms = Path.Combine(work, "msys64");
				string sh = Path.Combine(ms, @"usr\bin\bash.exe"); Step("Setting up the build tools", 24); Run(sh, "-lc true", work, null); KillUnder(ms);
				Action<string> pk = delegate(string l) { if (l.EndsWith("downloading...")) Step("Downloading the compiler: " + l.Split(' ')[0], 30); else if (l.StartsWith("installing ")) Step("Installing the compiler: " + l.Split(' ')[1].TrimEnd('.'), 45); };
				Run(sh, "-lc \"pacman --noconfirm --noprogressbar -Syuu\"", work, pk); KillUnder(ms); Run(sh, "-lc \"pacman --noconfirm --noprogressbar -Syuu\"", work, pk); int rc = 1;   // the first pass may stop early to update itself
				for (int go = 0; go < 3 && rc != 0; go++) rc = Run(sh, "-lc \"pacman --noconfirm --noprogressbar --needed -S " + Packages + "\"", work, pk);
				if (rc != 0) throw new Stop("Couldn't download the compiler. Check your internet connection and try again.");
			}
			string at = "Building"; int b0 = Tools == null ? 50 : 10; lines = 0;
			int code = Run(Path.Combine(ms, @"usr\bin\bash.exe"), "--noprofile --norc build.sh .", work, delegate(string l) { if (l.StartsWith("@")) at = l.Substring(1); int n = Interlocked.Increment(ref lines); if (n % 15 == 0 || l.StartsWith("@")) Step(at, b0 + (int)((97 - b0) * (1 - Math.Exp(-n / 2600.0)))); });
			string made = Path.Combine(work, "game.exe"); if (code != 0 || !File.Exists(made)) throw new Stop("The game didn't build. The log file says why.");
			Step("Putting the game in place", 98); if (File.Exists(exe)) File.SetAttributes(exe, FileAttributes.Normal); File.Copy(made, exe, true);
			if (Shortcuts) foreach (Environment.SpecialFolder f in new Environment.SpecialFolder[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.Programs }) try { Shortcut(Environment.GetFolderPath(f), exe); } catch (Exception x) { Log("shortcut: " + x.Message); }
			return exe;
		} catch (UnauthorizedAccessException x) { Log(x.ToString()); throw new Stop("Windows didn't allow writing there. Pick another folder.\n" + x.Message); }
		catch (Exception x) { Log(x.ToString()); throw; }
		finally { if (work != null) { Step("Cleaning up", 99); Clean(work); if (Directory.Exists(work)) Log("left behind: " + work); } log.Dispose(); }
	}
}

class Setup : Form {
	static readonly Color Bg = Color.FromArgb(28, 38, 84), Fg = Color.FromArgb(240, 242, 250), Go = Color.FromArgb(255, 206, 43), Warn = Color.FromArgb(255, 170, 140), Field = Color.FromArgb(44, 56, 112);
	TextBox rom, dir; Button go, b1, b2; ProgressBar bar; Label status; Job job, opt; string made; bool closing; volatile bool found;
	Label L(string t, float size, Color c, FontStyle st) { Label l = new Label(); l.Text = t; l.AutoSize = true; l.ForeColor = c; l.Font = new Font("Segoe UI", size, st); l.Margin = new Padding(0, 0, 0, 6); l.MaximumSize = new Size(560, 0); return l; }
	Button B(string t, Color back, Color fore) { Button b = new Button(); b.Text = t; b.AutoSize = true; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0; b.BackColor = back; b.ForeColor = fore; b.Padding = new Padding(14, 4, 14, 4); b.Margin = new Padding(0); b.Cursor = Cursors.Hand; return b; }
	TextBox Row(TableLayoutPanel p, string label, Button b) {
		Label w = L(label, 9.5f, Fg, FontStyle.Regular); w.Margin = new Padding(0, 14, 0, 4); p.Controls.Add(w); TableLayoutPanel r = new TableLayoutPanel(); r.AutoSize = true; r.AutoSizeMode = AutoSizeMode.GrowAndShrink; r.ColumnCount = 2; r.Margin = new Padding(0);
		TextBox t = new TextBox(); t.Width = 450; t.BackColor = Field; t.ForeColor = Fg; t.BorderStyle = BorderStyle.FixedSingle; t.Margin = new Padding(0, 4, 8, 0); t.AccessibleName = label; r.Controls.Add(t, 0, 0); r.Controls.Add(b, 1, 0); p.Controls.Add(r); return t;
	}
	public Setup(Job opt) {
		this.opt = opt; Text = Game.Name + " Setup"; BackColor = Bg; ForeColor = Fg; Font = new Font("Segoe UI", 9.5f); AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96, 96);
		FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink; Padding = new Padding(26, 22, 26, 22);
		try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
		TableLayoutPanel p = new TableLayoutPanel(); p.AutoSize = true; p.AutoSizeMode = AutoSizeMode.GrowAndShrink; p.ColumnCount = 1; p.Dock = DockStyle.Fill; Controls.Add(p);
		p.Controls.Add(L(Game.Name, 20, Go, FontStyle.Bold));
		p.Controls.Add(L("Builds the game on your PC from your own Super Mario 64 (USA) ROM. No ROM is included.", 9.5f, Fg, FontStyle.Regular));
		p.Controls.Add(L("It downloads free build tools and the game's source code first, and deletes them when it's done. You need an internet connection and 4 GB of free space while it works.", 9.5f, Fg, FontStyle.Regular));
		b1 = B("Browse", Field, Fg); rom = Row(p, "Your ROM", b1); b2 = B("Browse", Field, Fg); dir = Row(p, "Install to", b2);
		dir.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Game.Name);
		b1.Click += delegate { using (OpenFileDialog f = new OpenFileDialog()) { f.Title = "Pick your Super Mario 64 (USA) ROM"; f.Filter = "N64 ROMs|*.z64;*.n64;*.v64;*.zip|All files|*.*"; if (f.ShowDialog(this) == DialogResult.OK) { rom.Text = f.FileName; try { Job.ReadRom(f.FileName); Say("That's the right ROM. Ready to install.", Fg); } catch (Exception x) { Say(x.Message, Warn); } } } };
		b2.Click += delegate { using (FolderBrowserDialog f = new FolderBrowserDialog()) { f.Description = "Pick where the game's folder goes"; if (f.ShowDialog(this) == DialogResult.OK) dir.Text = Path.Combine(f.SelectedPath, Game.Name); } };
		bar = new ProgressBar(); bar.Width = 560; bar.Height = 10; bar.Margin = new Padding(0, 18, 0, 8); p.Controls.Add(bar); status = L("Looking for your ROM on this PC...", 9.5f, Fg, FontStyle.Regular); p.Controls.Add(status);
		go = B("Install", Go, Color.Black); go.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold); go.Margin = new Padding(0, 8, 0, 0); go.Click += Click1; p.Controls.Add(go); AcceptButton = go; ActiveControl = b1;
		Shown += delegate { Thread f = new Thread(delegate() { string r = Job.FindRom(delegate { return found; }); try { BeginInvoke((Action)delegate { if (found || rom.Text != "" || job != null) return; found = true;
			if (r != null) { rom.Text = r; Say("Found your ROM. Press Install.", Go); ActiveControl = go; } else Say("Couldn't find your ROM. Press Browse to pick it.", Fg); }); } catch (InvalidOperationException) { } }); f.IsBackground = true; f.Start(); };
		rom.TextChanged += delegate { if (rom.Text != "") found = true; };
	}
	void Say(string t, Color c) { status.Text = t; status.ForeColor = c; }
	void Click1(object o, EventArgs e) {
		if (made != null) { try { ProcessStartInfo s = new ProcessStartInfo(made); s.WorkingDirectory = Path.GetDirectoryName(made); Process.Start(s); Close(); } catch (Exception x) { Say(x.Message, Warn); } return; }
		if (job != null) { job.Cancel = true; go.Enabled = false; Say("Stopping...", Fg); return; }
		string r = rom.Text.Trim().Trim('"'), t = dir.Text.Trim(); found = true; if (r == "") { Say("Pick your Super Mario 64 (USA) ROM first.", Warn); return; } if (t == "" || !Path.IsPathRooted(t)) { Say("Pick a folder to install to.", Warn); return; }
		Job j = new Job(); j.Tools = opt.Tools; j.Source = opt.Source; j.Shortcuts = opt.Shortcuts; job = j; j.Rom = r; j.Target = t; j.Step = delegate(string s, int n) { try { BeginInvoke((Action)delegate { if (job == j && !j.Cancel) { Say(s, Fg); if (n > bar.Value) bar.Value = n; } }); } catch (InvalidOperationException) { } };
		rom.Enabled = dir.Enabled = b1.Enabled = b2.Enabled = false; go.Text = "Cancel"; bar.Value = 0;
		Thread th = new Thread(delegate() {
			string err = null, exe = null; try { exe = j.Go(); } catch (Exception x) { err = x.Message; }
			BeginInvoke((Action)delegate { job = null; go.Enabled = true; if (closing) { Close(); return; }
				if (err == null) { made = exe; bar.Value = 100; go.Text = "Play"; Say("Installed." + (j.Shortcuts ? " There's a shortcut on your desktop and in the Start menu." : ""), Go); }
				else { rom.Enabled = dir.Enabled = b1.Enabled = b2.Enabled = true; bar.Value = 0; go.Text = "Install"; Say(j.Cancel ? "Cancelled. Nothing was installed." : "Not installed. " + err + "\nLog: " + j.LogFile, Warn); } });
		}); th.Start();
	}
	protected override void OnFormClosing(FormClosingEventArgs e) { if (job != null) { e.Cancel = true; closing = true; job.Cancel = true; go.Enabled = false; Say("Stopping and cleaning up...", Fg); } base.OnFormClosing(e); }
	[STAThread] static int Main(string[] args) {
		Job j = new Job(); bool quiet = false; string res = null;
		foreach (string a in args) {   // unattended:  /silent [/rom=file] [/dir=folder] [/noshortcuts] [/log=file] [/result=file]; for testing: [/tools=msys64 folder] [/source=zip]
			if (a == "/silent") quiet = true; else if (a == "/noshortcuts") j.Shortcuts = false; else if (a.StartsWith("/rom=")) j.Rom = a.Substring(5); else if (a.StartsWith("/dir=")) j.Target = a.Substring(5); else if (a.StartsWith("/log=")) j.LogFile = a.Substring(5); else if (a.StartsWith("/result=")) res = a.Substring(8); else if (a.StartsWith("/tools=")) j.Tools = a.Substring(7); else if (a.StartsWith("/source=")) j.Source = a.Substring(8);
		}
		if (quiet) { string r; int rc = 0; try { if (j.Rom == null) j.Rom = Job.FindRom(delegate { return false; }); if (j.Rom == null) throw new Stop("no ROM found"); if (j.Target == null) j.Target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Game.Name); r = "installed " + j.Go(); } catch (Exception x) { r = "error: " + x.Message; rc = 1; } if (res != null) File.WriteAllText(res, r); return rc; }
		Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.Run(new Setup(j)); return 0;
	}
}
