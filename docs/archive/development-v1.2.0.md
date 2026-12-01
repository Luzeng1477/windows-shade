# 历史开发说明（1.2.0 重构前）

仅作留档；路径、构建命令和测试入口已变更，当前流程见根 README。

# 窗影 · Window Shade

Windows 窗口局部调暗工具。当前开发版本 **1.2.0（待运行验收）**，提供标准 **MSI 当前用户安装包**。完整源码、图标原图、构建脚本及安装脚本均保存在本项目中。

独立的 Windows 桌面项目，不依赖在线服务。普通用户见 [基础使用教程](docs/usage.md)，版本取舍与测试记录见 [项目历史](docs/project-history.md)。

## 使用效果

![窗影使用效果：单独调暗指定软件窗口，其他窗口保持原有亮度](docs/media/window-shade-demo.png)

为指定软件单独调节遮罩暗度，其他窗口保持原有亮度。图中遮罩暗度为 70%。

1.2.0 已完成编译与 MSI 安装/卸载验证；本机 Smart App Control 拦截未签名程序，基础、托盘、跟随及新增快捷操作的运行检查尚未执行。1.1.3 的通过记录不代表 1.2.0 已验收。正式分发前需要在允许运行的测试环境完成验收或使用受信任代码签名；不要关闭系统安全策略。

## 直接安装和使用

安装包：`installer-output/WindowShade-1.2.0-x64.msi`。

1. 从托盘退出旧便携版窗影，避免新旧程序同时运行。
2. 双击 MSI，按中文向导选择安装位置。
3. 可选桌面快捷方式和登录 Windows 后托盘启动，两项默认关闭。
4. 安装后在开始菜单搜索“窗影”并打开。
5. 点击“选择窗口并关联”，选择微信、腾讯视频等窗口，再调节暗度。
6. 旧便携版用户可点击“导入旧版设置”，选择旧版 `dist/data/settings.json`。相同软件已有规则时保留现有设置，不覆盖。

默认安装位置：`%LOCALAPPDATA%\Programs\WindowShade`，只为当前用户安装，正常情况下不需要管理员权限。

快捷键：

- `Ctrl + Alt + F8`：暂停 / 恢复全部遮罩。
- `Ctrl + Alt + F9`：打开面板。
- `Ctrl + Alt + F10`：按住临时看清鼠标所在的已启用遮罩窗口，松开任一组合键恢复；不改变保存的暗度。
- `Ctrl + Alt + ↑` / `↓`：减浅 / 加深鼠标所在窗口的遮罩，默认每次 5%，范围 0～95%，调整后保存。
- 面板右上角“快捷键设置”：点击输入框录入新组合，可分别禁用、恢复默认、设置 1～20% 步长；保存时检测系统占用并指出具体功能。
- 临时看清在切换前台窗口、目标隐藏/最小化、暂停、打开面板/设置/区域编辑、锁屏通知、休眠通知或退出时结束。临时看清只针对开始时的那个窗口，不随鼠标移动切换目标。
- 设置窗口打开期间全局快捷键暂时停用，取消后恢复原配置；仍可用托盘打开或退出。
- 面板“×”只隐藏窗口和任务栏按钮，右下角通知区域图标继续保留（可能在上箭头展开区）。
- 单击窗影托盘图标恢复面板和任务栏；右键可打开、暂停或“退出窗影（移除全部遮罩）”。
- 快捷键只是辅助入口；冲突不会影响托盘操作。托盘注册失败时程序会保持面板可见，避免隐藏后无入口。

卸载：Windows **设置 → 应用 → 已安装的应用 → 窗影 → 卸载**。安装、维修、卸载由 Windows Installer 管理，没有单独的自定义卸载 EXE。

安装包和程序尚未进行商业代码签名。其他电脑仍可能按其安全策略显示未知发布者或阻止未签名程序；不要关闭系统安全策略来规避，正式广泛分发应配置可信代码签名。

## 功能与边界

已实现：

- 关联软件窗口，每个软件独立保存暗度与启用状态。
- 跟随窗口移动、缩放、最小化与关闭。
- 鼠标穿透，正常点击、滚动、输入。
- 整个窗口或仅内容区遮罩；框选相对区域后随窗口大小缩放。
- 选择同时覆盖同一程序的其他窗口。
- 托盘、全局暂停快捷键、规则持久化和旧版设置导入。
- 软件重启后按进程路径及窗口类自动尝试关联，必要时重新选择窗口。

限制：

- 调暗降低可读性，不是物理侧视防窥或截图/录屏保护。
- 窗口事件触发跟随，高频事件按约 16ms 合并；250ms 检查已跟踪窗口，1.5 秒扫描兜底。新窗口发现有短暂延迟，不能保证拖动时零露边。
- 独占全屏、受保护视频、特殊浮窗、管理员软件，以及多显示器混合 DPI 需要逐项实测。
- 腾讯视频先使用普通窗口或无边框模式测试；其他进程的独立播放器/预览窗需单独关联。
- 同一程序多个相似窗口时，优先跟随本次选中的窗口；重启后默认选匹配窗口中较大的一个。

## 开发环境

主程序使用 C#、WPF、Windows Forms 遮罩和 Win32 窗口接口，目标为 **.NET Framework 4.8 / x64 / Windows 10 1809+、Windows 11**。

基本构建只需要 Windows 自带的 .NET Framework 编译器，不依赖 Node.js、React 或在线 API，也不需要安装 .NET SDK。

开发建议：

- 编辑器：Visual Studio（安装“.NET 桌面开发”及 .NET Framework 4.8 开发工具），或 VS Code。
- 命令行：Windows PowerShell 5.1 或 PowerShell 7。
- 打包：WiX Toolset **3.14.1** 的 `candle.exe`、`light.exe` 和 `WixUIExtension.dll`。
- 修改图标时额外需要 Python + Pillow；已有 ICO 不需要 Python 即可构建。

### 第一次准备 MSI 工具链

在项目根目录运行：

```powershell
.\scripts\bootstrap-wix.ps1
```

脚本从 WiX 官方 GitHub Release 下载固定版本 ZIP，检查 SHA-256 后解压到项目 `tools/wix`，不向系统安装开发工具。需要网络访问。

固定来源：

- https://github.com/wixtoolset/wix3/releases/tag/wix3141rtm
- 文件：`wix314-binaries.zip`
- SHA-256：`6ac824e1642d6f7277d0ed7ea09411a508f6116ba6fae0aa5f2c7daa2ff43d31`
- 哈希也可交叉核对 Tauri 官方仓库中 Windows MSI bundler 的 `WIX_SHA256`。更新工具链时必须同步验证来源和哈希，不要只改 URL。

`tools` 是可重新生成的本地工具目录，不属于发给普通用户的安装内容。

## 日常构建与调试

### 只构建程序

```powershell
cd <你的源码目录>\window-shade
.\build.ps1 -OutputDirectory build/app
```

输出：

```text
build/app/WindowShade.exe
build/app/WindowShade.exe.config
```

然后从托盘退出旧实例，运行：

```powershell
.\build\app\WindowShade.exe
```

程序具有单实例互斥；旧版或已安装版仍在运行时，新进程会提示去托盘打开面板。不要为了调试强行结束可能还在保存设置的用户进程。

默认输出目录为 `build/app`，也可通过 `-OutputDirectory` 指定其他位置。正在运行的程序可能锁住对应 EXE；构建前先从托盘退出该构建实例。

### 演示窗口

```powershell
.\build\app\WindowShade.exe --demo
```

演示窗包含可编辑文本、点击计数和彩色区域，可用来检查鼠标穿透、移动、缩放、最小化和遮挡层级，避免拿私人聊天内容做自动化测试。

### Visual Studio 调试

打开 `WindowShade.csproj`，使用 x64 配置。编译器会将 XAML 和图标作为资源嵌入 EXE，而不是依赖外部图片文件。

主要断点位置：

- `Controller.AddRule`：窗口绑定和重新选择。
- `Controller.ImportSettings`：旧版设置导入。
- `ShadeEngine.Tick`：窗口发现、规则匹配和遮罩状态。
- `ShadeForm.Follow`：位置、透明度和 Z 序。
- `Rule.SetRegion` / `Rule.Region`：物理坐标和相对区域转换。
- `SettingsStore.Load` / `Save`：配置读取、原子保存。

`WindowEvents` 使用进程外 WinEvent 监听并忽略自身进程；回调只标记变化，不枚举进程或直接移动遮罩。`ShadeEngine` 合并事件后在界面线程读取最新边界；空闲后不保留高频帧定时器。每 250ms 校验缓存目标、每 1.5 秒扫描一次作为兜底；暂停或无规则时跳过周期工作。事件注册失败时回退 70ms 跟随检查。事件回调委托保留至解除监听，退出时取消排队更新。

## 配置保存与迁移

安装版和新构建版使用：

```text
%LOCALAPPDATA%\WindowShade\data\settings.json
%LOCALAPPDATA%\WindowShade\data\settings.json.bak
```

- 升级和卸载不删除个人规则，重装后继续使用。
- 自动保存采用临时文件与替换方式，上一份设置保留为 `.bak`。
- 初次运行发现程序旁有旧版 `data/settings.json`，且用户数据目录尚无设置时，会校验后复制；原文件不改动。
- “导入旧版设置”支持合并，按软件进程名及路径去重，已有规则优先。
- 不保存窗口标题，不读取聊天文字，不截图，也没有联网请求。
- 出现配置读取错误时原文件仍保留。手工调试配置前请先从托盘退出程序并备份文件。

软件规则对应进程路径和窗口类；软件更新更换路径、窗口类或独立进程后，可以重新绑定。

## 测试

### 程序基础检查

```powershell
$test = Start-Process .\build\app\WindowShade.exe -ArgumentList '--self-test' -PassThru -Wait
$test.ExitCode
Get-Content .\build\app\self-test-result.txt
```

当前 16 项检查：相对区域、负坐标显示器、缩放、参数限幅、进程/路径/窗口类匹配、序列化、图标解码，以及迁移不覆盖原配置、非法导入拒绝。

### 原生窗口跟随检查

```powershell
$test = Start-Process .\build\app\WindowShade.exe -ArgumentList '--follow-self-test' -WindowStyle Hidden -PassThru -Wait
$test.ExitCode
Get-Content .\build\app\follow-self-test-result.txt
```

检查只创建并操作自身测试窗口，不读写个人规则。覆盖事件驱动移动、事件合并、移动不扫描窗口、连续移动、缩放、最大化、最小化和还原、遮挡层级、暂停、局部及内容区、隐藏重现、置顶、空闲和退出。输出的移动事件延迟是单次合成测试的观测值，不代表实际帧率或跨机器性能承诺。混合 DPI 多屏、受保护视频仍需人工实测。
### 快捷操作检查

```powershell
$test = Start-Process .\build\app\WindowShade.exe -ArgumentList '--shortcut-self-test' -WindowStyle Hidden -PassThru -Wait
$test.ExitCode
Get-Content .\build\app\shortcut-self-test-result.txt
```

检查只操作自身测试窗口，使用模拟按键状态和独立临时配置，不注入键盘输入、不修改个人规则。覆盖按键与修饰键释放、前台切换、锁屏/休眠通知、隐藏、暂停、禁用、重复组合、占用、步长限幅、配置往返和清理。原生冲突探针短暂注册 Ctrl+Alt+Shift+F24 后释放。当前受本机应用控制限制未运行；模拟锁屏通知不等于真实锁屏验收。详见 [快捷操作实现与验收](docs/quick-controls.md)。

### MSI 安装与卸载验证

```powershell
.\scripts\test-installer.ps1
```

测试会：

1. 使用独立 QA UpgradeCode 构建 `WindowShade-QA.msi`。
2. 使用独立 `build/qa-app` 构建目录，只将测试产品安装到项目的 `qa/msi-installed`，不锁定正在试用的正式构建。
3. 检查当前用户登记、开始菜单 .lnk 文件实际存在且目标正确、设置中的可见应用登记，以及默认未启用开机启动。
4. 运行安装后程序的基础、托盘、原生窗口跟随和快捷操作检查；应用控制拦截后将余下运行检查记为未执行。
5. 使用该 MSI 的精确 ProductCode 调用 Windows Installer 卸载。
6. 检查程序和 QA 快捷方式清理情况。

测试不会导入真实规则，不会使用正式产品的注册表项或 UpgradeCode。它会暂时向当前用户的 Windows Installer 和开始菜单登记 QA 产品，完成后卸载。需要允许正常桌面进程与注册表操作的开发环境。

安装后另执行 6 项原生托盘检查：Shell 注册可见、面板隐藏/任务栏按钮移除后图标仍在、隐藏时刷新、面板恢复、单击事件与右键事件分离，以及退出移除图标。独立运行命令为 `WindowShade.exe --tray-self-test`。

结果与日志保存在 `qa/msi-test-result.txt`、`qa/msi-install.log`、`qa/msi-uninstall.log`。如果系统阻止执行，脚本会如实记录 `BLOCKED/FAILED`，不要把这当作通过。

上一版验证：1.1.3 MSI 安装、开始菜单实际快捷方式及目标、可见应用登记、默认选项、程序 16 项检查、托盘 6 项检查、原生跟随 20 项检查及原生卸载均通过。WiX 的附加 ICE 静态验证被系统策略限制，未执行；没有关闭系统策略。腾讯视频全屏和混合 DPI 尚未实测。

## 打包安装版

```powershell
.\build-installer.ps1
```

此命令依次：

1. 调用 .NET Framework 编译器生成 `build/app` 暂存程序。
2. 读取 EXE 的 `FileVersion`，取前三段作为 MSI 产品版本。
3. 用 WiX 编译并链接中文 MSI，嵌入程序、配置和安装版说明。
4. 输出到 `installer-output/WindowShade-<版本>-x64.msi`。

不打包 旧便携版数据、用户规则、测试文件、编译器、源码或个人路径配置。普通用户只需要 MSI；源码另行保留或按需分发。

安装向导可以选择目录、桌面快捷方式和开机启动。开始菜单入口必装。旧便携设置在安装后的主面板导入，不在 MSI 内执行外部脚本。

MSI 本身没有产品自定义 EXE/DLL 安装卸载操作，安装和卸载由 Windows 标准服务执行。配置迁移发生在程序运行时。

## 后续发版步骤

1. 修改源码、XAML 或图标。
2. 在 `src/AssemblyInfo.cs` 同步更新 `AssemblyVersion` 和 `AssemblyFileVersion`，例如 `1.2.0.0`。MSI 自动取 `1.2.0`，第四段不用于 MSI 升级比较。
3. 更新本 README、`CHANGELOG.md` 和 `installer/安装版使用说明.txt` 中的功能和版本信息。
4. 运行构建、基础检查和 `scripts/test-installer.ps1`。
5. 手动检查正常窗口跟随、暗度、穿透、局部范围、最小化、暂停快捷键、退出及已有设置升级保留。
6. 最后重新运行正式 `build-installer.ps1`，确保发出的不是 QA 包。
7. 为广泛分发配置可信代码签名。不要将证书私钥或密码提交到源码。
8. 计算并记录安装包 SHA-256：

```powershell
Get-FileHash .\installer-output\WindowShade-1.2.0-x64.msi -Algorithm SHA256
```

9. 发布正式 MSI、更新说明和哈希。不要发布 `WindowShade-QA.msi`、`.wixpdb`、工具目录或用户数据。
10. 需要交付源码时另建源码归档，包含 `src`、`assets`、`installer`、`scripts`、项目和文档，排除 `tools`、`build`、`qa`、`dist`、`local-only`、`installer-output`。

升级关键约束：

- **保持正式 `UpgradeId` 不变**，Windows 才能识别同一个软件家族。
- QA 和正式产品的 UpgradeCode、注册表根和开机启动值必须分开。
- 不要随意更换已有组件 GUID，除非理解 MSI 组件规则。
- 每次链接会生成新的 ProductCode；当前允许同版本重装/替换，较老版本不能覆盖新版本。
- 自定义安装目录通过当前用户 InstallPath 登记恢复，卸载也使用该实际目录。
- 原生安装包默认未签名；代码签名及企业应用控制兼容应纳入正式发版检查。

## 图标维护

设计：靛蓝圆角底，两层明暗窗格，表达“窗口 + 遮罩”。由内置 imagegen 生成，无文字。

- `assets/window-shade.png`：透明 PNG 原图。
- `assets/window-shade.ico`：Windows 多尺寸图标。
- `assets/ICON-PROMPT.md`：完整生成提示词、来源和转换说明。

替换 PNG 后运行：

```powershell
python -m pip install Pillow
python .\scripts\convert-icon.py
.\build-installer.ps1
```

转换只缩放和封装 16–256 像素 ICO，不另外修改设计。EXE 资源、窗口、托盘、安装产品和快捷方式共用图标。

Windows 资源管理器可能缓存旧图标。先检查新文件的图标与实际版本，不要把强制清空系统图标缓存当作构建步骤。

## 源码结构

| 路径 | 用途 |
| --- | --- |
| `src/App.cs` | 启动、面板、托盘、快捷键、导入与程序检查 |
| `src/AssemblyInfo.cs` | 程序名称及版本号，MSI 版本来源 |
| `src/MainWindow.xaml` | WPF 界面 |
| `src/ShadeEngine.cs` | 透明遮罩、窗口跟随、区域编辑 |
| `src/Native.cs` | Win32/DWM 窗口接口 |
| `src/NativeTray.cs` | 独立通知消息窗口、Shell 托盘图标、菜单及注册恢复 |
| `src/TraySelfTest.cs` | 原生通知区域生命周期检查 |
| `src/ShortcutOptions.cs` | 快捷键配置、校验和默认值 |
| `src/QuickControls.cs` | 注册、临时看清状态与快速调节 |
| `src/ShortcutDialog.cs`、`src/QuickFeedback.cs` | 设置窗口与无焦点提示 |
| `src/ShortcutSelfTest.cs` | 快捷操作检查 |
| `src/WindowEvents.cs` | WinEvent 事件监听与释放 |
| `src/FollowSelfTest.cs` | 自有窗口的原生跟随集成检查 |
| `src/Models.cs` | 规则、区域计算、持久化与迁移 |
| `assets/` | 图标原图、ICO 和生成记录 |
| `installer/WindowShade.wxs` | MSI 产品、文件、快捷方式、升级和可选功能 |
| `installer/WindowShadeUI.wxs` | 中文安装向导，无额外许可协议页面 |
| `installer/安装版使用说明.txt` | 安装到用户电脑的简短说明 |
| `scripts/bootstrap-wix.ps1` | 固定版本工具链准备 |
| `scripts/convert-icon.py` | PNG → 多尺寸 ICO |
| `scripts/test-installer.ps1` | 独立 QA 安装/卸载测试 |
| `build.ps1` | 主程序编译 |
| `build-installer.ps1` | MSI 完整打包 |
| `WindowShade.csproj` | Visual Studio / MSBuild 工程 |
| `build/`、`installer-output/` | 可重新生成的构建结果 |
| `local-only/` | 本机旧便携版及个人设置备份，不提交 Git |
| `docs/archive/portable-v1.md` | 原便携版说明留档 |
| `docs/usage.md` | 面向普通用户的基础教程 |
| `docs/project-history.md` | 方案取舍、验证结论及整理记录 |

## 打包方案记录

早期试用了 Inno Setup EXE。安装成功，但这台电脑的应用控制策略阻止其生成的独立卸载 EXE，因此正式交付改为标准 MSI。

废弃的 Inno 安装脚本、语言文件和旧测试脚本已清理，方案取舍与验证结论见 `docs/project-history.md`。当前只维护 MSI 安装包。没有修改或绕过 Windows 安全策略。

## 参考资料

- Windows SetWindowPos：https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-setwindowpos
- 分层窗口与鼠标穿透：https://learn.microsoft.com/windows/win32/winmsg/window-features
- WiX 官方工具包：https://github.com/wixtoolset/wix3/releases/tag/wix3141rtm
- WiX UI 维护资料：https://docs.firegiant.com/wix3/wixui/wixui_customizations/

## 当前验证记录

- 1.2.0：构建及 MSI 安装、登记、卸载通过；程序运行被 Smart App Control 拦截，运行检查未完成。

- 1.0 便携版：界面及已有微信规则跟随已观察到；用户开始试用后停止自动点击。
- 1.1.1 安装版：程序构建、图标资源和迁移等 16 项检查通过；原生通知区域生命周期另有 6 项检查通过。
- 1.1.2 独立 MSI QA：当前用户安装、开始菜单快捷方式存在且目标正确、可见应用登记、默认不开机启动、安装后检查和原生卸载清理通过。
- WiX ICE 附加静态检查被本机策略限制，未执行；编译链接及实际安装卸载已执行。
- 未验证：腾讯视频独占全屏、受保护视频、混合 DPI 多屏与其他机器的签名策略。

## 提交 Git 与发布附件

以本项目文件夹作为仓库根目录，避免把相邻项目一起提交。

`.gitignore` 已排除工具下载、编译产物、安装包、测试日志、本地备份、个人规则及证书私钥。提交前运行 `git status --short` 和 `git diff --cached` 检查实际暂存内容。

应提交：`src`、`assets`、`installer`、`scripts`、`docs`、项目文件、构建脚本及根目录文档。不要提交 `local-only` 中的旧版个人设置。正式 MSI 可以上传到代码仓库的 Release 附件；源码仓库保留可复现构建所需文件。

本地 `installer-output` 保留当前 1.2.0 MSI、源码压缩包及 SHA-256 清单。重新修改源码后应重新构建并更新对应发布附件，不要复用旧压缩包。

尚未选定开源许可证。上传代码不等于授予他人开源使用许可；如果计划公开供他人复用，应由项目所有者确定许可证后添加 LICENSE。




1.1.3 跟随实现与测试细节见 [窗口跟随优化记录](docs/follow-performance.md)。
