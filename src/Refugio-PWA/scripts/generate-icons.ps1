# Draws the PWA icons: a white paw on the MD3 primary colour, the same mark as the web login.
# Windows only (System.Drawing). Run from anywhere; writes into public/.
Add-Type -AssemblyName System.Drawing
$public = Join-Path $PSScriptRoot '..\public'
$primary = [System.Drawing.ColorTranslator]::FromHtml('#0f5238')

function New-PawIcon([int]$size, [string]$file) {
  $bmp = New-Object System.Drawing.Bitmap $size, $size
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.SmoothingMode = 'AntiAlias'
  $g.Clear($primary)
  $white = [System.Drawing.Brushes]::White
  $u = $size / 100
  $g.FillEllipse($white, 30 * $u, 45 * $u, 40 * $u, 34 * $u)   # pad
  $g.FillEllipse($white, 18 * $u, 30 * $u, 14 * $u, 18 * $u)   # toes
  $g.FillEllipse($white, 33 * $u, 19 * $u, 14 * $u, 18 * $u)
  $g.FillEllipse($white, 53 * $u, 19 * $u, 14 * $u, 18 * $u)
  $g.FillEllipse($white, 68 * $u, 30 * $u, 14 * $u, 18 * $u)
  $bmp.Save((Join-Path $public $file), [System.Drawing.Imaging.ImageFormat]::Png)
  $g.Dispose(); $bmp.Dispose()
}

New-PawIcon 192 'icon-192.png'
New-PawIcon 512 'icon-512.png'
New-PawIcon 180 'apple-touch-icon.png'
