# 开发与代码规范

本项目参考 [dotnet/runtime C# Coding Style](https://github.com/dotnet/runtime/blob/main/docs/coding-guidelines/coding-style.md) 和 [.NET Community Toolkit EditorConfig](https://github.com/CommunityToolkit/dotnet/blob/main/.editorconfig)。只采用适合本项目的规则，不复制对方许可证声明或项目专属头部。

## 功能分支

每项具体功能开始开发前，先创建独立代码分支，命名格式为：

```text
feature/#YYMMDD_功能英文简写
```

`YYMMDD` 使用开始开发当天的日期（北京时间），功能简写使用简短、可辨认的小写英文；多个单词用下划线连接。不同功能分别创建分支，后续继续同一功能时沿用原分支。

例如，2026 年 12 月 7 日开始开发前后台自动暗度，可使用：

```powershell
git switch -c 'feature/#261207_auto_dim'
```

托盘快捷控制可命名为 `feature/#261207_tray_ctrl`，场景预设可命名为 `feature/#261207_presets`；实际日期以各功能开始开发当天为准。

## 格式与命名

- C# 使用 UTF-8、四空格、Allman 大括号；语句与字段声明分行，避免压缩成一行。
- 类型、方法、属性和常量使用 PascalCase；参数与局部变量使用 camelCase。
- 私有实例字段使用 `_camelCase`，私有静态字段使用 `s_camelCase`。能只读的依赖优先 readonly。
- using 位于命名空间外，System 在前；避免无必要的 this 和未使用的引用。
- 保留清晰的中文产品文案，不为模仿上游规范而将其全部转为 Unicode 转义。
- 面向 .NET Framework 4.8 的用户功能不能依赖只在新运行时存在的 API。开发 SDK 的版本不等于用户运行时版本。

`.editorconfig`、`.gitattributes` 和 `scripts/format.ps1` 是实际执行入口。编译警告视为错误；提交前运行格式检查和完整构建。

## 数值、配置与公共方法

- Windows 消息、样式位、虚拟键、Shell 命令等协议值集中在 `NativeConstants` / `VirtualKeys`，保留名称、类型及十六进制表达。
- 可调快捷键与步长进入用户配置；产品默认值放在 `AppDefaults`；跟随和保存时间间隔放在 `AppTimings`。
- 局部只用一次且含义明确的限制可定义在所属组件的具名私有常量中。不要把所有常量堆进一个杂项类。
- 循环起点、空值判断、单位矩形的 0/1 和测试输入不要求全部提取。视图布局和颜色可以保留在所属视图，只有确实重复且语义一致时才共享。
- 公共方法按职责命名并放到所属模块；避免 `Utils`、`CommonHelper` 逐渐变成无边界工具箱。
- 资源加载统一使用 `EmbeddedAssets`，主视图控件获取统一通过 `MainWindowControls`，路径构建和脚本配置使用 `Build.Common.ps1` / `Build.Config.psd1`。
- 版本只有 `Directory.Build.props` 是维护源，依赖通过 lock 文件锁定；更换依赖时显式更新锁文件。

## 架构边界

- Core 不依赖 WPF、WinForms、Win32 或 Dispatcher；桌面层通过核心规则与配置模型协作。
- 原生窗口句柄、托盘和按住临时看清状态不写入配置。视图模型保存前生成纯数据快照。
- 新逻辑优先做纯逻辑测试，原生集成只负责验证系统边界；不在正式应用中加入测试入口。
- 事件回调保持短小，避免在移动事件中枚举进程；异常不能跨越原生回调边界，但应留下安全诊断。
- 订阅、计时器、句柄和快捷键应有明确所有者，退出及部分启动失败时均释放，Dispose 可重复调用。

## 数据、测试与发版

- 读配置失败不能把空配置覆盖回去；新增版本字段必须有兼容或迁移处理。
- 保存失败必须反馈给用户，不能显示保存成功。导入与升级都不得修改原文件。
- 测试不得读取真实聊天、注入键盘输入或修改个人规则；独立临时目录与 QA 产品在 finally 中清理。
- 应用控制拦截时记录“受阻 / 未执行”，不得关闭策略、换宿主绕过拦截或用先前版本结果冒充通过。
- CI 通过不等于真实窗口体验通过，候选包完成目标环境的桌面及安装验收后才能发布稳定版。
- 不提交私钥、个人规则、SDK、构建产物或原始私人日志。许可证的选择由项目所有者决定。

## 提交前命令

```powershell
.\scripts\format.ps1
.\scripts\format.ps1 -Check
.\build.ps1
.\scripts\test.ps1
# Windows 桌面验收环境中再执行：
.\scripts\test.ps1 -Desktop
.\scripts\test-installer.ps1
git diff --check
```
