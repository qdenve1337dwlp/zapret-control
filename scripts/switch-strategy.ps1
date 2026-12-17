param(
    [switch]$Auto
)

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = 'Continue'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$rootDir = if ((Split-Path -Leaf $here) -ieq 'scripts') { Split-Path -Parent $here } else { $here }
$stratDir = Join-Path $rootDir 'strategies'
if (-not (Test-Path $stratDir)) { $stratDir = $rootDir }
$files = Get-ChildItem -LiteralPath $stratDir -Filter 'general*.bat' | Sort-Object Name

if (-not $files -or $files.Count -eq 0) {
    Write-Host "ОШИБКА: Файлы стратегий (general*.bat) не найдены!" -ForegroundColor Red
    exit 1
}

$script:UA = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36'

function Get-ChromiumPath {
    foreach ($p in @(
        'C:\Program Files\Google\Chrome\Application\chrome.exe',
        'C:\Program Files (x86)\Google\Chrome\Application\chrome.exe',
        "$env:LOCALAPPDATA\Google\Chrome\Application\chrome.exe",
        'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe',
        'C:\Program Files\Microsoft\Edge\Application\msedge.exe'
    )) {
        if (Test-Path -LiteralPath $p) { return $p }
    }
    return $null
}

function Get-StrategyDescription([string]$name) {
    switch -Wildcard ($name) {
        'general.bat' { return 'Универсальная (Chrome Video Multidisorder + BadSeq Multisplit + QUIC Drop)' }
        '*ALT1*'      { return 'Агрессивная Fake TS + Multidisorder (Ростелеком / строгий ТСПУ)' }
        '*ALT2*'      { return 'Fake BadSeq + Multisplit (если провайдер режет TCP Timestamps)' }
        '*ALT3*'      { return 'Fake TTL + Multidisorder (МТС / Мегафон / Билайн / мобильный)' }
        '*ALT4*'      { return 'Чистый Multisplit/Multidisorder без фейков (для строгих роутеров)' }
        '*ALT5*'      { return 'Googlevideo: Fake BadSeq + Multidisorder' }
        '*ALT6*'      { return 'QUIC Fake для доменов и IP, Googlevideo через TCP' }
        default       { return 'Пользовательская стратегия' }
    }
}

function Invoke-CurlMeta {
    param(
        [string]$Url,
        [int]$MaxTime = 6,
        [string]$OutFile = '',
        [string]$Range = ''
    )
    $targetOut = if ($OutFile) { $OutFile } else { 'nul' }
    $curlArgs = @('--noproxy', '*', '-L', '-s', '-A', $script:UA, '-o', $targetOut, '-w', '%{http_code} %{size_download} %{time_total}', '--max-time', "$MaxTime", '-4')
    if ($Range) { $curlArgs += @('-r', $Range) }
    $curlArgs += $Url

    $raw = & curl.exe @curlArgs 2>$null
    $completed = $LASTEXITCODE -eq 0
    $parts = (($raw | Out-String).Trim() -split '\s+')
    $code = if ($completed -and $parts.Count -ge 1) { $parts[0] } else { '000' }
    $size = if ($parts.Count -ge 2) { [int64]$parts[1] } else { 0 }
    $time = if ($parts.Count -ge 3) { [double]($parts[2] -replace ',', '.') } else { [double]$MaxTime }
    return [PSCustomObject]@{ Code = $code; Size = $size; Time = $time }
}

function Test-YouTubeUI {
    $tmp = Join-Path $env:TEMP "zapret_yt_ui_$PID.html"
    $totalTime = 0.0
    try {
        $m1 = Invoke-CurlMeta -Url 'https://www.youtube.com/' -MaxTime 6 -OutFile $tmp
        $totalTime += $m1.Time
        if ($m1.Code -ne '200' -or $m1.Size -lt 200000 -or -not (Test-Path $tmp)) {
            return [PSCustomObject]@{ Ok = $false; Time = $totalTime; Detail = "HTML $($m1.Code)/$([int]($m1.Size/1024))KB" }
        }
        $html = Get-Content -LiteralPath $tmp -Raw -Encoding UTF8 -ErrorAction SilentlyContinue
        if (-not $html -or -not $html.Contains('ytInitialData')) {
            return [PSCustomObject]@{ Ok = $false; Time = $totalTime; Detail = 'Нет ytInitialData' }
        }

        $jsMatch = [regex]::Match($html, '/s/(?:player|desktop)/[^"''\s<>\\]+\.js')
        if (-not $jsMatch.Success) {
            return [PSCustomObject]@{ Ok = $false; Time = $totalTime; Detail = 'Адрес JS не найден в странице' }
        }
        $jsUrl = "https://www.youtube.com$($jsMatch.Value)"
        $m2 = Invoke-CurlMeta -Url $jsUrl -MaxTime 6 -Range '0-262143'
        $totalTime += $m2.Time
        if ($m2.Code -notmatch '^(200|206)$' -or $m2.Size -lt 20000) {
            return [PSCustomObject]@{ Ok = $false; Time = $totalTime; Detail = "JS $($m2.Code)/$([int]($m2.Size/1024))KB" }
        }

        return [PSCustomObject]@{ Ok = $true; Time = $totalTime; Detail = "$([int](($m1.Size+$m2.Size)/1024))KB" }
    } finally {
        Remove-Item -LiteralPath $tmp -Force -ErrorAction SilentlyContinue
    }
}

function Test-YouTubeRealVideo {
    $browser = Get-ChromiumPath
    if (-not $browser) {
        return [PSCustomObject]@{ Ok = $false; Time = 0; Bytes = 0; Detail = 'Chrome или Edge не найден' }
    }

    $udir = Join-Path $env:TEMP ("zapret_bv_" + [guid]::NewGuid().ToString('N').Substring(0, 8))
    New-Item -ItemType Directory -Path $udir -Force | Out-Null
    $netlog = Join-Path $udir 'netlog.json'
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    try {
        $bArgs = @(
            '--headless=new',
            "--user-data-dir=`"$udir`"",
            '--no-proxy-server',
            '--autoplay-policy=no-user-gesture-required',
            '--mute-audio',
            "--log-net-log=`"$netlog`"",
            '--net-log-capture-mode=Default',
            'https://www.youtube.com/watch?v=dQw4w9WgXcQ'
        ) -join ' '
        $errLog = Join-Path $udir 'chrome_err.log'
        $proc = Start-Process -FilePath $browser -ArgumentList $bArgs -WindowStyle Hidden -RedirectStandardError $errLog -PassThru
        Start-Sleep -Seconds 9
        if (-not $proc.HasExited) {
            & taskkill.exe /F /T /PID $proc.Id >$null 2>&1
        }
        Start-Sleep -Milliseconds 600
        $sw.Stop()

        if (-not (Test-Path -LiteralPath $netlog)) {
            return [PSCustomObject]@{ Ok = $false; Time = $sw.Elapsed.TotalSeconds; Detail = 'no-netlog' }
        }

        $vpIds = New-Object 'System.Collections.Generic.HashSet[string]'
        foreach ($line in [System.IO.File]::ReadLines($netlog)) {
            if ($line.Contains('/videoplayback')) {
                $m = [regex]::Match($line, '"source":\{"id":(\d+)')
                if ($m.Success) { [void]$vpIds.Add($m.Groups[1].Value) }
            }
        }
        if ($vpIds.Count -eq 0) {
            return [PSCustomObject]@{ Ok = $false; Time = $sw.Elapsed.TotalSeconds; Detail = '0KB' }
        }

        [int64]$totalBytes = 0
        foreach ($line in [System.IO.File]::ReadLines($netlog)) {
            if ($line.Contains('"byte_count":')) {
                $mId = [regex]::Match($line, '"source":\{"id":(\d+)')
                if ($mId.Success -and $vpIds.Contains($mId.Groups[1].Value)) {
                    $mB = [regex]::Match($line, '"byte_count":(\d+)')
                    if ($mB.Success) { $totalBytes += [int64]$mB.Groups[1].Value }
                }
            }
        }

        $kb = [int]($totalBytes / 1024)
        return [PSCustomObject]@{ Ok = ($totalBytes -ge 100000); Time = $sw.Elapsed.TotalSeconds; Bytes = $totalBytes; Detail = "${kb}KB" }
    } finally {
        Start-Sleep -Milliseconds 300
        Remove-Item -LiteralPath $udir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

function Test-SpeedtestOpen {
    $tmp = Join-Path $env:TEMP "zapret_st_ui_$PID.html"
    $totalTime = 0.0
    try {
        $m1 = Invoke-CurlMeta -Url 'https://www.speedtest.net/' -MaxTime 6 -OutFile $tmp
        $totalTime += $m1.Time
        if ($m1.Code -ne '200' -or $m1.Size -lt 50000 -or -not (Test-Path $tmp)) {
            return [PSCustomObject]@{ Ok = $false; Time = $totalTime; Detail = "HTML $($m1.Code)/$([int]($m1.Size/1024))KB" }
        }
        $html = Get-Content -LiteralPath $tmp -Raw -Encoding UTF8 -ErrorAction SilentlyContinue
        if (-not $html -or $html -notmatch '(?i)speedtest') {
            return [PSCustomObject]@{ Ok = $false; Time = $totalTime; Detail = 'Пустая страница' }
        }

        $jsMatch = [regex]::Match($html, 'https://r\.cdnst\.net/assets/[^"''\s<>]+\.js')
        if ($jsMatch.Success) {
            $m2 = Invoke-CurlMeta -Url $jsMatch.Value -MaxTime 6 -Range '0-262143'
            $totalTime += $m2.Time
            if ($m2.Code -notmatch '^(200|206)$' -or $m2.Size -lt 30000) {
                return [PSCustomObject]@{ Ok = $false; Time = $totalTime; Detail = "CDN $($m2.Code)/$([int]($m2.Size/1024))KB" }
            }
            return [PSCustomObject]@{ Ok = $true; Time = $totalTime; Detail = "$([int](($m1.Size+$m2.Size)/1024))KB" }
        }

        return [PSCustomObject]@{ Ok = $false; Time = $totalTime; Detail = "Скрипт интерфейса Speedtest не найден" }
    } finally {
        Remove-Item -LiteralPath $tmp -Force -ErrorAction SilentlyContinue
    }
}

function Invoke-AutoPick {
    Write-Host "==============================================================" -ForegroundColor Cyan
    Write-Host "   АВТОПОДБОР СТРАТЕГИИ (YOUTUBE UI + ВИДЕО В БРАУЗЕРЕ + SPEEDTEST)" -ForegroundColor Cyan
    Write-Host "==============================================================" -ForegroundColor Cyan
    Write-Host "Проверяю загрузку интерфейса YouTube, реальный видеопоток в Chrome/Edge," -ForegroundColor Gray
    Write-Host "открытие сайта Speedtest.net (+ CDN) и Discord, сайт Roblox и сервер настроек клиента для каждой стратегии..." -ForegroundColor Gray
    Write-Host ""

    $totalChecks = 5
    $results = @()

    $original = Get-CimInstance Win32_Service -Filter "Name='zapret'" -ErrorAction SilentlyContinue
    $originalPath = if ($original) { $original.PathName } else { $null }
    $originalMode = if ($original -and $original.StartMode -eq 'Auto') { 'Automatic' } elseif ($original) { $original.StartMode } else { $null }
    $originalRunning = $original -and $original.State -eq 'Running'
    $originalStrategy = (Get-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Services\zapret' -Name 'zapret-discord-youtube' -ErrorAction SilentlyContinue).'zapret-discord-youtube'
    $applied = $false
    try {
    foreach ($f in $files) {
        Write-Host "-> Тестирую: $($f.Name)" -ForegroundColor Yellow
        & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $here 'install.ps1') -Strategy $f.Name | Out-Null
        $installExit = $LASTEXITCODE
        $st = (Get-Service zapret -ErrorAction SilentlyContinue).Status
        if ($installExit -ne 0 -or $st -ne 'Running') {
            Write-Host "   [FAIL] Служба не запустилась" -ForegroundColor Red
            $results += [PSCustomObject]@{ File = $f.Name; Score = -1; VideoOk = 0; VideoKB = 0; CoreOk = 0; FastTime = 999.0 }
            continue
        }
        Start-Sleep -Milliseconds 800

        $score = 0
        $coreOk = 0
        $videoOk = 0
        $videoKB = 0
        $fastTime = 0.0
        $parts = @()

        # 1. YouTube UI (HTML + JS + превью)
        $ytUi = Test-YouTubeUI
        $fastTime += $ytUi.Time
        if ($ytUi.Ok) {
            $score++; $coreOk++
            $parts += "YouTube-UI:OK($($ytUi.Detail))"
        } else {
            $parts += "YouTube-UI:FAIL($($ytUi.Detail))"
        }

        # 2. Speedtest (открытие сайта + UI скрипт с CDN)
        $stUi = Test-SpeedtestOpen
        $fastTime += $stUi.Time
        if ($stUi.Ok) {
            $score++; $coreOk++
            $parts += "Speedtest:OK($($stUi.Detail))"
        } else {
            $parts += "Speedtest:FAIL($($stUi.Detail))"
        }

        # 3. Реальный видеопоток YouTube в браузере (только если интерфейс YouTube загрузился)
        if ($ytUi.Ok) {
            $vid = Test-YouTubeRealVideo
            $videoKB = [int]($vid.Bytes / 1024)
            if ($vid.Ok) {
                $score++; $videoOk = 1
                $parts += "YT-Video:OK($($vid.Detail))"
            } else {
                $parts += "YT-Video:FAIL($($vid.Detail))"
            }
        } else {
            $parts += 'YT-Video:SKIP'
        }

        # 4. Discord App UI
        $dc = Invoke-CurlMeta -Url 'https://discord.com/app' -MaxTime 5
        $fastTime += $dc.Time
        if ($dc.Code -eq '200' -and $dc.Size -gt 20000) {
            $score++
            $parts += 'Discord:OK'
        } else {
            $parts += 'Discord:FAIL'
        }

        $rbSite = Invoke-CurlMeta -Url 'https://www.roblox.com/' -MaxTime 6
        $rbClient = Invoke-CurlMeta -Url 'https://clientsettingscdn.roblox.com/v2/client-version/WindowsPlayer' -MaxTime 6
        $fastTime += $rbSite.Time + $rbClient.Time
        if ($rbSite.Code -eq '200' -and $rbSite.Size -gt 0 -and $rbClient.Code -eq '200' -and $rbClient.Size -gt 0) {
            $score++
            $parts += 'Roblox:OK'
        } else {
            $parts += "Roblox:FAIL(сайт $($rbSite.Code), клиент $($rbClient.Code))"
        }

        $color = if ($score -eq $totalChecks) { 'Green' } elseif ($videoOk -eq 1) { 'Yellow' } else { 'Red' }
        Write-Host ("   Итог: {0}/{1} (сайты: {2:N2}s) | {3}" -f $score, $totalChecks, $fastTime, ($parts -join ' | ')) -ForegroundColor $color
        $results += [PSCustomObject]@{ File = $f.Name; SpeedtestOk = $stUi.Ok; Score = $score; VideoOk = $videoOk; VideoKB = $videoKB; CoreOk = $coreOk; FastTime = $fastTime }
    }

    # Speedtest can time out independently of video, YouTube UI and Discord.
    $eligible = @($results | Where-Object { $_.Score -eq $totalChecks })
    if (-not $eligible) {
        $eligible = @($results | Where-Object { $_.Score -eq ($totalChecks - 1) -and $_.VideoOk -and -not $_.SpeedtestOk })
        if ($eligible) { Write-Host "Среди стратегий с рабочими YouTube, Discord и Roblox ни одна не прошла тест Speedtest. Выбираю по видеопотоку и времени загрузки." -ForegroundColor Yellow }
    }
    $best = $eligible | Sort-Object `
        -Property @{Expression='VideoOk';Descending=$true}, `
                  @{Expression='Score';Descending=$true}, `
                  @{Expression='CoreOk';Descending=$true}, `
                  @{Expression={ [int]($_.VideoKB / 256) };Descending=$true}, `
                  @{Expression='FastTime';Descending=$false} | Select-Object -First 1

    if (-not $best) {
        Write-Host "Не найдена стратегия, прошедшая обязательные проверки. Восстанавливаю прежнюю настройку." -ForegroundColor Red
        throw "Автоподбор не нашёл рабочую стратегию."
    }
    Write-Host ""
    Write-Host "==============================================================" -ForegroundColor Green
    Write-Host ("ЛУЧШАЯ СТРАТЕГИЯ: {0} ({1}/{2}, отклик {3:N2}s)" -f $best.File, $best.Score, $totalChecks, $best.FastTime) -ForegroundColor Green
    Write-Host "Активирую её..." -ForegroundColor Cyan
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $here 'install.ps1') -Strategy $best.File
    if ($LASTEXITCODE -eq 0 -and (Get-Service zapret -ErrorAction SilentlyContinue).Status -eq 'Running') { $applied = $true }
    else { throw 'Не удалось включить выбранную стратегию.' }
    } finally {
        if (-not $applied) {
            Stop-Service zapret -ErrorAction SilentlyContinue
            $currentService = Get-CimInstance Win32_Service -Filter "Name='zapret'" -ErrorAction SilentlyContinue
            if ($originalPath -and $currentService) {
                $restore = Invoke-CimMethod -InputObject $currentService -MethodName Change -Arguments @{PathName=$originalPath; StartMode=$originalMode}
                if ($restore.ReturnValue -ne 0) { Write-Host "Ошибка восстановления службы: $($restore.ReturnValue)" -ForegroundColor Red }
                if ($null -ne $originalStrategy) { Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Services\zapret' -Name 'zapret-discord-youtube' -Value $originalStrategy }
                else { Remove-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Services\zapret' -Name 'zapret-discord-youtube' -ErrorAction SilentlyContinue }
                if ($originalRunning -and $restore.ReturnValue -eq 0) { Start-Service zapret -ErrorAction Continue }
            } elseif (-not $originalPath -and $currentService) {
                & sc.exe delete zapret | Out-Null
            }
        }
    }
}

if ($Auto) {
    try { Invoke-AutoPick; exit 0 } catch { Write-Host $_ -ForegroundColor Red; exit 1 }
}

$current = (Get-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Services\zapret' -Name 'zapret-discord-youtube' -ErrorAction SilentlyContinue).'zapret-discord-youtube'
Write-Host "==============================================================" -ForegroundColor Cyan
Write-Host "   ВЫБОР ИЛИ АВТОПОДБОР СТРАТЕГИИ ZAPRET" -ForegroundColor Cyan
Write-Host "==============================================================" -ForegroundColor Cyan
if ($current) { Write-Host "Сейчас активна: $current" -ForegroundColor Green }
Write-Host ""
Write-Host "  [A] АВТОПОДБОР (проверит интерфейс + реальное видео YouTube + Speedtest)" -ForegroundColor Cyan
Write-Host ""

for ($i = 0; $i -lt $files.Count; $i++) {
    $num = $i + 1
    $name = $files[$i].Name
    $desc = Get-StrategyDescription $name
    Write-Host "  [$num] $name" -ForegroundColor Yellow
    Write-Host "      $desc" -ForegroundColor Gray
}
Write-Host ""
Write-Host "  [0] Отмена" -ForegroundColor DarkGray
Write-Host ""

$choice = Read-Host "Введите A (автоподбор) или номер (1-$($files.Count))"
if ($choice -eq '0' -or [string]::IsNullOrWhiteSpace($choice)) {
    Write-Host "Отменено." -ForegroundColor Gray
    exit 0
}
if ($choice -match '^(?i:a|а)$') {
    Write-Host ""
    try { Invoke-AutoPick; exit 0 } catch { Write-Host $_ -ForegroundColor Red; exit 1 }
}

$idx = 0
if (-not [int]::TryParse($choice, [ref]$idx) -or $idx -lt 1 -or $idx -gt $files.Count) {
    Write-Host "Неверный выбор." -ForegroundColor Red
    exit 1
}

$selected = $files[$idx - 1].Name
Write-Host ""
Write-Host "Применяю стратегию: $selected ..." -ForegroundColor Cyan
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $here 'install.ps1') -Strategy $selected
