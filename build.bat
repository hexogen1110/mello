@echo off
chcp 65001 >nul
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (echo 找不到 .NET Framework 4 的 csc.exe & pause & exit /b 1)
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /out:Mello.exe /win32icon:Mello.ico /resource:Mello.ico,Mello.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll Mello.cs
if errorlevel 1 (echo 編譯失敗 & pause & exit /b 1)
echo 完成：Mello.exe
pause
