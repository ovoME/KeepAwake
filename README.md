# KeepAwake

一个轻量级 Windows 系统托盘防休眠小工具（基于 .NET Framework 4.x WinForms）。

## 功能特性

- **托盘常驻**：无主窗口，支持左键双击托盘图标或右键菜单快速切换防休眠状态。
- **临时禁用睡眠**：通过 `SetThreadExecutionState` 阻止系统睡眠，支持切换是否同时保持屏幕常亮；暂停或退出后自动恢复系统默认睡眠策略。
- **开机自启动**：支持通过当前用户注册表 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 切换开机自启，无需管理员权限。
- **高 DPI 适配**：内置 `PerMonitorV2` 清单与多分辨率图标，高缩放比例屏幕显示清晰。
- **单文件安装程序**：`KeepAwakeSetup.exe` 支持自定义安装目录、桌面/开始菜单快捷方式、开机自启以及控制面板一键卸载。

## 编译方法

在 Windows 10/11 下直接使用系统自带的 `csc.exe` 即可编译（无需安装 Visual Studio）：

```powershell
# 编译主程序
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /win32icon:app.ico /win32manifest:app.manifest /out:KeepAwake.exe Program.cs

# 编译安装程序（内置 KeepAwake.exe）
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /win32icon:app.ico /win32manifest:app.manifest /resource:KeepAwake.exe,KeepAwake.exe /out:KeepAwakeSetup.exe Installer.cs
```
