# Live Moon

A live wallpaper for Windows 10/11 that shows **the real Moon - or any planet - exactly as it looks right now**,
using live data from NASA. Two styles:

- **Pixel** - an animated pixel-art night sky behind your desktop icons: twinkling stars, shooting stars,
  drifting clouds, a nebula and a passing satellite, at a smooth 30 fps.
- **Photo** - NASA's real Moon images over a star field and a sky that follows your local time, with an
  info panel (phase, % lit, distance, next full / new moon) and labels for supermoons and eclipses.

Pick the **Moon, Mercury, Venus, Earth (seen from the Moon), Mars, Jupiter, Saturn, Uranus or Neptune** -
each shows its real current phase and the side that faces us right now (Jupiter visibly turns in under 10 hours).

![Themes](docs/themes.png)

| Pixel planets | Photo planets |
|---|---|
| ![Pixel planets](docs/pixel-planets.png) | ![Photo planets](docs/photo-planets.jpg) |

![Sky that follows the time of day](docs/photo-times.jpg)

## Install

1. Download this repository (green **Code** button > **Download ZIP**) and unzip it somewhere permanent,
   e.g. `Documents\live-moon`.
2. In that folder, right-click an empty spot > **Open in Terminal** and run:

```powershell
powershell -ExecutionPolicy Bypass -File .\Install.ps1
```

For the photo style instead: `.\Install.ps1 -Style photo`. It starts right away and every time you sign in.
No administrator rights are needed. Nothing to install: it uses the PowerShell and .NET that come with Windows.

## Settings

Open **Live Moon Settings** from the Start menu (or run `Settings.ps1`). Changes apply within a second.

- **World** - Moon or any planet
- **Theme** - lavender, midnight, rose, mint, sunset, mono - and change any single colour
- **Elements** - switch each effect on/off and set how much / how fast (nebula, stars, twinkles,
  shooting stars, clouds, little planets, satellite, glow)
- **Photo version** - stars & Milky Way, sky follows the time, earthshine, info panel, event labels

Everything is stored in `settings.json`, which you can also edit by hand.

## Battery friendly

- 30 fps lined up with your screen's refresh while you can see the desktop; 15 fps on battery
  (set 0 to freeze it on battery).
- Pauses completely while a window is maximised / full screen or the PC is locked.
- Runs at low priority and in Windows *Efficiency mode* when paused or on battery.
- About 0.1-0.2% CPU while animating on a typical laptop.

## Optional: matching desktop icons

`icons\` turns the icons on *your* desktop into a matching pixel-moon set (glowing frames per app group,
pastel pixel logos, Pixelify Sans names):

```powershell
cd icons
.\MoonIcons.ps1 -Extract          # read your desktop's icons
.\MoonIcons.ps1 -Preview          # look at icons\preview\ first - nothing changes yet
.\MoonIcons.ps1 -Build
.\Apply-MoonIcons.ps1             # apply (backs everything up first)
.\Undo-MoonIcons.ps1              # put everything back
```

Applying changes the icon-name font for File Explorer too and asks for administrator approval once
(for shared desktop shortcuts and to hide the shortcut arrows). Undo restores all of it.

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
  Explorer restarts). The photo style simply updates the normal Windows wallpaper when the picture changes.

## Credits

- Moon images: NASA Scientific Visualization Studio (Dial-a-Moon)
- Planet positions and phases: NASA/JPL Horizons
- Planet maps: [Solar System Scope](https://www.solarsystemscope.com/textures/), CC BY 4.0 (see `textures/CREDITS.txt`)
- Font: Pixelify Sans, SIL Open Font License 1.1 (see `icons/font/OFL.txt`)

Code: MIT License (see `LICENSE`).
