@echo off
rem Builds and starts the SportClub application (WinForms, .NET 10).
rem Usage: run_app.cmd                      - normal start
rem        run_app.cmd --screenshots shots  - automatic screenshots of all screens
rem The database must exist: run db\reset_db.cmd first.
setlocal
cd /d "%~dp0app"
dotnet build SportClub.WinForms\SportClub.WinForms.csproj -c Release -nologo -v q || goto :error
start "" "SportClub.WinForms\bin\Release\net10.0-windows\SportClub.exe" %*
exit /b 0
:error
echo.
echo ERROR: build failed. Check that .NET SDK 10 is installed (dotnet --version).
pause
exit /b 1
