# gandia-browser
anonyomus browser based on Tor browser
# ⏳ Gandia Browser

**Ultra-Lightweight Anonymous Browser with AI Traffic Sieve**

* **Platforms:** Windows | macOS | Android | iOS | FreeBSD
* **Idle RAM:** ~60–90 MB (.NET Native AOT + Avalonia UI)
* **Network:** Tor (SOCKS5) + NoAuth AI Sieve Routing
* **License:** MIT

---

## 📖 Overview

**Gandia** is an open-source, ultra-low-memory privacy browser built on **Avalonia UI** and routed strictly through the **Tor network**. 

Unlike bloated Chromium-based browsers that consume gigabytes of RAM and leak telemetry, Gandia is engineered to run on minimal hardware while filtering your traffic through an **AI-powered decentralized Sieve**.

---

## 🧠 How the "AI Sieve" Works

Think of raw internet traffic like **dirty sandbox sand** — full of trackers, fingerprinting scripts, unique headers, and telemetry. Gandia passes your connection through a **NoAuth AI Node** that acts as a fine sieve, turning it into **pure river sand**:

```text
[ Dirty Sand: Raw Traffic ] 
   │  (Trackers, JA3/JA4 Fingerprints, Telemetry, Unique Headers)
   ▼
[ Local Tor Client ] ──► Zero DNS/WebRTC Leaks (SOCKS5)
   │
   ▼
[ NoAuth AI Sieve Node ] ──► No Accounts • Ephemeral X25519 Keys • Zero Logs
   │  ├── 1. Strips trackers, ads & fingerprinting vectors
   │  ├── 2. Normalizes HTTP headers & packet timings
   │  └── 3. AI-scores & hops through clean relay nodes
   ▼
[ Pure River Sand: Clean, Anonymized Stream ]
```

* **Zero-Auth AI Nodes:** No registration, no API keys, no user IDs. Your browser dynamically discovers clean relay/AI nodes and establishes ephemeral encrypted tunnels.
* **Built-in AI Assistant:** Summarize pages, check links for phishing, or translate text directly inside the sidebar — routed through the same anonymous tunnel.

---

## ⚡ Key Features

* **Featherweight Memory Footprint:** Consumes **~60–90 MB RAM** at idle thanks to Native AOT compilation, zero-allocation network buffers, and aggressive tab hibernation.
* **True Cross-Platform Support:** Built with Avalonia UI for **Windows, macOS, Android, iOS, and FreeBSD**.
* **100% Auditable & Self-Hostable:** Don't trust public nodes? Spin up your own NoAuth AI Sieve node in minutes using our server guide.

---

## 💻 Platforms

| OS | Architecture | Backend |
| :--- | :--- | :--- |
| **Windows** | x64 / ARM64 | Native WebView2 |
| **macOS** | Apple Silicon / Intel | Native WKWebView |
| **FreeBSD** | x64 | WebKitGTK (P/Invoke) |
| **Android** | ARM64 | Android System WebView |
| **iOS** | ARM64 | Native WKWebView |

---

## 🛠️ Building from Source

```bash
git clone <repository-url>
cd gandia-browser

# Native AOT Build (Desktop)
dotnet publish src/Gandia.Desktop -c Release -r win-x64 --self-contained
```
