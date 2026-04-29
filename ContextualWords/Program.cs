using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace ContextualWords
{
    class Program
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        private static HttpListener _listener;
        private static Thread _listenerThread;
        private static bool _isRunning;
        private static string _baseUrl = "http://localhost:8766/";
        private static WordPushData _currentWordData;
        private static object _dataLock = new object();
        private static ManualResetEvent _wordReceived = new ManualResetEvent(false);
        private static string _lastAction = "";
        private static NotifyIcon _notifyIcon;

        static void Main(string[] args)
        {
            Console.WriteLine("========================================");
            Console.WriteLine("ToastFish Contextual Word Learning");
            Console.WriteLine("========================================");
            Console.WriteLine();

            SetupTrayIcon();

            Console.WriteLine("Detecting current context...");
            ContextInfo context = DetectCurrentContext();
            Console.WriteLine("Current scenario: " + context.ScenarioName);
            Console.WriteLine("Detected process: " + context.ProcessName);
            Console.WriteLine();

            StartWebServer();

            Console.WriteLine("Web server started: " + _baseUrl);
            Console.WriteLine("Opening browser...");
            Console.WriteLine();

            try
            {
                Process.Start(new ProcessStartInfo(_baseUrl) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Console.WriteLine("Cannot open browser automatically: " + ex.Message);
                Console.WriteLine("Please open manually: " + _baseUrl);
            }

            Console.WriteLine();
            Console.WriteLine("Ready to push words...");
            Console.WriteLine("Press Ctrl+C to exit");
            Console.WriteLine();

            PushContextualWords(context);

            StopWebServer();
            _notifyIcon.Visible = false;
        }

        #region Tray Icon

        private static void SetupTrayIcon()
        {
            _notifyIcon = new NotifyIcon();
            _notifyIcon.Icon = SystemIcons.Application;
            _notifyIcon.Text = "ToastFish - Contextual Learning";
            _notifyIcon.Visible = true;

            ContextMenuStrip menu = new ContextMenuStrip();
            
            ToolStripMenuItem startItem = new ToolStripMenuItem("Start Learning");
            startItem.Click += new EventHandler(startItem_Click);
            
            ToolStripMenuItem openItem = new ToolStripMenuItem("Open Browser");
            openItem.Click += new EventHandler(openItem_Click);

            ToolStripMenuItem exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += new EventHandler(exitItem_Click);

            menu.Items.Add(startItem);
            menu.Items.Add(openItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);

            _notifyIcon.ContextMenuStrip = menu;
        }

        #endregion

        #region Tray Event Handlers

        private static void startItem_Click(object sender, EventArgs e)
        {
            ContextInfo context = DetectCurrentContext();
            Thread t = new Thread(new ThreadStart(StartLearning));
            t.IsBackground = true;
            t.Start();
        }

        private static void StartLearning()
        {
            ContextInfo context = DetectCurrentContext();
            PushContextualWords(context);
        }

        private static void openItem_Click(object sender, EventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo(_baseUrl) { UseShellExecute = true });
            }
            catch { }
        }

        private static void exitItem_Click(object sender, EventArgs e)
        {
            _notifyIcon.Visible = false;
            Environment.Exit(0);
        }

        #endregion

        #region Context Detection

        private static string GetActiveWindowTitle()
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

        private static Process GetActiveProcess()
        {
            IntPtr handle = GetForegroundWindow();
            uint processId;
            GetWindowThreadProcessId(handle, out processId);
            try
            {
                return Process.GetProcessById((int)processId);
            }
            catch
            {
                return null;
            }
        }

        private static string GetActiveProcessName()
        {
            Process process = GetActiveProcess();
            if (process != null)
            {
                return process.ProcessName;
            }
            return "";
        }

        private static ContextInfo DetectCurrentContext()
        {
            ContextInfo context = new ContextInfo();
            context.CurrentTime = DateTime.Now;
            context.WindowTitle = GetActiveWindowTitle();
            context.ProcessName = GetActiveProcessName();
            DetectScenario(context);
            return context;
        }

        private static void DetectScenario(ContextInfo context)
        {
            string lowerProcessName = "";
            if (context.ProcessName != null)
            {
                lowerProcessName = context.ProcessName.ToLower();
            }
            
            string lowerWindowTitle = "";
            if (context.WindowTitle != null)
            {
                lowerWindowTitle = context.WindowTitle.ToLower();
            }

            if (IsProgrammingScenario(lowerProcessName, lowerWindowTitle))
            {
                context.Scenario = ScenarioType.Programming;
                context.ScenarioName = "Programming";
            }
            else if (IsBrowserScenario(lowerProcessName, lowerWindowTitle))
            {
                context.Scenario = DetectBrowserScenario(lowerWindowTitle);
                context.ScenarioName = GetScenarioName(context.Scenario);
            }
            else if (IsOfficeScenario(lowerProcessName, lowerWindowTitle))
            {
                context.Scenario = ScenarioType.Office;
                context.ScenarioName = "Office";
            }
            else if (IsEntertainmentScenario(lowerProcessName, lowerWindowTitle))
            {
                context.Scenario = ScenarioType.Entertainment;
                context.ScenarioName = "Entertainment";
            }
            else if (IsTimeBasedScenario(context.CurrentTime))
            {
                context.Scenario = GetTimeBasedScenario(context.CurrentTime);
                context.ScenarioName = GetScenarioName(context.Scenario);
            }
            else
            {
                context.Scenario = ScenarioType.General;
                context.ScenarioName = "General";
            }
        }

        private static bool IsProgrammingScenario(string processName, string windowTitle)
        {
            string[] programmingProcesses = new string[]
            {
                "code", "devenv", "eclipse", "idea", "pycharm",
                "notepad++", "vim", "trae", "cursor", "solocoder"
            };

            foreach (var proc in programmingProcesses)
            {
                if (processName.Contains(proc))
                    return true;
            }

            if (windowTitle.Contains("visual studio") || 
                windowTitle.Contains("vs code") ||
                windowTitle.Contains("solocoder") ||
                windowTitle.Contains("trae"))
                return true;

            return false;
        }

        private static bool IsBrowserScenario(string processName, string windowTitle)
        {
            string[] browserProcesses = new string[]
            {
                "chrome", "msedge", "firefox", "opera"
            };

            foreach (var proc in browserProcesses)
            {
                if (processName.Contains(proc))
                    return true;
            }

            return false;
        }

        private static ScenarioType DetectBrowserScenario(string windowTitle)
        {
            if (windowTitle.Contains("github") || 
                windowTitle.Contains("stackoverflow") ||
                windowTitle.Contains("csdn") ||
                windowTitle.Contains("leetcode"))
            {
                return ScenarioType.Programming;
            }
            else if (windowTitle.Contains("youtube") ||
                     windowTitle.Contains("bilibili") ||
                     windowTitle.Contains("netflix"))
            {
                return ScenarioType.Entertainment;
            }

            return ScenarioType.General;
        }

        private static bool IsOfficeScenario(string processName, string windowTitle)
        {
            string[] officeProcesses = new string[]
            {
                "winword", "excel", "powerpnt", "wps"
            };

            foreach (var proc in officeProcesses)
            {
                if (processName.Contains(proc))
                    return true;
            }

            return false;
        }

        private static bool IsEntertainmentScenario(string processName, string windowTitle)
        {
            string[] entertainmentProcesses = new string[]
            {
                "steam", "spotify", "vlc", "potplayer"
            };

            foreach (var proc in entertainmentProcesses)
            {
                if (processName.Contains(proc))
                    return true;
            }

            return false;
        }

        private static bool IsTimeBasedScenario(DateTime time)
        {
            int hour = time.Hour;
            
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

        private static ScenarioType GetTimeBasedScenario(DateTime time)
        {
            int hour = time.Hour;
            DayOfWeek day = time.DayOfWeek;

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

        private static string GetScenarioName(ScenarioType scenario)
        {
            switch (scenario)
            {
                case ScenarioType.Programming: return "Programming";
                case ScenarioType.Office: return "Office";
                case ScenarioType.Entertainment: return "Entertainment";
                case ScenarioType.Morning: return "Morning";
                case ScenarioType.Lunch: return "Lunch Time";
                case ScenarioType.Evening: return "Evening";
                case ScenarioType.Night: return "Night";
                case ScenarioType.Weekend: return "Weekend";
                case ScenarioType.Working: return "Working Hours";
                default: return "General";
            }
        }

        #endregion

        #region Sample Word Data

        private static Dictionary<ScenarioType, List<SampleWord>> GetSampleWords()
        {
            var words = new Dictionary<ScenarioType, List<SampleWord>>();

            words[ScenarioType.Programming] = new List<SampleWord>
            {
                new SampleWord("algorithm", "算法", "n.", "a set of rules for solving a problem", "The algorithm solves the problem efficiently."),
                new SampleWord("variable", "变量", "n.", "a named storage location", "Assign the value to the variable."),
                new SampleWord("function", "函数", "n.", "a block of code that performs a task", "Call this function to calculate the result."),
                new SampleWord("debug", "调试", "v.", "to find and fix errors", "You need to debug this code."),
                new SampleWord("compile", "编译", "v.", "to convert code to machine language", "Compile the source code first."),
                new SampleWord("database", "数据库", "n.", "a structured collection of data", "Query the database for information."),
                new SampleWord("interface", "接口", "n.", "a point of interaction", "Implement this interface in your class."),
                new SampleWord("parameter", "参数", "n.", "a value passed to a function", "Pass the parameter correctly."),
                new SampleWord("return", "返回", "v.", "to send back a value", "Return the result to the caller."),
                new SampleWord("loop", "循环", "n.", "repeating a block of code", "Use a loop to iterate through items.")
            };

            words[ScenarioType.Office] = new List<SampleWord>
            {
                new SampleWord("document", "文档", "n.", "a written or printed paper", "Open the document for editing."),
                new SampleWord("meeting", "会议", "n.", "a gathering of people", "Attend the meeting at 3 PM."),
                new SampleWord("email", "邮件", "n.", "electronic mail", "Send me an email with the details."),
                new SampleWord("report", "报告", "n.", "a written account", "Submit the report by Friday."),
                new SampleWord("project", "项目", "n.", "a planned undertaking", "Manage the project effectively.")
            };

            words[ScenarioType.General] = new List<SampleWord>
            {
                new SampleWord("beautiful", "美丽的", "adj.", "pleasing to the senses", "The sunset is beautiful."),
                new SampleWord("important", "重要的", "adj.", "of great significance", "This is an important decision."),
                new SampleWord("different", "不同的", "adj.", "not the same", "They have different opinions."),
                new SampleWord("experience", "经验", "n.", "knowledge from practice", "She has years of experience."),
                new SampleWord("understand", "理解", "v.", "to comprehend", "I understand what you mean.")
            };

            words[ScenarioType.Morning] = new List<SampleWord>
            {
                new SampleWord("morning", "早晨", "n.", "the early part of the day", "Good morning!"),
                new SampleWord("coffee", "咖啡", "n.", "a hot drink made from beans", "I need coffee to wake up."),
                new SampleWord("breakfast", "早餐", "n.", "the first meal of the day", "Eat a healthy breakfast."),
                new SampleWord("sunrise", "日出", "n.", "the sun rising", "Watch the sunrise."),
                new SampleWord("fresh", "新鲜的", "adj.", "new or not stale", "Fresh air is good for you.")
            };

            return words;
        }

        private static List<SampleWord> GetWordsForScenario(ScenarioType scenario)
        {
            var allWords = GetSampleWords();
            List<SampleWord> result;
            
            if (allWords.TryGetValue(scenario, out result))
            {
                return new List<SampleWord>(result);
            }
            
            return allWords[ScenarioType.General];
        }

        #endregion

        #region Web Server

        private static void StartWebServer()
        {
            _currentWordData = new WordPushData();
            _listener = new HttpListener();
            _listener.Prefixes.Add(_baseUrl);
            _listener.Start();
            _isRunning = true;

            _listenerThread = new Thread(Listen);
            _listenerThread.IsBackground = true;
            _listenerThread.Start();
        }

        private static void StopWebServer()
        {
            _isRunning = false;
            if (_listener != null)
            {
                _listener.Stop();
                _listener.Close();
            }
            if (_listenerThread != null)
            {
                _listenerThread.Join(1000);
            }
        }

        private static void Listen()
        {
            while (_isRunning)
            {
                try
                {
                    HttpListenerContext context = _listener.GetContext();
                    ThreadPool.QueueUserWorkItem(new WaitCallback(ProcessRequest), context);
                }
                catch (HttpListenerException)
                {
                    if (!_isRunning) break;
                    throw;
                }
            }
        }

        private static void ProcessRequest(object state)
        {
            HttpListenerContext context = (HttpListenerContext)state;
            HttpListenerRequest request = context.Request;
            HttpListenerResponse response = context.Response;

            string path = request.Url.AbsolutePath;

            try
            {
                if (path == "/" || path == "/index.html")
                {
                    ServeHtmlPage(response);
                }
                else if (path == "/api/current")
                {
                    ServeCurrentWord(response);
                }
                else if (path == "/api/action" && request.HttpMethod == "POST")
                {
                    ServeAction(request, response);
                }
                else if (path == "/api/poll")
                {
                    ServePoll(response);
                }
                else
                {
                    response.StatusCode = 404;
                    response.Close();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Request error: " + ex.Message);
                try
                {
                    response.StatusCode = 500;
                    response.Close();
                }
                catch { }
            }
        }

        private static void ServeHtmlPage(HttpListenerResponse response)
        {
            string html = GetHtmlPage();
            byte[] buffer = Encoding.UTF8.GetBytes(html);
            response.ContentType = "text/html; charset=utf-8";
            response.ContentLength64 = buffer.Length;
            response.OutputStream.Write(buffer, 0, buffer.Length);
            response.Close();
        }

        private static void ServeCurrentWord(HttpListenerResponse response)
        {
            lock (_dataLock)
            {
                string json = SerializeWordPushData(_currentWordData);
                byte[] buffer = Encoding.UTF8.GetBytes(json);
                response.ContentType = "application/json; charset=utf-8";
                response.ContentLength64 = buffer.Length;
                response.OutputStream.Write(buffer, 0, buffer.Length);
                response.Close();
            }
        }

        private static void ServeAction(HttpListenerRequest request, HttpListenerResponse response)
        {
            using (StreamReader reader = new StreamReader(request.InputStream, request.ContentEncoding))
            {
                string body = reader.ReadToEnd();
                string action = ParseActionFromJson(body);

                _lastAction = action;
                _wordReceived.Set();

                string json = "{\"success\":true}";
                byte[] buffer = Encoding.UTF8.GetBytes(json);
                response.ContentType = "application/json; charset=utf-8";
                response.ContentLength64 = buffer.Length;
                response.OutputStream.Write(buffer, 0, buffer.Length);
                response.Close();
            }
        }

        private static void ServePoll(HttpListenerResponse response)
        {
            int timeout = 30000;
            int waitTime = 0;
            int checkInterval = 500;

            int initialVersion;
            lock (_dataLock)
            {
                initialVersion = _currentWordData.Version;
            }

            while (waitTime < timeout)
            {
                lock (_dataLock)
                {
                    if (_currentWordData.Version != initialVersion)
                    {
                        string json = SerializeWordPushData(_currentWordData);
                        byte[] buffer = Encoding.UTF8.GetBytes(json);
                        response.ContentType = "application/json; charset=utf-8";
                        response.ContentLength64 = buffer.Length;
                        response.OutputStream.Write(buffer, 0, buffer.Length);
                        response.Close();
                        return;
                    }
                }
                Thread.Sleep(checkInterval);
                waitTime += checkInterval;
            }

            string timeoutJson = "{\"timeout\":true}";
            byte[] timeoutBuffer = Encoding.UTF8.GetBytes(timeoutJson);
            response.ContentType = "application/json; charset=utf-8";
            response.ContentLength64 = timeoutBuffer.Length;
            response.OutputStream.Write(timeoutBuffer, 0, timeoutBuffer.Length);
            response.Close();
        }

        private static string SerializeWordPushData(WordPushData data)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("{");
            sb.Append("\"version\":" + data.Version + ",");
            sb.Append("\"type\":\"" + (data.Type ?? "") + "\",");
            sb.Append("\"message\":\"" + EscapeJson(data.Message ?? "") + "\",");
            sb.Append("\"scenario\":\"" + EscapeJson(data.Scenario ?? "") + "\",");
            sb.Append("\"timestamp\":\"" + data.Timestamp.ToString("yyyy-MM-dd HH:mm:ss") + "\",");

            if (data.Word != null)
            {
                sb.Append("\"word\":{");
                sb.Append("\"headWord\":\"" + EscapeJson(data.Word.HeadWord ?? "") + "\",");
                sb.Append("\"phonetic\":\"" + EscapeJson(data.Word.Phonetic ?? "") + "\",");
                sb.Append("\"pos\":\"" + EscapeJson(data.Word.Pos ?? "") + "\",");
                sb.Append("\"tranCN\":\"" + EscapeJson(data.Word.TranCN ?? "") + "\",");
                sb.Append("\"sentence\":\"" + EscapeJson(data.Word.Sentence ?? "") + "\",");
                sb.Append("\"sentenceCN\":\"" + EscapeJson(data.Word.SentenceCN ?? "") + "\",");
                sb.Append("\"phrase\":\"" + EscapeJson(data.Word.Phrase ?? "") + "\",");
                sb.Append("\"phraseCN\":\"" + EscapeJson(data.Word.PhraseCN ?? "") + "\",");
                sb.Append("\"isSM2\":" + (data.Word.IsSM2 ? "true" : "false"));
                sb.Append("}");
            }
            else
            {
                sb.Append("\"word\":null");
            }

            sb.Append("}");
            return sb.ToString();
        }

        private static string EscapeJson(string s)
        {
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t");
        }

        private static string ParseActionFromJson(string json)
        {
            int actionIndex = json.IndexOf("\"action\"");
            if (actionIndex < 0) return "";

            int colonIndex = json.IndexOf(":", actionIndex);
            if (colonIndex < 0) return "";

            int startQuote = json.IndexOf("\"", colonIndex);
            if (startQuote < 0) return "";

            int endQuote = json.IndexOf("\"", startQuote + 1);
            if (endQuote < 0) return "";

            return json.Substring(startQuote + 1, endQuote - startQuote - 1);
        }

        #endregion

        #region HTML Page

        private static string GetHtmlPage()
        {
            return @"
<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>ToastFish - Contextual Word Learning</title>
    <style>
        * { margin: 0; padding: 0; box-sizing: border-box; }
        body {
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            min-height: 100vh;
            display: flex;
            justify-content: center;
            align-items: center;
            padding: 20px;
        }
        .container {
            background: white;
            border-radius: 20px;
            box-shadow: 0 20px 60px rgba(0, 0, 0, 0.3);
            max-width: 600px;
            width: 100%;
            overflow: hidden;
        }
        .header {
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            padding: 25px;
            text-align: center;
        }
        .header h1 { font-size: 28px; margin-bottom: 5px; }
        .header .scenario {
            font-size: 14px;
            opacity: 0.9;
            background: rgba(255, 255, 255, 0.2);
            display: inline-block;
            padding: 5px 15px;
            border-radius: 20px;
            margin-top: 10px;
        }
        .content { padding: 30px; }
        .word-card {
            background: linear-gradient(135deg, #f5f7fa 0%, #c3cfe2 100%);
            border-radius: 15px;
            padding: 25px;
            text-align: center;
            margin-bottom: 25px;
        }
        .word-card .word {
            font-size: 42px;
            font-weight: bold;
            color: #667eea;
            margin-bottom: 10px;
        }
        .word-card .pos {
            display: inline-block;
            background: #667eea;
            color: white;
            padding: 3px 12px;
            border-radius: 15px;
            font-size: 14px;
            margin-bottom: 10px;
        }
        .word-card .meaning {
            font-size: 20px;
            color: #333;
            line-height: 1.6;
        }
        .example {
            background: #fff;
            border-left: 4px solid #667eea;
            padding: 15px;
            margin-top: 15px;
            text-align: left;
            border-radius: 0 10px 10px 0;
        }
        .example .en { color: #667eea; font-size: 15px; margin-bottom: 5px; }
        .example .cn { color: #666; font-size: 14px; }
        .buttons { display: flex; gap: 10px; flex-wrap: wrap; }
        .btn {
            flex: 1;
            min-width: 100px;
            padding: 15px;
            border: none;
            border-radius: 10px;
            font-size: 16px;
            cursor: pointer;
            transition: all 0.3s ease;
            font-weight: bold;
        }
        .btn:hover { transform: translateY(-2px); box-shadow: 0 5px 15px rgba(0, 0, 0, 0.2); }
        .btn-remember {
            background: linear-gradient(135deg, #11998e 0%, #38ef7d 100%);
            color: white;
        }
        .btn-skip {
            background: linear-gradient(135deg, #eb3349 0%, #f45c43 100%);
            color: white;
        }
        .btn-voice {
            background: linear-gradient(135deg, #4facfe 0%, #00f2fe 100%);
            color: white;
        }
        .message-box {
            background: #e8f4fd;
            border: 1px solid #b3d9ff;
            border-radius: 10px;
            padding: 20px;
            text-align: center;
            color: #2c5aa0;
            font-size: 18px;
        }
        .waiting {
            text-align: center;
            padding: 50px 20px;
            color: #999;
        }
        .waiting .icon { font-size: 60px; margin-bottom: 20px; }
        .footer {
            background: #f8f9fa;
            padding: 15px;
            text-align: center;
            color: #999;
            font-size: 12px;
        }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>Fish Toast</h1>
            <div class=""scenario"" id=""scenario"">Contextual Learning</div>
        </div>
        <div class=""content"">
            <div id=""main-content"">
                <div class=""waiting"">
                    <div class=""icon"">📚</div>
                    <p>Waiting for words...</p>
                    <p style=""margin-top: 10px; font-size: 14px;"">Learning will start automatically</p>
                </div>
            </div>
        </div>
        <div class=""footer"">ToastFish Contextual Word Learning</div>
    </div>

    <script>
        var currentData = null;
        var isPolling = false;
        
        function pollUpdates() {
            if (isPolling) return;
            isPolling = true;
            
            var xhr = new XMLHttpRequest();
            xhr.open('GET', '/api/poll', true);
            xhr.onreadystatechange = function() {
                if (xhr.readyState === 4) {
                    isPolling = false;
                    if (xhr.status === 200) {
                    var data = JSON.parse(xhr.responseText);
                    if (!data.timeout) {
                        updateDisplay(data);
                    }
                    pollUpdates();
                } else {
                    setTimeout(pollUpdates, 1000);
                }
            }
        };
        xhr.send();
    }
    
    function sendAction(action) {
        var xhr = new XMLHttpRequest();
        xhr.open('POST', '/api/action', true);
        xhr.setRequestHeader('Content-Type', 'application/json');
        xhr.send(JSON.stringify({ action: action }));
    }
    
    function updateDisplay(data) {
        currentData = data;
        var mainContent = document.getElementById('main-content');
        var scenarioDiv = document.getElementById('scenario');
        
        if (data.scenario) {
            scenarioDiv.textContent = data.scenario;
        }
        
        if (data.type === 'message') {
            mainContent.innerHTML = '<div class=""message-box"">' + data.message.replace(/\n/g, '<br>') + '</div>';
        } else if (data.type === 'word' && data.word) {
            var word = data.word;
            var html = '<div class=""word-card""><div class=""word"">' + word.headWord + '</div>';
            if (word.pos) html += '<div class=""pos"">' + word.pos + '</div>';
            html += '<div class=""meaning"">' + (word.tranCN || '') + '</div>';
            
            if (word.sentence) {
                html += '<div class=""example""><div class=""en"">' + word.sentence + '</div><div class=""cn"">' + (word.sentenceCN || '') + '</div></div>';
            }
            
            html += '</div><div class=""buttons""><button class=""btn btn-remember"" onclick=""handleAction('succeed')"">✅ Got it!</button><button class=""btn btn-skip"" onclick=""handleAction('fail')"">⏭ Skip</button><button class=""btn btn-voice"" onclick=""handleAction('voice')"">🔊 Voice</button></div>';
            
            mainContent.innerHTML = html;
        }
    }
    
    function handleAction(action) {
        sendAction(action);
    }
    
    function init() {
        var xhr = new XMLHttpRequest();
        xhr.open('GET', '/api/current', true);
        xhr.onreadystatechange = function() {
            if (xhr.readyState === 4 && xhr.status === 200) {
                var data = JSON.parse(xhr.responseText);
                if (data.type) {
                    updateDisplay(data);
                }
            }
        };
        xhr.send();
        
        pollUpdates();
    }
    
    init();
    </script>
</body>
</html>
";
        }

        #endregion

        #region Word Push

        private static void PushContextualWords(ContextInfo context)
        {
            string message = "Contextual Learning Started!\nCurrent Scenario: " + context.ScenarioName;
            PushMessage(message, context.ScenarioName);
            Thread.Sleep(2000);

            Console.WriteLine("Loading words for scenario: " + context.ScenarioName);

            List<SampleWord> words = GetWordsForScenario(context.Scenario);

            if (words.Count == 0)
            {
                PushMessage("No words found for this scenario.", context.ScenarioName);
                return;
            }

            Console.WriteLine("Loaded " + words.Count + " words");
            Console.WriteLine();

            PushWords(words, context);
        }

        private static void PushWords(List<SampleWord> words, ContextInfo context)
        {
            List<SampleWord> copyList = new List<SampleWord>(words);
            SampleWord currentWord = null;
            int currentStatus = 2;
            int totalCount = words.Count;
            int currentIndex = 0;

            while (copyList.Count > 0)
            {
                if (currentStatus != 3)
                {
                    currentWord = copyList[0];
                    currentIndex++;
                }

                Console.WriteLine("[" + currentIndex + "/" + totalCount + "] " + currentWord.HeadWord + " - " + currentWord.TranCN);

                PushOneWord(currentWord, context.ScenarioName);

                currentStatus = 2;
                while (currentStatus == 2)
                {
                    _wordReceived.Reset();
                    _wordReceived.WaitOne();

                    string action = _lastAction;

                    if (action == "succeed")
                    {
                        currentStatus = 1;
                        Console.WriteLine("  ✓ Remembered!");
                    }
                    else if (action == "fail")
                    {
                        currentStatus = 0;
                        Console.WriteLine("  ⏭ Skipped");
                    }
                    else if (action == "voice")
                    {
                        currentStatus = 3;
                        Console.WriteLine("  🔊 Voice");
                    }
                    else
                    {
                        currentStatus = 1;
                    }
                }

                if (currentStatus == 1)
                {
                    copyList.RemoveAt(0);
                }
                else if (currentStatus == 0)
                {
                    if (copyList.Count == 2)
                    {
                        SampleWord temp = copyList[0];
                        copyList.RemoveAt(0);
                        copyList.Add(temp);
                    }
                    else if (copyList.Count >= 3)
                    {
                        SampleWord temp = copyList[0];
                        copyList.RemoveAt(0);
                        Random rnd = new Random();
                        int index = rnd.Next(copyList.Count - 1);
                        copyList.Insert(index + 1, temp);
                    }
                    currentIndex--;
                }
            }

            PushMessage("Learning Complete! Congratulations!", context.ScenarioName);
            Console.WriteLine("\nLearning completed!");
        }

        private static void PushOneWord(SampleWord word, string scenario)
        {
            WordDisplayData displayData = new WordDisplayData();
            displayData.HeadWord = word.HeadWord;
            displayData.Phonetic = "";
            displayData.Pos = word.Pos;
            displayData.TranCN = word.TranCN;
            displayData.Sentence = word.Sentence;
            displayData.SentenceCN = "";
            displayData.Phrase = "";
            displayData.PhraseCN = "";
            displayData.IsSM2 = false;

            lock (_dataLock)
            {
                _currentWordData.Word = displayData;
                _currentWordData.Type = "word";
                _currentWordData.Scenario = scenario;
                _currentWordData.Version++;
                _currentWordData.Timestamp = DateTime.Now;
            }
        }

        private static void PushMessage(string message, string scenario)
        {
            Console.WriteLine("Message: " + message);
            lock (_dataLock)
            {
                _currentWordData.Message = message;
                _currentWordData.Scenario = scenario;
                _currentWordData.Type = "message";
                _currentWordData.Version++;
                _currentWordData.Timestamp = DateTime.Now;
            }
        }

        #endregion
    }

    #region Data Classes

    enum ScenarioType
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

    class ContextInfo
    {
        public DateTime CurrentTime { get; set; }
        public string WindowTitle { get; set; }
        public string ProcessName { get; set; }
        public ScenarioType Scenario { get; set; }
        public string ScenarioName { get; set; }
    }

    class SampleWord
    {
        public string HeadWord { get; set; }
        public string TranCN { get; set; }
        public string Pos { get; set; }
        public string Phrase { get; set; }
        public string Sentence { get; set; }

        public SampleWord(string headWord, string tranCN, string pos, string phrase, string sentence)
        {
            HeadWord = headWord;
            TranCN = tranCN;
            Pos = pos;
            Phrase = phrase;
            Sentence = sentence;
        }
    }

    class WordPushData
    {
        public int Version { get; set; }
        public string Type { get; set; }
        public WordDisplayData Word { get; set; }
        public string Message { get; set; }
        public string Scenario { get; set; }
        public DateTime Timestamp { get; set; }
    }

    class WordDisplayData
    {
        public string HeadWord { get; set; }
        public string Phonetic { get; set; }
        public string Pos { get; set; }
        public string TranCN { get; set; }
        public string Sentence { get; set; }
        public string SentenceCN { get; set; }
        public string Phrase { get; set; }
        public string PhraseCN { get; set; }
        public bool IsSM2 { get; set; }
    }

    #endregion
}
