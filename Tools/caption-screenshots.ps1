# Gera os screenshots da Play Store com frase em cima (1080x1920).
# Entrada: Store/screenshots/raw-<idioma>/  (gerados pelo SmokeTest com -storeShots -noevent -lang <idioma>)
# Saída:   Store/screenshots/<idioma>/
# Uso: & .\Tools\caption-screenshots.ps1            (faz pt e en)
param([string[]]$Langs = @('pt', 'en'))

Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot -Parent
$fontFile = Join-Path $root 'Assets\TWD\FreeButtonSet\Fonts\Poppins-Bold.ttf'
$fonts = New-Object System.Drawing.Text.PrivateFontCollection
$fonts.AddFontFile($fontFile)
$family = $fonts.Families[0]

# Frase principal e linha de apoio para cada screenshot (mesma ordem de SmokeTest.StoreShots).
$captions = @{
    pt = @(
        @('ARREMESSE O TRÂNSITO', 'Encha o nitro e passe por cima de tudo'),
        @('TRÂNSITO DE VERDADE', 'Rodovia e cidade com obras e pisca-pisca'),
        @('25 CARROS PARA COLECIONAR', 'Pinte cada um do seu jeito'),
        @('FIQUE MAIS FORTE', 'Melhore nitro, ímã e escudo'),
        @('RASPÃO = MAIS PONTOS', 'Desvie no último segundo e suba o combo'),
        @('BATA SEU RECORDE', 'E desafie seus amigos')
    )
    en = @(
        @('SMASH THE TRAFFIC', 'Fill the nitro and plow through everything'),
        @('REAL TRAFFIC', 'Highway and city with roadworks and blinkers'),
        @('25 CARS TO COLLECT', 'Paint each one your way'),
        @('GET STRONGER', 'Upgrade nitro, magnet and shield'),
        @('NEAR MISS = MORE POINTS', 'Dodge at the last second and build combos'),
        @('BEAT YOUR RECORD', 'And challenge your friends')
    )
    es = @(
        @('ARRASA EL TRÁFICO', 'Llena el nitro y pasa por encima de todo'),
        @('TRÁFICO DE VERDAD', 'Carretera y ciudad con obras e intermitentes'),
        @('25 AUTOS PARA COLECCIONAR', 'Píntalos a tu manera'),
        @('HAZTE MÁS FUERTE', 'Mejora nitro, imán y escudo'),
        @('ROCE = MÁS PUNTOS', 'Esquiva al último segundo y sube el combo'),
        @('SUPERA TU RÉCORD', 'Y desafía a tus amigos')
    )
}

function Fit-Font([System.Drawing.Graphics]$g, [string]$text, [float]$size, [float]$maxWidth) {
    while ($size -gt 20) {
        $f = New-Object System.Drawing.Font($family, $size, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
        if ($g.MeasureString($text, $f).Width -le $maxWidth) { return $f }
        $f.Dispose(); $size -= 4
    }
    return New-Object System.Drawing.Font($family, 20, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
}

foreach ($lang in $Langs) {
    $in = Join-Path $root "Store\screenshots\raw-$lang"
    $out = Join-Path $root "Store\screenshots\$lang"
    if (-not (Test-Path $in)) { Write-Warning "Sem screenshots em $in"; continue }
    New-Item -ItemType Directory -Force $out | Out-Null
    $files = Get-ChildItem $in -Filter *.png | Sort-Object Name
    for ($i = 0; $i -lt $files.Count -and $i -lt 6; $i++) {
        $W = 1080; $H = 1920; $band = 380
        $bmp = New-Object System.Drawing.Bitmap($W, $H)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'; $g.TextRenderingHint = 'AntiAliasGridFit'

        # Fundo em amarelo pop com retícula de quadrinhos.
        $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush((New-Object System.Drawing.Point(0, 0)), (New-Object System.Drawing.Point(0, $H)),
            [System.Drawing.Color]::FromArgb(255, 255, 218, 20), [System.Drawing.Color]::FromArgb(255, 255, 172, 0))
        $g.FillRectangle($bg, 0, 0, $W, $H)
        $ink = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 18, 18, 20))
        $dots = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(150, 250, 125, 0))
        for ($row = 0; $row -lt 56; $row++) {
            $rad = [Math]::Abs($row - 6) * 0.42
            for ($col = -1; $col -lt 32; $col++) {
                $dx = $col * 36 + ($row % 2) * 18
                $g.FillEllipse($dots, [float]($dx - $rad), [float]($row * 36 - $rad), [float](2 * $rad), [float](2 * $rad))
            }
        }

        # Screenshot reduzido embaixo, com borda de adesivo (preto por fora, branco por dentro).
        $shot = [System.Drawing.Image]::FromFile($files[$i].FullName)
        $sh = $H - $band - 40; $sw = [int]($shot.Width * $sh / $shot.Height); $x = [int](($W - $sw) / 2); $y = $band
        $g.FillRectangle($ink, $x - 22, $y - 22, $sw + 44, $sh + 44)
        $g.FillRectangle([System.Drawing.Brushes]::White, $x -  14, $y - 14, $sw + 28, $sh + 28)
        $g.DrawImage($shot, $x, $y, $sw, $sh)
        $shot.Dispose()

        # Frase.
        $c = $captions[$lang][$i]
        $center = New-Object System.Drawing.StringFormat; $center.Alignment = 'Center'
        $title = Fit-Font $g $c[0] 92 1000
        $sub = Fit-Font $g $c[1] 46 1000
        $g.DrawString($c[0], $title, $ink, (New-Object System.Drawing.RectangleF(0, 90, $W, 140)), $center)
        $g.DrawString($c[1], $sub, $ink, (New-Object System.Drawing.RectangleF(0, 225, $W, 90)), $center)

        $dest = Join-Path $out ("{0:00}.png" -f ($i + 1))
        $bmp.Save($dest, [System.Drawing.Imaging.ImageFormat]::Png)
        $g.Dispose(); $bmp.Dispose()
        Write-Host "OK $dest"
    }
}
