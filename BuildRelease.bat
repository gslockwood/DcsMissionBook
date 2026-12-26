@echo off
rem ---------------------------------------------------------------------------------------------
rem BuildRelease.bat  (D:\repos\DCS\DcsMissionBook\)
rem 2026-12-09 (George): rebuilds the whole solution in RELEASE -- the library and the app -- which also publishes
rem both standalones (the app's csproj does that after a Release build):
rem   publish\self-contained\DCS Mission Book.exe        (.NET included)
rem   publish\framework-dependent\DCS Mission Book.exe   (needs the .NET 8 Desktop Runtime)
rem Uses the .NET SDK's "dotnet build" (no Visual Studio needed). Close the Mission Book app first.
rem ---------------------------------------------------------------------------------------------
setlocal
cd /d "%~dp0"

rem 2026-12-24 (George): this window goes to the monitor the mouse is on (where the bat was double-clicked). Only a
rem console window (the classic one or Windows Terminal) is ever moved; a failure here does not stop the build.
powershell -NoProfile -ExecutionPolicy Bypass -Command "Add-Type -AssemblyName System.Windows.Forms; $s = [System.Windows.Forms.Screen]::FromPoint([System.Windows.Forms.Cursor]::Position); $w = Add-Type -PassThru -Name Win -Namespace Gfs -MemberDefinition '[DllImport(\"user32.dll\")] public static extern IntPtr GetForegroundWindow(); [DllImport(\"user32.dll\")] public static extern int GetClassName(IntPtr h, System.Text.StringBuilder s, int n); [DllImport(\"user32.dll\")] public static extern bool GetWindowRect(IntPtr h, int[] r); [DllImport(\"user32.dll\")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int cx, int cy, uint f);'; $h = $w::GetForegroundWindow(); $c = New-Object System.Text.StringBuilder 256; [void]$w::GetClassName($h, $c, 256); if (@('ConsoleWindowClass', 'CASCADIA_HOSTING_WINDOW_CLASS') -contains $c.ToString() -and [System.Windows.Forms.Screen]::FromHandle($h).DeviceName -ne $s.DeviceName) { $r = New-Object int[] 4; [void]$w::GetWindowRect($h, $r); [void]$w::SetWindowPos($h, [IntPtr]::Zero, $s.WorkingArea.X + 80, $s.WorkingArea.Y + 80, $r[2] - $r[0], ($r[3] - $r[1]) * 2, 20) }" 2>nul

tasklist /FI "IMAGENAME eq DCS Mission Book.exe" 2>nul | find /I "DCS Mission Book.exe" >nul
if not errorlevel 1 (
    echo The Mission Book app is running -- close it first ^(it locks its files^).
    pause
    exit /b 1
)

echo Rebuilding DcsMissionBook.sln in Release ...
dotnet build "DcsMissionBook.sln" -c Release --no-incremental -nologo -v minimal
if errorlevel 1 (
    echo.
    echo BUILD FAILED -- see the errors above.
    pause
    exit /b 1
)

echo.
echo Build OK. The standalones:
dir /T:W "publish\self-contained\DCS Mission Book.exe" "publish\framework-dependent\DCS Mission Book.exe" | find "DCS Mission Book.exe"

rem 2026-12-12 (George): the csproj's Release build copies the framework-dependent exe to the apps folder
echo.
echo The copy in the apps folder:
dir /T:W "%USERPROFILE%\Saved Games\DCS\GreenFlashSoftware\Apps\DCS Mission Book.exe" | find "DCS Mission Book.exe"

echo.
pause
endlocal
