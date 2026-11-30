# LiveMoonPixel.ps1 - animated pixel-art night sky with the real (NASA) moon.
#
# Draws an animated scene in a window behind your desktop icons:
# real moon phase (pixelated), nebula, twinkling stars, shooting stars,
# drifting clouds, planets and a passing satellite.
#
# Everything (theme colours, which elements are shown, how many / how fast,
# frame rate, moon size...) lives in settings.json next to this script.
# Edit it (or use Settings.ps1) and the wallpaper updates within a second.
#
# Smooth: 30 fps lined up with the screen's refresh.
# Battery-friendly: lower fps on battery / Battery Saver, paused while the PC is
# locked or a maximised / fullscreen window covers the desktop, Windows
# Efficiency mode whenever it's paused or on battery.
#
# Run:   powershell -ExecutionPolicy Bypass -File LiveMoonPixel.ps1
# Stop:  end "Windows PowerShell" in Task Manager
# Test:  -Snapshot out.png   renders one frame to a file and exits
#
# Command-line options override settings.json for that run.

param(
    [int]$Fps,
    [int]$BatteryFps,                # 0 = freeze on battery
    [int]$PixelSize,                 # screen pixels per art pixel (0 = auto, ~480 art pixels wide)
    [double]$MoonSize,               # moon diameter as a fraction of screen height
    [int]$Seed,                      # change to get a different star/cloud layout
    [string]$Theme,                  # lavender, midnight, rose, mint, sunset, mono
    [string]$Body,                   # moon (default), mercury, venus, earth, mars, jupiter, saturn, uranus, neptune
    [switch]$SouthernHemisphere,
    [switch]$NoClouds,
    [switch]$NoPlanets,
    [switch]$NoStillWallpaper,       # don't also set a still copy as the normal Windows wallpaper
    [string]$SettingsFile = (Join-Path $PSScriptRoot 'settings.json'),
    [string]$Snapshot,
    [double]$SnapshotTime = 3.0
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing, System.Web.Extensions
if (-not ('PixelMoon.Scene' -as [type])) {
    Add-Type -ReferencedAssemblies System.Windows.Forms, System.Drawing, System.Web.Extensions `
             -Path (Join-Path $PSScriptRoot 'PixelMoon.cs'), (Join-Path $PSScriptRoot 'Settings.cs'), (Join-Path $PSScriptRoot 'Planets.cs')
}

# only one copy at a time
$mutex = New-Object System.Threading.Mutex($false, 'Local\LiveMoonPixel')
if (-not $Snapshot -and -not $mutex.WaitOne(0)) { Write-Host 'LiveMoonPixel is already running.'; return }

# Keep files next to the script, NOT in AppData (packaged apps redirect AppData
# writes to a private folder that Explorer can't see).
$CacheDir = Join-Path $PSScriptRoot 'cache'
New-Item -ItemType Directory -Force $CacheDir | Out-Null
if (-not $Snapshot) { [PixelMoon.Log]::PathName = Join-Path $CacheDir 'pixel.log' }

# settings.json, then command-line overrides
$S = [PixelMoon.Settings]::Load($SettingsFile)
if ($PSBoundParameters.ContainsKey('Fps'))        { $S.Fps = $Fps }
if ($PSBoundParameters.ContainsKey('BatteryFps')) { $S.BatteryFps = $BatteryFps }
if ($PSBoundParameters.ContainsKey('PixelSize'))  { $S.PixelSize = $PixelSize }
if ($PSBoundParameters.ContainsKey('MoonSize'))   { $S.MoonSize = $MoonSize }
if ($PSBoundParameters.ContainsKey('Seed'))       { $S.Seed = $Seed }
if ($Theme)                                       { $S.Theme = $Theme.ToLowerInvariant() }
if ($Body)                                        { $S.Body = $Body.ToLowerInvariant() }
if ($SouthernHemisphere) { $S.SouthernHemisphere = $true }
if ($NoClouds)           { $S.Clouds.Enabled = $false }
if ($NoPlanets)          { $S.Planets.Enabled = $false }
if ($NoStillWallpaper)   { $S.StillWallpaper = $false }

[void][PixelMoon.Native]::SetProcessDPIAware()
$screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$px = if ($S.PixelSize -gt 0) { $S.PixelSize } else { [math]::Max(2, [int][math]::Round($screen.Width / 480)) }
if (-not $Snapshot) { [PixelMoon.Log]::Write("start, screen $($screen.Width)x$($screen.Height), pixel x$px, theme $($S.Theme)") }

$scene = New-Object PixelMoon.Scene
$scene.W = [int][math]::Ceiling($screen.Width / $px)
$scene.H = [int][math]::Ceiling($screen.Height / $px)
$scene.S = $S
$scene.Build()

$moon = New-Object PixelMoon.MoonUpdater($scene, $CacheDir, [bool]$S.SouthernHemisphere)

if ($Snapshot) {
    $moon.UpdateOnce()
    for ($t = 0.0; $t -le $SnapshotTime; $t += 0.1) { $scene.Render($t) }   # let shooting stars appear
    $bmp = $scene.ToBitmap($px)
    $bmp.Save($Snapshot, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
    Write-Host "Saved $Snapshot ($($scene.W)x$($scene.H) art pixels, x$px)"
    return
}

[PixelMoon.Native]::EfficiencyMode()
[System.Diagnostics.Process]::GetCurrentProcess().PriorityClass = 'BelowNormal'
try { $moon.UpdateOnce() } catch { [PixelMoon.Log]::Write("first moon load failed (offline?): $($_.Exception.Message)") }
$moon.Start()

$first = $true
$recent = New-Object System.Collections.Generic.List[datetime]
while ($true) {
    $form = New-Object PixelMoon.WallForm($scene, $px, $screen, $CacheDir)
    $form.Fps = $scene.S.Fps
    $form.BatteryFps = $scene.S.BatteryFps
    $form.Updater = $moon
    $form.SettingsPath = $SettingsFile
    $form.SaveStillOnStart = $first -and $scene.S.StillWallpaper
    $first = $false
    try { [System.Windows.Forms.Application]::Run($form) }
    catch { [PixelMoon.Log]::Write("window loop error: $($_.Exception.Message)"); $form.ExplorerLost = $true }
    try { $form.Dispose() } catch { }    # may already be half torn down by Windows

    if ($form.RestartRequested) {
        # a setting that changes the pixel grid / data source: start a fresh copy of this script
        $mutex.ReleaseMutex(); $mutex.Dispose()
        Start-Process powershell -WindowStyle Hidden -ArgumentList @('-NoProfile', '-WindowStyle', 'Hidden', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"", '-SettingsFile', "`"$SettingsFile`"")
        break
    }
    if (-not $form.ExplorerLost) { [PixelMoon.Log]::Write("stopped ($($form.Mode))"); break }
    [PixelMoon.Log]::Write('re-attaching to the rebuilt desktop')

    # Windows rebuilt the desktop layer: wait a moment, then re-attach.
    # Safety valve: give up if that happens more than 10 times in 2 minutes.
    $now = Get-Date
    $recent.Add($now); $recent.RemoveAll({ param($d) $d -lt $now.AddMinutes(-2) }) | Out-Null
    if ($recent.Count -gt 10) { [PixelMoon.Log]::Write('desktop keeps being rebuilt - giving up'); break }
    Start-Sleep -Seconds 3
}
