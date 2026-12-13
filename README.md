# ⚡ Zapret Control

> 🛡️ Готовая сборка на базе **zapret2 (`winws2`)** + выборочного **Cloudflare WARP (`TunnelOnly`)** с нативной панелью управления **ZapretPanel.exe**, автоподбором стратегий и AI DNS.

<p align="center">
  <img src="preview.png" alt="Zapret Control Panel" width="460" />
</p>

---

## ✨ Возможности

- 🖥️ **ZapretPanel.exe** — лёгкая панель управления в системном трее (~55 КБ, без сторонних зависимостей), с плавными анимациями, падающим снегом (`❄️`) и русскими подсказками (`?`) при наведении.
- ⚡ **5 стратегий обхода** (`strategies/general*.bat`) + **умный автоподбор (`Auto-Pick`)** прямо внутри окна с блюр-оверлеем — проверяет реальную загрузку интерфейса YouTube, видеопоток, Speedtest и Discord.
- 🌐 **Выборочный Cloudflare WARP (`TunnelOnly`)** — включает туннель **только** для подсетей **Discord (голос/стрим)**, **Telegram** и **Spotify**.
- 🎮 **Нулевой рост пинга в играх** — **CS2**, **Fortnite**, **Steam** и обычные сайты идут напрямую через `Ethernet`.
- 🤖 **AI DNS Relay** — переключение и автоподбор DNS (`Comss.one`, `Malw.link`, `Google DNS`, `DHCP`) для нейросетей и сервисов с геоблоком (ChatGPT, Gemini и др.).
- 🔧 **Автоматический фикс IPv6** — отключает нестабильный IPv6 на адаптерах Windows, убирая зависания сайтов и Discord.

---

## 🚀 Быстрый старт (RU)

1. 📦 Скачайте и распакуйте архив из [**Releases**](https://github.com/qdenve1337dwlp/zapret-control/releases) в отдельную папку (например, `C:\zapret`).
2. 🛡️ Запустите **`1-INSTALL-ZAPRET.bat`** — установит и запустит службу `zapret` с автозапуском Windows.
3. 🎧 Запустите **`2-DISCORD-VOICE-FIX.bat`** — поставит встроенный `Cloudflare WARP` в выборочном режиме `TunnelOnly` для Discord, Telegram и Spotify.
4. ✨ Откройте **`ZapretPanel.exe`** для удобного управления из трея.

> 💡 **Совет для Chrome / Edge:** включите в настройках браузера **«Безопасный DNS»** и укажите `https://dns.comss.one/dns-query` (или `https://dns.google/dns-query`).

---

## 🌍 Quick Start (EN)

1. 📦 Download & extract the archive from [**Releases**](https://github.com/qdenve1337dwlp/zapret-control/releases) into a dedicated folder (e.g. `C:\zapret`).
2. 🛡️ Run **`1-INSTALL-ZAPRET.bat`** to install and start the `zapret` Windows service.
3. 🎧 Run **`2-DISCORD-VOICE-FIX.bat`** for selective `TunnelOnly` WARP routing (Discord Voice/RTC, Telegram & Spotify only — games stay on direct `Ethernet`).
4. ✨ Launch **`ZapretPanel.exe`** to manage services, strategies, and AI DNS from the system tray.
