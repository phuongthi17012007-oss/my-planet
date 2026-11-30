# DesktopFont.ps1 - Pixelify Sans for the desktop icon names ONLY.
#
# Windows has a single "icon title font" setting shared by the desktop and File Explorer.
# This helper keeps the saved setting on your normal font, briefly switches the live value to
# Pixelify Sans WITHOUT announcing it, tells only the desktop's own windows (which then redraw
# their labels in Pixelify and keep them), and quietly switches back. File Explorer windows -
# including their navigation pane - are never told, so they keep the normal font.
#
# The desktop forgets this when it is recreated, so the helper repeats it at sign-in and
# whenever Explorer restarts. It runs at the lowest priority and sleeps in between.
# Started by Apply-MoonIcons.ps1 (Startup shortcut), stopped/removed by Undo-MoonIcons.ps1.
param([switch]$Once, [string]$Face = 'Pixelify Sans')

$ErrorActionPreference = 'Stop'
$mutex = New-Object System.Threading.Mutex($false, 'Local\LiveMoonDesktopFont')
if (-not $Once -and -not $mutex.WaitOne(0)) { return }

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

# wait for the desktop to exist and settle (at sign-in it is still being built)
while (-not ([DeskFont]::FindWindow('Progman', [NullString]::Value) -ne [IntPtr]::Zero)) { Start-Sleep -Seconds 2 }
if (-not $Once) { Start-Sleep -Seconds 8 }
Invoke-DesktopFont
if ($Once) { return }

$last = [DeskFont]::FindWindow('Progman', [NullString]::Value)
while ($true) {
    Start-Sleep -Seconds 10
    $pm = [DeskFont]::FindWindow('Progman', [NullString]::Value)
    if ($pm -ne [IntPtr]::Zero -and $pm -ne $last) {
        # Explorer restarted: the new desktop started with the normal font - redo it
        Start-Sleep -Seconds 6
        Invoke-DesktopFont
        $last = $pm
    }
}
