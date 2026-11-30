# Install.ps1 - start Live Moon now and every time you sign in.
#
#   powershell -ExecutionPolicy Bypass -File Install.ps1                 # animated pixel style
#   powershell -ExecutionPolicy Bypass -File Install.ps1 -Style photo    # photo style
#
# Adds a "Live Moon" shortcut to your Startup folder and "Live Moon Settings" to the
# Start menu. Nothing needs administrator rights. Remove it all with Uninstall.ps1.
param([ValidateSet('pixel', 'photo')][string]$Style = 'pixel', [switch]$NoStart)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$ps = Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe'
$ws = New-Object -ComObject WScript.Shell

function New-Shortcut([string]$path, [string]$script, [string]$description) {
    $s = $ws.CreateShortcut($path)
    $s.TargetPath = $ps
    $s.Arguments = "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$(Join-Path $root $script)`""
    $s.WorkingDirectory = $root
    $s.WindowStyle = 7
    $s.Description = $description
    $s.Save()
}

# stop any copy that is already running (e.g. switching style)
Get-CimInstance Win32_Process -Filter "Name='powershell.exe'" |
    Where-Object { $_.CommandLine -match 'LiveMoon(Pixel)?\.ps1' -and $_.ProcessId -ne $PID } |
    ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }

$script = if ($Style -eq 'photo') { 'LiveMoon.ps1' } else { 'LiveMoonPixel.ps1' }
$startup = Join-Path ([Environment]::GetFolderPath('Startup')) 'Live Moon.lnk'
New-Shortcut $startup $script 'Live Moon wallpaper'
New-Shortcut (Join-Path ([Environment]::GetFolderPath('Programs')) 'Live Moon Settings.lnk') 'Settings.ps1' 'Live Moon settings'
Write-Host "Installed ($Style style). It starts automatically when you sign in."
Write-Host "Change themes, worlds and effects from the Start menu: 'Live Moon Settings'."
Write-Host "Your desktop icons were not changed. The matching icon set is optional - see SETUP.md, step 4."

if (-not $NoStart) { Invoke-Item $startup; Write-Host 'Starting now...' }
