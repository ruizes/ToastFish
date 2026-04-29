using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace ToastFish.Model.ContextDetection
{
    public class ContextDetector
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        public string GetActiveWindowTitle()
        {
            const int nChars = 256;
            StringBuilder Buff = new StringBuilder(nChars);
            IntPtr handle = GetForegroundWindow();

            if (GetWindowText(handle, Buff, nChars) > 0)
            {
                return Buff.ToString();
            }
            return "";
        }

        public Process GetActiveProcess()
        {
            IntPtr handle = GetForegroundWindow();
            GetWindowThreadProcessId(handle, out uint processId);
            try
            {
                return Process.GetProcessById((int)processId);
            }
            catch
            {
                return null;
            }
        }

        public string GetActiveProcessName()
        {
            Process process = GetActiveProcess();
            return process?.ProcessName ?? "";
        }

        public string GetActiveProcessFileName()
        {
            Process process = GetActiveProcess();
            try
            {
                return process?.MainModule?.FileName ?? "";
            }
            catch
            {
                return "";
            }
        }

        public ContextInfo GetCurrentContext()
        {
            ContextInfo context = new ContextInfo
            {
                CurrentTime = DateTime.Now,
                WindowTitle = GetActiveWindowTitle(),
                ProcessName = GetActiveProcessName()
            };

            context.DetectScenario();
            return context;
        }
    }

    public class ContextInfo
    {
        public DateTime CurrentTime { get; set; }
        public string WindowTitle { get; set; }
        public string ProcessName { get; set; }
        public ScenarioType Scenario { get; private set; }
        public string ScenarioName { get; private set; }

        public void DetectScenario()
        {
            string lowerProcessName = ProcessName?.ToLower() ?? "";
            string lowerWindowTitle = WindowTitle?.ToLower() ?? "";

            if (IsProgrammingScenario(lowerProcessName, lowerWindowTitle))
            {
                Scenario = ScenarioType.Programming;
                ScenarioName = "编程开发";
            }
            else if (IsBrowserScenario(lowerProcessName, lowerWindowTitle))
            {
                Scenario = DetectBrowserScenario(lowerWindowTitle);
                ScenarioName = GetScenarioName(Scenario);
            }
            else if (IsOfficeScenario(lowerProcessName, lowerWindowTitle))
            {
                Scenario = ScenarioType.Office;
                ScenarioName = "办公学习";
            }
            else if (IsEntertainmentScenario(lowerProcessName, lowerWindowTitle))
            {
                Scenario = ScenarioType.Entertainment;
                ScenarioName = "娱乐休闲";
            }
            else if (IsTimeBasedScenario())
            {
                Scenario = GetTimeBasedScenario();
                ScenarioName = GetScenarioName(Scenario);
            }
            else
            {
                Scenario = ScenarioType.General;
                ScenarioName = "通用词汇";
            }
        }

        private bool IsProgrammingScenario(string processName, string windowTitle)
        {
            string[] programmingProcesses = new string[]
            {
                "code", "devenv", "visualstudio", "eclipse", "idea", "pycharm",
                "webstorm", "phpstorm", "androidstudio", "sublime_text", "atom",
                "notepad++", "vim", "gvim", "trae", "cursor", "windsurf",
                "solocoder", "github", "gitkraken", "sourcetree"
            };

            foreach (var proc in programmingProcesses)
            {
                if (processName.Contains(proc))
                    return true;
            }

            if (windowTitle.Contains("visual studio") || 
                windowTitle.Contains("vs code") ||
                windowTitle.Contains("jetbrains") ||
                windowTitle.Contains("trae") ||
                windowTitle.Contains("solocoder"))
                return true;

            return false;
        }

        private bool IsBrowserScenario(string processName, string windowTitle)
        {
            string[] browserProcesses = new string[]
            {
                "chrome", "msedge", "firefox", "safari", "opera", "brave", "vivaldi"
            };

            foreach (var proc in browserProcesses)
            {
                if (processName.Contains(proc))
                    return true;
            }

            return false;
        }

        private ScenarioType DetectBrowserScenario(string windowTitle)
        {
            if (windowTitle.Contains("github") || 
                windowTitle.Contains("stackoverflow") ||
                windowTitle.Contains("csdn") ||
                windowTitle.Contains("掘金") ||
                windowTitle.Contains("segmentfault") ||
                windowTitle.Contains("leetcode") ||
                windowTitle.Contains("docker") ||
                windowTitle.Contains("kubernetes") ||
                windowTitle.Contains("azure") ||
                windowTitle.Contains("aws"))
            {
                return ScenarioType.Programming;
            }
            else if (windowTitle.Contains("baidu") ||
                     windowTitle.Contains("google") ||
                     windowTitle.Contains("bing"))
            {
                return ScenarioType.General;
            }
            else if (windowTitle.Contains("youtube") ||
                     windowTitle.Contains("bilibili") ||
                     windowTitle.Contains("netflix") ||
                     windowTitle.Contains("hulu") ||
                     windowTitle.Contains("iqiyi") ||
                     windowTitle.Contains("youku") ||
                     windowTitle.Contains("tencent video"))
            {
                return ScenarioType.Entertainment;
            }
            else if (windowTitle.Contains("twitter") ||
                     windowTitle.Contains("facebook") ||
                     windowTitle.Contains("instagram") ||
                     windowTitle.Contains("weibo") ||
                     windowTitle.Contains("zhihu") ||
                     windowTitle.Contains("douban"))
            {
                return ScenarioType.Social;
            }
            else if (windowTitle.Contains("shopping") ||
                     windowTitle.Contains("taobao") ||
                     windowTitle.Contains("tmall") ||
                     windowTitle.Contains("jd.com") ||
                     windowTitle.Contains("amazon"))
            {
                return ScenarioType.Shopping;
            }

            return ScenarioType.General;
        }

        private bool IsOfficeScenario(string processName, string windowTitle)
        {
            string[] officeProcesses = new string[]
            {
                "winword", "excel", "powerpnt", "outlook", "onenote",
                "word", "powerpoint", "wps", "wpsoffice"
            };

            foreach (var proc in officeProcesses)
            {
                if (processName.Contains(proc))
                    return true;
            }

            return false;
        }

        private bool IsEntertainmentScenario(string processName, string windowTitle)
        {
            string[] entertainmentProcesses = new string[]
            {
                "steam", "epicgameslauncher", "origin", "uplay",
                "spotify", "neteasemusic", "qqmusic", "kuwo",
                "potplayer", "vlc", "mpc-hc", "windows media player"
            };

            foreach (var proc in entertainmentProcesses)
            {
                if (processName.Contains(proc))
                    return true;
            }

            return false;
        }

        private bool IsTimeBasedScenario()
        {
            int hour = CurrentTime.Hour;
            
            if (hour >= 6 && hour < 9)
                return true;
            else if (hour >= 12 && hour < 14)
                return true;
            else if (hour >= 18 && hour < 20)
                return true;
            else if (hour >= 22 || hour < 6)
                return true;

            return false;
        }

        private ScenarioType GetTimeBasedScenario()
        {
            int hour = CurrentTime.Hour;
            DayOfWeek day = CurrentTime.DayOfWeek;

            bool isWeekend = day == DayOfWeek.Saturday || day == DayOfWeek.Sunday;

            if (hour >= 6 && hour < 9)
                return ScenarioType.Morning;
            else if (hour >= 12 && hour < 14)
                return ScenarioType.Lunch;
            else if (hour >= 18 && hour < 20)
                return ScenarioType.Evening;
            else if (hour >= 22 || hour < 6)
                return ScenarioType.Night;

            return isWeekend ? ScenarioType.Weekend : ScenarioType.Working;
        }

        private string GetScenarioName(ScenarioType scenario)
        {
            switch (scenario)
            {
                case ScenarioType.Programming:
                    return "编程开发";
                case ScenarioType.Office:
                    return "办公学习";
                case ScenarioType.Entertainment:
                    return "娱乐休闲";
                case ScenarioType.Social:
                    return "社交互动";
                case ScenarioType.Shopping:
                    return "购物消费";
                case ScenarioType.Morning:
                    return "清晨时光";
                case ScenarioType.Lunch:
                    return "午餐时间";
                case ScenarioType.Evening:
                    return "傍晚时分";
                case ScenarioType.Night:
                    return "夜晚休息";
                case ScenarioType.Weekend:
                    return "周末休闲";
                case ScenarioType.Working:
                    return "工作时间";
                default:
                    return "通用词汇";
            }
        }
    }

    public enum ScenarioType
    {
        General,
        Programming,
        Office,
        Entertainment,
        Social,
        Shopping,
        Morning,
        Lunch,
        Evening,
        Night,
        Weekend,
        Working
    }
}
