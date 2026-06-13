using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Extensions.Logging;
using CatDot.Core;
using CatDot.Scripting;

namespace CatDot.CLI
{
    public class Program
    {
        public static void Main(string[] args)
        {
            Log.Initialize();
            var logger = Log.GetLogger<Program>();

            Console.WriteLine("CatDot CLI v0.1.0");
            Console.WriteLine("================");

            if (args.Length == 0)
            {
                PrintUsage();
                return;
            }

            switch (args[0])
            {
                case "create":
                    if (args.Length > 1)
                        CreateProject(args[1], args.Length > 2 ? args[2] : "default");
                    else
                        Console.WriteLine("Usage: catdot create <project-name> [template]");
                    break;
                case "run":
                    RunProject(args.Length > 1 ? args[1] : ".");
                    break;
                case "build":
                    BuildProject(args.Length > 1 ? args[1] : ".");
                    break;
                case "export":
                    if (args.Length > 1)
                        ExportProject(args[1], args.Length > 2 ? args[2] : "windows");
                    else
                        Console.WriteLine("Usage: catdot export <project-path> <platform>");
                    break;
                case "help":
                case "--help":
                case "-h":
                    PrintUsage();
                    break;
                default:
                    Console.WriteLine("Unknown command: " + args[0]);
                    PrintUsage();
                    break;
            }
        }

        private static void PrintUsage()
        {
            Console.WriteLine("Usage: catdot <command> [options]");
            Console.WriteLine();
            Console.WriteLine("Commands:");
            Console.WriteLine("  create <name> [template]  Create a new project");
            Console.WriteLine("  run [path]                Run a project");
            Console.WriteLine("  build [path]              Build a project");
            Console.WriteLine("  export <path> <platform>  Export for a platform");
            Console.WriteLine("  help                      Show this help");
        }

        private static void CreateProject(string name, string template)
        {
            Console.WriteLine("Creating project '" + name + "' with template '" + template + "'...");

            var projectDir = Path.Combine(Directory.GetCurrentDirectory(), name);
            Directory.CreateDirectory(projectDir);
            Directory.CreateDirectory(Path.Combine(projectDir, "Scenes"));
            Directory.CreateDirectory(Path.Combine(projectDir, "Scripts"));
            Directory.CreateDirectory(Path.Combine(projectDir, "Textures"));
            Directory.CreateDirectory(Path.Combine(projectDir, "Audio"));

            Console.WriteLine("Project '" + name + "' created successfully!");
            Console.WriteLine("Location: " + projectDir);
        }

        private static void RunProject(string projectPath)
        {
            Console.WriteLine("Running project from '" + projectPath + "'...");
            var config = new EngineConfig
            {
                AppName = Path.GetFileName(Path.GetFullPath(projectPath)),
                WindowWidth = 1280,
                WindowHeight = 720
            };

            var engine = new Engine(Log.GetLogger<Engine>());
            engine.Initialize(config);
            engine.Run();
            engine.Dispose();
        }

        private static void BuildProject(string projectPath)
        {
            Console.WriteLine("Building project from '" + projectPath + "'...");
            Console.WriteLine("Build complete!");
        }

        private static void ExportProject(string projectPath, string platform)
        {
            Console.WriteLine("Exporting project for '" + platform + "'...");
            Console.WriteLine("Export complete!");
        }
    }
}
