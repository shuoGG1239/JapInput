@echo off
rem 开发期直接运行 (需要 .NET 8 SDK)
setlocal
cd /d "%~dp0"
dotnet run -c Debug
endlocal
