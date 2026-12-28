# Glide

A calculator for Windows 11 made of glass, in the spirit of [Smooth](https://github.com/fursonek/smooth). One small native
program: no browser engine, nothing to install. It shares no code with Smooth, only the idea of how things should look and move.

![Dark theme with scientific keys and history](docs/dark.png)
![Graphs in the light theme](docs/light.png)
![Programmer mode](docs/programmer.png)
![Choosing a theme](docs/themes.png)

- **Basic, Science, Convert, Programmer, Graph, Dates.** The glass grows on springs and the number pad stays where it is.
- **Programmer**: hex, decimal, octal and binary at once, 8 to 64 bits, AND, OR, XOR, NOT, NAND, NOR, shifts, rotation. Click a bit to turn it over.
- **Graph**: up to four functions of x and the one being typed. Drag to move, wheel to zoom, double click to go back, point at a curve for its numbers.
- **Convert**: thirteen kinds of units, currencies among them. **Dates**: the days between two dates, or the date so many days away.
- **Memory** keys, shared by all modes.
- **The result while you type**, brackets, percent the way people mean it (200 + 10% = 220), decimal arithmetic (0.1 + 0.2 = 0.3).
- **Backspace after =** brings the sum back. Pressing = again repeats the last step.
- **Themes**: colours from the wallpaper, from the Windows accent colour, or one of six of its own. Light and dark follow Windows until you choose.
- No movement when Windows is told to show no animations. Names for screen readers, Tab and Space work.

| Keys | |
|---|---|
| Enter, Esc, Backspace, F9 | equals, clear, delete, change sign |
| Ctrl+1 to 6 | Basic, Science, Convert, Programmer, Graph, Dates |
| Ctrl+M, Ctrl+P, Ctrl+Q, Ctrl+R | memory: store, add, subtract, recall |
| Ctrl+H, Ctrl+L, Ctrl+T, Ctrl+W | history, light or dark, keep on top, close |
| Ctrl+C, Ctrl+V | copy the result (or click it), paste a number or a sum |
| s c t l n r p e ^ ! m | sin, cos, tan, log, ln, √, π, e, power, factorial, mod |
| x | the variable, in Graph |
| a to f, & \| ^ ~ < > | in Programmer: digits, AND, OR, XOR, NOT, shifts |

## Getting it

Paste this into PowerShell. It installs Glide for you alone, adds it to the Start menu, and needs no administrator rights:

```powershell
irm https://raw.githubusercontent.com/MaricStefan/glide/main/install.ps1 | iex
```

From 1.1 on, Glide looks once a day whether there is a newer version and then shows a button. Nothing is downloaded until you press it.
Pressing it fetches the new Glide.exe from GitHub, checks it, and restarts Glide. The sun button has a switch that turns this off.
The line above updates it too, also from 1.0. To remove Glide:

```powershell
& ([scriptblock]::Create((irm https://raw.githubusercontent.com/MaricStefan/glide/main/install.ps1))) -Uninstall
```

Or without installing: download `Glide.exe` from the [latest release](https://github.com/MaricStefan/glide/releases/latest) and start it. It is one file.
It is not signed, so Windows may warn about it the first time: *More info*, then *Run anyway*.

Made for Windows 11 on x64. Windows 10 with .NET Framework 4.8 should work too, but has not been tried.

## Building

    powershell -ExecutionPolicy Bypass -File build.ps1

This uses the C# compiler that is part of Windows, runs the tests and writes `bin\Glide.exe`. With `-Dev` there is also
`GlideDev.exe`: `--shots <folder>` takes pictures of itself, `--check <file>` clicks and types through every mode, `--time <file>` measures the frames.

## Known limits

- The glass shows the blurred wallpaper, not the windows behind it.
- Graphs are of functions y = f(x), in radians: no equations such as x² + y² = 1, no inequalities, no sliders.
- One number in memory, not a list. No gradians, and no degrees with minutes and seconds.

## What it uses the internet for

- **Exchange rates**: [Rates By Exchange Rate API](https://www.exchangerate-api.com). Glide asks for them when Convert is open on Currency, about once a day, and
keeps them for when there is no connection.
- **Updates**: a question to GitHub about once a day, unless that is switched off.

Nothing else, and it sends nothing about you or your sums.

`src/Engine.cs` numbers and expressions · `src/Bits.cs` programmer mode · `src/World.cs` rates and dates · `src/Plot.cs` graph and bits · `src/Update.cs` updates · `src/Motion.cs` springs · `src/Look.cs` colours and wallpaper · `src/Parts.cs` keys,
glass, moving text · `src/App.cs` the window. Settings are in `%LOCALAPPDATA%\Glide\settings.txt`.

## Licence

[MIT](LICENSE)
