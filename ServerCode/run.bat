@echo off
echo Starting Last Survival Server...
echo.
echo Make sure you have .NET 8.0 SDK installed
echo.
dotnet restore
dotnet build
dotnet run
pause
