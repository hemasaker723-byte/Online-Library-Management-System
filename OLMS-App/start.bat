@echo off
set "ASPNETCORE_ENVIRONMENT=Development"
taskkill /F /IM OLMS.Api.exe >nul 2>&1

if not exist "%~dp0node_modules" (
  echo First run detected - installing frontend packages...
  pushd "%~dp0"
  call npm.cmd install
  popd
)

echo Starting Hurghada University Library Backend...
start "OLMS Backend" /D "%~dp0Backend\src\OLMS.Api" cmd /k dotnet run -c Release --urls http://localhost:5000

echo Starting Hurghada University Library Frontend...
start "OLMS Frontend" /D "%~dp0" cmd /k npm.cmd run dev

timeout /t 8 /nobreak >nul
start http://localhost:8080
