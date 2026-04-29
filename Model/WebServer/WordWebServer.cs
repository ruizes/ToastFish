using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace ToastFish.Model.WebServer
{
    public class WordWebServer : IDisposable
    {
        private HttpListener _listener;
        private Thread _listenerThread;
        private bool _isRunning;
        private string _baseUrl;
        private WordPushData _currentWordData;
        private object _dataLock = new object();
        private List<PushMessage> _messageHistory;
        private Action<string> _onButtonClick;

        public string BaseUrl => _baseUrl;
        public bool IsRunning => _isRunning;

        public WordWebServer(int port = 8765)
        {
            _baseUrl = $"http://localhost:{port}/";
            _currentWordData = new WordPushData();
            _messageHistory = new List<PushMessage>();
        }

        public void SetOnButtonClick(Action<string> callback)
        {
            _onButtonClick = callback;
        }

        public void Start()
        {
            if (_isRunning) return;

            try
            {
                _listener = new HttpListener();
                _listener.Prefixes.Add(_baseUrl);
                _listener.Start();
                _isRunning = true;

                _listenerThread = new Thread(Listen);
                _listenerThread.IsBackground = true;
                _listenerThread.Start();

                Console.WriteLine($"Web server started at {_baseUrl}");
            }
            catch (HttpListenerException ex)
            {
                Console.WriteLine($"Failed to start web server: {ex.Message}");
                throw;
            }
        }

        public void Stop()
        {
            _isRunning = false;
            _listener?.Stop();
            _listener?.Close();
            _listenerThread?.Join(1000);
        }

        private void Listen()
        {
            while (_isRunning)
            {
                try
                {
                    var context = _listener.GetContext();
                    Task.Run(() => ProcessRequest(context));
                }
                catch (HttpListenerException)
                {
                    if (!_isRunning) break;
                    throw;
                }
            }
        }

        private void ProcessRequest(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;

            string path = request.Url.AbsolutePath;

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
            else if (path == "/api/history")
            {
                ServeHistory(response);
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

        private void ServeHtmlPage(HttpListenerResponse response)
        {
            string html = GetHtmlPage();
            byte[] buffer = Encoding.UTF8.GetBytes(html);
            response.ContentType = "text/html; charset=utf-8";
            response.ContentLength64 = buffer.Length;
            response.OutputStream.Write(buffer, 0, buffer.Length);
            response.Close();
        }

        private void ServeCurrentWord(HttpListenerResponse response)
        {
            lock (_dataLock)
            {
                string json = JsonConvert.SerializeObject(_currentWordData);
                byte[] buffer = Encoding.UTF8.GetBytes(json);
                response.ContentType = "application/json; charset=utf-8";
                response.ContentLength64 = buffer.Length;
                response.OutputStream.Write(buffer, 0, buffer.Length);
                response.Close();
            }
        }

        private void ServeAction(HttpListenerRequest request, HttpListenerResponse response)
        {
            using (var reader = new StreamReader(request.InputStream, request.ContentEncoding))
            {
                string body = reader.ReadToEnd();
                var actionData = JsonConvert.DeserializeObject<ActionData>(body);
                
                _onButtonClick?.Invoke(actionData.Action);
                
                string json = JsonConvert.SerializeObject(new { success = true });
                byte[] buffer = Encoding.UTF8.GetBytes(json);
                response.ContentType = "application/json; charset=utf-8";
                response.ContentLength64 = buffer.Length;
                response.OutputStream.Write(buffer, 0, buffer.Length);
                response.Close();
            }
        }

        private void ServeHistory(HttpListenerResponse response)
        {
            lock (_dataLock)
            {
                string json = JsonConvert.SerializeObject(_messageHistory);
                byte[] buffer = Encoding.UTF8.GetBytes(json);
                response.ContentType = "application/json; charset=utf-8";
                response.ContentLength64 = buffer.Length;
                response.OutputStream.Write(buffer, 0, buffer.Length);
                response.Close();
            }
        }

        private void ServePoll(HttpListenerResponse response)
        {
            int timeout = 30000;
            int waitTime = 0;
            int checkInterval = 500;

            WordPushData initialData;
            lock (_dataLock)
            {
                initialData = new WordPushData
                {
                    Version = _currentWordData.Version
                };
            }

            while (waitTime < timeout)
            {
                lock (_dataLock)
                {
                    if (_currentWordData.Version != initialData.Version)
                    {
                        string json = JsonConvert.SerializeObject(_currentWordData);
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

            string timeoutJson = JsonConvert.SerializeObject(new { timeout = true });
            byte[] timeoutBuffer = Encoding.UTF8.GetBytes(timeoutJson);
            response.ContentType = "application/json; charset=utf-8";
            response.ContentLength64 = timeoutBuffer.Length;
            response.OutputStream.Write(timeoutBuffer, 0, timeoutBuffer.Length);
            response.Close();
        }

        public void PushWord(WordDisplayData word)
        {
            lock (_dataLock)
            {
                _currentWordData.Word = word;
                _currentWordData.Type = "word";
                _currentWordData.Version++;
                _currentWordData.Timestamp = DateTime.Now;

                _messageHistory.Add(new PushMessage
                {
                    Type = "word",
                    Content = word.HeadWord,
                    Timestamp = DateTime.Now
                });
            }
        }

        public void PushMessage(string message, string scenario = "")
        {
            lock (_dataLock)
            {
                _currentWordData.Message = message;
                _currentWordData.Scenario = scenario;
                _currentWordData.Type = "message";
                _currentWordData.Version++;
                _currentWordData.Timestamp = DateTime.Now;

                _messageHistory.Add(new PushMessage
                {
                    Type = "message",
                    Content = message,
                    Timestamp = DateTime.Now
                });
            }
        }

        public void Clear()
        {
            lock (_dataLock)
            {
                _currentWordData = new WordPushData
                {
                    Version = _currentWordData.Version + 1
                };
            }
        }

        private string GetHtmlPage()
        {
            return @"
<!DOCTYPE html>
<html lang=""zh-CN"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>ToastFish - 情景化单词学习</title>
    <style>
        * {
            margin: 0;
            padding: 0;
            box-sizing: border-box;
        }
        
        body {
            font-family: 'Microsoft YaHei', 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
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
        
        .header h1 {
            font-size: 28px;
            margin-bottom: 5px;
        }
        
        .header .scenario {
            font-size: 14px;
            opacity: 0.9;
            background: rgba(255, 255, 255, 0.2);
            display: inline-block;
            padding: 5px 15px;
            border-radius: 20px;
            margin-top: 10px;
        }
        
        .content {
            padding: 30px;
        }
        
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
        
        .word-card .phonetic {
            font-size: 18px;
            color: #666;
            margin-bottom: 15px;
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
        
        .example .en {
            color: #667eea;
            font-size: 15px;
            margin-bottom: 5px;
        }
        
        .example .cn {
            color: #666;
            font-size: 14px;
        }
        
        .buttons {
            display: flex;
            gap: 10px;
            flex-wrap: wrap;
        }
        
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
        
        .btn:hover {
            transform: translateY(-2px);
            box-shadow: 0 5px 15px rgba(0, 0, 0, 0.2);
        }
        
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
        
        .btn-hard {
            background: linear-gradient(135deg, #fa709a 0%, #fee140 100%);
            color: white;
        }
        
        .btn-good {
            background: linear-gradient(135deg, #a8edea 0%, #fed6e3 100%);
            color: #333;
        }
        
        .btn-easy {
            background: linear-gradient(135deg, #d299c2 0%, #fef9d7 100%);
            color: #333;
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
        
        .waiting .icon {
            font-size: 60px;
            margin-bottom: 20px;
        }
        
        .footer {
            background: #f8f9fa;
            padding: 15px;
            text-align: center;
            color: #999;
            font-size: 12px;
        }
        
        .progress-bar {
            height: 4px;
            background: #eee;
            margin-top: 20px;
            border-radius: 2px;
            overflow: hidden;
        }
        
        .progress-bar .fill {
            height: 100%;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            transition: width 0.3s ease;
        }
        
        @keyframes fadeIn {
            from { opacity: 0; transform: translateY(20px); }
            to { opacity: 1; transform: translateY(0); }
        }
        
        .fade-in {
            animation: fadeIn 0.5s ease;
        }
        
        .review-buttons {
            display: grid;
            grid-template-columns: repeat(2, 1fr);
            gap: 10px;
        }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>🐟 ToastFish</h1>
            <div class=""scenario"" id=""scenario"">情景化单词学习</div>
        </div>
        
        <div class=""content"">
            <div id=""main-content"">
                <div class=""waiting"">
                    <div class=""icon"">📚</div>
                    <p>等待单词推送...</p>
                    <p style=""margin-top: 10px; font-size: 14px;"">请在托盘菜单中点击""情景化学习""开始</p>
                </div>
            </div>
        </div>
        
        <div class=""footer"">
            ToastFish 情景化单词学习 | 页面将自动更新
        </div>
    </div>

    <script>
        let currentData = null;
        let isPolling = false;
        
        async function pollUpdates() {
            if (isPolling) return;
            isPolling = true;
            
            try {
                const response = await fetch('/api/poll');
                const data = await response.json();
                
                if (!data.timeout) {
                    updateDisplay(data);
                }
                
                isPolling = false;
                pollUpdates();
            } catch (error) {
                console.error('Poll error:', error);
                isPolling = false;
                setTimeout(pollUpdates, 1000);
            }
        }
        
        async function sendAction(action) {
            try {
                const response = await fetch('/api/action', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json'
                    },
                    body: JSON.stringify({ action: action })
                });
                return await response.json();
            } catch (error) {
                console.error('Action error:', error);
            }
        }
        
        function updateDisplay(data) {
            currentData = data;
            const mainContent = document.getElementById('main-content');
            const scenarioDiv = document.getElementById('scenario');
            
            if (data.scenario) {
                scenarioDiv.textContent = data.scenario;
            }
            
            if (data.type === 'message') {
                mainContent.innerHTML = `
                    <div class=""message-box fade-in"">
                        ${data.message}
                    </div>
                `;
            } else if (data.type === 'word' && data.word) {
                const word = data.word;
                let buttonsHtml = '';
                let exampleHtml = '';
                
                if (word.sentence) {
                    exampleHtml = `
                        <div class=""example"">
                            <div class=""en"">${word.sentence}</div>
                            <div class=""cn"">${word.sentenceCN || ''}</div>
                        </div>
                    `;
                } else if (word.phrase) {
                    exampleHtml = `
                        <div class=""example"">
                            <div class=""en"">${word.phrase}</div>
                            <div class=""cn"">${word.phraseCN || ''}</div>
                        </div>
                    `;
                }
                
                if (word.isSM2) {
                    buttonsHtml = `
                        <div class=""review-buttons"">
                            <button class=""btn btn-remember"" onclick=""handleAction('again')"">
                                👎 没有印象
                            </button>
                            <button class=""btn btn-hard"" onclick=""handleAction('hard')"">
                                😓 记忆模糊
                            </button>
                            <button class=""btn btn-good"" onclick=""handleAction('good')"">
                                😊 暂时记住
                            </button>
                            <button class=""btn btn-easy"" onclick=""handleAction('easy')"">
                                👍 已经牢记
                            </button>
                        </div>
                        <div class=""buttons"" style=""margin-top: 10px;"">
                            <button class=""btn btn-voice"" onclick=""handleAction('voice')"">
                                🔊 发音
                            </button>
                        </div>
                    `;
                } else {
                    buttonsHtml = `
                        <div class=""buttons"">
                            <button class=""btn btn-remember"" onclick=""handleAction('succeed')"">
                                ✅ 记住了！
                            </button>
                            <button class=""btn btn-skip"" onclick=""handleAction('fail')"">
                                ⏭️ 暂时跳过
                            </button>
                            <button class=""btn btn-voice"" onclick=""handleAction('voice')"">
                                🔊 发音
                            </button>
                        </div>
                    `;
                }
                
                mainContent.innerHTML = `
                    <div class=""word-card fade-in"">
                        <div class=""word"">${word.headWord}</div>
                        <div class=""phonetic"">${word.phonetic || ''}</div>
                        ${word.pos ? `<div class=""pos"">${word.pos}</div>` : ''}
                        <div class=""meaning"">${word.tranCN || ''}</div>
                        ${exampleHtml}
                    </div>
                    ${buttonsHtml}
                `;
            }
        }
        
        async function handleAction(action) {
            await sendAction(action);
        }
        
        async function init() {
            try {
                const response = await fetch('/api/current');
                const data = await response.json();
                if (data.type) {
                    updateDisplay(data);
                }
            } catch (error) {
                console.error('Init error:', error);
            }
            
            pollUpdates();
        }
        
        init();
    </script>
</body>
</html>
";
        }

        public void Dispose()
        {
            Stop();
        }
    }

    public class WordPushData
    {
        public int Version { get; set; } = 0;
        public string Type { get; set; } = "";
        public WordDisplayData Word { get; set; }
        public string Message { get; set; } = "";
        public string Scenario { get; set; } = "";
        public DateTime Timestamp { get; set; }
    }

    public class WordDisplayData
    {
        public string HeadWord { get; set; } = "";
        public string Phonetic { get; set; } = "";
        public string Pos { get; set; } = "";
        public string TranCN { get; set; } = "";
        public string Sentence { get; set; } = "";
        public string SentenceCN { get; set; } = "";
        public string Phrase { get; set; } = "";
        public string PhraseCN { get; set; } = "";
        public bool IsSM2 { get; set; } = false;
    }

    public class PushMessage
    {
        public string Type { get; set; } = "";
        public string Content { get; set; } = "";
        public DateTime Timestamp { get; set; }
    }

    public class ActionData
    {
        public string Action { get; set; } = "";
    }
}
