@echo off
rem 发布 JapInput 单文件 exe (需要 .NET 8 SDK)
rem 输出: publish\JapInput.exe
setlocal
cd /d "%~dp0"

dotnet publish JapInput.csproj ^
  -c Release ^
  -r win-x64 ^
  --self-contained true ^
  -p:PublishSingleFile=true ^
  -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:EnableCompressionInSingleFile=true ^
  -p:OutputPath=obj\publish-build\ ^
  -o publish

if errorlevel 1 (
  echo.
  echo 发布失败
  exit /b 1
)

echo.
echo 发布完成: %~dp0publish\JapInput.exe
endlocal
