using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using System.Threading;
using System.Threading.Tasks;
using ToastFish.Model.ContextDetection;
using ToastFish.Model.SqliteControl;
using System.Speech.Synthesis;
using ToastFish.Model.Download;
using System.Diagnostics;
using ToastFish.Model.WebServer;

namespace ToastFish.Model.PushControl
{
    class ContextualPushWords
    {
        private ContextDetector _contextDetector;
        private ContextWordMapper _wordMapper;
        private PushWords _pushWords;
        private Random _random;
        private WordWebServer _webServer;
        private TaskCompletionSource<string> _actionTcs;
        private bool _isWaiting;

        public static WordWebServer GlobalWebServer { get; private set; }

        public ContextualPushWords()
        {
            _contextDetector = new ContextDetector();
            _wordMapper = new ContextWordMapper();
            _pushWords = new PushWords();
            _random = new Random();
            EnsureWebServerRunning();
        }

        private void EnsureWebServerRunning()
        {
            if (GlobalWebServer == null || !GlobalWebServer.IsRunning)
            {
                GlobalWebServer = new WordWebServer(8765);
                GlobalWebServer.SetOnButtonClick(OnButtonClick);
                GlobalWebServer.Start();
                Debug.WriteLine($"Web server started at: {GlobalWebServer.BaseUrl}");
            }
            _webServer = GlobalWebServer;
        }

        private void OnButtonClick(string action)
        {
            if (_isWaiting && _actionTcs != null)
            {
                _actionTcs.TrySetResult(action);
            }
        }

        public void StartContextualLearning(object wordType)
        {
            WordType words = (WordType)wordType;
            int wordCount = words.Number > 0 ? words.Number : 10;

            ContextInfo context = _contextDetector.GetCurrentContext();
            ScenarioWordConfig config = _wordMapper.GetScenarioConfig(context.Scenario);

            PushMessage($"【情景化学习】{config.Description}\n当前情景：{config.Name}", config.Name);
            Thread.Sleep(2000);

            Select query = new Select();
            List<Word> allWords = GetWordsFromRelatedTables(config, query);

            if (allWords.Count == 0)
            {
                PushMessage("词库中没有找到单词，请先选择词库。", config.Name);
                return;
            }

            List<Word> contextualWords = _wordMapper.FilterWordsByScenario(allWords, context.Scenario, wordCount);

            if (contextualWords.Count == 0)
            {
                PushMessage("没有找到匹配的情景词汇，将使用通用词汇。", config.Name);
                contextualWords = GetRandomWords(allWords, wordCount);
            }

            PushContextualWords(contextualWords, config, context);
        }

        private List<Word> GetWordsFromRelatedTables(ScenarioWordConfig config, Select query)
        {
            List<Word> allWords = new List<Word>();
            HashSet<int> addedWordRanks = new HashSet<int>();

            string originalTableName = Select.TABLE_NAME;

            foreach (var tableName in config.RelatedTables)
            {
                try
                {
                    Select.TABLE_NAME = tableName;
                    query.SelectWordList();
                    
                    foreach (var word in query.AllWordList)
                    {
                        if (addedWordRanks.Add(word.wordRank))
                        {
                            allWords.Add(word);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error loading table {tableName}: {ex.Message}");
                }
            }

            Select.TABLE_NAME = originalTableName;

            return allWords;
        }

        private List<Word> GetRandomWords(List<Word> words, int count)
        {
            if (words.Count <= count)
            {
                return new List<Word>(words);
            }

            List<Word> result = new List<Word>();
            HashSet<int> indices = new HashSet<int>();

            while (indices.Count < count)
            {
                int index = _random.Next(words.Count);
                if (indices.Add(index))
                {
                    result.Add(words[index]);
                }
            }

            return result;
        }

        private void PushContextualWords(List<Word> words, ScenarioWordConfig config, ContextInfo context)
        {
            List<Word> copyList = Clone<Word>(words);
            Word currentWord = new Word();
            int currentStatus = 2;

            Debug.WriteLine($"开始情景化学习 @{DateTime.Now} - 情景: {config.Name}");

            while (copyList.Count != 0)
            {
                if (currentStatus != 3)
                    currentWord = copyList[0];
                
                PushOneContextualWord(currentWord, config, context);

                currentStatus = 2;
                while (currentStatus == 2)
                {
                    string action = WaitForAction();

                    if (action == "succeed")
                    {
                        currentStatus = 1;
                    }
                    else if (action == "fail")
                    {
                        currentStatus = 0;
                    }
                    else if (action == "voice")
                    {
                        currentStatus = 3;
                        PlayWordPronunciation(currentWord);
                    }
                    else if (action == "again")
                    {
                        currentStatus = 0;
                    }
                    else if (action == "hard")
                    {
                        currentStatus = 1;
                    }
                    else if (action == "good")
                    {
                        currentStatus = 1;
                    }
                    else if (action == "easy")
                    {
                        currentStatus = 1;
                    }
                }

                if (currentStatus == 1)
                {
                    copyList.Remove(currentWord);
                }
                else if (currentStatus == 0)
                {
                    if (copyList.Count == 2)
                    {
                        copyList.Remove(currentWord);
                        copyList.Add(currentWord);
                    }
                    else if (copyList.Count >= 3)
                    {
                        copyList.Remove(currentWord);
                        int index = _random.Next(copyList.Count - 1);
                        copyList.Insert(index + 1, currentWord);
                    }
                }
            }

            PushMessage("情景化学习结束！恭喜！", config.Name);
        }

        private string WaitForAction()
        {
            _actionTcs = new TaskCompletionSource<string>();
            _isWaiting = true;

            try
            {
                var task = _actionTcs.Task;
                task.Wait();
                return task.Result;
            }
            finally
            {
                _isWaiting = false;
                _actionTcs = null;
            }
        }

        private void PushOneContextualWord(Word currentWord, ScenarioWordConfig config, ContextInfo context)
        {
            string phoneme;
            switch (Select.ENG_TYPE)
            {
                case 1:
                    phoneme = currentWord.usPhone ?? "";
                    break;
                default:
                    phoneme = currentWord.ukPhone ?? "";
                    break;
            }

            var wordData = new WordDisplayData
            {
                HeadWord = currentWord.headWord,
                Phonetic = phoneme,
                Pos = currentWord.pos,
                TranCN = currentWord.tranCN,
                Sentence = currentWord.sentence,
                SentenceCN = currentWord.sentenceCN,
                Phrase = currentWord.phrase,
                PhraseCN = currentWord.phraseCN
            };

            _webServer.PushWord(wordData);
            _webServer.PushMessage("", config.Name);
        }

        private void PlayWordPronunciation(Word currentWord)
        {
            string word_pron, word_save_name;
            switch (Select.ENG_TYPE)
            {
                case 1:
                    word_save_name = currentWord.headWord + "_us";
                    word_pron = currentWord.headWord + "&type=1";
                    break;
                default:
                    word_save_name = currentWord.headWord + "_uk";
                    word_pron = currentWord.headWord + "&type=2";
                    break;
            }

            List<string> words = new List<string>();
            words.Add(word_save_name);
            words.Add(word_pron);

            bool ret = DownloadMp3.PlayMp3(words);
            if (ret == false)
            {
                SpeechSynthesizer synth = new SpeechSynthesizer();
                synth.SpeakAsync(currentWord.headWord);
            }
        }

        private void PushMessage(string message, string scenario = "")
        {
            _webServer.PushMessage(message, scenario);
        }

        public void ShowCurrentContext()
        {
            ContextInfo context = _contextDetector.GetCurrentContext();
            ScenarioWordConfig config = _wordMapper.GetScenarioConfig(context.Scenario);

            string message = $"当前情景：{config.Name}\n" +
                           $"检测到的进程：{context.ProcessName}\n" +
                           $"窗口标题：{context.WindowTitle}\n" +
                           $"当前时间：{context.CurrentTime:HH:mm:ss}\n\n" +
                           $"{config.Description}\n\n" +
                           $"请打开浏览器访问：{_webServer.BaseUrl}";

            PushMessage(message, config.Name);
            _pushWords.PushMessage(message);
        }

        public List<Word> GetContextualWords(int count = 10)
        {
            ContextInfo context = _contextDetector.GetCurrentContext();
            ScenarioWordConfig config = _wordMapper.GetScenarioConfig(context.Scenario);

            Select query = new Select();
            List<Word> allWords = GetWordsFromRelatedTables(config, query);

            if (allWords.Count == 0)
            {
                return new List<Word>();
            }

            return _wordMapper.FilterWordsByScenario(allWords, context.Scenario, count);
        }

        private List<T> Clone<T>(List<T> realObject)
        {
            using (Stream objStream = new MemoryStream())
            {
                IFormatter formatter = new BinaryFormatter();
                formatter.Serialize(objStream, realObject);
                objStream.Seek(0, SeekOrigin.Begin);
                return (List<T>)formatter.Deserialize(objStream);
            }
        }

        public static void StopWebServer()
        {
            GlobalWebServer?.Stop();
            GlobalWebServer = null;
        }
    }
}
