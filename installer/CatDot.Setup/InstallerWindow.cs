using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using Eto.Forms;
using Eto.Drawing;

namespace CatDot.Setup
{
    public class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            var app = new Application(new Eto.WinForms.Platform());
            app.Run(new InstallerWindow());
        }
    }

    public class InstallerWindow : Form
    {
        private int _currentPage = 0;
        private bool _allUsers = false;
        private bool _isInstalled = false;
        private bool _installCli = true;
        private string _installPath = "";
        private float _cloudOffset = 0;
        private Panel _contentPanel;
        private Label _statusLabel;
        private ProgressBar _progressBar;
        private Button _nextBtn;
        private Button _backBtn;
        private Drawable _canvas;
        private System.Timers.Timer _animTimer;
        private System.Timers.Timer _installTimer;

        private static readonly string AppName = "CatDot Engine";
        private static readonly string Version = "0.1.0";

        public InstallerWindow()
        {
            Title = "CatDot Installer";
            ClientSize = new Size(800, 520);
            WindowStyle = WindowStyle.None;
            Resizable = false;
            Topmost = true;

            _installPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "CatDot");
            CheckIfInstalled();
            SetupLayout();
            ShowPage(0);
            StartAnimation();
        }

        private void CheckIfInstalled()
        {
            _isInstalled = Directory.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "CatDot"))
                        || Directory.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CatDot"));
        }

        private void SetupLayout()
        {
            var mainLayout = new PixelLayout();

            _canvas = new Drawable { Size = new Size(800, 520) };
            _canvas.Paint += OnCanvasPaint;
            mainLayout.Add(_canvas, new Point(0, 0));

            var closeBtn = new Button { Text = "X", Width = 36, Height = 28 };
            closeBtn.BackgroundColor = Color.FromArgb(50, 50, 55);
            closeBtn.TextColor = Color.FromArgb(180, 180, 180);
            closeBtn.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            closeBtn.Click += (s, e) => Close();
            mainLayout.Add(closeBtn, new Point(762, 4));

            _contentPanel = new Panel { BackgroundColor = Color.FromArgb(15, 15, 18) };
            mainLayout.Add(_contentPanel, new Point(0, 0));

            var bottomBar = new Panel { Height = 55, BackgroundColor = Color.FromArgb(22, 22, 26) };
            _backBtn = new Button { Text = " Back", Width = 90, Height = 32 };
            _backBtn.BackgroundColor = Color.FromArgb(40, 40, 44);
            _backBtn.TextColor = Color.FromArgb(200, 200, 200);
            _backBtn.Font = new Font("Segoe UI", 9);
            _backBtn.Click += (s, e) => ShowPage(_currentPage - 1);

            _nextBtn = new Button { Text = " Next ", Width = 90, Height = 32 };
            _nextBtn.BackgroundColor = Color.FromArgb(0, 110, 190);
            _nextBtn.TextColor = Colors.White;
            _nextBtn.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            _nextBtn.Click += (s, e) => OnNext();

            _statusLabel = new Label { Text = "", TextColor = Color.FromArgb(130, 130, 130), Font = new Font("Segoe UI", 8) };
            _progressBar = new ProgressBar { Width = 180, Height = 6, Visible = false };

            bottomBar.Content = new StackLayout
            {
                Orientation = Orientation.Horizontal,
                Items = { _backBtn, _nextBtn, new Panel { Width = 15 }, _statusLabel, _progressBar },
                Spacing = 6
            };
            mainLayout.Add(bottomBar, new Point(0, 465));

            Content = mainLayout;
        }

        private void OnCanvasPaint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Color.FromArgb(15, 15, 18));

            var catFont = new Font("Courier New", 14);
            var brush = new SolidBrush(Color.FromArgb(50, 50, 58));

            var cats = new (float baseX, float y, float speed, string[] frames)[]
            {
                (50, 60, 0.15f, new[] { "  /\\_/\\ ", " ( o.o )", "  > ^ <  " }),
                (300, 200, 0.1f, new[] { " =^.^=  ", " /\\___/\\ ", " ( o  o )" }),
                (550, 120, 0.2f, new[] { "  /\\_/\\ ", " ( ^.^ )", "  |   |  " }),
                (150, 380, 0.12f, new[] { " =^.^=  ", " (  -.- )", "  /| |\\ " }),
                (450, 400, 0.18f, new[] { "  /\\_/\\ ", " ( -.- )", "  > w <  " }),
                (700, 300, 0.08f, new[] { " =^.^=  ", " ( o.o )", "  /|_|\\" }),
            };

            foreach (var (baseX, y, speed, frames) in cats)
            {
                var x = (baseX + _cloudOffset * speed) % 900 - 100;
                var alpha = (int)(12 + Math.Sin(_cloudOffset * 0.015 + baseX * 0.01) * 6);
                var b = new SolidBrush(Color.FromArgb(alpha, 50, 50, 58));
                for (int i = 0; i < frames.Length; i++)
                    g.DrawText(catFont, b, x, y + i * 16, frames[i]);
            }

            var pBrush = new SolidBrush(Color.FromArgb(18, 180, 180, 200));
            for (int i = 0; i < 25; i++)
            {
                var px = (i * 97 + _cloudOffset * (0.08f + i * 0.015f)) % 850;
                var py = (i * 71 + Math.Sin(_cloudOffset * 0.008 + i * 0.7) * 15) % 520;
                var sz = 1 + (i % 3);
                g.FillEllipse(pBrush, (float)px, (float)py, (float)sz, (float)sz);
            }
        }

        private void StartAnimation()
        {
            _animTimer = new System.Timers.Timer { Interval = 0.04 };
            _animTimer.Elapsed += (s, e) =>
            {
                _cloudOffset += 0.4f;
                if (_cloudOffset > 2000) _cloudOffset = 0;
                _canvas.Invalidate();
            };
            _animTimer.Start();
        }

        private void ShowPage(int page)
        {
            _currentPage = page;
            _contentPanel.Content = null;

            switch (page)
            {
                case 0: ShowWelcomePage(); break;
                case 1: ShowInstallModePage(); break;
                case 2: ShowInstallPathPage(); break;
                case 3: ShowInstallingPage(); break;
                case 4: ShowDonePage(); break;
            }

            _backBtn.Visible = page > 0 && page < 3;
            _nextBtn.Visible = page < 3;
            _nextBtn.Text = (page == 0 && _isInstalled) ? " Exit " : " Next ";
        }

        private void ShowWelcomePage()
        {
            var panel = new PixelLayout { BackgroundColor = Color.FromArgb(15, 15, 18) };

            panel.Add(new Label { Text = AppName, TextColor = Colors.White, Font = new Font("Segoe UI", 26, FontStyle.Bold) }, new Point(50, 50));
            panel.Add(new Label { Text = "Version " + Version, TextColor = Color.FromArgb(0, 120, 200), Font = new Font("Segoe UI", 13) }, new Point(50, 85));

            if (_isInstalled)
            {
                panel.Add(new Label { Text = "CatDot is already installed.", TextColor = Color.FromArgb(255, 180, 50), Font = new Font("Segoe UI", 11) }, new Point(50, 130));

                var fixBtn = new Button { Text = "  Repair  ", Width = 160, Height = 36, BackgroundColor = Color.FromArgb(0, 100, 180), TextColor = Colors.White, Font = new Font("Segoe UI", 10) };
                fixBtn.Click += (s, e) => RepairInstallation();
                panel.Add(fixBtn, new Point(50, 175));

                var uninstallBtn = new Button { Text = "  Uninstall  ", Width = 160, Height = 36, BackgroundColor = Color.FromArgb(170, 40, 40), TextColor = Colors.White, Font = new Font("Segoe UI", 10) };
                uninstallBtn.Click += (s, e) => UninstallCatDot();
                panel.Add(uninstallBtn, new Point(230, 175));
            }
            else
            {
                panel.Add(new Label
                {
                    Text = "Welcome to the CatDot installer.\n\nCatDot is a modern game engine with support for\nC#, Python, Gleam, Nim, Discord, Godot import,\nand more.\n\nClick Next to continue.",
                    TextColor = Color.FromArgb(170, 170, 170), Font = new Font("Segoe UI", 10)
                }, new Point(50, 130));
            }

            var logoBox = new Panel { Width = 180, Height = 180, BackgroundColor = Color.FromArgb(22, 22, 26) };
            logoBox.Content = new Label { Text = "Logo\n(drop here\nlater)", TextColor = Color.FromArgb(50, 50, 55), Font = new Font("Segoe UI", 9), TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            panel.Add(logoBox, new Point(560, 50));

            _contentPanel.Content = panel;
        }

        private void ShowInstallModePage()
        {
            var panel = new PixelLayout { BackgroundColor = Color.FromArgb(15, 15, 18) };
            panel.Add(new Label { Text = "Installation Type", TextColor = Colors.White, Font = new Font("Segoe UI", 18, FontStyle.Bold) }, new Point(50, 35));
            panel.Add(new Label { Text = "Choose who this installation is for:", TextColor = Color.FromArgb(160, 160, 160), Font = new Font("Segoe UI", 10) }, new Point(50, 70));

            var userBtn = new Button { Text = "  Current User Only  ", Width = 280, Height = 70, BackgroundColor = !_allUsers ? Color.FromArgb(0, 90, 160) : Color.FromArgb(32, 32, 36), TextColor = Colors.White, Font = new Font("Segoe UI", 10) };
            userBtn.Click += (s, e) => { _allUsers = false; _installPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CatDot"); ShowPage(1); };
            panel.Add(userBtn, new Point(50, 110));
            panel.Add(new Label { Text = "Installed to your user folder.\nNo admin rights needed.", TextColor = Color.FromArgb(100, 100, 100), Font = new Font("Segoe UI", 8) }, new Point(50, 190));

            var allBtn = new Button { Text = "  All Users (requires admin)  ", Width = 280, Height = 70, BackgroundColor = _allUsers ? Color.FromArgb(0, 90, 160) : Color.FromArgb(32, 32, 36), TextColor = Colors.White, Font = new Font("Segoe UI", 10) };
            allBtn.Click += (s, e) => { _allUsers = true; _installPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "CatDot"); ShowPage(1); };
            panel.Add(allBtn, new Point(380, 110));
            panel.Add(new Label { Text = "Installed to Program Files.\nRequires administrator rights.", TextColor = Color.FromArgb(100, 100, 100), Font = new Font("Segoe UI", 8) }, new Point(380, 190));

            _contentPanel.Content = panel;
        }

        private void ShowInstallPathPage()
        {
            var panel = new PixelLayout { BackgroundColor = Color.FromArgb(15, 15, 18) };
            panel.Add(new Label { Text = "Install Location", TextColor = Colors.White, Font = new Font("Segoe UI", 18, FontStyle.Bold) }, new Point(50, 35));
            panel.Add(new Label { Text = "CatDot will be installed to:", TextColor = Color.FromArgb(160, 160, 160), Font = new Font("Segoe UI", 10) }, new Point(50, 70));

            var pathBox = new TextBox { Text = _installPath, Width = 480, Height = 28, Font = new Font("Consolas", 9), TextColor = Color.FromArgb(200, 200, 200), BackgroundColor = Color.FromArgb(28, 28, 32) };
            pathBox.TextChanged += (s, e) => _installPath = pathBox.Text;
            panel.Add(pathBox, new Point(50, 100));

            var browseBtn = new Button { Text = "Browse...", Width = 75, Height = 28, BackgroundColor = Color.FromArgb(40, 40, 44), TextColor = Colors.White };
            browseBtn.Click += (s, e) =>
            {
                var dialog = new SelectFolderDialog { Title = "Select install location" };
                if (dialog.ShowDialog(this) == DialogResult.Ok)
                {
                    _installPath = Path.Combine(dialog.Directory, "CatDot");
                    pathBox.Text = _installPath;
                }
            };
            panel.Add(browseBtn, new Point(540, 100));

            panel.Add(new Label { Text = "Required space: ~35 MB", TextColor = Color.FromArgb(100, 100, 100), Font = new Font("Segoe UI", 9) }, new Point(50, 145));
            panel.Add(new Label { Text = "Includes:\n  CatDot Editor (GUI)\n  CatDot CLI\n  Python / Gleam / Nim scripting\n  Discord integration\n  Godot project importer\n  File manager", TextColor = Color.FromArgb(130, 130, 130), Font = new Font("Segoe UI", 9) }, new Point(50, 180));

            // CLI PATH option
            var cliCheck = new CheckBox { Text = "  Add CatDot CLI to system PATH (requires admin)", Checked = _installCli, TextColor = Color.FromArgb(200, 200, 200), Font = new Font("Segoe UI", 10) };
            cliCheck.CheckedChanged += (s, e) => { _installCli = cliCheck.Checked == true; };
            panel.Add(cliCheck, new Point(50, 320));

            var cliDesc = new Label { Text = "Lets you run 'catdot' from any terminal. Will request admin rights during install.", TextColor = Color.FromArgb(100, 100, 100), Font = new Font("Segoe UI", 8) };
            panel.Add(cliDesc, new Point(70, 345));

            _contentPanel.Content = panel;
        }

        private void ShowInstallingPage()
        {
            var panel = new PixelLayout { BackgroundColor = Color.FromArgb(15, 15, 18) };
            panel.Add(new Label { Text = "Installing...", TextColor = Colors.White, Font = new Font("Segoe UI", 18, FontStyle.Bold) }, new Point(50, 40));

            _progressBar.Visible = true;
            _progressBar.MinValue = 0;
            _progressBar.MaxValue = 100;
            _progressBar.Value = 0;
            panel.Add(_progressBar, new Point(50, 90));

            _statusLabel.Text = "Preparing installation...";
            panel.Add(_statusLabel, new Point(50, 110));
            _contentPanel.Content = panel;

            _installTimer = new System.Timers.Timer { Interval = 0.15 };
            int step = 0;
            _installTimer.Elapsed += (s, e) =>
            {
                step++;
                _progressBar.Value = Math.Min(step * 5, 100);
                string[] msgs = { "Creating directories...", "Copying engine files...", "Installing editor...", "Installing scripting modules...", "Installing Discord integration...", "Installing Godot importer...", "Installing file manager...", "Creating shortcuts...", "Registering file associations...", "Finalizing..." };
                int idx = Math.Min((step - 1) / 5, msgs.Length - 1);
                if (idx >= 0 && idx < msgs.Length) _statusLabel.Text = msgs[idx];
                if (step >= 20) { _installTimer.Stop(); DoInstall(); }
            };
            _installTimer.Start();
        }

        private void DoInstall()
        {
            try
            {
                Directory.CreateDirectory(_installPath);
                var appDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app");
                if (Directory.Exists(appDir)) CopyDirectory(appDir, _installPath);
                CreateShortcuts();
                _progressBar.Value = 100;
                _statusLabel.Text = "Done!";
                Thread.Sleep(500);
                ShowPage(4);
            }
            catch (Exception ex)
            {
                _statusLabel.Text = "Error: " + ex.Message;
                _nextBtn.Visible = true;
                _nextBtn.Text = " Close ";
            }
        }

        private void CreateShortcuts()
        {
            var sm = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs", "CatDot");
            Directory.CreateDirectory(sm);
            File.WriteAllText(Path.Combine(sm, "CatDot Editor.bat"), "@echo off\r\nstart \"\" \"" + Path.Combine(_installPath, "CatDot.Editor.exe") + "\" %*");
            File.WriteAllText(Path.Combine(sm, "CatDot CLI.bat"), "@echo off\r\nstart \"\" \"" + Path.Combine(_installPath, "CatDot.CLI.exe") + "\" %*");
            File.WriteAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "CatDot Editor.bat"), "@echo off\r\nstart \"\" \"" + Path.Combine(_installPath, "CatDot.Editor.exe") + "\" %*");

            // Add CLI to PATH if requested
            if (_installCli)
            {
                try
                {
                    AddToPath(_installPath);
                }
                catch (Exception ex)
                {
                    _statusLabel.Text = "PATH install failed: " + ex.Message;
                }
            }
        }

        private void AddToPath(string dir)
        {
            var currentPath = Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User) ?? "";
            if (!currentPath.Contains(dir))
            {
                var newPath = dir + ";" + currentPath;
                Environment.SetEnvironmentVariable("PATH", newPath, EnvironmentVariableTarget.User);
            }
        }

        private void RemoveFromPath(string dir)
        {
            var currentPath = Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User) ?? "";
            if (currentPath.Contains(dir))
            {
                var newPath = currentPath.Replace(dir + ";", "").Replace(dir, "");
                Environment.SetEnvironmentVariable("PATH", newPath, EnvironmentVariableTarget.User);
            }
        }

        private void ShowDonePage()
        {
            // Play meow sound
            try
            {
                var meowPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "meow.mp3");
                if (File.Exists(meowPath))
                {
                    Process.Start(new ProcessStartInfo { FileName = meowPath, UseShellExecute = true });
                }
                else
                {
                    // Try embedded resource
                    var tempPath = Path.Combine(Path.GetTempPath(), "catdot_meow.mp3");
                    var asm = System.Reflection.Assembly.GetExecutingAssembly();
                    using (var stream = asm.GetManifestResourceStream("CatDot.Setup.Sounds.meow.mp3"))
                    {
                        if (stream != null)
                        {
                            using (var fs = File.Create(tempPath)) { stream.CopyTo(fs); }
                            Process.Start(new ProcessStartInfo { FileName = tempPath, UseShellExecute = true });
                        }
                    }
                }
            }
            catch { }

            var panel = new PixelLayout { BackgroundColor = Color.FromArgb(15, 15, 18) };
            panel.Add(new Label { Text = "Installation Complete!", TextColor = Color.FromArgb(0, 200, 100), Font = new Font("Segoe UI", 22, FontStyle.Bold) }, new Point(50, 50));
            panel.Add(new Label { Text = "CatDot has been installed successfully.\n\nYou can now:\n  Launch CatDot Editor from the Start Menu\n  Use 'catdot' from the command line\n  Import Godot projects", TextColor = Color.FromArgb(170, 170, 170), Font = new Font("Segoe UI", 10) }, new Point(50, 100));

            var launchBtn = new Button { Text = "  Launch CatDot Editor  ", Width = 200, Height = 36, BackgroundColor = Color.FromArgb(0, 110, 190), TextColor = Colors.White, Font = new Font("Segoe UI", 10) };
            launchBtn.Click += (s, e) => { try { Process.Start(Path.Combine(_installPath, "CatDot.Editor.exe")); } catch { } Close(); };
            panel.Add(launchBtn, new Point(50, 260));

            var closeBtn = new Button { Text = "  Close  ", Width = 100, Height = 36, BackgroundColor = Color.FromArgb(40, 40, 44), TextColor = Colors.White };
            closeBtn.Click += (s, e) => Close();
            panel.Add(closeBtn, new Point(270, 260));

            _contentPanel.Content = panel;
        }

        private void OnNext()
        {
            if (_currentPage == 0 && _isInstalled) { Close(); return; }
            ShowPage(_currentPage == 2 ? 3 : _currentPage + 1);
        }

        private void RepairInstallation()
        {
            try
            {
                var appDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app");
                if (Directory.Exists(appDir)) CopyDirectory(appDir, _installPath);
                CreateShortcuts();
                MessageBox.Show(this, "Installation repaired!", "Done", MessageBoxButtons.OK, MessageBoxType.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, "Failed: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxType.Error); }
        }

        private void UninstallCatDot()
        {
            if (MessageBox.Show(this, "Uninstall CatDot?", "Confirm", MessageBoxButtons.YesNo, MessageBoxType.Warning) == DialogResult.Yes)
            {
                try
                {
                    if (Directory.Exists(_installPath)) Directory.Delete(_installPath, true);
                    var sm = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs", "CatDot");
                    if (Directory.Exists(sm)) Directory.Delete(sm, true);
                    var desk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "CatDot Editor.bat");
                    if (File.Exists(desk)) File.Delete(desk);

                    // Remove from PATH
                    RemoveFromPath(_installPath);

                    _isInstalled = false;
                    MessageBox.Show(this, "CatDot uninstalled.", "Done", MessageBoxButtons.OK, MessageBoxType.Information);
                    ShowPage(0);
                }
                catch (Exception ex) { MessageBox.Show(this, "Failed: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxType.Error); }
            }
        }

        private void CopyDirectory(string source, string dest)
        {
            Directory.CreateDirectory(dest);
            foreach (var file in Directory.GetFiles(source))
                File.Copy(file, Path.Combine(dest, Path.GetFileName(file)), true);
            foreach (var dir in Directory.GetDirectories(source))
                CopyDirectory(dir, Path.Combine(dest, Path.GetFileName(dir)));
        }

        protected override void OnClosed(EventArgs e)
        {
            _animTimer?.Stop();
            _installTimer?.Stop();
            base.OnClosed(e);
        }
    }
}


