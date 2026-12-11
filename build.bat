@echo off
rem Builds with the csc.exe that ships with Windows (.NET Framework 4). Output goes to dist\
rem If a CN=4tcons code signing certificate exists in Cert:\CurrentUser\My the files are signed, otherwise signing is skipped.
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
set OPT=-nologo -codepage:65001 -platform:x64 -target:winexe -optimize -r:System.ServiceProcess.dll -win32icon:"%~dp0assets\icon.ico"
set VER=1.2.0
if not exist "%~dp0dist" mkdir "%~dp0dist"
del /q "%~dp0dist\*.exe" 2>nul

"%CSC%" %OPT% -out:"%~dp0dist\ColorfulRGB.exe" "%~dp0src\ColorfulRGB.cs" "%~dp0src\Common.cs" || exit /b 1
call :sign "%~dp0dist\ColorfulRGB.exe"
"%CSC%" %OPT% -win32manifest:"%~dp0assets\admin.manifest" -resource:"%~dp0dist\ColorfulRGB.exe",app.exe -out:"%~dp0dist\ColorfulRGB-Setup-%VER%.exe" "%~dp0src\Setup.cs" "%~dp0src\Common.cs" || exit /b 1
call :sign "%~dp0dist\ColorfulRGB-Setup-%VER%.exe"
echo Done: dist\ColorfulRGB-Setup-%VER%.exe
exit /b 0

:sign
powershell -NoProfile -Command "$c = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert | Where-Object Subject -eq 'CN=4tcons' | Select-Object -First 1; if ($c) { $r = Set-AuthenticodeSignature -FilePath '%~1' -Certificate $c -HashAlgorithm SHA256 -TimestampServer 'http://timestamp.digicert.com'; Write-Host ('Signed ' + (Split-Path '%~1' -Leaf) + ': ' + $r.Status) } else { Write-Host 'No 4tcons certificate, skipping signing' }"
exit /b 0
