# CatDot MSI Installer Build Script (WiX 7)
# Uses Scoop-installed WiX 7.0

$ErrorActionPreference = "Stop"

Write-Host "===========================================" -ForegroundColor Cyan
Write-Host "    CatDot MSI Installer Build Script" -ForegroundColor Cyan
Write-Host "===========================================" -ForegroundColor Cyan
Write-Host ""

# Find WiX via Scoop
$wixExe = $null
$scoopPath = "$env:USERPROFILE\scoop\apps\wixtoolset"

if (Test-Path "$scoopPath\current\wix.exe") {
    $wixExe = "$scoopPath\current\wix.exe"
} else {
    $versions = Get-ChildItem $scoopPath -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -match "^\d" } | Sort-Object Name -Descending
    foreach ($v in $versions) {
        if (Test-Path "$($v.FullName)\wix.exe") {
            $wixExe = "$($v.FullName)\wix.exe"
            break
        }
    }
}

if (-not $wixExe) {
    Write-Host "ERROR: WiX not found via Scoop!" -ForegroundColor Red
    Write-Host ""
    Write-Host "Install it first:" -ForegroundColor Yellow
    Write-Host "  scoop install wixtoolset" -ForegroundColor White
    exit 1
}

Write-Host "Found WiX: $wixExe" -ForegroundColor Green
& $wixExe --version
Write-Host ""

# Build CatDot
Write-Host "[1/2] Building CatDot projects..." -ForegroundColor Green
dotnet build ..\..\CatDot.sln -c Release
if ($LASTEXITCODE -ne 0) { throw "Build failed" }

Write-Host ""
Write-Host "[2/2] Building MSI installer..." -ForegroundColor Green

# Define paths
$editor = "..\..\src\CatDot.Editor\bin\Release\netcoreapp3.1"
$cli = "..\..\tools\CatDot.CLI\bin\Release\netcoreapp3.1"
$core = "..\..\src\CatDot.Core\bin\Release\netcoreapp3.1"
$ecs = "..\..\src\CatDot.ECS\bin\Release\netcoreapp3.1"
$scene = "..\..\src\CatDot.Scene\bin\Release\netcoreapp3.1"
$rendering = "..\..\src\CatDot.Rendering\bin\Release\netcoreapp3.1"
$scripting = "..\..\src\CatDot.Scripting\bin\Release\netcoreapp3.1"
$mcp = "..\..\src\CatDot.MCP\bin\Release\netcoreapp3.1"
$python = "..\..\src\CatDot.Scripting.Python\bin\Release\netcoreapp3.1"
$gleam = "..\..\src\CatDot.Scripting.Gleam\bin\Release\netcoreapp3.1"
$nim = "..\..\src\CatDot.Scripting.Nim\bin\Release\netcoreapp3.1"
$discord = "..\..\src\CatDot.Discord\bin\Release\netcoreapp3.1"
$importers = "..\..\src\CatDot.Importers\bin\Release\netcoreapp3.1"
$filemanager = "..\..\src\CatDot.FileManager\bin\Release\netcoreapp3.1"
$depchecker = "..\CatDot.Installer\bin\Release\netcoreapp3.1"

& $wixExe build Product.wxs -o "CatDot-0.1.0.msi" `
    -d "EditorPath=$editor" `
    -d "CLIPath=$cli" `
    -d "CorePath=$core" `
    -d "ECSPath=$ecs" `
    -d "ScenePath=$scene" `
    -d "RenderingPath=$rendering" `
    -d "ScriptingPath=$scripting" `
    -d "MCPPath=$mcp" `
    -d "PythonPath=$python" `
    -d "GleamPath=$gleam" `
    -d "NimPath=$nim" `
    -d "DiscordPath=$discord" `
    -d "ImportersPath=$importers" `
    -d "FileManagerPath=$filemanager" `
    -d "DepCheckerPath=$depchecker"

if ($LASTEXITCODE -ne 0) { throw "MSI build failed" }

Write-Host ""
Write-Host "===========================================" -ForegroundColor Cyan
Write-Host "    Build Complete!" -ForegroundColor Green
Write-Host "===========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Output: CatDot-0.1.0.msi" -ForegroundColor Yellow
Write-Host ""
Write-Host "To install:" -ForegroundColor Yellow
Write-Host "  msiexec /i CatDot-0.1.0.msi" -ForegroundColor White
