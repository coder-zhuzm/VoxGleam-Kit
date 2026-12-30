# VoxGleam Kit · 声熠工具箱

Windows 音频工作站的便携维护工具箱，集中管理插件、宿主扫描记录、音频设备和本地配置备份。

**Windows 10 / 11 x64** · **C# / WPF** · **.NET Framework 4.8** · **本地运行**

[快速开始](#快速开始) · [使用指南](docs/guide.md) · [界面设计](docs/ui-redesign.md) · [问题反馈](https://github.com/coder-zhuzm/VoxGleam-Kit/issues)

## 界面设计

| 浅色主题 | 暗黑主题 |
| :---: | :---: |
| ![浅色工作台](docs/ui-preview/workbench-light.png) | ![暗黑工作台](docs/ui-preview/workbench-dark.png) |

![主题切换、插件搜索与确认弹窗动效](docs/ui-preview/motion.gif)

<sub>新版 UI 设计原型，数据与版本标签为示例，并非当前发行版截图。</sub>

## 功能

- **插件管理**：搜索 VST3、CLAP 与 DLL 候选文件，筛选 Waves，停用、恢复及隔离配置。
- **宿主扫描**：备份并重置插件扫描记录、屏蔽列表，保留声卡设置及工程。
- **音频与备份**：保存、恢复默认播放与录音设备的主音量及静音状态，备份 QQ 音乐、网易云音乐、酷狗及全民 K 歌配置。
- **系统工具**：声音、性能、桌面、网络、安全与常用目录；支持 Hosts 编辑及宿主 IPv4 TCP 连接检查。
- **资源中心**：厂商官网、网盘、自定义资源与 HTTPS 文件直链。

支持重置 **Studio One 3–7、Fender Studio Pro 8、Cubase 13–15** 的已知扫描配置，以本机检测为准。

## 快速开始

已有便携包时，解压并运行 `VoxGleamKit.exe`。源码构建：

```powershell
git clone https://github.com/coder-zhuzm/VoxGleam-Kit.git
cd VoxGleam-Kit
.\build.ps1
.\VoxGleamKit.exe
```

无需 Visual Studio 或 NuGet 还原。默认普通权限；必要的系统修改须提权并确认。

## 开发

源码采用 WPF 原生界面和 C# 本地维护模块，版本由 [VERSION](VERSION) 管理。

```powershell
.\build.ps1 -Test
```

在 Windows NTFS 环境测试前退出音频宿主与播放器。详见 [使用指南](docs/guide.md)。

维护者：[余音 · zhuzm](https://github.com/coder-zhuzm)
