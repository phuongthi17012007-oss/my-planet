# Live Moon

A live wallpaper for Windows 10/11 that shows **the real Moon - or any planet - exactly as it looks right now**,
using live data from NASA. Two styles:

- **Pixel** - an animated pixel-art night sky behind your desktop icons: twinkling stars, shooting stars,
  drifting clouds, a nebula and a passing satellite, at a smooth 30 fps.
- **Photo** - NASA's real Moon images over a star field and a sky that follows your local time, with an
  info panel (phase, % lit, distance, next full / new moon) and labels for supermoons and eclipses.

Pick the **Moon, Mercury, Venus, Earth (seen from the Moon), Mars, Jupiter, Saturn, Uranus or Neptune** -
each shows its real current phase and the side that faces us right now (Jupiter visibly turns in under 10 hours).

## Every world, both styles

Each picture shows the world's real phase at the moment it was captured.

| World | Pixel style | Photo style |
|---|---|---|
| **Moon** | ![Moon, pixel style](docs/worlds/pixel-moon.png) | ![Moon, photo style](docs/worlds/photo-moon.jpg) |
| **Mercury** | ![Mercury, pixel style](docs/worlds/pixel-mercury.png) | ![Mercury, photo style](docs/worlds/photo-mercury.jpg) |
| **Venus** | ![Venus, pixel style](docs/worlds/pixel-venus.png) | ![Venus, photo style](docs/worlds/photo-venus.jpg) |
| **Earth (seen from the Moon)** | ![Earth (seen from the Moon), pixel style](docs/worlds/pixel-earth.png) | ![Earth (seen from the Moon), photo style](docs/worlds/photo-earth.jpg) |
| **Mars** | ![Mars, pixel style](docs/worlds/pixel-mars.png) | ![Mars, photo style](docs/worlds/photo-mars.jpg) |
| **Jupiter** | ![Jupiter, pixel style](docs/worlds/pixel-jupiter.png) | ![Jupiter, photo style](docs/worlds/photo-jupiter.jpg) |
| **Saturn** | ![Saturn, pixel style](docs/worlds/pixel-saturn.png) | ![Saturn, photo style](docs/worlds/photo-saturn.jpg) |
| **Uranus** | ![Uranus, pixel style](docs/worlds/pixel-uranus.png) | ![Uranus, photo style](docs/worlds/photo-uranus.jpg) |
| **Neptune** | ![Neptune, pixel style](docs/worlds/pixel-neptune.png) | ![Neptune, photo style](docs/worlds/photo-neptune.jpg) |

## The two versions

### Pixel style (animated)

![Pixel style on a real desktop](docs/pixel-desktop.png)

Six themes, or change any colour yourself:

![Themes](docs/themes.png)

### Photo style

![Photo style](docs/photo-desktop.jpg)

The sky follows your local time (night, dusk, day) and special events get a label:

![Sky that follows the time of day](docs/photo-times.jpg)

![Earthshine and a supermoon](docs/photo-events.jpg)

### Optional matching desktop icons

<img src="docs/icons-desktop.png" alt="Pixel-moon desktop icons" width="330">

## Setup guides

- **People:** [SETUP.md](SETUP.md) - step by step, about 5 minutes, no technical knowledge needed.
- **AI assistants:** [AI_SETUP.md](AI_SETUP.md) - exact commands, checks and rules for agents.

Quick start (in the downloaded folder, **Open in Terminal**):

```powershell
powershell -ExecutionPolicy Bypass -File .\Install.ps1               # pixel style
powershell -ExecutionPolicy Bypass -File .\Install.ps1 -Style photo  # or photo style
```

## What's included

**Required** = always installed and used. **Optional** = only if you choose it.

| Part | Status | Notes |
|---|---|---|
| Wallpaper engine, pixel style (`LiveMoonPixel.ps1`, `PixelMoon.cs`) | **Required** (default) | animated, sits behind your desktop icons |
| Wallpaper engine, photo style (`LiveMoon.ps1`, `PhotoMoon.cs`) | **Optional** alternative | choose one style; never both at once |
| Settings (`settings.json`, `Settings.cs`) | **Required** | all looks and switches live here |
| Planets (`Planets.cs`, `textures/`) | **Required** files | showing a planet instead of the Moon is optional |
| Auto-start (`Install.ps1`, `Uninstall.ps1`) | **Required** for start-at-sign-in | no admin rights needed |
| Settings window (`Settings.ps1`) | **Optional** | or edit `settings.json` by hand |
| Theme colours, each effect on/off | **Optional** | defaults: lavender theme, all effects on |
| Desktop icon set (`icons/`) | **Optional** | never touched by Install; changes Windows settings, fully undoable |
| Pixelify Sans font for desktop icon names (`icons/font/`, `icons/DesktopFont.ps1`) | **Optional** | only with the icon set; skip with `-NoDesktopFont` |
| Screenshots (`docs/`) | not needed to run | for this page |

## Cautions (details in [SETUP.md](SETUP.md#cautions---please-read))

| | Pixel style | Photo style |
|---|---|---|
| **RAM** (1920x1200 screen) | ~110 MB | ~130-180 MB |
| **CPU** | ~0.1-0.2% while animating, ~0% when hidden | well under 1% |
| **Battery** | animates at 30 fps when the desktop is visible, 15 fps on battery (set 0 to freeze); pauses when a window is maximised or the PC is locked | changes the picture every 15-30 s |
| **Disk** | tiny | rewrites the wallpaper image: ~1 GB/day of writes |
| **Network** | one ~95 KB NASA image per hour + one planet request per day (old files deleted after 3 days) | same |

- Bigger screens use more memory (4K can roughly double it). Only the main screen is used.
- The **optional** icon set hides shortcut arrows PC-wide and asks for administrator approval once. Only the
  desktop icon names get the pixel font (a ~9 MB helper keeps it that way); File Explorer keeps its normal font.
  Everything is backed up; `icons\Undo-MoonIcons.ps1` restores it all.

## Uninstall

```powershell
powershell -ExecutionPolicy Bypass -File .\Uninstall.ps1
```

## How it works

- Moon: NASA Scientific Visualization Studio's *Dial-a-Moon* publishes one real Moon image per hour;
  the wallpaper fades smoothly from one hour to the next.
- Planets: NASA/JPL *Horizons* gives each planet's phase, the longitude facing Earth and the Sun's direction;
  the surface maps are projected onto a sphere accordingly (with Saturn's rings at their real tilt).
- The pixel style draws in a window placed behind the desktop icons (it re-attaches by itself if
  Explorer restarts). The photo style updates the normal Windows wallpaper picture when it changes.

## Credits

- Moon images: NASA Scientific Visualization Studio (Dial-a-Moon)
- Planet positions and phases: NASA/JPL Horizons
- Planet maps: [Solar System Scope](https://www.solarsystemscope.com/textures/), CC BY 4.0 (see `textures/CREDITS.txt`)
- Font: Pixelify Sans, SIL Open Font License 1.1 (see `icons/font/OFL.txt`)

Code: MIT License (see `LICENSE`).
