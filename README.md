<p align="center"><img src="docs/logo.png" width="96" alt="Calcmar logo"></p>

<h1 align="center">Calcmar</h1>

<p align="center"><b>A calculator for Windows 11, made of glass.</b><br>
It takes the colours of your wallpaper, moves on springs, and is one small exe.</p>

<p align="center">
  <a href="https://github.com/MaricStefan/calcmar/releases/latest"><img src="https://img.shields.io/github/v/release/MaricStefan/calcmar?label=version&color=7c5cf0" alt="Latest release"></a>
  <img src="https://img.shields.io/badge/Windows-11-7c5cf0" alt="Windows 11">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-7c5cf0" alt="MIT licence"></a>
  <a href="https://github.com/MaricStefan/calcmar/stargazers"><img src="https://img.shields.io/github/stars/MaricStefan/calcmar?style=flat&label=stars&color=7c5cf0" alt="GitHub stars"></a>
</p>

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/hero-dark.png"><img src="docs/hero-light.png" alt="Scientific keys, a sum with its result, and the history"></picture>

<div align="center">

### Download

| | |
| --- | --- |
| **Portable** | [Calcmar.exe](https://github.com/MaricStefan/calcmar/releases/latest/download/Calcmar.exe) · start it, nothing to install |
| **Installer** | one line in PowerShell, [below](#install) |

For Windows 11 on x64 · [All releases](https://github.com/MaricStefan/calcmar/releases)

</div>

<table align="center">
  <tr>
    <td align="center" width="25%"><h3>283 KB</h3>the whole program<br><sub>one file</sub></td>
    <td align="center" width="25%"><h3>6</h3>modes in one window<br><sub>from sums to graphs</sub></td>
    <td align="center" width="25%"><h3>1,134</h3>checks on every build<br><sub>0.1 + 0.2 is 0.3 here</sub></td>
    <td align="center" width="25%"><h3>0</h3>ads, accounts or tracking<br><sub>free and open source</sub></td>
  </tr>
</table>

## See it move

<p align="center"><img src="docs/calcmar.gif" alt="Calcmar opening, adding up, growing into the scientific, graph and convert modes, and changing from dark to light"></p>

Keys give way and light up where you touch them. Digits make room for new ones. After = the sum flies up and the result grows into
its place. Every movement can be interrupted, and there is none at all when Windows is told to show no animations.

## Features

<table>
  <tr>
    <td width="50%" valign="top"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/basic-dark.png"><img src="docs/basic-light.png" alt="A sum and its result"></picture><br><b>Basic</b><br>The result appears while you type. Percent works the way people mean it: 200 + 10% is 220.</td>
    <td width="50%" valign="top"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/science-dark.png"><img src="docs/science-light.png" alt="Scientific keys"></picture><br><b>Science</b><br>Powers, roots, logarithms, trigonometry in degrees or radians, and a second set of functions behind 2nd.</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/graph-dark.png"><img src="docs/graph-light.png" alt="Three curves"></picture><br><b>Graph</b><br>Up to four functions and the one being typed. Drag to move, wheel to zoom, point at a curve for its numbers.</td>
    <td width="50%" valign="top"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/programmer-dark.png"><img src="docs/programmer-light.png" alt="A number in four bases and its bits"></picture><br><b>Programmer</b><br>Hex, decimal, octal and binary at once, 8 to 64 bits. Click a bit to turn it over.</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/convert-dark.png"><img src="docs/convert-light.png" alt="Kilometres to miles"></picture><br><b>Convert</b><br>Thirteen kinds of units, with currencies at the day’s rate.</td>
    <td width="50%" valign="top"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/dates-dark.png"><img src="docs/dates-light.png" alt="A calendar and the days between two dates"></picture><br><b>Dates</b><br>The days between two dates, or the date so many days away.</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/themes-dark.png"><img src="docs/themes-light.png" alt="The list of themes"></picture><br><b>Your colours</b><br>From the wallpaper, from Windows, or one of six themes. Light, dark, or as Windows is.</td>
    <td width="50%" valign="top"><b>And the small things</b><br><br>• Backspace after = brings the sum back<br>• = again repeats the last step<br>• Click the result to copy it<br>• History you can click to use again<br>• Memory keys shared by all modes<br>• Keep it on top of other windows<br>• Names for screen readers, Tab and Space work</td>
  </tr>
</table>

If you like Calcmar, a ⭐ helps other people find it.

## Install

Paste this into PowerShell. It installs Calcmar for you alone, adds it to the Start menu, and needs no administrator rights:

```powershell
irm https://raw.githubusercontent.com/MaricStefan/calcmar/main/install.ps1 | iex
```

The same line updates it. Calcmar also looks once a day whether there is a newer version and then shows a button; nothing is
downloaded until you press it, and the settings have a switch that turns this off. To remove it:

```powershell
& ([scriptblock]::Create((irm https://raw.githubusercontent.com/MaricStefan/calcmar/main/install.ps1))) -Uninstall
```

> [!NOTE]
> Calcmar is not signed, so Windows may warn about the downloaded exe the first time: **More info**, then **Run anyway**.

**Coming from Glide?** That was the name until 1.1. The update button in Glide 1.1 brings this version, and the line above replaces
an installed Glide. Your settings come along.

## Keyboard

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

## Privacy

Calcmar uses the internet for two things, and sends nothing about you or your sums:

- **Exchange rates**: [Rates By Exchange Rate API](https://www.exchangerate-api.com), about once a day while Convert is on Currency. They are kept for when there is no connection.
- **Updates**: a question to GitHub about once a day, unless that is switched off.

## Known limits

- The glass shows the blurred wallpaper, not the windows behind it.
- Graphs are of functions y = f(x), in radians: no equations such as x² + y² = 1, no inequalities, no sliders.
- One number in memory, not a list. No gradians, and no degrees with minutes and seconds.
- Windows 10 with .NET Framework 4.8 should work too, but has not been tried.

## Building

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

This uses the C# compiler that is part of Windows, runs the tests and writes `bin\Calcmar.exe`. With `-Dev` there is also
`CalcmarDev.exe`: `--check <file>` clicks and types through every mode, `--time <file>` measures the frames, and `--page docs` makes
the pictures on this page.

<details>
<summary>What is where</summary>

| | |
| --- | --- |
| `src/Engine.cs`, `src/Bits.cs` | numbers and expressions, programmer mode |
| `src/World.cs`, `src/Plot.cs` | rates and dates, graphs |
| `src/Motion.cs`, `src/Parts.cs` | springs; keys, glass and moving text |
| `src/Look.cs`, `src/App.cs` | colours and wallpaper, the window |
| `src/Update.cs` | updates |

Settings are in `%LOCALAPPDATA%\Calcmar\settings.txt`.
</details>

## Thanks

The look and the way things move are inspired by [Smooth](https://github.com/fursonek/smooth). No code is shared.

[MIT](LICENSE)
