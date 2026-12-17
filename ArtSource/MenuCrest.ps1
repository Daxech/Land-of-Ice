# Original mountain insignia for the title screen.
Add-Type -AssemblyName System.Drawing
$canvas=[Drawing.Bitmap]::new(750,348)
$paint=[Drawing.Graphics]::FromImage($canvas)
$paint.SmoothingMode='AntiAlias'
$paint.ScaleTransform(3,3)
function Add-Peak($color,[string]$vertices) {
    $values=$vertices.Split(' ')
    $points=for($i=0;$i -lt $values.Length;$i+=2) { [Drawing.PointF]::new($values[$i],$values[$i+1]) }
    $brush=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml("#$color"))
    $paint.FillPolygon($brush,[Drawing.PointF[]]$points)
    $brush.Dispose()
}
$sun=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#ffc05a'))
$paint.FillEllipse($sun,113,8,66,66)
$sun.Dispose()
Add-Peak '6491a1' '8 104 76 41 130 102'
Add-Peak 'ffe1a3' '8 104 76 41 93 58 76 49 67 62 61 61'
Add-Peak '25465b' '76 49 57 103 104 79'
Add-Peak '42677c' '134 103 182 38 242 104'
Add-Peak 'd5f3f1' '142 92 182 38 242 104 193 58 195 69 181 49'
Add-Peak '123248' '74 104 119 23 201 104'
Add-Peak '81b9cb' '50 104 119 14 139 57 119 44 106 71 96 75 97 65'
Add-Peak 'fff1cf' '50 104 119 14 181 94 151 68 144 69 122 39 124 59 115 45 103 67 99 58'
Add-Peak '44718c' '122 46 132 73 125 67 143 97 112 83'
Add-Peak 'ecb65b' '0 103 90 101 125 97 152 101 250 103 152 106 125 112 98 106'
Add-Peak 'ffe6a1' '39 25 41 32 48 34 41 36 39 44 37 36 30 34 37 32'
Add-Peak 'ffe6a1' '209 13 211 21 218 23 211 25 209 33 207 25 200 23 207 21'
$canvas.Save((Join-Path $PSScriptRoot '../Assets/Frost/Resources/MenuCrest.png'),[Drawing.Imaging.ImageFormat]::Png)
$paint.Dispose()
$canvas.Dispose()
