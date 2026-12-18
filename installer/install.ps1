# Masar German, one-file installer for Windows x64.
# Right-click this file and choose "Run with PowerShell" from the folder that
# holds the published app, or run it from a terminal:
#   powershell -ExecutionPolicy Bypass -File install.ps1
#
# It copies the app to %LOCALAPPDATA%\Programs\MasarGerman, adds a Start menu
# entry and a desktop shortcut, and registers it in Apps & features so it can be
# removed like any other program.

$ErrorActionPreference = "Stop"
$source = Split-Path -Parent $MyInvocation.MyCommand.Path
$exe = Join-Path $source "Masar.Desktop.exe"
if (-not (Test-Path $exe)) {
    # The script may sit next to the app folder instead of inside it.
    $candidate = Join-Path $source "win-x64\Masar.Desktop.exe"
    if (Test-Path $candidate) { $source = Join-Path $source "win-x64"; $exe = $candidate }
    else { throw "Masar.Desktop.exe not found next to this script." }
}

$target = Join-Path $env:LOCALAPPDATA "Programs\MasarGerman"
Write-Host "Installing to $target"
if (Test-Path $target) { Remove-Item $target -Recurse -Force }
New-Item -ItemType Directory -Path $target | Out-Null
Copy-Item -Path (Join-Path $source "*") -Destination $target -Recurse -Force

$shell = New-Object -ComObject WScript.Shell
$programs = [Environment]::GetFolderPath("Programs")
$startMenu = Join-Path $programs "Masar German.lnk"
$shortcut = $shell.CreateShortcut($startMenu)
$shortcut.TargetPath = Join-Path $target "Masar.Desktop.exe"
$shortcut.WorkingDirectory = $target
$shortcut.IconLocation = Join-Path $target "Masar.Desktop.exe"
$shortcut.Description = "مسار ألماني — تعلم الألمانية من الصفر بالعربي"
$shortcut.Save()

$desktop = [Environment]::GetFolderPath("Desktop")
$desktopShortcut = $shell.CreateShortcut((Join-Path $desktop "Masar German.lnk"))
$desktopShortcut.TargetPath = Join-Path $target "Masar.Desktop.exe"
$desktopShortcut.WorkingDirectory = $target
$desktopShortcut.IconLocation = Join-Path $target "Masar.Desktop.exe"
$desktopShortcut.Save()

$uninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\MasarGerman"
New-Item -Path $uninstallKey -Force | Out-Null
Set-ItemProperty -Path $uninstallKey -Name "DisplayName" -Value "Masar German (مسار ألماني)"
Set-ItemProperty -Path $uninstallKey -Name "DisplayVersion" -Value "1.0.0"
Set-ItemProperty -Path $uninstallKey -Name "Publisher" -Value "Youssif Medhate"
Set-ItemProperty -Path $uninstallKey -Name "InstallLocation" -Value $target
Set-ItemProperty -Path $uninstallKey -Name "DisplayIcon" -Value (Join-Path $target "Masar.Desktop.exe")
Set-ItemProperty -Path $uninstallKey -Name "UninstallString" -Value "powershell -ExecutionPolicy Bypass -File `"$target\uninstall.ps1`""

@"
# Removes Masar German from this machine. Your progress in
# %APPDATA%\MasarGerman is left alone.
`$target = "$target"
Remove-Item "`$target" -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item (Join-Path ([Environment]::GetFolderPath('Programs')) 'Masar German.lnk') -ErrorAction SilentlyContinue
Remove-Item (Join-Path ([Environment]::GetFolderPath('Desktop')) 'Masar German.lnk') -ErrorAction SilentlyContinue
Remove-Item 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\MasarGerman' -Recurse -Force -ErrorAction SilentlyContinue
Write-Host 'Masar German removed. Your progress was left in %APPDATA%\MasarGerman.'
"@ | Set-Content -Path (Join-Path $target "uninstall.ps1") -Encoding UTF8

Write-Host "Done. Open Masar German from the Start menu."
