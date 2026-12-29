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
set "lobbyNode=Lobby\node_modules\node-win-x64\bin\node.exe"
call :checkLobby >nul 2>&1
if errorlevel 1 (
 where npm.cmd >nul 2>&1
 if errorlevel 1 (
  echo Install Node.js 24 to enable multiplayer from source. Solo is available.
 ) else (
  echo Refreshing multiplayer dependencies...
  call npm.cmd ci --prefix Lobby --include=optional --ignore-scripts --no-fund --no-audit || goto failed
  call :checkLobby || goto failed
 )
)
dotnet run --project Desktop -c Release || goto failed
exit /b 0
:checkLobby
if not exist "%lobbyNode%" exit /b 1
"%lobbyNode%" "Lobby\package.cjs" --check
exit /b %errorlevel%
:failed
echo Launch failed. Check the message above.
pause
exit /b 1

