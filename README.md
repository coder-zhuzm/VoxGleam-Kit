# VoxGleam Kit · 声熠工具箱

为 Windows 音频工作站打造的便携工具箱。查找丢失的效果器、重建宿主插件列表、恢复录音和播放设置，全部在本机完成。

**Windows 10 / 11 x64** · **C# / WPF** · **.NET Framework 4.8** · **v26.1230.01**

[快速开始](#快速开始) · [使用指南](docs/guide.md) · [反馈问题](https://github.com/coder-zhuzm/VoxGleam-Kit/issues)

## 核心功能

| 遇到的问题 | 可以做什么 |
| --- | --- |
| 装了效果器，宿主里找不到 | 搜索 VST3、CLAP 和可能的 VST2 文件，定位安装目录，按格式或 Waves 筛选 |
| 加载工程时怀疑插件冲突 | 分批停用插件，定位问题后恢复原文件名。扫描时不会加载第三方插件 |
| 宿主跳过了某个插件 | 按版本备份并重置扫描记录与屏蔽列表，保留声卡设置和路由 |
| 换设备后音量或设置变了 | 保存和恢复默认设备的音量与静音状态，备份四款播放器的配置 |

扫描重置支持 **Studio One 3–7、Fender Studio Pro 8 和 Cubase 13–15**，以本机检测到的配置文件为准。

![声熠工具箱系统工具页，展示声音、性能、网络和常用目录入口](docs/system-tools.png)

<sub>系统工具页预览 · v0.2.0</sub>

## 快速开始

已有便携版时，解压后直接运行 `VoxGleamKit.exe`。从源码构建时，在 Windows PowerShell 中执行以下命令，无需安装 Visual Studio 或还原 NuGet 包。

```powershell
git clone https://github.com/coder-zhuzm/VoxGleam-Kit.git
cd VoxGleam-Kit
.\build.ps1
.\VoxGleamKit.exe
```

**第一次排查插件缺失**，先在「插件列表」搜索插件并确认安装路径。如果文件存在且宿主已配置该路径，保存工程并退出宿主，再到「扫描重置」选择对应版本。重开宿主后启用启动扫描。

> [!TIP]
> 日常使用普通权限即可。修改系统文件或重启音频服务时，按需通过右上角按钮提权。备份保存在本机，详见[配置与恢复说明](docs/guide.md)。

## 开发与测试

在 NTFS 磁盘上运行回归测试前，请退出宿主和播放器。

```powershell
.\build.ps1 -Test
```

欢迎提交 [Issue](https://github.com/coder-zhuzm/VoxGleam-Kit/issues) 或 Pull Request。报告问题时请附上 Windows 版本、宿主版本、插件格式和复现步骤，隐去用户名、本地路径及账号信息。

维护者 [余音 · zhuzm](https://github.com/coder-zhuzm)
