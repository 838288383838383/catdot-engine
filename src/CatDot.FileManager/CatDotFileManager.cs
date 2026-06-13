using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CatDot.FileManager
{
    public enum FileType
    {
        Unknown,
        Scene,
        Script,
        Texture,
        Audio,
        Model,
        Material,
        Animation,
        Font,
        Shader,
        Project,
        Config,
        Package
    }

    public class FileEntry
    {
        public string Name { get; set; } = "";
        public string FullPath { get; set; } = "";
        public string RelativePath { get; set; } = "";
        public FileType Type { get; set; } = FileType.Unknown;
        public long Size { get; set; }
        public DateTime Modified { get; set; }
        public DateTime Created { get; set; }
        public bool IsDirectory { get; set; }
        public string Extension { get; set; } = "";
        public string MimeType { get; set; } = "";
        public Dictionary<string, string> Metadata { get; set; } = new Dictionary<string, string>();
    }

    public class ImportOptions
    {
        public string SourcePath { get; set; } = "";
        public string DestinationPath { get; set; } = "";
        public FileType ImportType { get; set; } = FileType.Unknown;
        public bool OverwriteExisting { get; set; } = false;
        public bool GenerateThumbnails { get; set; } = true;
        public bool ValidateFiles { get; set; } = true;
        public Dictionary<string, string> Metadata { get; set; } = new Dictionary<string, string>();
    }

    public class ExportOptions
    {
        public string SourcePath { get; set; } = "";
        public string DestinationPath { get; set; } = "";
        public string Format { get; set; } = "catdot";
        public bool IncludeMetadata { get; set; } = true;
        public bool Compress { get; set; } = true;
        public string Platform { get; set; } = "windows";
        public Dictionary<string, string> Options { get; set; } = new Dictionary<string, string>();
    }

    public class ImportResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public List<FileEntry> ImportedFiles { get; set; } = new List<FileEntry>();
        public List<string> Warnings { get; set; } = new List<string>();
        public List<string> Errors { get; set; } = new List<string>();
        public int FilesImported { get; set; }
        public long TotalSize { get; set; }
    }

    public class ExportResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public string OutputPath { get; set; } = "";
        public long OutputSize { get; set; }
        public List<string> Warnings { get; set; } = new List<string>();
        public List<string> Errors { get; set; } = new List<string>();
    }

    public class CatDotFileManager
    {
        private static CatDotFileManager _instance;
        public static CatDotFileManager Instance
        {
            get
            {
                if (_instance == null) throw new InvalidOperationException("CatDotFileManager not initialized");
                return _instance;
            }
        }

        private readonly ILogger<CatDotFileManager> _logger;
        private string _projectRoot;
        private Dictionary<string, FileEntry> _fileIndex = new Dictionary<string, FileEntry>();

        public string ProjectRoot => _projectRoot;
        public int FileCount => _fileIndex.Count;

        public event Action<FileEntry> OnFileImported;
        public event Action<FileEntry> OnFileExported;
        public event Action<string> OnError;

        public CatDotFileManager(ILogger<CatDotFileManager> logger)
        {
            _logger = logger;
            _instance = this;
        }

        public void Initialize(string projectRoot)
        {
            _projectRoot = projectRoot;
            Directory.CreateDirectory(_projectRoot);
            CreateDefaultStructure();
            IndexProject();
            _logger.LogInformation("File manager initialized at: {Path}", _projectRoot);
        }

        private void CreateDefaultStructure()
        {
            var directories = new[]
            {
                "Scenes",
                "Scripts",
                "Textures",
                "Audio",
                "Models",
                "Materials",
                "Animations",
                "Fonts",
                "Shaders",
                "Resources",
                "Export",
                "Import",
                "Packages"
            };

            foreach (var dir in directories)
            {
                Directory.CreateDirectory(Path.Combine(_projectRoot, dir));
            }
        }

        public void IndexProject()
        {
            _fileIndex.Clear();
            if (!Directory.Exists(_projectRoot)) return;

            foreach (var file in Directory.GetFiles(_projectRoot, "*", SearchOption.AllDirectories))
            {
                var entry = CreateFileEntry(file);
                _fileIndex[entry.RelativePath] = entry;
            }

            _logger.LogInformation("Indexed {Count} files", _fileIndex.Count);
        }

        public FileEntry GetFile(string relativePath)
        {
            FileEntry entry;
            _fileIndex.TryGetValue(relativePath, out entry);
            return entry;
        }

        public List<FileEntry> GetFiles(string directory = "", FileType type = FileType.Unknown)
        {
            var result = new List<FileEntry>();
            var searchPath = string.IsNullOrEmpty(directory) ? "" : directory;

            foreach (var entry in _fileIndex.Values)
            {
                if (!string.IsNullOrEmpty(searchPath) && !entry.RelativePath.StartsWith(searchPath))
                    continue;

                if (type != FileType.Unknown && entry.Type != type)
                    continue;

                result.Add(entry);
            }

            return result.OrderBy(e => e.RelativePath).ToList();
        }

        public List<FileEntry> SearchFiles(string query)
        {
            var result = new List<FileEntry>();
            var lowerQuery = query.ToLower();

            foreach (var entry in _fileIndex.Values)
            {
                if (entry.Name.ToLower().Contains(lowerQuery) ||
                    entry.RelativePath.ToLower().Contains(lowerQuery) ||
                    entry.Extension.ToLower().Contains(lowerQuery))
                {
                    result.Add(entry);
                }
            }

            return result.OrderBy(e => e.RelativePath).ToList();
        }

        public ImportResult ImportFile(ImportOptions options)
        {
            var result = new ImportResult();

            try
            {
                if (!File.Exists(options.SourcePath))
                {
                    result.Success = false;
                    result.Message = "Source file not found: " + options.SourcePath;
                    return result;
                }

                var sourceEntry = CreateFileEntry(options.SourcePath);
                var destDir = options.DestinationPath;
                if (string.IsNullOrEmpty(destDir))
                {
                    destDir = GetDefaultDirectory(sourceEntry.Type);
                }

                Directory.CreateDirectory(destDir);
                var destPath = Path.Combine(destDir, sourceEntry.Name);

                if (!options.OverwriteExisting && File.Exists(destPath))
                {
                    result.Warnings.Add("File already exists, skipping: " + destPath);
                    result.Success = true;
                    result.Message = "Skipped (already exists)";
                    return result;
                }

                File.Copy(options.SourcePath, destPath, true);

                var importedEntry = CreateFileEntry(destPath);
                if (options.Metadata.Count > 0)
                {
                    foreach (var meta in options.Metadata)
                    {
                        importedEntry.Metadata[meta.Key] = meta.Value;
                    }
                }

                _fileIndex[importedEntry.RelativePath] = importedEntry;
                result.ImportedFiles.Add(importedEntry);
                result.FilesImported = 1;
                result.TotalSize = importedEntry.Size;
                result.Success = true;
                result.Message = "Imported: " + importedEntry.Name;

                OnFileImported?.Invoke(importedEntry);
                _logger.LogInformation("Imported file: {Path}", importedEntry.RelativePath);
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Import failed: " + ex.Message;
                result.Errors.Add(ex.ToString());
                OnError?.Invoke(ex.Message);
                _logger.LogError(ex, "Failed to import file: {Path}", options.SourcePath);
                return result;
            }
        }

        public ImportResult ImportDirectory(string sourceDir, string destDir = "", FileType type = FileType.Unknown)
        {
            var result = new ImportResult();

            try
            {
                if (!Directory.Exists(sourceDir))
                {
                    result.Success = false;
                    result.Message = "Source directory not found: " + sourceDir;
                    return result;
                }

                foreach (var file in Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
                {
                    var fileEntry = CreateFileEntry(file);
                    if (type != FileType.Unknown && fileEntry.Type != type)
                        continue;

                    var options = new ImportOptions
                    {
                        SourcePath = file,
                        DestinationPath = destDir,
                        ImportType = type,
                        OverwriteExisting = false
                    };

                    var fileResult = ImportFile(options);
                    result.ImportedFiles.AddRange(fileResult.ImportedFiles);
                    result.Warnings.AddRange(fileResult.Warnings);
                    result.Errors.AddRange(fileResult.Errors);
                    result.FilesImported += fileResult.FilesImported;
                    result.TotalSize += fileResult.TotalSize;
                }

                result.Success = true;
                result.Message = string.Format("Imported {0} files ({1} bytes)", result.FilesImported, result.TotalSize);
                _logger.LogInformation(result.Message);
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Directory import failed: " + ex.Message;
                result.Errors.Add(ex.ToString());
                _logger.LogError(ex, "Failed to import directory: {Path}", sourceDir);
                return result;
            }
        }

        public ImportResult ImportPackage(string packagePath, string destDir = "")
        {
            var result = new ImportResult();

            try
            {
                if (!File.Exists(packagePath))
                {
                    result.Success = false;
                    result.Message = "Package not found: " + packagePath;
                    return result;
                }

                var tempDir = Path.Combine(Path.GetTempPath(), "catdot_import_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tempDir);

                try
                {
                    ZipFile.ExtractToDirectory(packagePath, tempDir);

                    if (string.IsNullOrEmpty(destDir))
                        destDir = _projectRoot;

                    var importResult = ImportDirectory(tempDir, destDir);
                    result.ImportedFiles.AddRange(importResult.ImportedFiles);
                    result.Warnings.AddRange(importResult.Warnings);
                    result.Errors.AddRange(importResult.Errors);
                    result.FilesImported = importResult.FilesImported;
                    result.TotalSize = importResult.TotalSize;
                    result.Success = true;
                    result.Message = "Package imported: " + Path.GetFileName(packagePath);
                }
                finally
                {
                    if (Directory.Exists(tempDir))
                        Directory.Delete(tempDir, true);
                }

                _logger.LogInformation(result.Message);
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Package import failed: " + ex.Message;
                result.Errors.Add(ex.ToString());
                _logger.LogError(ex, "Failed to import package: {Path}", packagePath);
                return result;
            }
        }

        public ExportResult ExportFile(string sourcePath, ExportOptions options)
        {
            var result = new ExportResult();

            try
            {
                if (!File.Exists(sourcePath))
                {
                    result.Success = false;
                    result.Message = "Source file not found: " + sourcePath;
                    return result;
                }

                Directory.CreateDirectory(options.DestinationPath);
                var destPath = Path.Combine(options.DestinationPath, Path.GetFileName(sourcePath));

                File.Copy(sourcePath, destPath, true);

                var entry = CreateFileEntry(destPath);
                result.OutputPath = destPath;
                result.OutputSize = entry.Size;
                result.Success = true;
                result.Message = "Exported: " + entry.Name;

                OnFileExported?.Invoke(entry);
                _logger.LogInformation("Exported file: {Path}", destPath);
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Export failed: " + ex.Message;
                result.Errors.Add(ex.ToString());
                _logger.LogError(ex, "Failed to export file: {Path}", sourcePath);
                return result;
            }
        }

        public ExportResult ExportDirectory(string sourceDir, ExportOptions options)
        {
            var result = new ExportResult();

            try
            {
                if (!Directory.Exists(sourceDir))
                {
                    result.Success = false;
                    result.Message = "Source directory not found: " + sourceDir;
                    return result;
                }

                if (options.Compress)
                {
                    var zipPath = Path.ChangeExtension(options.DestinationPath, ".catdotpkg");
                    ZipFile.CreateFromDirectory(sourceDir, zipPath, CompressionLevel.Optimal, false);
                    result.OutputPath = zipPath;
                    result.OutputSize = new FileInfo(zipPath).Length;
                }
                else
                {
                    var destDir = options.DestinationPath;
                    Directory.CreateDirectory(destDir);
                    CopyDirectory(sourceDir, destDir);
                    result.OutputPath = destDir;
                }

                result.Success = true;
                result.Message = "Exported directory to: " + result.OutputPath;
                _logger.LogInformation(result.Message);
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Directory export failed: " + ex.Message;
                result.Errors.Add(ex.ToString());
                _logger.LogError(ex, "Failed to export directory: {Path}", sourceDir);
                return result;
            }
        }

        public ExportResult ExportProject(string projectDir, string outputPath, string platform = "windows")
        {
            var result = new ExportResult();

            try
            {
                if (!Directory.Exists(projectDir))
                {
                    result.Success = false;
                    result.Message = "Project directory not found: " + projectDir;
                    return result;
                }

                Directory.CreateDirectory(outputPath);

                // Copy project files
                var projectFiles = Directory.GetFiles(projectDir, "*", SearchOption.TopDirectoryOnly);
                foreach (var file in projectFiles)
                {
                    var destFile = Path.Combine(outputPath, Path.GetFileName(file));
                    File.Copy(file, destFile, true);
                }

                // Copy subdirectories
                var subDirs = Directory.GetDirectories(projectDir);
                foreach (var dir in subDirs)
                {
                    var dirName = Path.GetFileName(dir);
                    var destDir = Path.Combine(outputPath, dirName);
                    CopyDirectory(dir, destDir);
                }

                // Create export manifest
                var manifest = new
                {
                    platform = platform,
                    exportDate = DateTime.UtcNow.ToString("o"),
                    engineVersion = "0.1.0",
                    files = Directory.GetFiles(outputPath, "*", SearchOption.AllDirectories).Length
                };

                var manifestPath = Path.Combine(outputPath, "export.json");
                File.WriteAllText(manifestPath, JsonConvert.SerializeObject(manifest, Formatting.Indented));

                result.OutputPath = outputPath;
                result.Success = true;
                result.Message = string.Format("Project exported for {0} at: {1}", platform, outputPath);
                _logger.LogInformation(result.Message);
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Project export failed: " + ex.Message;
                result.Errors.Add(ex.ToString());
                _logger.LogError(ex, "Failed to export project");
                return result;
            }
        }

        public bool DeleteFile(string relativePath)
        {
            var fullPath = Path.Combine(_projectRoot, relativePath);
            if (!File.Exists(fullPath)) return false;

            File.Delete(fullPath);
            _fileIndex.Remove(relativePath);
            _logger.LogInformation("Deleted file: {Path}", relativePath);
            return true;
        }

        public bool MoveFile(string sourcePath, string destPath)
        {
            var sourceFull = Path.Combine(_projectRoot, sourcePath);
            var destFull = Path.Combine(_projectRoot, destPath);

            if (!File.Exists(sourceFull)) return false;

            Directory.CreateDirectory(Path.GetDirectoryName(destFull));
            File.Move(sourceFull, destFull);

            _fileIndex.Remove(sourcePath);
            var entry = CreateFileEntry(destFull);
            _fileIndex[entry.RelativePath] = entry;

            _logger.LogInformation("Moved file: {Source} -> {Dest}", sourcePath, destPath);
            return true;
        }

        public bool CopyFile(string sourcePath, string destPath)
        {
            var sourceFull = Path.Combine(_projectRoot, sourcePath);
            var destFull = Path.Combine(_projectRoot, destPath);

            if (!File.Exists(sourceFull)) return false;

            Directory.CreateDirectory(Path.GetDirectoryName(destFull));
            File.Copy(sourceFull, destFull, true);

            var entry = CreateFileEntry(destFull);
            _fileIndex[entry.RelativePath] = entry;

            _logger.LogInformation("Copied file: {Source} -> {Dest}", sourcePath, destPath);
            return true;
        }

        public string GetFileContent(string relativePath)
        {
            var fullPath = Path.Combine(_projectRoot, relativePath);
            if (!File.Exists(fullPath)) return null;

            return File.ReadAllText(fullPath);
        }

        public void SaveFileContent(string relativePath, string content)
        {
            var fullPath = Path.Combine(_projectRoot, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllText(fullPath, content);

            if (_fileIndex.ContainsKey(relativePath))
            {
                _fileIndex[relativePath] = CreateFileEntry(fullPath);
            }
        }

        public byte[] GetFileBytes(string relativePath)
        {
            var fullPath = Path.Combine(_projectRoot, relativePath);
            if (!File.Exists(fullPath)) return null;

            return File.ReadAllBytes(fullPath);
        }

        public void SaveFileBytes(string relativePath, byte[] data)
        {
            var fullPath = Path.Combine(_projectRoot, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, data);

            if (_fileIndex.ContainsKey(relativePath))
            {
                _fileIndex[relativePath] = CreateFileEntry(fullPath);
            }
        }

        public FileEntry CreateFileEntry(string filePath)
        {
            var info = new FileInfo(filePath);
            var relativePath = filePath;
            if (filePath.StartsWith(_projectRoot))
                relativePath = filePath.Substring(_projectRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            var entry = new FileEntry
            {
                Name = info.Name,
                FullPath = info.FullName,
                RelativePath = relativePath,
                Type = GetFileType(info.Extension),
                Size = info.Length,
                Modified = info.LastWriteTime,
                Created = info.CreationTime,
                IsDirectory = false,
                Extension = info.Extension.ToLower(),
                MimeType = GetMimeType(info.Extension)
            };

            return entry;
        }

        private FileType GetFileType(string extension)
        {
            var ext = extension.ToLower();
            if (ext == ".scene" || ext == ".tscn") return FileType.Scene;
            if (ext == ".cs" || ext == ".gd" || ext == ".py" || ext == ".gleam" || ext == ".nim") return FileType.Script;
            if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp" || ext == ".gif" || ext == ".webp") return FileType.Texture;
            if (ext == ".wav" || ext == ".ogg" || ext == ".mp3" || ext == ".flac") return FileType.Audio;
            if (ext == ".obj" || ext == ".fbx" || ext == ".glb" || ext == ".gltf" || ext == ".blend") return FileType.Model;
            if (ext == ".mat" || ext == ".material") return FileType.Material;
            if (ext == ".anim" || ext == ".animation") return FileType.Animation;
            if (ext == ".ttf" || ext == ".otf" || ext == ".woff" || ext == ".woff2") return FileType.Font;
            if (ext == ".shader" || ext == ".glsl" || ext == ".hlsl") return FileType.Shader;
            if (ext == ".catdotproj" || ext == ".godot") return FileType.Project;
            if (ext == ".json" || ext == ".xml" || ext == ".yaml" || ext == ".yml" || ext == ".cfg" || ext == ".ini") return FileType.Config;
            if (ext == ".catdotpkg" || ext == ".zip") return FileType.Package;
            return FileType.Unknown;
        }

        private string GetMimeType(string extension)
        {
            var ext = extension.ToLower();
            if (ext == ".png") return "image/png";
            if (ext == ".jpg" || ext == ".jpeg") return "image/jpeg";
            if (ext == ".gif") return "image/gif";
            if (ext == ".webp") return "image/webp";
            if (ext == ".wav") return "audio/wav";
            if (ext == ".ogg") return "audio/ogg";
            if (ext == ".mp3") return "audio/mpeg";
            if (ext == ".json") return "application/json";
            if (ext == ".xml") return "application/xml";
            if (ext == ".cs") return "text/x-csharp";
            if (ext == ".gd") return "text/x-gdscript";
            if (ext == ".py") return "text/x-python";
            return "application/octet-stream";
        }

        private string GetDefaultDirectory(FileType type)
        {
            if (type == FileType.Scene) return Path.Combine(_projectRoot, "Scenes");
            if (type == FileType.Script) return Path.Combine(_projectRoot, "Scripts");
            if (type == FileType.Texture) return Path.Combine(_projectRoot, "Textures");
            if (type == FileType.Audio) return Path.Combine(_projectRoot, "Audio");
            if (type == FileType.Model) return Path.Combine(_projectRoot, "Models");
            if (type == FileType.Material) return Path.Combine(_projectRoot, "Materials");
            if (type == FileType.Animation) return Path.Combine(_projectRoot, "Animations");
            if (type == FileType.Font) return Path.Combine(_projectRoot, "Fonts");
            if (type == FileType.Shader) return Path.Combine(_projectRoot, "Shaders");
            return Path.Combine(_projectRoot, "Resources");
        }

        private void CopyDirectory(string source, string dest)
        {
            Directory.CreateDirectory(dest);

            foreach (var file in Directory.GetFiles(source))
            {
                var destFile = Path.Combine(dest, Path.GetFileName(file));
                File.Copy(file, destFile, true);
            }

            foreach (var dir in Directory.GetDirectories(source))
            {
                var destDir = Path.Combine(dest, Path.GetFileName(dir));
                CopyDirectory(dir, destDir);
            }
        }

        public void Shutdown()
        {
            _fileIndex.Clear();
            _logger.LogInformation("File manager shut down");
        }
    }
}
