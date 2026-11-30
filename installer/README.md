# 当前安装方案

正式入口：根目录 `build-installer.ps1`，生成标准 MSI。

- `WindowShade.wxs`：正式 MSI 产品和组件。
- `WindowShadeUI.wxs`：中文安装向导。
- `安装版使用说明.txt`：安装的用户说明。

早期 Inno EXE 方案已移除，原因和验证结果见 `docs/project-history.md`。本目录仅维护当前 MSI 安装方案。

完整开发、调试、升级和发版步骤见项目根 README.md。
