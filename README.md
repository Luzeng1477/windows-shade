# 窗影 · Window Shade

为指定 Windows 软件提供独立、可调节的调暗遮罩，跟随窗口移动和缩放，鼠标操作保持正常。其他软件亮度不变。

当前开发版本 **1.3.0 候选版**：增加前后台自动暗度，默认关闭，旧规则保持固定暗度；托盘快捷控制和场景预设尚未实现。Windows 10 1809+ / Windows 11，64 位，运行要求 .NET Framework 4.8。开发 SDK 与用户运行环境是两回事。功能说明与验证见[自动暗度开发记录](docs/auto-dimming.md)，1.2.2 记录见[恢复与合并记录](docs/restore-1.2.md)。

![窗影使用效果：单独调暗指定窗口](docs/media/window-shade-demo.png)

## 下载与使用

发布安装包见 [GitHub Releases](https://github.com/Luzeng1477/windows-shade/releases)。本地构建输出在 `installer-output/`，不提交 Git。Gitee 发行版需另外上传附件。

升级前从托盘退出旧版，双击 MSI 安装。开始菜单搜索“窗影”打开，关联目标软件并拖动暗度滑块。“×”只收起面板；单击托盘恢复，右键退出会移除遮罩。个人规则保留。

默认快捷键可在面板“快捷键设置”中修改、禁用或恢复默认：

| 操作 | 默认快捷键 |
| --- | --- |
| 暂停 / 恢复全部 | Ctrl+Alt+F8 |
| 打开面板 | Ctrl+Alt+F9 |
| 按住临时看清鼠标所在的关联窗口 | Ctrl+Alt+F10，松键恢复 |
| 减浅 / 加深遮罩 | Ctrl+Alt+↑ / ↓，默认每次 5% |

快速调节步长支持 1～20%，结果保存；临时看清不更改保存的暗度。托盘始终是独立入口，快捷键冲突不影响托盘。

需要自动切换时，在软件规则中勾选“按前后台自动调节暗度”，分别设置“正在使用”和“切到后台”的暗度（初始为 20% / 80%）。判断依据是窗口焦点，鼠标移过不会触发；同一规则下的多个窗口共用前后台状态。启用后固定暗度滑块暂不可调，取消勾选会恢复原固定暗度。快捷调暗修改鼠标所在规则当时生效的一档；临时看清松键后按当前焦点恢复，不修改保存值。

确认目标程序权限高于窗影时，底部会突出提示从托盘退出后以管理员身份重开。读取进程信息被拒绝时仅提示访问受限，也可能涉及进程保护；当前窗影已经提权时不再重复建议提权。定位失败或效果待确认的遮罩不计入成功跟随，权限问题解除后清除提示；不自动申请管理员权限。

[基础教程](docs/usage.md) · [版本记录](CHANGELOG.md) · [项目历史](docs/project-history.md)

## 常见问题与解决方法

### 安装后打不开，提示“智能应用控制已阻止可能不安全的应用”

这是 Windows 11 的智能应用控制拦截。当前安装包尚未进行受信任的代码签名，系统无法确认信誉或发布者时可能阻止运行；该提示本身不等于已经检测到病毒，也不代表文件已经通过安全验证。

本项目曾遇到该问题，用户在关闭智能应用控制后恢复了正常运行。如果你确认安装包来自本仓库的发行版，并决定采用这一方法，可在安装完成后按以下路径操作：

1. 打开 Windows **设置**，进入 **隐私和安全性**。
2. 进入 **Windows 安全中心**，点击 **打开 Windows 安全中心**。
3. 进入 **应用和浏览器控制**。
4. 点击 **智能应用控制设置**（部分版本显示为“智能应用控制”）。
5. 选择 **关闭**，按系统提示确认，再打开窗影。

**关闭会影响整台电脑的智能应用控制保护，并非只放行窗影。** 是否关闭由你自行决定，不是所有用户安装窗影都需要这一步。能否重新开启取决于 Windows 版本和更新状态：微软说明近期更新支持直接重新开启，较旧系统可能需要重置或重装；操作前请阅读本机提示及 [微软智能应用控制说明](https://support.microsoft.com/en-us/windows/security/threat-malware-protection/smart-app-control-frequently-asked-questions)。单位管理的电脑请联系管理员处理。

### 能选中窗口，但调节暗度没有效果（例如金铲铲 PC 端）

部分游戏或软件以管理员身份运行，普通权限的窗影可能无法正常覆盖。本项目在金铲铲 PC 端遇到过这一情况，以管理员身份重开窗影后恢复了效果。若遇到同样现象，或窗影底部提示权限不足：

1. 在任务栏右下角找到窗影托盘图标；如果没看到，点击 **上箭头** 展开隐藏图标。
2. 右键窗影图标，选择 **退出窗影**。仅点击面板右上角“×”会收起面板，程序仍在后台运行。
3. 找到窗影快捷方式或安装目录中的 `WindowShade.exe`，右键选择 **以管理员身份运行**，确认系统提示。
4. 打开目标软件，检查关联规则已启用，并再次调节暗度；必要时重新选择目标窗口。

管理员运行适用于权限差异，不保证解决所有遮罩无效的问题。如果仍无效，可尝试将游戏切换为窗口化或无边框窗口；独占全屏、受保护画面及进程保护仍可能限制遮罩效果。已经以管理员身份运行却仍提示访问受限时，请记录提示和显示模式反馈，不要反复提权或关闭游戏保护。

## 功能边界

- 调暗降低可读性，不是物理侧视防窥，不阻止截图或录屏。
- 遮罩和目标是独立窗口，事件驱动跟随仍不能保证移动时零露边。
- 独占全屏、受保护视频、管理员窗口及多屏混合 DPI 需要实际验证。
- 项目不读取聊天内容、不截图、不联网发送窗口内容。诊断日志不记录窗口标题、按键输入或配置内容。
- 当前安装包未进行受信任的商业代码签名；目标电脑的应用控制策略可能阻止运行。智能应用控制的处理方法与影响见上方“常见问题”，单位管理策略由管理员处理。

## 开发环境与首次准备

用户运行要求保持 .NET Framework 4.8；开发侧使用 `global.json` 指定的 .NET SDK。可以安装对应 SDK，或仅下载到忽略提交的 `tools/dotnet`：

```powershell
.\scripts\bootstrap-dotnet.ps1
.\scripts\bootstrap-wix.ps1
```

SDK 来自 Microsoft 官方安装脚本，WiX 3.14.1 来自官方 Release 并校验固定 SHA-256。SDK 不加入系统 PATH；脚本优先使用本地 SDK。首次还原需要访问 NuGet，拉取 .NET Framework 引用程序集与测试包。

`Directory.Build.targets` 为 net48 工程显式固定引用程序集包，使安装或未安装 .NET Framework 开发包的机器使用同一份依赖锁文件；不要为解决环境差异而关闭 CI 的锁定还原。

Visual Studio 打开 `WindowShade.sln`，需支持指定 SDK、WPF、Windows Forms 与 .NET Framework 4.8。命令行和 IDE 使用同一份工程定义。

## 日常开发

在项目根目录运行：

```powershell
.\build.ps1                     # 编译正式应用及 Core.dll 到 build/app
.\scripts\test.ps1              # 独立核心测试，结果 qa/core/*.trx
.\scripts\format.ps1            # 按 .editorconfig 格式化
.\scripts\format.ps1 -Check     # 只检查，不修改文件
```

构建前退出占用该输出目录的窗影实例；不要强行结束其他用户程序。

桌面集成需要允许正常运行的 Windows 桌面环境：

```powershell
.\scripts\test.ps1 -Desktop
.\scripts\test-installer.ps1
```

桌面检查由独立的 `WindowShade.Desktop.Tests.exe` 执行，不再通过正式 EXE 的 `--self-test` 等参数运行。检查只操作自己的测试窗口，锁屏模拟通知不代替真实锁屏验收。

主程序演示入口保留：

```powershell
.\build\app\WindowShade.exe --demo
```

## 架构与公共配置

```text
src/WindowShade.Core/
  Configuration/     默认值与持久化模型
  Rules/             区域计算、稳定窗口身份和规则匹配
  Shortcuts/         快捷键定义、显示和校验，无 WPF 依赖
  Persistence/       读取、恢复、迁移和原子保存
  Diagnostics/       有上限并抑制重复错误的诊断日志
src/WindowShade.Desktop/
  Configuration/     时间间隔、资源标识与窗口几何限制
  Services/          应用协调、窗口跟随、快捷操作
  ViewModels/        桌面运行状态，不直接序列化
  Views/             主面板、窗口选择、设置、提示及演示
  Windows/           Win32 声明、具名常量、事件和托盘
  Properties/        测试访问范围声明
tests/               核心单元测试和 Windows 桌面集成检查
installer/           当前 MSI 方案
scripts/             统一构建配置、测试和工具准备
```

- 用户可修改的快捷键与步长保存在配置；暗度范围等默认规则在 `AppDefaults`。
- 帧间隔、发现周期、保存延迟等在 `AppTimings`；Windows 协议数值在 `NativeConstants` / `VirtualKeys`。
- 版本统一在 `Directory.Build.props`；SDK 在 `global.json`；脚本路径和 WiX 工具链在 `scripts/Build.Config.psd1`。
- 界面控件由 `MainWindowControls` 集中获取并验证，避免业务代码重复使用控件名称字符串。
- 核心规则与桌面 `RuleViewModel` 分开，保存时生成纯数据快照。新增业务逻辑先放到可独立测试的模块。

[工程规范](CONTRIBUTING.md) · [架构约束](docs/architecture.md)

## 配置与恢复

配置：`%LOCALAPPDATA%\WindowShade\data\settings.json`，备份后缀 `.bak`。升级及卸载默认保留个人设置，旧便携规则可通过面板导入；当前快捷键不被导入的旧规则覆盖。

主配置损坏时尝试备份，恢复后的首次保存另存不可读原文件并保留有效备份。主配置与备份均不可读时禁止自动覆盖，界面明确提示保存未完成。遇到不支持的配置版本也不回退旧备份覆盖新格式。修复前请备份原文件。

本地诊断：`%LOCALAPPDATA%\WindowShade\logs\diagnostics.log`，最多保留当前日志及一份轮换日志，抑制重复错误。不记录异常消息中的输入内容；分享前仍应检查路径等信息。

## MSI 打包与发版

```powershell
.\build-installer.ps1
.\scripts\package-source.ps1    # 按 Git 忽略规则打包源码，排除 obj/bin 和工具
```

输出 `installer-output/WindowShade-<版本>-x64.msi`，包含 EXE、Core.dll、运行配置及说明，不包含源码、测试、SDK 或个人规则。

发版步骤：

1. 修改源码后更新 `Directory.Build.props` 版本和 CHANGELOG。
2. 格式检查、全解决方案构建、核心测试必须通过；测试结果不允许以“未发现测试”冒充通过。
3. 在允许运行的 Windows 桌面环境完成四组桌面检查、安装升级与卸载，确认旧规则保留。
4. 人工验证真实软件拖动、穿透、暂停、临时看清、松键、锁屏/休眠恢复和多屏行为。
5. 对要发布的 EXE / DLL 配置可信代码签名，再打包并签名 MSI；验证签名及目标环境兼容性。私钥不入库。
6. 记录最终附件 SHA-256；未完成运行验收的版本只能作为候选或预发布，不能标稳定。
7. 在 GitHub 与 Gitee 分别上传 MSI 到发行版；Git 标签和代码推送不会同步发行附件。

正式与 QA 安装使用独立 UpgradeCode、注册表根、菜单名和构建目录。稳定产品标识、单实例互斥名与托盘 GUID 不得随意改变。测试安装成功后，即使检查失败也必须在 finally 中卸载 QA 产品，并保留原始失败原因。

## 自动检查与当前验证状态

GitHub Actions 在推送和 PR 时运行格式检查、核心测试及生产/测试工程编译。官方 Actions 固定到提交，工作流不发布版本、不读取签名密钥。CI 不承担真实桌面体验验收。Gitee 可使用相同脚本，但不自动执行 GitHub Actions。

本次 1.3.0 自动暗度候选版检查通过：核心 31、基础 17、托盘 6、跟随 41、快捷操作 32 项，共 **127 项**。全解决方案编译 0 警告、0 错误；独立 QA MSI 安装、入口、安装后的四组桌面检查和卸载清理通过。真实软件体验、多屏及实际锁屏/休眠仍需人工验收。完整记录见 [自动暗度验证](docs/auto-dimming.md)，历史 1.2.2 结果见 [恢复验证记录](docs/restore-1.2.md)。

## 图标、归档与仓库管理

图标原图、ICO、生成记录位于 `assets/`，转换命令为 `python scripts/convert-icon.py`（需要 Pillow）。

历史说明在 `docs/archive/`，不作为当前构建指南。本地旧便携程序与个人规则备份保留在 `local-only/`，与 `tools/`、构建和安装产物一起被 Git 忽略。

尚未选择开源许可证；是否采用 MIT 等许可证由项目所有者决定。代码公开不自动等于授予开源使用许可。
