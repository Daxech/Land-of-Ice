# Original faceted game icons. Rebuild the atlas with PowerShell on Windows.
Add-Type -AssemblyName System.Drawing
$canvas=[Drawing.Bitmap]::new(768,256)
$paint=[Drawing.Graphics]::FromImage($canvas)
$paint.SmoothingMode='AntiAlias'
function Set-TileOrigin([int]$index) {
    $paint.ResetTransform()
    $paint.TranslateTransform(($index%6)*128,[Math]::Floor($index/6)*128)
    $paint.ScaleTransform(1.28,1.28)
}
function Add-Facet($color,[string]$vertices) {
    $values=$vertices.Split(' ')
    $points=for($i=0;$i -lt $values.Length;$i+=2) { [Drawing.PointF]::new($values[$i],$values[$i+1]) }
    $brush=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml("#$color"))
    $paint.FillPolygon($brush,[Drawing.PointF[]]$points)
    $brush.Dispose()
}
function Add-Gem($color,$x,$y,$radius) {
    $brush=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml("#$color"))
    $paint.FillEllipse($brush,($x-$radius),($y-$radius),($radius*2),($radius*2))
    $brush.Dispose()
}
Set-TileOrigin 0
Add-Facet '61351e' '5 76 35 48 29 18 40 14 46 39 76 7 87 17 58 49 90 44 92 55 47 64 18 93'
Add-Facet 'cd7637' '6 76 37 49 31 18 38 16 45 42 76 9 84 16 52 54 89 46 90 52 45 60 17 88'
Add-Facet 'ffbf68' '6 76 38 48 32 19 36 18 43 46 76 9 79 12 16 81'
Add-Facet 'ffda92' '6 76 14 75 20 82 17 90 10 87 6 82'
Add-Facet 'a4d458' '56 33 55 16 43 5 41 22'
Add-Facet '5c9d40' '62 40 73 25 95 25 82 38'
Add-Facet 'c8ed70' '62 40 73 25 95 25'
Set-TileOrigin 1
Add-Facet '465672' '4 63 18 33 39 13 68 19 85 40 93 69 67 86 31 88 8 77'
Add-Facet '889fbc' '4 63 18 33 39 13 68 19 62 45 32 70 8 77'
Add-Facet 'c6dded' '18 33 39 13 68 19 51 35'
Add-Facet 'e9f4f4' '18 33 39 13 49 16 32 32'
Add-Facet '71849e' '51 35 68 19 85 40 74 61 46 66'
Add-Facet 'a5bdd6' '18 33 51 35 46 66 8 77'
Add-Facet '596e8c' '46 66 74 61 67 86 31 88'
Add-Facet 'b0c7d7' '61 83 70 68 85 62 97 76 91 88 74 92'
Add-Facet '637593' '61 83 83 78 85 62 97 76 91 88 74 92'
Set-TileOrigin 2
Add-Facet '974420' '4 55 12 33 37 17 65 15 86 23 95 42 95 64 80 78 52 85 22 81 7 70'
Add-Facet 'df7c2d' '4 55 12 33 37 17 65 15 86 23 95 42 90 57 62 70 29 73 7 66'
Add-Facet 'ffbc53' '4 55 12 33 37 17 65 15 86 23 93 39 72 51 30 63 9 62'
Add-Facet 'ffe3a2' '4 55 12 33 37 17 65 15 37 25 15 47'
Add-Facet 'a84f20' '22 27 33 21 45 26 52 47 39 35'
Add-Facet 'a84f20' '44 17 56 15 68 25 73 42 60 27'
Add-Facet 'fff1b2' '22 27 39 35 52 47 36 39'
Add-Facet 'fff1b2' '44 17 60 27 73 42 58 31'
Set-TileOrigin 3
Add-Facet '578d35' '53 42 26 38 11 11 42 15 51 31 68 10 93 7 84 33'
Add-Facet 'aeeb5e' '11 11 42 15 51 31'
Add-Facet '82cc4c' '51 31 68 10 93 7 58 36'
foreach($point in @(@(27,54),@(69,48),@(50,72))) {
    $x,$y=$point
    Add-Gem '981234' $x $y 22
    Add-Gem 'ed2750' ($x-1) ($y-4) 19
    Add-Gem 'ff6160' ($x-6) ($y-9) 12
    Add-Gem 'ffdfaf' ($x-8) ($y-11) 5
    Add-Gem '741639' ($x+8) ($y+8) 4
}
function Add-Portrait($beard,$light,$dark,$cape,$fold,$back) {
    Add-Facet $back '0 0 100 0 100 100 0 100'
    Add-Facet $fold '0 0 74 0 0 80'
    Add-Facet $cape '0 74 20 61 80 61 100 74 100 100 0 100'
    Add-Facet $fold '0 100 27 68 75 68 100 100'
    Add-Facet 'dac39b' '0 64 15 56 30 64 83 54 100 64 94 78 82 73 85 84 59 91 17 79 19 71 5 77'
    Add-Facet 'fff1cd' '0 64 15 56 30 64 19 71 5 77'
    Add-Facet $dark '14 37 84 37 83 72 75 89 63 85 51 99 30 89 17 70'
    Add-Facet $beard '17 40 78 40 76 69 64 81 49 97 35 81 23 76'
    Add-Facet $light '23 63 36 71 47 94 28 81'
    Add-Facet 'd77a45' '22 37 78 37 76 61 50 71 23 60'
    Add-Facet 'ffbd7f' '22 37 66 37 62 59 49 66 25 59'
    Add-Facet $dark '23 42 44 46 43 51 22 47'
    Add-Facet $dark '56 46 78 42 79 47 57 51'
    Add-Gem '272032' 34 53 4
    Add-Gem '272032' 66 53 4
    Add-Facet '51242a' '34 70 50 62 66 70 52 76 42 75'
    Add-Facet $light '21 71 34 61 49 60 44 68 28 74'
    Add-Facet $light '51 60 66 61 79 71 71 74 56 68'
    Add-Facet 'ff9761' '43 53 56 53 60 63 50 68 40 63'
    Add-Facet 'ffdb9d' '43 53 50 53 50 64 40 63'
    Add-Facet '3b4b60' '11 43 14 21 28 6 47 1 70 6 84 19 89 43'
    Add-Facet '8699a7' '11 36 14 21 28 6 47 1 70 6 81 31'
    Add-Facet 'c1d9e3' '14 24 28 6 47 1 36 12 31 29 12 33'
    Add-Facet '61748d' '55 3 70 6 84 19 86 34 69 30'
    Add-Facet 'ae5d28' '8 33 45 28 44 1 55 1 57 28 91 33 91 44 55 40 54 56 46 56 45 40 8 44'
    Add-Facet 'f4ad40' '8 33 46 28 46 1 53 1 55 28 91 33 91 41 53 37 52 54 46 54 46 37 8 41'
    Add-Facet 'ffea8b' '8 33 46 28 46 1 49 1 49 52 46 54 46 32 8 36'
    foreach($x in 17,33,67,83){Add-Gem '623e31' $x 36 2.2}
    Add-Gem 'ffc153' 50 33 4
    Add-Gem 'ffe685' 14 86 6
    Add-Gem 'ffe685' 86 86 6
}
Set-TileOrigin 4
Add-Portrait 'b6411e' 'f47926' '7c2f20' 'de3933' '823139' '392738'
Set-TileOrigin 5
Add-Portrait '512e2a' '8d4e34' '321f25' '32ac8b' '18655f' '173f4c'
foreach($i in 6,7,8){
    Set-TileOrigin $i
    Add-Facet '9e4b25' '9 84 67 10 78 22 22 96'
    Add-Facet 'ffbb64' '9 84 67 10 71 15 15 89'
    Add-Facet 'ffcd80' '15 73 22 65 35 76 28 84'
    if($i -eq 6){
        Add-Facet '859bb4' '28 23 44 6 76 30 94 34 86 59 66 73 48 54 53 43'
        Add-Facet 'd6eafa' '28 23 44 6 76 30 54 31'
        Add-Facet 'eff8fe' '50 57 70 51 86 41 94 34 86 59 66 73'
    } elseif($i -eq 7) {
        Add-Facet '859bb4' '10 10 36 6 60 14 80 31 93 56 94 84 76 56 52 34 29 19'
        Add-Facet 'd4e7f7' '10 10 36 6 60 14 80 31 93 56 94 84 81 45 57 23 36 14'
    } else {
        Add-Facet '839db3' '44 18 56 5 91 37 95 66 68 78 62 46'
        Add-Facet 'e4f6ff' '44 18 56 5 91 37 62 46'
    }
}
Set-TileOrigin 9
Add-Facet 'b33449' '5 42 5 25 19 12 36 12 50 26 64 12 81 12 95 25 95 43 85 59 50 92 15 59'
Add-Facet 'ff5867' '5 42 5 25 19 12 36 12 50 26 64 12 81 12 95 25 90 41 50 80 15 55'
Add-Facet 'ffafb1' '11 35 11 25 21 17 36 17 24 24 17 36'
Set-TileOrigin 10
Add-Facet 'fff0c8' '15 75 48 42 58 51 25 85'
Add-Gem 'fff0c8' 13 79 9
Add-Gem 'fff0c8' 21 87 9
Add-Facet 'c25c28' '24 58 40 20 66 6 87 13 96 37 80 62 42 76'
Add-Facet 'ffaa45' '24 58 40 20 66 6 87 13 79 39 40 68'
Add-Facet 'ffdf79' '36 47 42 21 66 6 78 12 54 24'
Set-TileOrigin 11
Add-Gem 'ddf8ff' 42 69 25
Add-Facet 'ddf8ff' '27 70 27 13 35 4 49 4 57 13 57 70'
Add-Gem '3a9eed' 42 70 16
Add-Facet '3a9eed' '36 65 36 26 48 26 48 65'
foreach($y in 14,29,44){Add-Facet '98daff' "64 $y 82 $y 82 $($y+6) 64 $($y+6)"}
$canvas.Save((Join-Path $PSScriptRoot '../Assets/Frost/Resources/HudIcons.png'),[Drawing.Imaging.ImageFormat]::Png)
$paint.Dispose()
$canvas.Dispose()
