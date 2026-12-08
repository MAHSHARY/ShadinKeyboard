@echo off
setlocal
chcp 65001 >nul
echo ========================================================
echo   Compiling Shadin Keyboard
echo ========================================================

set "CSC=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if not exist "%CSC%" (
    echo Error: Microsoft Visual C# Compiler csc.exe not found at %CSC%
    exit /b 1
)

echo Using compiler: %CSC%
echo Compiling source files in src...

"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /platform:anycpu /win32icon:assets\app.ico /res:assets\bijoy_layout.jpg,ShadinKeyboard.bijoy_layout.jpg /res:assets\avro_layout.jpg,ShadinKeyboard.avro_layout.jpg /out:ShadinKeyboard.exe /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll src\*.cs

if %ERRORLEVEL% EQU 0 (
    echo.
    echo ========================================================
    echo   [SUCCESS] ShadinKeyboard.exe built successfully!
    echo ========================================================
    echo Run 'ShadinKeyboard.exe' to start the application.
) else (
    echo.
    echo ========================================================
    echo   [FAILED] Compilation failed with error code %ERRORLEVEL%.
    echo ========================================================
    exit /b %ERRORLEVEL%
)
