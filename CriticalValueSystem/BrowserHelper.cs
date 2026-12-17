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
    using System;
    using System.Diagnostics;
    using System.IO;
    using System.Threading;
    using Microsoft.Win32;

    public static class SafeBrowserOpener
    {
        /// <summary>
        /// 安全打开 360 极速浏览器 X（解决冷启动崩溃）
        /// </summary>
        public static void OpenUrl(string url)
        {
            // 1. 获取 360 浏览器安装路径
            string browserExe = Get360BrowserExePath();
            if (string.IsNullOrEmpty(browserExe))
            {
                // 找不到 360 则降级为系统默认打开（兜底）
                ProcessStartInfo fallback = new ProcessStartInfo(url) { UseShellExecute = true };
                Process.Start(fallback);
                return;
            }

            string processName = Path.GetFileNameWithoutExtension(browserExe);
            bool isBrowserRunning = Process.GetProcessesByName(processName).Length > 0;

            // ========= 核心修正：预热阶段 =========
            // 如果浏览器没运行，只启动 EXE，绝对不传递任何 URL 参数！
            if (!isBrowserRunning)
            {
                ProcessStartInfo warmPsi = new ProcessStartInfo(browserExe)
                {
                    UseShellExecute = false,               // 直接启动 EXE
                    WorkingDirectory = Path.GetDirectoryName(browserExe) // 必须指定工作目录
                };

                try
                {
                    Process.Start(warmPsi);
                    // 等待主窗口稳定（2秒足够 GPU/沙箱初始化）
                    Thread.Sleep(2000);
                }
                catch (Exception ex)
                {
                    // 极端情况：如果连 EXE 都启动不了（杀毒拦截），走系统默认
                    ProcessStartInfo fallback = new ProcessStartInfo(url) { UseShellExecute = true };
                    Process.Start(fallback);
                    return;
                }
            }

            // ========= 核心修正：打开目标网页 =========
            // 此时浏览器要么刚刚预热完成，要么早已运行。
            // 必须用 UseShellExecute=true 让 Windows Shell 通过 DDE/消息机制发送 URL，
            // 这等价于“手动打开浏览器后，再双击链接”的效果，绝不触发冷启动崩溃。
            ProcessStartInfo targetPsi = new ProcessStartInfo(url)
            {
                UseShellExecute = true
            };
            Process.Start(targetPsi);
        }

        /// <summary>
        /// 从注册表读取 360 浏览器 EXE 路径
        /// </summary>
        private static string Get360BrowserExePath()
        {
            // 优先从 App Paths 读取
            string[] regPaths = new string[]
            {
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\360chrome.exe",
            @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths\360chrome.exe"
            };

            foreach (string reg in regPaths)
            {
                using (var key = Registry.LocalMachine.OpenSubKey(reg))
                {
                    if (key != null)
                    {
                        string path = key.GetValue("") as string;
                        if (!string.IsNullOrEmpty(path) && File.Exists(path))
                            return path;
                    }
                }
            }

            // 常见默认安装目录
            string[] commonPaths = new string[]
            {
            @"C:\Program Files\360\360Chrome\Chrome\Application\360chrome.exe",
            @"C:\Program Files (x86)\360\360Chrome\Chrome\Application\360chrome.exe"
            };

            foreach (string path in commonPaths)
            {
                if (File.Exists(path))
                    return path;
            }

            return null;
        }


        /// <summary>
        /// 使用 Chrome（或 360）打开 URL，完全模拟 VB 的 ShellExecute 行为
        /// </summary>
        public static void OpenUrlWithChrome(string url)
        {
            // 1. 获取浏览器 EXE 路径（优先 Chrome，若找不到可换成 360）
            string chromePath = GetChromePath();
            if (string.IsNullOrEmpty(chromePath))
            {
                // 降级：用系统默认浏览器（若你希望强制用 360，可改成获取 360 路径）
                ProcessStartInfo fallback = new ProcessStartInfo(url) { UseShellExecute = true };
                Process.Start(fallback);
                return;
            }

            // 2. 启动参数：URL 本身（若包含特殊字符，需加双引号，VB 的 ShellExecute 会自动处理，但 C# 最好显式包裹）
            string arguments = $"\"{url}\"";  // 用引号包裹，防止空格或 & 符号被截断

            // 3. 设置 ProcessStartInfo，与 VB 的 ShellExecute 参数映射：
            //    - 不 UseShellExecute（直接启动 EXE）
            //    - 设置 WorkingDirectory 为浏览器所在目录（VB 传 vbNullString 表示当前目录，但设为 EXE 目录更稳）
            //    - 窗口风格设为 Normal（对应 VB 的 1）
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = chromePath,
                Arguments = arguments,
                UseShellExecute = false,           // 直接启动 EXE，不经过 Shell
                WorkingDirectory = Path.GetDirectoryName(chromePath),
                WindowStyle = ProcessWindowStyle.Normal
            };

            try
            {
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                // 若启动失败，退回到系统默认打开方式
                ProcessStartInfo fallback = new ProcessStartInfo(url) { UseShellExecute = true };
                Process.Start(fallback);
            }
        }

        /// <summary>
        /// 获取 Chrome 安装路径（与你的 VB 逻辑完全一致）
        /// </summary>
        private static string GetChromePath()
        {
            // 1. 常见固定路径（与 VB 数组对应）
            string[] commonPaths = new string[]
            {
            @"C:\Program Files\Google\Chrome\Application\chrome.exe",
            @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                         @"Google\Chrome\Application\chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                         @"Google\Chrome Beta\Application\chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                         @"Google\Chrome Dev\Application\chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                         @"Google\Chrome SxS\Application\chrome.exe")
            };

            foreach (string path in commonPaths)
            {
                if (File.Exists(path))
                    return path;
            }

            // 2. 从注册表查找（对应 VB 的 GetChromePathFromRegistry）
            string regPath = GetChromePathFromRegistry();
            if (File.Exists(regPath))
                return regPath;

            return null;
        }

        private static string GetChromePathFromRegistry()
        {
            using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe"))
            {
                if (key != null)
                {
                    string path = key.GetValue("") as string;
                    if (!string.IsNullOrEmpty(path))
                        return path;
                }
            }
            using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe"))
            {
                if (key != null)
                {
                    string path = key.GetValue("") as string;
                    if (!string.IsNullOrEmpty(path))
                        return path;
                }
            }
            return null;
        }


    }
}
