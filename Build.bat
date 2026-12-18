@echo off
setlocal
pushd "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Windows .NET Framework C# compiler was not found.
  popd
  exit /b 1
)
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /warn:4 /codepage:65001 /out:TouchCompanion.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll /resource:assets\touchcompanion.png,TouchCompanion.HubImage /win32icon:assets\touchcompanion.ico /win32manifest:TouchCompanion.manifest src\*.cs
set "RESULT=%ERRORLEVEL%"
if "%RESULT%"=="0" echo Built TouchCompanion.exe
popd
exit /b %RESULT%
