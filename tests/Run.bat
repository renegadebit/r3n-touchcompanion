@echo off
setlocal
pushd "%~dp0.."
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist dist\theme-tests mkdir dist\theme-tests
"%CSC%" /nologo /target:exe /out:dist\theme-tests\ThemeTests.exe /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll src\Model.cs src\Json.cs tests\ThemeTests.cs
if errorlevel 1 goto :fail
dist\theme-tests\ThemeTests.exe
if errorlevel 1 goto :fail
"%CSC%" /nologo /target:exe /main:TouchCompanion.EditorSmokeTests /out:dist\theme-tests\EditorSmokeTests.exe /resource:assets\touchcompanion.png,TouchCompanion.HubImage /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll src\*.cs tests\EditorSmokeTests.cs
if errorlevel 1 goto :fail
dist\theme-tests\EditorSmokeTests.exe
set "RESULT=%ERRORLEVEL%"
popd
exit /b %RESULT%
:fail
popd
exit /b 1
