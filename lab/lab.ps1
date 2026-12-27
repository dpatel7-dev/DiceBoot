param($case)
$ProgressPreference='SilentlyContinue'
function State($t){ "--- $t"; 
 'vc: ' + ((Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64' -ea 0 | select Installed,Version | Out-String).Trim() -replace '\s+',' ') + ' msvcp140=' + (Test-Path $env:windir\System32\msvcp140.dll)
 Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*','HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*' -ea 0 | ? {$_.DisplayName -match 'G HUB'} | fl PSChildName,DisplayName,DisplayVersion,UninstallString,QuietUninstallString,InstallLocation | Out-String | % Trim
 Get-Service *lghub* | % { "service $($_.Name) $($_.Status)" }
 Get-Process *lghub* -ea 0 | % { "process $($_.Name) $($_.Id) $($_.Path)" }
 foreach($d in "$env:ProgramFiles\LGHUB","$env:ProgramData\LGHUB","$env:LOCALAPPDATA\LGHUB","$env:APPDATA\LGHUB","$env:APPDATA\G HUB"){ if(Test-Path $d){ "$d : $((gci $d -Recurse -File -ea 0).Count) files; exes: $((gci $d -Filter *.exe -ea 0).Name -join ', ')" } else { "$d : none" } }
 gci "$env:ProgramData\Microsoft\Windows\Start Menu\Programs","$env:APPDATA\Microsoft\Windows\Start Menu\Programs" -Recurse -Filter '*HUB*' -ea 0 | % FullName }
function Inst($t){ $s=Get-Date; $p=Start-Process $exe '--silent' -PassThru; $null=$p.Handle; $ok=$p.WaitForExit(200000); "INSTALL $t ended=$ok code=$($p.ExitCode) after $([int]((Get-Date)-$s).TotalSeconds)s"; if(!$ok){ Get-Process *lghub* | select Name,Id,MainWindowTitle | ft | Out-String }; Start-Sleep 12; State $t }
$exe="$env:TEMP\lghub_installer.exe"; iwr https://download01.logi.com/web/ftp/pub/techsupport/gaming/lghub_installer.exe -OutFile $exe -UseBasicParsing
if($case -eq 'novc'){
 Get-ItemProperty 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*','HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*' -ea 0 | ? {$_.DisplayName -match 'Visual C\+\+ (2015|2017|2019|2022|v14).*(x64|X64)' -and $_.QuietUninstallString} | % { $_.DisplayName; cmd /c $_.QuietUninstallString; "exit $LASTEXITCODE" }
 Start-Sleep 5; foreach($f in 'msvcp140','vcruntime140','vcruntime140_1'){ $x="$env:windir\System32\$f.dll"; if(Test-Path $x){ "still there: $f, moving"; takeown /f $x | out-null; icacls $x /grant administrators:F | out-null; ren $x "$f.off" } }
 State 'without vc'; Inst 'novc'
 'can lghub start?'; foreach($n in 'lghub_updater','lghub_agent','lghub'){ $x=gci "$env:ProgramFiles\LGHUB" -Recurse -Filter "$n.exe" -ea 0 | select -First 1; if($x){ $p=Start-Process $x.FullName '--version' -PassThru; $null=$p.Handle; $e=$p.WaitForExit(8000); "$n ended=$e code=$('0x{0:X8}' -f $p.ExitCode)" } }
 Get-WinEvent -FilterHashtable @{LogName='System','Application';Level=2;StartTime=(Get-Date).AddMinutes(-8)} -ea 0 | ? Message -match 'lghub|MSVC|VCRUNTIME' | select -First 5 | % { $_.Message.Substring(0,[Math]::Min(300,$_.Message.Length)) }
}
if($case -eq 'uninstall'){
 Inst 'fresh'; Inst 'again over the top'
 $u="$env:ProgramFiles\LGHUB\lghub_updater.exe"; $s=Get-Date; $p=Start-Process $u '--uninstall --full' -PassThru; $null=$p.Handle; $ok=$p.WaitForExit(90000); "UNINSTALL ended=$ok code=$($p.ExitCode) $([int]((Get-Date)-$s).TotalSeconds)s"; Start-Sleep 8; State 'after uninstall'; Inst 'after uninstall'
}
if($case -eq 'broken'){
 Inst 'fresh'; Get-Process *lghub* | Stop-Process -Force -ea 0; Stop-Service *lghub* -Force -ea 0; Get-Process *lghub* | Stop-Process -Force -ea 0; Start-Sleep 3
 Remove-Item "$env:ProgramFiles\LGHUB" -Recurse -Force -ea 0; State 'program files gone, entry left'; Inst 'over the broken one'
}
exit 0
