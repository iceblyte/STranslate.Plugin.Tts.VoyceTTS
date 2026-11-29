# VoyceTTS

VoyceTTS 是 STranslate 的免费文字转语音插件，提供 `Wangwangit` 和 `Okraworks` 两个在线服务预设，支持使用 Windows SAPI 离线朗读。

## 安装与使用

1. 从 GitHub Releases 下载 `STranslate.Plugin.Tts.VoyceTTS.spkg`。
2. 在 STranslate 中打开「设置 → 插件 → 安装插件」，选择下载的 `.spkg`。如果程序提示重启，按提示重启。
3. 在「设置 → 服务 → TTS」中新建服务并选择 `VoyceTTS`。
4. 在插件设置中选择运行模式和音色，然后点击翻译结果旁的朗读按钮。

## 运行模式

- **自动（默认）** 优先使用在线服务。在线合成失败时，如果启用了离线回退，则改用 Windows SAPI。
- **在线** 仅使用配置的在线 TTS 服务。
- **离线** 仅使用 Windows SAPI 和系统已安装的语音包。需要中文朗读时，可在 Windows 设置中安装中文语音。

## 在线服务配置

| 服务预设 | 语音合成接口路径 |
| --- | --- |
| `Wangwangit` | `/v1/audio/speech` |
| `Okraworks` | `/api/v1/audio/speech?api_key=okraworks` |

插件设置支持切换服务预设、填写 API Key，以及在线和离线试听。选择「自定义」时，可以填写完整的语音合成接口地址。

从旧 Edge TTS 插件迁移时，可以手动将原有的在线地址、音色、语速、音量、音调和风格填入 VoyceTTS。两个插件各自保存配置。

## 在 Cloudflare Workers 自建 TTS 服务

如果两个在线预设都无法使用，建议在自己的 Cloudflare Workers 上部署 VoiceCraft。上游仓库已归档，README 中仍可找到一键部署说明。[wangwangit/tts](https://github.com/wangwangit/tts)

部署后，在 VoyceTTS 中选择「自定义」，将在线地址设为完整的合成接口地址，例如 `https://your-worker.workers.dev/v1/audio/speech`。点击「在线试听」确认服务可用。

## 构建与打包

在 Windows 上安装 .NET 10 SDK，然后在项目根目录运行以下命令。

```powershell
dotnet build -c Release
```

Release 构建会自动生成 `.artifacts/plugins/STranslate.Plugin.Tts.VoyceTTS.spkg`，可直接在 STranslate 中通过「安装插件」载入。

## 许可证

MIT
