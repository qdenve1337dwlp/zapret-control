$ErrorActionPreference = 'Stop'

$adapters = Get-NetAdapter | Where-Object { $_.Status -eq 'Up' -and $_.Name -notmatch 'Radmin|Loopback' }
$eth = $adapters | Where-Object { $_.Name -eq 'Ethernet' } | Select-Object -First 1
if (-not $eth) { $eth = $adapters | Select-Object -First 1 }

if (-not $eth) {
    Write-Host "ОШИБКА: Не найден активный сетевой адаптер!" -ForegroundColor Red
    exit 1
}

$curDns = (Get-DnsClientServerAddress -InterfaceIndex $eth.ifIndex -AddressFamily IPv4 -ErrorAction SilentlyContinue).ServerAddresses -join ', '
Write-Host "=====================================================" -ForegroundColor Cyan
Write-Host "   AI DNS ДЛЯ НЕЙРОСЕТЕЙ (Адаптер: $($eth.Name))" -ForegroundColor Cyan
Write-Host "=====================================================" -ForegroundColor Cyan
Write-Host "Текущий DNS: $curDns" -ForegroundColor Green
Write-Host ""
Write-Host "  [1] Включить Comss.one AI DNS (45.8.146.108, 91.107.124.176)" -ForegroundColor Yellow
Write-Host "      ChatGPT, Gemini, Copilot, Spotify + блокировка рекламы" -ForegroundColor Gray
Write-Host "  [2] Включить Malw.link AI DNS (164.5.224.81, 179.254.166.171)" -ForegroundColor Yellow
Write-Host "      Альтернативный AI DNS для нейросетей" -ForegroundColor Gray
Write-Host "  [3] Вернуть обычный Google DNS (8.8.8.8, 8.8.4.4)" -ForegroundColor Yellow
Write-Host "  [4] Сбросить DNS на автоматический (DHCP от роутера)" -ForegroundColor Yellow
Write-Host ""
Write-Host "  [0] Отмена" -ForegroundColor DarkGray
Write-Host ""

$ch = Read-Host "Выберите вариант (0-4)"
switch ($ch) {
    '1' {
        Set-DnsClientServerAddress -InterfaceIndex $eth.ifIndex -ServerAddresses @('45.8.146.108','91.107.124.176')
        Clear-DnsClientCache -ErrorAction SilentlyContinue
        Write-Host "ГОТОВО: Включён Comss.one AI DNS!" -ForegroundColor Green
        Write-Host "Если в Chrome включён 'Безопасный DNS', укажите там: https://dns.comss.one/dns-query" -ForegroundColor Cyan
    }
    '2' {
        Set-DnsClientServerAddress -InterfaceIndex $eth.ifIndex -ServerAddresses @('164.5.224.81','179.254.166.171')
        Clear-DnsClientCache -ErrorAction SilentlyContinue
        Write-Host "ГОТОВО: Включён Malw.link AI DNS!" -ForegroundColor Green
        Write-Host "Если в Chrome включён 'Безопасный DNS', укажите там: https://dns.malw.link/dns-query" -ForegroundColor Cyan
    }
    '3' {
        Set-DnsClientServerAddress -InterfaceIndex $eth.ifIndex -ServerAddresses @('8.8.8.8','8.8.4.4')
        Clear-DnsClientCache -ErrorAction SilentlyContinue
        Write-Host "ГОТОВО: Возвращён Google DNS (8.8.8.8, 8.8.4.4)." -ForegroundColor Green
    }
    '4' {
        Set-DnsClientServerAddress -InterfaceIndex $eth.ifIndex -ResetServerAddresses
        Clear-DnsClientCache -ErrorAction SilentlyContinue
        Write-Host "ГОТОВО: DNS сброшен на автоматический (DHCP)." -ForegroundColor Green
    }
    default {
        Write-Host "Отменено." -ForegroundColor Gray
    }
}
