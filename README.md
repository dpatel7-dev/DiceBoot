# DiceBoot

**Your PC, fixed by a die in boots.** DiceBoot is a Windows app for people who don't speak computer. Say what's
wrong in your own words, and Boot finds it, fixes what it can, and walks you through the rest one step at a time.
It's also where your apps live: it's [Project CLI Access](https://github.com/dpatel7-dev/Project-CLI-Access) for
Windows, without the terminal.

![A desk with a PC on it. The drive inside glows red, the printer yellow, and it's raining on the monitor. Beside it: What's wrong? Your drive is almost full.](docs/desk.png)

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
- **Check-up.** Looks at 13 parts of your PC, from the drive to the clock, and tells you what matters in plain words. The desk shows it:
  whatever needs you glows, and Boot hops over to it. Click any part to ask about just that.
- **Apps.** Everything from Project CLI Access: get it, open it, update it, remove it. Anything `pca` already installed shows up too.
- **Tools.** Ten small ones Windows doesn't have, or hides well:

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
- **Report.** One click copies a short, plain summary to send to whoever usually helps you.

![It won't print: 3 things are stuck waiting to print, with a button to clear them. Boot stands by the printer.](docs/printer.png)

![The desk at night, with the tools beside it](docs/tools.png)

![The shelf: a pixel animal for each app you have](docs/apps.png)

## Is it safe?

- **It isn't an administrator.** The few repairs that need one ask Windows first, one at a time. You press Yes or No, that one
  repair runs, and it's over.
- **It uses Windows' own repair tools** (the ones a technician would type), and says what each does and how long it takes before you press it.
- **It's careful with your files.** *Clear out old leftovers* only touches temporary files nobody has used for two days. Space finder moves a file to
  the Recycle Bin, and only when you ask. The one thing that deletes for good is *Empty the Recycle Bin*, and it checks with you first.
- **Nothing about you or your PC is sent anywhere.** It goes online to see if the internet works, what time it is, whether apps
  have newer versions, and to get the ones you ask for.
- **It can't fix everything.** Broken hardware is broken. DiceBoot tells you when it's time for a repair shop.

## Remove it

Settings, Apps, Installed apps, DiceBoot, Uninstall. The apps you installed with it stay.

## For people who like code

Nothing to install first: it builds with the C# compiler that's already in Windows.

```
powershell -ExecutionPolicy Bypass -File build.ps1 -Run     build it and open it
powershell -ExecutionPolicy Bypass -File build.ps1 -Test    run the tests
powershell -ExecutionPolicy Bypass -File dev\serve.ps1      just the page, in a browser, with a made-up PC
```

In VS Code, Ctrl + Shift + B builds and opens it.

| | |
| --- | --- |
| `src/` | the Windows side, in C#: checks (`Checks.cs`), what they mean (`Doctor.cs`), fixes (`Fixes.cs`), and the only things the page may ask for (`Bridge.cs`) |
| `web/` | the window: the 3D desk (`desk.js`, `stage.js`), and everything Boot knows (`know.js`) |
| `tests/` | they change nothing on your PC |

Want to teach Boot a new problem? Add it to `WRONG` in `web/know.js`: its name, the words people use for it, and the steps.

MIT licence. It uses [three.js](https://threejs.org) (MIT), [Microsoft WebView2](https://developer.microsoft.com/microsoft-edge/webview2/)
(its licence is in `lib/webview2`) and Rounded M+ (OFL, in `web/fonts`).
