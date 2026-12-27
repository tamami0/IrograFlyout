@echo off
cd /d "%~dp0"

set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" set "ISCC=%LocalAppData%\Programs\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" goto noinno

if exist dist\app rmdir /s /q dist\app
dotnet publish -c Release --self-contained true -o dist\app --disable-build-servers
if errorlevel 1 goto failed

"%ISCC%" installer.iss
if errorlevel 1 goto failed

echo.
echo Done: dist\IrograFlyout-Setup-1.2.0.exe
pause
exit /b 0

:noinno
echo Inno Setup 6 not found. Install it: winget install JRSoftware.InnoSetup
pause
exit /b 1

:failed
pause
exit /b 1
