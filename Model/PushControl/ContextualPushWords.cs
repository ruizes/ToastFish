using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Toolkit.Uwp.Notifications;
using ToastFish.Model.ContextDetection;
using ToastFish.Model.SqliteControl;
using System.Speech.Synthesis;
using ToastFish.Model.Download;
using System.Diagnostics;
using System.Reactive.Subjects;

namespace ToastFish.Model.PushControl
{
    class ContextualPushWords
    {
        private ContextDetector _contextDetector;
        private ContextWordMapper _wordMapper;
        private PushWords _pushWords;
        private Random _random;

        public ContextualPushWords()
        {
            _contextDetector = new ContextDetector();
            _wordMapper = new ContextWordMapper();
            _pushWords = new PushWords();
            _random = new Random();
        }

        public void StartContextualLearning(object wordType)
        {
            WordType words = (WordType)wordType;
            int wordCount = words.Number > 0 ? words.Number : 10;

            ContextInfo context = _contextDetector.GetCurrentContext();
            ScenarioWordConfig config = _wordMapper.GetScenarioConfig(context.Scenario);

            _pushWords.PushMessage($"【情景化学习】{config.Description}\n当前情景：{config.Name}");
            Thread.Sleep(2000);

            Select query = new Select();
            List<Word> allWords = GetWordsFromRelatedTables(config, query);

            if (allWords.Count == 0)
            {
                _pushWords.PushMessage("词库中没有找到单词，请先选择词库。");
                return;
            }

            List<Word> contextualWords = _wordMapper.FilterWordsByScenario(allWords, context.Scenario, wordCount);

            if (contextualWords.Count == 0)
            {
                _pushWords.PushMessage("没有找到匹配的情景词汇，将使用通用词汇。");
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

            Debug.WriteLine($"开始情景化学习 @{DateTime.Now} - 情景: {config.Name}");

            while (copyList.Count != 0)
            {
                if (_pushWords.WORD_CURRENT_STATUS != 3)
                    currentWord = copyList[0];
                
                PushOneContextualWord(currentWord, config, context);

                _pushWords.WORD_CURRENT_STATUS = 2;
                while (_pushWords.WORD_CURRENT_STATUS == 2)
                {
                    int result = -1;
                    try
                    {
                        var task = _pushWords.ProcessToastNotificationRecitation();
                        result = task.Result;
                    }
                    catch (Exception e)
                    {
                        Debug.WriteLine(e.Message);
                        return;
                    }

                    if (result == 0)
                    {
                        _pushWords.WORD_CURRENT_STATUS = 1;
                    }
                    else if (result == 1)
                    {
                        _pushWords.WORD_CURRENT_STATUS = 0;
                    }
                    else if (result == 2)
                    {
                        _pushWords.WORD_CURRENT_STATUS = 3;
                        PlayWordPronunciation(currentWord);
                    }
                }

                if (_pushWords.WORD_CURRENT_STATUS == 1)
                {
                    copyList.Remove(currentWord);
                }
                else if (_pushWords.WORD_CURRENT_STATUS == 0)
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

            _pushWords.PushMessage("情景化学习结束！恭喜！");
        }

        private void PushOneContextualWord(Word currentWord, ScenarioWordConfig config, ContextInfo context)
        {
            ToastNotificationManagerCompat.History.Clear();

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

            string wordPhonePosTran = currentWord.headWord + "  (" + phoneme + ")\n" + currentWord.pos + ". " + currentWord.tranCN;
            
            string sentenceTran = "";
            if (currentWord.sentence != null && currentWord.sentence.Length < 50)
            {
                sentenceTran = currentWord.sentence + '\n' + currentWord.sentenceCN;
            }
            else if (currentWord.phrase != null)
            {
                sentenceTran = currentWord.phrase + '\n' + currentWord.phraseCN;
            }

            string scenarioInfo = $"【情景学习】{config.Name}";

            new ToastContentBuilder()
                .AddText(scenarioInfo)
                .AddText(wordPhonePosTran)
                .AddText(sentenceTran)

                .AddButton(new ToastButton()
                    .SetContent("记住了！")
                    .AddArgument("action", "succeed")
                    .SetBackgroundActivation())

                .AddButton(new ToastButton()
                    .SetContent("暂时跳过..")
                    .AddArgument("action", "fail")
                    .SetBackgroundActivation())

                .AddButton(new ToastButton()
                    .SetContent("发音")
                    .AddArgument("action", "voice")
                    .SetBackgroundActivation())
                .Show();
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

        public void ShowCurrentContext()
        {
            ContextInfo context = _contextDetector.GetCurrentContext();
            ScenarioWordConfig config = _wordMapper.GetScenarioConfig(context.Scenario);

            string message = $"当前情景：{config.Name}\n" +
                           $"检测到的进程：{context.ProcessName}\n" +
                           $"窗口标题：{context.WindowTitle}\n" +
                           $"当前时间：{context.CurrentTime:HH:mm:ss}\n\n" +
                           $"{config.Description}";

            _pushWords.PushMessage(message, "开始学习");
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
    }
}
