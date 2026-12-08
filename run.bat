@echo off
if not exist "ShadinKeyboard.exe" (
    echo ShadinKeyboard.exe not found. Building now...
    call build.bat
)
if exist "ShadinKeyboard.exe" (
    echo Starting Shadin Keyboard (স্বাধীন কীবোর্ড)...
    start "" "ShadinKeyboard.exe"
)
