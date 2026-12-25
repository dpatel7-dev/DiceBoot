# Makes assets\diceboot.ico and docs\icon.png from the pixel picture of Boot in web\dice.js.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot
$js = [IO.File]::ReadAllText("$root\web\dice.js")
$part = $js.Substring($js.IndexOf('/* boot:start'), $js.IndexOf('/* boot:end') - $js.IndexOf('/* boot:start'))
$rows = [regex]::Matches($part, "(?m)^\s+'([A-Z.]+)',") | ForEach-Object { $_.Groups[1].Value }
$ink = @{}; foreach ($m in [regex]::Matches($part, "(\w): '(#[0-9a-f]{6})'")) { $ink[$m.Groups[1].Value] = [Drawing.ColorTranslator]::FromHtml($m.Groups[2].Value) }
$w = 17; $h = $rows.Count # the last column is empty

# big and crisp first, then every size is made from it
$k = 32; $big = New-Object Drawing.Bitmap ($w * $k), ($w * $k); $g = [Drawing.Graphics]::FromImage($big)
for ($y = 0; $y -lt $h; $y++) { for ($x = 0; $x -lt $w; $x++) { $c = [string]$rows[$y][$x]; if ($c -cne '.') { $b = New-Object Drawing.SolidBrush $ink[$c]; $g.FillRectangle($b, $x * $k, ($y + ($w - $h) / 2) * $k, $k, $k); $b.Dispose() } } }
$g.Dispose()
function New-Size([int]$s) {
  $b = New-Object Drawing.Bitmap $s, $s, ([Drawing.Imaging.PixelFormat]::Format32bppArgb); $g = [Drawing.Graphics]::FromImage($b)
  $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'; $g.CompositingQuality = 'HighQuality'
  $g.DrawImage($big, (New-Object Drawing.Rectangle 0, 0, $s, $s), 0, 0, $big.Width, $big.Height, 'Pixel'); $g.Dispose(); $b
}
$list = foreach ($s in 16, 20, 24, 32, 40, 48, 64, 256) {
  $b = New-Size $s; $ms = New-Object IO.MemoryStream
  if ($s -eq 256) { $b.Save($ms, [Drawing.Imaging.ImageFormat]::Png) }
  else { # a plain bitmap, bottom row first, then an empty mask: what every Windows program understands
    $o = New-Object IO.BinaryWriter $ms; $o.Write([int]40); $o.Write([int]$s); $o.Write([int]($s * 2)); $o.Write([int16]1); $o.Write([int16]32); foreach ($z in 1..6) { $o.Write([int]0) }
    for ($y = $s - 1; $y -ge 0; $y--) { for ($x = 0; $x -lt $s; $x++) { $o.Write([int]$b.GetPixel($x, $y).ToArgb()) } }
    $o.Write((New-Object byte[] ([int]([Math]::Ceiling($s / 32.0) * 4 * $s)))); $o.Flush()
  }
  $b.Dispose(); @{ Size = $s; Bytes = $ms.ToArray() }
}
New-Item -ItemType Directory -Force "$root\assets", "$root\docs" | Out-Null
$f = New-Object IO.BinaryWriter ([IO.File]::Create("$root\assets\diceboot.ico")); $f.Write([int16]0); $f.Write([int16]1); $f.Write([int16]$list.Count); $at = 6 + 16 * $list.Count
foreach ($i in $list) { $n = [byte]($i.Size % 256); $f.Write($n); $f.Write($n); $f.Write([int16]0); $f.Write([int16]1); $f.Write([int16]32); $f.Write([int]$i.Bytes.Length); $f.Write([int]$at); $at += $i.Bytes.Length }
foreach ($i in $list) { $f.Write([byte[]]$i.Bytes) }; $f.Close()
$p = New-Size 512; $p.Save("$root\docs\icon.png", [Drawing.Imaging.ImageFormat]::Png)
"  assets\diceboot.ico: $((Get-Item "$root\assets\diceboot.ico").Length) bytes, $($list.Count) sizes"
