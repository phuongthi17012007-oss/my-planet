# 🪐 My Planet — Real-Time Solar System Live Wallpaper & Icon Pack

Transform your desktop into a living, breathing observatory. **My Planet** updates your wallpaper in real time
to show the Moon or any planet of our solar system exactly as it looks right now - its real phase and the side
that faces us - using live data from NASA. An optional matching app-icon set completes the look.

![Pixel edition on a real desktop](docs/pixel-desktop.png)

---

## ✨ Features

* **🌍 The whole solar system, live:** choose the **Moon, Mercury, Venus, Earth (seen from the Moon), Mars,
  Jupiter, Saturn, Uranus or Neptune**. The chosen world shows its real current phase and rotation - Venus as a
  crescent, Saturn's rings at their real tilt, Jupiter visibly turning in under 10 hours - refreshed every few
  seconds from NASA/JPL data.
* **🎨 Two visual editions** - switch any time:
  * **Real / Photo Edition:** NASA imagery over a star field with a faint Milky Way, a sky that follows your
    local time (night, dusk, day), earthshine, an info panel (phase, % lit, distance, next full / new moon)
    and labels for supermoons, eclipses and oppositions.
  * **Animated Pixel Edition:** a cozy pixel-art night sky at a smooth 30 fps - twinkling and shooting stars,
    drifting clouds, a nebula, a passing satellite. Six colour themes (or your own colours), and the planets
    take on a hint of the theme colour so everything matches.
* **🧩 Matching app icons (optional):** turns the icons on *your* desktop into a pixel-moon set - glowing frames
  per app group, pastel pixel logos - with a pixel font for the desktop icon names only. Fully undoable.
* **🎛️ Easy settings:** a settings window to pick the world, theme, colours and which effects to show;
  changes apply within a second.
* **⚡ Lightweight & Automated:** Runs quietly in the background, handling wallpaper transitions automatically
  without draining system resources.

---

## 🖼️ Themes & Icon Preview

| Real / Photo Edition | Animated Pixel Edition |
| :---: | :---: |
| ![Photo edition](docs/photo-desktop.jpg) | ![Pixel edition](docs/pixel-desktop.png) |

**Pixel themes** - lavender, midnight, rose, mint, sunset, mono (or change any colour):

![Pixel themes](docs/themes.png)

**Photo edition** - the sky follows your local time, and special events get a label:

![Sky that follows the time of day](docs/photo-times.jpg)

![Earthshine and a supermoon](docs/photo-events.jpg)

**Optional matching desktop icons:**

<img src="docs/icons-desktop.png" alt="Pixel-moon desktop icons" width="330">

### Every world, both editions

Each picture shows the world's real phase at the moment it was captured.

| World | Animated Pixel Edition | Real / Photo Edition |
|---|---|---|
| **Moon** | ![Moon, pixel](docs/worlds/pixel-moon.png) | ![Moon, photo](docs/worlds/photo-moon.jpg) |
| **Mercury** | ![Mercury, pixel](docs/worlds/pixel-mercury.png) | ![Mercury, photo](docs/worlds/photo-mercury.jpg) |
| **Venus** | ![Venus, pixel](docs/worlds/pixel-venus.png) | ![Venus, photo](docs/worlds/photo-venus.jpg) |
| **Earth** (seen from the Moon) | ![Earth, pixel](docs/worlds/pixel-earth.png) | ![Earth, photo](docs/worlds/photo-earth.jpg) |
| **Mars** | ![Mars, pixel](docs/worlds/pixel-mars.png) | ![Mars, photo](docs/worlds/photo-mars.jpg) |
| **Jupiter** | ![Jupiter, pixel](docs/worlds/pixel-jupiter.png) | ![Jupiter, photo](docs/worlds/photo-jupiter.jpg) |
| **Saturn** | ![Saturn, pixel](docs/worlds/pixel-saturn.png) | ![Saturn, photo](docs/worlds/photo-saturn.jpg) |
| **Uranus** | ![Uranus, pixel](docs/worlds/pixel-uranus.png) | ![Uranus, photo](docs/worlds/photo-uranus.jpg) |
| **Neptune** | ![Neptune, pixel](docs/worlds/pixel-neptune.png) | ![Neptune, photo](docs/worlds/photo-neptune.jpg) |

---

## 🚀 Getting Started

### Prerequisites
* **Windows 10 or 11** - nothing else to install: it uses Windows PowerShell 5.1 and the .NET Framework that
  come with Windows
* An **internet connection** (one small NASA image per hour, one planet-data request per day)

### Installation
1. Clone the repository - or click **Code → Download ZIP** (or grab the latest release from the **Releases** tab)
   and unzip it to a folder it can stay in, e.g. `Documents\my-planet`:
   ```bash
   git clone https://github.com/phuongthi17012007-oss/my-planet.git
   ```
2. In that folder, right-click an empty spot → **Open in Terminal**, and run:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\Install.ps1               # Animated Pixel Edition
   powershell -ExecutionPolicy Bypass -File .\Install.ps1 -Style photo  # or Real / Photo Edition
   ```
   The wallpaper appears within about 10 seconds and starts by itself every time you sign in.
   No administrator rights needed; your desktop icons are not touched.
3. Open **My Planet Settings** from the Start menu to choose the world, theme and effects.
4. *(Optional)* Matching desktop icons - see [SETUP.md, step 4](SETUP.md#step-4---matching-desktop-icons-optional---skip-it-if-you-like).

Full step-by-step guide: **[SETUP.md](SETUP.md)**. Setting it up with an AI assistant? Point it to
**[AI_SETUP.md](AI_SETUP.md)** - it will first ask you a short table of choices.

### Uninstall
```powershell
powershell -ExecutionPolicy Bypass -File .\Uninstall.ps1
```

---

## 📦 What's included

**Required** = always installed and used. **Optional** = only if you choose it.

| Part | Status | Notes |
|---|---|---|
| Pixel engine (`LiveMoonPixel.ps1`, `PixelMoon.cs`) | **Required** (default) | animated, sits behind your desktop icons |
| Photo engine (`LiveMoon.ps1`, `PhotoMoon.cs`) | **Optional** alternative | choose one edition; never both at once |
| Settings (`settings.json`, `Settings.cs`) | **Required** | all looks and switches live here |
| Planets (`Planets.cs`, `textures/`) | **Required** files | showing a planet instead of the Moon is optional |
| Auto-start (`Install.ps1`, `Uninstall.ps1`) | **Required** for start-at-sign-in | no admin rights needed |
| Settings window (`Settings.ps1`) | **Optional** | or edit `settings.json` by hand |
| Themes, colours, World tint, effect switches | **Optional** | defaults: lavender, 30% tint, all effects on |
| Desktop icon set (`icons/`) | **Optional** | never touched by Install; fully undoable |
| Desktop helper (`icons/DesktopHelper.ps1`): themes new apps, desktop-only pixel font (`icons/font/`) | **Optional** | only with the icon set; font skipped with `-NoDesktopFont` |
| Screenshots (`docs/`) | not needed to run | for this page |

---

<a id="cautions"></a>
## ⚠️ Cautions

Measured on a 1920×1200 laptop screen. Details in [SETUP.md](SETUP.md#cautions---please-read).

| | Animated Pixel Edition | Real / Photo Edition |
|---|---|---|
| **RAM** | ~110 MB | ~130–180 MB |
| **CPU** | ~0.1–0.2% while animating, ~0% when hidden | well under 1% |
| **Battery** | 30 fps while the desktop is visible, 15 fps on battery (set 0 to freeze); pauses when a window is maximised or the PC is locked | redraws the picture every 15–30 s |
| **Disk** | tiny | rewrites the wallpaper image: ~1 GB/day of writes |
| **Network** | ~95 KB NASA image per hour + one planet request per day (old files deleted after 3 days) | same |

- Bigger screens use more memory (4K can roughly double it). Only the main screen is used.
- The optional icon set hides shortcut arrows PC-wide and asks for administrator approval once. Only the desktop
  icon names get the pixel font; File Explorer keeps its normal font. A ~25 MB helper keeps it that way and
  themes newly installed apps automatically.
  `icons\Undo-MoonIcons.ps1` restores everything.

---

## 🔭 How it works

- **Moon:** NASA Scientific Visualization Studio's *Dial-a-Moon* publishes one real Moon image per hour; the
  wallpaper fades smoothly from one hour to the next.
- **Planets:** NASA/JPL *Horizons* gives each planet's phase, the side facing Earth and the Sun's direction;
  surface maps are projected onto a sphere to match (Saturn's rings at their real tilt).
- **Animated Pixel Edition** draws in a window placed behind your desktop icons and re-attaches by itself if
  Explorer restarts. **Real / Photo Edition** updates the normal Windows wallpaper picture when it changes.

## 🙏 Credits

- Moon images: NASA Scientific Visualization Studio (Dial-a-Moon)
- Planet positions and phases: NASA/JPL Horizons
- Planet maps: [Solar System Scope](https://www.solarsystemscope.com/textures/), CC BY 4.0 (see `textures/CREDITS.txt`)
- Font: Pixelify Sans, SIL Open Font License 1.1 (see `icons/font/OFL.txt`)

Code: MIT License (see `LICENSE`).
