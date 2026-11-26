@echo off
rem Build pisun.exe with the C# compiler that ships with Windows (.NET Framework 4.x).
setlocal
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
set WPF=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF
set REFS=/r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /r:System.Security.dll /r:System.Xaml.dll /r:"%WPF%\PresentationFramework.dll" /r:"%WPF%\PresentationCore.dll" /r:"%WPF%\WindowsBase.dll"
set SRC=src\Core.cs src\Engine.cs src\Theme.cs src\Layout.cs src\App.cs

if not exist src\pisun.ico (
  "%CSC%" /nologo /codepage:65001 /target:exe /platform:x64 /out:src\icon-tool.exe %REFS% %SRC% || exit /b 1
  src\icon-tool.exe --make-icon src\pisun.ico
  del src\icon-tool.exe
)
"%CSC%" /nologo /optimize+ /codepage:65001 /target:winexe /platform:x64 /out:pisun.exe /win32manifest:src\app.manifest /win32icon:src\pisun.ico %REFS% %SRC% || exit /b 1
echo built pisun.exe
