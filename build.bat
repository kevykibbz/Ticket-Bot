@echo off
echo Building Ticket Bot with UDP and SignalR Integration...
echo.

REM Restore NuGet packages
echo Restoring NuGet packages...
dotnet restore
if errorlevel 1 (
    echo Failed to restore packages
    pause
    exit /b 1
)

REM Build the project
echo Building project...
dotnet build --configuration Release
if errorlevel 1 (
    echo Build failed
    pause
    exit /b 1
)

echo.
echo Build completed successfully!
echo.
echo To run the application:
echo   dotnet run
echo.
echo This will show you a menu with options:
echo   1. SignalR Cart Tester (Tests cart operations via SignalR)
echo   2. Full Bot (UDP + HTTP + SignalR)  
echo   3. UDP Test Server
echo.
pause
