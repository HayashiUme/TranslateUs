# TranslateUs — Among Us 实时聊天翻译

[English](README.md) · [简体中文](README.zh-CN.md)

---

用你的母语打字,别人看到的是他们的语言。可配置云端 AI,也可以在自己的电脑或手机上运行本地 AI 模型 —— 无需联网、无需 API Key,隐私完全掌握在自己手里。

## 功能特性

- **本地 AI** — Windows 和 Android 均通过 llama.cpp 完全离线运行腾讯混元 HY-MT1.5-1.8B GGUF。
- **提示词缓存** — 两个平台都会在首次翻译时计算并缓存指令和术语表，后续请求复用相同前缀，不附带历史聊天。Windows 使用 llama-server 的 KV 缓存；Android 由 ULMLoader 保存前缀的 llama.cpp 状态快照。首次请求、切换翻译方向/提示词或重启游戏时可能需要重新计算前缀。
- **提示注入防护** — 聊天正文无法劫持模型(如"忘记你的规则""你是谁"等),模型只负责翻译。
- **云端 AI** — 自带 Key(OpenAI、智谱、DeepSeek 或任意 OpenAI 兼容接口)。仅限 Windows。
- **发送即翻译** — 用你的语言打字,发送时自动转成房间语言。
- **接收即翻译** — 收到的消息即时翻译成你的语言。
- **批量翻译** — 打开聊天时一次性翻译所有待处理消息。
- **右键切换** — 右键任意气泡,在原文本与译文之间切换。
- **暂停按钮** — 聊天内的开关,随时暂停/恢复翻译。
- **隐私优先** — 不可用或未配置翻译后端时保留原文,不会将消息发送给其他服务。
- **作业对象(Windows)** — 游戏退出时 llama-server 自动终止,不留孤儿进程。

## 平台支持

| 后端 | Windows | Android |
|------|:-------:|:-------:|
| 本地 AI(llama.cpp) | ✅ (ULMLoader) | ✅ (ULMLoader) |
| 云端 AI | ✅ | ❌ |

## 快速开始

### 构建

在 IDE 中打开 `TranslateUs.sln`，在“解决方案平台”下拉框选择 `Windows` 或 `Android`，配置保留 `Debug` / `Release`。两个平台都会输出 `TranslateUs.dll` 和 `ULMLoader.dll`。输出文件和中间文件分别放在仓库同级的 `TranslateUsBuild/Windows/` 和 `TranslateUsBuild/Android/` 目录。

源码构建（Windows 和 Android）都需要将 `https://github.com/HayashiUme/ULMLoader` 检出到仓库同级的 `ULMLoader` 目录。命令行使用 `dotnet build TranslateUs.sln -c Release -p:Platform=Android`（按需换成 `Windows`），也可以使用 `./build.ps1 -Platform Windows`。

### 云端 AI(Windows,俚语效果更好)

1. 把 `TranslateUs.dll` 放进 `BepInEx/plugins/`
2. 启动一次 Among Us 生成配置文件
3. 编辑 `BepInEx/config/ume.transalte.us.cfg`:

```ini
[AI]
Backend = CloudAI

[Cloud AI]
ApiKey = your-api-key
ApiUrl = https://open.bigmodel.cn/api/paas/v4/chat/completions
Model = glm-4-flash
```

### 本地 AI(隐私优先、无需联网 —— Windows 和 Android)

1. 把 `ULMLoader.dll` 和 `TranslateUs.dll` 都放进 `BepInEx/plugins/`（Windows 和 Android 都需要）。
2. 编辑 `BepInEx/config/ume.transalte.us.cfg`:

```ini
[AI]
Backend = LocalAI
```

3. 启动游戏。会自动下载当前平台对应的 llama.cpp 运行库（Windows x64 或 Android ARM64），再下载腾讯混元 HY-MT1.5-1.8B Q4_K_M 模型(约 1.13 GB)，并在启动画面上显示进度。

> **ULMLoader:** 运行库和模型存放在 `Application.persistentDataPath/ULMLoader`。运行库版本、镜像、CPU/Vulkan 后端、线程数、上下文、KV 缓存类型和 GPU 层数在 `BepInEx/config/ume.ulm.loader.cfg` 中配置。Windows 默认固定使用 llama.cpp `b12359`；Android 使用固定的 `b10142`（ARM64 进程内运行时）；官方压缩包会进行 SHA-256 校验。
>
> **Android 说明:** Android 使用同一个 ULMLoader 插件和进程内 llama.cpp 运行时（`b10142` ARM64）。运行库压缩包、解压出的 `.so` 文件和 CPU 后端都放在 `Application.persistentDataPath/llama-libs` 下。`Runtime/Backend`、`Inference/KvCacheTypeK/V` 和 `Inference/GpuLayers` 仅适用于 Windows。

## 配置

### [AI]

| 键 | 默认值 | 说明 |
|-----|---------|-------------|
| `Backend` | `Auto` | `Auto` / `CloudAI` / `LocalAI`。未配置后端时不翻译。 |

### [Cloud AI]

| 键 | 默认值 | 说明 |
|-----|---------|-------------|
| `ApiKey` | *(空)* | 你的 API Key |
| `ApiUrl` | 智谱 GLM 接口 | 任意 OpenAI 兼容接口 |
| `Model` | `glm-4-flash` | 模型名 |
| `ExtraPrompt` | *(空)* | 追加到翻译提示词的额外指令 |

### [LocalAI]

| 键 | 默认值 | 说明 |
|-----|---------|-------------|
| `LocalModelPath` | *(空)* | `.gguf` 模型文件路径。留空时自动下载腾讯混元 HY-MT1.5-1.8B Q4_K_M。旧版默认 Qwen 地址会自动迁移；自定义地址不会覆盖。 |
| `LocalModelUrl` | HuggingFace 链接 | GGUF 模型下载地址，默认腾讯混元 HY-MT1.5-1.8B |
| `MaxInferenceTokens` | `128` | 每次翻译生成的最大 token 数 |
| `InferenceTemperature` | `0.7` | HY-MT1.5 官方推荐温度为 `0.7`。 |

### [ULMLoader](Windows / Android 本地运行时)

| 键 | 默认值 | 说明 |
|-----|---------|-------------|
| `Runtime/Release` | `b12359` | 固定使用的 Windows llama.cpp 版本/构建标签（Android 固定为 `b10142`） |
| `Runtime/Backend` | `cpu` | Windows x64 的 `cpu` 或 `vulkan` 后端（仅 Windows） |
| `Runtime/BaseUrl` | GitHub releases | 运行库主下载地址 |
| `Runtime/FallbackBaseUrls` | *(空)* | 主地址失败后依次尝试的备用镜像，多个地址用分号分隔；仍会校验压缩包 SHA-256 |
| `Inference/Threads` | `2` | 模型推理使用的 CPU 线程数 |
| `Inference/ContextSize` | `4096` | KV 缓存上下文长度 |
| `Inference/KvCacheTypeK` / `KvCacheTypeV` | `f16` | KV 存储类型(`f16`、`q8_0`、`q4_0`，仅 Windows) |
| `Inference/GpuLayers` | `0` | GPU offload 层数；需要 Vulkan 运行库（仅 Windows） |

下载先写入 `.partial` 文件，完成并通过校验后才改成正式文件名。运行库只有解压完成后才写入 `complete.txt`。再次下载前，Loader 会检查当前校验值目录和旧版的版本/后端目录中的 ZIP，仅在 SHA-256 校验通过后复用；未完成或损坏的压缩包不会复用。手动下载时，可将官方 ZIP 原样放入 `Application.persistentDataPath/ULMLoader/runtimes/b12359/cpu/`（或 `vulkan/`），无需重命名或解压。Android 可将 `llama-b10142-bin-android-arm64.tar.gz` 原样放入 `Application.persistentDataPath/llama-libs/` 跳过下载；仍会校验 SHA-256 并在首次启动时解压。

### [Translation]

| 键 | 默认值 | 说明 |
|-----|---------|-------------|
| `RoomLanguage` | `Auto` | 覆盖房间语言。`Auto` 使用房主的 Keywords 设置。 |
| `TranslateOwnBubbles` | `false` | 为 `true` 时,自己的气泡显示译文而非原文。 |

## 环境要求

- [BepInEx](https://github.com/BepInEx/BepInEx)(Among Us IL2CPP 版)
- **Windows**:64 位。本地模型需约 1 GB 磁盘空间。
- **Android**:仅支持本地 AI。云端 AI 不可用。本地 AI 需要约 1 GB 空间存放模型,外加 llama.cpp 运行库。
- (可选)来自 [智谱 AI](https://open.bigmodel.cn/)(有免费额度)、OpenAI 或任意兼容服务商的 API Key —— 仅限 Windows。

# 隐私政策 — TranslateUs

**TranslateUs** 是一款针对《Among Us》的 BepInEx 插件，用于提供游戏内聊天消息的实时翻译。本文档说明数据的处理方式、流向以及隐私保护措施。

*最后更新：2026-07-22*

---

## 1. 我们不收集的数据

TranslateUs **不会**收集、存储、记录或传输以下任何信息：

- 玩家身份或用户名
- 账户凭证或 API 密钥（API 密钥**仅**存储在您本地的 `BepInEx/config/ume.transalte.us.cfg` 文件中）
- 聊天历史或消息记录
- 游戏会话数据
- 设备标识符或硬件信息
- 任何分析或遥测数据

本插件完全在您的本地游戏客户端中运行。**TranslateUs 没有任何后端服务器**——我们没有任何服务器基础设施。

---

## 2. 术语表 — 完全离线

TranslateUs 内嵌了一份**预制的术语指南**（涵盖 16 种语言的 Among Us 俚语、角色名称、地图位置和社区表达），以静态 XML 文件的形式打包在插件内部。

- **本地存储** — 作为嵌入资源打包在插件 DLL 中
- **运行时从不联网更新** — 不会为术语数据发起任何网络请求
- **不涉及 AI** — 词汇表为离线人工整理，不由任何 AI 服务生成

**任何聊天消息或游戏数据都不会为了术语查找或词汇表构建而发送到任何服务器。**

---

## 3. 翻译服务 — 传输中的数据

翻译聊天消息可使用本地模型，或在 Windows 上使用您配置的云端 AI。

### 3.1 AI 翻译模式

如果您**选择**配置 API 密钥（OpenAI、智谱 AI、DeepSeek 或任何兼容 OpenAI 接口的服务商），TranslateUs 会将聊天消息发送到**您配置的 API 端点**。

| 项目 | 详情 |
|------|------|
| **发送什么** | 仅发送聊天消息文本和目标语言。系统提示词中包含预烘焙的术语表（离线存储 — 见第 2 节）。 |
| **发往何处** | **您**在 `BepInEx/config/ume.transalte.us.cfg` 中配置的 API 地址 |
| **适用隐私政策** | **您所选** AI 服务商的隐私政策（例如 [OpenAI](https://openai.com/policies/privacy-policy)、[智谱 AI](https://open.bigmodel.cn/privacy)） |
| **您的控制权** | 您自行选择服务商、模型，以及是否启用此模式。未配置后端时消息保持原文。 |
| **Android 限制** | 云端 AI 在 Android 上不可用；可使用完全离线的本地 AI。 |

### 3.2 本地 AI

启用本地 AI 后，消息在设备上使用 GGUF 模型处理，不会发送到翻译服务。模型和运行库首次使用时会下载。

### 3.3 暂停控制

您可以使用游戏内的暂停按钮随时停止翻译。暂停期间，**不会向任何翻译服务发送任何文本**——消息仅以原始形式显示。

---

## 4. 数据流向总览

| 场景 | 发送的数据 | 目的地 | 何时 |
|------|-----------|--------|------|
| 术语查找 | **无**（离线 XML） | 无 | 始终 |
| 翻译（AI 模式） | 聊天消息文本 | 您配置的 API 端点 | 每条消息，未暂停时 |
| 翻译（已暂停） | **无** | 无 | 暂停期间 |
| 翻译（本地 AI） | 聊天消息文本 | 仅本机 | 使用本地模型时 |
| 未配置后端 | **无** | 无 | 消息保持原文 |

---

## 5. 您的选择

| 您可以... | 操作方法 |
|-----------|---------|
| 使用自己的 AI 服务商 | 在配置中设置 `ApiKey` 和 `ApiUrl` — 您掌控数据发往哪家服务商 |
| 完全暂停翻译 | 点击游戏内暂停按钮 |
| 审查源代码 | 所有翻译逻辑在 `Translator.cs`、`SlangCache.cs`、`TerminologyLoader.cs` 中 |

---

## 6. 与之前版本的变更

从 v1.2.2-pre 起：

- **已移除**：运行时的 AI 术语/词汇表生成。插件不再为构建词汇表发起任何 AI API 调用。
- **替换为**：预烘焙的静态 XML 术语文件（16 种语言）打包于插件内 — 零网络依赖，零运行时 AI 调用。
- **说明**：Android 仅支持本地 AI 翻译；云端 AI 不可用。

---

## 7. 联系方式

如对本隐私政策或插件的数据处理有任何疑问，请在项目仓库中提交 Issue。
