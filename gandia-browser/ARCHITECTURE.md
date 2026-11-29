# GANDIA BROWSER — Техническая архитектура и скелет реализации

Версия: 1.0  
Целевая платформа: .NET 8/9, Avalonia UI 11, Native AOT  
Целевые ОС: Windows, macOS, Android, iOS, FreeBSD  
Бюджет RAM (idle, 1 вкладка): 60–90 МБ

---

## 1. Архитектура Low-RAM и кроссплатформенная сборка (5 ОС)

### 1.1 Настройки сборки (Native AOT + PublishTrimmed + InvariantGlobalization)

Все десктопные проекты (`Gandia.Desktop`, `Gandia.FreeBSD`) собираются с Native AOT и Full Trim:

```xml
<PublishAot>true</PublishAot>
<PublishTrimmed>true</PublishTrimmed>
<TrimMode>full</TrimMode>
<InvariantGlobalization>true</InvariantGlobalization>
<EnableTrimAnalyzer>true</EnableTrimAnalyzer>
<SelfContained>true</SelfContained>
```
### 1.2 Настройка сборщика мусора (`runtimeconfig.template.json`)

```json
{
  "runtimeOptions": {
    "configProperties": {
      "System.GC.Server": false,
      "System.GC.Concurrent": true,
      "System.GC.HeapHardLimit": 90000000,
      "System.GC.HeapHardLimitPercent": 90,
      "System.GC.ConserveMemory": 9,
      "System.GC.LOHCompactionMode": 2,
      "System.GC.EnableLargePages": false
    }
  }
}
```

| Параметр | Значение | Обоснование |
|----------|----------|-------------|
### 1.4 Архитектура подключения WebView по платформам

| ОС | Движок | Интеграция | Нюансы компиляции .NET + Avalonia |
|----|--------|------------|-----------------------------------|
| **Windows** | WebView2 (Edge) | `Avalonia.WebView2` / COM P/Invoke | Требует `WebView2Loader.dll`, Native AOT совместим |
| **macOS** | WKWebView (WebKit) | `Avalonia.WebView` / MacCatalyst | Требует Xcode SDK, `net8.0-maccatalyst` TFM |
| **iOS** | WKWebView (WebKit) | `Avalonia.iOS` + `WKWebView` | App Store: только WebKit движок разрешён |
| **Android** | Android System WebView | `Avalonia.Android` + `WebView` | `minSdk 21+`, WebView обновляется через Google Play |
| **FreeBSD** | WebKitGTK (C/C++) | P/Invoke через `libwebkitgtk-4.0.so` | .NET 8 на FreeBSD (`freebsd-x64`), P/Invoke на `webkit_web_view_*` |

**FreeBSD нюансы:**
- .NET 8 на FreeBSD поддерживается через официальные бинарники или сборку из исходников (`freebsd-x64` RID).
- Avalonia на FreeBSD не имеет официального GTK бэкенда в стабильном канале — используется `Avalonia.Native` или отрисовка через `Skia` с нативным WebKitGTK виджетом, встраиваемым через `NativeWidgetHost`.
- P/Invoke сигнатуры WebKitGTK declaróны в `Gandia.Desktop/WebView/WebKitGtkProvider.cs`.
- Все HTTP-запросы WebKitGTK принудительно проксируются через `socks5://127.0.0.1:9050` через `webkit_web_view_set_proxy`.
| `System.GC.Server` | `false` | Workstation GC — меньше накладных расходов на один клиентский процесс |
| `System.GC.ConserveMemory` | `9` | Максимальная агрессивность освобождения памяти |
| `System.GC.HeapHardLimit` | 90 МБ | Жесткий лимит кучи — соответствует целевому бюджету RAM |
| `System.GC.LOHCompactionMode` | `2` | Уплотнение большого объекта кучи (LOB) при Gen2 |

### 1.3 Механизм заморозки/выгрузки неактивных вкладок (Tab Hibernation)

Реализовано в `Gandia.Core/Models/TabState.cs`:

---

## 2. Протокол «ИИ-Сито» и обнаружение NoAuth-узлов

### 2.1 Формат пакета протокола (System.Text.Json Source Generators)

Все пакеты декларированы в `Gandia.Core/Models/SievePacket.cs` с атрибутом `[JsonSerializable]`, что позволяет использовать **Source Generators** и исключает рефлексию при Native AOT.

**SievePacket (транспортный конверт):**

```json
{
  "ver": 1,
  "type": 1,              // 1=HttpRequest, 2=HttpResponse, 3=AiQuery, 4=AiResponse, 5=NodeAnnouncement, 6=KeepAlive, 7=Error
  "sid": "hex-session",   // сессия (публичный ключ клиента, hex)
  "nonce": "hex-nonce",   // случайный nonce
  "pow": "hashcash:1:20:20261129:gandia-sieve:node1:XXXX:counter",
  "ts": 1234567890,       // ticks UTC
  "payload": "base64..."  // зашифрованный содержимый payload
}
```

**SieveRequest (вложенный, в payload):**

```json
### 2.4 Пошаговый пайплайн очистки трафика

**Этап 1 — Локальный вход (Tor Client):**
- `TorNetworkHandler` настраивает `SocketsHttpHandler` с `ConnectCallback`, который устанавливает SOCKS5-соединение через `Socks5Stream` на `127.0.0.1:9050`.
- DNS резолвится строго на стороне прокси (SOCKS5 ATYPE=0x03 доменное имя) — нет локальных DNS-запросов, нет утечек.

**Этап 2 — Поиск NoAuth-узла:**
- `NoAuthNodeDiscovery.FindBestNodeAsync()` выбирает узел из пула, выполняет X25519 рукопожатие, генерирует PoW токен.

**Этап 3 — Просеивание («грязный песок» → «речной песок»):**
1. `AiSievePipeline.SieveAsync()` принимает `HttpRequestMessage`.
2. `HeadersNormalizer.NormalizeRequestHeaders()` удаляет векторы фингерпринтинга (User-Agent, Sec-CH-*, X-Forwarded-*, Referer, Origin и др.) и заменяет на усреднённые значения.
3. Тело запроса кодируется Base64Url, запрос сериализуется в `SievePacket` через Source Generators.
4. Payload шифруется `AesGcm` (эфемерный ключ из `EphemeralSession` — X25519 shared secret → SHA-256).
5. Пакет отправляется через Tor SOCKS5 на NoAuth-узел с фреймингом (4 байта длина + данные).
6. NoAuth-узел расшифровывает, отсекает трекеры, нормализует заголовки, релеит через чистую цепь релеев.
7. Ответ возвращается клиенту, расшифровывается, десериализуется в `HttpResponseMessage`.
8. `StreamAiAssistantAsync()` предоставляет тот же канал для ИИ-чата (сайдбар UI).
{
  "method": "GET",
  "scheme": "https",
  "host": "example.onion",
  "path": "/",
  "query": "?q=1",
  "headers": { "User-Agent": "...", "Accept": "..." },
  "body": "base64url..."
}
---

## 3. Структура решения (Solution Architecture)

```
gandia-browser/
├── Gandia.sln
├── Directory.Build.props
├── runtimeconfig.template.json
├── ARCHITECTURE.md
│
├── src/
---

## 4. Реализация ключевых модулей (C# код)

Все указанные ниже файлы находятся в репозитории и являются полноценной рабочей логикой (без `// TODO` в критических путях):

### 4.1 `TorNetworkHandler.cs` (`src/Gandia.Tor/TorNetworkHandler.cs`)
Наследует `HttpMessageHandler`, инкапсулирует `SocketsHttpHandler` с `ConnectCallback = ConnectThroughSocks5Async`. Каждое соединение проходит через `Socks5Stream.ConnectAsync` на `127.0.0.1:9050` с передачей имени хоста в SOCKS5 CONNECT (ATYPE=0x03) — DNS резолвится на стороне прокси. При сетевом сбое увеличивает счётчик ошибок; при >=3 сбоев выполняет `SignalNewNymAsync` (смена цепи Tor через порт 9051) и повтор. `NewIdentityAsync()` для ручной смены личности пользователем. `UseProxy = false` — прокси реализован собственно через `ConnectCallback`, чтобы гарантировать отсутствие локального DNS.

### 4.2 `NoAuthNodeDiscovery.cs` (`src/Gandia.AI.Sieve/NoAuthNodeDiscovery.cs`)
`FindBestNodeAsync()` перебирает bootstrap `.onion` узлы в случайном порядке, проверяет доступность через Tor, измеряет RTT, выполняет probe публичного ключа. `GeneratePowToken(nodeId)` — Hashcash с difficulty 20 бит. `ValidatePowToken()` — валидация со стороны узла (сложность, дата в окне, ресурс, хеш). Защита от спама без аккаунтов: каждый запрос требует уникальный PoW токен.

---

## 5. План пошагового тестирования и профилирования памяти

### 5.1 Инструменты замера памяти

| Инструмент | Платформа | Назначение |
|------------|-----------|------------|
| `dotnet-counters` | Windows/macOS/Linux/FreeBSD | Мониторинг GC (Gen 0/1/2, % time in GC, working set) в реальном времени |
| `dotnet-gcdump` | Все | Дамп кучи для анализа утечек (Visual Studio / PerfView) |
| `valgrind --tool=massif` | FreeBSD/Linux | Постраничный профилинг нативной памяти (WebKitGTK P/Invoke) |
| `heaptrack` | FreeBSD/Linux | Детальный трекинг аллокаций нативного кода |
| `Instruments` (Allocations/Leaks) | macOS/iOS | Проверка утечек нативного WebKit/WKWebView |

### 5.2 Тестовый сценарий (пошаговый)

**Шаг 1 — Базовый запуск (idle, 1 вкладка):**
```bash
dotnet publish src/Gandia.Desktop -c Release -r win-x64 --self-contained
dotnet-counters monitor --process-id <pid> System.Runtime
```
**Ожидаемый результат:** Working Set 60–90 МБ, Gen 0 collection < 1 раз/сек, geen Gen 2 в режиме ожидания.

**Шаг 2 — Проверка отсутствия DNS/IP утечек:**
tcpdump/Wireshark фильтр `not (host 127.0.0.1 and port 9050)`. Подтвердить: все пакеты уходят только на Tor SOCKS5 порт (9050) и через Tor релеи; нет прямых UDP/TCP DNS-запросов (порт 53) вне Tor.

**Шаг 3 — Нагрузка на конвейер «Сито»:**
Автоскрипт: 100 последовательных GET-запросов на разные `.onion` и clearnet сайты через `AiSievePipeline.SieveAsync`. Измерить: среднее время ответа, количество отсеянных трекеров, `% pure`, пул буферов (`ArrayPool<byte>.Shared` — не расти без ограничений).

**Шаг 4 — Tab Hibernation:**
Открыть 10 вкладок, оставить неактивными 5 минут. Проверить: RSS снижается, `TabState.IsFrozen = true`, скриншот отображается вместо WebView. Возврат к вкладке — восстановление < 2 сек.

**Шаг 5 — FreeBSD специфичное:**
```bash
valgrind --tool=massif --stacks=yes ./gandia-freebsd
# или
heaptrack ./gandia-freebsd
```
Проверка утечек нативной памяти WebKitGTK и корректности P/Invoke освобождения (`g_object_unref`).

### 5.3 Метрики приемлемости

| Метрика | Цель |
|---------|------|
| RAM idle (1 вкладка) | 60–90 МБ |
| RAM 5 вкладок (активные) | < 300 МБ |
| RAM после hibernation 5 неактивных | < 150 МБ |
| Gen 2 GC за 10 мин простоя | 0 |
| DNS утечки | 0 пакетов на порт 53 вне Tor |
| Время смены цепи (NEWNYM) | < 3 сек |
| PoW генерация (20 бит) | < 50 мс |

### 6. Сборка и запуск

```bash
# Desktop (Windows, Native AOT)
dotnet publish src/Gandia.Desktop -c Release -r win-x64 --self-contained

# Desktop (macOS)
dotnet publish src/Gandia.Desktop -c Release -r osx-arm64 --self-contained

# FreeBSD
dotnet publish src/Gandia.FreeBSD -c Release -r freebsd-x64 --self-contained

# Android
dotnet publish src/Gandia.Android -c Release -f net8.0-android

# iOS
dotnet publish src/Gandia.iOS -c Release -f net8.0-ios

# Тесты
dotnet test tests/Gandia.Tests -c Release

# Бенчмарки пула буферов
dotnet run --project tests/Gandia.PerformanceTests -c Release
```

**Требования к среде сборки:** .NET 8 SDK (или 9), Avalonia 11 workload, для macOS/iOS — Xcode, для Android — Android SDK, для FreeBSD — `libwebkitgtk-4.0` dev пакеты.
### 4.3 `AiSievePipeline.cs` (`src/Gandia.AI.Sieve/AiSievePipeline.cs`)
`SieveAsync(HttpRequestMessage, ct)` — полный конвейер: нормализация заголовков через `HeadersNormalizer`, сериализация в `SievePacket`, шифрование `AesGcm` (ключ из `EphemeralSession.DeriveSymmetricKey`), отправка через `Socks5Stream` на NoAuth-узел, приём ответа, дешифровка, сборка `HttpResponseMessage`. `StreamAiAssistantAsync(prompt, contextUrl, mode, ct)` — `IAsyncEnumerable<string>` для стриминга ответов ИИ-чата в UI сайдбар. Использует `ArrayPool<byte>` (через `PooledBuffer`), `Span<byte>`, `ValueTask`, `ReadOnlyMemory<byte>`, `BinaryPrimitives` для фрейминга.

### 4.4 `MainView.axaml` + `MainViewModel.cs` (`src/Gandia.UI/`)
**MainView.axaml:** тёмная тема (FluentTheme Dark), панель навигации (кнопки назад/вперед/обновить, адресная строка, кнопка «Новая личность»), строка телеметрии «Сито» (Tor status, текущий узел, отсеяно трекеров, чистота %, аптайм), основная область контента, индикатор загрузки, выдвижная панель ИИ-ассистента со списком сообщений и полем ввода.
**MainViewModel:** координация навигации (`NavigateAsync` пропускает запрос через `AiSievePipeline.SieveAsync`), `NewIdentityAsync` (смена цепи Tor), `ToggleAiSidebar`, таймер обновления телеметрии раз в секунду.
**SieveTelemetryViewModel:** `ObservableObject` со свойствами `TorConnected`, `TorStatus`, `CurrentNode`, `TrackersBlocked`, `RequestsSieved`, `PurityPercent`, `BytesIn`, `BytesOut`, `Uptime`.
**AiAssistantViewModel:** `SendAsync` стримит чанки ответа от `StreamAiAssistantAsync`, добавляет сообщения в `ObservableCollection<ChatMessage>`.
│   ├── Gandia.Core/                        # Ядро: модели, сериализация, криптография, память
│   │   ├── Models/ (SievePacket, TelemetrySnapshot, NoAuthNodeInfo, TabState)
│   │   ├── Crypto/ (ProofOfWork, EphemeralSession)
│   │   ├── Memory/ (PooledBuffer)
│   │   └── Network/ (ISieveNode)
│   ├── Gandia.Tor/                         # Tor (SOCKS5, цепи, прокси)
│   │   ├── TorNetworkHandler.cs
│   │   ├── Socks5Stream.cs
│   │   └── CircuitManager.cs
│   ├── Gandia.AI.Sieve/                    # Клиент «ИИ-Сито»
│   │   ├── AiSievePipeline.cs
│   │   ├── NoAuthNodeDiscovery.cs
│   │   └── HeadersNormalizer.cs
│   ├── Gandia.UI/                          # Avalonia UI (MVVM)
│   │   ├── Views/ (MainView.axaml, MainView.axaml.cs)
│   │   └── ViewModels/ (MainViewModel, SieveTelemetryViewModel, AiAssistantViewModel)
│   ├── Gandia.Desktop/                     # Десктоп (Win/macOS/FreeBSD host)
│   │   ├── Program.cs, App.axaml*
│   │   └── WebView/ (IWebViewFactory, DesktopWebViewProvider, WebView2Provider, WkWebViewProvider, WebKitGtkProvider)
│   ├── Gandia.Android/                     # Android
│   ├── Gandia.iOS/                         # iOS
│   └── Gandia.FreeBSD/                     # FreeBSD (AOT desktop)
│
└── tests/
    ├── Gandia.Tests/                       # xUnit (ProofOfWork, SievePacket serialization)
    └── Gandia.PerformanceTests/            # BenchmarkDotNet (PooledBuffer)
```
```

**SieveResponse (ответ от узла):**

```json
{
  "status": 200,
  "reason": "OK",
  "headers": { "content-type": "text/html" },
  "body": "base64url...",
  "trackers_blocked": 14,
  "purity_percent": 98.5
}
```

### 2.2 Алгоритм поиска живых NoAuth-узлов без центрального сервера

Реализовано в `Gandia.AI.Sieve/NoAuthNodeDiscovery.cs`:

1. **Bootstrap-пул:** жестко заданный список `.onion`-адресов候補-узлов (`BootstrapOnions`), распространяемый с браузером.
2. **Децентрализованное обнаружение:** клиент перебирает кандидатов в случайном порядке (перемешивание через `RandomNumberGenerator`), подключается через Tor SOCKS5, измеряет задержку (RTT).
3. **Проверка здоровья:** TCP-подключение к `onion:port` с таймаутом 5 сек; узел считается живым, если responded и передал открытый ключ.
4. **Выбор лучшего:** первый узел с минимальной задержкой становится `CurrentNode`.

### 2.3 Защита от спама/DDoS без аккаунтов — Proof-of-Work (Hashcash)

Реализовано в `Gandia.Core/Crypto/ProofOfWork.cs`:

- Клиент генерирует токен: `Hashcash:1:20:YYYYMMDD:gandia-sieve:nodeId:random:counter`
- SHA-256 от всей строки должен иметь не менее **20 ведущих нулевых битов** (`DifficultyBits = 20`).
- Узел проверяет токен при каждом рукопожатии: сложность, дата (в окне ± validityWindow), ресурс, расширение, хеш.
- Нет аккаунтов, нет API-ключей, нет идентификатора пользователя — только эфемерный сеанс и PoW.
- `TabState` хранит `ScreenshotJpeg` (сжатый скриншот веб-страницы), `Url`, `Title`, `LastAccessed`, `IsFrozen`, `MemoryEstimatedBytes`.
- Фоновый монитор (в `MainViewModel`) каждую секунду проверяет `IdleTime` вкладок.
- Вкладки без активности > N минут переводятся в `IsFrozen = true`: WebView выгружается из памяти, DOM-состояние сериализуется в сжатый буфер (ArrayPool), на экране показывается скриншот.
- При возврате пользователя — восстановление из буфера или перезагрузка URL через конвейер «Сито».

Мобильные проекты (`Gandia.Android`, `Gandia.iOS`) используют `TrimMode=full` и агрессивное линкование (`AndroidLinkMode=Full`, `MtouchLink=Full`).