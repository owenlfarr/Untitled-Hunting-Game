@echo off
setlocal
cd /d "%~dp0" || goto failed
dotnet --list-sdks 2>nul | findstr /b "8." >nul
if errorlevel 1 (
 echo Install the .NET 8 SDK for Windows x64 once, then reopen Play.bat.
 start "" "https://dotnet.microsoft.com/en-us/download/dotnet/8.0"
 pause
 exit /b 1
)
dotnet run --project Desktop -c Release || goto failed
exit /b 0
:failed
echo Launch failed. Check the message above.
pause
exit /b 1

