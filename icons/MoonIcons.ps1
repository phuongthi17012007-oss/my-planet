# MoonIcons.ps1 - turn your desktop icons into a matching pixel-moon set.
#
#   1) -Extract   read the icon of everything on your desktop into icons\src\
#   2) -Preview   render icons\preview\sheet.png and desktop.png (nothing changes)
#   3) -Build     write the .ico files into icons\ico\
#   4) Apply-MoonIcons.ps1 puts them on the desktop (with a backup);
#      Undo-MoonIcons.ps1 puts everything back.
#
#   -Style mix     glowing frame per app group + twinkles, pastel pixel logo inside (default)
#   -Style pack    frameless pastel pixel icons with a dark outline
#   -Style frame   glowing frames with moon-toned logos
#
#   -Only "App A","App B"   limit -Extract / -Build to these desktop items (used by DesktopHelper.ps1
#                           to theme a new or updated app by itself); -Force re-reads their icons
#
# Apps are grouped by name (see $Rules); each group has its own frame shape.
param([switch]$Extract, [switch]$Preview, [switch]$Build,
      [ValidateSet('mix', 'pack', 'frame')][string]$Style = 'mix',
      [string[]]$Only, [switch]$Force,
      [string]$OutDir = (Join-Path $PSScriptRoot 'preview'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
if (-not ('MoonIcons.Tiles' -as [type])) {
    Add-Type -ReferencedAssemblies System.Drawing -Path (Join-Path $PSScriptRoot 'IconTools.cs'), (Join-Path $PSScriptRoot 'Tiles.cs')
}
$SrcDir = Join-Path $PSScriptRoot 'src'

# ------------------------------------------------------------------ 1) extract
if ($Extract) {
    New-Item -ItemType Directory -Force $SrcDir | Out-Null
    $items = @()
    foreach ($d in @([Environment]::GetFolderPath('Desktop'), [Environment]::GetFolderPath('CommonDesktopDirectory')) | Select-Object -Unique) {
        Get-ChildItem -LiteralPath $d -Force -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -ne 'desktop.ini' -and -not $_.Attributes.HasFlag([IO.FileAttributes]::Hidden) } |
            ForEach-Object {
                # already themed? read the original from the backup Apply-MoonIcons.ps1 made
                $orig = Join-Path $PSScriptRoot "backup\shortcuts\$($_.Name)"
                $path = if ($_.Extension -eq '.lnk' -and (Test-Path -LiteralPath $orig)) { $orig } else { $_.FullName }
                $items += [pscustomobject]@{ Name = $_.BaseName; Path = $path }
            }
    }
    if (Test-Path (Join-Path $PSScriptRoot 'backup')) { Write-Warning 'Moon icons are applied: Recycle Bin / This PC will be read as themed. Run Undo-MoonIcons.ps1 first for their original icons.' }
    $items += [pscustomobject]@{ Name = 'Recycle Bin'; Path = '::{645FF040-5081-101B-9F08-00AA002F954E}' }
    $items += [pscustomobject]@{ Name = 'This PC';     Path = '::{20D04FE0-3AEA-1069-A2D8-08002B30309D}' }
    if ($Only) { $items = @($items | Where-Object { $Only -contains $_.Name }) }
    $done = @{}
    foreach ($it in $items) {
        $file = Join-Path $SrcDir (($it.Name -replace '[\\/:*?"<>|]', '_') + '.png')
        if ($done.ContainsKey($file)) { continue }          # same name on both desktops: first one wins
        if ((Test-Path -LiteralPath $file) -and -not $Force) { continue }
        $done[$file] = $true
        try { $b = [MoonIcons.Shell]::IconOf($it.Path, 256); $b.Save($file); $b.Dispose(); Write-Host "extracted: $($it.Name)" }
        catch { Write-Warning "could not read the icon of $($it.Name): $($_.Exception.Message)" }
    }
}

# ------------------------------------------------------------------ groups
# First rule whose pattern matches the app name wins; anything else goes to "Apps".
$Rules = @(
    @{ Group = 'AI';               Shape = 'diamond'; Match = 'gemini|copilot|chatgpt|claude|perplexity|jarvis|assistant' },
    @{ Group = 'Browsers';         Shape = 'circle';  Match = 'chrome|edge|firefox|opera|brave|vivaldi|browser|safari|arc\b' },
    @{ Group = 'Google apps';      Shape = 'roundsq'; Match = '^google (docs|sheets|slides|drive|forms|keep|photos|calendar)|gmail' },
    @{ Group = 'Coding';           Shape = 'octagon'; Match = 'code|studio|git|terminal|powershell|python|jetbrains|intellij|pycharm|cursor|antigravity|docker|node|sublime|notepad\+\+' },
    @{ Group = 'Chat & calls';     Shape = 'cloud';   Match = 'zalo|zoom|teams|discord|slack|messenger|telegram|whatsapp|skype|signal' },
    @{ Group = 'Creative & media'; Shape = 'hexagon'; Match = 'canva|capcut|photoshop|illustrator|figma|spotify|tiktok|vlc|obs|premiere|steam|music|video|photo|game' },
    @{ Group = 'System';           Shape = 'folder';  Match = '^recycle bin$|^this pc$|control panel|documents|downloads|folder|explorer' }
)
$Default = @{ Group = 'Apps'; Shape = 'roundsq' }

# icons that come on a white tile of their own: drop that tile so the mark sits on the glass
$RemovePlate = 'capcut|antigravity|jarvis'

# picture-like icons (a character on a background) read better zoomed into the centre:
# name pattern -> how much of the icon to keep (1 = all of it)
$Zoom = [ordered]@{ 'jarvis' = 0.85 }

function New-Logo([string]$kind) {
    $b = New-Object System.Drawing.Bitmap 256, 256
    $g = [System.Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'
    switch ($kind) {
        'Spotify' {
            $g.FillEllipse((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(30, 215, 96))), 18, 18, 220, 220)
            $k = [System.Drawing.Color]::FromArgb(20, 20, 20)
            $p1 = New-Object System.Drawing.Pen $k, 24; $p1.StartCap = 'Round'; $p1.EndCap = 'Round'
            $p2 = New-Object System.Drawing.Pen $k, 20; $p2.StartCap = 'Round'; $p2.EndCap = 'Round'
            $p3 = New-Object System.Drawing.Pen $k, 16; $p3.StartCap = 'Round'; $p3.EndCap = 'Round'
            $g.DrawArc($p1, 52, 72, 152, 110, 205, 130)
            $g.DrawArc($p2, 66, 112, 124, 90, 205, 130)
            $g.DrawArc($p3, 80, 150, 96, 70, 205, 130)
        }
        'TikTok' {
            foreach ($layer in @(@(-9, -9, 37, 244, 238), @(9, 9, 254, 44, 85), @(0, 0, 255, 255, 255))) {
                $br = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb($layer[2], $layer[3], $layer[4]))
                $dx = $layer[0]; $dy = $layer[1]
                $g.FillEllipse($br, 62 + $dx, 128 + $dy, 84, 84)                    # note head
                $g.FillRectangle($br, 124 + $dx, 36 + $dy, 26, 136)                 # stem
                $pts = [System.Drawing.Point[]]@(
                    (New-Object System.Drawing.Point (150 + $dx), (36 + $dy)), (New-Object System.Drawing.Point (176 + $dx), (64 + $dy)),
                    (New-Object System.Drawing.Point (206 + $dx), (76 + $dy)), (New-Object System.Drawing.Point (206 + $dx), (102 + $dy)),
                    (New-Object System.Drawing.Point (150 + $dx), (80 + $dy)))
                $g.FillPolygon($br, $pts)                                           # flag
                if ($layer[2] -eq 255 -and $layer[3] -eq 255) { }                   # white on top
            }
            $hole = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(0, 0, 0, 0))
        }
        'Zoom' {
            $g.FillEllipse((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(11, 92, 255))), 18, 18, 220, 220)
            $w = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
            $g.FillRectangle($w, 60, 92, 98, 72)                                     # camera body
            $g.FillPolygon($w, [System.Drawing.Point[]]@((New-Object System.Drawing.Point 164, 116), (New-Object System.Drawing.Point 200, 92), (New-Object System.Drawing.Point 200, 164), (New-Object System.Drawing.Point 164, 140)))
        }
        'Zalo' {
            $g.FillEllipse((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(0, 104, 255))), 18, 18, 220, 220)
            $w = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
            $g.FillEllipse($w, 52, 62, 152, 112)                                     # speech bubble
            $g.FillPolygon($w, [System.Drawing.Point[]]@((New-Object System.Drawing.Point 78, 150), (New-Object System.Drawing.Point 62, 196), (New-Object System.Drawing.Point 112, 166)))
            $pz = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(0, 104, 255)), 16
            $g.DrawLines($pz, [System.Drawing.Point[]]@((New-Object System.Drawing.Point 98, 96), (New-Object System.Drawing.Point 158, 96), (New-Object System.Drawing.Point 98, 140), (New-Object System.Drawing.Point 158, 140)))   # "Z"
        }
        'Canva' {
            $lg = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.Point 18, 238), (New-Object System.Drawing.Point 238, 18), ([System.Drawing.Color]::FromArgb(0, 196, 204)), ([System.Drawing.Color]::FromArgb(125, 42, 232))
            $g.FillEllipse($lg, 18, 18, 220, 220)
            $pw = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), 30; $pw.StartCap = 'Round'; $pw.EndCap = 'Round'
            $g.DrawArc($pw, 68, 68, 120, 120, 40, 280)
        }
    }
    $g.Dispose()
    return $b
}

# Some apps' desktop icons are installers or placeholders, or use text that vanishes at
# pixel size: these get a simple hand-drawn logo instead (matched by name).
$CustomLogo = [ordered]@{ '^spotify' = 'Spotify'; 'tiktok' = 'TikTok'; '^canva' = 'Canva'; '^zoom' = 'Zoom'; '^zalo' = 'Zalo' }

$tiles = [ordered]@{}
$seed = 1
$names = Get-ChildItem -LiteralPath $SrcDir -Filter *.png -ErrorAction SilentlyContinue | ForEach-Object BaseName
if ($Only) { $names = @($names | Where-Object { $Only -contains $_ }) }
if (-not $names) { Write-Host 'No icons yet - run with -Extract first.'; return }
foreach ($name in $names) {
    $rule = $Rules | Where-Object { $name -match $_.Match } | Select-Object -First 1
    if (-not $rule) { $rule = $Default }
    $custom = $CustomLogo.Keys | Where-Object { $name -match $_ } | Select-Object -First 1
    $src = if ($custom) { New-Logo $CustomLogo[$custom] } else { [System.Drawing.Bitmap]::FromFile((Join-Path $SrcDir "$name.png")) }
    $plate = $name -match $RemovePlate
    $z = $Zoom.Keys | Where-Object { $name -match $_ } | Select-Object -First 1
    [MoonIcons.Tiles]::Zoom = if ($z) { $Zoom[$z] } else { 1.0 }
    $px = if ($Style -eq 'pack') { [MoonIcons.Tiles]::RenderPack($src, $plate, 24) }
          else { [MoonIcons.Tiles]::Render($rule.Shape, $src, $seed++, $plate, ($Style -eq 'mix')) }
    $tiles[$name] = @{ Group = $rule.Group; Shape = $rule.Shape; Px = $px }
    $src.Dispose()
}
$Groups = [ordered]@{}
foreach ($name in $tiles.Keys) {
    $gName = $tiles[$name].Group
    if (-not $Groups.Contains($gName)) { $Groups[$gName] = @{ Shape = $tiles[$name].Shape; Icons = @() } }
    $Groups[$gName].Icons += $name
}

if ($Preview) {
    New-Item -ItemType Directory -Force $OutDir | Out-Null
    $font  = New-Object System.Drawing.Font 'Segoe UI', 11
    $hfont = New-Object System.Drawing.Font 'Segoe UI Semibold', 14

    # 1) close-up sheet, one row per group, 4x zoom (120 px tiles)
    $cell = 150; $cols = [math]::Max(1, ($Groups.Values | ForEach-Object { $_.Icons.Count } | Measure-Object -Maximum).Maximum)
    $sheet = New-Object System.Drawing.Bitmap (220 + $cols * $cell), (20 + $Groups.Count * ($cell + 10))
    $g = [System.Drawing.Graphics]::FromImage($sheet)
    $g.Clear([System.Drawing.Color]::FromArgb(14, 11, 40)); $g.TextRenderingHint = 'AntiAlias'
    $row = 0
    foreach ($gName in $Groups.Keys) {
        $y = 10 + $row * ($cell + 10)
        $label = if ($Style -ne 'pack') { "$gName`n($($Groups[$gName].Shape))" } else { $gName }
        $g.DrawString($label, $hfont, [System.Drawing.Brushes]::Lavender, 12, ($y + 45))
        $i = 0
        foreach ($name in $Groups[$gName].Icons) {
            if (-not $tiles.Contains($name)) { continue }
            $bmp = [MoonIcons.Tiles]::ToBitmap($tiles[$name].Px, 4)
            $x = 220 + $i * $cell
            $g.DrawImage($bmp, $x + 15, $y); $bmp.Dispose()
            $g.DrawString($name, $font, [System.Drawing.Brushes]::White, (New-Object System.Drawing.RectangleF $x, ($y + 122), $cell, 24))
            $i++
        }
        $row++
    }
    $g.Dispose(); $sheet.Save((Join-Path $OutDir 'sheet.png')); $sheet.Dispose()

    # 2) mock-up of the real desktop: wallpaper + icons at their real size (60 px) and places
    $wall = Join-Path $OutDir 'wall.png'
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot '..\LiveMoonPixel.ps1') -Snapshot $wall -SnapshotTime 2.0 | Out-Null
    $desk = [System.Drawing.Bitmap]::FromFile($wall)
    $g = [System.Drawing.Graphics]::FromImage($desk)
    $g.TextRenderingHint = 'ClearTypeGridFit'
    # icons laid out like Windows does: top to bottom, then the next column
    $order = @('Recycle Bin', 'This PC') + @($tiles.Keys | Where-Object { $_ -ne 'Recycle Bin' -and $_ -ne 'This PC' } | Sort-Object)
    $order = @($order | Where-Object { $tiles.Contains($_) })
    $perCol = [math]::Max(1, [math]::Floor(($desk.Height - 40) / 122))
    $lf = New-Object System.Drawing.Font 'Segoe UI', 9
    $pfcFile = Join-Path $PSScriptRoot 'font\PixelifySans.ttf'
    if (Test-Path $pfcFile) {
        $pfc = New-Object System.Drawing.Text.PrivateFontCollection; $pfc.AddFontFile($pfcFile)
        $lf = New-Object System.Drawing.Font ($pfc.Families | Where-Object Name -eq 'Pixelify Sans'), 9.5
    }
    $fmt = New-Object System.Drawing.StringFormat; $fmt.Alignment = 'Center'
    for ($i = 0; $i -lt $order.Count; $i++) {
        $name = $order[$i]
        $c = [math]::Floor($i / $perCol); $r = $i % $perCol
        $cx = 48 + $c * 96; $top = 8 + $r * 122
        $bmp = [MoonIcons.Tiles]::ToBitmap($tiles[$name].Px, 2)
        $g.DrawImage($bmp, ($cx - 30), $top); $bmp.Dispose()
        $g.DrawString($name, $lf, (New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(160, 0, 0, 0))), (New-Object System.Drawing.RectangleF ($cx - 46), ($top + 63), 94, 40), $fmt)
        $g.DrawString($name, $lf, [System.Drawing.Brushes]::White, (New-Object System.Drawing.RectangleF ($cx - 47), ($top + 62), 94, 40), $fmt)
    }
    $g.Dispose()
    $desk.Save((Join-Path $OutDir 'desktop.png'))
    # zoomed crop of the icon area at 2x for detail
    $crop = $desk.Clone((New-Object System.Drawing.Rectangle 0, 0, 300, 600), $desk.PixelFormat)
    $z = New-Object System.Drawing.Bitmap 600, 1200
    $gz = [System.Drawing.Graphics]::FromImage($z); $gz.InterpolationMode = 'NearestNeighbor'; $gz.PixelOffsetMode = 'Half'
    $gz.DrawImage($crop, 0, 0, 600, 1200); $gz.Dispose(); $z.Save((Join-Path $OutDir 'desktop_zoom.png')); $z.Dispose(); $crop.Dispose()
    $desk.Dispose()
    Write-Host "Previews saved in $OutDir"
}

if ($Build) {
    # every size Windows asks for; the desktop's 60 px (and 30/90/120) are exact pixel multiples
    $IcoDir = Join-Path $PSScriptRoot 'ico'
    New-Item -ItemType Directory -Force $IcoDir | Out-Null
    foreach ($name in $tiles.Keys) {
        $px = $tiles[$name].Px
        $imgs = New-Object 'System.Collections.Generic.List[System.Drawing.Bitmap]'
        foreach ($s in 16, 20, 24, 32, 40, 48) {
            if ($s -eq 30) { continue }
            $imgs.Add([MoonIcons.Tiles]::Small($px, $s))
        }
        $imgs.Add([MoonIcons.Tiles]::ToBitmap($px, 2))              # 60
        $imgs.Add([MoonIcons.Tiles]::Canvas($px, 2, 64))            # 64 (60 centred)
        $imgs.Add([MoonIcons.Tiles]::ToBitmap($px, 3))              # 90
        $imgs.Add([MoonIcons.Tiles]::Canvas($px, 3, 96))            # 96 (90 centred)
        $imgs.Add([MoonIcons.Tiles]::ToBitmap($px, 4))              # 120
        $imgs.Add([MoonIcons.Tiles]::Canvas($px, 8, 256))           # 256 (240 centred)
        $file = Join-Path $IcoDir (($name -replace ' \(public\)', '') + '.ico')
        [MoonIcons.Ico]::Save($file, $imgs)
        foreach ($i in $imgs) { $i.Dispose() }
    }
    # fully transparent icon (classic BMP format) used to hide Windows' shortcut arrow
    [MoonIcons.Ico]::SaveBlank((Join-Path $IcoDir 'blank.ico'))
    Set-Content -LiteralPath (Join-Path $IcoDir 'style.txt') -Value $Style   # DesktopHelper themes new apps in the same style
    Write-Host "Built $($tiles.Count) icons in $IcoDir"
}
