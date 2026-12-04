@echo off
echo Starting Northgate OLMS Backend...
start "OLMS Backend" cmd /k "cd /d %~dp0backend\src\OLMS.Api && set ASPNETCORE_ENVIRONMENT=Development && dotnet run --urls http://localhost:5000"

echo Starting Northgate OLMS Frontend...
start "OLMS Frontend" cmd /k "cd /d %~dp0 && npm.cmd run dev"

timeout /t 5 /nobreak >nul
start http://localhost:8080