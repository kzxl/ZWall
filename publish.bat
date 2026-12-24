@echo off
echo ======= ZWALL PUBLISH (.NET 10 DUAL-MODE RELEASE) =======
echo 1. Build FULL (Self-contained single file, no .NET Runtime required)
echo 2. Build LITE (Framework-dependent single file, requires .NET 10 Runtime)
echo ==========================================================
echo Building FULL release...
dotnet publish ZWall.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o ./publish/full
echo.
echo Building LITE release...
dotnet publish ZWall.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o ./publish/lite
echo.
echo Done. Publish outputs: publish/full and publish/lite
pause
