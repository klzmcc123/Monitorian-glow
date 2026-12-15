# Monitorian-glow

> **非官方分支 / Unofficial fork** — 基于 [emoacht/Monitorian](https://github.com/emoacht/Monitorian)（MIT，Copyright (c) 2017 emoacht）的社区改造版。
> 与原作者的官方版本无关联、未获其背书。产品名 **Monitorian-glow**，显示版本 `4.16.17-glow.4`（MSI `ProductVersion` 为 `4.16.17.4`）。
> 许可与归属见 [NOTICE.md](NOTICE.md)。

A modernized, community fork of Monitorian: Win11-style rounded panel, redesigned sliders, tray mouse-wheel brightness with an OSD (2% step), and a panel that is centered under the tray icon. No new dependencies, no new bitmaps, no extra resource strings.

![主界面](Images/glow/preview.png)

## 这一版改了什么

| 项目 | 上游 4.16.17 | Monitorian-glow |
|---|---|---|
| 面板外观 | 直角深色窗口，Win10 风格 | 圆角 12px 卡片 + 1px 描边，面板/菜单/滚动窗/OSD 一律去掉投影层；暗/亮两套配色各 35 个颜色与 29 个画刷，1:1 覆盖、运行时热切换 |
| 滑块 | 11×40 直角 Thumb 压 3px 轨道，hover 状态从未被激活 | 4px 圆头轨道、18px 圆 Thumb（hover 放大 1.16）、Unison 22px 外环、环境光标记与 Range 端点重做 |
| 字体 | Segoe UI | 正文 `Segoe UI Variable Text`，数值 `Segoe UI Variable Display` SemiBold + Tabular 数字，ClearType |
| 托盘图标 | 原版 2 个 `.ico` | 换成 [Monitorian-OSD](https://github.com/JohnZhangzz/Monitorian-OSD) 的多 DPI 6 档图标（16–256） |
| 功能图标 | 每个 `Path` 按自身包围盒 `Stretch="Uniform"` 拉满，四个图标大小不一 | 统一放进 16×16 视框（`Viewbox` + `Canvas`），同步/范围/对比度/标识四个字形与设计稿逐坐标一致 |
| 滚轮调亮度 | 无（靠 1×1 透明遮罩窗拦截消息，会吃掉左键） | `WH_MOUSE_LL` 低级钩子，滚轮步进 **2%**，鼠标离开托盘 800ms 自动卸载钩子；默认开启，`/noiconwheel` 关闭 |
| 亮度 OSD | 无 | 右上/托盘附近的浮窗，236px 宽 / 圆角 12 / 15px 等宽数字，1.5s 后 180ms 淡出；不抢焦点 |
| 弹出位置 | 窗口右边缘对齐托盘图标右边缘 | 以托盘图标中心为基准水平居中，窗口不再留透明投影边距，多屏 / 异 DPI 下按比例换算 |
| 窗口纹理 | 整窗使用 `Thick` 亚克力（与圆角互斥） | 默认 `None`，需要时 `/texture Thick` 恢复 |

![OSD](Images/glow/osd.png)

![图标](Images/glow/icons.png)

## 下载

从 [Releases](https://github.com/klzmcc123/Monitorian-glow/releases) 取最新安装包：

| 文件 | 说明 |
|---|---|
| `Monitorian-glow-4.16.17-glow.4.msi` | Windows Installer 包，999,424 字节；x86 包体 + AnyCPU 程序（64 位系统上以 64 位进程运行） |
| SHA-256 | `1d8241d930617959cd4c8874e9af8efc0a741bcf2bcc979bc6c5cce2dd64e797` |

- **未签名**：没有代码签名证书，首次运行会有 SmartScreen 提示，需要"仍要运行"。
- 安装位置：`%ProgramFiles%\Monitorian-glow\`，开始菜单快捷方式同名；与官方版安装目录不同，互不覆盖文件。
- 同版本升级：`MajorUpgrade AllowSameVersionUpgrades="yes"`，`UpgradeCode` 沿用上游，可直接覆盖 4.16.17 官方 MSI 而不并存两份。
- MSI `ProductVersion` 必须是纯数字（WiX ICE24 限制），所以是 `4.16.17.4`；`4.16.17-glow.4` 这个显示版本写在安装包的 `ARPCOMMENTS`（"应用和功能"里的备注）和 release tag 上。

## 安装 / 卸载

常规双击 MSI，或用命令行：

```powershell
msiexec /i Monitorian-glow-4.16.17-glow.4.msi /qn
msiexec /x Monitorian-glow-4.16.17-glow.4.msi /qn
```

只取文件不安装（上游同样支持）：

```powershell
msiexec /a Monitorian-glow-4.16.17-glow.4.msi targetdir=C:\some\dir /qn
```

- 配置仍然写在 `%LOCALAPPDATA%\Monitorian\`（沿用上游目录名，升级不丢设置）；安装包的卸载清理条目指向同一目录。
- 勾选开机自启会写 `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`（值名 `Monitorian`，与上游一致）。
- 仍只支持 Windows 10 1607 及以上，依赖 .NET Framework 4.8。

## 命令行

新增一个开关，写在 [`ViewManager.Options`](Source/Monitorian.Core/Views/ViewManager.cs)：

| 选项 | 作用 |
|---|---|
| `/noiconwheel` | 关闭"鼠标悬停托盘图标时滚轮调亮度"。默认开启；`/iconwheel` 作为旧开关保留，只做兼容接受 |

其余命令行选项（`/load`、`/unload`、`/setbrightness`、`/texture` 等）与上游完全一致，见 [docs/UPSTREAM-README.md](docs/UPSTREAM-README.md#command-line-options-add-on-features) 与 [docs/COMMANDS.md](docs/COMMANDS.md)。

## 构建

仓库带一个 GitHub Actions 工作流 [`.github/workflows/build-msi.yml`](.github/workflows/build-msi.yml)，在 `windows-latest` 上：

```powershell
msbuild Source\Monitorian.sln /t:Restore /p:Configuration=Release /p:Platform=AnyCPU
msbuild Source\Monitorian.sln /p:Configuration=Release /p:Platform=AnyCPU /m
dotnet build Source\Installer\Installer.wixproj -c Release -p:Platform=x86 -p:BuildProjectReferences=false
# → Source\Installer\bin\x86\Release\Monitorian.Installer.msi
```

本地构建需要 VS 2022 的 MSBuild、.NET Framework 4.8 targeting pack、Windows 10 SDK，以及 .NET SDK 8（WiX 7 是 SDK-style 工程）。改动清单见最近一次 Release 说明，逐文件补丁也可按上游基线 `4d86b08` 复现。

## 已知限制 / 未验证项

- 界面与交互（托盘拖动、OSD 在睡眠唤醒后不冻结、居中误差 ≤2px、Win10 上 `Segoe Fluent Icons` 回退到 `Segoe MDL2 Assets`）需在 Windows 实机上按验收清单确认，条目与用例见 [docs/ACCEPTANCE.md](docs/ACCEPTANCE.md)。
- 安装包未签名；没有自动更新，也没有上架 Microsoft Store / winget。
- 位数维持上游的 AnyCPU（PE32，CorFlags 仅 ILONLY），不做 x64 专用构建。
- 只支持亮度/对比度 DDC/CI 显示器，行为与上游一致。

## 许可与归属

- 本项目及其修改部分以 **MIT** 发布，原版权归 emoacht 所有，完整条款见 [LICENSE.txt](LICENSE.txt)。
- 署名、第三方组件（`Microsoft.Xaml.Behaviors.Wpf`、`Microsoft.Windows.SDK.Contracts`）、图标与实现出处（Monitorian-OSD）、商标声明见 [NOTICE.md](NOTICE.md)。
- 隐私说明见 [PRIVACY.md](PRIVACY.md)：本程序不收集任何个人信息。

## 上游文档

上游原始英文 README（含完整命令行选项、外部显示器检测、历史版本、致谢名单）已原样归档到 [docs/UPSTREAM-README.md](docs/UPSTREAM-README.md)，仅修正了图片相对路径。
