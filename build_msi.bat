@echo off
setlocal
chcp 65001 >nul
echo ========================================================
echo   Building Shadin Keyboard MSI Installer
echo ========================================================

REM Step 1: Ensure executable is compiled
if not exist "ShadinKeyboard.exe" (
    echo Compiling ShadinKeyboard.exe first...
    call build.bat
    if errorlevel 1 (
        echo Compilation failed. Aborting installer build.
        exit /b 1
    )
)

set "WIX_DIR=tools\wix"
if not exist "%WIX_DIR%\candle.exe" (
    if defined WIX if exist "%WIX%\bin\candle.exe" set "WIX_DIR=%WIX%\bin"
    if defined WIX if exist "%WIX%bin\candle.exe" set "WIX_DIR=%WIX%bin"
)
if not exist "%WIX_DIR%\candle.exe" (
    for /d %%D in ("C:\Program Files (x86)\WiX Toolset v3*") do (
        if exist "%%~D\bin\candle.exe" set "WIX_DIR=%%~D\bin"
    )
)
if not exist "%WIX_DIR%\candle.exe" (
    for %%I in (candle.exe) do (
        if not "%%~$PATH:I"=="" set "WIX_DIR=%%~dp$PATH:I"
    )
)
if "%WIX_DIR:~-1%"=="\" set "WIX_DIR=%WIX_DIR:~0,-1%"
set "CANDLE=%WIX_DIR%\candle.exe"
set "LIGHT=%WIX_DIR%\light.exe"

if not exist "%CANDLE%" (
    echo Error: WiX Toolset candle.exe not found at %CANDLE%
    exit /b 1
)

echo [1/2] Compiling WiX XML with candle.exe...
"%CANDLE%" -nologo -ext "%WIX_DIR%\WixUIExtension.dll" installer\Product.wxs -out installer\Product.wixobj
if errorlevel 1 (
    echo candle.exe failed.
    exit /b 1
)

echo [2/2] Linking MSI package with light.exe...
"%LIGHT%" -nologo -sval -ext "%WIX_DIR%\WixUIExtension.dll" installer\Product.wixobj -out ShadinKeyboard_Setup.msi
if errorlevel 1 (
    echo light.exe failed.
    exit /b 1
)

echo [3/3] Configuring Upgrade UI ('Update' prompt for existing installations)...
powershell -ExecutionPolicy Bypass -File installer\ConfigureUpgradeUI.ps1 ShadinKeyboard_Setup.msi
if errorlevel 1 (
    echo ConfigureUpgradeUI.ps1 failed.
    exit /b 1
)

echo.
echo ========================================================
echo   [SUCCESS] ShadinKeyboard_Setup.msi created!
echo ========================================================
echo Installer Location: %CD%\ShadinKeyboard_Setup.msi
dir ShadinKeyboard_Setup.msi | findstr /i "ShadinKeyboard_Setup.msi"
