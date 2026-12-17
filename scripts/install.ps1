param(
    [string]$Strategy = 'general.bat'
)
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$srcRoot = if ((Split-Path -Leaf $here) -ieq 'scripts') { Split-Path -Parent $here } else { $here }

if ($srcRoot -ne 'C:\zapret' -and ($srcRoot -match '[^\x00-\x7F]' -or $srcRoot -match '\s' -or $srcRoot -match '(?i)\\(Downloads|Temp|Desktop)\\')) {
    $root = 'C:\zapret'
} else {
    $root = $srcRoot
}

$sourceExe = Join-Path $srcRoot 'bin\winws2.exe'
$sourceStrategy = Join-Path $srcRoot "strategies\$Strategy"
if (-not (Test-Path -LiteralPath $sourceStrategy)) { $sourceStrategy = Join-Path $srcRoot $Strategy }
if (-not (Test-Path -LiteralPath $sourceExe -PathType Leaf) -or -not (Test-Path -LiteralPath $sourceStrategy -PathType Leaf)) {
    Write-Host "ОШИБКА: Не найдены winws2.exe или стратегия $Strategy." -ForegroundColor Red
    exit 1
}
if ($srcRoot -ne $root) {
    Write-Host "[2/3] Копирую файлы в $root ..." -ForegroundColor Cyan
    foreach ($dir in 'bin','lists','lua','utils','scripts','strategies') {
        $dstDir = Join-Path $root $dir
        if (-not (Test-Path $dstDir)) { New-Item -ItemType Directory -Path $dstDir -Force | Out-Null }
        $srcDir = Join-Path $srcRoot $dir
        if (Test-Path $srcDir) { Copy-Item -Path "$srcDir\*" -Destination $dstDir -Recurse -Force }
    }
    foreach ($f in 'service.bat','ZapretPanel.exe','1-INSTALL-ZAPRET.bat','2-DISCORD-VOICE-FIX.bat','3-UNINSTALL.bat','4-SWITCH-STRATEGY.bat','5-AUTO-PICK-STRATEGY.bat','6-AI-DNS.bat','README.txt') {
        $sf = Join-Path $srcRoot $f
        if (Test-Path $sf) { Copy-Item -Path $sf -Destination (Join-Path $root $f) -Force }
    }
} else {
    Write-Host "[2/3] Папка установки: $root" -ForegroundColor Cyan
}

$exePath = Join-Path $root 'bin\winws2.exe'
$batPath = Join-Path $root "strategies\$Strategy"
if (-not (Test-Path $batPath)) { $batPath = Join-Path $root $Strategy }
if (-not (Test-Path $exePath) -or -not (Test-Path $batPath)) {
    Write-Host "ОШИБКА: Не найдены bin\winws2.exe или $Strategy! Сначала распакуй архив целиком в папку." -ForegroundColor Red
    exit 1
}
$stratName = [System.IO.Path]::GetFileNameWithoutExtension($Strategy)
Write-Host "Выбранная стратегия: $stratName" -ForegroundColor Yellow

# Read the same validated settings used by the interactive launcher.
$settings = @{ YoutubeWSOptions = ''; YoutubeWSProfile = '' }
Push-Location -LiteralPath $root
try {
    $values = & cmd.exe /d /c 'call service.bat load_game_filter & call service.bat load_youtube_ws & set GameFilter & set YoutubeWS'
    foreach ($entry in $values) {
        if ($entry -match '^(GameFilter(?:TCP|UDP)?|YoutubeWSOptions|YoutubeWSProfile)=(.*)$') {
            $settings[$Matches[1]] = $Matches[2]
        }
    }
} finally {
    Pop-Location
}
foreach ($key in 'GameFilter','GameFilterTCP','GameFilterUDP') {
    if (-not $settings.ContainsKey($key)) { throw "Не удалось прочитать настройку $key из service.bat." }
}

$argsList = @('--chdir')
$capture = 0
foreach ($raw in Get-Content -LiteralPath $batPath -Encoding UTF8) {
    $line = $raw.Trim()
    if ($line -eq '' -or $line.StartsWith('::')) { continue }
    if ($capture -eq 0 -and $line -match '(?i)^start\s+.*winws2\.exe"\s*(.*)$') { $line = $Matches[1]; $capture = 1 }
    if ($capture -eq 1) {
        if ($line.EndsWith('^')) { $line = $line.Substring(0, $line.Length - 1).Trim() } else { $capture = 2 }
        $line = $line.Replace('%BIN%', '.\').Replace('%LISTS%', '..\lists\').Replace('%LUA%', '..\lua\')
        foreach ($key in $settings.Keys) {
            $line = $line.Replace("%$key%", $settings[$key])
        }
        if ($line -ne '') { $argsList += $line }
    }
}
$joined = (($argsList -join ' ') -replace '\s+', ' ') -replace '\s+--new$',''
$binPathValue = '"{0}" {1}' -f $exePath, $joined

if ($capture -eq 0) { Write-Host "ОШИБКА: команда winws2 не найдена в стратегии." -ForegroundColor Red; exit 1 }
$validation = Start-Process -FilePath $exePath -ArgumentList "--dry-run --wf-dup-check=0 $joined" -WorkingDirectory (Join-Path $root 'bin') -NoNewWindow -Wait -PassThru
if ($validation.ExitCode -ne 0) { Write-Host "ОШИБКА: стратегия не прошла проверку winws2." -ForegroundColor Red; exit 1 }

Write-Host "[1/3] Останавливаю службу zapret..." -ForegroundColor Cyan
$service = Get-Service zapret -ErrorAction SilentlyContinue
if ($service -and $service.Status -ne 'Stopped') {
    try { Stop-Service zapret -ErrorAction Stop; $service.WaitForStatus('Stopped', [TimeSpan]::FromSeconds(15)) }
    catch { Write-Host "Не удалось остановить zapret: $_" -ForegroundColor Red; exit 1 }
}


Write-Host "[3/3] Настраиваю и запускаю службу Windows zapret..." -ForegroundColor Cyan
netsh interface tcp set global timestamps=enabled >$null 2>&1

if (Get-Service zapret -ErrorAction SilentlyContinue) {
    $cimSvc = Get-CimInstance Win32_Service -Filter "Name='zapret'" -ErrorAction SilentlyContinue
    if (-not $cimSvc) {
        Write-Host "ОШИБКА: Не удалось прочитать параметры существующей службы zapret." -ForegroundColor Red
        exit 1
    }
    $res = Invoke-CimMethod -InputObject $cimSvc -MethodName Change -Arguments @{ PathName = $binPathValue; StartMode = 'Automatic' } -ErrorAction SilentlyContinue
    if (-not $res -or $res.ReturnValue -ne 0) {
        $code = if ($res) { $res.ReturnValue } else { 'unknown' }
        Write-Host "ОШИБКА: Не удалось обновить службу zapret (код Change: $code). Существующая служба сохранена." -ForegroundColor Red
        exit 1
    }
} else {
    New-Service -Name 'zapret' -DisplayName 'zapret' -Description 'Zapret DPI bypass software' -StartupType Automatic -BinaryPathName $binPathValue -ErrorAction Stop | Out-Null
}
Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Services\zapret' -Name 'zapret-discord-youtube' -Value $stratName -ErrorAction SilentlyContinue

Start-Service zapret -ErrorAction SilentlyContinue
Start-Sleep -Seconds 3
$st = (Get-Service zapret -ErrorAction SilentlyContinue).Status
if ($st -eq 'Running') {
    Write-Host "УСПЕШНО: Служба zapret запущена ($st), автозапуск с Windows включён!" -ForegroundColor Green
} else {
    Write-Host "ОШИБКА: Служба zapret не запустилась ($st). Диагностика:" -ForegroundColor Red
    $diagErr = 'C:\Windows\Temp\winws2_diag.err'
    $dp = Start-Process -FilePath $exePath -ArgumentList $joined -NoNewWindow -PassThru -RedirectStandardError $diagErr
    Start-Sleep -Seconds 2
    if (-not $dp.HasExited) { Stop-Process -Id $dp.Id -Force -ErrorAction SilentlyContinue }
    $errTxt = (Get-Content $diagErr -ErrorAction SilentlyContinue | Out-String)
    if ($errTxt -match 'referenced by other objects') {
        Write-Host "ПРИЧИНА: Старый драйвер WinDivert застрял в памяти Windows. Перезагрузи ПК и запусти снова." -ForegroundColor Yellow
    } else {
        Write-Host $errTxt -ForegroundColor Red
    }
    exit 1
}
