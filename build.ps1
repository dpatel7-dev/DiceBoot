# Builds DiceBoot with the C# compiler that's already in Windows. Nothing to install first.
#
#   .\build.ps1          build it into out\DiceBoot
#   .\build.ps1 -Run     ...and open it
#   .\build.ps1 -Test    ...and run the tests
param([switch]$Run, [switch]$Test, [string]$Out)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
if (-not $Out) { $Out = Join-Path $here 'out\DiceBoot' }
$csc = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw 'This needs 64-bit Windows with .NET Framework 4.8 (every Windows 10 and 11 has it).' }

New-Item -ItemType Directory -Force $Out | Out-Null
$lib = Join-Path $here 'lib\webview2'
$refs = 'System.dll', 'System.Core.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll', 'System.Management.dll', 'System.ServiceProcess.dll', 'System.Web.Extensions.dll', 'System.IO.Compression.dll', 'Microsoft.VisualBasic.dll', 'Microsoft.CSharp.dll',
  "$lib\Microsoft.Web.WebView2.Core.dll", "$lib\Microsoft.Web.WebView2.WinForms.dll" | ForEach-Object { "/reference:$_" }
$src = Get-ChildItem (Join-Path $here 'src\*.cs') | ForEach-Object { $_.FullName }
$flags = '/nologo', '/optimize+', '/warn:4', '/warnaserror-', '/platform:x64', '/utf8output', '/codepage:65001'

& $csc $flags /target:winexe "/out:$Out\DiceBoot.exe" "/win32icon:$here\assets\diceboot.ico" "/win32manifest:$here\src\app.manifest" $refs $src
if ($LASTEXITCODE) { throw 'The build failed.' }

Copy-Item "$lib\Microsoft.Web.WebView2.Core.dll", "$lib\Microsoft.Web.WebView2.WinForms.dll", "$lib\WebView2Loader.dll", "$here\src\DiceBoot.exe.config", "$here\VERSION", "$here\LICENSE" $Out -Force
Copy-Item "$lib\LICENSE.txt" "$Out\WebView2-LICENSE.txt" -Force
$web = Join-Path $Out 'web'
if (Test-Path $web) { Remove-Item $web -Recurse -Force }
Copy-Item (Join-Path $here 'web') $web -Recurse
Write-Host "  Built $Out\DiceBoot.exe ($((Get-Content "$here\VERSION" -Raw).Trim()))"

if ($Test) {
  $t = Join-Path $here 'out\tests'
  New-Item -ItemType Directory -Force $t | Out-Null
  & $csc $flags /target:exe /main:DiceBoot.Tests "/out:$t\tests.exe" $refs $src (Join-Path $here 'tests\Tests.cs')
  if ($LASTEXITCODE) { throw 'The tests did not build.' }
  Copy-Item "$lib\*.dll" $t -Force
  & "$t\tests.exe"
  if ($LASTEXITCODE) { throw 'Some tests failed.' }
}
if ($Run) { Start-Process "$Out\DiceBoot.exe" }
