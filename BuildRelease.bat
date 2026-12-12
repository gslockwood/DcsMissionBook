@echo off
rem ---------------------------------------------------------------------------------------------
rem BuildRelease.bat  (D:\repos\DcsMissionBook\)
rem 2026-12-09 (George): rebuilds the whole solution in RELEASE -- the library and the app -- which also publishes
rem both standalones (the app's csproj does that after a Release build):
rem   publish\self-contained\DcsMissionBook.exe        (.NET included)
rem   publish\framework-dependent\DcsMissionBook.exe   (needs the .NET 8 Desktop Runtime)
rem Uses the .NET SDK's "dotnet build" (no Visual Studio needed). Close the Mission Book app first.
rem ---------------------------------------------------------------------------------------------
setlocal
cd /d "%~dp0"

tasklist /FI "IMAGENAME eq DcsMissionBook.exe" 2>nul | find /I "DcsMissionBook.exe" >nul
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
dir /T:W "publish\self-contained\DcsMissionBook.exe" "publish\framework-dependent\DcsMissionBook.exe" | find "DcsMissionBook.exe"

rem 2026-12-12 (George): the framework-dependent exe also goes to the apps folder (its settings are in %LOCALAPPDATA%)
set "APPS=%USERPROFILE%\Saved Games\DCS\GreenFlashSoftware\Apps"
echo.
if exist "%APPS%\" (
    copy /Y "publish\framework-dependent\DcsMissionBook.exe" "%APPS%\" >nul
    if errorlevel 1 (echo COPY TO APPS FAILED -- is DcsMissionBook.exe running from there?) else (echo Copied to %APPS%)
) else (
    echo %APPS% does not exist -- not copied.
)

echo.
pause
endlocal
