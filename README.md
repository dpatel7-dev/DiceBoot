<img src="docs/icon.png" width="96" alt="DiceBoot's logo: the black DiceOS die, with an orange power button on one side">

# DiceBoot

**Your PC, fixed by a die in boots.** DiceBoot is a Windows app for people who don't speak computer. Say what's
wrong in your own words, and Boot finds it, fixes what it can, and walks you through the rest one step at a time.
It's also where your apps live: it's [Project CLI Access](https://github.com/dpatel7-dev/Project-CLI-Access) for
Windows, without the terminal.

![A menu in big pixels, in front of green hills. Boot, a die in orange boots, stands on top and says: Your drive is almost full, and 2 more. Beside the menu is a list of power tools.](docs/home.png)

## Get it

Press the Windows key, type `cmd`, press Enter. Paste this line and press Enter:

```
curl.exe -fsSL https://raw.githubusercontent.com/dpatel7-dev/DiceBoot/main/install.ps1 | powershell -NoProfile -ExecutionPolicy Bypass -Command "[Console]::In.ReadToEnd() | iex"
```

DiceBoot opens by itself, and it's in Start and on your desktop from then on. No administrator password needed.
It needs 64-bit Windows 10 or 11.

**Windows says it blocked it?** DiceBoot is built on your own PC and isn't signed by a company, so Smart App Control
(on some newer PCs) may refuse to run it. There's no way to let just one app through, and turning Smart App Control
off is a real loss of protection, so in that case DiceBoot isn't for that PC.

## What it does

- **Fix.** Type what's wrong however you'd say it (*my pritner wont work* is fine), or pick from 28 problems. DiceBoot checks
  the likely causes first, then gives you one step at a time and asks *Did that fix it?*
- **Check-up.** Looks at 13 parts of your PC, from the drive to the clock, and tells you what matters in plain words. Boot stands
  on the menu and tells you the most important one.
- **My gear.** Your mice, keyboards, speakers, microphones and controllers. DiceBoot downloads the maker's own software straight from the maker (G HUB, Synapse, iCUE, and small ones like Montech, Womier and Redragon), tests
  them (does the mouse report as often as it says? does a button double click by itself?), and manages what it can: battery, DPI and report rate on
  Logitech mice, lights on keyboards that speak [VIA](https://usevia.app), and Windows' own settings for the rest.
- **Apps.** Everything from Project CLI Access: get it, open it, update it, remove it. Anything `pca` already installed shows up too.
- **Power tools.** Ten small ones Windows doesn't have, or hides well:

| | |
| --- | --- |
| **What's slowing me down** | which apps use the most, and a button to close them |
| **Starts by itself** | what opens when you turn on the PC, and which ones are safe to switch off |
| **Space finder** | your biggest files, wherever they hide |
| **Keep on top** | a window stays in front of the others (Ctrl + Alt + P, in any app) |
| **Arrange windows** | lines them up side by side, in five shapes |
| **Colour picker** | click anything to copy its colour (Ctrl + Alt + C, in any app) |
| **Stay awake** | the PC won't sleep until you say so |
| **Rename a bunch** | tidy names for lots of files at once, and you see them all first |
| **Shrink pictures** | smaller copies to email; the originals stay as they are |
| **What's using this file?** | for when it won't delete |

- **Oops.** Everything DiceBoot changed, newest first, with Undo for whatever can be undone.
- **Somewhere new every time.** Behind the menu is one of [DiceOS](https://github.com/dpatel7-dev/DiceOS)'s twelve moving worlds, with a different landscape each
  time you open it. Shuffle goes somewhere else, and Detailed or Simple chooses how much is going on. Dark mode is night there.
- **Report.** One click copies a short, plain summary to send to whoever usually helps you.

![It won't print: 3 things are stuck waiting to print, with a button to clear them. Autumn trees behind.](docs/printer.png)

![A G305 mouse's page: battery 70%, a slider for its speed, and how often it reports](docs/gear.png)

![The same menu at night, in front of a city](docs/night.png)

![The shelf: a pixel animal for each app you have](docs/apps.png)

## Is it safe?

- **It isn't an administrator.** The few repairs that need one ask Windows first, one at a time. You press Yes or No, that one
  repair runs, and it's over.
- **It uses Windows' own repair tools** (the ones a technician would type), and says what each does and how long it takes before you press it.
- **It's careful with your files.** *Clear out old leftovers* only touches temporary files nobody has used for two days. Space finder moves a file to
  the Recycle Bin, and only when you ask. The one thing that deletes for good is *Empty the Recycle Bin*, and it checks with you first.
- **Nothing about you or your PC is sent anywhere.** It goes online to see if the internet works, what time it is, whether it or your apps
  have newer versions, and to get the ones you ask for.
- **It updates itself** from this page, after you close it. Settings has a switch for that.
- **It can't fix everything.** Broken hardware is broken. DiceBoot tells you when it's time for a repair shop.

## Remove it

Settings, Apps, Installed apps, DiceBoot, Uninstall. The apps you installed with it stay.

## For people who like code

Nothing to install first: it builds with the C# compiler that's already in Windows.

```
powershell -ExecutionPolicy Bypass -File build.ps1 -Run     build it and open it
powershell -ExecutionPolicy Bypass -File build.ps1 -Test    run the tests
powershell -ExecutionPolicy Bypass -File dev\serve.ps1      just the page, in a browser, with a made-up PC
node dev/serve.mjs                                          the same, on a computer without Windows
```

In VS Code, Ctrl + Shift + B builds and opens it.

| | |
| --- | --- |
| `src/` | the Windows side, in C#: checks (`Checks.cs`), what they mean (`Doctor.cs`), fixes (`Fixes.cs`), your gear (`Gear.cs`, `Software.cs`, `Hid.cs`, `Logitech.cs`, `Via.cs`), and the only things the page may ask for (`Bridge.cs`) |
| `web/` | the window: the menu (`app.js`), Boot (`boot.js`), the worlds behind (`backdrop.js`, `worlds/`), your gear (`gear.js`), and everything Boot knows (`know.js`) |
| `tests/` | they change nothing on your PC |

Want to teach Boot a new problem? Add it to `WRONG` in `web/know.js`: its name, the words people use for it, and the steps.

MIT licence. The worlds come from DiceOS (MIT). It uses [Microsoft WebView2](https://developer.microsoft.com/microsoft-edge/webview2/)
(its licence is in `lib/webview2`), [Pixelarticons](https://pixelarticons.com) (MIT, `web/icons-LICENSE.txt`), and the fonts Jersey 10 and IBM Plex Mono (OFL, in `web/fonts`).
How Logitech's devices talk was worked out by [Solaar](https://github.com/pwr-Solaar/Solaar) and [libratbag](https://github.com/libratbag/libratbag); DiceBoot's code for it is its own.
