# Makes res\calcmar.ico out of docs\logo.png, in the sizes Windows asks for.
Add-Type -AssemblyName System.Drawing
$logo = New-Object Drawing.Bitmap "$PSScriptRoot\..\docs\logo.png"
$pngs = foreach ($n in 256, 128, 64, 48, 40, 32, 24, 20, 16) {
    $b = New-Object Drawing.Bitmap $n, $n; $g = [Drawing.Graphics]::FromImage($b)
    $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'; $g.CompositingQuality = 'HighQuality'
    # Small ones have no room to spare for a margin.
    $cut = if ($n -le 48) { 16 } else { 0 }
    $g.DrawImage($logo, (New-Object Drawing.Rectangle 0, 0, $n, $n), $cut, $cut, ($logo.Width - 2 * $cut), ($logo.Height - 2 * $cut), 'Pixel'); $g.Dispose()
    $m = New-Object IO.MemoryStream; $b.Save($m, [Drawing.Imaging.ImageFormat]::Png); [pscustomobject]@{ N = $n; Bytes = $m.ToArray() }
}
$out = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $out
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$pngs.Count); $at = 6 + 16 * $pngs.Count
foreach ($p in $pngs) { $w.Write([byte]($p.N % 256)); $w.Write([byte]($p.N % 256)); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$p.Bytes.Length); $w.Write([uint32]$at); $at += $p.Bytes.Length }
foreach ($p in $pngs) { $w.Write([byte[]]$p.Bytes) }
[IO.File]::WriteAllBytes("$PSScriptRoot\..\res\calcmar.ico", $out.ToArray())
