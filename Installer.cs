using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace KeepAwakeSetup
{
    internal static class Installer
    {
        private const string AppName = "KeepAwake";
        private const string AppVersion = "1.0.5";
        private const string RepoUrl = "https://github.com/ovoME/KeepAwake";
        private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string SettingsRegistryPath = @"Software\KeepAwake";
        private const string UninstallRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\KeepAwake";

        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args.Length > 0 && string.Equals(args[0], "/uninstall", StringComparison.OrdinalIgnoreCase))
            {
                if (MessageBox.Show("确定要卸载 KeepAwake 吗？", "卸载 KeepAwake",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    string installDir = Path.GetDirectoryName(Application.ExecutablePath);
                    PerformUninstall(installDir, true);
                    MessageBox.Show("KeepAwake 已成功卸载。", "卸载 KeepAwake", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    ScheduleSelfDelete(installDir);
                }
                return;
            }

            Application.Run(new SetupForm());
        }

        private sealed class SetupForm : Form
        {
            private readonly Label _titleLabel;
            private readonly Label _pathLabel;
            private readonly ComboBox _langCombo;
            private readonly TextBox _pathBox;
            private readonly Button _browseBtn;
            private readonly CheckBox _desktopShortcutCheck;
            private readonly CheckBox _startMenuCheck;
            private readonly CheckBox _autoStartCheck;
            private readonly CheckBox _launchAfterCheck;
            private readonly LinkLabel _repoLink;
            private readonly Button _installBtn;
            private readonly Button _uninstallBtn;

            private bool IsEnglish { get { return _langCombo.SelectedIndex == 1; } }

            public SetupForm()
            {
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                StartPosition = FormStartPosition.CenterScreen;
                AutoScaleMode = AutoScaleMode.Dpi;
                Font = new Font("Microsoft YaHei UI", 9.5f);
                ClientSize = new Size(440, 290);

                string defaultDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    AppName);

                _titleLabel = new Label
                {
                    Font = new Font("Microsoft YaHei UI", 12f, FontStyle.Bold),
                    Location = new Point(20, 16),
                    AutoSize = true
                };

                _langCombo = new ComboBox
                {
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Location = new Point(325, 16),
                    Size = new Size(95, 25)
                };
                _langCombo.Items.AddRange(new object[] { "简体中文", "English" });
                string uiLang = System.Globalization.CultureInfo.CurrentUICulture.Name;
                bool isSimplifiedChinese = uiLang.StartsWith("zh-Hans", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(uiLang, "zh-CN", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(uiLang, "zh-SG", StringComparison.OrdinalIgnoreCase);
                _langCombo.SelectedIndex = isSimplifiedChinese ? 0 : 1;
                _langCombo.SelectedIndexChanged += (s, e) => ApplyLanguage();

                _pathLabel = new Label
                {
                    Location = new Point(20, 56),
                    AutoSize = true
                };

                _pathBox = new TextBox
                {
                    Text = defaultDir,
                    Location = new Point(20, 80),
                    Size = new Size(315, 25)
                };

                _browseBtn = new Button
                {
                    Location = new Point(345, 79),
                    Size = new Size(75, 27)
                };
                _browseBtn.Click += (s, e) =>
                {
                    using (var dlg = new FolderBrowserDialog { SelectedPath = _pathBox.Text })
                    {
                        if (dlg.ShowDialog() == DialogResult.OK)
                        {
                            _pathBox.Text = Path.Combine(dlg.SelectedPath, AppName);
                        }
                    }
                };

                _desktopShortcutCheck = new CheckBox
                {
                    Checked = true,
                    Location = new Point(20, 120),
                    AutoSize = true
                };

                _startMenuCheck = new CheckBox
                {
                    Checked = true,
                    Location = new Point(20, 148),
                    AutoSize = true
                };

                _autoStartCheck = new CheckBox
                {
                    Checked = true,
                    Location = new Point(20, 176),
                    AutoSize = true
                };

                _launchAfterCheck = new CheckBox
                {
                    Checked = true,
                    Location = new Point(20, 204),
                    AutoSize = true
                };

                _repoLink = new LinkLabel
                {
                    Location = new Point(20, 248),
                    AutoSize = true
                };
                _repoLink.LinkClicked += (s, e) =>
                {
                    try { Process.Start(RepoUrl); } catch { }
                };

                _installBtn = new Button
                {
                    Location = new Point(215, 240),
                    Size = new Size(105, 32)
                };
                _installBtn.Click += OnInstallClick;

                _uninstallBtn = new Button
                {
                    Location = new Point(330, 240),
                    Size = new Size(90, 32)
                };
                _uninstallBtn.Click += OnUninstallClick;

                Controls.AddRange(new Control[]
                {
                    _titleLabel, _langCombo, _pathLabel, _pathBox, _browseBtn,
                    _desktopShortcutCheck, _startMenuCheck, _autoStartCheck, _launchAfterCheck,
                    _repoLink, _installBtn, _uninstallBtn
                });

                ApplyLanguage();
            }

            private void ApplyLanguage()
            {
                bool en = IsEnglish;
                Text = (en ? "KeepAwake Setup v" : "KeepAwake 安装程序 v") + AppVersion;
                _titleLabel.Text = en ? "KeepAwake Tray Utility" : "KeepAwake 托盘防休眠小工具";
                _pathLabel.Text = en ? "Install Location:" : "安装目录：";
                _browseBtn.Text = en ? "Browse..." : "浏览...";
                _desktopShortcutCheck.Text = en ? "Create Desktop Shortcut" : "创建桌面快捷方式";
                _startMenuCheck.Text = en ? "Add to Start Menu" : "添加到开始菜单";
                _autoStartCheck.Text = en ? "Run at Startup" : "开机自启动";
                _launchAfterCheck.Text = en ? "Launch after installation" : "安装完成后立即启动";
                _repoLink.Text = en ? "GitHub Project" : "GitHub 项目主页";
                _installBtn.Text = en ? "Install / Update" : "安装 / 更新";
                _uninstallBtn.Text = en ? "Uninstall" : "卸载";
            }

            private void OnInstallClick(object sender, EventArgs e)
            {
                try
                {
                    string installDir = _pathBox.Text.Trim();
                    if (string.IsNullOrEmpty(installDir))
                    {
                        MessageBox.Show("请选择有效的安装目录。", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    StopRunningInstance();
                    Directory.CreateDirectory(installDir);

                    string exePath = Path.Combine(installDir, "KeepAwake.exe");
                    ExtractEmbeddedExe(exePath);

                    string uninstallExePath = Path.Combine(installDir, "Uninstall.exe");
                    if (!string.Equals(Application.ExecutablePath, uninstallExePath, StringComparison.OrdinalIgnoreCase))
                    {
                        File.Copy(Application.ExecutablePath, uninstallExePath, true);
                    }

                    RegisterUninstallEntry(installDir, exePath, uninstallExePath);

                    if (_desktopShortcutCheck.Checked)
                    {
                        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                        CreateShortcut(Path.Combine(desktop, "KeepAwake.lnk"), exePath, installDir);
                    }

                    if (_startMenuCheck.Checked)
                    {
                        string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                        CreateShortcut(Path.Combine(programs, "KeepAwake.lnk"), exePath, installDir);
                    }

                    SetAutoStart(_autoStartCheck.Checked, exePath);

                    using (RegistryKey settingsKey = Registry.CurrentUser.CreateSubKey(SettingsRegistryPath))
                    {
                        if (settingsKey != null)
                        {
                            settingsKey.SetValue("Language", IsEnglish ? "en" : "zh");
                        }
                    }

                    if (_launchAfterCheck.Checked)
                    {
                        Process.Start(new ProcessStartInfo(exePath) { WorkingDirectory = installDir });
                    }

                    MessageBox.Show(IsEnglish ? "KeepAwake installed successfully!" : "KeepAwake 安装成功！",
                        Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("安装失败：" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }

            private void OnUninstallClick(object sender, EventArgs e)
            {
                try
                {
                    PerformUninstall(_pathBox.Text.Trim(), false);
                    MessageBox.Show("KeepAwake 已卸载。", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("卸载失败：" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }

            private static void StopRunningInstance()
            {
                foreach (Process p in Process.GetProcessesByName(AppName))
                {
                    try
                    {
                        p.Kill();
                        p.WaitForExit(2000);
                    }
                    catch { }
                }
                Thread.Sleep(200);
            }

            private static void ExtractEmbeddedExe(string targetPath)
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream stream = asm.GetManifestResourceStream("KeepAwake.exe"))
                {
                    if (stream == null)
                    {
                        throw new InvalidOperationException("未找到内置的 KeepAwake.exe 资源。");
                    }
                    using (var fs = new FileStream(targetPath, FileMode.Create, FileAccess.Write))
                    {
                        stream.CopyTo(fs);
                    }
                }
            }

            private static void SetAutoStart(bool enable, string exePath)
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, true))
                {
                    if (key == null) return;
                    if (enable && !string.IsNullOrEmpty(exePath))
                    {
                        key.SetValue(AppName, "\"" + exePath + "\"");
                    }
                    else
                    {
                        key.DeleteValue(AppName, false);
                    }
                }
            }

            private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir)
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;
                object shell = Activator.CreateInstance(shellType);
                object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { "KeepAwake 托盘防休眠小工具" });
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
            }
        }

        private static void RegisterUninstallEntry(string installDir, string exePath, string uninstallExePath)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(UninstallRegistryPath))
            {
                if (key == null) return;
                key.SetValue("DisplayName", "KeepAwake 托盘防休眠小工具");
                key.SetValue("DisplayVersion", AppVersion);
                key.SetValue("Publisher", "KeepAwake");
                key.SetValue("InstallLocation", installDir);
                key.SetValue("DisplayIcon", exePath);
                key.SetValue("UninstallString", "\"" + uninstallExePath + "\" /uninstall");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        private static void PerformUninstall(string installDir, bool selfDelete)
        {
            foreach (Process p in Process.GetProcessesByName(AppName))
            {
                try
                {
                    p.Kill();
                    p.WaitForExit(2000);
                }
                catch { }
            }
            Thread.Sleep(200);

            using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunRegistryPath, true))
            {
                if (runKey != null) runKey.DeleteValue(AppName, false);
            }

            Registry.CurrentUser.DeleteSubKeyTree(UninstallRegistryPath, false);

            string desktopShortcut = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "KeepAwake.lnk");
            if (File.Exists(desktopShortcut)) File.Delete(desktopShortcut);

            string startMenuShortcut = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Programs), "KeepAwake.lnk");
            if (File.Exists(startMenuShortcut)) File.Delete(startMenuShortcut);

            string exePath = Path.Combine(installDir, "KeepAwake.exe");
            if (File.Exists(exePath)) File.Delete(exePath);

            if (!selfDelete)
            {
                string uninstallExePath = Path.Combine(installDir, "Uninstall.exe");
                if (File.Exists(uninstallExePath)) File.Delete(uninstallExePath);
                if (Directory.Exists(installDir) && Directory.GetFileSystemEntries(installDir).Length == 0)
                {
                    Directory.Delete(installDir);
                }
            }
        }

        private static void ScheduleSelfDelete(string installDir)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/c ping 127.0.0.1 -n 2 >nul & rmdir /s /q \"" + installDir + "\"",
                CreateNoWindow = true,
                UseShellExecute = false
            });
        }
    }
}
