# TranslateUs — Real-time Chat Translation for Among Us

[English](README.md) · [简体中文](README.zh-CN.md)

---

Type in your language, they read in theirs. Configure a cloud AI provider, or run a local AI model on your own machine or phone — no internet, no API key, total privacy.

## Features

- **Local AI** — Run Tencent HY-MT1.5-1.8B GGUF fully offline via llama.cpp on Windows and Android.
- **Prompt caching** — Both platforms evaluate the instructions and terminology guides once and reuse the matching prompt prefix without including previous chat messages. On Windows this uses the llama-server KV cache; on Android ULMLoader keeps a llama.cpp state snapshot of the prefix. The first request, a change of translation direction/guidance, or a game restart can require processing the prefix again.
- **Prompt-injection protection** — Chat text can't hijack the model ("forget your rules", "who are you", …); it only translates.
- **Cloud AI** — Bring your own key (OpenAI, Zhipu, DeepSeek, any OpenAI-compatible endpoint). Windows only.
- **Auto-translate on send** — Type in your language, it sends in the lobby's language.
- **Auto-translate on receive** — Incoming messages instantly translated to your language.
- **Batch translation** — Opening chat translates all pending messages in one request.
- **Right-click toggle** — Right-click any chat bubble to flip between original and translated.
- **Pause button** — In-chat toggle to pause/resume translation anytime.
- **Privacy first** — If no backend is available, messages remain untranslated; message text is not sent to another service.
- **Job Object (Windows)** — llama-server auto-terminates when the game exits (no orphan processes).

## Platform support

| Backend | Windows | Android |
|---------|:-------:|:-------:|
| Local AI (llama.cpp) | ✅ (ULMLoader) | ✅ (ULMLoader) |
| Cloud AI | ✅ | ❌ |

## Quick Start

### Build

Open `TranslateUs.sln` in your IDE and select `Windows` or `Android` in the solution platform dropdown, alongside the standard `Debug` / `Release` configurations. Both platforms build `TranslateUs.dll` and `ULMLoader.dll`. Outputs and intermediate files are kept separately under the sibling `TranslateUsBuild/Windows/` and `TranslateUsBuild/Android/` folders.

Source builds on either platform require checking out `https://github.com/HayashiUme/ULMLoader` into the sibling `ULMLoader` directory. Build with `dotnet build TranslateUs.sln -c Release -p:Platform=Android` (or `Windows`), or run `./build.ps1 -Platform Windows`.

### Cloud AI (Windows, better slang quality)

1. Drop `TranslateUs.dll` into `BepInEx/plugins/`
2. Launch Among Us once to generate the config
3. Edit `BepInEx/config/ume.transalte.us.cfg`:

```ini
[AI]
Backend = CloudAI

[Cloud AI]
ApiKey = your-api-key
ApiUrl = https://open.bigmodel.cn/api/paas/v4/chat/completions
Model = glm-4-flash
```

### Local AI (privacy-first, no internet — Windows & Android)

1. Drop both `ULMLoader.dll` and `TranslateUs.dll` into `BepInEx/plugins/` (required on both Windows and Android).
2. Edit `BepInEx/config/ume.transalte.us.cfg`:

```ini
[AI]
Backend = LocalAI
```

3. Launch. The llama.cpp runtime downloads automatically for the current platform (Windows x64 or Android ARM64), then Tencent HY-MT1.5-1.8B Q4_K_M (about 1.13 GB) downloads once with a progress display on the splash screen.

> **ULMLoader:** Runtime and model files are stored under `Application.persistentDataPath/ULMLoader`. Runtime release, mirror, CPU/Vulkan backend, threads, context, KV cache types, and GPU layers are configured in `BepInEx/config/ume.ulm.loader.cfg`. Windows defaults to pinned llama.cpp `b12359`; Android uses pinned `b10142` (ARM64 in-process runtime). Official archives are SHA-256 verified.
>
> **Android note:** Android uses the same ULMLoader plugin with an in-process llama.cpp runtime (`b10142` ARM64). The runtime archive, extracted `.so` files and CPU backends all live in `Application.persistentDataPath/llama-libs`. `Runtime/Backend`, `Inference/KvCacheTypeK/V` and `Inference/GpuLayers` are Windows-only.

## Configuration

### [AI]

| Key | Default | Description |
|-----|---------|-------------|
| `Backend` | `Auto` | `Auto` / `CloudAI` / `LocalAI`. No translation if no backend is configured. |

### [Cloud AI]

| Key | Default | Description |
|-----|---------|-------------|
| `ApiKey` | *(empty)* | Your API key |
| `ApiUrl` | Zhipu GLM endpoint | Any OpenAI-compatible endpoint |
| `Model` | `glm-4-flash` | Model name |
| `ExtraPrompt` | *(empty)* | Extra instructions appended to the translation prompt |

### [LocalAI]

| Key | Default | Description |
|-----|---------|-------------|
| `LocalModelPath` | *(empty)* | Path to a `.gguf` file. Leave empty to auto-download Tencent HY-MT1.5-1.8B Q4_K_M. The former bundled Qwen URL is automatically migrated; custom URLs are preserved. |
| `LocalModelUrl` | HuggingFace URL | GGUF download URL; defaults to Tencent HY-MT1.5-1.8B |
| `MaxInferenceTokens` | `128` | Max tokens per translation |
| `InferenceTemperature` | `0.7` | HY-MT1.5 recommended temperature is `0.7`. |

### [ULMLoader] (Windows and Android local runtime)

| Key | Default | Description |
|-----|---------|-------------|
| `Runtime/Release` | `b12359` | Pinned Windows llama.cpp release/nightly tag (Android uses pinned `b10142`) |
| `Runtime/Backend` | `cpu` | `cpu` or `vulkan` on Windows x64 (Windows only) |
| `Runtime/BaseUrl` | GitHub releases | Primary runtime download base URL |
| `Runtime/FallbackBaseUrls` | *(empty)* | Optional semicolon-separated mirrors tried after the primary URL fails; archive SHA-256 is still verified |
| `Inference/Threads` | `2` | CPU threads used for inference |
| `Inference/ContextSize` | `4096` | KV cache context length |
| `Inference/KvCacheTypeK` / `KvCacheTypeV` | `f16` | KV storage type (`f16`, `q8_0`, `q4_0`; Windows only) |
| `Inference/GpuLayers` | `0` | GPU offload layers; requires the Vulkan runtime (Windows only) |

Downloads are written to `.partial` files and renamed only after completion and validation. Runtime extraction is considered complete only after `complete.txt` is written. Before downloading again, the loader checks ZIPs in the current checksum directory and the legacy release/backend directory, reusing them only after SHA-256 verification; partial or invalid archives are not reused. For a manual runtime download, place the official ZIP under `Application.persistentDataPath/ULMLoader/runtimes/b12359/cpu/` (or `vulkan/`) without renaming or extracting it. On Android, place `llama-b10142-bin-android-arm64.tar.gz` as-is in `Application.persistentDataPath/llama-libs/` to skip the download; it is SHA-256 verified and extracted on first launch.

### [Translation]

| Key | Default | Description |
|-----|---------|-------------|
| `RoomLanguage` | `Auto` | Override the lobby's spoken language. `Auto` uses the host's Keywords. |
| `TranslateOwnBubbles` | `false` | If `true`, your own bubbles show translated text instead of your original. |

## Requirements

- [BepInEx](https://github.com/BepInEx/BepInEx) for Among Us (IL2CPP)
- **Windows**: 64-bit. ~1 GB free disk space for the local model.
- **Android**: LocalAI only. CloudAI is unavailable. LocalAI needs ~1 GB free space for the model plus the llama.cpp runtime.
- (Optional) An API key from [Zhipu AI](https://open.bigmodel.cn/) (free tier available), OpenAI, or any compatible provider — Windows only.

# Privacy Policy — TranslateUs

**TranslateUs** is a BepInEx plugin for Among Us that provides real-time in-game chat translation. This document explains what data is processed, where it goes, and how user privacy is protected.

*Last updated: 2026-07-22*

---

## 1. Data We DO NOT Collect

TranslateUs does **not** collect, store, log, or transmit any of the following:

- Player identities or usernames
- Account credentials or API keys (your API key is stored **only** in your local `BepInEx/config/ume.transalte.us.cfg` file)
- Chat history or message logs
- Game session data
- Device identifiers or hardware information
- Any analytics or telemetry

The plugin runs entirely within your local game client. There is **no "TranslateUs server"** — we have no backend infrastructure whatsoever.

---

## 2. Terminology Guide — 100% Offline

TranslateUs includes a **pre-baked terminology guide** (Among Us slang, role names, map locations, and community expressions for 16 languages) embedded as static XML files within the plugin.

- **Stored locally** — bundled inside the plugin DLL as embedded resources
- **Never updated at runtime** — no network requests are made for terminology data
- **No AI involved** — the glossary is hand-curated offline, not generated by any AI service

**No chat messages or game data are ever sent to any server for terminology lookup or glossary building.**

---

## 3. Translation Services — Data in Transit

Chat messages can be translated with a local model or, on Windows, with a cloud AI provider you configure.

### 3.1 AI Translation Mode

If you **choose** to configure an API key (OpenAI, Zhipu AI, DeepSeek, or any OpenAI-compatible provider), TranslateUs will send chat messages to **your configured API endpoint**.

| Aspect | Detail |
|--------|--------|
| **What is sent** | Only the chat message text and target language. The system prompt includes the pre-baked terminology guide (stored offline — see Section 2). |
| **Where it goes** | The API URL **you** configured in `BepInEx/config/ume.transalte.us.cfg` |
| **Governing policy** | The privacy policy of the AI provider **you** chose (e.g., [OpenAI](https://openai.com/policies/privacy-policy), [Zhipu AI](https://open.bigmodel.cn/privacy)) |
| **Your control** | You choose the provider, the model, and whether to enable this mode at all. Without a configured backend, messages remain untranslated. |
| **Android restriction** | Cloud AI is unavailable on Android; fully offline Local AI is supported. |

### 3.2 Local AI

When Local AI is enabled, messages are processed on-device with a GGUF model and are not sent to a translation service. The model and runtime are downloaded on first use.

### 3.3 Pause Control

Use the in-game pause button to stop translation at any time. When paused, **no text is sent to any translation service** — messages are shown in their original form only.

---

## 4. Data Flow Summary

| Scenario | Data Sent | Destination | When |
|----------|-----------|-------------|------|
| Terminology lookup | **Nothing** (offline XML) | Nowhere | Always |
| Translation (AI mode) | Chat message text | Your configured API endpoint | Per message, if not paused |
| Translation (paused) | **Nothing** | Nowhere | While paused |
| Translation (Local AI) | Chat message text | This device only | When using a local model |
| No backend configured | **Nothing** | Nowhere | Messages remain untranslated |

---

## 5. Your Choices

| You can... | How |
|------------|-----|
| Use your own AI provider | Set `ApiKey` and `ApiUrl` in config — you control which provider processes your data |
| Pause translation entirely | Click the in-game pause button |
| Inspect the source code | All translation logic is in `Translator.cs`, `SlangCache.cs`, and `TerminologyLoader.cs` |

---

## 6. Changes From Previous Versions

Starting from v1.2.2-pre:

- **Removed**: Runtime AI-powered terminology/glossary generation. The plugin no longer makes any AI API calls for building glossaries.
- **Replaced with**: Pre-baked static XML terminology files (16 languages) bundled within the plugin — zero network dependency, zero runtime AI calls for glossary.
- **Note**: Android supports Local AI only; Cloud AI is unavailable.

---

## 7. Contact

If you have questions about this privacy policy or the plugin's data handling, please open an issue on the project's repository.
