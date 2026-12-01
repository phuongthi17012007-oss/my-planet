# Undo-MoonIcons.ps1 - put every desktop icon, the name font, the installers and the
# shortcut arrows back exactly as they were before Apply-MoonIcons.ps1.
#
#   powershell -ExecutionPolicy Bypass -File Undo-MoonIcons.ps1
param([switch]$AdminPart)

$ErrorActionPreference = 'Continue'
$Root      = $PSScriptRoot
$BackupDir = Join-Path $Root 'backup'
$Log       = Join-Path $BackupDir 'apply.log'
function Write-Log($m) { $line = "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')  UNDO  $m"; Add-Content -LiteralPath $Log -Value $line -Encoding UTF8; Write-Host $line }
if (-not (Test-Path -LiteralPath $BackupDir)) { Write-Host 'Nothing to undo (no backup folder).'; return }

Add-Type @"
using System; using System.Runtime.InteropServices;
public static class MoonSysU {
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool SystemParametersInfo(uint a, uint b, byte[] c, uint d);   // W = Unicode LOGFONT
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] public static extern bool RemoveFontResource(string f);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint t, out IntPtr r);
    [DllImport("shell32.dll")] static extern void SHChangeNotify(int e, uint f, IntPtr a, IntPtr b);
    public static bool SetIconFont(byte[] lf) { return SystemParametersInfo(0x0022, (uint)lf.Length, lf, 3); }
    public static void FontsChanged() { IntPtr r; SendMessageTimeout(new IntPtr(0xffff), 0x001D, IntPtr.Zero, IntPtr.Zero, 2, 2000, out r); }
    public static void RefreshIcons() { SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); }
}
"@

if ($AdminPart) {
    $pub = [Environment]::GetFolderPath('CommonDesktopDirectory')
    $pubBackup = Join-Path $BackupDir 'public'
    if (Test-Path -LiteralPath $pubBackup) {
        foreach ($f in Get-ChildItem -LiteralPath $pubBackup -Filter *.lnk) {
            Copy-Item -LiteralPath $f.FullName (Join-Path $pub $f.Name) -Force
            Write-Log "public shortcut restored: $($f.Name)"
        }
    }
    $state = Join-Path $BackupDir 'arrow.json'
    if (Test-Path -LiteralPath $state) {
        $a = Get-Content -Raw -LiteralPath $state | ConvertFrom-Json
        $key = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons'
        if ($null -ne $a.Old29) { Set-ItemProperty $key '29' $a.Old29 }
        elseif ($a.KeyExisted) { Remove-ItemProperty $key '29' -ErrorAction SilentlyContinue }
        else { Remove-Item $key -Recurse -ErrorAction SilentlyContinue }
        Remove-Item (Join-Path $env:ProgramData 'MoonIcons') -Recurse -ErrorAction SilentlyContinue
        Write-Log 'shortcut arrows restored'
    }
    [MoonSysU]::RefreshIcons()
    return
}

Write-Log '--- undo start'
$desk = [Environment]::GetFolderPath('Desktop')

# personal shortcuts: put the original .lnk files back
$lnkBackup = Join-Path $BackupDir 'shortcuts'
if (Test-Path -LiteralPath $lnkBackup) {
    foreach ($f in Get-ChildItem -LiteralPath $lnkBackup -Filter *.lnk) {
        Copy-Item -LiteralPath $f.FullName (Join-Path $desk $f.Name) -Force
        Write-Log "restored: $($f.Name)"
    }
}

# installers back onto the desktop, remove their shortcuts
$movedFile = Join-Path $BackupDir 'installers.json'
if (Test-Path -LiteralPath $movedFile) {
    foreach ($m in @(Get-Content -Raw -LiteralPath $movedFile | ConvertFrom-Json)) {
        if (Test-Path -LiteralPath $m.To) { Move-Item -LiteralPath $m.To $m.From -Force; Write-Log "moved back: $($m.From)" }
        if (Test-Path -LiteralPath $m.Shortcut) { Remove-Item -LiteralPath $m.Shortcut -Force }
    }
}

# Recycle Bin / This PC
$clsids = @{ 'Recycle Bin' = '{645FF040-5081-101B-9F08-00AA002F954E}'; 'This PC' = '{20D04FE0-3AEA-1069-A2D8-08002B30309D}' }
foreach ($n in $clsids.Keys) {
    $psPath = "Registry::HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\CLSID\$($clsids[$n])\DefaultIcon"
    $exp = Join-Path $BackupDir "$n.reg"; $flag = Join-Path $BackupDir "$n.absent"
    if (Test-Path -LiteralPath $exp) { Remove-Item $psPath -Recurse -ErrorAction SilentlyContinue; & reg.exe import $exp 2>$null | Out-Null; Write-Log "restored: $n" }
    elseif (Test-Path -LiteralPath $flag) { Remove-Item $psPath -Recurse -ErrorAction SilentlyContinue; Write-Log "restored: $n" }
}

# stop the desktop-font helper and remove its Startup shortcut
Get-CimInstance Win32_Process -Filter "Name='powershell.exe'" | Where-Object { $_.CommandLine -match 'DesktopHelper\.ps1|DesktopFont\.ps1' } |
    ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
foreach ($n in 'My Planet Desktop Helper.lnk', 'My Planet Desktop Font.lnk') {
    Remove-Item -LiteralPath (Join-Path ([Environment]::GetFolderPath('Startup')) $n) -ErrorAction SilentlyContinue
}

# icon-name font back to the original, then remove Pixelify Sans
$fontBackup = Join-Path $BackupDir 'IconFont.bin'
if (Test-Path -LiteralPath $fontBackup) {
    $lf = [IO.File]::ReadAllBytes($fontBackup)
    Set-ItemProperty 'HKCU:\Control Panel\Desktop\WindowMetrics' 'IconFont' ([byte[]]$lf)
    [void][MoonSysU]::SetIconFont($lf)
    Write-Log 'icon-name font restored'
}
$fontDst = Join-Path $env:LOCALAPPDATA 'Microsoft\Windows\Fonts\PixelifySans.ttf'
Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows NT\CurrentVersion\Fonts' 'Pixelify Sans (TrueType)' -ErrorAction SilentlyContinue
if (Test-Path -LiteralPath $fontDst) { [void][MoonSysU]::RemoveFontResource($fontDst); Remove-Item -LiteralPath $fontDst -Force -ErrorAction SilentlyContinue }
[MoonSysU]::FontsChanged()

# admin part (Public shortcuts + arrows), only if it was applied
if ((Test-Path -LiteralPath (Join-Path $BackupDir 'public')) -or (Test-Path -LiteralPath (Join-Path $BackupDir 'arrow.json'))) {
    try { Start-Process powershell -Verb RunAs -Wait -WindowStyle Hidden -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"", '-AdminPart') }
    catch { Write-Log "admin undo skipped: $($_.Exception.Message)" }
}

[MoonSysU]::RefreshIcons()
Start-Process -FilePath "$env:WINDIR\System32\ie4uinit.exe" -ArgumentList '-show' -WindowStyle Hidden -Wait
# keep the backup folder renamed (not deleted) so a second apply starts fresh
Rename-Item -LiteralPath $BackupDir ("backup-undone-" + (Get-Date -Format 'yyyyMMdd-HHmmss'))
Write-Host 'Undo complete.'
