# Regenerates docky.ico from docky-source.webp (the original artwork).
# The WebP lost the artwork's transparency (corners flattened onto black), so each
# size is rendered with an analytic rounded-rect clip measured from the pixels:
# plate bbox (8,0)-(1247,1239), corner radius 246px — verified identical on all
# four corners via 45-degree probes. Emits PNG-compressed ICO entries (Vista+).
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore

$assets = $PSScriptRoot
$sourcePath = Join-Path $assets 'docky-source.webp'
$icoPath = Join-Path $assets 'docky.ico'

$plate = [Windows.Int32Rect]::new(8, 0, 1240, 1240)
$cornerRadiusRatio = 246 / 1240.0

# --- Decode WebP via WIC (Windows 11 ships a codec) and crop to the plate ---
$fs = [IO.File]::OpenRead($sourcePath)
try {
    $decoder = [Windows.Media.Imaging.BitmapDecoder]::Create($fs, 'None', 'OnLoad')
    $cropped = [Windows.Media.Imaging.CroppedBitmap]::new($decoder.Frames[0], $plate)
    $cropped.Freeze()
} finally { $fs.Dispose() }

# --- Render each size clipped to the rounded rect, assemble the ICO ---
$sizes = 256, 128, 64, 48, 40, 32, 24, 20, 16
$entries = foreach ($size in $sizes) {
    $visual = [Windows.Media.DrawingVisual]::new()
    [Windows.Media.RenderOptions]::SetBitmapScalingMode($visual, [Windows.Media.BitmapScalingMode]::HighQuality)
    $dc = $visual.RenderOpen()
    $radius = $size * $cornerRadiusRatio
    $clip = [Windows.Media.RectangleGeometry]::new([Windows.Rect]::new(0, 0, $size, $size), $radius, $radius)
    $dc.PushClip($clip)
    $dc.DrawImage($cropped, [Windows.Rect]::new(0, 0, $size, $size))
    $dc.Pop()
    $dc.Close()

    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new($size, $size, 96, 96, [Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $ms = [IO.MemoryStream]::new()
    $encoder.Save($ms)
    [pscustomobject]@{ Size = $size; Png = $ms.ToArray() }
}

$out = [IO.File]::Create($icoPath)
try {
    $bw = [IO.BinaryWriter]::new($out)
    $bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$entries.Count)
    $offset = 6 + 16 * $entries.Count
    foreach ($e in $entries) {
        $dim = if ($e.Size -ge 256) { 0 } else { $e.Size }
        $bw.Write([byte]$dim); $bw.Write([byte]$dim)   # width, height (0 = 256)
        $bw.Write([byte]0); $bw.Write([byte]0)          # palette, reserved
        $bw.Write([uint16]1); $bw.Write([uint16]32)     # planes, bpp
        $bw.Write([uint32]$e.Png.Length); $bw.Write([uint32]$offset)
        $offset += $e.Png.Length
    }
    foreach ($e in $entries) { $bw.Write($e.Png) }
    $bw.Flush()
} finally { $out.Dispose() }

"Wrote $icoPath ($((Get-Item $icoPath).Length) bytes, sizes: $($sizes -join ', '))"
