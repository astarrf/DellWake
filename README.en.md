# DellWake

[简体中文](README.md) · **English** · [Download v1.1](https://github.com/astarrf/DellWake/releases/tag/v1.1)

Your laptop wakes up, but the Dell S2725QS stays black. Windows still detects the monitor, yet only the laptop panel is active. If your usual fix is **Win + P → Duplicate → wait for a picture → Extend**, DellWake can do that for you from the Windows system tray.

Designed for a **Windows 11 x64** laptop with the built-in panel enabled and **one Dell S2725QS over HDMI**. Windows must have saved an extended desktop with the Dell running at **100 Hz or higher**, such as 119.88 or 120 Hz.

> [!IMPORTANT]
> Recovery briefly shows the contents of your laptop screen on the external monitor. Pause recovery with **暂停自动恢复** before presenting, sharing a display or working with private material. Open windows may move, screens may flicker and HDMI audio may briefly drop out.

## Get started

1. In **Settings → System → Display**, check that both screens normally work in Extend mode. If upgrading or moving the app, choose **取消自启并退出** (Disable startup and exit) from the old copy first.
2. Save [DellWake.exe](https://github.com/astarrf/DellWake/releases/download/v1.1/DellWake.exe) in a folder you intend to keep. Alternatively, download the [full ZIP](https://github.com/astarrf/DellWake/releases/download/v1.1/DellWake-v1.1.zip) and extract it before running. Both downloads contain the same executable.
3. Double-click `DellWake.exe` as a regular user. The first manual launch attempts to enable startup at sign-in for your account. Uncheck **登录时启动** in the tray menu to opt out.
4. Double-click the DellWake tray icon to see the current outputs, saved layout and latest result. Look under hidden icons if necessary. The app's menus and messages are in Chinese. The table below translates the controls.

## When does recovery run?

DellWake looks for a high-refresh extended desktop before the screen turns off or the laptop sleeps. On wake it waits for the local desktop to unlock and allows Windows about **1.05 seconds** to recover on its own. Time spent at the lock screen counts toward that delay. Two consecutive checks must confirm all three conditions.

- Windows still remembers an extended desktop with the Dell at 100 Hz or higher.
- Only the laptop panel is active. The S2725QS is available but inactive.
- No other external display is available.

**Version 1.1 adapts the time spent in Duplicate mode.** The default minimum is one second. DellWake requests Extend once both displays share a source and the mirrored output stays stable below 100 Hz for about 0.7 seconds. If it cannot confirm stability, it normally requests Extend after about 6.5 seconds.

If the external output drops again after the switch, DellWake can make one more attempt with a minimum of 3.65 seconds in Duplicate. A successful longer retry sets that minimum for the rest of the run. If Windows stays in Duplicate, DellWake requests Extend once more and may fall back to the laptop panel alone to stop mirroring.

## Tray menu

| Chinese label | Action |
| --- | --- |
| 查看当前状态 | Show the outputs, refresh rate and latest result. Double-clicking the icon also opens this view. |
| 检查并恢复外屏 | Check now. Recovery still requires matching live and saved layouts, but no preceding sleep event. |
| 暂停自动恢复 | Pause automatic recovery for this run. Select again to resume. |
| 延长复制停留（本次运行） | Keep Duplicate active for at least 3.65 seconds on the first attempt if the monitor wakes slowly. |
| 登录时启动 | Add or remove the current user's startup shortcut. |
| 查看本地日志 | Open `%LOCALAPPDATA%\DellWake\events.log`. |
| 退出本次运行 | Exit and keep the current startup preference. |
| 取消自启并退出 | Remove this copy's startup shortcut and exit. |

## If the screen stays black

| Status | What to try |
| --- | --- |
| **可用但未启用** (available but inactive), with Extend saved | Select **检查并恢复外屏**. If the picture appears and drops again, enable **延长复制停留（本次运行）** and retry. |
| **未检测到** (undetected) | Check monitor power, input selection and the HDMI connection. DellWake skips the switch if Windows cannot detect the display. |
| Windows shows a refresh rate for the Dell, but the panel is dark | DellWake sees the Windows output state and cannot tell whether the panel has lit up. Press **Win + P**, choose **Duplicate**, wait for a picture, then choose **Extend**. |
| Extend works at a lower refresh rate than expected | Select the Dell under **Settings → System → Display → Advanced display** and check its refresh rate. DellWake does not force a specific rate. |

## Local data and removal

DellWake uses the Windows display configuration APIs. It makes no network requests, captures no screen content and installs no services or scheduled tasks. The event log and first-run marker live in `%LOCALAPPDATA%\DellWake`. To uninstall, choose **取消自启并退出**, then delete the executable and the data folder. Press **Win + R** and enter `shell:startup` to check for a leftover `DellWake-S2725QS.lnk`. Verify the target before removing an old shortcut.

## Build from source

[The app](DellWake.cs) uses C#, Windows Forms and .NET Framework 4.8. [The tests](Check.cs) use simulated displays to check eligibility, timing, retries and fallback behavior. Open **Command Prompt (cmd.exe)** in the source directory and run the following commands.

```bat
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /codepage:65001 /optimize+ /target:winexe /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll /out:DellWake-local.exe DellWake.cs
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /codepage:65001 /optimize+ /main:Test /target:exe /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll /out:Check.exe DellWake.cs Check.cs
Check.exe
```

The first command builds `DellWake-local.exe`. The next two build and run the tests. Expect `Total=32 errors=0` on the last line. The tests leave display and startup settings unchanged. Actual wake behavior needs to be checked on the target hardware.

[v1.1 adaptive timing](https://github.com/astarrf/DellWake/releases/tag/v1.1) · [v1.0 fixed delays](https://github.com/astarrf/DellWake/releases/tag/v1.0) · [Compare versions](https://github.com/astarrf/DellWake/compare/v1.0...v1.1)
