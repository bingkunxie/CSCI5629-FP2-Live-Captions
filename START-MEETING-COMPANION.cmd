@echo off
cd /d "%~dp0"
where python >nul 2>nul
if errorlevel 1 (
  echo Python 3.10 or newer is required. Install Python and try again.
  pause
  exit /b 1
)
if exist "D:\Meta Quest Developer Hub\resources\bin\adb.exe" (
  python Tools\meeting_companion.py --open --adb "D:\Meta Quest Developer Hub\resources\bin\adb.exe"
) else (
  python Tools\meeting_companion.py --open
)
pause
