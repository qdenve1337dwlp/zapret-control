$ErrorActionPreference = 'Continue'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$w = 'C:\Program Files\Cloudflare\Cloudflare WARP\warp-cli.exe'

$instScript = Join-Path $here 'install.ps1'
if (-not (Test-Path $instScript) -and (Test-Path 'C:\zaprett\scripts\install.ps1')) { $instScript = 'C:\zaprett\scripts\install.ps1' }
Write-Host "[1/5] Настраиваю и запускаю zapret..." -ForegroundColor Cyan
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $instScript

if (-not (Test-Path $w)) {
    $localMsi = Join-Path $here 'Cloudflare_WARP.msi'
    if (Test-Path $localMsi) {
        Write-Host "[2/5] Устанавливаю Cloudflare WARP офлайн из Cloudflare_WARP.msi (15-30 сек)..." -ForegroundColor Cyan
        $asciiMsi = 'C:\Windows\Temp\Cloudflare_WARP_setup.msi'
        Copy-Item -LiteralPath $localMsi -Destination $asciiMsi -Force
        Start-Process -FilePath 'msiexec.exe' -ArgumentList "/i `"$asciiMsi`" /qn /norestart" -Wait
        Remove-Item $asciiMsi -Force -ErrorAction SilentlyContinue
        Start-Sleep -Seconds 3
    } else {
        Write-Host "[2/5] Файл Cloudflare_WARP.msi не найден! Распакуй архив полностью в папку." -ForegroundColor Red
        exit 1
    }
} else {
    Write-Host "[2/5] Cloudflare WARP уже установлен." -ForegroundColor Cyan
}

if (-not (Test-Path $w)) {
    Write-Host "ОШИБКА: Не удалось установить Cloudflare WARP." -ForegroundColor Red
    exit 1
}

Write-Host "[3/5] Запускаю службу CloudflareWARP..." -ForegroundColor Cyan
Set-Service CloudflareWARP -StartupType Automatic -ErrorAction SilentlyContinue
Start-Service CloudflareWARP -ErrorAction SilentlyContinue

$ready = $false
for ($i = 0; $i -lt 25; $i++) {
    $stOut = (& $w --accept-tos status 2>&1) | Out-String
    if ($stOut -notmatch 'Unable to connect|os error 2') { $ready = $true; break }
    Start-Sleep -Seconds 1
}
if (-not $ready) {
    Write-Host "ОШИБКА: Служба CloudflareWARP не ответила за 25 секунд. Перезагрузи ПК и запусти снова." -ForegroundColor Red
    exit 1
}

& $w --accept-tos disconnect >$null 2>&1
$regOut = (& $w --accept-tos registration show 2>&1) | Out-String
if ($regOut -notmatch 'Account type:') {
    Write-Host "[4/5] Регистрирую WARP через резервный шлюз 162.159.197.3..." -ForegroundColor Cyan
    New-Item -ItemType Directory -Path 'C:\ProgramData\Cloudflare' -Force | Out-Null
    "<dict>`r`n  <key>override_api_endpoint</key>`r`n  <string>162.159.197.3</string>`r`n</dict>" | Set-Content 'C:\ProgramData\Cloudflare\mdm.xml' -Encoding UTF8
    Restart-Service CloudflareWARP -Force -ErrorAction SilentlyContinue
    for ($i = 0; $i -lt 20; $i++) {
        $stOut = (& $w --accept-tos status 2>&1) | Out-String
        if ($stOut -notmatch 'Unable to connect|os error 2') { break }
        Start-Sleep -Seconds 1
    }
    for ($r = 0; $r -lt 2; $r++) {
        & $w --accept-tos registration new >$null 2>&1
        Start-Sleep -Seconds 2
        $regCheck = (& $w --accept-tos registration show 2>&1) | Out-String
        if ($regCheck -match 'Account type:') {
            Write-Host "Регистрация WARP успешно получена!" -ForegroundColor Green
            break
        }
    }
    Remove-Item 'C:\ProgramData\Cloudflare\mdm.xml' -Force -ErrorAction SilentlyContinue
    & $w --accept-tos mdm refresh >$null 2>&1
    Start-Sleep -Seconds 1
} else {
    Write-Host "[4/5] Регистрация WARP уже активна." -ForegroundColor Cyan
}

Write-Host "[5/5] Настраиваю выборочный туннель только для 2 подсетей Discord..." -ForegroundColor Cyan
& $w --accept-tos mode tunnel_only >$null 2>&1
& $w --accept-tos tunnel host reset >$null 2>&1
& $w --accept-tos tunnel ip reset >$null 2>&1

$cidrs = @(
    '0.0.0.0/3','48.0.0.0/4','40.0.0.0/5','36.0.0.0/6','32.0.0.0/7',
    '34.0.0.0/9','34.192.0.0/10','34.160.0.0/11','34.128.0.0/12','34.144.0.0/13','34.152.0.0/14','34.156.0.0/15','34.159.0.0/16','34.158.0.0/17','34.158.128.0/18','34.158.192.0/19','34.158.224.0/20','34.158.240.0/21','34.158.248.0/22','34.158.252.0/23','34.158.254.0/24',
    '35.0.0.0/9',
    '35.128.0.0/11','35.160.0.0/12','35.176.0.0/13','35.188.0.0/14','35.184.0.0/15','35.187.0.0/16','35.186.0.0/17','35.186.128.0/18','35.186.192.0/19','35.186.240.0/20','35.186.232.0/21','35.186.228.0/22','35.186.226.0/23','35.186.225.0/24',
    '35.224.0.0/11','35.192.0.0/12','35.220.0.0/14','35.218.0.0/15','35.208.0.0/14','35.212.0.0/15',
    '80.0.0.0/5','92.0.0.0/6','88.0.0.0/7','90.0.0.0/8','91.128.0.0/9','91.0.0.0/10','91.64.0.0/11','91.112.0.0/12','91.96.0.0/13','91.106.0.0/15','91.104.0.0/16','91.105.0.0/17','91.105.128.0/18','91.105.224.0/19','91.105.208.0/20','91.105.200.0/21','91.105.196.0/22','91.105.194.0/23','91.110.0.0/15','91.109.0.0/16','91.108.128.0/17','91.108.64.0/18','91.108.32.0/20','91.108.48.0/21','91.108.60.0/22','91.108.24.0/21','91.108.0.0/22',
    '72.0.0.0/5','68.0.0.0/6','64.0.0.0/7','67.0.0.0/8','66.128.0.0/9','66.64.0.0/10','66.32.0.0/11','66.0.0.0/12','66.24.0.0/13','66.16.0.0/14','66.20.0.0/15','66.23.0.0/16','66.22.0.0/17','66.22.128.0/18',
    '112.0.0.0/4','96.0.0.0/5','108.0.0.0/6','106.0.0.0/7','105.0.0.0/8',
    '104.128.0.0/9','104.64.0.0/10','104.32.0.0/11','104.0.0.0/12','104.16.0.0/13','104.24.0.0/14','104.30.0.0/15','104.28.0.0/16',
    '192.0.0.0/2',
    '128.0.0.0/4','152.0.0.0/5','144.0.0.0/6','148.0.0.0/8','149.0.0.0/9','149.192.0.0/10','149.160.0.0/11','149.128.0.0/12','149.144.0.0/13','149.156.0.0/14','149.152.0.0/15','149.155.0.0/16','149.154.0.0/17','149.154.192.0/18','149.154.128.0/19','149.154.176.0/20','150.0.0.0/8','151.128.0.0/9','151.0.0.0/10','151.64.0.0/11','151.112.0.0/12','151.104.0.0/13','151.96.0.0/14','151.102.0.0/15','151.100.0.0/16','151.101.224.0/19','151.101.208.0/20','151.101.200.0/21','151.101.196.0/22','151.101.192.0/23','151.101.194.0/24','151.101.195.128/25','151.101.195.64/26','151.101.195.0/27','151.101.195.48/28','151.101.195.32/29','151.101.195.44/30','151.101.195.40/31','151.101.195.43/32','151.101.160.0/19','151.101.144.0/20','151.101.136.0/21','151.101.132.0/22','151.101.128.0/23','151.101.130.0/24','151.101.131.128/25','151.101.131.64/26','151.101.131.0/27','151.101.131.48/28','151.101.131.32/29','151.101.131.44/30','151.101.131.40/31','151.101.131.43/32','151.101.96.0/19','151.101.80.0/20','151.101.72.0/21','151.101.68.0/22','151.101.64.0/23','151.101.66.0/24','151.101.67.128/25','151.101.67.64/26','151.101.67.0/27','151.101.67.48/28','151.101.67.32/29','151.101.67.44/30','151.101.67.40/31','151.101.67.43/32','151.101.32.0/19','151.101.16.0/20','151.101.8.0/21','151.101.4.0/22','151.101.0.0/23','151.101.2.0/24','151.101.3.128/25','151.101.3.64/26','151.101.3.0/27','151.101.3.48/28','151.101.3.32/29','151.101.3.44/30','151.101.3.40/31','151.101.3.43/32',
    '176.0.0.0/5','188.0.0.0/6','186.0.0.0/7','184.0.0.0/8','185.128.0.0/9','185.0.0.0/10','185.96.0.0/11','185.80.0.0/12','185.64.0.0/13','185.72.0.0/14','185.78.0.0/15','185.77.0.0/16','185.76.0.0/17','185.76.192.0/18','185.76.160.0/19','185.76.128.0/20','185.76.152.0/21','185.76.144.0/22','185.76.148.0/23','185.76.150.0/24','168.0.0.0/5','164.0.0.0/6','160.0.0.0/7','163.0.0.0/8',
    '162.0.0.0/9','162.192.0.0/10','162.160.0.0/11','162.128.0.0/12','162.144.0.0/13','162.152.0.0/14','162.156.0.0/15','162.158.0.0/16',
    '162.159.0.0/17','162.159.192.0/18','162.159.160.0/19','162.159.144.0/20',
    '::/1','8000::/1'
)
foreach ($c in $cidrs) { & $w --accept-tos tunnel ip add-range $c >$null 2>&1 }

Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters' -Name 'DisabledComponents' -Type DWord -Value 0xFF -ErrorAction SilentlyContinue
Get-NetAdapterBinding -ComponentID ms_tcpip6 -ErrorAction SilentlyContinue | ForEach-Object { Disable-NetAdapterBinding -Name $_.Name -ComponentID ms_tcpip6 -ErrorAction SilentlyContinue }
$realV6 = & curl.exe -s -6 -m 2 https://ipv6.icanhazip.com 2>$null
if (-not $realV6) {
    $v6Block = @(
        '2000::/16','2001:1::/48','2001:2::/47','2001:4::/46','2001:8::/45',
        '2001:10::/44','2001:20::/43','2001:40::/42','2001:80::/41','2001:100::/40',
        '2001:200::/39','2001:400::/38','2001:800::/37','2001:1000::/36','2001:2000::/35',
        '2001:4000::/34','2001:8000::/33','2002::/15','2004::/14','2008::/13',
        '2010::/12','2020::/11','2040::/10','2080::/9','2100::/8','2200::/7',
        '2400::/6','2800::/5','3000::/4'
    )
    Remove-NetFirewallRule -Name 'Block-Broken-IPv6' -ErrorAction SilentlyContinue 2>$null
    New-NetFirewallRule -Name 'Block-Broken-IPv6' -DisplayName 'Block Broken Global IPv6 (ISP is IPv4-only)' -Direction Outbound -Action Block -RemoteAddress $v6Block -Profile Any | Out-Null
}

& $w --accept-tos connect >$null 2>&1
$connected = $false
for ($i = 0; $i -lt 15; $i++) {
    $st = (& $w --accept-tos status 2>&1) | Out-String
    if ($st -match 'Status update:\s*Connected') { $connected = $true; break }
    Start-Sleep -Seconds 1
}

if ($connected) {
    Disable-NetAdapterBinding -Name 'CloudflareWARP' -ComponentID ms_tcpip6 -ErrorAction SilentlyContinue
    Clear-DnsClientCache -ErrorAction SilentlyContinue
    Write-Host ""
    Write-Host "ГОТОВО! Туннель подключён (Connected)!" -ForegroundColor Green
    Write-Host "Звонки, стрим экрана и картинки в Discord работают, а Steam, Radmin VPN, игры и сайты идут напрямую." -ForegroundColor Green
    Write-Host "Полностью перезапусти Discord (через трей -> Quit Discord)." -ForegroundColor Yellow
} else {
    Write-Host "Статус WARP:" -ForegroundColor Yellow
    & $w --accept-tos status
}