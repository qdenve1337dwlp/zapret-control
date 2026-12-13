ВАЖНО: СНАЧАЛА РАСПАКУЙ ВЕСЬ АРХИВ В ОТДЕЛЬНУЮ ПАПКУ (например, C:\zapret), НЕ ЗАПУСКАЙ ИЗ АРХИВА!

================================================================================
=== РУССКИЙ (RU) ===
================================================================================

Быстрый старт:
1. Запусти «1-INSTALL-ZAPRET.bat»
   Установит службу zapret с автозапуском Windows (YouTube, Discord, сайты).
2. Запусти «2-DISCORD-VOICE-FIX.bat» (если нужен голос/стрим в Discord, Telegram и Spotify)
   Поставит встроенный Cloudflare WARP в выборочном режиме (TunnelOnly) ТОЛЬКО для
   подсетей Discord, Telegram и Spotify. Игры (CS2, Fortnite), Steam и сайты идут
   напрямую без роста пинга.
3. Открой «ZapretPanel.exe»
   Красивая панель управления в трее (интерфейс на английском, при наведении
   курсора на любой элемент есть русская подсказка):
   - Services & Network: включение/выключение Zapret, WARP и отключение IPv6.
   - Bypass Strategy: выбор стратегии (strategies\general*.bat) и автоподбор
     по реальной загрузке YouTube, видеопотока, Speedtest и Discord.
   - AI DNS Relay: переключение и автоподбор DNS (Comss.one / Malw.link / Google)
     для работы нейросетей и сервисов с геоблоком (ChatGPT, Gemini и др.).
   - Lists / Folder / Refresh: быстрый доступ к списку доменов и папке.

Консольные скрипты (если удобнее без панели):
- 4-SWITCH-STRATEGY.bat    — переключить стратегию вручную
- 5-AUTO-PICK-STRATEGY.bat — автоподбор лучшей стратегии
- 6-AI-DNS.bat             — переключить AI DNS
- 3-UNINSTALL.bat          — удалить службу zapret и сбросить настройки

Совет для браузера (Chrome / Edge):
Включи «Безопасный DNS» в настройках браузера и укажи:
https://dns.comss.one/dns-query  (или https://dns.google/dns-query).

================================================================================
=== ENGLISH (EN) ===
================================================================================

IMPORTANT: EXTRACT THE ENTIRE ARCHIVE INTO A SEPARATE FOLDER (e.g. C:\zapret)
BEFORE RUNNING ANYTHING!

Quick Start:
1. Run "1-INSTALL-ZAPRET.bat"
   Installs and starts the zapret Windows service with autostart.
2. Run "2-DISCORD-VOICE-FIX.bat" (for Discord Voice/RTC, Telegram & Spotify)
   Silently installs the bundled Cloudflare WARP in TunnelOnly split-tunnel mode
   for Discord, Telegram, and Spotify subnets only. Games (CS2, Fortnite), Steam,
   and regular websites stay on direct Ethernet with zero added ping.
3. Launch "ZapretPanel.exe"
   Lightweight control panel (minimizes to system tray):
   - Services & Network: toggle Zapret, WARP, and disable system IPv6.
   - Bypass Strategy: switch between 5 strategies (strategies\general*.bat) or
     run Auto-Pick (tests YouTube UI, real video playback, Speedtest, Discord).
   - AI DNS Relay: switch or Auto-Pick AI DNS (Comss.one / Malw.link / Google)
     for geo-restricted AI services.
   - Lists / Folder / Refresh: quick access to user domain list and folder.

CLI Launchers:
- 4-SWITCH-STRATEGY.bat    — switch strategy manually
- 5-AUTO-PICK-STRATEGY.bat — auto-pick fastest working strategy
- 6-AI-DNS.bat             — switch AI DNS provider
- 3-UNINSTALL.bat          — remove zapret service and reset rules
