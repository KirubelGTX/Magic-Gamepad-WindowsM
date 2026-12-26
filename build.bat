@echo off
REM build.bat: builds the Magic Gamepad M Windows app (Release).
cd /d "%~dp0"
"C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools\MSBuild\Current\Bin\MSBuild.exe" "Magic Gamepad.sln" -p:Configuration=Release -p:Platform="Any CPU"
pause