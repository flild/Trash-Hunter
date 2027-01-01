$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = (Resolve-Path -LiteralPath "$PSScriptRoot/../../Assets/TrashHunter/Resources").Path
$frame = [Drawing.Image]::FromFile((Resolve-Path -LiteralPath "$PSScriptRoot/../../Logs/LY230/yard.png").Path)
$print = [Drawing.Bitmap]::new(768,512)
$surface = [Drawing.Graphics]::FromImage($print)
$surface.Clear([Drawing.ColorTranslator]::FromHtml('#efdfbe'))
$surface.DrawImage($frame,24,18,720,368)
$frame.Dispose()
$surface.TextRenderingHint = 'AntiAliasGridFit'
$pen = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#25355c'))
$font = [Drawing.Font]::new('Segoe Print', 33, [Drawing.FontStyle]::Bold, [Drawing.GraphicsUnit]::Pixel)
$surface.TranslateTransform(94,388)
$surface.RotateTransform(-1)
$surface.DrawString('Помнишь, на первый мяч хватило?', $font, $pen, 0, 0)
$surface.DrawString('А сегодня запустили наш цех', $font, $pen, 32, 54)
$font.Dispose()
$pen.Dispose()
$surface.Dispose()
$rng = [Random]::new(230)
for ($y=0; $y -lt 512; $y++) {
    for ($x=0; $x -lt 768; $x++) {
        $c = $print.GetPixel($x,$y)
        $edge = [Math]::Min([Math]::Min($x,767-$x),[Math]::Min($y,511-$y))
        $n = $rng.Next(-10,11) - 4*[Math]::Max(0,8-$edge)
        $print.SetPixel($x,$y,[Drawing.Color]::FromArgb([Math]::Max(0, [int](.86*$c.R+24+$n)),
            [Math]::Max(0,[int](.84*$c.G+21+$n)), [Math]::Max(0,[int](.76*$c.B+20+$n))))
    }
}
$print.Save("$root/ChildhoodPhoto/ChildhoodPhoto.png", [Drawing.Imaging.ImageFormat]::Png)
$icon = [Drawing.Bitmap]::new(128,128)
$surface = [Drawing.Graphics]::FromImage($icon)
$surface.InterpolationMode = 'HighQualityBicubic'
$surface.DrawImage($print,4,24,120,80)
$surface.Dispose()
$icon.Save("$root/LootIcons/childhood-photo.png", [Drawing.Imaging.ImageFormat]::Png)
$icon.Dispose()
$print.Dispose()
