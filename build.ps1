# Builds Calcmar with the C# compiler that is part of Windows. Nothing to install.
#   .\build.ps1         tests, then bin\Calcmar.exe
#   .\build.ps1 -Dev    also bin\CalcmarDev.exe, which can photograph itself (--shots <folder>),
#                       and makes the pictures of the GitHub page (--page docs)
param([switch]$Dev)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$csc = "$fx\csc.exe"
$bin = "$root\bin"
New-Item -ItemType Directory -Force $bin | Out-Null

& $csc /nologo /codepage:65001 /out:"$bin\tests.exe" "$root\src\Engine.cs" "$root\src\Bits.cs" "$root\src\World.cs" "$root\src\Update.cs" "$root\tests\EngineTests.cs"
if ($LASTEXITCODE) { throw 'The tests do not compile' }
& "$bin\tests.exe"
if ($LASTEXITCODE) { throw 'Tests failed' }

$common = @('/nologo', '/codepage:65001', '/target:winexe', '/optimize+', '/platform:x64', "/win32manifest:$root\res\app.manifest", "/lib:$fx,$fx\WPF",
    '/r:PresentationFramework.dll', '/r:PresentationCore.dll', '/r:WindowsBase.dll', '/r:System.Xaml.dll', '/r:UIAutomationTypes.dll', '/r:UIAutomationProvider.dll')
if (Test-Path "$root\res\calcmar.ico") { $common += "/win32icon:$root\res\calcmar.ico" }
$src = Get-ChildItem "$root\src\*.cs" | ForEach-Object FullName
if ($Dev) {
    & $csc @common /define:DEV /out:"$bin\CalcmarDev.exe" @src "$root\tests\Shots.cs" "$root\tests\Page.cs"
    if ($LASTEXITCODE) { throw 'Build failed' }
}
& $csc @common /out:"$bin\Calcmar.exe" @src
if ($LASTEXITCODE) { throw 'Build failed' }
# Glide 1.1 only takes an update that is called Glide, so every release carries the same program under that name too.
& $csc @common /out:"$bin\Glide.exe" @src
if ($LASTEXITCODE) { throw 'Build failed' }
Get-Item "$bin\Calcmar.exe", "$bin\Glide.exe" | Select-Object FullName, Length
