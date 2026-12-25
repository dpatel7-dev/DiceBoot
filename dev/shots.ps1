# Takes the README's pictures, in the real window, with the made-up PC (never yours).   .\dev\shots.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot; . (Join-Path $PSScriptRoot 'fixes.ps1'); & (Join-Path $root 'build.ps1')
$app = Join-Path $root 'out\shots'; if (Test-Path $app) { Remove-Item $app -Recurse -Force }; Copy-Item (Join-Path $root 'out\DiceBoot') $app -Recurse
New-Item -ItemType Directory "$app\web\dev" | Out-Null; Copy-Item (Join-Path $PSScriptRoot 'pretend.js') "$app\web\dev"; [IO.File]::WriteAllText("$app\web\dev\fixes.js", (Get-FixesModule $root))
$shots = [ordered]@{ desk = 'pretend&seen&look=light'; printer = 'pretend&seen&look=light&wrong=printer'; apps = 'pretend&seen&look=light&tab=apps'; tools = 'pretend&seen&look=dark&tab=tools'; good = 'pretend&seen&look=dark&tab=check&mood=good' }
$env:DICEBOOT_HOME = Join-Path $root 'out\shots-home'; New-Item -ItemType Directory -Force $env:DICEBOOT_HOME, (Join-Path $root 'docs') | Out-Null
$all = foreach ($k in $shots.Keys) { Start-Process "$app\DiceBoot.exe" -ArgumentList '--page', $shots[$k], '--shot', "`"$root\docs\$k.png`"", '--wait', '14' -PassThru }
$all | ForEach-Object { if (-not $_.WaitForExit(60000)) { Stop-Process $_ -Force; Write-Warning 'One picture took too long.' } }
Get-Item "$root\docs\*.png" | ForEach-Object { "  $($_.Name)  $([int]($_.Length / 1KB)) KB" }
