@echo off
setlocal
cd /d "%~dp0" || exit /b 1
where node.exe >nul 2>&1 || (
  echo Install Node.js 24, then open a new terminal.
  exit /b 1
)
node Tools\Quest.cjs %*
exit /b %errorlevel%
