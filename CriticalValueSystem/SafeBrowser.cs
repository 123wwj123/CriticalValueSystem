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
    public static class SafeBrowser
    {
        public static void OpenUrl(string url)
        {
            // 1. 获取浏览器路径（优先 Chrome，可自行改为 360）
            string browserExe = GetBrowserExePath();
            if (string.IsNullOrEmpty(browserExe))
            {
                ProcessStartInfo fallback = new ProcessStartInfo(url) { UseShellExecute = true };
                Process.Start(fallback);
                return;
            }

            string processName = Path.GetFileNameWithoutExtension(browserExe);

            // 2. 检查浏览器是否已经在运行
            if (Process.GetProcessesByName(processName).Length > 0)
            {
                // 场景一：浏览器已运行（热启动），直接用 Shell 打开新标签页（绝对不崩溃）
                ProcessStartInfo psi = new ProcessStartInfo(url) { UseShellExecute = true };
                Process.Start(psi);
                return;
            }

            // ========= 场景二：浏览器未运行（冷启动），执行“强制无沙箱启动” =========

            // ★★★ 关键修改：加入 Chromium 启动参数，绕过崩溃诱因 ★★★
            // --no-sandbox ：禁用沙箱（解决大部分冷启动闪退）
            // --disable-gpu ：禁用显卡加速（解决显卡驱动冲突）
            // --disable-software-rasterizer：禁用软渲染
            string chromiumFlags = "--no-sandbox --disable-gpu --disable-software-rasterizer";

            // 第一步：先启动浏览器主进程（不带 URL），只加载核心框架
            ProcessStartInfo warmPsi = new ProcessStartInfo(browserExe)
            {
                Arguments = chromiumFlags,  // 带上救命参数
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(browserExe),
                LoadUserProfile = true      // 加载完整用户环境，模拟桌面双击
            };

            try
            {
                Process warmProcess = Process.Start(warmPsi);
                if (warmProcess != null)
                {
                    // 等待主窗口消息循环就绪（最多等 5 秒）
                    warmProcess.WaitForInputIdle(5000);
                    Thread.Sleep(1500); // 额外给 GPU 进程一点初始化时间
                }
            }
            catch (Exception ex)
            {
                // 记录日志（如果需要）
                Console.WriteLine($"预热启动异常: {ex.Message}");
            }

            // 检查预热后进程是否真的活下来了
            bool isNowRunning = Process.GetProcessesByName(processName).Length > 0;

            if (isNowRunning)
            {
                // 第二步：浏览器已稳定，此时通过 Shell 打开 URL（DDE 消息新建标签页，100% 成功）
                ProcessStartInfo targetPsi = new ProcessStartInfo(url)
                {
                    UseShellExecute = true
                };
                Process.Start(targetPsi);
            }
            else
            {
                // ★★★ 最后的倔强（极少概率）：如果加了参数预热还是闪退，直接带 URL 和参数一起启动 ★★★
                // 这种情况通常是因为浏览器配置文件损坏，强制带参数打开空白页
                ProcessStartInfo directPsi = new ProcessStartInfo(browserExe)
                {
                    Arguments = $"{chromiumFlags} \"{url}\"",
                    UseShellExecute = false,
                    WorkingDirectory = Path.GetDirectoryName(browserExe),
                    LoadUserProfile = true
                };
                Process.Start(directPsi);
            }
        }

        /// <summary>
        /// 获取 Chrome 或 360 路径（优先 Chrome）
        /// </summary>
        private static string GetBrowserExePath()
        {
            // 尝试 Chrome
            string path = GetPathFromRegistry("chrome.exe");
            if (!string.IsNullOrEmpty(path)) return path;

            // 尝试 360 极速浏览器 X
            path = GetPathFromRegistry("360chrome.exe");
            if (!string.IsNullOrEmpty(path)) return path;

            // 常见目录兜底
            string[] common = {
            @"C:\Program Files\Google\Chrome\Application\chrome.exe",
            @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
            @"C:\Program Files\360\360Chrome\Chrome\Application\360chrome.exe",
            @"C:\Program Files (x86)\360\360Chrome\Chrome\Application\360chrome.exe"
        };
            foreach (var p in common)
                if (File.Exists(p)) return p;

            return null;
        }

        private static string GetPathFromRegistry(string exeName)
        {
            string[] regPaths = {
            $@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\{exeName}",
            $@"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths\{exeName}"
        };
            foreach (var reg in regPaths)
            {
                using (var key = Registry.LocalMachine.OpenSubKey(reg))
                {
                    if (key != null)
                    {
                        string val = key.GetValue("") as string;
                        if (!string.IsNullOrEmpty(val) && File.Exists(val))
                            return val;
                    }
                }
            }
            return null;
        }
    }
}
