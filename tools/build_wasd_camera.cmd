@echo off
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo .NET Framework 4 C# compiler not found: %CSC%
  exit /b 1
)
"%CSC%" /nologo /optimize+ /target:winexe /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:"%~dp0wasd_camera.ico" /resource:"%~dp0boosty.png",Eu4WasdCamera.boosty.png /out:"%~dp0EU4_WASD_Camera.exe" "%~dp0WASD_Camera.cs"
if errorlevel 1 exit /b 1
echo Built %~dp0EU4_WASD_Camera.exe
