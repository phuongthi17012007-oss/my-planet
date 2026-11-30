# Settings.ps1 - settings window for the live pixel moon wallpaper.
# Changes are written to settings.json; the running wallpaper picks them up within a second.
#
#   powershell -ExecutionPolicy Bypass -File Settings.ps1

param([string]$SettingsFile = (Join-Path $PSScriptRoot 'settings.json'), [switch]$SelfTest)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing, System.Web.Extensions
if (-not ('PixelMoon.Theme' -as [type])) {
    Add-Type -ReferencedAssemblies System.Windows.Forms, System.Drawing, System.Web.Extensions `
             -Path (Join-Path $PSScriptRoot 'PixelMoon.cs'), (Join-Path $PSScriptRoot 'Settings.cs'), (Join-Path $PSScriptRoot 'Planets.cs')
}
[void][PixelMoon.Native]::SetProcessDPIAware()
[System.Windows.Forms.Application]::EnableVisualStyles()

$S = [PixelMoon.Settings]::Load($SettingsFile)

# ------------------------------------------------------------------ look
$bg     = [System.Drawing.Color]::FromArgb(24, 19, 56)
$panel  = [System.Drawing.Color]::FromArgb(36, 29, 80)
$fg     = [System.Drawing.Color]::FromArgb(236, 228, 255)
$accent = [System.Drawing.Color]::FromArgb(201, 168, 240)
$font   = New-Object System.Drawing.Font 'Segoe UI', 9.5
$hfont  = New-Object System.Drawing.Font 'Segoe UI Semibold', 11

$form = New-Object System.Windows.Forms.Form
$form.Text = 'Live Moon - Settings'
$form.BackColor = $bg; $form.ForeColor = $fg; $form.Font = $font
$form.FormBorderStyle = 'FixedDialog'; $form.MaximizeBox = $false
$form.StartPosition = 'CenterScreen'; $form.AutoScaleMode = 'Dpi'
$form.ClientSize = New-Object System.Drawing.Size 900, 660

function New-Label($text, $x, $y, $w = 160, [switch]$Head) {
    $l = New-Object System.Windows.Forms.Label
    $l.Text = $text; $l.Location = New-Object System.Drawing.Point $x, $y; $l.Size = New-Object System.Drawing.Size $w, 24
    if ($Head) { $l.Font = $hfont; $l.ForeColor = $accent }
    $form.Controls.Add($l); $l
}

# ------------------------------------------------------------------ theme + colours (left)
New-Label 'Theme' 20 14 -Head | Out-Null
$themeBox = New-Object System.Windows.Forms.ComboBox
$themeBox.DropDownStyle = 'DropDownList'; $themeBox.Location = New-Object System.Drawing.Point 20, 42; $themeBox.Width = 200
[PixelMoon.Theme]::PresetNames | ForEach-Object { [void]$themeBox.Items.Add($_) }
$themeBox.SelectedItem = $S.Theme; if ($themeBox.SelectedIndex -lt 0) { $themeBox.SelectedIndex = 0 }
$form.Controls.Add($themeBox)

New-Label 'World' 240 14 -Head | Out-Null
$bodyBox = New-Object System.Windows.Forms.ComboBox
$bodyBox.DropDownStyle = 'DropDownList'; $bodyBox.Location = New-Object System.Drawing.Point 240, 42; $bodyBox.Width = 180
[void]$bodyBox.Items.Add('moon'); [PixelMoon.Planets]::Keys | ForEach-Object { [void]$bodyBox.Items.Add($_) }
$bodyBox.SelectedItem = $S.Body; if ($bodyBox.SelectedIndex -lt 0) { $bodyBox.SelectedIndex = 0 }
$form.Controls.Add($bodyBox)

New-Label 'Colours  (click a swatch to change it)' 20 80 420 | Out-Null
# key -> label. Each key shows its darkest and lightest key colour as two swatches.
$ColorKeys = [ordered]@{
    'sky' = 'Sky (top / bottom)'; 'nebula' = 'Nebula'; 'clouds' = 'Clouds'; 'moonLight' = 'Moon, lit side';
    'moonShadow' = 'Moon, dark side'; 'stars' = 'Stars && twinkles'; 'glow' = 'Moon glow'; 'shootingStar' = 'Shooting stars' }
$overrides = @{}; foreach ($k in $S.Colors.Keys) { $overrides[$k] = @($S.Colors[$k]) }
$swatches = @{}

function Get-Keys([string]$key) {
    if ($overrides.ContainsKey($key)) { return ,$overrides[$key] }
    return ,([PixelMoon.Theme]::PresetKey($themeBox.SelectedItem, $key))
}
function To-Color([string]$hex) { $c = [PixelMoon.Theme]::Parse($hex); [System.Drawing.Color]::FromArgb(255, ($c -shr 16) -band 255, ($c -shr 8) -band 255, $c -band 255) }
function Refresh-Swatches {
    foreach ($k in $ColorKeys.Keys) {
        $keys = Get-Keys $k
        $swatches[$k][0].BackColor = To-Color $keys[0]
        $swatches[$k][1].BackColor = To-Color $keys[$keys.Count - 1]
        $swatches[$k][2].Visible = $overrides.ContainsKey($k)
    }
}

$y = 110
foreach ($k in $ColorKeys.Keys) {
    New-Label $ColorKeys[$k] 20 ($y + 4) 170 | Out-Null
    $pair = @()
    foreach ($i in 0, 1) {
        $b = New-Object System.Windows.Forms.Button
        $b.Location = New-Object System.Drawing.Point (200 + $i * 62), $y; $b.Size = New-Object System.Drawing.Size 56, 28
        $b.FlatStyle = 'Flat'; $b.FlatAppearance.BorderColor = $accent; $b.Tag = "$k|$i"
        $b.Add_Click({
            param($sender)
            $key, $idx = $sender.Tag -split '\|'
            $dlg = New-Object System.Windows.Forms.ColorDialog; $dlg.FullOpen = $true; $dlg.Color = $sender.BackColor
            if ($dlg.ShowDialog() -eq 'OK') {
                $keys = @(Get-Keys $key)
                $first = $keys[0]; $last = $keys[$keys.Count - 1]
                $hex = '#{0:x2}{1:x2}{2:x2}' -f $dlg.Color.R, $dlg.Color.G, $dlg.Color.B
                if ($idx -eq '0') { $first = $hex } else { $last = $hex }
                $overrides[$key] = if ($key -eq 'glow') { @($hex) } else { @($first, $last) }
                Refresh-Swatches
            }
        })
        $form.Controls.Add($b); $pair += $b
    }
    $reset = New-Object System.Windows.Forms.LinkLabel
    $reset.Text = 'reset'; $reset.LinkColor = $accent; $reset.Location = New-Object System.Drawing.Point 330, ($y + 5); $reset.AutoSize = $true; $reset.Tag = $k
    $reset.Add_LinkClicked({ param($sender) $overrides.Remove($sender.Tag); Refresh-Swatches })
    $form.Controls.Add($reset); $pair += $reset
    $swatches[$k] = $pair
    $y += 38
}
$themeBox.Add_SelectedIndexChanged({ $overrides.Clear(); Refresh-Swatches })

# general
New-Label 'General' 20 ($y + 14) -Head | Out-Null
$y += 46
function New-Slider($label, $x, $y, $min, $max, $value, $w = 200) {
    New-Label $label $x ($y + 4) 120 | Out-Null
    $t = New-Object System.Windows.Forms.TrackBar
    $t.Location = New-Object System.Drawing.Point ($x + 120), $y; $t.Width = $w; $t.Minimum = $min; $t.Maximum = $max
    $t.TickStyle = 'None'; $t.AutoSize = $false; $t.Height = 30; $t.BackColor = $bg
    $t.Value = [math]::Max($min, [math]::Min($max, [int]$value))
    $v = New-Object System.Windows.Forms.Label; $v.Location = New-Object System.Drawing.Point ($x + 125 + $w), ($y + 4); $v.AutoSize = $true
    $form.Controls.Add($v)
    $t.Tag = $v; $t.Add_ValueChanged({ param($s) $s.Tag.Text = $s.Value }); $v.Text = $t.Value
    $form.Controls.Add($t); $t
}
$moonSize = New-Slider 'Moon size %' 20 $y 15 90 ($S.MoonSize * 100)
$fps      = New-Slider 'Frame rate' 20 ($y + 36) 5 60 $S.Fps
$bfps     = New-Slider 'On battery' 20 ($y + 72) 0 60 $S.BatteryFps
New-Label '(0 = freeze)' 375 ($y + 76) 80 | Out-Null
$tint     = New-Slider 'World tint %' 20 ($y + 108) 0 100 ($S.BodyTint * 100)
New-Label '(0 = natural)' 375 ($y + 112) 90 | Out-Null

# ------------------------------------------------------------------ elements (right)
New-Label 'Elements' 470 14 -Head | Out-Null
New-Label 'Amount' 640 44 70 | Out-Null
New-Label 'Speed' 780 44 70 | Out-Null
$Elements = [ordered]@{
    'Nebula' = @('nebula', $true, $false); 'Stars' = @('stars', $true, $false); 'Twinkles' = @('twinkles', $true, $true);
    'ShootingStars' = @('shootingStars', $true, $true); 'Clouds' = @('clouds', $true, $true); 'Planets' = @('planets', $false, $false);
    'Satellite' = @('satellite', $true, $true); 'MoonGlow' = @('moonGlow', $true, $false) }
$Labels = @{ 'Nebula' = 'Nebula'; 'Stars' = 'Background stars'; 'Twinkles' = 'Twinkling stars'; 'ShootingStars' = 'Shooting stars';
             'Clouds' = 'Clouds (height)'; 'Planets' = 'Little planets'; 'Satellite' = 'Satellite'; 'MoonGlow' = 'Moon glow' }
# slider position 0..20 <-> multiplier: left half 0..1, middle = 1 (normal), right half 1..3
function To-Slider([double]$v) { if ($v -le 1) { [int][math]::Round($v * 10) } else { [int][math]::Min(20, [math]::Round(10 + ($v - 1) * 5)) } }
function From-Slider([int]$p) { if ($p -le 10) { $p / 10.0 } else { 1 + ($p - 10) / 5.0 } }
$elCtl = @{}
$y = 74
foreach ($name in $Elements.Keys) {
    $e = $S.$name
    $cb = New-Object System.Windows.Forms.CheckBox
    $cb.Text = $Labels[$name]; $cb.Checked = $e.Enabled; $cb.Location = New-Object System.Drawing.Point 470, $y; $cb.Width = 170
    $form.Controls.Add($cb)
    $amt = $null; $spd = $null
    foreach ($kind in 'amount', 'speed') {
        $has = if ($kind -eq 'amount') { $Elements[$name][1] } else { $Elements[$name][2] }
        if (-not $has) { continue }
        $t = New-Object System.Windows.Forms.TrackBar
        $t.Location = New-Object System.Drawing.Point ($(if ($kind -eq 'amount') { 640 } else { 780 })), ($y - 2)
        $t.Width = 110; $t.Minimum = 0; $t.Maximum = 20; $t.TickStyle = 'None'; $t.AutoSize = $false; $t.Height = 28; $t.BackColor = $bg
        $val = if ($kind -eq 'amount') { $e.Amount } else { $e.Speed }
        $t.Value = To-Slider $val
        $form.Controls.Add($t)
        if ($kind -eq 'amount') { $amt = $t } else { $spd = $t }
    }
    $elCtl[$name] = @($cb, $amt, $spd)
    $y += 40
}
New-Label 'Sliders: middle = normal, left = less, right = more.' 470 ($y + 6) 420 | Out-Null

# ------------------------------------------------------------------ photo version (right, below elements)
New-Label 'Photo version (LiveMoon.ps1)' 470 440 300 -Head | Out-Null
$PhotoOpts = [ordered]@{ 'PhotoStars' = @('stars', 'Stars && Milky Way'); 'PhotoSky' = @('skyByTime', 'Sky follows the time');
                         'PhotoEarthshine' = @('earthshine', 'Earthshine'); 'PhotoInfo' = @('info', 'Info panel');
                         'PhotoEvents' = @('events', 'Event labels') }
$photoCtl = @{}; $i = 0
foreach ($name in $PhotoOpts.Keys) {
    $cb = New-Object System.Windows.Forms.CheckBox
    $cb.Text = $PhotoOpts[$name][1]; $cb.Checked = $S.$name.Enabled
    $cb.Location = New-Object System.Drawing.Point (470 + ($i % 2) * 210), (472 + [math]::Floor($i / 2) * 30); $cb.Width = 200
    $form.Controls.Add($cb); $photoCtl[$name] = $cb; $i++
}
$photoSize = New-Slider 'Moon size %' 470 562 15 95 ($S.PhotoMoonSize * 100) 170

# ------------------------------------------------------------------ buttons
$status = New-Object System.Windows.Forms.Label
$status.Location = New-Object System.Drawing.Point 20, 620; $status.Size = New-Object System.Drawing.Size 500, 24; $status.ForeColor = $accent
$form.Controls.Add($status)

function Save-Settings {
    $colors = [ordered]@{}; foreach ($k in $overrides.Keys) { $colors[$k] = @($overrides[$k]) }
    $elOut = [ordered]@{}        # (not "$elements": PowerShell names ignore case and would clobber $Elements)
    foreach ($name in $Elements.Keys) {
        $c = $elCtl[$name]; $o = [ordered]@{ enabled = $c[0].Checked }
        if ($c[1]) { $o.amount = [math]::Round((From-Slider $c[1].Value), 2) }
        if ($c[2]) { $o.speed = [math]::Round([math]::Max(0.1, (From-Slider $c[2].Value)), 2) }
        $elOut[$Elements[$name][0]] = $o
    }
    $out = [ordered]@{
        body = [string]$bodyBox.SelectedItem; theme = [string]$themeBox.SelectedItem; colors = $colors; elements = $elOut
        moonSize = [math]::Round($moonSize.Value / 100.0, 2); bodyTint = [math]::Round($tint.Value / 100.0, 2); fps = $fps.Value; batteryFps = $bfps.Value
        pixelSize = $S.PixelSize; seed = $S.Seed; southernHemisphere = $S.SouthernHemisphere; stillWallpaper = $S.StillWallpaper
        photo = [ordered]@{ moonSize = [math]::Round($photoSize.Value / 100.0, 2) }
    }
    foreach ($name in $PhotoOpts.Keys) { $out.photo[$PhotoOpts[$name][0]] = [ordered]@{ enabled = $photoCtl[$name].Checked; amount = $S.$name.Amount } }
    $json = $out | ConvertTo-Json -Depth 6
    [IO.File]::WriteAllText($SettingsFile, $json, (New-Object System.Text.UTF8Encoding $false))
    $status.Text = "Saved $(Get-Date -Format HH:mm:ss) - the wallpaper updates in about a second."
}

function New-Button($text, $x, $action) {
    $b = New-Object System.Windows.Forms.Button
    $b.Text = $text; $b.Location = New-Object System.Drawing.Point $x, 614; $b.Size = New-Object System.Drawing.Size 110, 32
    $b.FlatStyle = 'Flat'; $b.BackColor = $panel; $b.FlatAppearance.BorderColor = $accent
    $b.Add_Click($action); $form.Controls.Add($b); $b
}
New-Button 'Apply' 540 { Save-Settings } | Out-Null
New-Button 'Save && close' 660 { Save-Settings; $form.Close() } | Out-Null
New-Button 'Cancel' 780 { $form.Close() } | Out-Null

Refresh-Swatches
if ($SelfTest) { Save-Settings; return }      # used by tests: save without showing the window
# If this was started from a hidden/minimised launcher, Windows applies that to the first
# window shown - force the settings window to appear normally and come to the front.
$form.Add_Shown({
    $form.WindowState = 'Normal'; $form.Visible = $true
    $form.TopMost = $true; $form.Activate(); $form.TopMost = $false
})
[void]$form.ShowDialog()
