# DellWake 1.0

[中文](#中文) · [English](#english) · [DellWake.zip](https://github.com/astarrf/DellWake/releases/download/v1.0/DellWake.zip)

## 中文

Windows 11 x64 笔记本唤醒后，有时只有内屏亮着，系统还能检测到 HDMI 连接的 **Dell S2725QS**。如果原先使用的是 **100 Hz 及以上的扩展桌面**，DellWake 会在本机解锁后检查状态。约 8 秒后，如果连续两次确认外屏可用但没有输出，程序会短暂切换到「复制」，约 6.5 秒后请求恢复「扩展」。这是固定等待时间的 v1.0 版本。

1. 将压缩包解压到固定目录，双击 `DellWake.exe`。首次运行会尝试为当前用户启用登录自启。
2. 双击托盘图标查看状态。右键选择「暂停自动恢复」可暂时停用。**复制时外屏能看到内屏内容**，演示或处理敏感内容前请先暂停。
3. 若恢复失败，按 **Win + P** 选择「复制」，等外屏亮起后再选「扩展」。如果 Windows 检测不到显示器，或已报告双屏正在输出，程序会跳过切换。
4. 升级或删除前，右键选「取消自启并退出」。日志在 `%LOCALAPPDATA%\DellWake\events.log`。

## English

DellWake 1.0 is a Windows 11 x64 tray utility for a laptop and one **Dell S2725QS** connected over HDMI. It addresses a specific wake failure. Windows remembers an extended desktop at **100 Hz or higher**, yet only the laptop panel is active and the Dell is still detected. This version uses fixed delays. It checks twice after local unlock, then switches to Duplicate after roughly 8 seconds and requests Extend about 6.5 seconds later.

1. Extract the ZIP to a permanent folder and run `DellWake.exe`. The first launch tries to enable startup at sign-in for the current user.
2. Double-click the tray icon for status. **The external monitor briefly mirrors the laptop screen.** Before a presentation or private work, right-click and choose **暂停自动恢复** (Pause automatic recovery).
3. To recover manually, press **Win + P**, select **Duplicate**, wait for a picture, then select **Extend**. DellWake skips the switch if the monitor is absent or Windows already reports both outputs as active.
4. Before upgrading or removing the app, choose **取消自启并退出** (Disable startup and exit). The log is at `%LOCALAPPDATA%\DellWake\events.log`.

## 编译与测试 / Build and test

在源码目录打开命令提示符。14 项测试只检查判断逻辑，不会切换屏幕。  
Run in Command Prompt from the source directory. The 14 logic checks leave the displays unchanged.

```bat
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /codepage:65001 /optimize+ /target:winexe /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll /out:DellWake-local.exe DellWake.cs
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /codepage:65001 /optimize+ /main:Test /target:exe /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll /out:Check.exe DellWake.cs Check.cs
Check.exe
```
