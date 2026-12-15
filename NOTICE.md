# NOTICE — License & Attribution

> 中文摘要：本项目是 [emoacht/Monitorian](https://github.com/emoacht/Monitorian)（MIT）的**非官方衍生版**，不是原作者发布的构建。
> 原始 `LICENSE.txt` 原样保留（未改一字）；本次新增与修改的部分同样以 MIT 发布，版权归 klzmcc123。
> 仓库：<https://github.com/klzmcc123/Monitorian-glow>；上游 README 原文归档于 [`docs/UPSTREAM-README.md`](docs/UPSTREAM-README.md)。
> 托盘图标与滚轮 OSD 思路来自 [JohnZhangzz/Monitorian-OSD](https://github.com/JohnZhangzz/Monitorian-OSD)（同为 MIT，是上游的 fork）。
> MIT 不授予商标权，"Monitorian" 名称权属原持有人；本衍生版产品名为 **Monitorian-glow**（版本 `4.16.17-glow.4`）以作区分。

## Upstream

- **Monitorian** — Copyright (c) 2017 emoacht — MIT License
  <https://github.com/emoacht/Monitorian>
  Full license text: [`LICENSE.txt`](LICENSE.txt) — included unmodified, with the original copyright notice.

## This derivative (`Monitorian-glow`)

Modifications in this repository — modern UI design tokens and control templates,
`Source/Monitorian.Core/Views/BrightnessOsdWindow.cs`, the tray-icon mouse-wheel hook,
tray-centered window placement (icon-center anchored in `StickWindowMover`), the installer metadata
changes, and the docs — are released under the **MIT License**, Copyright (c) 2025 klzmcc123.

In short: the combined work stays MIT. `LICENSE.txt` covers the upstream code;
this NOTICE records where the changes came from and that they carry the same license.

This is an unofficial fork. It is not published, sponsored, or endorsed by emoacht.

## Third-party code and assets

| Component | License | Note |
|---|---|---|
| [Monitorian-OSD](https://github.com/JohnZhangzz/Monitorian-OSD) | MIT — Copyright (c) 2017 emoacht | Reference for the tray-icon mouse-wheel interaction and the Win11-style OSD; the two tray icons `Source/Monitorian.Core/Resources/Icons/DarkTrayIcon.ico` and `LightTrayIcon.ico` come from this project. It is itself a fork of emoacht/Monitorian under the same MIT license. |
| `Microsoft.Xaml.Behaviors.Wpf` 1.1.161 | MIT — Copyright (c) 2015 Microsoft | Unmodified NuGet dependency, shipped as `Microsoft.Xaml.Behaviors.dll`. Its license text is included on the installer's license page (`Source/Installer/Resources/License.rtf`). |
| `Microsoft.Windows.SDK.Contracts` 10.0.28000.2270 | Microsoft Software License Terms | Build-time reference only; not redistributed. |
| .NET Framework 4.8 | Microsoft Software License Terms | Prerequisite on the target machine; not redistributed. |
| `.ico` / `.png` files under `Images/`, `Source/Installer/Resources/` | MIT (emoacht) | Upstream assets, unmodified except the two tray icons noted above. |
| `Images/glow/preview.png`, `Images/glow/osd.png`, `Images/glow/icons.png` | MIT (klzmcc123) | Screenshots/overview board produced for this fork; `icons.png` shows the two tray icons from Monitorian-OSD. |

Fonts referenced by the UI (`Segoe UI Variable`, `Segoe Fluent Icons`, `Segoe MDL2 Assets`)
are system fonts resolved at runtime; no font files are redistributed.

## Trademarks

"Monitorian" and any associated names or logos belong to their respective owners.
The MIT License does not grant trademark rights. The product name **Monitorian-glow**
and the installer's `Manufacturer` field (`klzmcc123`) distinguish these builds from
official releases.

The installer's MSI `ProductVersion` is `4.16.17.4` because Windows Installer rejects
non-numeric versions (ICE24); the `4.16.17-glow.4` label is carried in the ARP comments
(`ARPCOMMENTS`) and in release tags.

## Building

Installer builds run on Windows via GitHub Actions
(`.github/workflows/build-msi.yml`) using WiX Toolset 7.0.1 on `windows-latest`.
Each workflow run records the exact commit, build log, and the produced `.msi` artifact.
