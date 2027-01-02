# Draws the light around the name on the first page: src/EasyFlix.App/Assets/Name*.png
# powershell -STA -ExecutionPolicy Bypass -File docs/design/logo/name.ps1
Add-Type -AssemblyName PresentationCore, PresentationFramework, WindowsBase
$app = "$PSScriptRoot/../../../src/EasyFlix.App"
$name = ([xml](Get-Content "$app/Views/NameInLight.xaml" -Raw)).Viewbox.Canvas.Path.Data

function Letters($color, $x) { "<Path Data='$name' Fill='$color' Canvas.Left='$x'/>" }
function Save($file, $left, $top, $width, $height, $scale, $drawing) {
    $xaml = "<Canvas xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><Canvas.RenderTransform><ScaleTransform ScaleX='$scale' ScaleY='$scale'/></Canvas.RenderTransform><Canvas Canvas.Left='$(-17 - $left)' Canvas.Top='$(300 - $top)'>$drawing</Canvas></Canvas>"
    $canvas = [Windows.Markup.XamlReader]::Parse($xaml)
    $canvas.Measure((New-Object Windows.Size $width, $height)); $canvas.Arrange((New-Object Windows.Rect 0, 0, $width, $height))
    $picture = New-Object Windows.Media.Imaging.RenderTargetBitmap ([int]($width * $scale)), ([int]($height * $scale)), 96, 96, ([Windows.Media.PixelFormats]::Pbgra32)
    $picture.Render($canvas)
    $png = New-Object Windows.Media.Imaging.PngBitmapEncoder; $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($picture))
    $out = [IO.File]::Create("$app/Assets/$file"); $png.Save($out); $out.Close()
}
function Soft($radius, $letters) { "<Canvas><Canvas.Effect><BlurEffect Radius='$radius' RenderingBias='Quality'/></Canvas.Effect>$letters</Canvas>" }

$pool = "<Rectangle Width='1900' Height='860' Canvas.Left='-320' Canvas.Top='-580'><Rectangle.Fill><RadialGradientBrush><GradientStop Color='#3D7B6CFF' Offset='0'/><GradientStop Color='#267B6CFF' Offset='0.35'/><GradientStop Color='#0C7B6CFF' Offset='0.7'/><GradientStop Color='#007B6CFF' Offset='1'/></RadialGradientBrush></Rectangle.Fill></Rectangle>"
Save 'NameGlow.png' -337 -280 1900 860 0.4 ($pool + "<Canvas Opacity='0.9'>$(Soft 90 (Letters '#7B6CFF' 0))</Canvas>")
Save 'NameWarm.png' -60 -60 1346 420 0.8 (Soft 11 ((Letters '#FFB23E' 12) + (Letters '#FF2E88' 8) + (Letters '#FF4FD8' 4)))
Save 'NameCool.png' -60 -60 1346 420 0.8 (Soft 11 ((Letters '#35D3FF' -12) + (Letters '#3D7BFF' -8) + (Letters '#7B6CFF' -4)))
