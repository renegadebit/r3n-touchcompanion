@echo off
rem Builds TouchCompanion and creates dist\TouchCompanion-<version>.zip for a GitHub release.
rem Keep VERSION in step with src\AssemblyInfo.cs.
setlocal
set "VERSION=1.0.0"
pushd "%~dp0"
call "%~dp0Build.bat" || goto :fail
if exist dist rmdir /s /q dist
mkdir dist\TouchCompanion || goto :fail
copy /y TouchCompanion.exe dist\TouchCompanion\ >nul || goto :fail
xcopy games dist\TouchCompanion\games\ /e /i /q /y >nul || goto :fail
copy /y README.md dist\TouchCompanion\ >nul || goto :fail
copy /y LICENSE dist\TouchCompanion\LICENSE.txt >nul || goto :fail
powershell -NoProfile -Command "Compress-Archive -Path 'dist\TouchCompanion' -DestinationPath 'dist\TouchCompanion-%VERSION%.zip' -Force" || goto :fail
echo Created dist\TouchCompanion-%VERSION%.zip
popd
exit /b 0
:fail
echo Packaging failed.
popd
exit /b 1
