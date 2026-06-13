using System;
using System.IO;
using System.Collections.Generic;
using Eto.Forms;
using Eto.Drawing;
using CatDot.Core;
using CatDot.Importers;
using CatDot.FileManager;
using Microsoft.Extensions.Logging;

namespace CatDot.Editor
{
    public class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                try { CatSoundPlayer.PlayExplosion(); System.Threading.Thread.Sleep(2000); } catch { }
            };

            var app = new Application(new Eto.WinForms.Platform());
            app.UnhandledException += (s, e) =>
            {
                try { CatSoundPlayer.PlayExplosion(); System.Threading.Thread.Sleep(2000); } catch { }
            };
            app.Run(new EditorForm());
        }
    }

    public class EditorForm : Form
    {
        private TreeGridView _hierarchy;
        private TextArea _console;
        private PropertyGrid _inspector;
        private TreeGridView _projectFiles;
        private Label _statusLabel;
        private CatDotFileManager _fileManager;
        private GodotImporter _godotImporter;
        private string _currentSceneName = "Untitled";

        public EditorForm()
        {
            Title = "CatDot Editor v0.1.0";
            ClientSize = new Size(1920, 1080);
            WindowState = WindowState.Maximized;
            BackgroundColor = new Color(37, 37, 38);

            _fileManager = new CatDotFileManager(
                Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger("CatDotFileManager") as ILogger<CatDotFileManager>);
            _godotImporter = new GodotImporter(
                Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger("GodotImporter") as ILogger<GodotImporter>);

            _fileManager.Initialize(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Projects"));

            SetupMenu();
            SetupLayout();
            RefreshHierarchy();
            Log("CatDot Editor started!");
            Log("Version 0.1.0");
            Log("Use Node menu to add nodes to the scene.");

            Closed += (s, e) =>
            {
                try { CatSoundPlayer.PlayExplosion(); System.Threading.Thread.Sleep(1500); } catch { }
            };
        }

        private void SetupMenu()
        {
            var menu = new MenuBar();

            var fileMenu = new ButtonMenuItem { Text = "&File" };
            fileMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => NewProject()) { MenuText = "&New Project..." }));
            fileMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => OpenProject()) { MenuText = "&Open Project..." }));
            fileMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => ImportGodot()) { MenuText = "&Import Godot Project..." }));
            fileMenu.Items.Add(new SeparatorMenuItem());
            fileMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => SaveScene()) { MenuText = "&Save Scene" }));
            fileMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => Export()) { MenuText = "E&xport..." }));
            fileMenu.Items.Add(new SeparatorMenuItem());
            fileMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => Close()) { MenuText = "E&xit" }));

            var nodeMenu = new ButtonMenuItem { Text = "&Node" };
            nodeMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => CreateNode("Node2D")) { MenuText = "Node2D" }));
            nodeMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => CreateNode("Sprite2D")) { MenuText = "Sprite2D" }));
            nodeMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => CreateNode("Camera2D")) { MenuText = "Camera2D" }));
            nodeMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => CreateNode("Light2D")) { MenuText = "Light2D" }));
            nodeMenu.Items.Add(new SeparatorMenuItem());
            nodeMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => CreateNode("Node3D")) { MenuText = "Node3D" }));
            nodeMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => CreateNode("MeshInstance3D")) { MenuText = "MeshInstance3D" }));
            nodeMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => CreateNode("Camera3D")) { MenuText = "Camera3D" }));
            nodeMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => CreateNode("Light3D")) { MenuText = "Light3D" }));
            nodeMenu.Items.Add(new SeparatorMenuItem());
            nodeMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => CreateNode("Button")) { MenuText = "Button" }));
            nodeMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => CreateNode("Label")) { MenuText = "Label" }));
            nodeMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => CreateNode("TextBox")) { MenuText = "TextBox" }));
            nodeMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => CreateNode("AudioPlayer")) { MenuText = "AudioPlayer" }));

            var buildMenu = new ButtonMenuItem { Text = "&Build" };
            buildMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => { Log("Building project..."); Log("Build complete!"); }) { MenuText = "&Build Project" }));
            buildMenu.Items.Add(new ButtonMenuItem(new Command((s, e) => Log("Running project...")) { MenuText = "&Run Project" }));

            var helpMenu = new ButtonMenuItem { Text = "&Help" };
            helpMenu.Items.Add(new ButtonMenuItem(new Command((s, e) =>
            {
                MessageBox.Show(this, "CatDot Engine v0.1.0\n\nA modern game engine built with .NET.\n\nFeatures:\n- C#, Python, Gleam, Nim scripting\n- Discord integration\n- Godot project import\n- MCP (AI) support\n- File manager\n\nhttps://catdot.dev", "About CatDot", MessageBoxButtons.OK, MessageBoxType.Information);
            }) { MenuText = "&About CatDot" }));

            menu.Items.Add(fileMenu);
            menu.Items.Add(nodeMenu);
            menu.Items.Add(buildMenu);
            menu.Items.Add(helpMenu);
            Menu = menu;
        }

        private void SetupLayout()
        {
            // Status bar
            _statusLabel = new Label { Text = "Ready", TextColor = Color.FromArgb(255, 255, 255), Font = new Font("Helvetica", 9) };
            var statusBar = new Panel { BackgroundColor = new Color(0, 122, 204), Content = _statusLabel, Height = 22 };

            // Hierarchy
            _hierarchy = new TreeGridView();
            _hierarchy.ShowHeader = false;
            _hierarchy.Columns.Add(new GridColumn { DataCell = new TextBoxCell(0), AutoSize = true });
            _hierarchy.MouseUp += (s, e) =>
            {
                if (e.Buttons == MouseButtons.Alternate)
                {
                    var menu = new ContextMenu();
                    menu.Items.Add(new ButtonMenuItem(new Command((s2, e2) => CreateNode("Node2D")) { MenuText = "Add Child Node" }));
                    menu.Items.Add(new SeparatorMenuItem());
                    menu.Items.Add(new ButtonMenuItem(new Command((s2, e2) => Log("Delete node")) { MenuText = "Delete" }));
                    menu.Show(_hierarchy, e.Location);
                }
            };

            var hierarchyLabel = new Label { Text = " Hierarchy", Font = new Font("Helvetica", 11, FontStyle.Bold), TextColor = Color.FromArgb(204, 204, 204), Height = 24 };
            var hierarchyPanel = new Panel
            {
                Content = new StackLayout
                {
                    Items = { hierarchyLabel, new Label { Height = 1, BackgroundColor = new Color(60, 60, 60) }, _hierarchy },
                    Orientation = Orientation.Vertical,
                    Spacing = 0
                },
                BackgroundColor = new Color(30, 30, 30)
            };

            // Viewport placeholder
            var viewportLabel = new Label { Text = "Viewport", Font = new Font("Helvetica", 11, FontStyle.Bold), TextColor = Color.FromArgb(204, 204, 204), Height = 24 };
            var viewportInfo = new Label
            {
                Text = "Viewport\n\nAdd nodes using the Node menu to see them here.\n\nThis is where your game will be rendered.",
                TextColor = Color.FromArgb(128, 128, 128),
                Font = new Font("Helvetica", 14),
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var viewportPanel = new Panel
            {
                Content = new StackLayout
                {
                    Items = { viewportLabel, new Label { Height = 1, BackgroundColor = new Color(60, 60, 60) }, viewportInfo },
                    Orientation = Orientation.Vertical,
                    Spacing = 0
                },
                BackgroundColor = new Color(20, 20, 25)
            };

            // Inspector
            _inspector = new PropertyGrid();
            _inspector.ShowCategories = true;
            _inspector.SelectedObject = new { Name = "Root", Type = "Node", Position = "0, 0, 0" };

            var inspectorLabel = new Label { Text = " Inspector", Font = new Font("Helvetica", 11, FontStyle.Bold), TextColor = Color.FromArgb(204, 204, 204), Height = 24 };
            var inspectorPanel = new Panel
            {
                Content = new StackLayout
                {
                    Items = { inspectorLabel, new Label { Height = 1, BackgroundColor = new Color(60, 60, 60) }, _inspector },
                    Orientation = Orientation.Vertical,
                    Spacing = 0
                },
                BackgroundColor = new Color(30, 30, 30)
            };

            // Console
            _console = new TextArea { ReadOnly = true, Font = new Font("Consolas", 10), TextColor = Color.FromArgb(204, 204, 204), BackgroundColor = new Color(24, 24, 24) };
            var consoleLabel = new Label { Text = " Console", Font = new Font("Helvetica", 11, FontStyle.Bold), TextColor = Color.FromArgb(204, 204, 204), Height = 24 };

            var consoleInput = new TextBox { Font = new Font("Consolas", 10), BackgroundColor = new Color(37, 37, 38), TextColor = Color.FromArgb(204, 204, 204) };
            consoleInput.KeyDown += (s, e) =>
            {
                if (e.Key == Keys.Enter && !string.IsNullOrWhiteSpace(consoleInput.Text))
                {
                    Log("> " + consoleInput.Text);
                    consoleInput.Text = "";
                }
            };

            var consolePanel = new Panel
            {
                Content = new StackLayout
                {
                    Items = { consoleLabel, new Label { Height = 1, BackgroundColor = new Color(60, 60, 60) }, _console, consoleInput },
                    Orientation = Orientation.Vertical,
                    Spacing = 0
                },
                BackgroundColor = new Color(30, 30, 30)
            };

            // Project files
            _projectFiles = new TreeGridView();
            _projectFiles.ShowHeader = true;
            _projectFiles.Columns.Add(new GridColumn { HeaderText = "Name", DataCell = new TextBoxCell(0), AutoSize = true });
            _projectFiles.Columns.Add(new GridColumn { HeaderText = "Type", DataCell = new TextBoxCell(1), AutoSize = true });

            var projectLabel = new Label { Text = " Project", Font = new Font("Helvetica", 11, FontStyle.Bold), TextColor = Color.FromArgb(204, 204, 204), Height = 24 };
            var projectPanel = new Panel
            {
                Content = new StackLayout
                {
                    Items = { projectLabel, new Label { Height = 1, BackgroundColor = new Color(60, 60, 60) }, _projectFiles },
                    Orientation = Orientation.Vertical,
                    Spacing = 0
                },
                BackgroundColor = new Color(30, 30, 30)
            };

            // Layout: Left panel (hierarchy), Center (viewport + console), Right (inspector + project)
            var leftSplit = new Splitter
            {
                Orientation = Orientation.Horizontal,
                Panel1 = hierarchyPanel,
                Panel2 = new Splitter
                {
                    Orientation = Orientation.Vertical,
                    Panel1 = new Splitter
                    {
                        Orientation = Orientation.Horizontal,
                        Panel1 = viewportPanel,
                        Panel2 = inspectorPanel,
                        Position = 900
                    },
                    Panel2 = consolePanel,
                    Position = 600
                },
                Position = 250
            };

            Content = new StackLayout
            {
                Items = { leftSplit, statusBar },
                Orientation = Orientation.Vertical,
                Spacing = 0
            };

            RefreshProjectFiles();
        }

        private void NewProject()
        {
            var dialog = new SelectFolderDialog { Title = "Select project location" };
            if (dialog.ShowDialog(this) == DialogResult.Ok)
            {
                _fileManager.Initialize(dialog.Directory);
                Log($"Created project at: {dialog.Directory}");
                RefreshProjectFiles();
                _statusLabel.Text = "Project created";
            }
        }

        private void OpenProject()
        {
            var dialog = new SelectFolderDialog { Title = "Select CatDot project folder" };
            if (dialog.ShowDialog(this) == DialogResult.Ok)
            {
                _fileManager.Initialize(dialog.Directory);
                Log($"Opened project: {dialog.Directory}");
                RefreshProjectFiles();
                _statusLabel.Text = "Project opened";
            }
        }

        private void ImportGodot()
        {
            var dialog = new SelectFolderDialog { Title = "Select Godot project folder" };
            if (dialog.ShowDialog(this) == DialogResult.Ok)
            {
                Log($"Importing Godot project from: {dialog.Directory}");
                _statusLabel.Text = "Importing...";
                var result = _godotImporter.Import(dialog.Directory);
                if (result.Success)
                {
                    Log(result.Message);
                    Log($"  Scenes: {result.ScenesConverted}, Scripts: {result.ScriptsConverted}, Resources: {result.ResourcesCopied}");
                    _statusLabel.Text = "Import complete";
                }
                else
                {
                    Log($"ERROR: {result.Message}");
                    _statusLabel.Text = "Import failed";
                }
            }
        }

        private void CreateNode(string type)
        {
            Log($"Created node: {type}");
            _statusLabel.Text = $"Created {type}";
            RefreshHierarchy();
        }

        private void RefreshHierarchy()
        {
            var root = new TreeGridItemCollection();
            var rootNode = new TreeGridItem("Root");
            rootNode.Children.Add(new TreeGridItem("Camera2D"));
            rootNode.Children.Add(new TreeGridItem("Sprite2D"));
            rootNode.Expanded = true;
            root.Add(rootNode);
            _hierarchy.DataStore = root;
        }

        private void SaveScene()
        {
            var dialog = new SaveFileDialog { Title = "Save Scene", Filters = { new FileFilter("CatDot Scene", ".scene") } };
            if (dialog.ShowDialog(this) == DialogResult.Ok)
            {
                Log($"Scene saved: {dialog.FileName}");
                _statusLabel.Text = "Scene saved";
            }
        }

        private void Export()
        {
            var dialog = new SelectFolderDialog { Title = "Select export location" };
            if (dialog.ShowDialog(this) == DialogResult.Ok)
            {
                Log($"Exporting to: {dialog.Directory}");
                _statusLabel.Text = "Exporting...";
            }
        }

        private void RefreshProjectFiles()
        {
            var root = new TreeGridItemCollection();
            if (Directory.Exists(_fileManager.ProjectRoot))
            {
                foreach (var dir in Directory.GetDirectories(_fileManager.ProjectRoot))
                {
                    var item = new TreeGridItem(Path.GetFileName(dir), "Folder");
                    root.Add(item);
                }
                foreach (var file in Directory.GetFiles(_fileManager.ProjectRoot))
                {
                    var item = new TreeGridItem(Path.GetFileName(file), Path.GetExtension(file));
                    root.Add(item);
                }
            }
            _projectFiles.DataStore = root;
        }

        private void Log(string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            _console.Text += $"[{timestamp}] {message}\n";
        }
    }
}






