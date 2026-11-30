# Uninstall.ps1 - stop Live Moon and remove its shortcuts.
#
#   powershell -ExecutionPolicy Bypass -File Uninstall.ps1
#
# If you applied the pixel-moon desktop icons, they are put back too (Windows asks for
# approval once, for the shared desktop shortcuts and the shortcut arrows).
# Your current wallpaper picture stays; pick another one in Windows Settings if you like.
param([switch]$KeepIcons)

$ErrorActionPreference = 'Continue'
Get-CimInstance Win32_Process -Filter "Name='powershell.exe'" |
    Where-Object { $_.CommandLine -match 'LiveMoon(Pixel)?\.ps1' -and $_.ProcessId -ne $PID } |
    ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }

foreach ($lnk in @((Join-Path ([Environment]::GetFolderPath('Startup')) 'Live Moon.lnk'),
                   (Join-Path ([Environment]::GetFolderPath('Programs')) 'Live Moon Settings.lnk'))) {
    if (Test-Path -LiteralPath $lnk) { Remove-Item -LiteralPath $lnk -Force; Write-Host "removed $([IO.Path]::GetFileName($lnk))" }
}

if (-not $KeepIcons -and (Test-Path (Join-Path $PSScriptRoot 'icons\backup'))) {
    Write-Host 'Restoring your original desktop icons...'
    & (Join-Path $PSScriptRoot 'icons\Undo-MoonIcons.ps1')
}
Write-Host 'Live Moon is uninstalled. You can delete this folder now.'
