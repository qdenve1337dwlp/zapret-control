# Zapret Control

Готовая сборка на базе **zapret2 (`winws2`)** + выборочного **Cloudflare WARP (`TunnelOnly`)** с нативной панелью управления **ZapretPanel.exe** и автоподбором стратегий.

## Возможности
- **ZapretPanel.exe** — лёгкая панель управления в системном трее (без сторонних зависимостей, ~55 КБ) с плавными анимациями, подсказками (`?`) на русском, переключателем служб, стратегий и AI DNS.
- **5 стратегий обхода** (`strategies/general*.bat`) + **автоподбор** (`5-AUTO-PICK-STRATEGY.bat` / `Auto-Pick` в GUI) по реальной загрузке интерфейса YouTube, видеопотока, Speedtest и Discord.
- **Выборочный Cloudflare WARP (`TunnelOnly`)** (`2-DISCORD-VOICE-FIX.bat`) — пускает через WARP **только** подсети Discord (голос/стрим), Telegram и Spotify. Игры (CS2, Fortnite и др.), Steam и обычные сайты идут напрямую без роста пинга.
- **AI DNS Relay** (`6-AI-DNS.bat` / блок `AI DNS RELAY` в GUI) — быстрое переключение и автоподбор `Comss.one`, `Malw.link`, `Google DNS` и `DHCP`.

## Быстрый старт (RU)
1. Скачайте и распакуйте сборку в отдельную папку (например, `C:\zapret`).
2. Запустите `1-INSTALL-ZAPRET.bat` для установки службы `zapret`.
3. Запустите `2-DISCORD-VOICE-FIX.bat` (если нужен голос/стрим в Discord, Telegram и Spotify).
4. Запустите `ZapretPanel.exe` для удобного управления из трея.

## Quick Start (EN)
1. Extract the release into a dedicated folder (e.g. `C:\zapret`).
2. Run `1-INSTALL-ZAPRET.bat` to install and start the `zapret` Windows service.
3. Run `2-DISCORD-VOICE-FIX.bat` for selective `TunnelOnly` WARP (Discord Voice/RTC, Telegram, Spotify).
4. Launch `ZapretPanel.exe` to manage services, strategies, and AI DNS from the system tray.
