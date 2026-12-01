using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace KeepAwake
{
    internal static class Program
    {
        private const string AppName = "KeepAwake";
        private const string AppVersion = "v1.0.3";
        private const string RepoUrl = "https://github.com/ovoME/KeepAwake";
        private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string SettingsRegistryPath = @"Software\KeepAwake";

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern uint SetThreadExecutionState(uint esFlags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private const uint ES_CONTINUOUS = 0x80000000;
        private const uint ES_SYSTEM_REQUIRED = 0x00000001;
        private const uint ES_DISPLAY_REQUIRED = 0x00000002;

        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (var mutex = new Mutex(true, "KeepAwake_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("KeepAwake 已经在托盘运行中。", AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayApplicationContext());
            }
        }

        private sealed class TrayApplicationContext : ApplicationContext
        {
            private readonly NotifyIcon _notifyIcon;
            private readonly ToolStripMenuItem _toggleAwakeItem;
            private readonly ToolStripMenuItem _keepDisplayItem;
            private readonly ToolStripMenuItem _autoStartItem;
            private readonly Icon _activeIcon;
            private readonly Icon _pausedIcon;

            private bool _isAwakeEnabled = true;
            private bool _keepDisplayOn = true;

            public TrayApplicationContext()
            {
                _isAwakeEnabled = LoadSetting("AwakeEnabled", true);
                _keepDisplayOn = LoadSetting("KeepDisplayOn", true);

                _activeIcon = CreateTrayIcon(true);
                _pausedIcon = CreateTrayIcon(false);

                _toggleAwakeItem = new ToolStripMenuItem("启用防休眠", null, OnToggleAwake)
                {
                    Checked = _isAwakeEnabled
                };

                _keepDisplayItem = new ToolStripMenuItem("同时保持屏幕常亮", null, OnToggleKeepDisplay)
                {
                    Checked = _keepDisplayOn
                };

                _autoStartItem = new ToolStripMenuItem("开机自启动", null, OnToggleAutoStart)
                {
                    Checked = IsAutoStartEnabled()
                };

                var aboutItem = new ToolStripMenuItem("项目主页 (" + AppVersion + ")", null, (s, e) =>
                {
                    try { Process.Start(RepoUrl); } catch { }
                });
                var exitItem = new ToolStripMenuItem("退出", null, OnExit);

                var contextMenu = new ContextMenuStrip();
                contextMenu.Items.Add(_toggleAwakeItem);
                contextMenu.Items.Add(_keepDisplayItem);
                contextMenu.Items.Add(new ToolStripSeparator());
                contextMenu.Items.Add(_autoStartItem);
                contextMenu.Items.Add(new ToolStripSeparator());
                contextMenu.Items.Add(aboutItem);
                contextMenu.Items.Add(exitItem);

                _notifyIcon = new NotifyIcon
                {
                    ContextMenuStrip = contextMenu,
                    Visible = true
                };
                _notifyIcon.MouseDoubleClick += OnTrayDoubleClick;

                ApplySleepState();
            }

            private void OnTrayDoubleClick(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    ToggleAwake();
                }
            }

            private void OnToggleAwake(object sender, EventArgs e)
            {
                ToggleAwake();
            }

            private void ToggleAwake()
            {
                _isAwakeEnabled = !_isAwakeEnabled;
                _toggleAwakeItem.Checked = _isAwakeEnabled;
                SaveSetting("AwakeEnabled", _isAwakeEnabled);
                ApplySleepState();
            }

            private void OnToggleKeepDisplay(object sender, EventArgs e)
            {
                _keepDisplayOn = !_keepDisplayOn;
                _keepDisplayItem.Checked = _keepDisplayOn;
                SaveSetting("KeepDisplayOn", _keepDisplayOn);
                if (_isAwakeEnabled)
                {
                    ApplySleepState();
                }
            }

            private void OnToggleAutoStart(object sender, EventArgs e)
            {
                bool targetState = !IsAutoStartEnabled();
                if (SetAutoStart(targetState))
                {
                    _autoStartItem.Checked = targetState;
                }
            }

            private void ApplySleepState()
            {
                _keepDisplayItem.Enabled = _isAwakeEnabled;

                if (_isAwakeEnabled)
                {
                    uint flags = ES_CONTINUOUS | ES_SYSTEM_REQUIRED;
                    if (_keepDisplayOn)
                    {
                        flags |= ES_DISPLAY_REQUIRED;
                    }
                    SetThreadExecutionState(flags);
                    _notifyIcon.Icon = _activeIcon;
                    _notifyIcon.Text = _keepDisplayOn
                        ? "KeepAwake：防休眠已开启（保持屏幕常亮）"
                        : "KeepAwake：防休眠已开启（仅阻止系统睡眠）";
                }
                else
                {
                    SetThreadExecutionState(ES_CONTINUOUS);
                    _notifyIcon.Icon = _pausedIcon;
                    _notifyIcon.Text = "KeepAwake：已暂停（允许系统睡眠）";
                }
            }

            private static bool LoadSetting(string name, bool defaultValue)
            {
                try
                {
                    using (RegistryKey key = Registry.CurrentUser.OpenSubKey(SettingsRegistryPath, false))
                    {
                        if (key == null) return defaultValue;
                        object val = key.GetValue(name);
                        return val is int ? ((int)val) != 0 : defaultValue;
                    }
                }
                catch
                {
                    return defaultValue;
                }
            }

            private static void SaveSetting(string name, bool value)
            {
                try
                {
                    using (RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsRegistryPath))
                    {
                        if (key != null)
                        {
                            key.SetValue(name, value ? 1 : 0, RegistryValueKind.DWord);
                        }
                    }
                }
                catch { }
            }

            private static bool IsAutoStartEnabled()
            {
                try
                {
                    using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, false))
                    {
                        object val = key != null ? key.GetValue(AppName) : null;
                        return val != null && !string.IsNullOrEmpty(val.ToString());
                    }
                }
                catch
                {
                    return false;
                }
            }

            private static bool SetAutoStart(bool enable)
            {
                try
                {
                    using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, true))
                    {
                        if (key == null) return false;
                        if (enable)
                        {
                            key.SetValue(AppName, "\"" + Application.ExecutablePath + "\"");
                        }
                        else
                        {
                            key.DeleteValue(AppName, false);
                        }
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("设置开机自启动失败：" + ex.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }

            private static Icon CreateTrayIcon(bool active)
            {
                using (var bmp = new Bitmap(64, 64))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);

                    Color bgColor = active ? Color.FromArgb(34, 197, 94) : Color.FromArgb(120, 120, 128);
                    using (var bgBrush = new SolidBrush(bgColor))
                    {
                        g.FillEllipse(bgBrush, 4, 4, 56, 56);
                    }

                    using (var pen = new Pen(Color.White, 5f))
                    {
                        if (active)
                        {
                            // 绘制一个简洁的太阳/唤醒圆环
                            g.DrawEllipse(pen, 20, 20, 24, 24);
                        }
                        else
                        {
                            // 绘制暂停双竖线
                            g.DrawLine(pen, 24, 20, 24, 44);
                            g.DrawLine(pen, 40, 20, 40, 44);
                        }
                    }

                    IntPtr hIcon = bmp.GetHicon();
                    try
                    {
                        using (Icon temp = Icon.FromHandle(hIcon))
                        {
                            return (Icon)temp.Clone();
                        }
                    }
                    finally
                    {
                        DestroyIcon(hIcon);
                    }
                }
            }

            private void OnExit(object sender, EventArgs e)
            {
                SetThreadExecutionState(ES_CONTINUOUS);
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
                _activeIcon.Dispose();
                _pausedIcon.Dispose();
                Application.Exit();
            }
        }
    }
}
