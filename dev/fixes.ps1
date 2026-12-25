# The real list of fixes, read out of the built program, for the made-up PC to use.
function Get-FixesModule([string]$root) {
  $exe = Join-Path $root 'out\DiceBoot\DiceBoot.exe'; if (-not (Test-Path $exe)) { return 'export default [];' }
  $a = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($exe)); $all = $a.GetType('DiceBoot.Fixes').GetField('All').GetValue($null)
  $list = foreach ($f in $all) { [ordered]@{ id = $f.Id; label = $f.Label; does = $f.Does; time = $f.Time; group = $f.Group; admin = $f.Admin; undo = $f.Undo; ask = $f.Ask } }
  'export default ' + (ConvertTo-Json @($list) -Compress) + ';'
}
