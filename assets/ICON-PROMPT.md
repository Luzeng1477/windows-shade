# 图标源记录

使用内置 imagegen 生成，2026-11-30。PNG 原图保留透明通道；ICO 只进行格式转换和多尺寸缩放，没有另外修改图案。

## 最终生成提示词

Use case: logo-brand. Asset type: Windows desktop application icon, a single square icon for Window Shade, a window-specific dimming utility. Create a beautiful minimalist app mark: two overlapping rounded rectangular window panes, one softly luminous and the other a translucent dark shade, conveying controlled light and privacy. Clean flat geometry with very restrained depth, crisp bold silhouette that remains legible at 16 pixels, generous balanced padding. Cool indigo and soft white, with a subtle blue-violet transition on the solid rounded-square tile. Centered, front-facing, no mockup, no scene, no text, no letters, no shield, no lock, no eye, no watermark. Transparent canvas outside the rounded-square icon tile. One icon only, square image.

## 文件

- `window-shade.png`：原始位图。
- `window-shade.ico`：16、20、24、32、40、48、64、128、256 像素的 Windows 图标。
- 转换脚本：`../scripts/convert-icon.py`，需要 Python 与 Pillow。

程序 EXE、窗口图标、托盘、安装器、卸载入口及快捷方式使用同一个图标源。
