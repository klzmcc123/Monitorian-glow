# 审查与验收方案 · Monitorian 界面现代化改造

适用范围：Monitorian-glow 相对上游 4.16.17（`4d86b08`）的全部改动（界面、托盘钩子、OSD、居中定位）。
基线：`emoacht/Monitorian` 上游；参照分支：`JohnZhangzz/Monitorian-OSD`。

---

## 0. 一句话结论口径

> 只有 **“构建零错零警告 + 静态校验零问题 + 既有 42 个单元测试全绿 + 第 5 节 P0 用例全通过 + 体积增幅 ≤ 3%”** 同时成立，才算验收通过；任一条不成立则退回修复，不带条件放行。

---

## 1. 审查对象与风险分级

| # | 文件 | 改动性质 | 风险 | 审查重点 |
|---|---|---|---|---|
| 1 | `Views/Generic.xaml` | 全部重写（暗色 token、全局样式、开关/菜单/图标按钮模板） | **高** | 资源键覆盖、触发器替代 VisualState、样式作用域 |
| 2 | `Views/Themes/LightTheme.xaml` | 重写（亮色 token 补齐到与暗色 1:1） | **高** | 键集一致性、`DynamicResource` 热切换无残留 |
| 3 | `Views/MainWindow.xaml` | 重写（卡片壳 + 全部控件模板） | **高** | `PART_*` 契约、行为/绑定零丢失、布局测量 |
| 4 | `Views/MenuWindow.xaml`、`Views/ScrollWindow.xaml` | 卡片化重写 | 中 | 命名元素仍被 code-behind 引用、宽度约束 |
| 5 | `Views/BrightnessOsdWindow.cs` | 新增（387 行，纯代码建窗） | **高** | Win32 样式位、生命周期、线程、DPI/多屏定位 |
| 6 | `ScreenFrame/NotifyIconContainer.cs` | 移除遮罩窗，改 `WH_MOUSE_LL` 钩子 | **高** | 委托保活、钩子卸载、重入、托盘交互回归 |
| 7 | `ScreenFrame/Movers/StickWindowMover.cs` | 居中定位（按图标中心） | 中 | 公式符号、RTL、DPI 缩放、回退分支 |
| 8 | `Views/WindowPainter.cs`、`ScreenFrame/Painter/WindowPainter.cs` | 参数作用到 `Card`；默认纹理改 `None` | 中 | `FindName` 回退、`/texture Thick` 行为、主题事件 |
| 9 | `Views/ViewManager.cs`、`AppController.cs` | 步进 2%、开关默认值、OSD 接线 | 中 | 参数大小写、反转逻辑、资源释放 |
| 10 | `Views/MainWindow.xaml.cs`、`Monitorian.Core.csproj` | 增加编译项 | 低 | 构造顺序、编译项路径 |
| 11 | `Resources/Icons/*.ico` | 二进制替换 | 低 | 文件名/路径一致、多尺寸帧、与代码零耦合 |

**明确不在本次范围**：`ViewModels`、`Models`（DDC/CI、配置、显示器发现）、`StartupAgency`、`Installer`（WiX 未改，走体积复核而非功能复核）。

---

## 2. 审查方式与阶段门禁

| 阶段 | 手段 | 门禁（不通过不进下一阶段） |
|---|---|---|
| G0 自动 | `tools/validate_xaml.py`、`git apply --check`、`git diff --check` | `checked 12 xaml files, 0 problems`；补丁可干净应用 |
| G1 构建 | `msbuild Source\Monitorian.sln /p:Configuration=Release /p:Platform="Any CPU"` | 0 error / 0 warning；产出 `Monitorian.exe` + `Monitorian.Core.dll` + `ScreenFrame.dll` |
| G2 单测 | `vstest.console.exe Source\Monitorian.Test\bin\Release\Monitorian.Test.dll` | 42 个既有测试全通过（本次未改模型层，应零失败） |
| G3 静态审查 | 第 3 节清单逐项勾选，双人复核 | 无未关闭的「高」风险项 |
| G4 人工验收 | 第 4～6 节用例，在 Windows 实机执行 | P0 全通过、P1 ≥ 95%、无 Blocker |
| G5 交付审查 | 第 8 节交付物清单 | 文件齐全、文档与实测数据一致 |

复现静态与构建检查的命令：

```bash
python3 tools/validate_xaml.py
git apply --check patch/modern-ui.patch
```

```powershell
msbuild Source\Monitorian.sln /p:Configuration=Release /p:Platform="Any CPU"
```

---

## 3. 代码审查清单（逐项判定）

### 3.1 XAML 资源与模板（文件 1～4）

- [ ] **资源键闭合**：`StaticResource` / `DynamicResource` 引用的每个键都能在 `Generic.xaml`（暗）或 `LightTheme.xaml`（亮）解析；亮色键集覆盖暗色全部键（尤其 `App.Background.Accent.*`、`Icon.Background.*`）。
- [ ] **模板契约**：`PART_Track`、`PART_ShadowThumb`、`PART_ShadowLeft/Right`、`PART_StartTrack/EndTrack`、`PART_SelectionRange` 全部存在且类型不变；`ShadowSlider/RangeSlider/EnhancedSlider` 的 `GetTemplateChild` 全部命中。
- [ ] **行为与绑定**：`{Binding}`、`x:Static`、4 个 `Behavior`（含 `ItemSliderBehavior`、`MouseHorizontalWheelBehavior`、`ItemSelectorBehavior`、`FocusMenuBehavior`）数量与基线一致；唯一移除的旧 `ActualWidth` 自绑定已由 15×15 的 `Viewbox`（内含 16×16 `Canvas`，四个功能图标共用同一视框）承接。
- [ ] **VisualState 清理**：`IconButtonStyle` 等改为 `IsMouseOver/IsPressed/IsChecked` 触发器后，不存在既无触发器又无状态机的「死状态」。
- [ ] **输入控件可用性**：身份信息 `TextBox` 的编辑/确认/失焦、`FocusTextBox` 焦点恢复、`ListView` 键盘上下选择、`ScrollViewer` 滚轮与键盘滚动均未因模板重写失效。
- [ ] **测量约束**：`SizeToContent="WidthAndHeight"` 下根 `Grid` 有确定宽度（354+2+24=380，无透明边距）；星号列不被压扁；`ScrollViewer` 列表区有最大高度，显示器数量多时出滚动条而非撑破屏幕。
- [ ] **文本健壮性**：无新增字符串资源（20 个 `.resx` 未动）；所有可见文本均有 `TextTrimming` 或足够宽度；长显示器名（40 字符）不溢出、不换行破版。
- [ ] **主题热切换**：亮/暗切换只走 `DynamicResource`；不存在把颜色写死成 `StaticResource` 或字面量导致切主题后残留的节点。
- [ ] **样式作用域**：`Generic.xaml` 中修改的隐式样式不影响 `ContextMenu` / `ToolTip` / `ScrollBar` 以外的系统控件；`MenuWindow/ScrollWindow` 的命名元素（`Card`、`AppTitle`、`ItemsControl` 等）在 code-behind 中均有声明。
- [ ] **无残留**：不存在未使用的旧模板（`SliderThumbHorizontalLarge` 等）与新模板并存造成的死代码。

**判定**：以上全部为「是」，或每处「否」都有书面理由且不影响视觉/交互。

### 3.2 窗口绘制与外观参数（文件 8）

- [ ] `/main_background`、`/main_border`、`/menu_background`、`/menu_border` 仍生效，且作用到新卡片（`FindName("Card")` 命中，找不到时回退旧逻辑不抛异常）。
- [ ] `/theme Dark|Light`、`/texture None|Thick`、`/corner ...` 行为符合预期：默认 `texture=None` 出圆角卡片；`/texture Thick` 能恢复整窗亚克力（且接受其退化为直角，文档已说明）。
- [ ] `ThemeChanged` / `AccentColorChanged` 事件在新 `Card` 结构下仍触发重绘，不留下旧 brush 引用。
- [ ] 分层窗口 + `AllowsTransparency=True` 下无 1px 透明/黑边；`SnapsToDevicePixels`、`UseLayoutRounding` 在 125%/150% 下不出现半像素描边。

### 3.3 托盘滚轮钩子（文件 6）

- [ ] **P/Invoke 正确性**：`SetWindowsHookEx(WH_MOUSE_LL, ..., GetModuleHandle(null), 0)`、`UnhookWindowsHookEx`、`CallNextHookEx`、`GetCursorPos`、`WindowFromPoint`、`GetAncestor`、`GetClassName` 签名与结构体布局（`MSLLHOOKSTRUCT`、`POINT`）与 32/64 位一致。
- [ ] **委托保活**：`_mouseHookProc` 持有委托字段，不被 GC 回收（否则钩子回调野指针崩溃）。
- [ ] **卸载对称**：`Add` 时注册、`Remove` 到最后一位订阅者时卸载；`Dispose/End` 路径显式卸载；800 ms 计时器在卸载时 `Stop()`，无泄漏计时器。
- [ ] **回调线程安全**：钩子回调内不做 WPF 操作，只 `BeginInvoke` 到 UI 线程；`_lock` 保护范围内不重入调用。
- [ ] **拦截范围**：只在光标落在托盘图标矩形且位于任务栏/溢出窗口时才吞事件并返回 `(IntPtr)1`；其它事件走 `CallNextHookEx` 零分配快速路径。
- [ ] **失败降级**：`SetWindowsHookEx` 返回 0 时不崩溃、不无限重试、不误吞滚轮。
- [ ] **回归**：托盘图标左键弹面板、右键出菜单、左右键拖动图标、双击均正常（旧透明遮罩窗会破坏拖动，此项为本轮最高优先级回归）。
- [ ] **多实例**：同时运行两个 Monitorian 实例时，两者钩子互不干扰、卸载互不牵连。

### 3.4 滚轮步进与 OSD（文件 5、9）

- [ ] `WheelFactor == 2`；`/noiconwheel` 大小写不敏感、`/iconwheel` 兼容为无副作用参数；`ViewManager.Options` 包含两者，启动参数校验不报错。
- [ ] 反转设置（`InvertScrollDirection` / 「反转滚动方向」）在滚轮与菜单项上一致生效。
- [ ] 多显示器：作用于 `SelectedMonitor`，不存在时回退到第一个可调控显示器；`EnsureUnisonWorkable` 保持原有联动语义。
- [ ] OSD 窗口样式：`WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW`、`ShowInTaskbar=false`、`Topmost`；点击穿透、不夺焦点、不进 Alt+Tab。
- [ ] 生命周期：复用单一实例（不重复新建），`Closed` 事件正确置空引用；主窗口 `Show` 与 `End()` 路径关闭 OSD；跨线程调用走 `Dispatcher`。
- [ ] 计时器与淡出：停滚 1.5 s 后 180 ms 淡出；连续滚动重置计时；`HideImmediate()` 在关闭路径不抛异常。
- [ ] 定位：以图标中心水平居中、贴任务栏内侧（顶部任务栏翻到下方）、按工作区夹回、DPI 换算在物理像素下完成、多屏取图标所在屏工作区。
- [ ] 配色：`TryFindResource` 全部命中时无硬编码残留；主题/强调色改变后再次显示即为新配色。
- [ ] 渲染：保留 `RenderMode.SoftwareOnly` 的原因已注明；睡眠唤醒/分辨率切换/HDR 切换后 OSD 内容不空白、不冻结。
- [ ] 无 UI 线程外访问 `Application.Current` 导致 `null` 的情况；`Application.Current` 为空时的回退不崩。

### 3.5 主面板居中定位（文件 7、10）

- [ ] 居中公式符号正确：`x = iconCenter.X − 可见宽/2 − margin.Left`；可见宽 = `windowWidth − margin.Left − margin.Right`（窗口无透明投影边距，边距只来自 DWM）。
- [ ] RTL 布局下回退分支仍用 `isLeftToRight` 分支；居中分支与方向无关（居中天然对称）。
- [ ] 回退分支（取不到图标矩形 / 图标在溢出浮层）与基线一致，不被居中逻辑污染。
- [ ] `TryConfirmLocation` 夹回显示器逻辑未被绕过；夹回后不出现窗口半截在屏外。
- [ ] 顶部/底部任务栏 → 水平居中；左侧/右侧任务栏 → 垂直居中；`PivotAlignment` 语义未破坏 `SwitchWindowMover` 的子类行为。
- [ ] 三个窗口的根 `Grid` 均无 `Margin`（曾为 `Margin="8"` 的投影留白），窗口边缘只由 1px 描边与 12px 圆角构成，无 `DropShadowEffect`。

### 3.6 工程与体积（文件 10、11）

- [ ] `.csproj` 仅新增 `Views\BrightnessOsdWindow.cs` 一项；未新增 NuGet（仍为 2 个）、未新增位图/图标文件、未新增 `.resx` 键。
- [ ] 新增文件为 `Compile` 项而非 `Page`；BOM/CRLF 与仓库既有风格一致（`AppController.cs`、`ScrollWindow.xaml`、`ViewManager.cs` 保持原 LF，其余保持 CRLF）。
- [ ] `Monitorian.Test`、`Installer` 未改；安装器版本号/升级逻辑无需变更。
- [ ] 补丁为 `git diff --binary`，含新增文件与两个 `.ico`；回滚命令有效。

---

## 4. 验收环境矩阵

| 维度 | 取值 | 要求 |
|---|---|---|
| 系统 | Win10 21H2/22H2、Win11 22H2/23H2/24H2 | 至少覆盖 Win10 + Win11 各一台 |
| 位数/运行时 | Win10/11 x64，.NET Framework 4.8 | 进程应为 64 位（任务管理器「详细信息」无 `*32` 标记） |
| 缩放 | 100% / 125% / 150% / 175% / 200% | 125% 与 150% 必测（半像素/描边最易暴露） |
| 显示器 | 单屏；双屏同 DPI；双屏异 DPI（如 100%+150%） | 双屏必测，重点看跨屏定位与 OSD |
| 任务栏 | 底部 / 顶部 / 左侧 / 右侧；自动隐藏开/关；Win11 图标居中/左对齐 | 四方向 + 自动隐藏必测 |
| 主题 | 深色 / 浅色 / 跟随系统；强调色改一次；高对比度开一次 | 强调色与高对比度必测 |
| 语言 | 简体中文 / English / 日本語（长文本压力） | 中日英各测一轮主面板与菜单 |
| 鼠标 | 普通 125 Hz；高回报率 ≥1000 Hz（或快速连续滚轮） | 钩子开销复核 |
| 显示器硬件 | 支持 DDC/CI 的显示器 ≥1 台（可无硬件时用「无受控显示器」分支验证不崩溃） | 亮度读写为验收主线 |

记录要求：每条用例留存「系统版本 + 缩放 + 任务栏位置 + 截图/录屏」，失败项附 `Event Viewer → Windows 日志 → 应用程序` 中的 `.NET Runtime` 报错原文。

---

## 5. 功能验收用例

共 54 条：**P0 42 条**（外观交互、托盘滚轮、OSD、定位、稳定性主线），**P1 12 条**（主题语言、性能稳定性）。用例编号前缀：`UI-` 主面板 / `TH-` 主题语言 / `TR-` 托盘滚轮 / `OSD-` 浮窗 / `POS-` 定位 / `RG-` 回归。

### 5.1 主面板外观与交互（P0）

| ID | 步骤 | 预期 |
|---|---|---|
| UI-01 | 双击托盘图标打开主面板 | 出现圆角 12 卡片 + 1px 描边，**无投影/光晕**；四角无直角残留、无黑边；无系统标题栏 |
| UI-02 | 拖动亮度滑块到 0/50/100 | 轨道 4px 圆头、填充随值变化、Thumb 为 18px 圆形；悬停时 Thumb 放大到约 1.16× 且不抖动；数值同步 |
| UI-03 | 连续把亮度从 100 降到 99 | 数值标签宽度不变，不引发右侧元素位移（等宽数字生效） |
| UI-04 | 打开「Unison」后拖动任一滑块 | 联动显示器同步变化；Unison 状态以外环可见区分，不遮挡滑块 |
| UI-05 | 打开 Range / Contrast 后观察 | 双端 Range 端点显示为 3×16 细线、中间选区高亮；环境光标记为细竖线且绘制在轨道之上 |
| UI-06 | 右键托盘图标出菜单 | 菜单为同款卡片；开关为 34×18 胶囊，开/关状态可辨（位置 + 颜色），整行悬停高亮 |
| UI-07 | 键盘操作菜单（↑↓ Enter Esc） | 焦点可见、回车切换、Esc 关闭；无焦点丢失 |
| UI-08 | 点击显示器名称旁的图标按钮（4 个） | 字形与 `Images/glow/preview.png` 一致：括号、H、圆角对比度框（无填充）、梯形标识；四个图标视觉大小一致；悬停有背景反馈、按下有按压态、功能与基线一致 |
| UI-09 | 展开身份信息并编辑文本 | 文本可输入/确认，卡片高度自适应增长，不裁切、不出滚动条抖动 |
| UI-10 | 打开滚动设置浮窗 | 4 个反转项为开关行；滚轮/键盘可操作；浮窗与主面板同款卡片、位置贴按钮 |
| UI-11 | 接入 3 台以上显示器 | 列表出现滚动条、窗口不超出屏幕；最后一行完整可见 |
| UI-12 | 无受控显示器（或 DDC/CI 关闭）时打开 | 不崩溃，显示原有提示文案；卡片尺寸不塌陷 |

### 5.2 主题、语言、辅助功能（P1）

| ID | 步骤 | 预期 |
|---|---|---|
| TH-01 | 切换系统深/浅色（或 `/theme Light`） | 全部元素颜色跟随：卡片、描边、轨道、填充、Thumb、文字、开关、菜单、浮窗；无暗色残留 |
| TH-02 | 在 Windows 设置改强调色 | 滑块填充/Thumb 描边/开关开启色/OSD 进度条同步更新 |
| TH-03 | 开启高对比度 | 可读、不崩、控件仍可操作（不要求完美适配，记录为已知限制） |
| TH-04 | 切换为 日本語 / English | 无截断、无重叠、无新增硬编码中文；`TextTrimming` 生效 |
| TH-05 | 150% 缩放截图放大检查 | 文字 ClearType 清晰、1px 描边无双线/断线、圆角无锯齿 |
| TH-06 | `/texture Thick` 启动 | 恢复亚克力模糊；此时卡片退化为直角（文档已声明） |
| TH-07 | 带 `/main_background #FF0000` 启动 | 主面板卡片背景变红（不是窗口外框变红） |

### 5.3 托盘图标与滚轮（P0）

| ID | 步骤 | 预期 |
|---|---|---|
| TR-01 | 深色任务栏 / 浅色任务栏各看一次 16–48px | 图标清晰：深色任务栏显示白色太阳、浅色显示近黑太阳；小尺寸不糊 |
| TR-02 | 鼠标悬停在托盘图标上滚动滚轮 1 格 | 亮度变化 ±2%；主窗口未打开时出现 OSD |
| TR-03 | 连续滚 10 格 | 累计 ±20%；OSD 数值实时更新、等宽不跳动 |
| TR-04 | 开启「反转滚动方向」再滚 | 方向反转 |
| TR-05 | 带 `/noiconwheel` 启动后滚轮 | 不调整亮度、不弹 OSD；托盘左/右键仍正常 |
| TR-06 | 鼠标悬停托盘图标 → 按住左键拖动图标 → 松开 | **图标可正常拖动**（旧遮罩窗会阻断）；拖动结束不弹出主面板 |
| TR-07 | 托盘右键菜单 | 正常弹出、项可点 |
| TR-08 | 鼠标移出托盘 1 s 后在别处滚动 | 不触发亮度变化；用 Process Explorer 看 `WH_MOUSE_LL` 钩子已卸载 |
| TR-09 | 同时运行两个实例 | 两者都能滚轮调亮度、都不崩；关闭其一不影响其二 |
| TR-10 | 鼠标快速连续滚动（≥1000 Hz 设备） | 不掉帧、不卡顿、无事件丢失堆积 |

### 5.4 OSD 浮窗（P0）

| ID | 步骤 | 预期 |
|---|---|---|
| OSD-01 | 滚轮触发 OSD 后立即在 OSD 上点击 | 点击穿透，不夺焦点、不打断下方窗口输入 |
| OSD-02 | OSD 显示时按 Alt+Tab | 任务切换列表中没有 OSD |
| OSD-03 | 停止滚动等待 1.5 s | 180 ms 内平滑淡出；再滚动立即重新出现 |
| OSD-04 | 主面板已打开时滚轮 | 主面板数值更新，**不弹** OSD |
| OSD-05 | 多屏时在副屏托盘图标上滚轮 | OSD 出现在副屏、显示该显示器名称；数值正确 |
| OSD-06 | 任务栏在顶部时滚轮 | OSD 出现在图标下方，不越出工作区 |
| OSD-07 | 图标贴近屏幕左右边缘时滚轮 | OSD 被夹回工作区，完整可见 |
| OSD-08 | 睡眠唤醒 / 改分辨率 / 切 HDR 后再滚轮 | OSD 正常绘制，不空白、不冻结、不残影 |
| OSD-09 | 深色 / 浅色主题下各看一次 | 配色跟随主面板 token，进度条为强调色 |

### 5.5 主面板定位（P0，本轮新增）

| ID | 步骤 | 预期 |
|---|---|---|
| POS-01 | Win11 居中任务栏，点托盘图标 | 卡片**水平居中于图标**：图标中心对准卡片横向中点（用屏幕标尺或截图比对，误差 ≤ 2px） |
| POS-02 | Win10 右对齐任务栏，点托盘图标 | 同上居中；图标贴右缘导致越界时窗口被夹回、整体仍完整可见（记录为可接受降级） |
| POS-03 | 让托盘图标增减（显示/隐藏某个图标）后再点 | 面板位置随之更新，不残留旧位置 |
| POS-04 | 任务栏移到左/右（垂直任务栏），点托盘图标 | 卡片在垂直方向居中于图标 |
| POS-05 | 任务栏移到顶部，点托盘图标 | 卡片出现在图标下方、水平居中 |
| POS-06 | 双屏异 DPI，在副屏托盘图标上点击 | 出现在副屏、居中、无跨屏错位；150% 下仍居中 |
| POS-07 | 点溢出浮层（`^`）里的隐藏图标 | 面板贴在溢出面板外侧，**不遮挡浮层**；该行为与基线一致 |
| POS-08 | Win11 观察卡片下沿与任务栏间距 | 约 12px（`KeepsDistance`），不再出现 12+8=20px 的额外缝隙 |
| POS-09 | Win10 观察卡片下沿 | 与任务栏贴齐，无透明缝、无投影光晕 |
| POS-10 | 任务栏自动隐藏，唤出后点图标 | 面板位置正确、不压住任务栏、不被任务栏盖住 |
| POS-11 | 在显示器设置里改缩放 100%→150%（应用未重启） | 再次点击时面板仍居中、尺寸正确 |

### 5.6 回归与稳定性（P1）

| ID | 步骤 | 预期 |
|---|---|---|
| RG-01 | 系统启动自启（StartupAgency） | 开机后托盘图标出现、可点击、可滚轮 |
| RG-02 | 反复「点托盘 → Esc 关闭」200 次 | 无句柄/GDI 增长异常（Process Explorer 观察波动 < 5%），无卡顿、无内存持续上涨 |
| RG-03 | 反复滚轮 500 次（含主面板开/关） | 进程内存稳定、CPU 无持续占用；关闭后回到空载 |
| RG-04 | 卸载/重装/升级安装 | 配置、启动项、托盘行为保持；无残留注册表/文件 |
| RG-05 | 长时间挂机 8 h（含睡眠唤醒 2 次） | 托盘可用、钩子可重新挂载、OSD 可再次显示、无崩溃日志 |

---

## 6. 性能与资源验收

| 指标 | 方法 | 阈值 |
|---|---|---|
| 空载 CPU | 进程挂起托盘 10 min，任务管理器「CPU 时间」增量 | ≈ 0（< 1 s / 10 min） |
| 滚轮时 CPU | 连续滚动 10 s，记录 CPU 峰值 | 单核 < 3%（钩子只过滤滚轮，不参与重绘） |
| 内存 | 冷启动后与 30 min 后对比 | 增量 < 3 MB |
| 句柄 / GDI 对象 | 打开关闭面板 200 次前后对比 | 增长 < 50 且不随次数线性上升 |
| 主面板显示耗时 | 点图标到卡片可见（录屏逐帧） | ≤ 120 ms（与基线无明显退化） |
| OSD 首帧耗时 | 首格滚轮到 OSD 可见 | ≤ 150 ms |
| 绘制开销（无投影） | 观察 GPU/CPU（WPF 软渲染关闭时） | 面板已去掉 `DropShadowEffect`，无位图模糊开销；仍应无明显掉帧 |

---

## 7. 体积、依赖与工程验收

| 检查 | 基线 | 目标 | 判定 |
|---|---:|---:|---|
| 新增 NuGet | 2 | 2 | 相等 |
| 新增位图/图标文件 | — | 0（仅替换 2 个 `.ico`） | 相等 |
| 新增/修改 `.resx` 键 | 20 个文件 | 0 | 相等 |
| `Monitorian.Core.dll` | 419,328 B | 436,736 B | +17,408 B |
| `ScreenFrame.dll` | 65,536 B | 66,560 B | +1,024 B |
| 合计原始增量 | — | +18,432 B | 相对解压后 829.6 KB 约 **+2.2%** |
| deflate 后增量 | — | +8,889 B | 相对便携包 343.5 KiB 约 **+2.5%** |
| WiX 安装包 | 561.1 KB（上游） | ≤ +3% | 实测后填入 |

复核方式：同版本 .NET SDK 分别构建基线与改造版 Release，比对 `obj/*.baml` 与两个 dll 大小，并按 `zlib.compress(level=9)` 估算压缩后差量。

---

## 8. 交付物验收清单

| 交付物 | 要求 |
|---|---|
| `Monitorian-modern-ui-src.zip` | 解压后为完整工程（不含 `.git`）；能直接 `msbuild`；与补丁应用结果逐字节一致 |
| `patch/modern-ui.patch` | `git apply --check` 干净通过；含新增文件与 `.ico`；回滚命令有效 |
| `README.md` | 分析、改动、实测体积、位数结论、验证、限制与本文数据一致 |
| `ACCEPTANCE.md` | 本文件；验收后在此填写结论与偏差 |
| `tools/validate_xaml.py` | 在交付目录可独立运行，输出 `0 problems` |
| `preview.png` / `osd.png` / `icons.png` | 与实现一致（尺寸、圆角、令牌值、图标造型）；不作为验收依据，仅作参考 |

---

## 9. 缺陷分级与通过标准

| 级别 | 定义 | 例子 |
|---|---|---|
| Blocker | 崩溃、无法调亮度、托盘不可点击/不可拖动、卡死、启动失败 | 钩子弹窗异常、XAML 解析异常 |
| Major | 主流程功能缺失、主题大面积残留、文字被截断、定位明显错位（> 8px） | 亮色下轨道仍是暗色、图标不在窗口下方 |
| Minor | 细节不齐但可用 | 圆角发虚、hover 过渡略生硬 |
| Trivial | 文案/像素级微调 | 间距差 1px |

**准出**：Blocker = 0；Major = 0；P0 用例 100% 通过；P1 用例 ≥ 95% 通过且未通过项均为 Minor/Trivial 且已登记；构建 0 error / 0 warning；单测全绿；体积增幅 ≤ 3%。

**退回条件**：出现任一 Blocker；或 P0 有 2 条以上未通过；或体积增幅 > 3%；或存在未经评估的第三方依赖引入。

---

## 10. 签字确认

| 角色 | 姓名 | 结论（通过 / 有条件通过 / 退回） | 备注 | 日期 |
|---|---|---|---|---|
| 代码审查（XAML/UI） | | | | |
| 代码审查（C#/Win32） | | | | |
| 功能验收（Win11） | | | | |
| 功能验收（Win10） | | | | |
| 性能/体积 | | | | |
| 发布负责人 | | | | |

**验收记录**（填写实际环境与偏差）：

```
Win10 版本：______   Win11 版本：______
缩放：______   任务栏位置：______   显示器数：______
P0 通过：__/__   P1 通过：__/__
遗留问题（编号/级别/说明）：
体积实测：Core ______ B  ScreenFrame ______ B  安装包 ______ KB
```
