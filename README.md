# Glide

A calculator for Windows 11 made of glass, in the spirit of [Smooth](https://github.com/fursonek/smooth). One small native
program: no browser engine, nothing to install. It shares no code with Smooth, only the idea of how things should look and move.

![Dark theme with scientific keys and history](docs/dark.png)
![Light theme with unit conversion](docs/light.png)

- **Basic, Science, Convert.** The glass grows on springs and the number pad stays where it is.
- **The result while you type**, brackets, percent the way people mean it (200 + 10% = 220), decimal arithmetic (0.1 + 0.2 = 0.3).
- **Backspace after =** brings the sum back. Pressing = again repeats the last step.
- **Colours follow the wallpaper**, light and dark follow Windows until you choose.
- No movement when Windows is told to show no animations. Names for screen readers, Tab and Space work.

| Keys | |
|---|---|
| Enter, Esc, Backspace, F9 | equals, clear, delete, change sign |
| Ctrl+1 / 2 / 3 | Basic, Science, Convert |
| Ctrl+H, Ctrl+L, Ctrl+T, Ctrl+W | history, light or dark, keep on top, close |
| Ctrl+C, Ctrl+V | copy the result (or click it), paste a number or a sum |
| s c t l n r p e ^ ! m | sin, cos, tan, log, ln, √, π, e, power, factorial, mod |

## Getting it

Paste this into PowerShell. It installs Glide for you alone, adds it to the Start menu, and needs no administrator rights:

```powershell
irm https://raw.githubusercontent.com/MaricStefan/glide/main/install.ps1 | iex
```

The same line updates it later. To remove it:

```powershell
& ([scriptblock]::Create((irm https://raw.githubusercontent.com/MaricStefan/glide/main/install.ps1))) -Uninstall
```

Or without installing: download `Glide.exe` from the [latest release](https://github.com/MaricStefan/glide/releases/latest) and start it. It is one file.
It is not signed, so Windows may warn about it the first time: *More info*, then *Run anyway*.

Made for Windows 11 on x64. Windows 10 with .NET Framework 4.8 should work too, but has not been tried.

## Building

    powershell -ExecutionPolicy Bypass -File build.ps1

This uses the C# compiler that is part of Windows, runs the tests and writes `bin\Glide.exe`. With `-Dev` there is also
`GlideDev.exe`: `--shots <folder>` takes pictures of itself, `--time <file>` measures the frames.

## Known limits

- The glass shows the blurred wallpaper, not the windows behind it.
- Memory keys, programmer mode, graphs and currencies are not there.

`src/Engine.cs` numbers and expressions · `src/Motion.cs` springs · `src/Look.cs` colours and wallpaper · `src/Parts.cs` keys,
glass, moving text · `src/App.cs` the window. Settings are in `%LOCALAPPDATA%\Glide\settings.txt`.

## Licence

[MIT](LICENSE)
