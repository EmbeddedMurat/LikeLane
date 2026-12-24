@echo off
setlocal
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist dist mkdir dist
set "FLAGS=/nologo /optimize+ /codepage:65001 /r:System.Net.Http.dll /r:System.Web.dll /r:System.Web.Extensions.dll /r:System.Security.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /resource:src\genres.txt,genres.txt"
"%CSC%" %FLAGS% /out:dist\Checks.exe src\Spotify.cs src\Classifier.cs src\Sync.cs tests\Checks.cs || exit /b 1
dist\Checks.exe || exit /b 1
if /i "%1"=="test" exit /b 0
"%CSC%" %FLAGS% /target:winexe /out:dist\LikeLane.exe src\*.cs || exit /b 1
echo Built dist\LikeLane.exe
