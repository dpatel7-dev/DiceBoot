# Installs DiceBoot from this folder, opens it, updates it, and removes it again.
# On your own PC it all happens in a temporary folder, with no shortcuts. On GitHub's (CI is set) it's the real thing.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot; $real = $env:CI -eq 'true'; $tmp = Join-Path ([IO.Path]::GetTempPath()) ('diceboot-install-' + [Guid]::NewGuid().ToString('N').Substring(0, 8)); New-Item -ItemType Directory $tmp | Out-Null
$env:DICEBOOT_SOURCE = $root; $env:DICEBOOT_OPEN = '0'; $env:DICEBOOT_HOME = "$tmp\home"; $dir = Join-Path $env:LOCALAPPDATA 'Programs\DiceBoot'
if (-not $real) { $env:DICEBOOT_NO_SHORTCUTS = '1'; $dir = "$tmp\DiceBoot"; $env:DICEBOOT_DIR = $dir }
function Test-That([bool]$ok, [string]$what) { if (-not $ok) { throw "FAILED: $what" }; Write-Host "  ok  $what" }
$install = { & ([scriptblock]::Create((Get-Content "$root\install.ps1" -Raw))) }
$links = [Environment]::GetFolderPath('Programs'), [Environment]::GetFolderPath('Desktop') | ForEach-Object { Join-Path $_ 'DiceBoot.lnk' }; $key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\DiceBoot'
try {
  # somebody else's folder is left alone
  if (-not $real) { New-Item -ItemType Directory $dir | Out-Null; Set-Content "$dir\mine.txt" 'mine'; $no = ''; try { & $install } catch { $no = "$_" }; Test-That ($no -like '*something else*' -and (Test-Path "$dir\mine.txt")) "a folder with something else in it isn't touched"; Remove-Item "$dir\mine.txt"; Remove-Item $dir }

  & $install; Test-That (Test-Path "$dir\DiceBoot.exe") 'it installs'
  if ($real) { foreach ($l in $links) { Test-That (Test-Path $l) "a shortcut: $l" }; Test-That ((Get-ItemProperty $key).DisplayName -eq 'DiceBoot') "it's in Installed apps" }
  $p = Start-Process "$dir\DiceBoot.exe" -ArgumentList '--shot', "`"$tmp\shot.png`"", '--wait', '12' -PassThru; if (-not $p.WaitForExit(60000)) { Stop-Process $p -Force; throw 'FAILED: it never closed' }
  Test-That ((Test-Path "$tmp\shot.png") -and (Get-Item "$tmp\shot.png").Length -gt 20000) 'it opens and draws its window'; New-Item -ItemType Directory -Force "$root\out" | Out-Null; Copy-Item "$tmp\shot.png" "$root\out\installed.png"
  Set-Content "$dir\left-over.txt" 'x'; & $install; Test-That ((Test-Path "$dir\DiceBoot.exe") -and -not (Test-Path "$dir\left-over.txt") -and -not (Test-Path "$dir.old")) 'it updates, and leaves nothing old behind'
  # updating by itself leaves an open DiceBoot alone, and works once it's closed
  Set-Content "$dir\left-over.txt" 'x'; $env:DICEBOOT_QUIET = '1'; $p = Start-Process "$dir\DiceBoot.exe" -PassThru; Start-Sleep 3; & $install; Test-That ((Test-Path "$dir\left-over.txt") -and -not $p.HasExited) 'updating by itself never closes an open DiceBoot'
  $null = $p.CloseMainWindow(); if (-not $p.WaitForExit(15000)) { Stop-Process $p -Force }; Start-Sleep 2; & $install; Test-That (-not (Test-Path "$dir\left-over.txt") -and (Test-Path "$dir\DiceBoot.exe")) 'and goes in once it is closed'; $env:DICEBOOT_QUIET = $null
  & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$dir\uninstall.ps1"; Test-That ($LASTEXITCODE -eq 0 -and -not (Test-Path $dir)) 'it removes itself'
  if ($real) { foreach ($l in $links) { Test-That (-not (Test-Path $l)) 'its shortcut is gone' }; Test-That (-not (Test-Path $key)) "and it's out of Installed apps" }
} finally { Set-Location $root; Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue }
