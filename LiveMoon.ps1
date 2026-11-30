# LiveMoon.ps1 - live moon wallpaper (photo style) using NASA's Dial-a-Moon data.
#
# NASA publishes one real moon image per hour (phase + libration + size). The moon
# fades from this hour's image into the next hour's as the hour goes by, over:
#   - a sky that follows your local time (night / dawn / day / dusk)      photo.skyByTime
#   - a star field with a faint Milky Way                                  photo.stars
#   - earthshine: the dark part of the moon faintly visible                photo.earthshine
#   - an info panel: phase, % lit, age, distance, next full / new moon     photo.info
#   - special events: supermoon, micromoon, lunar eclipse                  photo.events
# Each can be switched off in settings.json ("photo" section) or Settings.ps1.
#
# Battery-friendly: only re-sets the wallpaper when the picture would actually look
# different, slows down on battery, skips work while locked, Efficiency mode, small JPEGs.
#
# Run:   powershell -ExecutionPolicy Bypass -File LiveMoon.ps1
# Test:  -Snapshot out.jpg [-SnapshotHour 18.5]   renders one picture and exits

param(
    [int]$IntervalSeconds = 5,          # how often to check (plugged in)
    [int]$BatteryIntervalSeconds = 60,  # how often to check on battery
    [double]$MoonSize,                  # moon height as a fraction of screen height (default: settings)
    [switch]$SouthernHemisphere,
    [string]$Body,                      # moon (default) or a planet; default: settings.json
    [string]$SettingsFile = (Join-Path $PSScriptRoot 'settings.json'),
    [string]$Snapshot,
    [double]$SnapshotHour = -1,
    [string]$SnapshotUtc               # test: render a given UTC time, e.g. 2026-12-06T12:00
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing, System.Windows.Forms, System.Web.Extensions
if (-not ('PhotoMoon.Photo' -as [type])) {
    Add-Type -ReferencedAssemblies System.Drawing, System.Windows.Forms, System.Web.Extensions `
             -Path (Join-Path $PSScriptRoot 'PixelMoon.cs'), (Join-Path $PSScriptRoot 'Settings.cs'), (Join-Path $PSScriptRoot 'PhotoMoon.cs'), (Join-Path $PSScriptRoot 'Planets.cs')
}
[void][PixelMoon.Native]::SetProcessDPIAware()
if (-not $Snapshot) {
    [PixelMoon.Native]::EfficiencyMode()
    [System.Diagnostics.Process]::GetCurrentProcess().PriorityClass = 'Idle'
}

# Keep files next to the script, NOT in AppData: packaged apps (e.g. the Claude
# desktop app) silently redirect AppData writes to a private folder Explorer
# can't see, which makes the wallpaper go black.
$CacheDir = Join-Path $PSScriptRoot 'cache'
New-Item -ItemType Directory -Force $CacheDir | Out-Null

$jpegCodec  = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'
$jpegParams = New-Object System.Drawing.Imaging.EncoderParameters 1
$jpegParams.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), 92L

$FullMoonHour = [datetime]::new(2026, 11, 24, 14, 0, 0)    # a full moon: texture for earthshine
$scaled = @{}   # "yyyy-MM-ddTHH|size" -> moon Bitmap scaled to the on-screen size
$infoCache = @{}

function Get-MoonData([datetime]$utcHour) {
    # json (phase, age, distance, diameter...) + jpg for this hour, cached in cache\
    $stamp = $utcHour.ToString('yyyy-MM-ddTHH', [Globalization.CultureInfo]::InvariantCulture)
    $k = $stamp + $(if ($script:South) { '_s' })
    if ($infoCache.ContainsKey($k)) { return $infoCache[$k] }
    $file = Join-Path $CacheDir "moon_$k.jpg"; $js = Join-Path $CacheDir "moon_$k.json"
    if (-not (Test-Path $js)) {
        # curl.exe (built into Windows 10/11) handles NASA's TLS; PowerShell 5.1 often can't
        $json = & curl.exe -s -f -m 30 "https://svs.gsfc.nasa.gov/api/dialamoon/$($stamp):00"
        if ($LASTEXITCODE -ne 0) { throw "NASA API request failed (curl exit $LASTEXITCODE)" }
        [IO.File]::WriteAllText($js, ($json -join "`n"))
    }
    $info = Get-Content -Raw $js | ConvertFrom-Json
    if (-not (Test-Path $file)) {
        $url = if ($script:South) { $info.su_image.url } else { $info.image.url }
        & curl.exe -s -f -m 60 -o "$file.part" ($url -replace '^http:', 'https:')
        if ($LASTEXITCODE -ne 0) { Remove-Item "$file.part" -ErrorAction SilentlyContinue; throw "Image download failed (curl exit $LASTEXITCODE)" }
        Move-Item -Force "$file.part" $file
        [PixelMoon.MoonUpdater]::PruneCache($CacheDir)    # NASA files older than 3 days are deleted
    }
    $d = [pscustomobject]@{ Info = $info; File = $file }
    $infoCache[$k] = $d
    return $d
}

function Get-MoonFrame([datetime]$utcHour, [int]$size) {
    $d = Get-MoonData $utcHour
    $key = "$($d.File)|$size"
    if ($scaled.ContainsKey($key)) { return $scaled[$key] }
    # scale once per hour (the expensive part), not on every update
    $src = [System.Drawing.Image]::FromFile($d.File)
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp); $g.InterpolationMode = 'HighQualityBicubic'
    $g.DrawImage($src, 0, 0, $size, $size); $g.Dispose(); $src.Dispose()
    $scaled[$key] = $bmp
    if ($scaled.Count -gt 6) {        # keep memory small
        foreach ($k in @($scaled.Keys | Select-Object -First ($scaled.Count - 6))) { if ($k -notlike "*$($FullMoonHour.ToString('yyyy-MM-ddTHH'))*") { $scaled[$k].Dispose(); $scaled.Remove($k) } }
    }
    return $bmp
}

function Get-PhaseText($info) {
    $age = [double]$info.age; $lit = [double]$info.phase; $synodic = 29.530589
    $dot = [string][char]0x00B7     # "middle dot" (written by code: this file is read as ANSI)
    # phase name from how much is lit, plus whether it is growing (waxing) or shrinking (waning)
    $waxing = $age -lt ($synodic / 2)
    $name = if ($lit -lt 3) { 'New Moon' } elseif ($lit -gt 97) { 'Full Moon' } `
            elseif ($lit -lt 45) { $(if ($waxing) { 'Waxing Crescent' } else { 'Waning Crescent' }) } `
            elseif ($lit -le 55) { $(if ($waxing) { 'First Quarter' } else { 'Last Quarter' }) } `
            else { $(if ($waxing) { 'Waxing Gibbous' } else { 'Waning Gibbous' }) }
    $toFull = (14.765 - $age + $synodic) % $synodic; $toNew = ($synodic - $age) % $synodic
    function When($days) { if ($days -lt 1) { "in $([int][math]::Round($days * 24)) hours" } elseif ($days -lt 1.5) { 'tomorrow' } else { "in $([int][math]::Round($days)) days" } }
    $next = if ($toFull -lt $toNew) { "Full moon $(When $toFull)  $dot  new moon $(When $toNew)" } else { "New moon $(When $toNew)  $dot  full moon $(When $toFull)" }
    $lines = @(
        ("{0:0}% lit  {2}  {1:0.0} days old" -f $lit, $age, $dot),
        ("{0:N0} km from Earth" -f [double]$info.distance),
        $next)
    $event = $null
    if ([double]$info.obscuration -gt 0) { $event = 'Lunar eclipse in progress' }
    elseif ($lit -gt 97 -and [double]$info.distance -lt 362000) { $event = 'Supermoon tonight' }
    elseif ($lit -gt 97 -and [double]$info.distance -gt 405000) { $event = 'Micromoon tonight' }
    elseif ($lit -gt 98) { $event = 'Full moon tonight' }
    elseif ($lit -lt 2) { $event = 'New moon - darkest skies of the month' }
    return [pscustomobject]@{ Name = $name; Lines = $lines; Event = $event }
}

function Get-PlanetText($pl, $geo) {
    $dot = [string][char]0x00B7; $deg = [string][char]0x00B0
    $l1 = if ($pl.Key -eq 'earth') { "{0:0}% lit  $dot  {1:N0} km from the Moon" -f $geo.Illum, ($geo.RangeAu * 149597870.7) }
          else { "{0:0}% lit  $dot  {1:0.00} AU ({2:N0} million km) from Earth" -f $geo.Illum, $geo.RangeAu, ($geo.RangeAu * 149.5978707) }
    $l2 = if ($pl.Key -eq 'earth') { 'Seen from the Moon' }
          else { "{0} sky  $dot  {1:0}$deg from the Sun" -f $(if ($geo.Evening) { 'Evening' } else { 'Morning' }), $geo.Elongation }
    $event = $null
    if ($pl.Key -ne 'earth') {
        if ($geo.Elongation -gt 170) { $event = 'At opposition - closest and brightest' }
        elseif ($geo.Elongation -lt 6) { $event = "Hidden in the Sun's glare" }
    }
    return [pscustomobject]@{ Name = $pl.Name; Lines = @($l1, $l2, $pl.Fact); Event = $event }
}

$planetTex = @{}
function Get-PlanetTextures($pl) {
    if ($planetTex.Key -ne $pl.Key) {
        $td = Join-Path $PSScriptRoot 'textures'
        $script:planetTex = @{
            Key    = $pl.Key
            Tex    = [PixelMoon.Planets]::Load((Join-Path $td $pl.Texture), 2048)
            Ring   = if ($pl.HasRing) { [PixelMoon.Planets]::Load((Join-Path $td '2k_saturn_ring_alpha.png'), 2048) } else { $null }
            Clouds = if ($pl.CloudTexture) { [PixelMoon.Planets]::Load((Join-Path $td $pl.CloudTexture), 2048) } else { $null }
        }
    }
    return $script:planetTex
}

function Set-Wallpaper([string]$path) {
    $k = 'HKCU:\Control Panel\Desktop'
    Set-ItemProperty $k WallpaperStyle '10'; Set-ItemProperty $k TileWallpaper '0'
    [void][PixelMoon.Native]::SystemParametersInfo(20, 0, $path, 3)
}

$S = $null; $settingsStamp = $null
$background = $null; $bgKey = ''
$lastShown = ''; $flip = 0
if (-not $Snapshot) { Write-Host 'LiveMoon (photo) running. Close this window to stop.' }

while ($true) {
    $wait = $IntervalSeconds
    try {
        # settings: re-read only when settings.json changes
        $stamp = if (Test-Path $SettingsFile) { (Get-Item $SettingsFile).LastWriteTimeUtc } else { $null }
        if ($null -eq $S -or $stamp -ne $settingsStamp) { $S = [PixelMoon.Settings]::Load($SettingsFile); $settingsStamp = $stamp; $bgKey = ''; $lastShown = '' }
        if ($Body) { $S.Body = $Body.ToLowerInvariant() }
        $script:South = [bool]$SouthernHemisphere -or $S.SouthernHemisphere
        $size01 = if ($PSBoundParameters.ContainsKey('MoonSize')) { $MoonSize } else { $S.PhotoMoonSize }
        if ([PixelMoon.Native]::SavingPower()) { $wait = $BatteryIntervalSeconds }

        # skip all work while the PC is locked (lock screen covers the desktop)
        if ($Snapshot -or -not (Get-Process LogonUI -ErrorAction SilentlyContinue)) {
            $scr = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $w = $scr.Width; $h = $scr.Height
            $now   = if ($SnapshotUtc) { [datetime]::Parse($SnapshotUtc, [Globalization.CultureInfo]::InvariantCulture) } else { [datetime]::UtcNow }
            $hour  = [datetime]::new($now.Year, $now.Month, $now.Day, $now.Hour, 0, 0)
            $alpha = [int][math]::Round(($now - $hour).TotalSeconds / 3600.0 * 255)   # 0..255
            $local = if ($SnapshotHour -ge 0) { $SnapshotHour } else { (Get-Date).TimeOfDay.TotalHours }
            $skyBucket = [int]($local * 6)                                             # sky re-drawn every 10 min
            $isPlanet = [PixelMoon.Planets]::IsPlanet($S.Body)
            if ($isPlanet) {
                $pl  = [PixelMoon.Planets]::Get($S.Body)
                $geo = [PixelMoon.Planets]::Geometry($pl, $now, $CacheDir)
                $txt = Get-PlanetText $pl $geo
                # redraw when it has turned a quarter degree (Jupiter: about every 25 s)
                $state = "$($S.Body)|$([math]::Round($geo.ObsLon * 4))|$([math]::Round($geo.Illum, 1))|${w}x$h|$skyBucket|$($txt.Lines -join '|')|$($txt.Event)"
            } else {
                $info = (Get-MoonData $hour).Info
                $txt = Get-PhaseText $info
                $state = "$hour|$alpha|${w}x$h|$skyBucket|$($txt.Lines -join '|')|$($txt.Event)"
            }

            if ($state -ne $lastShown) {    # only touch the wallpaper if it would look different
                $key = "${w}x$h|$skyBucket|$($S.PhotoSky.Enabled)|$($S.PhotoStars.Enabled)|$($S.PhotoStars.Amount)"
                if ($key -ne $bgKey) {
                    if ($background) { $background.Dispose() }
                    $background = [PhotoMoon.Photo]::Background($w, $h, $local, 7, $S.PhotoSky.Enabled, $S.PhotoStars.Enabled, $S.PhotoStars.Amount)
                    $bgKey = $key
                }
                $size = [int]($h * $size01)
                if ($isPlanet) {
                    $canvas = $background.Clone((New-Object System.Drawing.Rectangle 0, 0, $w, $h), [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
                    $t = Get-PlanetTextures $pl
                    $R = [int]($size / 2.0 * $pl.DisplayScale)
                    $spr = [PixelMoon.Planets]::Render($pl, $t.Tex, $t.Ring, $t.Clouds, $geo, $R, $false, 0xc8d2ff, 1.0)
                    $bmp = [PixelMoon.Planets]::ToBitmap($spr)
                    $g = [System.Drawing.Graphics]::FromImage($canvas)
                    $g.DrawImageUnscaled($bmp, [int](($w - $bmp.Width) / 2), [int](($h - $bmp.Height) / 2))
                    $g.Dispose(); $bmp.Dispose()
                } else {
                $a = Get-MoonFrame $hour $size
                $b = Get-MoonFrame $hour.AddHours(1) $size
                $full = if ($S.PhotoEarthshine.Enabled) { Get-MoonFrame $FullMoonHour $size } else { $null }
                $rDisc = $size / 730.0 * 346.0 * [double]$info.diameter / 1986.2
                $lit = [double]$info.phase / 100.0
                # earthshine is strongest around new moon (Earth is "full" as seen from the moon)
                $earth = 0.16 * [math]::Pow(1 - $lit, 1.5) * $S.PhotoEarthshine.Amount

                $canvas = $background.Clone((New-Object System.Drawing.Rectangle 0, 0, $w, $h), [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
                $ox = [int](($w - $size) / 2); $oy = [int](($h - $size) / 2)
                $g = [System.Drawing.Graphics]::FromImage($canvas)
                [PhotoMoon.Photo]::Glow($g, $ox + $size / 2.0, $oy + $size / 2.0, $rDisc, $lit, 1.0)
                $g.Dispose()
                [PhotoMoon.Photo]::Moon($canvas, $a, $b, $full, $alpha / 255.0, $ox, $oy, $rDisc, $earth)
                }
                if ($S.PhotoInfo.Enabled) {
                    $g = [System.Drawing.Graphics]::FromImage($canvas)
                    $ev = if ($S.PhotoEvents.Enabled) { $txt.Event } else { $null }
                    [PhotoMoon.Photo]::Info($g, $w, $h, $txt.Name, [string[]]$txt.Lines, $ev)
                    $g.Dispose()
                }

                if ($Snapshot) { $canvas.Save($Snapshot, $jpegCodec, $jpegParams); $canvas.Dispose(); Write-Host "Saved $Snapshot"; return }
                # alternate file names: Windows ignores a "new" wallpaper with the same path
                $flip = 1 - $flip
                $out = Join-Path $CacheDir "wallpaper_$flip.jpg"
                $canvas.Save($out, $jpegCodec, $jpegParams); $canvas.Dispose()
                Set-Wallpaper $out
                $lastShown = $state
                Write-Host ("{0:HH:mm:ss}  {1}  {2:P0} toward next hour" -f (Get-Date), $txt.Name, ($alpha / 255))
            }
        }
    }
    catch {
        if ($Snapshot) { throw }
        Write-Warning "Update failed: $($_.Exception.Message) - retrying in 60 s"
        $wait = [math]::Max($wait, 60)    # don't hammer NASA / the network when offline
    }
    Start-Sleep -Seconds $wait
}
