param(
    [string]$MsiPath = "ShadinKeyboard_Setup.msi"
)

$ErrorActionPreference = "Stop"
$fullPath = (Resolve-Path $MsiPath).Path

$wi = New-Object -ComObject WindowsInstaller.Installer
$db = $wi.OpenDatabase($fullPath, 1) # msiOpenDatabaseModeTransact = 1

function ExecSql([string]$sql) {
    $v = $db.OpenView($sql)
    $v.Execute()
    $v.Close()
}

function ReplaceCondition([string]$dlg, [string]$ctrl, [string]$action, [string]$newCond) {
    ExecSql "DELETE FROM ControlCondition WHERE Dialog_ = '$dlg' AND Control_ = '$ctrl' AND Action = '$action'"
    $escCond = $newCond.Replace("'", "''")
    ExecSql "INSERT INTO ControlCondition (Dialog_, Control_, Action, Condition) VALUES ('$dlg', '$ctrl', '$action', '$escCond')"
}

# 1. WelcomeDlg: show "will update [ProductName]" when WIX_UPGRADE_DETECTED is set
ReplaceCondition "WelcomeDlg" "Description" "Show" "NOT WIX_UPGRADE_DETECTED AND (NOT Installed OR NOT PATCH)"
ReplaceCondition "WelcomeDlg" "Description" "Hide" "WIX_UPGRADE_DETECTED OR (Installed AND PATCH)"
ReplaceCondition "WelcomeDlg" "PatchDescription" "Show" "WIX_UPGRADE_DETECTED OR (Installed AND PATCH)"
ReplaceCondition "WelcomeDlg" "PatchDescription" "Hide" "NOT WIX_UPGRADE_DETECTED AND (NOT Installed OR NOT PATCH)"

# 2. VerifyReadyDlg: hide Install controls and show Update title/text/button when WIX_UPGRADE_DETECTED is set
ReplaceCondition "VerifyReadyDlg" "Install" "Show" "NOT Installed AND ALLUSERS AND NOT WIX_UPGRADE_DETECTED"
ReplaceCondition "VerifyReadyDlg" "Install" "Enable" "NOT Installed AND NOT WIX_UPGRADE_DETECTED"
ReplaceCondition "VerifyReadyDlg" "Install" "Default" "NOT Installed AND NOT WIX_UPGRADE_DETECTED"

ReplaceCondition "VerifyReadyDlg" "InstallNoShield" "Show" "NOT Installed AND NOT ALLUSERS AND NOT WIX_UPGRADE_DETECTED"
ReplaceCondition "VerifyReadyDlg" "InstallNoShield" "Enable" "NOT Installed AND NOT WIX_UPGRADE_DETECTED"
ReplaceCondition "VerifyReadyDlg" "InstallNoShield" "Default" "NOT Installed AND NOT WIX_UPGRADE_DETECTED"

ReplaceCondition "VerifyReadyDlg" "InstallTitle" "Show" "NOT Installed AND NOT WIX_UPGRADE_DETECTED"
ReplaceCondition "VerifyReadyDlg" "InstallText" "Show" "NOT Installed AND NOT WIX_UPGRADE_DETECTED"

ExecSql "INSERT INTO ControlCondition (Dialog_, Control_, Action, Condition) VALUES ('VerifyReadyDlg', 'Update', 'Default', 'WixUI_InstallMode = ""Update""')"
ExecSql "INSERT INTO ControlCondition (Dialog_, Control_, Action, Condition) VALUES ('VerifyReadyDlg', 'UpdateNoShield', 'Default', 'WixUI_InstallMode = ""Update""')"

ExecSql "UPDATE Control SET Text = 'Click Update to update [ProductName] on your computer. Click Back to return, or Cancel to exit.' WHERE Dialog_ = 'VerifyReadyDlg' AND Control = 'UpdateText'"

# 3. ProgressDlg: hide Installing title & text when updating so they never overlap Updating title & text
ReplaceCondition "ProgressDlg" "TitleInstalling" "Show" "NOT WIX_UPGRADE_DETECTED AND (NOT Installed OR (Installed AND (RESUME OR Preselected) AND NOT PATCH))"
ReplaceCondition "ProgressDlg" "TextInstalling" "Show" "NOT WIX_UPGRADE_DETECTED AND (NOT Installed OR (Installed AND (RESUME OR Preselected) AND NOT PATCH))"
ReplaceCondition "ProgressDlg" "TitleInstalling" "Hide" "WIX_UPGRADE_DETECTED"
ReplaceCondition "ProgressDlg" "TextInstalling" "Hide" "WIX_UPGRADE_DETECTED"

$db.Commit()
[System.Runtime.InteropServices.Marshal]::ReleaseComObject($db) | Out-Null
[System.Runtime.InteropServices.Marshal]::ReleaseComObject($wi) | Out-Null
Write-Host "Configured Upgrade UI ('Update' mode on existing install) in $MsiPath"
