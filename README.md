# 剑来 · Codex 主题工坊

给 Windows 版 Codex 换一幅山水。打开时，卷轴从中间向两边展开。进入聊天后，风雪和飞剑沿卷边掠过，中间留一层可以调淡或静止的墨色。

[下载 Windows 程序](https://github.com/zhangnan031011-stack/codex-jianlai/releases/download/v2.4.0/JianLai.exe) · [观看卷轴与聊天预览](https://github.com/zhangnan031011-stack/codex-jianlai/releases/download/v2.4.0/scroll.mp4) · [全部下载与校验文件](https://github.com/zhangnan031011-stack/codex-jianlai/releases/tag/v2.4.0) · [使用说明](docs/使用说明.md)

![全屏卷轴开场。持剑人立于水面，剑气劈开群山，水下是白衣人物与流动的金线。](docs/images/scroll.png)

## 快速开始

适用于安装了 Microsoft Store 版 Codex 的 64 位 Windows 10 或 11，运行环境为 .NET Framework 4.8。无需登录 GitHub 即可下载。

1. 打开 `JianLai.exe`，点击右上角的「创建桌面入口」。
2. 选择「落魄山 · 月下」「剑气长城 · 飞雪」或「我的卷轴」。点击「预览开场」查看动画，按 Esc 跳过。
3. 选「应用主题」同时保存配色和画面。希望保留现有配色时，点「只应用画面和开场」。
4. 以后从桌面「Codex · 剑来」启动。要调节效果，打开「剑来 · 主题工坊」。

程序默认使用「落魄山 · 月下」。要复现卷轴预览，可选「我的卷轴」和「两侧渐隐」，将浓度调到 75%、中间调到 12%，开场设为 4.8 秒。需要核对页面原色时按 **Ctrl + Alt + F8**。

![主题工坊窗口，可切换画卷、聊天动效、原生配色与开场时长](docs/images/workshop.png)

## 三种画面

| 画面 | 动作 | 配色 |
| --- | --- | --- |
| 落魄山 · 月下 | 云海、飞剑、流萤与飘雪 | 墨青底、翡翠绿、Night Owl |
| 剑气长城 · 飞雪 | 雪岭、梅瓣与飞剑 | 宣纸白、朱砂红、GitHub 浅色 |
| 山河 · 倒影（我的卷轴） | 人物挥剑、山峰分开、水面倒影、白衣与发丝摆动 | 可沿用当前原生配色 |

[双卷开场视频](https://github.com/zhangnan031011-stack/codex-jianlai/releases/download/v2.4.0/openings.mp4) · [飘雪与飞剑视频](https://github.com/zhangnan031011-stack/codex-jianlai/releases/download/v2.4.0/snow-and-swords.mp4)

「两侧渐隐」模式下，点击工坊右侧的「中间」可选择 0% 至 12% 的底纹。选「改为静态」可只停住中间的人物和山水，选 0% 可彻底清空中间。下图使用示例聊天内容。

![六分淡墨聊天示意，左右卷杆较清晰，中央保留浅淡的山水](docs/images/chat.png)

## 常用快捷键

| 快捷键 | 操作 |
| --- | --- |
| Ctrl + Alt + F7 | 立即试剑 |
| Ctrl + Alt + F8 | 隐藏或恢复聊天画面 |
| Ctrl + Alt + F9 / F10 | 减淡或加浓 5 个百分点 |
| Esc / F2 | 启动时跳过开场或进入工坊 |

聊天画面在 Codex 位于前台时显示，鼠标可穿透。切到其他应用时会隐藏并暂停。若只想改变原生颜色，[两套主题码](themes/)可在外观设置里单独导入。

## 从源码构建

在仓库根目录打开 PowerShell，运行以下命令。

```powershell
.\build.ps1
.\JianLai.exe --preview
```

构建脚本调用 .NET Framework 自带的 C# 编译器，将 [src](src/) 中的 WPF 程序与 [art](art/) 中的素材打包成单个可执行文件。启动参数、常见问题和卸载方法见[使用说明](docs/使用说明.md)，素材说明见[美术提示词](docs/美术提示词.md)。

## 本地数据与还原

这是独立的桌面主题工具。应用配色时通过本机 Codex 配置接口更新外观字段，开场和聊天画面由独立窗口绘制。偏好、外观备份与画面状态保存在 `%LOCALAPPDATA%\JianLaiCodex`，不随源码分发。需要还原时，在工坊右上角选择「还原外观」。

卷轴原画由用户提供，详见[素材说明](docs/美术提示词.md)。
