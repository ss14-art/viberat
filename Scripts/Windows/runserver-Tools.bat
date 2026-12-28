@echo off
rem // stopco-edit start
cd /d "%~dp0..\.." || exit /b 1
rem // stopco-edit end
dotnet run --project Content.Server --configuration Tools
pause
