# Apply-MoonIcons.ps1 - put the pixel-moon icons on the desktop (with a full backup).
# Undo everything with Undo-MoonIcons.ps1.
#
#   powershell -ExecutionPolicy Bypass -File Apply-MoonIcons.ps1
#
# The parts that need administrator rights (shared Public desktop shortcuts, removing the
# shortcut arrows) run in a second, elevated step: Windows asks you to approve it.
param([switch]$AdminPart, [switch]$NoAdmin, [string]$Stamp, [switch]$NoDesktopFont)   # -NoDesktopFont: keep the normal font for icon names

$ErrorActionPreference = 'Stop'
$Root      = $PSScriptRoot
$BackupDir = Join-Path $Root 'backup'
$Log       = Join-Path $BackupDir 'apply.log'
New-Item -ItemType Directory -Force $BackupDir | Out-Null
function Write-Log($m) { $line = "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')  $m"; Add-Content -LiteralPath $Log -Value $line -Encoding UTF8; Write-Host $line }

# Windows caches icons by file path, so every apply uses a fresh copy of ico\ in
# active\<stamp>\ - otherwise rebuilt icons would keep showing the old cached images.
if (-not $Stamp) { $Stamp = Get-Date -Format 'yyyyMMdd-HHmmss' }
$IcoDir = Join-Path $Root "active\$Stamp"
if (-not $AdminPart) {
    New-Item -ItemType Directory -Force $IcoDir | Out-Null
    Copy-Item (Join-Path $Root 'ico\*.ico') $IcoDir -Force
}

Add-Type @"
using System; using System.Runtime.InteropServices;
public static class MoonSys {
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool SystemParametersInfo(uint a, uint b, byte[] c, uint d);   // W = Unicode LOGFONT
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] public static extern int AddFontResource(string f);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] public static extern bool RemoveFontResource(string f);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint t, out IntPtr r);
    [DllImport("shell32.dll")] static extern void SHChangeNotify(int e, uint f, IntPtr a, IntPtr b);
    public static bool SetIconFont(byte[] lf) { return SystemParametersInfo(0x0022, (uint)lf.Length, lf, 3); }   // SPI_SETICONTITLELOGFONT
    public static void FontsChanged() { IntPtr r; SendMessageTimeout(new IntPtr(0xffff), 0x001D, IntPtr.Zero, IntPtr.Zero, 2, 2000, out r); }
    public static void RefreshIcons() { SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); }               // SHCNE_ASSOCCHANGED
}
"@

function Set-ShortcutIcon([string]$lnk, [string]$ico) {
    # The shell's own shortcut editor changes only the icon. (WScript.Shell can't read some
    # shortcuts - e.g. Chrome profile ones - and saving through it would wipe their target.)
    $sh = New-Object -ComObject Shell.Application
    $link = $sh.Namespace([IO.Path]::GetDirectoryName($lnk)).ParseName([IO.Path]::GetFileName($lnk)).GetLink
    $before = "$($link.Path)|$($link.Arguments)"
    $link.SetIconLocation($ico, 0)
    $link.Save()
    $check = $sh.Namespace([IO.Path]::GetDirectoryName($lnk)).ParseName([IO.Path]::GetFileName($lnk)).GetLink
    if ("$($check.Path)|$($check.Arguments)" -ne $before) { throw "target changed while saving $lnk" }
}

# ------------------------------------------------------------------ elevated part
if ($AdminPart) {
    $pubBackup = Join-Path $BackupDir 'public'
    New-Item -ItemType Directory -Force $pubBackup | Out-Null
    $pub = [Environment]::GetFolderPath('CommonDesktopDirectory')
    foreach ($lnk in Get-ChildItem -LiteralPath $pub -Filter *.lnk) {
        $ico = Join-Path $IcoDir ($lnk.BaseName + '.ico')
        if (-not (Test-Path -LiteralPath $ico)) { continue }
        $copy = Join-Path $pubBackup $lnk.Name
        if (-not (Test-Path -LiteralPath $copy)) { Copy-Item -LiteralPath $lnk.FullName $copy }
        Set-ShortcutIcon $lnk.FullName $ico
        Write-Log "public shortcut icon set: $($lnk.Name)"
    }

    # shortcut arrows: point the overlay at a fully transparent icon
    $key = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons'
    $state = Join-Path $BackupDir 'arrow.json'
    if (-not (Test-Path -LiteralPath $state)) {
        $old = $null; $existed = Test-Path $key
        if ($existed) { $old = (Get-ItemProperty $key -ErrorAction SilentlyContinue).'29' }
        @{ KeyExisted = $existed; Old29 = $old } | ConvertTo-Json | Set-Content -LiteralPath $state -Encoding UTF8
    }
    # Windows' own built-in empty icon. (Custom blank .ico files get drawn as black squares by
    # the shortcut-overlay layer on this Windows build, whatever their format.)
    if (-not (Test-Path $key)) { New-Item $key -Force | Out-Null }
    Set-ItemProperty $key '29' "$env:WINDIR\System32\shell32.dll,-50"
    Remove-Item (Join-Path $env:ProgramData 'MoonIcons') -Recurse -Force -ErrorAction SilentlyContinue
    Write-Log 'shortcut arrows removed'
    [MoonSys]::RefreshIcons()
    return
}

# ------------------------------------------------------------------ user part
Write-Log '--- apply start'
$desk = [Environment]::GetFolderPath('Desktop')
$lnkBackup = Join-Path $BackupDir 'shortcuts'
New-Item -ItemType Directory -Force $lnkBackup | Out-Null

# .exe files on the desktop (installers etc.) can't get a custom icon in Windows; they are left as they are.
$moved = @()

# 2) personal desktop shortcuts (each .lnk is copied to backup\shortcuts first)
foreach ($lnk in Get-ChildItem -LiteralPath $desk -Filter *.lnk) {
    $ico = Join-Path $IcoDir ($lnk.BaseName + '.ico')
    if (-not (Test-Path -LiteralPath $ico)) { Write-Log "no icon for $($lnk.Name) - left as is"; continue }
    $copy = Join-Path $lnkBackup $lnk.Name
    $isNew = $moved | Where-Object { $_.Shortcut -eq $lnk.FullName }
    if (-not $isNew -and -not (Test-Path -LiteralPath $copy)) { Copy-Item -LiteralPath $lnk.FullName $copy }
    Set-ShortcutIcon $lnk.FullName $ico
    Write-Log "icon set: $($lnk.Name)"
}

# 3) Recycle Bin and This PC (per-user override of their icons)
$clsids = @{ 'Recycle Bin' = '{645FF040-5081-101B-9F08-00AA002F954E}'; 'This PC' = '{20D04FE0-3AEA-1069-A2D8-08002B30309D}' }
foreach ($n in $clsids.Keys) {
    $regPath = "HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\CLSID\$($clsids[$n])\DefaultIcon"
    $psPath = "Registry::HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\CLSID\$($clsids[$n])\DefaultIcon"
    $exp = Join-Path $BackupDir "$n.reg"
    $flag = Join-Path $BackupDir "$n.absent"
    if (-not (Test-Path -LiteralPath $exp) -and -not (Test-Path -LiteralPath $flag)) {
        if (Test-Path $psPath) { & reg.exe export $regPath $exp /y | Out-Null } else { New-Item -ItemType File $flag | Out-Null }
    }
    if (-not (Test-Path $psPath)) { New-Item $psPath -Force | Out-Null }
    $ico = "$(Join-Path $IcoDir "$n.ico"),0"
    Set-ItemProperty $psPath '(default)' $ico
    if ($n -eq 'Recycle Bin') { Set-ItemProperty $psPath 'empty' $ico; Set-ItemProperty $psPath 'full' $ico }
    Write-Log "icon set: $n"
}

if (-not $NoDesktopFont) {
    # 4) Pixelify Sans for icon names (installed for this user only)
    $fontSrc = Join-Path $Root 'font\PixelifySans.ttf'
    $fontDir = Join-Path $env:LOCALAPPDATA 'Microsoft\Windows\Fonts'
    $fontDst = Join-Path $fontDir 'PixelifySans.ttf'
    New-Item -ItemType Directory -Force $fontDir | Out-Null
    if (-not (Test-Path -LiteralPath $fontDst)) { Copy-Item -LiteralPath $fontSrc $fontDst }
    Set-ItemProperty 'HKCU:\Software\Microsoft\Windows NT\CurrentVersion\Fonts' 'Pixelify Sans (TrueType)' $fontDst
    [void][MoonSys]::AddFontResource($fontDst)
    [MoonSys]::FontsChanged()

    $wm = 'HKCU:\Control Panel\Desktop\WindowMetrics'
    $fontBackup = Join-Path $BackupDir 'IconFont.bin'
    $lf = [byte[]](Get-ItemProperty $wm).IconFont
    if (-not (Test-Path -LiteralPath $fontBackup)) { [IO.File]::WriteAllBytes($fontBackup, $lf) }
    # Keep the saved Windows setting on the normal font (so File Explorer is unchanged) and let the
    # DesktopFont helper give ONLY the desktop icon names Pixelify Sans, at every sign-in.
    $orig = [byte[]][IO.File]::ReadAllBytes($fontBackup)
    Set-ItemProperty $wm 'IconFont' ([byte[]]$orig)
    Write-Log 'desktop icon names: Pixelify Sans (File Explorer keeps the normal font)'
} else { Write-Log "icon names keep the normal font (-NoDesktopFont)" }

# 5) DesktopHelper at every sign-in: themes new apps / apps whose update reset their icon,
#    and (unless -NoDesktopFont) gives the desktop icon names the pixel font
$helper = Join-Path $Root 'DesktopHelper.ps1'
$hArgs = "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$helper`"" + $(if ($NoDesktopFont) { ' -NoFont' } else { '' })
$ws = New-Object -ComObject WScript.Shell
$s = $ws.CreateShortcut((Join-Path ([Environment]::GetFolderPath('Startup')) 'My Planet Desktop Helper.lnk'))
$s.TargetPath = "$env:WINDIR\System32\WindowsPowerShell\v1.0\powershell.exe"
$s.Arguments = $hArgs; $s.WindowStyle = 7; $s.Description = 'My Planet: theme new desktop apps, desktop icon font'; $s.Save()
Get-CimInstance Win32_Process -Filter "Name='powershell.exe'" | Where-Object { $_.CommandLine -match 'DesktopHelper\.ps1|DesktopFont\.ps1' } |
    ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
Remove-Item -LiteralPath (Join-Path ([Environment]::GetFolderPath('Startup')) 'My Planet Desktop Font.lnk') -ErrorAction SilentlyContinue   # older version
Start-Process "$env:WINDIR\System32\WindowsPowerShell\v1.0\powershell.exe" -WindowStyle Hidden -ArgumentList $hArgs
Write-Log 'DesktopHelper started (new apps get moon icons automatically)'


[MoonSys]::RefreshIcons()
Start-Process -FilePath "$env:WINDIR\System32\ie4uinit.exe" -ArgumentList '-show' -WindowStyle Hidden -Wait
Write-Log 'user part done'

# 5) admin part: Windows asks for approval
if (-not $NoAdmin) {
    Write-Log 'asking for admin approval (Public shortcuts + shortcut arrows)'
    try {
        $p = Start-Process powershell -Verb RunAs -PassThru -Wait -WindowStyle Hidden -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"", '-AdminPart', '-Stamp', $Stamp)
        Write-Log "admin part finished (exit $($p.ExitCode))"
    } catch { Write-Log "admin part skipped: $($_.Exception.Message)" }
    [MoonSys]::RefreshIcons()
}
# drop older icon copies (keep this one)
Get-ChildItem (Join-Path $Root 'active') -Directory | Where-Object { $_.Name -ne $Stamp } | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
Write-Log "--- apply done (icons in active\$Stamp)"
