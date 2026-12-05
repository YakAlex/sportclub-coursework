@echo off
rem Recreates and fills the SportClubKR database on local SQL Server Express.
rem Usage: reset_db.cmd [server]   (default .\SQLEXPRESS)
setlocal
set SERVER=%~1
if "%SERVER%"=="" set SERVER=.\SQLEXPRESS
cd /d "%~dp0"
for %%F in (01_create_db.sql 02_objects.sql 03_fill_db.sql) do (
    echo === %%F
    sqlcmd -S "%SERVER%" -E -C -b -I -f 65001 -i "%%F" || goto :error
)
echo.
echo OK: SportClubKR database recreated and filled.
exit /b 0
:error
echo.
echo ERROR: script failed. Check that SQL Server is running and sqlcmd is available.
exit /b 1