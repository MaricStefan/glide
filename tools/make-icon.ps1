# Draws res\calcmar.ico: a glass tile with four keys, the last one lit.
Add-Type -AssemblyName System.Drawing
function New-Round($x, $y, $w, $h, $r) {
    $p = New-Object Drawing.Drawing2D.GraphicsPath; $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90); $p.CloseFigure(); , $p
}
$pngs = foreach ($n in 256, 64, 48, 32, 24, 16) {
    $b = New-Object Drawing.Bitmap $n, $n; $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
    $k = $n / 256; $g.ScaleTransform($k, $k)
    $body = New-Object Drawing.Drawing2D.LinearGradientBrush ([Drawing.PointF]::new(0, 0)), ([Drawing.PointF]::new(256, 256)), ([Drawing.Color]::FromArgb(255, 74, 58, 150)), ([Drawing.Color]::FromArgb(255, 24, 22, 44))
    $g.FillPath($body, (New-Round 10 10 236 236 62))
    $tile = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(75, 255, 255, 255)); $lit = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(255, 158, 136, 255))
    $g.FillPath($tile, (New-Round 50 50 72 72 24)); $g.FillPath($tile, (New-Round 134 50 72 72 24)); $g.FillPath($tile, (New-Round 50 134 72 72 24)); $g.FillPath($lit, (New-Round 134 134 72 72 24))
    $m = New-Object IO.MemoryStream; $b.Save($m, [Drawing.Imaging.ImageFormat]::Png); [pscustomobject]@{ N = $n; Bytes = $m.ToArray() }
}
$out = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $out
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$pngs.Count); $at = 6 + 16 * $pngs.Count
foreach ($p in $pngs) { $w.Write([byte]($p.N % 256)); $w.Write([byte]($p.N % 256)); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$p.Bytes.Length); $w.Write([uint32]$at); $at += $p.Bytes.Length }
foreach ($p in $pngs) { $w.Write([byte[]]$p.Bytes) }
[IO.File]::WriteAllBytes("$PSScriptRoot\..\res\calcmar.ico", $out.ToArray())
