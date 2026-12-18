@echo off
rem Builds TouchCompanion and creates the GitHub release files in dist\:
rem   TouchCompanion-<version>.zip         portable copy
rem   TouchCompanion-Setup-<version>.exe   per-user installer (no admin rights needed)
rem The version is read from src\AssemblyInfo.cs.
setlocal
pushd "%~dp0"
set "VERSION="
for /f tokens^=2^ delims^=^" %%v in ('findstr /c:"AssemblyInformationalVersion" src\AssemblyInfo.cs') do set "VERSION=%%v"
if not defined VERSION (
  echo Couldn't read the version from src\AssemblyInfo.cs.
  goto :fail
)
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"

call "%~dp0Build.bat" || goto :fail
if exist dist rmdir /s /q dist
mkdir dist\TouchCompanion || goto :fail
copy /y TouchCompanion.exe dist\TouchCompanion\ >nul || goto :fail
xcopy games dist\TouchCompanion\games\ /e /i /q /y >nul || goto :fail
copy /y README.md dist\TouchCompanion\ >nul || goto :fail
copy /y LICENSE dist\TouchCompanion\LICENSE.txt >nul || goto :fail
powershell -NoProfile -Command "Compress-Archive -Path 'dist\TouchCompanion' -DestinationPath 'dist\TouchCompanion-%VERSION%.zip' -Force" || goto :fail
echo Created dist\TouchCompanion-%VERSION%.zip

> dist\SetupVersion.cs echo [assembly: System.Reflection.AssemblyInformationalVersion("%VERSION%")]
>> dist\SetupVersion.cs echo [assembly: System.Reflection.AssemblyFileVersion("%VERSION%.0")]
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /warn:4 /codepage:65001 /out:dist\TouchCompanion-Setup-%VERSION%.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.IO.Compression.dll /resource:dist\TouchCompanion-%VERSION%.zip,payload.zip /win32manifest:installer\Setup.manifest installer\Setup.cs dist\SetupVersion.cs || goto :fail
del dist\SetupVersion.cs
echo Created dist\TouchCompanion-Setup-%VERSION%.exe
popd
exit /b 0
:fail
echo Packaging failed.
popd
exit /b 1
