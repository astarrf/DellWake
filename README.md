# DellWake

**简体中文** · [English](README.en.md) · [下载 v1.1](https://github.com/astarrf/DellWake/releases/tag/v1.1)

笔记本唤醒后，内屏亮了，Dell S2725QS 却还黑着。Windows 能检测到它，但只有内屏在输出。如果平时要按 **Win + P → 复制 → 等外屏亮起 → 扩展** 才能恢复，DellWake 可以在后台替你做这几步。

适用于 **Windows 11 x64** 笔记本，内屏开启，唯一的外屏是通过 **HDMI** 连接的 **Dell S2725QS**。Windows 保存的配置须为扩展桌面，外屏刷新率至少 **100 Hz**（例如 119.88 Hz 或 120 Hz）。

> [!IMPORTANT]
> 恢复时，外屏会短暂显示内屏内容。演示、投屏或处理敏感信息前，请先在托盘菜单中选择「暂停自动恢复」。切换时窗口可能移动，画面可能闪烁，HDMI 音频也可能短暂中断。

## 开始使用

1. 在「设置 → 系统 → 屏幕」中确认两块屏幕平时可以正常扩展。升级或更换安装目录前，先在旧版托盘菜单选择「取消自启并退出」。
2. 下载 [DellWake.exe](https://github.com/astarrf/DellWake/releases/download/v1.1/DellWake.exe)，放到打算长期保留的文件夹。也可以下载[完整压缩包](https://github.com/astarrf/DellWake/releases/download/v1.1/DellWake-v1.1.zip)，解压后再运行。两者包含同一个程序，任选其一即可。
3. 用普通用户身份双击 `DellWake.exe`。首次手动运行会尝试为当前用户开启「登录时启动」。不需要自启时，在托盘菜单取消勾选即可。
4. 双击任务栏通知区域的 DellWake 图标，查看当前输出、保存的模式和最近一次恢复结果。图标可能收在隐藏图标菜单里。

## 它什么时候会切换屏幕？

熄屏或待机前，DellWake 需要观察到高刷扩展桌面。唤醒后，它会等待本机桌面解锁，给 Windows 约 **1.05 秒** 自行恢复，锁屏等待时间计入其中。连续两次检查都要满足以下条件。

- Windows 仍保存着外屏至少 100 Hz 的双屏扩展配置。
- 当前只有笔记本内屏在输出，S2725QS 仍然可用，但未启用。
- 没有其他可用的外接显示器。

**v1.1 会根据实际输出决定复制多久。** 默认至少停留 1 秒。检测到两块屏幕共用同一图像源、复制刷新率低于 100 Hz 且稳定约 0.7 秒后，程序会请求恢复扩展。若一直无法确认稳定，通常会在 6.5 秒左右尝试恢复扩展。

如果恢复扩展后外屏再次掉线，程序最多再试一轮，把复制时间延长到至少 3.65 秒。长等待奏效后，本次运行会沿用这个设置。如果一直卡在复制模式，程序会再请求一次扩展，仍失败时尝试退回仅内屏。

## 托盘菜单

| 右键菜单 | 作用 |
| --- | --- |
| 查看当前状态 | 查看 Windows 报告的输出、刷新率和上次结果。双击图标也可打开。 |
| 检查并恢复外屏 | 立即检查当前和保存的配置。仅在符合丢失条件时切换，无需先熄屏。 |
| 暂停自动恢复 | 暂停本次运行的自动处理，再点一次可恢复。 |
| 延长复制停留（本次运行） | 如果显示器需要更长时间才亮，让第一轮复制也至少停留 3.65 秒。 |
| 登录时启动 | 为当前用户添加或移除启动快捷方式。 |
| 查看本地日志 | 打开 `%LOCALAPPDATA%\DellWake\events.log`。 |
| 退出本次运行 | 关闭程序，保留登录启动设置。 |
| 取消自启并退出 | 移除该程序的启动快捷方式并关闭程序。 |

## 外屏还是黑的怎么办？

| 查看当前状态时看到的情况 | 下一步 |
| --- | --- |
| 戴尔「可用但未启用」，保存的模式为扩展 | 选择「检查并恢复外屏」。如果外屏刚亮又灭，勾选「延长复制停留（本次运行）」后重试。 |
| 戴尔「未检测到」 | 检查显示器电源、输入源和 HDMI 连接。Windows 重新识别外屏前，程序会跳过切换。 |
| 戴尔已经显示刷新率，面板仍黑屏 | 程序只能读取 Windows 的输出状态，无法判断面板是否亮起。手动按 **Win + P** 选择「复制」，等外屏亮起后再选「扩展」。 |
| 已经扩展，但刷新率低于预期 | 在「设置 → 系统 → 屏幕 → 高级显示」中选中戴尔并检查刷新率。程序不会强制指定刷新率。 |

## 本地数据与移除

程序使用 Windows 显示配置接口，不联网、不截屏，也不安装服务或计划任务。运行日志和首次配置标记放在 `%LOCALAPPDATA%\DellWake`。选择「取消自启并退出」后，可删除程序和该数据目录。按 **Win + R** 输入 `shell:startup`，可检查是否还有 `DellWake-S2725QS.lnk`。若快捷方式指向旧目录，请先核对目标再移除。

## 从源码编译

[主程序](DellWake.cs) 使用 C#、Windows Forms 和 .NET Framework 4.8。[测试](Check.cs) 用模拟的显示配置检查触发条件、等待时间、重试和回退逻辑。请在源码目录打开 **命令提示符（cmd.exe）**，运行以下命令。

```bat
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /codepage:65001 /optimize+ /target:winexe /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll /out:DellWake-local.exe DellWake.cs
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /codepage:65001 /optimize+ /main:Test /target:exe /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll /out:Check.exe DellWake.cs Check.cs
Check.exe
```

第一条命令生成 `DellWake-local.exe`。后两条编译并运行测试，预期最后一行为 `Total=32 errors=0`。测试不会切换屏幕或更改自启，实际唤醒效果需要在目标硬件上验证。

[v1.1 自适应版](https://github.com/astarrf/DellWake/releases/tag/v1.1) · [v1.0 固定等待版](https://github.com/astarrf/DellWake/releases/tag/v1.0) · [查看版本差异](https://github.com/astarrf/DellWake/compare/v1.0...v1.1)
