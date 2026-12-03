# DesktopHelper.ps1 - keeps the pixel-moon desktop looking right, by itself.
#
# 1) Icons: watches your desktop. When a NEW shortcut appears, or an app update resets a
#    shortcut's icon (installers often rewrite their desktop shortcut), it builds that app's
#    icon in the style you chose (icons\ico\style.txt, set by MoonIcons.ps1 -Build) and puts it
#    on. The original shortcut is backed up first, so Undo-MoonIcons.ps1 still restores it.
#    Shortcuts on the shared Public desktop need admin rights and are left alone.
#    Don't want an app themed? Put its name on a line in icons\skip.txt.
#
# 2) Font (unless -NoFont): Pixelify Sans for the desktop icon names ONLY. Windows has a
#    single "icon title font" setting shared by the desktop and File Explorer. This keeps the
#    saved setting on your normal font, switches the live value to Pixelify WITHOUT announcing
#    it, tells only the desktop's own windows (they redraw their labels and keep them), and
#    quietly switches back. File Explorer, including its navigation pane, is never told.
#    The desktop forgets this when Explorer restarts, so it is repeated then and at sign-in.
#
# Lowest priority; it sleeps between checks and gives its memory back to Windows.
# Started by Apply-MoonIcons.ps1 (Startup shortcut), stopped/removed by Undo-MoonIcons.ps1.
param([switch]$Once, [switch]$NoFont, [string]$Face = 'Pixelify Sans')

$ErrorActionPreference = 'Stop'
$mutex = New-Object System.Threading.Mutex($false, 'Local\MyPlanetDesktopHelper')
if (-not $Once -and -not $mutex.WaitOne(0)) { return }
$Root = $PSScriptRoot
$Log  = Join-Path $Root 'backup\apply.log'
function Write-Log($m) { try { Add-Content -LiteralPath $Log -Value "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')  helper  $m" -Encoding UTF8 } catch { } }

Add-Type @"
using System; using System.Runtime.InteropServices;
public static class DeskFont {
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)] static extern bool SPI(uint a, uint b, byte[] c, uint d);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, string l, uint f, uint t, out IntPtr r);
    public delegate bool EP(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EP cb, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder sb, int n);
    static void Notify(IntPtr w) { IntPtr r; if (w != IntPtr.Zero) SendMessageTimeout(w, 0x001A, new IntPtr(0x22), "WindowMetrics", 2, 3000, out r); }
    // WM_SETTINGCHANGE (icon title font) to the desktop's windows only: icon list, its host, Progman
    public static void NotifyDesktop()
    {
        IntPtr pm = FindWindow("Progman", null);
        IntPtr dv = FindWindowEx(pm, IntPtr.Zero, "SHELLDLL_DefView", null);
        if (dv == IntPtr.Zero)
        {   // older layout: the icon host can live in a WorkerW instead
            IntPtr w = IntPtr.Zero;
            while ((w = FindWindowEx(IntPtr.Zero, w, "WorkerW", null)) != IntPtr.Zero && dv == IntPtr.Zero)
                dv = FindWindowEx(w, IntPtr.Zero, "SHELLDLL_DefView", null);
        }
        Notify(FindWindowEx(dv, IntPtr.Zero, "SysListView32", null)); Notify(dv); Notify(pm);
    }
    // tell open File Explorer windows the (normal) font again - clears a pixel font they may
    // have cached from an older version of this helper
    public static void NotifyFolderWindows()
    {
        EnumWindows((h, l) => { var c = new System.Text.StringBuilder(64); GetClassName(h, c, 64); if (c.ToString() == "CabinetWClass") Notify(h); return true; }, IntPtr.Zero);
    }
    // SPI_SETICONTITLELOGFONT: flags 2 = tell everyone (no saving), 0 = change silently
    public static bool Set(byte[] lf, uint flags) { return SPI(0x0022, (uint)lf.Length, lf, flags); }
    [StructLayout(LayoutKind.Sequential)] struct THROTTLE { public uint Version, ControlMask, StateMask; }
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32.dll")] static extern bool SetProcessInformation(IntPtr h, int cls, ref THROTTLE t, int size);
    [DllImport("psapi.dll")] static extern bool EmptyWorkingSet(IntPtr h);
    // give unused memory back to Windows: this helper sleeps almost all the time
    public static void Trim() { GC.Collect(); GC.WaitForPendingFinalizers(); EmptyWorkingSet(GetCurrentProcess()); }
    public static void Efficiency() { THROTTLE t = new THROTTLE(); t.Version = 1; t.ControlMask = 1; t.StateMask = 1; SetProcessInformation(GetCurrentProcess(), 4, ref t, Marshal.SizeOf(typeof(THROTTLE))); }
}
"@
[DeskFont]::Efficiency()
[System.Diagnostics.Process]::GetCurrentProcess().PriorityClass = 'Idle'

function Get-NormalFont {
    # the saved setting is the user's normal font; if an older version saved Pixelify there,
    # fall back to the backup Apply-MoonIcons.ps1 made
    $lf = [byte[]](Get-ItemProperty 'HKCU:\Control Panel\Desktop\WindowMetrics').IconFont
    $face = [Text.Encoding]::Unicode.GetString($lf, 28, 64).TrimEnd([char]0)
    $bak = Join-Path $PSScriptRoot 'backup\IconFont.bin'
    if ($face -eq $Face -and (Test-Path -LiteralPath $bak)) { $lf = [IO.File]::ReadAllBytes($bak) }
    return ,$lf
}

function Invoke-DesktopFont {
    $normal = Get-NormalFont
    $pix = [byte[]]$normal.Clone()
    for ($i = 28; $i -lt 92; $i++) { $pix[$i] = 0 }
    $f = [Text.Encoding]::Unicode.GetBytes($Face)
    [Array]::Copy($f, 0, $pix, 28, [math]::Min($f.Length, 62))
    [void][DeskFont]::Set($pix, 0)        # live value -> Pixelify, announced to nobody
    [DeskFont]::NotifyDesktop()           # only the desktop redraws its labels with it
    Start-Sleep -Seconds 3                # let the desktop finish redrawing
    [void][DeskFont]::Set($normal, 0)     # quietly back to normal for everything else
    [DeskFont]::NotifyFolderWindows()     # open File Explorer windows: make sure they use the normal font
    [DeskFont]::Trim()
}


Add-Type @"
using System; using System.Runtime.InteropServices;
public static class DeskIcons { [DllImport("shell32.dll")] public static extern void SHChangeNotify(int e, uint f, IntPtr a, IntPtr b); }
"@

# ------------------------------------------------------------------ icons
function Get-ActiveDir {
    $a = Join-Path $Root 'active'
    if (-not (Test-Path -LiteralPath $a)) { return $null }
    Get-ChildItem -LiteralPath $a -Directory | Sort-Object Name | Select-Object -Last 1 | ForEach-Object FullName
}

$failed = @{}     # "name|lastWriteTime" of shortcuts whose icon could not be built: retried only if they change
function Sync-Icons {
    $active = Get-ActiveDir
    if (-not $active) { return }                                  # icon set not applied (or undone)
    $desk = [Environment]::GetFolderPath('Desktop')
    $style = 'mix'
    $sf = Join-Path $Root 'ico\style.txt'
    if (Test-Path -LiteralPath $sf) { $style = (Get-Content -LiteralPath $sf -TotalCount 1).Trim() }
    $skip = @()
    $kf = Join-Path $Root 'skip.txt'
    if (Test-Path -LiteralPath $kf) { $skip = @(Get-Content -LiteralPath $kf | ForEach-Object { $_.Trim() } | Where-Object { $_ }) }
    $sh = New-Object -ComObject Shell.Application
    $folder = $sh.Namespace($desk)
    $changed = 0
    foreach ($f in Get-ChildItem -LiteralPath $desk -Filter *.lnk -ErrorAction SilentlyContinue) {
        if ($skip -contains $f.BaseName) { continue }
        $key = "$($f.Name)|$($f.LastWriteTimeUtc.Ticks)"
        if ($failed.ContainsKey($key)) { continue }
        try {
            $link = $folder.ParseName($f.Name).GetLink
            $loc = ''; [void]$link.GetIconLocation([ref]$loc)
            if ($loc -like "$Root\active\*" -and (Test-Path -LiteralPath $loc)) { continue }   # already ours
            # new app, or an update reset the icon: back up this (original) shortcut, then theme it.
            # A shortcut that already has a moon icon from elsewhere in icons\ (e.g. icons\ico) is only
            # re-pointed: backing it up would make Undo restore a themed copy instead of the original.
            $bakDir = Join-Path $Root 'backup\shortcuts'
            New-Item -ItemType Directory -Force $bakDir | Out-Null
            if (-not ($loc -like "$Root\*")) { Copy-Item -LiteralPath $f.FullName (Join-Path $bakDir $f.Name) -Force }
            & "$env:WINDIR\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File (Join-Path $Root 'MoonIcons.ps1') `
                -Extract -Build -Only $f.BaseName -Force -Style $style *> $null
            $ico = Join-Path $Root "ico\$($f.BaseName).ico"
            if (-not (Test-Path -LiteralPath $ico)) { Write-Log "could not build an icon for $($f.Name)"; $failed[$key] = $true; continue }
            # a new file name each time: Windows caches icons by path and would keep the old picture
            $dst = Join-Path $active "$($f.BaseName).$(Get-Date -Format 'yyyyMMddHHmmss').ico"
            Copy-Item -LiteralPath $ico $dst -Force
            $before = "$($link.Path)|$($link.Arguments)"
            $link = $folder.ParseName($f.Name).GetLink
            $link.SetIconLocation($dst, 0); $link.Save()
            Get-ChildItem -LiteralPath $active -Filter "$($f.BaseName).*.ico" | Where-Object { $_.FullName -ne $dst } |
                Remove-Item -Force -ErrorAction SilentlyContinue
            $check = $folder.ParseName($f.Name).GetLink
            if ("$($check.Path)|$($check.Arguments)" -ne $before) { Write-Log "WARNING target changed for $($f.Name)" }
            Write-Log "themed $($f.Name)"
            $changed++
        } catch { Write-Log "skipped $($f.Name): $($_.Exception.Message)"; $failed[$key] = $true }
    }
    if ($changed) { [DeskIcons]::SHChangeNotify(0x08000000, 0, [IntPtr]::Zero, [IntPtr]::Zero) }
}

# ------------------------------------------------------------------ main
# wait for the desktop to exist and settle (at sign-in it is still being built)
while (-not ([DeskFont]::FindWindow('Progman', [NullString]::Value) -ne [IntPtr]::Zero)) { Start-Sleep -Seconds 2 }
if (-not $Once) { Start-Sleep -Seconds 8 }
if (-not $NoFont) { Invoke-DesktopFont }
Sync-Icons
[DeskFont]::Trim()
if ($Once) { return }

$desk = [Environment]::GetFolderPath('Desktop')
$watch = New-Object IO.FileSystemWatcher $desk, '*.lnk'
$last = [DeskFont]::FindWindow('Progman', [NullString]::Value)
$lastFull = Get-Date
while ($true) {
    # sleeps here until a shortcut on the desktop is added / changed / renamed (or 10 s pass)
    $r = $watch.WaitForChanged([IO.WatcherChangeTypes]::All, 10000)
    if (-not $r.TimedOut) {
        Start-Sleep -Seconds 4                          # let the installer / updater finish writing
        Sync-Icons; [DeskFont]::Trim()
    }
    $pm = [DeskFont]::FindWindow('Progman', [NullString]::Value)
    if ($pm -ne [IntPtr]::Zero -and $pm -ne $last) {
        # Explorer restarted: the new desktop started with the normal font - redo it
        Start-Sleep -Seconds 6
        if (-not $NoFont) { Invoke-DesktopFont }
        $last = $pm
    }
    if (((Get-Date) - $lastFull).TotalMinutes -ge 10) {   # safety net: full check every 10 minutes
        Sync-Icons; [DeskFont]::Trim(); $lastFull = Get-Date
    }
}
