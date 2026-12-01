# My Planet - setup guide for AI assistants

This file is for AI coding assistants (Claude Code, Copilot, Cursor, etc.) asked to install or
configure My Planet on a user's Windows PC. Follow it in order. Human instructions: `SETUP.md`.

## Step 0 - Ask the user first (required, before running anything)

Show the user this table **exactly as a table**, with the defaults filled in and the last column empty.
Wait for their answers. Then show the completed table back as "Your plan", ask "Shall I start?",
and only begin after they confirm. If they say "defaults", use the Default column.

| # | Option | Choices | Default | Your answer |
|---|---|---|---|---|
| 1 | Wallpaper style | **pixel** (animated pixel art) / **photo** (NASA photo, updates every 15-30 s) | pixel | |
| 2 | World | moon, mercury, venus, earth (seen from the Moon), mars, jupiter, saturn, uranus, neptune | moon | |
| 3 | Theme *(pixel style)* | lavender, midnight, rose, mint, sunset, mono - or name colours to change | lavender | |
| 4 | Effects to turn OFF *(pixel style)* | nebula, background stars, twinkles, shooting stars, clouds, little planets, satellite, glow | none (all on) | |
| 4b | World tint *(pixel style)* - how much the Moon/planets take on the theme colours | 0% (natural) to 100% | 30% | |
| 5 | Extras to turn OFF *(photo style)* | stars & Milky Way, sky follows the time, earthshine, info panel, event labels | none (all on) | |
| 6 | Battery mode | normal (15 fps on battery) / max saving (freeze on battery) | normal | |
| 7 | Southern-hemisphere view of the Moon | yes / no | no | |
| 8 | Start automatically at sign-in | yes / no | yes | |
| 9 | Settings shortcut in the Start menu | yes / no | yes | |
| 10 | Desktop icon set *(optional; changes Windows settings, needs admin approval once, fully undoable)* | yes / no | **no** | |
| 11 | *(only if 10 = yes)* Icon style | mix (frames + twinkles) / pack (frameless) / frame | mix | |
| 12 | *(only if 10 = yes)* Pixel font for desktop icon names (File Explorer keeps its normal font) | yes / no | yes | |

How the answers map to actions:

| Answer | Action |
|---|---|
| 1 | `Install.ps1` or `Install.ps1 -Style photo` |
| 2, 3, 4, 4b, 5, 7 | `settings.json`: `body`, `theme` / `colors`, `elements.<name>.enabled`, `bodyTint` (0-1), `photo.<name>.enabled`, `southernHemisphere` |
| 6 = max saving | `settings.json`: `"batteryFps": 0` |
| 8 = no | `Install.ps1 -NoStart`, then delete the "My Planet" shortcut from the Startup folder and start it manually when wanted |
| 9 = no | delete "My Planet Settings.lnk" from the Start menu Programs folder after installing |
| 10 = yes | Step 5 with `MoonIcons.ps1 -Style <11>`; 12 = no adds `-NoDesktopFont` to `Apply-MoonIcons.ps1` |

Write `settings.json` **before** running `Install.ps1`, so the first start already has the user's choices.

## Ground rules

1. **Required vs optional.** Only the wallpaper (step 2) is part of a normal install. The desktop-icon
   set (step 5) changes system settings - **only run it if the user answered "yes" to option 10 in
   Step 0**, and show them `icons/preview/sheet.png` before applying.
2. **Permission prompts belong to the user.** `Apply-MoonIcons.ps1` and `Undo-MoonIcons.ps1` trigger a
   Windows UAC prompt. Tell the user to expect it and let *them* click Yes. Never try to bypass it.
3. **One style at a time.** `Install.ps1` stops any running copy before starting the chosen one.
4. **Don't edit engine code to change the look.** Everything a user wants to change lives in
   `settings.json` (live-reloaded within ~1 s by the pixel engine; read by the photo engine on its next update).
5. Report the cautions in `SETUP.md` (battery, RAM, Explorer font change) when relevant.

## Layout

| Path | Status | Purpose |
|---|---|---|
| `LiveMoonPixel.ps1`, `PixelMoon.cs` | required (default style) | animated pixel engine, window behind the desktop icons |
| `LiveMoon.ps1`, `PhotoMoon.cs` | required for photo style | updates the Windows wallpaper picture |
| `Settings.cs`, `settings.json` | required | settings model + user settings |
| `Planets.cs`, `textures/` | required (compiled by both engines) | planets; only shown if `body` is a planet |
| `Install.ps1`, `Uninstall.ps1` | required for auto-start | Startup + Start-menu shortcuts |
| `Settings.ps1` | optional | settings window (edits `settings.json`) |
| `icons/` | optional | desktop icon set (extract, preview, build, apply, undo) |
| `cache/` | generated | NASA/JPL downloads, log (`cache/pixel.log`), wallpaper images |

## Step 1 - Check prerequisites

```powershell
$PSVersionTable.PSVersion          # 5.1 (Windows PowerShell) - built in
curl.exe --version                 # built into Windows 10/11; used for NASA/JPL downloads
```

Run everything with `powershell.exe` (Windows PowerShell 5.1), not `pwsh`: the scripts compile C# with
the .NET Framework compiler that ships with Windows.

## Step 2 - Install the wallpaper

From the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File .\Install.ps1               # pixel style (default)
powershell -ExecutionPolicy Bypass -File .\Install.ps1 -Style photo  # or photo style
```

### Important if you run inside a sandboxed / packaged app

Some AI desktop apps run commands inside an MSIX/app container. Windows then **silently redirects
writes to `%LOCALAPPDATA%`, `%APPDATA%` and parts of `HKCU`** to a private copy that Explorer cannot
see (symptom: black wallpaper, settings that "don't stick"). The engines already keep their files in
the repo's own `cache/` folder, but if you change Windows settings yourself, run the command through
Task Scheduler so it executes as a normal user process:

```powershell
$act = New-ScheduledTaskAction -Execute "$env:WINDIR\System32\WindowsPowerShell\v1.0\powershell.exe" `
       -Argument '-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "<full path>\Install.ps1"'
$pr  = New-ScheduledTaskPrincipal -UserId "$env:USERDOMAIN\$env:USERNAME" -LogonType Interactive -RunLevel Limited
Register-ScheduledTask -TaskName 'LiveMoon-Setup' -Action $act -Principal $pr -Force | Out-Null
Start-ScheduledTask -TaskName 'LiveMoon-Setup'
# wait until (Get-ScheduledTask -TaskName 'LiveMoon-Setup').State -ne 'Running', then:
Unregister-ScheduledTask -TaskName 'LiveMoon-Setup' -Confirm:$false
```

## Step 3 - Verify

Pixel style - the log should show these lines within ~10 s:

```powershell
Get-Content .\cache\pixel.log -Tail 5
#   start, screen 1920x1200, pixel x4, theme lavender
#   moon ready (...)                      (or "<Planet> ready (..% lit)")
#   attached to desktop, mode=24H2, parent=WorkerW      (or mode=classic on older Windows)
```

Exactly one engine process should run:

```powershell
Get-CimInstance Win32_Process -Filter "Name='powershell.exe'" |
  Where-Object CommandLine -match 'LiveMoon(Pixel)?\.ps1' | Select-Object ProcessId, CommandLine
```

To render a test picture without touching the desktop (useful to show the user):

```powershell
powershell -ExecutionPolicy Bypass -File .\LiveMoonPixel.ps1 -Snapshot test.png -Body saturn -Theme rose
powershell -ExecutionPolicy Bypass -File .\LiveMoon.ps1 -Snapshot test.jpg -SnapshotHour 18.5
```

Note: a window title or the window tree saying "attached" does not prove it is *visible*. If the user
reports a still picture, compare two screenshots taken ~1 s apart with windows minimised (ask the user
first - it minimises their windows briefly).

## Step 4 - Configure (settings.json)

```jsonc
{
  "body": "moon",            // moon | mercury | venus | earth | mars | jupiter | saturn | uranus | neptune
  "theme": "lavender",       // lavender | midnight | rose | mint | sunset | mono
  "colors": { "clouds": ["#3a1440", "#ffe0ea"] },   // optional per-colour overrides (dark -> light)
  "elements": {              // each: enabled, amount (0-3, 1 = normal), speed (0.1-3)
    "nebula": {}, "stars": {}, "twinkles": {}, "shootingStars": {}, "clouds": {},
    "planets": {}, "satellite": {}, "moonGlow": {}
  },
  "photo": { "moonSize": 0.62, "stars": {}, "skyByTime": {}, "earthshine": {}, "info": {}, "events": {} },
  "moonSize": 0.52, "fps": 30, "batteryFps": 15,   // batteryFps 0 = freeze on battery
  "bodyTint": 0.3,           // pixel style: how much the Moon/planets take on the theme colours (0 = natural)
  "pixelSize": 0, "seed": 7, "southernHemisphere": false, "stillWallpaper": true
}
```

Changing `body`, `pixelSize` or `southernHemisphere` makes the pixel engine restart itself (logged as
"settings changed (needs restart)"). Everything else applies live.

## Step 5 - Desktop icons (OPTIONAL - only on explicit request)

Only when option 10 = yes. Tell the user first: it hides shortcut arrows PC-wide, needs one UAC
approval, and starts a small helper at sign-in (`icons/DesktopHelper.ps1`, ~25 MB RAM) that themes new
desktop apps and apps whose update reset their icon, and (unless option 12 = no) gives only the desktop icon
names the pixel font - File Explorer keeps its normal font.
Everything is backed up and reversible.

```powershell
cd icons
powershell -ExecutionPolicy Bypass -File .\MoonIcons.ps1 -Extract
powershell -ExecutionPolicy Bypass -File .\MoonIcons.ps1 -Preview -Style mix   # show preview\sheet.png to the user
powershell -ExecutionPolicy Bypass -File .\MoonIcons.ps1 -Build -Style mix
powershell -ExecutionPolicy Bypass -File .\Apply-MoonIcons.ps1        # add -NoDesktopFont if option 12 = no; user approves UAC
```

Known behaviour:
- Shortcut arrows and icon caches only refresh after Explorer restarts or the user signs out. Ask before
  restarting Explorer (`Stop-Process -Name explorer`; it restarts by itself, the pixel wallpaper re-attaches).
- Apps are grouped by name using `$Rules` in `MoonIcons.ps1`; unknown apps get the default frame.
- Re-extracting after applying reads the backed-up originals for shortcuts; Recycle Bin / This PC need
  `Undo-MoonIcons.ps1` first.
- Automatic icons: `DesktopHelper.ps1` watches the personal desktop folder (FileSystemWatcher, plus a full
  check every 10 min). A shortcut whose icon is not in `icons/active/` gets backed up, rebuilt with
  `MoonIcons.ps1 -Extract -Build -Only <name> -Force -Style <ico/style.txt>` and re-pointed (new file name
  each time: Explorer caches icons by path). `icons/skip.txt` lists names to leave alone; the `$Zoom` and
  `$RemovePlate` tables in `MoonIcons.ps1` tune picture-like icons. Log lines start with `helper` in
  `icons/backup/apply.log`.
- Desktop-only font: Windows has one shared icon-title font. The helper sets the pixel font silently,
  sends WM_SETTINGCHANGE only to the desktop's windows (icon list, SHELLDLL_DefView, Progman), then
  silently restores the normal font, so only the desktop keeps the pixel font. Never broadcast it:
  a broadcast makes File Explorer cache the pixel font for its navigation pane. It repeats this at
  sign-in and after Explorer restarts.
- Log: `icons/backup/apply.log`. Undo: `Undo-MoonIcons.ps1` (also needs UAC).

## Troubleshooting map

| Symptom / log line | Cause | Fix |
|---|---|---|
| Wallpaper black, files missing in Explorer | ran inside an app container | run via Task Scheduler (step 2) |
| `attached to desktop` but nothing moves | Windows still rearranging after sign-in | engine re-shows itself for 3 min, then every minute; wait or re-run Install |
| `desktop layer gone - re-attaching` | Explorer restarted | normal; it re-attaches within ~3 s |
| `moon update failed` / `Horizons request failed` | offline or NASA/JPL down | retries every 60 s; last picture stays |
| `attach failed - exiting` | unusual desktop layout | report it; photo style (`-Style photo`) still works |
| Black squares on shortcut icons | custom overlay icon | Apply uses `shell32.dll,-50`; restart Explorer |
