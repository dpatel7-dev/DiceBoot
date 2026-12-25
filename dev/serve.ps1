# Shows DiceBoot's page in a normal browser, with a made-up PC behind it (dev\pretend.js), so you can
# work on how it looks without touching anything real.   .\dev\serve.ps1   then open http://localhost:8377/?pretend
param([int]$Port = 8377)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot; $web = Join-Path $root 'web'; $dev = $PSScriptRoot
. (Join-Path $dev 'fixes.ps1')
$types = @{ '.html' = 'text/html; charset=utf-8'; '.js' = 'text/javascript; charset=utf-8'; '.mjs' = 'text/javascript; charset=utf-8'; '.css' = 'text/css; charset=utf-8'; '.woff2' = 'font/woff2'; '.png' = 'image/png'; '.txt' = 'text/plain; charset=utf-8' }
$l = New-Object Net.HttpListener; $l.Prefixes.Add("http://localhost:$Port/"); $l.Start(); Write-Host "DiceBoot's page: http://localhost:$Port/?pretend  (Ctrl+C stops it)"
try {
  while ($l.IsListening) {
    $c = $l.GetContext(); $path = [Uri]::UnescapeDataString($c.Request.Url.AbsolutePath); if ($path -eq '/') { $path = '/index.html' }
    try {
      if ($path -eq '/dev/fixes.js') { $bytes = [Text.Encoding]::UTF8.GetBytes((Get-FixesModule $root)); $type = $types['.js'] }
      else {
        $base = $web; $rest = $path; foreach ($d in 'dev', 'tests', 'web') { if ($path.StartsWith("/$d/")) { $base = Join-Path $root $d; $rest = $path.Substring($d.Length + 1) } }
        $f = [IO.Path]::GetFullPath((Join-Path $base $rest.TrimStart('/'))); if (-not $f.StartsWith($base + '\') -or -not [IO.File]::Exists($f)) { throw 'not here' }
        $bytes = [IO.File]::ReadAllBytes($f); $type = $types[[IO.Path]::GetExtension($f)]
      }
      $c.Response.ContentType = $type; $c.Response.Headers['Cache-Control'] = 'no-store'; $c.Response.OutputStream.Write($bytes, 0, $bytes.Length)
    } catch { $c.Response.StatusCode = 404 }
    try { $c.Response.Close() } catch { }
  }
} finally { $l.Stop() }
