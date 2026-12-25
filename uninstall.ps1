# Removes DiceBoot: the app, its shortcuts and its own settings. The apps you installed with it stay, and so do your files.
# Windows runs this from Settings, Apps, Installed apps, DiceBoot, Uninstall.
$ErrorActionPreference = 'Stop'
$dir = $PSScriptRoot; $exe = Join-Path $dir 'DiceBoot.exe'
if (-not (Test-Path $exe) -or -not (Test-Path (Join-Path $dir 'web\index.html'))) { throw "DiceBoot isn't installed in $dir." }

$mine = { @(Get-Process DiceBoot -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }) }
if (& $mine) { & $mine | ForEach-Object { $null = $_.CloseMainWindow() }; for ($i = 0; $i -lt 40 -and (& $mine); $i++) { Start-Sleep -Milliseconds 250 } }
if (& $mine) { throw 'DiceBoot is still open. Close it, then try again.' }

$key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\DiceBoot'
if ((Test-Path $key) -and (Get-ItemProperty $key).InstallLocation -eq $dir) {
  $shell = New-Object -ComObject WScript.Shell
  foreach ($where in 'Programs', 'Desktop') { $l = Join-Path ([Environment]::GetFolderPath($where)) 'DiceBoot.lnk'; if ((Test-Path $l) -and $shell.CreateShortcut($l).TargetPath -eq $exe) { Remove-Item $l } }
  Remove-Item $key -Recurse
  $home_ = Join-Path $env:LOCALAPPDATA 'DiceBoot'; if (Test-Path $home_) { Remove-Item $home_ -Recurse -Force -ErrorAction SilentlyContinue }
}
Set-Location $env:TEMP; for ($i = 0; $i -lt 10 -and (Test-Path $dir); $i++) { try { Remove-Item $dir -Recurse -Force } catch { Start-Sleep -Milliseconds 500 } }
if (Test-Path $dir) { throw "Some of DiceBoot is still in use. Delete this folder after a restart: $dir" }
Write-Host '  DiceBoot is gone.'
