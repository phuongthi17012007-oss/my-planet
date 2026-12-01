# My Planet - setup guide (for people)

About 5 minutes. You don't need to be technical: you copy a few commands and press Enter.

## What you need

- Windows 10 or 11
- An internet connection (it downloads a small Moon picture from NASA about once an hour, and planet
  positions once a day)
- Nothing to install - it uses PowerShell, which every Windows PC already has

## Step 1 - Download

1. On the GitHub page, click the green **Code** button, then **Download ZIP**
   (or `git clone https://github.com/phuongthi17012007-oss/my-planet.git` if you use git).
2. Right-click the ZIP > **Extract All...** and put the folder somewhere it can stay, for example
   `Documents\my-planet`. (Don't run it from inside the ZIP or from Downloads if you clean that folder -
   the wallpaper runs from this folder every time you sign in.)

## Step 2 - Install the wallpaper (required)

1. Open the folder, right-click an empty spot, choose **Open in Terminal**.
2. Copy this line, paste it, press **Enter**:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\Install.ps1
   ```

   That's the **Animated Pixel Edition**. For the **Real / Photo Edition** use this line instead:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\Install.ps1 -Style photo
   ```

3. Within about 10 seconds the wallpaper appears. Minimise your windows to see it.
   It also starts by itself every time you sign in (shortcut **My Planet** in your Startup folder).

Nothing here needs administrator rights, and nothing on your desktop icons changes.

## Step 3 - Choose your look (optional)

Open the Start menu and search **My Planet Settings**:

- **World** - the Moon, or Mercury, Venus, Earth (seen from the Moon), Mars, Jupiter, Saturn, Uranus, Neptune.
  It shows that world's real phase and the side facing us right now: the pixel edition redraws a planet
  every 5 seconds, the photo edition about every 15-30 seconds. Real planets move slowly, so changes are
  gentle - Jupiter, the fastest, turns about one pixel every minute or two.
- **Theme** *(pixel edition)* - lavender, midnight, rose, mint, sunset, mono; click a colour swatch to change
  one colour.
- **World tint** *(pixel edition)* - how much the Moon and planets take on the theme colours: shadows lean
  toward the nebula colour, highlights toward the clouds. 30% by default; 0 = natural colours.
- **Elements** *(pixel edition)* - turn each effect on/off; sliders: middle = normal, left = less, right = more.
- **Moon size / Frame rate / On battery** - on battery the frame rate drops to this value (0 = freeze).
- **Photo version** - stars & Milky Way, sky colour by time of day, earthshine, info panel, event labels,
  moon size.

Press **Apply** - the wallpaper changes within a second. Changing the **World** restarts the pixel edition
by itself (a short blink).

## Step 4 - Matching desktop icons (optional - skip it if you like)

This turns the icons on your desktop into a matching pixel-moon set. It is **completely optional**
and **separate** from the wallpaper. Read the cautions below first: it changes a few Windows settings.

```powershell
cd icons
powershell -ExecutionPolicy Bypass -File .\MoonIcons.ps1 -Extract    # read your icons
powershell -ExecutionPolicy Bypass -File .\MoonIcons.ps1 -Preview    # look at icons\preview\sheet.png
powershell -ExecutionPolicy Bypass -File .\MoonIcons.ps1 -Build
powershell -ExecutionPolicy Bypass -File .\Apply-MoonIcons.ps1      # Windows asks for approval once
```

The icon names on the desktop get the pixel font **Pixelify Sans**; File Explorer and everything else keep
your normal font. Don't want the pixel font? Add `-NoDesktopFont` to the last command.

**New apps are themed by themselves.** After applying, a small helper keeps an eye on your desktop: when you
install a new app, or an app update puts its plain icon back (some updaters rewrite their shortcut), it builds
a matching icon in the same style within a few seconds. To leave an app untouched, write its name on a line in
`icons\skip.txt`. Picture-like icons (a character on a background) can be zoomed into in the `$Zoom` table at
the top of `MoonIcons.ps1`. Shortcuts on the shared Public desktop need admin rights: re-run
`Apply-MoonIcons.ps1` for those.

Changed your mind? Put everything back exactly as it was:

```powershell
powershell -ExecutionPolicy Bypass -File .\Undo-MoonIcons.ps1
```

## Uninstall

In the main folder:

```powershell
powershell -ExecutionPolicy Bypass -File .\Uninstall.ps1
```

It stops the wallpaper, removes its shortcuts and (if you applied them) restores your original icons.
Then you can delete the folder.

## Cautions - please read

**Battery**
- The **pixel** style animates at 30 frames per second whenever you can see the desktop. The CPU cost
  is tiny (about 0.1-0.2% on a normal laptop), but keeping the screen refreshing does use some battery.
  It automatically drops to 15 fps on battery, and stops completely while a window is maximised or
  full screen and while the PC is locked.
- For the longest battery life, set **On battery** to **0** in the settings (the picture freezes on
  battery) or use the **photo** style, which only changes the picture every 15-30 seconds.

**Memory (RAM)** - measured on a 1920x1200 screen:
- Pixel style: about **110 MB**
- Photo style: about **130-180 MB** (a little more when showing a planet)
- Bigger screens use more: a 4K screen can roughly double it.
- Don't run both styles at the same time - Install.ps1 stops the other one for you.

**Disk and network**
- Downloads one small NASA image (~95 KB) per hour, plus one planet data request per day.
  Old downloads are deleted after 3 days, so the `cache` folder stays small.
- The photo style re-saves the wallpaper picture (~150-300 KB) every 15-30 seconds. Modern SSDs
  handle this easily, but it adds up to roughly 1 GB of writes a day.
- With no internet it keeps showing the last picture and tries again every minute.

**Only if you apply the optional icons**
- A small helper starts at sign-in (about **25 MB** of RAM, lowest priority, asleep almost all the time).
  It themes new apps and apps whose update reset their icon, and gives only the **desktop** icon names the
  pixel font - File Explorer, including its left navigation pane, keeps your normal font. It re-applies the
  font after Explorer restarts. Building one new icon takes a few seconds of CPU, only when that happens.
- Windows asks for **administrator approval once** (to change shortcuts shared by all users and to hide
  the little shortcut arrows - the arrow change applies to the whole PC).
- `.exe` files on the desktop (like installers) can't get a custom icon in Windows - they stay as they are.
- Everything is backed up first; `Undo-MoonIcons.ps1` restores it all.

**Other**
- Only the **main screen** gets the wallpaper on multi-monitor setups.
- Some antivirus tools are wary of PowerShell scripts that start at sign-in. The scripts are plain
  text - you can read every line before running them.

## If something looks wrong

| What you see | What to do |
|---|---|
| Desktop is black or shows the old picture | Wait 30 seconds after signing in; if still wrong, run `Install.ps1` again |
| Wallpaper stopped after Windows updated | Run `Install.ps1` again |
| Planet looks frozen | It is moving - just slowly. Compare after a few minutes (Jupiter) or days (phases) |
| Colours look too purple / too plain | Move **World tint** in the settings (0 = natural colours) |
| Need details | Open `cache\pixel.log` - it lists every start, download and problem |
