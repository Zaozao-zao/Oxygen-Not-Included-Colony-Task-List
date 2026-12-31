# Generates the Steam Workshop / README cover (1600x900) from docs/screenshot-ui.png.
# Usage:  powershell -NoProfile -ExecutionPolicy Bypass -File tools\make-preview.ps1
# Requires Windows PowerShell 5.1 (System.Drawing). The script file is saved as UTF-8 with BOM.
param(
    [string]$RepoRoot = (Split-Path -Parent $PSScriptRoot)
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$shotPath = Join-Path $RepoRoot 'docs\screenshot-ui.png'
$outPath  = Join-Path $RepoRoot 'preview.png'
if (-not (Test-Path $shotPath)) { throw "missing $shotPath" }

$W = 1600; $H = 900
$shot = [System.Drawing.Bitmap]::FromFile($shotPath)

function New-Color([int]$r, [int]$g, [int]$b, [int]$a = 255) {
    return [System.Drawing.Color]::FromArgb($a, $r, $g, $b)
}
function New-RoundPath([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

$bmp = New-Object System.Drawing.Bitmap($W, $H, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit

# 1) Base gradient (deep slate)
$rectAll = New-Object System.Drawing.Rectangle(0, 0, $W, $H)
$grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rectAll, (New-Color 13 18 24), (New-Color 23 31 40), 20.0)
$g.FillRectangle($grad, $rectAll)

# 2) Ambient backdrop: heavily downscaled screenshot blown back up (soft bokeh of the game scene)
$tiny = New-Object System.Drawing.Bitmap(36, 67)
$gt = [System.Drawing.Graphics]::FromImage($tiny)
$gt.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBilinear
$gt.DrawImage($shot, 0, 0, 36, 67)
$gt.Dispose()
$g.DrawImage($tiny, (New-Object System.Drawing.Rectangle(0, 0, $W, $H)), 0, 0, 36, 67, [System.Drawing.GraphicsUnit]::Pixel)
$tiny.Dispose()
# darken the ambiance with a left-to-right gradient so text stays readable
$shade = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rectAll, (New-Color 8 12 17 205), (New-Color 8 12 17 120), 0.0)
$g.FillRectangle($shade, $rectAll)
$vignette = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rectAll, (New-Color 0 0 0 0), (New-Color 0 0 0 110), 90.0)
$g.FillRectangle($vignette, $rectAll)

$amber  = New-Color 245 180 66
$amberD = New-Color 255 206 110
$white  = New-Color 242 246 249
$muted  = New-Color 166 181 194
$div    = New-Color 255 255 255 26

# ---------- Right: latest UI screenshot card ----------
$cropX = 0; $cropY = 0; $cropW = 537; $cropH = 1006   # docs/screenshot-ui.png: panel crop, ends cleanly after the last complete row (skips the half-cut footer)
$cardH = 820.0
$cardW = [math]::Round($cardH * $cropW / $cropH)
$cardX = $W - 84 - $cardW
$cardY = ($H - $cardH) / 2.0

# soft shadow (stacked rounded rects)
for ($i = 14; $i -ge 1; $i--) {
    $sp = New-RoundPath ($cardX - $i * 1.2 + 4) ($cardY - $i * 0.8 + 12) ($cardW + $i * 2.4) ($cardH + $i * 1.6) 14
    $sb = New-Object System.Drawing.SolidBrush((New-Color 0 0 0 7))
    $g.FillPath($sb, $sp); $sb.Dispose(); $sp.Dispose()
}

# rounded crop card
$cardBmp = New-Object System.Drawing.Bitmap([int]$cardW, [int]$cardH, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$gc = [System.Drawing.Graphics]::FromImage($cardBmp)
$gc.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$gc.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$cardPath = New-RoundPath 0 0 $cardW $cardH 10
$gc.SetClip($cardPath)
$gc.DrawImage($shot, (New-Object System.Drawing.Rectangle(0, 0, [int]$cardW, [int]$cardH)), $cropX, $cropY, $cropW, $cropH, [System.Drawing.GraphicsUnit]::Pixel)
$gc.Dispose()
$g.DrawImage($cardBmp, [single]$cardX, [single]$cardY)
# slim glowing frame
$frame = New-RoundPath ($cardX + 0.5) ($cardY + 0.5) ($cardW - 1) ($cardH - 1) 10
$fp = New-Object System.Drawing.Pen((New-Color 255 255 255 46), 1.2)
$g.DrawPath($fp, $frame); $fp.Dispose(); $frame.Dispose()

# small floating tag above card ("实机界面 / IN-GAME UI")
$tagText = '实机界面  ·  v1.0.11'
$tagFont = New-Object System.Drawing.Font('Microsoft YaHei', 17, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$tagSize = $g.MeasureString($tagText, $tagFont)
$tagW = [single]($tagSize.Width + 28); $tagH = [single]34
$tagX = [single]($cardX + $cardW - $tagW); $tagY = [single]4
$tagPath = New-RoundPath $tagX $tagY $tagW $tagH 17
$tb = New-Object System.Drawing.SolidBrush((New-Color 18 23 30 235))
$g.FillPath($tb, $tagPath); $tb.Dispose()
$tp = New-Object System.Drawing.Pen((New-Color 245 180 66 190), 1.2)
$g.DrawPath($tp, $tagPath); $tp.Dispose()
$tbr = New-Object System.Drawing.SolidBrush($amberD)
$g.DrawString($tagText, $tagFont, $tbr, ($tagX + 14), ($tagY + 7)); $tbr.Dispose(); $tagFont.Dispose(); $tagPath.Dispose()

# ---------- Left: typography ----------
$left = 92.0
$sf = [System.Drawing.StringFormat]::GenericTypographic

function Draw-Text($text, $font, $brush, $x, $y) {
    $g.DrawString($text, $font, $brush, [single]$x, [single]$y, $sf)
}

# eyebrow
$eyebrowFont = New-Object System.Drawing.Font('Microsoft YaHei', 21, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$ab = New-Object System.Drawing.SolidBrush($amber)
$ap = New-Object System.Drawing.Pen($amber, 2.0)
$g.DrawLine($ap, [single]$left, [single]100, [single]($left + 34), [single]100)
$ab.Dispose(); $ap.Dispose()
$eb = New-Object System.Drawing.SolidBrush($amberD)
Draw-Text '《缺氧》OXYGEN NOT INCLUDED  ·  单机模式模组' $eyebrowFont $eb ($left + 48) 88
$eb.Dispose(); $eyebrowFont.Dispose()

# main title
$titleFont = New-Object System.Drawing.Font('Microsoft YaHei', 118, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$shadowBrush = New-Object System.Drawing.SolidBrush((New-Color 0 0 0 130))
Draw-Text '任务列表' $titleFont $shadowBrush ($left + 4) 138
$wb = New-Object System.Drawing.SolidBrush($white)
Draw-Text '任务列表' $titleFont $wb $left 134
$wb.Dispose(); $shadowBrush.Dispose()

# english subtitle
$enFont = New-Object System.Drawing.Font('Bahnschrift', 37, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
Draw-Text 'COLONY TASK LIST' $enFont (New-Object System.Drawing.SolidBrush($amberD)) ($left + 4) 282
$enFont.Dispose()
# spacer dot + version
$verFont = New-Object System.Drawing.Font('Microsoft YaHei', 22, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
$vb = New-Object System.Drawing.SolidBrush($muted)
Draw-Text '把殖民地的活儿摊开来看' $verFont $vb ($left + 452) 294
$vb.Dispose(); $verFont.Dispose()

# divider
$linePen = New-Object System.Drawing.Pen((New-Color 255 255 255 30), 1.0)
$g.DrawLine($linePen, [single]$left, [single]350, [single]($cardX - 70), [single]350)
$linePen.Dispose()

# tagline
$tagFont2 = New-Object System.Drawing.Font('Microsoft YaHei', 30, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$t1 = New-Object System.Drawing.SolidBrush((New-Color 226 234 240))
Draw-Text '复制人看起来都很忙，基地却还是一团糟？' $tagFont2 $t1 $left 382
$t1.Dispose(); $tagFont2.Dispose()
$subFont = New-Object System.Drawing.Font('Microsoft YaHei', 24, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
$t2 = New-Object System.Drawing.SolidBrush($muted)
Draw-Text '谁在认真挖矿、谁在排队等候、谁根本做不了——一眼看清。' $subFont $t2 $left 434
$t2.Dispose(); $subFont.Dispose()

# state pills
$pillFont = New-Object System.Drawing.Font('Microsoft YaHei', 20, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$pills = @(
    @{ T = '进行中';          C = (New-Color 245 180 66) },
    @{ T = '即将进行';        C = (New-Color 142 168 192) },
    @{ T = '无法完成 · 注明原因'; C = (New-Color 240 107 91) }
)
$px = [single]$left; $py = [single]500
foreach ($pill in $pills) {
    $txt = $pill.T; $col = $pill.C
    $sz = $g.MeasureString($txt, $pillFont)
    $pw = [single]($sz.Width + 38); $ph = [single]38
    $pp = New-RoundPath $px $py $pw $ph 19
    $pbg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(34, $col.R, $col.G, $col.B))
    $g.FillPath($pbg, $pp); $pbg.Dispose()
    $ppn = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(190, $col.R, $col.G, $col.B), 1.3)
    $g.DrawPath($ppn, $pp); $ppn.Dispose()
    $dotBrush = New-Object System.Drawing.SolidBrush($col)
    $g.FillEllipse($dotBrush, [single]($px + 14), [single]($py + 14), 10, 10); $dotBrush.Dispose()
    $ptb = New-Object System.Drawing.SolidBrush($col)
    Draw-Text $txt $pillFont $ptb ($px + 30) ($py + 6); $ptb.Dispose()
    $pp.Dispose()
    $px += $pw + 14
}
$pillFont.Dispose()

# feature bullets (2 columns x 2 rows)
$featFont = New-Object System.Drawing.Font('Microsoft YaHei', 22, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
$fb = New-Object System.Drawing.SolidBrush((New-Color 214 224 232))
$feats = @(
    @{ X = $left;       Y = 592; T = '按优先级 1–9 排序，同类型自动折叠' },
    @{ X = $left + 470; Y = 592; T = '休息小人只列姓名，展开可逐个看' },
    @{ X = $left;       Y = 642; T = '悬停整行暖橙高亮，点击直达镜头' },
    @{ X = $left + 470; Y = 642; T = '滚轮只滚列表，面板内点击不穿透' }
)
foreach ($f in $feats) {
    $dp = New-RoundPath ($f.X) ($f.Y + 11) 8 8 2
    $db = New-Object System.Drawing.SolidBrush($amber)
    $g.FillPath($db, $dp); $db.Dispose(); $dp.Dispose()
    Draw-Text $f.T $featFont $fb ($f.X + 20) $f.Y
}
$fb.Dispose(); $featFont.Dispose()

# footer
$g.DrawLine((New-Object System.Drawing.Pen((New-Color 255 255 255 24), 1.0)), [single]$left, [single]812, [single]($cardX - 70), [single]812) | Out-Null
$footFont = New-Object System.Drawing.Font('Microsoft YaHei', 19, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
$f1 = New-Object System.Drawing.SolidBrush($muted)
Draw-Text 'Steam 创意工坊  ·  搜索「缺氧：任务列表」' $footFont $f1 $left 834
$f1.Dispose()
$tag = 'Oxygen Not Included   ·   v1.0.11   ·   不写存档'
$ts = $g.MeasureString($tag, $footFont)
$f2 = New-Object System.Drawing.SolidBrush((New-Color 132 148 162))
Draw-Text $tag $footFont $f2 (($cardX - 70) - $ts.Width) 834
$f2.Dispose(); $footFont.Dispose()

$g.Dispose()
$bmp.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()

# 3) Square fallback preview (512x512): top part of the panel screenshot (some uploader dialogs ask for a square image).
$sqPath = Join-Path $RepoRoot 'preview-512.png'
$sqSize = 512
$sqBmp = New-Object System.Drawing.Bitmap($sqSize, $sqSize, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$sqg = [System.Drawing.Graphics]::FromImage($sqBmp)
$sqg.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$sqg.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$sqg.DrawImage($shot, (New-Object System.Drawing.Rectangle(0, 0, $sqSize, $sqSize)), 0, 0, 537, 537, [System.Drawing.GraphicsUnit]::Pixel)
$sqg.Dispose()
$sqBmp.Save($sqPath, [System.Drawing.Imaging.ImageFormat]::Png)
$sqBmp.Dispose()

$cardBmp.Dispose(); $shot.Dispose()
Write-Output ("preview saved: {0} ({1} bytes)" -f $outPath, (Get-Item $outPath).Length)
Write-Output ("square preview saved: {0} ({1} bytes)" -f $sqPath, (Get-Item $sqPath).Length)
