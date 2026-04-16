@echo off
setlocal

echo ============================================================
echo   Employee Scheduler — Build Script
echo ============================================================
echo.

where dotnet >nul 2>&1
if errorlevel 1 (
    echo [ERROR] .NET SDK not found.
    echo Download from: https://dotnet.microsoft.com/download/dotnet/8.0
    pause
    exit /b 1
)

for /f "tokens=*" %%v in ('dotnet --version 2^>^&1') do set DOTNET_VER=%%v
echo [OK] .NET SDK found: v%DOTNET_VER%
echo.

set SCRIPT_DIR=%~dp0
set OUTPUT_DIR=%SCRIPT_DIR%publish

echo Building self-contained single-file EXE...
echo Output: %OUTPUT_DIR%
echo.

if exist "%OUTPUT_DIR%" rmdir /s /q "%OUTPUT_DIR%"

dotnet publish "%SCRIPT_DIR%SchedulerApp.csproj" ^
    -c Release ^
    -r win-x64 ^
    --self-contained true ^
    -p:PublishSingleFile=true ^
    -p:PublishTrimmed=false ^
    -p:IncludeNativeLibrariesForSelfExtract=true ^
    -p:EnableCompressionInSingleFile=true ^
    -o "%OUTPUT_DIR%" ^
    --nologo

if errorlevel 1 (
    echo.
    echo [ERROR] Build failed. See messages above.
    pause
    exit /b 1
)

echo.
echo ============================================================
echo   BUILD SUCCESSFUL
echo ============================================================
echo.
echo Your EXE is at: %OUTPUT_DIR%\EmployeeScheduler.exe
echo.
echo IMPORTANT: Copy xlsched.xlsx next to EmployeeScheduler.exe
echo            before using Export or Create New.
echo.
set /p OPEN="Open output folder? (Y/N): "
if /i "%OPEN%"=="Y" explorer "%OUTPUT_DIR%"

pause
