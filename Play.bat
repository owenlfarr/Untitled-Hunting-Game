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
if not exist "Lobby\node_modules\node-win-x64\bin\node.exe" (
 where npm.cmd >nul 2>&1
 if errorlevel 1 (
  echo Install Node.js 24 to enable multiplayer from source. Solo is available.
 ) else (
  call npm.cmd ci --prefix Lobby --ignore-scripts --no-fund || goto failed
 )
)
dotnet run --project Desktop -c Release || goto failed
exit /b 0
:failed
echo Launch failed. Check the message above.
pause
exit /b 1

