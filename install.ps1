# Installs or updates Calcmar for the current user. No administrator rights needed.
#   irm https://raw.githubusercontent.com/MaricStefan/calcmar/main/install.ps1 | iex
# Removes it again:
#   & ([scriptblock]::Create((irm https://raw.githubusercontent.com/MaricStefan/calcmar/main/install.ps1))) -Uninstall
param(
    [switch]$Uninstall,
    [switch]$NoStart,
    [string]$Folder = "$env:LOCALAPPDATA\Programs\Calcmar",
    [string]$Menu = [Environment]::GetFolderPath('Programs')
)
# In a block of its own, so that nothing set here stays behind in the caller's session.
& {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue'
    $exe = Join-Path $Folder 'Calcmar.exe'
    $lnk = Join-Path $Menu 'Calcmar.lnk'
    $shell = New-Object -ComObject WScript.Shell

    # A running program cannot be replaced. Only the installed copy is closed, never another one.
    function Close-Calcmar($path = $exe) {
        $open = @(Get-Process Calcmar, Glide -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $path })
        foreach ($p in $open) {
            Write-Host 'Closing Calcmar...'
            [void]$p.CloseMainWindow()
            if (-not $p.WaitForExit(5000)) { throw 'Calcmar is still open. Close it and try again.' }
        }
    }

    if ($Uninstall) {
        Close-Calcmar
        if ((Test-Path $lnk) -and $shell.CreateShortcut($lnk).TargetPath -eq $exe) { Remove-Item $lnk }
        if (Test-Path $exe) { Remove-Item $exe }
        if ((Test-Path $Folder) -and -not (Get-ChildItem $Folder -Force)) { Remove-Item $Folder }
        Write-Host "Calcmar is removed. Its settings are still in $env:LOCALAPPDATA\Calcmar."
        return
    }

    if (-not [Environment]::Is64BitOperatingSystem) { throw 'Calcmar needs 64-bit Windows.' }
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    New-Item -ItemType Directory -Force $Folder | Out-Null

    Write-Host 'Downloading Calcmar...'
    $new = "$exe.new"
    try {
        Invoke-WebRequest 'https://github.com/MaricStefan/calcmar/releases/latest/download/Calcmar.exe' -OutFile $new -UseBasicParsing
        $bytes = [IO.File]::ReadAllBytes($new)
        if ($bytes.Length -lt 1024 -or $bytes[0] -ne 0x4D -or $bytes[1] -ne 0x5A) { throw 'The download is not a program. Try again later.' }
        Close-Calcmar
        Move-Item $new $exe -Force
    }
    finally { if (Test-Path $new) { Remove-Item $new } }

    $s = $shell.CreateShortcut($lnk)
    $s.TargetPath = $exe
    $s.WorkingDirectory = $Folder
    $s.Description = 'Calculator'
    $s.Save()

    # Up to 1.1 this was called Glide. What the old installer put here is replaced.
    $oldExe = Join-Path (Split-Path $Folder) 'Glide\Glide.exe'
    $oldLnk = Join-Path $Menu 'Glide.lnk'
    if (Test-Path $oldExe) {
        Close-Calcmar $oldExe
        Remove-Item $oldExe
        if (-not (Get-ChildItem (Split-Path $oldExe) -Force)) { Remove-Item (Split-Path $oldExe) }
        if ((Test-Path $oldLnk) -and $shell.CreateShortcut($oldLnk).TargetPath -eq $oldExe) { Remove-Item $oldLnk }
    }

    Write-Host "Calcmar is installed in $Folder and in the Start menu."
    if (-not $NoStart) { Start-Process $exe }
}
