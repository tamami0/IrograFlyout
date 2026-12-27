@echo off
cd /d "%~dp0"
rem dotnet run だとコンソールと dotnet が常駐するので、ビルドして exe だけ起動する
dotnet build -c Release -o bin\app --disable-build-servers
if errorlevel 1 (
    pause
    exit /b 1
)
start "" "bin\app\Flyout.exe"
