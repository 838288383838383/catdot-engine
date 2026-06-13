@echo off
setlocal
set "ROOT=%~dp0.."
set "INSTDIR=%~dp0"
set "DIST=%INSTDIR%dist"
set "BUILDDIR=%DIST%\catdot"

echo ===========================================
echo    CatDot MSI Installer Build Script
echo ===========================================
echo.

REM Find WiX via Scoop
set "WIXEXE="
if exist "%USERPROFILE%\scoop\apps\wixtoolset\current\wix.exe" set "WIXEXE=%USERPROFILE%\scoop\apps\wixtoolset\current\wix.exe"
if "%WIXEXE%"=="" (
    echo WiX not found! Install: scoop install wixtoolset
    exit /b 1
)
echo Found WiX: %WIXEXE%
"%WIXEXE%" --version
echo.

echo [1/3] Building CatDot...
dotnet build "%ROOT%\CatDot.sln" -c Release
if %ERRORLEVEL% neq 0 (echo ERROR: Build failed! & exit /b 1)

echo [2/3] Creating portable build...
if not exist "%BUILDDIR%" mkdir "%BUILDDIR%"
dotnet publish "%ROOT%\src\CatDot.Editor\CatDot.Editor.csproj" -c Release -r win-x64 --self-contained true -o "%BUILDDIR%"
copy "%ROOT%\installer\CatDot.Installer\bin\Release\netcoreapp3.1\CatDot.DependencyChecker.dll" "%BUILDDIR%\" >nul

echo [3/3] Building MSI...
"%WIXEXE%" build "%INSTDIR%Product.wxs" -o "%INSTDIR%CatDot-0.1.0.msi" -d "BuildOutput=%BUILDDIR%" -bf -b "%BUILDDIR%"
if %ERRORLEVEL% neq 0 (echo ERROR: MSI build failed! & exit /b 1)

REM Create launcher
> "%DIST%\CatDot.bat" (
    echo @echo off
    echo title CatDot Engine
    echo dotnet "%BUILDDIR%\CatDot.DependencyChecker.dll"
    echo if %%ERRORLEVEL%% neq 0 ^(pause ^& exit /b 1^)
    echo "%BUILDDIR%\CatDot.Editor.exe" %%*
)

REM Create ZIP
powershell -Command "Compress-Archive -Path '%BUILDDIR%\*' -DestinationPath '%DIST%\CatDot-0.1.0-portable.zip' -Force"

echo.
echo ===========================================
echo    Build Complete!
echo ===========================================
echo   MSI:      %INSTDIR%CatDot-0.1.0.msi
echo   Portable: %DIST%\CatDot-0.1.0-portable.zip
echo   Launcher: %DIST%\CatDot.bat
echo.

endlocal
