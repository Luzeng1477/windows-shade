# 项目维护约束

先阅读 README.md、CONTRIBUTING.md 和 docs/architecture.md。

- 只修改本项目，不影响相邻仓库、个人规则或正在使用的其他应用。
- 每项具体功能开发前先创建独立分支，格式为 `feature/#YYMMDD_功能英文简写`；日期取开始开发当天，不同功能分别建分支。详细约定见 CONTRIBUTING.md。
- Core 保持无 WPF / WinForms / Win32 依赖；原生系统调用集中在桌面 Windows 层。
- 业务默认值、时间间隔、原生常量、资源标识和脚本路径使用各自的公共定义，避免重复魔法值或无边界工具类。
- 规则视图模型转换为纯数据快照后才能持久化；损坏或不支持的配置不得自动覆盖。
- 保持 .NET Framework 4.8 用户运行要求，以及现有配置路径、UpgradeCode、互斥名、托盘 GUID 和 JSON 字段兼容。
- 构建只维护工程定义；版本在 Directory.Build.props，SDK 在 global.json，脚本配置在 scripts/Build.Config.psd1。
- 正式程序不包含测试实现或测试入口。测试只操作自己的窗口和临时目录；安装测试必须在 finally 清理 QA 产品。
- 运行格式检查、全量编译与适合改动的测试。区分通过、失败、受阻和未执行，不关闭安全策略或绕过应用控制。
- tools、local-only、bin、obj、build、qa、安装包及个人配置不提交。源代码归档使用 scripts/package-source.ps1。
- 真实软件、多屏及锁屏体验不能仅凭单元测试认定通过；如实记录验收边界。
