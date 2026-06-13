using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace CatDot.Installer
{
    public enum DependencyStatus
    {
        Installed,
        NotInstalled,
        Outdated,
        Error
    }

    public class Dependency
    {
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public string Version { get; set; } = "";
        public string RequiredVersion { get; set; } = "";
        public DependencyStatus Status { get; set; } = DependencyStatus.NotInstalled;
        public bool Required { get; set; } = true;
        public string InstallerUrl { get; set; } = "";
        public string InstallerArgs { get; set; } = "";
        public bool Downloaded { get; set; }
        public string LocalInstallerPath { get; set; } = "";
    }

    public class DependencyChecker
    {
        private static DependencyChecker _instance;
        public static DependencyChecker Instance
        {
            get
            {
                if (_instance == null) _instance = new DependencyChecker();
                return _instance;
            }
        }

        private readonly Dependency[] _dependencies;

        public DependencyChecker()
        {
            _dependencies = new[]
            {
                new Dependency
                {
                    Name = "DotNetSDK",
                    Description = ".NET Core 3.1 SDK",
                    RequiredVersion = "3.1",
                    Required = true,
                    InstallerUrl = "https://download.visualstudio.microsoft.com/download/pr/dotnet-core-3.1/dotnet-sdk-3.1.416-win-x64.exe",
                    InstallerArgs = "/install /quiet /norestart"
                },
                new Dependency
                {
                    Name = "VCRedist",
                    Description = "Visual C++ Redistributable 2019",
                    RequiredVersion = "14.28",
                    Required = true,
                    InstallerUrl = "https://aka.ms/vs/16/release/vc_redist.x64.exe",
                    InstallerArgs = "/install /quiet /norestart"
                },
                new Dependency
                {
                    Name = "DirectX",
                    Description = "DirectX Runtime",
                    RequiredVersion = "11.0",
                    Required = false,
                    InstallerUrl = "https://download.microsoft.com/download/1/7/1/1718CCC4-64D4-4304-B2F3-1F5793C683FE/directx_Jun2010_redist.exe",
                    InstallerArgs = "/Q"
                },
                new Dependency
                {
                    Name = "Python",
                    Description = "Python 3.x (optional - for Python scripting)",
                    RequiredVersion = "3.6",
                    Required = false,
                    InstallerUrl = "https://www.python.org/ftp/python/3.11.5/python-3.11.5-amd64.exe",
                    InstallerArgs = "/quiet InstallAllUsers=1 PrependPath=1"
                }
            };
        }

        public Dependency[] GetAllDependencies()
        {
            return _dependencies;
        }

        public bool CheckAllDependencies()
        {
            bool allRequired = true;

            foreach (var dep in _dependencies)
            {
                CheckDependency(dep);
                if (dep.Required && dep.Status != DependencyStatus.Installed)
                {
                    allRequired = false;
                }
            }

            return allRequired;
        }

        public void CheckDependency(Dependency dep)
        {
            try
            {
                switch (dep.Name)
                {
                    case "DotNetSDK":
                        CheckDotNetSDK(dep);
                        break;
                    case "VCRedist":
                        CheckVCRedist(dep);
                        break;
                    case "DirectX":
                        CheckDirectX(dep);
                        break;
                    case "Python":
                        CheckPython(dep);
                        break;
                    default:
                        dep.Status = DependencyStatus.Error;
                        break;
                }
            }
            catch (Exception)
            {
                dep.Status = DependencyStatus.Error;
            }
        }

        private void CheckDotNetSDK(Dependency dep)
        {
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "dotnet",
                        Arguments = "--list-sdks",
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                var output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();

                var versionRegex = new Regex(@"(\d+\.\d+\.\d+)");
                var versions = versionRegex.Matches(output)
                    .Cast<Match>()
                    .Select(m => Version.Parse(m.Groups[1].Value))
                    .ToList();

                if (versions.Count > 0)
                {
                    var latest = versions.Max();
                    var required = Version.Parse(dep.RequiredVersion + ".0");

                    if (latest >= required)
                    {
                        dep.Version = latest.ToString();
                        dep.Status = DependencyStatus.Installed;
                    }
                    else
                    {
                        dep.Version = latest.ToString();
                        dep.Status = DependencyStatus.Outdated;
                    }
                }
                else
                {
                    dep.Status = DependencyStatus.NotInstalled;
                }
            }
            catch
            {
                dep.Status = DependencyStatus.NotInstalled;
            }
        }

        private void CheckVCRedist(Dependency dep)
        {
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "wmic",
                        Arguments = "product where \"name like '%Visual C++ 2019%'\" get version",
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                var output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();

                var versionRegex = new Regex(@"(\d+\.\d+\.\d+)");
                var match = versionRegex.Match(output);

                if (match.Success)
                {
                    dep.Version = match.Groups[1].Value;
                    dep.Status = DependencyStatus.Installed;
                }
                else
                {
                    dep.Status = DependencyStatus.NotInstalled;
                }
            }
            catch
            {
                dep.Status = DependencyStatus.NotInstalled;
            }
        }

        private void CheckDirectX(Dependency dep)
        {
            try
            {
                var d3dPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.System),
                    "d3d11.dll");

                if (File.Exists(d3dPath))
                {
                    var version = FileVersionInfo.GetVersionInfo(d3dPath);
                    dep.Version = version.FileVersion;
                    dep.Status = DependencyStatus.Installed;
                }
                else
                {
                    dep.Status = DependencyStatus.NotInstalled;
                }
            }
            catch
            {
                dep.Status = DependencyStatus.NotInstalled;
            }
        }

        private void CheckPython(Dependency dep)
        {
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "python",
                        Arguments = "--version",
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                var output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();

                var versionRegex = new Regex(@"Python (\d+\.\d+\.\d+)");
                var match = versionRegex.Match(output);

                if (match.Success)
                {
                    dep.Version = match.Groups[1].Value;
                    dep.Status = DependencyStatus.Installed;
                }
                else
                {
                    dep.Status = DependencyStatus.NotInstalled;
                }
            }
            catch
            {
                dep.Status = DependencyStatus.NotInstalled;
            }
        }

        public bool InstallDependency(Dependency dep)
        {
            if (string.IsNullOrEmpty(dep.InstallerUrl))
                return false;

            try
            {
                Console.WriteLine("  Downloading {0}...", dep.Name);

                var tempPath = Path.Combine(Path.GetTempPath(), "catdot_installer_" + dep.Name + ".exe");
                using (var client = new WebClient())
                {
                    client.DownloadFile(dep.InstallerUrl, tempPath);
                }

                Console.WriteLine("  Installing {0}...", dep.Name);

                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = tempPath,
                        Arguments = dep.InstallerArgs,
                        UseShellExecute = true,
                        Verb = "runas"
                    }
                };

                process.Start();
                process.WaitForExit();

                // Cleanup
                try { File.Delete(tempPath); } catch { }

                // Re-check
                CheckDependency(dep);
                return dep.Status == DependencyStatus.Installed;
            }
            catch (Exception ex)
            {
                Console.WriteLine("  Failed to install {0}: {1}", dep.Name, ex.Message);
                return false;
            }
        }
    }

    class Program
    {
        static int Main(string[] args)
        {
            Console.WriteLine("===========================================");
            Console.WriteLine("       CatDot Engine - Installer");
            Console.WriteLine("===========================================");
            Console.WriteLine();
            Console.WriteLine("Checking dependencies...");
            Console.WriteLine();

            var checker = DependencyChecker.Instance;
            var allMet = checker.CheckAllDependencies();
            var deps = checker.GetAllDependencies();

            // Display results
            foreach (var dep in deps)
            {
                string status;
                switch (dep.Status)
                {
                    case DependencyStatus.Installed:
                        status = "[OK]";
                        break;
                    case DependencyStatus.Outdated:
                        status = "[OUTDATED]";
                        break;
                    case DependencyStatus.NotInstalled:
                        status = "[MISSING]";
                        break;
                    default:
                        status = "[ERROR]";
                        break;
                }

                var versionInfo = string.IsNullOrEmpty(dep.Version) ? "" : " v" + dep.Version;
                var requiredTag = dep.Required ? " (Required)" : " (Optional)";
                Console.WriteLine("  {0} {1}{2}{3}", status, dep.Description, versionInfo, requiredTag);
            }

            Console.WriteLine();

            // Handle missing required dependencies
            var missingRequired = deps.Where(d => d.Required && d.Status != DependencyStatus.Installed).ToArray();
            var missingOptional = deps.Where(d => !d.Required && d.Status != DependencyStatus.Installed).ToArray();

            if (missingRequired.Length > 0)
            {
                Console.WriteLine("ERROR: Missing required dependencies:");
                foreach (var dep in missingRequired)
                {
                    Console.WriteLine("  - {0}", dep.Description);
                }
                Console.WriteLine();
                Console.Write("Do you want to install missing required dependencies? (Y/N): ");

                var response = Console.ReadLine()?.Trim().ToUpper();
                if (response == "Y" || response == "YES")
                {
                    foreach (var dep in missingRequired)
                    {
                        Console.WriteLine();
                        Console.WriteLine("Installing {0}...", dep.Description);
                        if (!checker.InstallDependency(dep))
                        {
                            Console.WriteLine();
                            Console.WriteLine("FATAL: Failed to install {0}", dep.Description);
                            Console.WriteLine("Installation cancelled.");
                            return 1;
                        }
                        Console.WriteLine("  {0} installed successfully!", dep.Description);
                    }

                    // Re-check after installs
                    Console.WriteLine();
                    Console.WriteLine("Verifying installations...");
                    checker.CheckAllDependencies();
                }
                else
                {
                    Console.WriteLine();
                    Console.WriteLine("Installation cancelled by user.");
                    Console.WriteLine("Required dependencies must be installed to continue.");
                    return 1;
                }
            }

            // Handle optional dependencies
            if (missingOptional.Length > 0)
            {
                Console.WriteLine();
                Console.WriteLine("Optional dependencies not found:");
                foreach (var dep in missingOptional)
                {
                    Console.WriteLine("  - {0}", dep.Description);
                }
                Console.WriteLine();
                Console.Write("Do you want to install optional dependencies? (Y/N): ");

                var response = Console.ReadLine()?.Trim().ToUpper();
                if (response == "Y" || response == "YES")
                {
                    foreach (var dep in missingOptional)
                    {
                        Console.WriteLine();
                        Console.Write("Install {0}? (Y/N): ", dep.Description);
                        var install = Console.ReadLine()?.Trim().ToUpper();
                        if (install == "Y" || install == "YES")
                        {
                            Console.WriteLine("Installing {0}...", dep.Description);
                            checker.InstallDependency(dep);
                        }
                    }
                }
            }

            // Final verification
            Console.WriteLine();
            Console.WriteLine("Final dependency check...");
            var finalCheck = checker.CheckAllDependencies();
            var finalMissing = deps.Where(d => d.Required && d.Status != DependencyStatus.Installed).ToArray();

            if (finalMissing.Length > 0)
            {
                Console.WriteLine();
                Console.WriteLine("ERROR: Some required dependencies are still missing:");
                foreach (var dep in finalMissing)
                {
                    Console.WriteLine("  - {0} [{1}]", dep.Description, dep.Status);
                }
                Console.WriteLine();
                Console.WriteLine("Cannot proceed with installation.");
                Console.WriteLine("Please install the missing dependencies manually and try again.");
                return 1;
            }

            Console.WriteLine();
            Console.WriteLine("All dependencies satisfied!");
            Console.WriteLine();
            Console.WriteLine("Proceeding with CatDot installation...");
            Console.WriteLine();

            // Launch MSI installer
            var msiPath = FindMSI();
            if (string.IsNullOrEmpty(msiPath))
            {
                Console.WriteLine("ERROR: CatDot installer not found.");
                Console.WriteLine("Please ensure the installer files are in the same directory.");
                return 1;
            }

            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "msiexec",
                        Arguments = "/i \"" + msiPath + "\"",
                        UseShellExecute = true
                    }
                };

                process.Start();
                Console.WriteLine("Installer launched. Follow the setup wizard to complete installation.");
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("ERROR: Failed to launch installer: {0}", ex.Message);
                return 1;
            }
        }

        static string FindMSI()
        {
            // Check current directory
            var exeDir = AppContext.BaseDirectory;
            var msiFiles = Directory.GetFiles(exeDir, "CatDot-*.msi");
            if (msiFiles.Length > 0)
                return msiFiles[0];

            // Check parent directory
            var parentDir = Directory.GetParent(exeDir)?.FullName;
            if (!string.IsNullOrEmpty(parentDir))
            {
                msiFiles = Directory.GetFiles(parentDir, "CatDot-*.msi");
                if (msiFiles.Length > 0)
                    return msiFiles[0];
            }

            // Check for any MSI in current directory
            var currentDir = Directory.GetCurrentDirectory();
            msiFiles = Directory.GetFiles(currentDir, "CatDot-*.msi");
            if (msiFiles.Length > 0)
                return msiFiles[0];

            return null;
        }
    }
}
