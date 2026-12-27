# Installs or updates Glide for the current user. No administrator rights needed.
#   irm https://raw.githubusercontent.com/MaricStefan/glide/main/install.ps1 | iex
# Removes it again:
#   & ([scriptblock]::Create((irm https://raw.githubusercontent.com/MaricStefan/glide/main/install.ps1))) -Uninstall
param(
    [switch]$Uninstall,
    [switch]$NoStart,
    [string]$Folder = "$env:LOCALAPPDATA\Programs\Glide",
    [string]$Menu = [Environment]::GetFolderPath('Programs')
)
# In a block of its own, so that nothing set here stays behind in the caller's session.
& {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue'
    $exe = Join-Path $Folder 'Glide.exe'
    $lnk = Join-Path $Menu 'Glide.lnk'
    $shell = New-Object -ComObject WScript.Shell

    # A running program cannot be replaced. Only the installed copy is closed, never another one.
    function Close-Glide {
        $open = @(Get-Process Glide -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe })
        foreach ($p in $open) {
            Write-Host 'Closing Glide...'
            [void]$p.CloseMainWindow()
            if (-not $p.WaitForExit(5000)) { throw 'Glide is still open. Close it and try again.' }
        }
    }

    if ($Uninstall) {
        Close-Glide
        if ((Test-Path $lnk) -and $shell.CreateShortcut($lnk).TargetPath -eq $exe) { Remove-Item $lnk }
        if (Test-Path $exe) { Remove-Item $exe }
        if ((Test-Path $Folder) -and -not (Get-ChildItem $Folder -Force)) { Remove-Item $Folder }
        Write-Host "Glide is removed. Its settings are still in $env:LOCALAPPDATA\Glide."
        return
    }

    if (-not [Environment]::Is64BitOperatingSystem) { throw 'Glide needs 64-bit Windows.' }
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    New-Item -ItemType Directory -Force $Folder | Out-Null

    Write-Host 'Downloading Glide...'
    $new = "$exe.new"
    try {
        Invoke-WebRequest 'https://github.com/MaricStefan/glide/releases/latest/download/Glide.exe' -OutFile $new -UseBasicParsing
        $bytes = [IO.File]::ReadAllBytes($new)
        if ($bytes.Length -lt 1024 -or $bytes[0] -ne 0x4D -or $bytes[1] -ne 0x5A) { throw 'The download is not a program. Try again later.' }
        Close-Glide
        Move-Item $new $exe -Force
    }
    finally { if (Test-Path $new) { Remove-Item $new } }

    $s = $shell.CreateShortcut($lnk)
    $s.TargetPath = $exe
    $s.WorkingDirectory = $Folder
    $s.Description = 'Calculator'
    $s.Save()

    Write-Host "Glide is installed in $Folder and in the Start menu."
    if (-not $NoStart) { Start-Process $exe }
}
