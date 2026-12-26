# DiceBoot's installer (Windows 10 or 11, 64-bit). No administrator password, nothing outside your user folder.
#
# Press the Windows key, type cmd, press Enter, paste this line and press Enter:
#
#   curl.exe -fsSL https://raw.githubusercontent.com/dpatel7-dev/DiceBoot/main/install.ps1 | powershell -NoProfile -ExecutionPolicy Bypass -Command "[Console]::In.ReadToEnd() | iex"
#
# What it does:
#   1. downloads DiceBoot's code from GitHub
#   2. builds it here, with the C# compiler that's already in Windows
#   3. puts it in  %LOCALAPPDATA%\Programs\DiceBoot  with a shortcut in Start and on the desktop
#
# Run it again to update. To remove it: Settings, Apps, Installed apps, DiceBoot, Uninstall.
#
# For testing: DICEBOOT_SOURCE (a folder with the code, instead of GitHub), DICEBOOT_DIR (another place to put it),
# DICEBOOT_QUIET=1 (give up if DiceBoot is open, instead of closing it), DICEBOOT_NO_SHORTCUTS=1 (no shortcuts and no line in Installed apps), DICEBOOT_OPEN=0 (don't open it at the end).

& {
  $ErrorActionPreference = 'Stop'
  $ProgressPreference = 'SilentlyContinue'   # makes downloads much faster on PowerShell 5.1
  $repo = 'dpatel7-dev/DiceBoot'
  $dir = if ($env:DICEBOOT_DIR) { [IO.Path]::GetFullPath($env:DICEBOOT_DIR) } else { Join-Path $env:LOCALAPPDATA 'Programs\DiceBoot' }
  $exe = Join-Path $dir 'DiceBoot.exe'; $quiet = $env:DICEBOOT_NO_SHORTCUTS -eq '1'
  function Say([string]$Text) { Write-Host "  > $Text" }
  try { [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12 } catch { }

  Write-Host ''; Write-Host '  DiceBoot'; Write-Host ''
  if (-not [Environment]::Is64BitOperatingSystem) { throw 'DiceBoot needs 64-bit Windows.' }
  # an existing folder is only ever replaced when it's DiceBoot's own
  if ((Test-Path $dir) -and -not (Test-Path $exe) -and (Get-ChildItem $dir -Force | Select-Object -First 1)) { throw "There's something else in $dir already, so nothing was changed." }

  $tmp = Join-Path ([IO.Path]::GetTempPath()) ('diceboot-' + [Guid]::NewGuid().ToString('N')); New-Item -ItemType Directory -Path $tmp | Out-Null
  try {
    if ($env:DICEBOOT_SOURCE) { $src = [IO.Path]::GetFullPath($env:DICEBOOT_SOURCE) }
    else {
      Say 'Downloading DiceBoot'
      try { Invoke-WebRequest -UseBasicParsing -Uri "https://github.com/$repo/archive/refs/heads/main.zip" -OutFile "$tmp\code.zip" } catch { throw "Couldn't download DiceBoot from github.com/$repo. Is your internet working?" }
      Expand-Archive -Path "$tmp\code.zip" -DestinationPath "$tmp\code"; $src = (Get-ChildItem "$tmp\code" -Directory | Select-Object -First 1).FullName
    }
    if (-not $src -or -not (Test-Path (Join-Path $src 'src\Doctor.cs'))) { throw "The download doesn't look like DiceBoot." }

    Say 'Building it (a few seconds)'
    $said = & (Join-Path $env:windir 'System32\WindowsPowerShell\v1.0\powershell.exe') -NoProfile -NonInteractive -ExecutionPolicy Bypass -File (Join-Path $src 'build.ps1') -Out "$tmp\built"
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path "$tmp\built\DiceBoot.exe")) { throw "DiceBoot didn't build. $($said -join ' ')" }
    Copy-Item (Join-Path $src 'uninstall.ps1') "$tmp\built"

    # updating by itself: it was just closed. If it's been opened again by now, leave it be: there's always next time
    if ($env:DICEBOOT_QUIET -eq '1') { for ($i = 0; $i -lt 20 -and @(Get-Process DiceBoot -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }); $i++) { Start-Sleep -Milliseconds 250 }; if (@(Get-Process DiceBoot -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe })) { Say 'DiceBoot is open, so it updates another time'; return } }

    # if it's open, ask it to close, the way its own X does
    $mine = { @(Get-Process DiceBoot -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }) }
    if (& $mine) { Say 'Closing DiceBoot'; Start-Sleep -Milliseconds 800; & $mine | ForEach-Object { $null = $_.CloseMainWindow() }; for ($i = 0; $i -lt 40 -and (& $mine); $i++) { Start-Sleep -Milliseconds 250 } }
    if (& $mine) { throw 'DiceBoot is still open, maybe in the middle of a fix. Close it, then run this again.' }

    Say 'Putting it in place'
    $new = -not (Test-Path $exe); $old = "$dir.old"; New-Item -ItemType Directory -Force (Split-Path $dir) | Out-Null
    if ((Test-Path $old) -and (Test-Path "$old\DiceBoot.exe")) { Remove-Item $old -Recurse -Force }
    if (Test-Path $dir) { try { Move-Item $dir $old } catch { throw "Windows is still using DiceBoot's files. Restart your PC, then run this again." } }
    try { Move-Item "$tmp\built" $dir } catch { if (Test-Path "$old\DiceBoot.exe") { if (Test-Path $dir) { Remove-Item $dir -Recurse -Force }; Move-Item $old $dir }; throw }
    if (Test-Path "$old\DiceBoot.exe") { Remove-Item $old -Recurse -Force -ErrorAction SilentlyContinue }

    if (-not $quiet) {
      $shell = New-Object -ComObject WScript.Shell; $places = @([Environment]::GetFolderPath('Programs')); if ($new) { $places += [Environment]::GetFolderPath('Desktop') }
      foreach ($where in $places) { $s = $shell.CreateShortcut((Join-Path $where 'DiceBoot.lnk')); $s.TargetPath = $exe; $s.WorkingDirectory = $dir; $s.IconLocation = "$exe,0"; $s.Description = 'Fix your PC and open your apps'; $s.Save() }
      $key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\DiceBoot'; New-Item $key -Force | Out-Null
      $facts = @{ DisplayName = 'DiceBoot'; DisplayVersion = (Get-Content "$dir\VERSION" -Raw).Trim(); Publisher = 'dpatel7-dev'; DisplayIcon = "$exe,0"; InstallLocation = $dir; URLInfoAbout = "https://github.com/$repo"; UninstallString = "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$dir\uninstall.ps1`"" }
      foreach ($k in $facts.Keys) { Set-ItemProperty $key $k $facts[$k] }
      foreach ($k in 'NoModify', 'NoRepair') { Set-ItemProperty $key $k 1 -Type DWord }
      Set-ItemProperty $key EstimatedSize ([int]((Get-ChildItem $dir -Recurse -File | Measure-Object Length -Sum).Sum / 1KB)) -Type DWord
    }
    Write-Host ''; Write-Host "  Done. DiceBoot $((Get-Content "$dir\VERSION" -Raw).Trim()) is installed." -ForegroundColor Green
    if (-not $quiet) { Write-Host "  It's in Start, and on your desktop." }; Write-Host ''
    if ($env:DICEBOOT_OPEN -ne '0' -and -not $quiet) { Start-Process $exe }
  } finally { Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue }
}
