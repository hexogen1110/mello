@echo off
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (echo csc.exe for .NET Framework 4 was not found. & pause & exit /b 1)
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /out:Mello.exe /win32icon:Mello.ico /resource:Mello.ico,Mello.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll Mello.cs
if errorlevel 1 (echo Build failed. & pause & exit /b 1)
echo Done: Mello.exe
pause
