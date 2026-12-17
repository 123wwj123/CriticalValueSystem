using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CriticalValueSystem
{
    public static class ChromeStarter
    {
        public static void OpenUrl(string url)
        {
            string chromeExe = GetChromePath();
            if (string.IsNullOrEmpty(chromeExe))
            {
                // 降级方案
                ProcessStartInfo fallback = new ProcessStartInfo(url) { UseShellExecute = true };
                Process.Start(fallback);
                return;
            }

            string processName = Path.GetFileNameWithoutExtension(chromeExe);
            string arguments = $"--no-sandbox --disable-gpu \"{url}\"";

            // 方法一：直接尝试带 URL 和救命参数启动（如果成功，省去预热）
            try
            {
                ProcessStartInfo directPsi = new ProcessStartInfo(chromeExe, arguments)
                {
                    UseShellExecute = false,
                    WorkingDirectory = Path.GetDirectoryName(chromeExe),
                    WindowStyle = ProcessWindowStyle.Normal
                };
                Process p = Process.Start(directPsi);
                // 等待一下看看进程是否正常（不会立即退出）
                Thread.Sleep(500);
                if (!p.HasExited)
                {
                    // 进程存活，说明成功，直接返回
                    return;
                }
            }
            catch
            {
                // 直接启动失败，继续使用预热方案
            }

            // 方法二：预热启动（不带 URL，强制创建窗口）
            // 检查是否已有 Chrome 进程在运行（可能来自之前的尝试）
            if (Process.GetProcessesByName(processName).Length == 0)
            {
                // 预热参数：--new-window about:blank 确保显示一个空白窗口
                string warmArgs = "--no-sandbox --disable-gpu --new-window about:blank";
                ProcessStartInfo warmPsi = new ProcessStartInfo(chromeExe, warmArgs)
                {
                    UseShellExecute = false,
                    WorkingDirectory = Path.GetDirectoryName(chromeExe),
                    WindowStyle = ProcessWindowStyle.Normal,
                    LoadUserProfile = true
                };
                try
                {
                    Process warmProcess = Process.Start(warmPsi);
                    if (warmProcess != null)
                    {
                        // 等待窗口出现（最多 5 秒）
                        warmProcess.WaitForInputIdle(5000);
                        // 额外等待确保窗口完全渲染
                        Thread.Sleep(2000);
                    }
                }
                catch (Exception ex)
                {
                    // 记录日志（可选）
                    Console.WriteLine($"预热失败: {ex.Message}");
                }
            }

            // 现在浏览器应该已经有一个可见窗口了（无论是预热刚启动，还是之前已存在）
            // 通过 Shell 打开 URL，此时会复用已有窗口，新建标签页并显示
            ProcessStartInfo shellPsi = new ProcessStartInfo(url)
            {
                UseShellExecute = true
            };
            Process.Start(shellPsi);
        }

        private static string GetChromePath()
        {
            // 注册表优先
            string[] regKeys = {
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe",
            @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe"
        };
            foreach (var key in regKeys)
            {
                using (var rk = Registry.LocalMachine.OpenSubKey(key))
                {
                    if (rk != null)
                    {
                        string path = rk.GetValue("") as string;
                        if (!string.IsNullOrEmpty(path) && File.Exists(path))
                            return path;
                    }
                }
            }

            // 常见目录
            string[] common = {
            @"C:\Program Files\Google\Chrome\Application\chrome.exe",
            @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                         @"Google\Chrome\Application\chrome.exe")
        };
            foreach (var p in common)
                if (File.Exists(p)) return p;

            return null;
        }
    }
}
