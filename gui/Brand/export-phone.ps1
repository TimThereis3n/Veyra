using namespace System.Windows
using namespace System.Windows.Media
using namespace System.Windows.Media.Imaging
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore
[xml]$logo = Get-Content -Raw "$PSScriptRoot/veyra-horizontal-dark.svg"
$sizes = 16,20,24,32,40,48,64,96,128,256
$images = foreach ($size in $sizes) {
    $visual = [DrawingVisual]::new()
    $dc = $visual.RenderOpen()
    $dc.PushTransform([ScaleTransform]::new($size/256,$size/256))
    $rim = [LinearGradientBrush]::new([ColorConverter]::ConvertFromString('#63F0C8'),[ColorConverter]::ConvertFromString('#089981'),70)
    $ink = [SolidColorBrush]::new([ColorConverter]::ConvertFromString('#102631'))
    $dc.DrawRoundedRectangle($rim,$null,[Rect]::new(44,0,168,256),36,36)
    $dc.DrawRoundedRectangle($ink,$null,[Rect]::new(59,15,138,226),23,23)
    $dc.DrawRoundedRectangle($rim,$null,[Rect]::new(98,216,60,9),4.5,4.5)
    $dc.PushTransform([TranslateTransform]::new(72,77))
    $dc.PushTransform([ScaleTransform]::new(.28,.28))
    foreach ($path in $logo.svg.g[0].path) {
        $fill = [SolidColorBrush]::new([ColorConverter]::ConvertFromString($path.fill))
        $dc.DrawGeometry($fill,$null,[Geometry]::Parse($path.d))
    }
    $dc.Pop(); $dc.Pop(); $dc.Pop(); $dc.Close()
    $bmp = [RenderTargetBitmap]::new($size,$size,96,96,[PixelFormats]::Pbgra32)
    $bmp.Render($visual)
    $png = [PngBitmapEncoder]::new()
    $png.Frames.Add([BitmapFrame]::Create($bmp))
    $stream = [IO.MemoryStream]::new()
    $png.Save($stream)
    ,$stream.ToArray()
    $stream.Dispose()
}
[IO.File]::WriteAllBytes("$PSScriptRoot/phone-256.png",$images[-1])
$writer = [IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot/Phone.ico"))
try {
    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
    $offset = 6 + 16*$sizes.Count
    for ($i=0;$i -lt $sizes.Count;$i++) {
        $side = [byte]($sizes[$i] % 256)
        $writer.Write($side); $writer.Write($side); $writer.Write([uint16]0)
        $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([int]$images[$i].Length); $writer.Write([int]$offset)
        $offset += $images[$i].Length
    }
    foreach ($image in $images) { $writer.Write([byte[]]$image) }
} finally { $writer.Dispose() }
