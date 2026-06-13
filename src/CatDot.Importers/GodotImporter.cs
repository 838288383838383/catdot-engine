using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace CatDot.Importers
{
    public class GodotProject
    {
        public string Name { get; set; } = "";
        public string ProjectPath { get; set; } = "";
        public string Version { get; set; } = "";
        public bool IsMainFeature { get; set; }
        public Dictionary<string, string> Settings { get; set; } = new Dictionary<string, string>();
        public List<string> EnabledPlugins { get; set; } = new List<string>();
        public List<GodotScene> Scenes { get; set; } = new List<GodotScene>();
        public List<GodotScript> Scripts { get; set; } = new List<GodotScript>();
        public List<GodotResource> Resources { get; set; } = new List<GodotResource>();
    }

    public class GodotScene
    {
        public string Name { get; set; } = "";
        public string Path { get; set; } = "";
        public string Format { get; set; } = "";
        public List<GodotNode> Nodes { get; set; } = new List<GodotNode>();
        public GodotNode RootNode { get; set; }
    }

    public class GodotNode
    {
        public string Name { get; set; } = "";
        public string Type { get; set; } = "";
        public string Parent { get; set; }
        public int Index { get; set; }
        public Dictionary<string, string> Properties { get; set; } = new Dictionary<string, string>();
        public List<GodotNode> Children { get; set; } = new List<GodotNode>();
    }

    public class GodotScript
    {
        public string Name { get; set; } = "";
        public string Path { get; set; } = "";
        public string Language { get; set; } = "";
        public string Source { get; set; } = "";
        public List<string> Extends { get; set; } = new List<string>();
        public List<GodotFunction> Functions { get; set; } = new List<GodotFunction>();
        public List<string> Signals { get; set; } = new List<string>();
        public Dictionary<string, string> Variables { get; set; } = new Dictionary<string, string>();
    }

    public class GodotFunction
    {
        public string Name { get; set; } = "";
        public string ReturnType { get; set; } = "";
        public List<string> Parameters { get; set; } = new List<string>();
        public string Body { get; set; } = "";
        public bool IsVirtual { get; set; }
    }

    public class GodotResource
    {
        public string Name { get; set; } = "";
        public string Path { get; set; } = "";
        public string Type { get; set; } = "";
        public Dictionary<string, string> Properties { get; set; } = new Dictionary<string, string>();
    }

    public class GodotImportResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public GodotProject Project { get; set; }
        public List<string> Warnings { get; set; } = new List<string>();
        public List<string> Errors { get; set; } = new List<string>();
        public int ScenesConverted { get; set; }
        public int ScriptsConverted { get; set; }
        public int ResourcesCopied { get; set; }
    }

    public class GodotImporter
    {
        private readonly ILogger<GodotImporter> _logger;

        public GodotImporter(ILogger<GodotImporter> logger)
        {
            _logger = logger;
        }

        public GodotImportResult Import(string godotProjectPath)
        {
            var result = new GodotImportResult();

            try
            {
                if (!Directory.Exists(godotProjectPath))
                {
                    result.Success = false;
                    result.Message = "Directory not found: " + godotProjectPath;
                    return result;
                }

                var projectFile = Path.Combine(godotProjectPath, "project.godot");
                if (!File.Exists(projectFile))
                {
                    result.Success = false;
                    result.Message = "Not a valid Godot project: project.godot not found";
                    return result;
                }

                _logger.LogInformation("Importing Godot project from: {Path}", godotProjectPath);

                var project = ParseProjectFile(projectFile, godotProjectPath);
                project.ProjectPath = godotProjectPath;

                // Import scenes
                var sceneFiles = Directory.GetFiles(godotProjectPath, "*.tscn", SearchOption.AllDirectories);
                foreach (var sceneFile in sceneFiles)
                {
                    try
                    {
                        var scene = ParseSceneFile(sceneFile);
                        if (scene != null)
                        {
                            project.Scenes.Add(scene);
                            result.ScenesConverted++;
                        }
                    }
                    catch (Exception ex)
                    {
                        result.Warnings.Add("Failed to parse scene: " + sceneFile + " - " + ex.Message);
                    }
                }

                // Import scripts
                var scriptExtensions = new[] { "*.gd", "*.cs", "*.gdshader" };
                foreach (var ext in scriptExtensions)
                {
                    var scriptFiles = Directory.GetFiles(godotProjectPath, ext, SearchOption.AllDirectories);
                    foreach (var scriptFile in scriptFiles)
                    {
                        try
                        {
                            var script = ParseScriptFile(scriptFile);
                            if (script != null)
                            {
                                project.Scripts.Add(script);
                                result.ScriptsConverted++;
                            }
                        }
                        catch (Exception ex)
                        {
                            result.Warnings.Add("Failed to parse script: " + scriptFile + " - " + ex.Message);
                        }
                    }
                }

                // Import resources
                var resourceExtensions = new[] { "*.tres", "*.png", "*.jpg", "*.wav", "*.ogg", "*.mp3", "*.obj", "*.glb", "*.gltf" };
                foreach (var ext in resourceExtensions)
                {
                    var resourceFiles = Directory.GetFiles(godotProjectPath, ext, SearchOption.AllDirectories);
                    foreach (var resourceFile in resourceFiles)
                    {
                        var resource = new GodotResource
                        {
                            Name = Path.GetFileNameWithoutExtension(resourceFile),
                            Path = resourceFile,
                            Type = ext.TrimStart('*')
                        };
                        project.Resources.Add(resource);
                        result.ResourcesCopied++;
                    }
                }

                result.Project = project;
                result.Success = true;
                result.Message = string.Format("Successfully imported Godot project: {0} ({1} scenes, {2} scripts, {3} resources)",
                    project.Name, result.ScenesConverted, result.ScriptsConverted, result.ResourcesCopied);

                _logger.LogInformation(result.Message);
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Import failed: " + ex.Message;
                result.Errors.Add(ex.ToString());
                _logger.LogError(ex, "Failed to import Godot project");
                return result;
            }
        }

        private GodotProject ParseProjectFile(string projectFile, string projectPath)
        {
            var project = new GodotProject { ProjectPath = projectPath };
            var lines = File.ReadAllLines(projectFile);

            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith(";") || trimmed.StartsWith("["))
                    continue;

                var eqIndex = trimmed.IndexOf('=');
                if (eqIndex > 0)
                {
                    var key = trimmed.Substring(0, eqIndex).Trim();
                    var value = trimmed.Substring(eqIndex + 1).Trim().Trim('"');

                    project.Settings[key] = value;

                    if (key == "config/name")
                        project.Name = value;
                    else if (key == "config/features")
                        project.Version = value;
                }
            }

            return project;
        }

        private GodotScene ParseSceneFile(string sceneFile)
        {
            var scene = new GodotScene
            {
                Path = sceneFile,
                Name = Path.GetFileNameWithoutExtension(sceneFile)
            };

            var lines = File.ReadAllLines(sceneFile);
            GodotNode currentNode = null;

            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed))
                    continue;

                // Parse header
                if (trimmed.StartsWith("[gd_scene"))
                {
                    var formatMatch = Regex.Match(trimmed, @"format=(\d+)");
                    if (formatMatch.Success)
                        scene.Format = formatMatch.Groups[1].Value;
                    continue;
                }

                // Parse ext_resource
                if (trimmed.StartsWith("[ext_resource"))
                    continue;

                // Parse sub_resource
                if (trimmed.StartsWith("[sub_resource"))
                    continue;

                // Parse node
                if (trimmed.StartsWith("[node"))
                {
                    var nameMatch = Regex.Match(trimmed, @"name=""([^""]+)""");
                    var typeMatch = Regex.Match(trimmed, @"type=""([^""]+)""");
                    var parentMatch = Regex.Match(trimmed, @"parent=""([^""]+)""");

                    currentNode = new GodotNode
                    {
                        Name = nameMatch.Success ? nameMatch.Groups[1].Value : "Unknown",
                        Type = typeMatch.Success ? typeMatch.Groups[1].Value : "Node",
                        Parent = parentMatch.Success ? parentMatch.Groups[1].Value : null
                    };

                    if (currentNode.Parent == null)
                        scene.RootNode = currentNode;

                    scene.Nodes.Add(currentNode);
                    continue;
                }

                // Parse node properties
                if (currentNode != null && trimmed.Contains("="))
                {
                    var eqIndex = trimmed.IndexOf('=');
                    if (eqIndex > 0)
                    {
                        var key = trimmed.Substring(0, eqIndex).Trim();
                        var value = trimmed.Substring(eqIndex + 1).Trim();
                        currentNode.Properties[key] = value;
                    }
                }
            }

            // Build node tree
            foreach (var node in scene.Nodes)
            {
                if (node.Parent != null)
                {
                    var parent = scene.Nodes.FirstOrDefault(n => n.Name == node.Parent);
                    if (parent != null)
                        parent.Children.Add(node);
                }
            }

            return scene;
        }

        private GodotScript ParseScriptFile(string scriptFile)
        {
            var script = new GodotScript
            {
                Path = scriptFile,
                Name = Path.GetFileNameWithoutExtension(scriptFile)
            };

            var extension = Path.GetExtension(scriptFile).ToLower();
            if (extension == ".gd") script.Language = "GDScript";
            else if (extension == ".cs") script.Language = "C#";
            else if (extension == ".gdshader") script.Language = "Shader";
            else script.Language = "Unknown";

            if (extension == ".gd" || extension == ".cs")
            {
                var source = File.ReadAllText(scriptFile);
                script.Source = source;

                // Parse extends
                var extendsMatch = Regex.Match(source, @"extends\s+(\w+)");
                if (extendsMatch.Success)
                    script.Extends.Add(extendsMatch.Groups[1].Value);

                // Parse signals
                var signalMatches = Regex.Matches(source, @"signal\s+(\w+)");
                foreach (Match match in signalMatches)
                {
                    script.Signals.Add(match.Groups[1].Value);
                }

                // Parse functions
                var funcMatches = Regex.Matches(source, @"func\s+(\w+)\s*\(([^)]*)\)\s*->\s*(\w+)?");
                foreach (Match match in funcMatches)
                {
                    script.Functions.Add(new GodotFunction
                    {
                        Name = match.Groups[1].Value,
                        Parameters = match.Groups[2].Value.Split(',').Select(p => p.Trim()).Where(p => !string.IsNullOrEmpty(p)).ToList(),
                        ReturnType = match.Groups[3].Success ? match.Groups[3].Value : "void"
                    });
                }

                // Parse variables
                var varMatches = Regex.Matches(source, @"(?:var|export)\s+(\w+)\s*(?::\s*(\w+))?\s*(?:=\s*(.+))?");
                foreach (Match match in varMatches)
                {
                    script.Variables[match.Groups[1].Value] = match.Groups[2].Success ? match.Groups[2].Value : "var";
                }
            }

            return script;
        }

        public string ConvertToCatDot(GodotImportResult importResult, string outputPath)
        {
            if (!importResult.Success || importResult.Project == null)
                return "Import failed";

            var project = importResult.Project;
            Directory.CreateDirectory(outputPath);

            // Create CatDot project file
            var projectFile = Path.Combine(outputPath, project.Name + ".catdotproj");
            File.WriteAllText(projectFile, string.Format(@"<?xml version=""1.0"" encoding=""utf-8""?>
<Project Sdk=""CatDot.Sdk/0.1.0"">
  <PropertyGroup>
    <Name>{0}</Name>
    <Version>1.0.0</Version>
    <EngineVersion>0.1.0</EngineVersion>
    <Description>Converted from Godot project: {0}</Description>
    <ConvertedFrom>Godot</ConvertedFrom>
    <OriginalPath>{1}</OriginalPath>
  </PropertyGroup>
</Project>", project.Name, project.ProjectPath));

            // Create scene files
            var scenesDir = Path.Combine(outputPath, "Scenes");
            Directory.CreateDirectory(scenesDir);

            foreach (var scene in project.Scenes)
            {
                var sceneFile = Path.Combine(scenesDir, scene.Name + ".scene");
                var sceneContent = ConvertSceneToXml(scene);
                File.WriteAllText(sceneFile, sceneContent);
            }

            // Create script files
            var scriptsDir = Path.Combine(outputPath, "Scripts");
            Directory.CreateDirectory(scriptsDir);

            foreach (var script in project.Scripts)
            {
                var scriptFile = Path.Combine(scriptsDir, script.Name + GetScriptExtension(script.Language));
                File.WriteAllText(scriptFile, script.Source);
            }

            // Copy resources
            var resourcesDir = Path.Combine(outputPath, "Resources");
            Directory.CreateDirectory(resourcesDir);

            foreach (var resource in project.Resources)
            {
                try
                {
                    var destFile = Path.Combine(resourcesDir, Path.GetFileName(resource.Path));
                    File.Copy(resource.Path, destFile, true);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("Failed to copy resource: {Path} - {Error}", resource.Path, ex.Message);
                }
            }

            return "Converted to CatDot project at: " + outputPath;
        }

        private string ConvertSceneToXml(GodotScene scene)
        {
            var lines = new List<string>
            {
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>",
                "<Scene>"
            };

            foreach (var node in scene.Nodes)
            {
                ConvertNodeToXml(node, lines, 1);
            }

            lines.Add("</Scene>");
            return string.Join(Environment.NewLine, lines);
        }

        private void ConvertNodeToXml(GodotNode node, List<string> lines, int indent)
        {
            var indentStr = new string(' ', indent * 2);
            lines.Add(string.Format("{0}<Node name=\"{1}\" type=\"{2}\">", indentStr, node.Name, node.Type));

            foreach (var prop in node.Properties)
            {
                lines.Add(string.Format("{0}  <Property name=\"{1}\" value=\"{2}\" />", indentStr, prop.Key, prop.Value));
            }

            foreach (var child in node.Children)
            {
                ConvertNodeToXml(child, lines, indent + 1);
            }

            lines.Add(string.Format("{0}</Node>", indentStr));
        }

        private string GetScriptExtension(string language)
        {
            if (language == "GDScript") return ".gd";
            if (language == "C#") return ".cs";
            if (language == "Shader") return ".shader";
            return ".txt";
        }
    }
}
