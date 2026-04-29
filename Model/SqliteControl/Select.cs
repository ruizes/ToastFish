﻿using Dapper;
using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Linq;
using System.Text;
using ToastFish.Model.SM2plus;

namespace ToastFish.Model.SqliteControl
{
    public class Select
    {
        public Select()
        {
            DataBase = ConnectToDatabase();
            DataBase.Open();
        }
 
        public static string TABLE_NAME = "CET4_1";  // 当前书籍名字
        public static int WORD_NUMBER = 10;  // 当前单词数量
        public static int ENG_TYPE = 2;  // 英语类型1：美语，2：英语
        public static int AUTO_PLAY = 1;  // 英语自动发音
        public static int AUTO_LOG  = 1;  // 英语自动发音
        public SQLiteConnection DataBase;
        public IEnumerable<Word> AllWordList;
        public IEnumerable<JpWord> AllJpWordList;
        public IEnumerable<BookCount> CountList;
        List<Card> NewCardLst = new List<Card>();
        List<Card> ReviewedCardLst = new List<Card>();


        #region 更新与链接
        /// <summary>
        /// 连接数据库
        /// </summary>
        SQLiteConnection ConnectToDatabase()
        {
            //var databasePath = @"Data Source=./Resources/inami.db;Version=3";
            //var databasePath = @"Data Source="+System.IO.Directory.GetCurrentDirectory() + @"\Resources\inami.db;Version=3";
            string strExeFilePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string databasePath = @"Data Source=" + System.IO.Path.GetDirectoryName(strExeFilePath) + @"\Resources\inami.db;Version=3";
            return new SQLiteConnection(databasePath);
        }

        /// <summary>
        /// 标记单词已背过
        /// </summary>
        public void UpdateWord(int WordRank)
        {
            SQLiteCommand Update = DataBase.CreateCommand();
            Update.CommandText = "UPDATE " + TABLE_NAME + " SET status = 1 WHERE wordRank = " + WordRank;
            Update.ExecuteNonQuery();
        }

        //重置单词记录
        public void ResetTableCount()
        {
            String cmdtext = $"UPDATE  {TABLE_NAME} SET status = 0 ";
            SQLiteCommand Update = DataBase.CreateCommand();
            Update.CommandText = cmdtext;
            Update.ExecuteNonQuery();
        }

        /// <summary>
        /// 更新CountTable的单词记录
        /// </summary>
        /// 
        public void UpdateTableCount()
        {
            String cmdtext = $"Select status from {TABLE_NAME}";
            SQLiteCommand Update = DataBase.CreateCommand();
            Update.CommandText = cmdtext;
            var dr = Update.ExecuteReader();
            List<string> statusLst = new List<string>();
            int Count = 0;
            int value = -1;
            while (dr.Read())//loop through the various columns and their info
            {
                var rawvalue = dr.GetValue(0);//0:cid;1:name; 2:type;3:notnull;4:dflt_value;5:pk

                string type = rawvalue.GetType().Name;
                if (type.Equals("String", StringComparison.OrdinalIgnoreCase))
                    value = int.Parse((string)rawvalue);
                else
                    value = int.Parse(rawvalue.ToString());
                if (value != 0)
                    Count++;
            }
            dr.Close();
            Update.CommandText = "UPDATE Count SET current = " + Count.ToString() + " WHERE bookName = '" + TABLE_NAME + "'";
            Update.ExecuteNonQuery();
        }

        //increase count by 1
        public void UpdateCount()
        {
            BookCount Temp = new BookCount();
            CountList = DataBase.Query<BookCount>($"select * from Count where bookName = {TABLE_NAME}", Temp);
            var CountArray = CountList.ToArray();
            foreach (var OneCount in CountArray)
            {
                if (OneCount.bookName == TABLE_NAME)
                {
                    int Count = OneCount.current + 1;
                    if (OneCount.bookName == "Goin")
                        Count %= 104;
                    SQLiteCommand Update = DataBase.CreateCommand();
                    Update.CommandText = "UPDATE Count SET current = " + Count.ToString() + " WHERE bookName = '" + TABLE_NAME + "'";
                    Update.ExecuteNonQuery();
                    break;
                }
            }
        }

        public void LoadGlobalConfig()
        {
            String cmdtext = $"PRAGMA table_info(Global)";
            SQLiteCommand Update = DataBase.CreateCommand();
            Update.CommandText = cmdtext;
            var dr = Update.ExecuteReader();
            List<string> HeadTileList = new List<string>();
            while (dr.Read())//loop through the various columns and their info
            {
                string name = (string)dr.GetValue(1);//0:cid;1:name; 2:type;3:notnull;4:dflt_value;5:pk
                HeadTileList.Add(name);
                //Console.WriteLine(name);
            }
            dr.Close();
            if (HeadTileList.Contains("EngType") == false)
            {
                Update.CommandText = $"ALTER TABLE Global ADD COLUMN EngType INTEGER NOT NULL DEFAULT {ENG_TYPE}";
                Update.ExecuteNonQuery();
            }
            if (HeadTileList.Contains("autoLog") == false)
            {
                Update.CommandText = $"ALTER TABLE Global ADD COLUMN autoLog INTEGER NOT NULL DEFAULT {AUTO_LOG}";
                Update.ExecuteNonQuery();
            }
            Global Temp = new Global();
            var GlobalVariable = DataBase.Query<Global>("select * from Global", Temp).ToArray();
            WORD_NUMBER = int.Parse(GlobalVariable[0].currentWordNumber);
            TABLE_NAME = GlobalVariable[0].currentBookName;
            AUTO_PLAY = GlobalVariable[0].autoPlay;
            ENG_TYPE = GlobalVariable[0].EngType;
            AUTO_LOG = GlobalVariable[0].autoLog;
        }

        public void UpdateGlobalConfig()
        {
            SQLiteCommand Update = DataBase.CreateCommand();
            Update.CommandText = $"UPDATE Global SET currentWordNumber ='{WORD_NUMBER}'" +
                $", currentBookName = '{TABLE_NAME}'" +
                $", autoPlay = '{AUTO_PLAY}'" +
                $", EngType = '{ENG_TYPE}' " +
                $", autoLog = '{AUTO_LOG}'";
            Update.ExecuteNonQuery();
        }

        public void UpdateBookName(string TableName)
        {
            SQLiteCommand Update = DataBase.CreateCommand();
            Update.CommandText = "UPDATE Global SET currentBookName = '" + TableName + "'";
            Update.ExecuteNonQuery();
            //Global Temp = new Global();
            //var GlobalVariable = DataBase.Query<Global>("select * from Global", Temp).ToArray();
        }

        public void UpdateNumber(int WordNumber)
        {
            SQLiteCommand Update = DataBase.CreateCommand();
            Update.CommandText = "UPDATE Global SET currentWordNumber = " + WordNumber.ToString();
            Update.ExecuteNonQuery();
        }

        /// <summary>
        /// 查询当前单词表当前进度
        /// </summary>
        public List<int> SelectCount()
        {
            BookCount Temp = new BookCount();
            CountList = DataBase.Query<BookCount>($"select * from Count where bookName = '{TABLE_NAME}'", Temp);
            var CountArray = CountList.ToArray();
            List<int> Output = new List<int>();
            // foreach (var OneCount in CountArray)
            // {
            //if (OneCount.bookName == TABLE_NAME)
            //{
            Output.Add(CountArray[0].current);
            Output.Add(CountArray[0].number);
            return Output;
            // }
            // }
            // return Output;
        }
        #endregion

        #region 英语部分
        /// <summary>
        /// 查找某本书的所有单词
        /// </summary>
        public void SelectWordList()
        {

            if (TABLE_NAME.IndexOf("自定义") != -1)
                TABLE_NAME = "GRE_2";

            //String cmdtext =$"SELECT name FROM PRAGMA_TABLE_INFO('{TABLE_NAME}')";
            String cmdtext = $"PRAGMA table_info({TABLE_NAME})";
            SQLiteCommand Update = DataBase.CreateCommand();
            Update.CommandText = cmdtext;
            var dr = Update.ExecuteReader();
            List<string> HeadTileList = new List<string>();
            while (dr.Read())//loop through the various columns and their info
            {
                string name = (string)dr.GetValue(1);//0:cid;1:name; 2:type;3:notnull;4:dflt_value;5:pk
                HeadTileList.Add(name);
                //Console.WriteLine(name);
            }
            dr.Close();
            if (HeadTileList.Contains("difficulty") == false)
            {
                Update.CommandText = $"ALTER TABLE {TABLE_NAME} ADD COLUMN difficulty REAL NOT NULL DEFAULT {Parameters.diffcultyDefaultValue}";
                Update.ExecuteNonQuery();
            }
            if (HeadTileList.Contains("daysBetweenReviews") == false)
            {
                Update.CommandText = $"ALTER TABLE {TABLE_NAME} ADD COLUMN daysBetweenReviews  REAL NOT NULL DEFAULT {Parameters.daysBetweenReviewsDefaultValue}";
                Update.ExecuteNonQuery();
            }
            if (HeadTileList.Contains("lastScore") == false)
            {
                Update.CommandText = $"ALTER TABLE {TABLE_NAME} ADD COLUMN lastScore REAL NOT NULL DEFAULT 0";
                Update.ExecuteNonQuery();
            }
            if (HeadTileList.Contains("dateLastReviewed") == false)
            {
                Update.CommandText = $"ALTER TABLE {TABLE_NAME} ADD COLUMN dateLastReviewed TEXT  DEFAULT NULL";
                Update.ExecuteNonQuery();
            }
            if (HeadTileList.Contains("dateLearingDue") == false)
            {
                Update.CommandText = $"ALTER TABLE {TABLE_NAME} ADD COLUMN dateLearingDue TEXT  DEFAULT NULL";
                Update.ExecuteNonQuery();
            }
            Word Temp = new Word();
            AllWordList = DataBase.Query<Word>("select * from " + TABLE_NAME, Temp);

            foreach (var Word in AllWordList)
            {
                Card cardi = new Card(Word);
                if (cardi.status != Cardstatus.Reviewed)
                    NewCardLst.Add(cardi);
                else
                    ReviewedCardLst.Add(cardi);
            }
        }

        public void updateCardDateBase(List<Card> cardList)
        {
            SQLiteCommand Update = DataBase.CreateCommand();

            foreach (var card in cardList)
            {
                /* String Command = $"UPDATE {TABLE_NAME} SET status = {(int)card.status} WHERE wordRank = {card.word.wordRank};";
                 Command += $"\nUPDATE {TABLE_NAME} SET difficulty ={card.difficulty} WHERE wordRank = {card.word.wordRank};";
                 Command += $"\nUPDATE {TABLE_NAME} SET daysBetweenReviews ={card.daysBetweenReviews} WHERE wordRank = {card.word.wordRank};";
                 Command += $"\nUPDATE {TABLE_NAME} SET lastScore ={card.lastScore} WHERE wordRank = {card.word.wordRank};";
                 Command += $"\nUPDATE {TABLE_NAME} SET dateLastReviewed ='{card.dateLastReviewed}' WHERE wordRank = {card.word.wordRank};";*/
                String Command = $"UPDATE {TABLE_NAME} SET status = {(int)card.status}, " +
                    $"difficulty ={card.difficulty}, daysBetweenReviews ={card.daysBetweenReviews}, " +
                    $"lastScore ={card.lastScore}, dateLastReviewed ='{card.dateLastReviewed}', " +
                    $"dateLearingDue ='{card.dateLearingDue}' " +
                    $"WHERE wordRank = {card.word.wordRank};";
                Update.CommandText = Command;
                Update.ExecuteNonQuery();
                //card.word
            }

        }

        public void GetOverdueReviewedCardList(int maxReviewedCardNumer, out List<Card> usedReviewedCardLst)
        {
            //List<Card> 
            usedReviewedCardLst = new List<Card>();

            if (ReviewedCardLst.Count() < maxReviewedCardNumer)
                maxReviewedCardNumer = ReviewedCardLst.Count();

            ReviewedCardLst.Sort((b, a) =>
            {
                // compare a to b to get decending order
                int result = a.percentOverdue.CompareTo(b.percentOverdue);
                return result;
            });

            for (int i = 0; i < maxReviewedCardNumer; i++)
            {
                Card card0 = ReviewedCardLst[0];
                usedReviewedCardLst.Add(card0);
                ReviewedCardLst.RemoveAt(0);
            }
        }

        public void GenerateRandomNewCardList(int maxNewCardNumber, out List<Card> usedNewCardLst)
        {
            //SelectWordList();

            //List<Card>
            usedNewCardLst = new List<Card>();

            if (NewCardLst.Count() < maxNewCardNumber)
                maxNewCardNumber = NewCardLst.Count();

            Random Rd = new Random();
            for (int i = 0; i < maxNewCardNumber; i++)
            {
                int Index = Rd.Next(NewCardLst.Count);
                usedNewCardLst.Add(NewCardLst[Index]);
                NewCardLst.RemoveAt(Index);
            }
        }


        /// <summary>
        /// 从词库里随机选择Number个单词
        /// </summary>
        /// <typeparam name="List<Word>"></typeparam>
        /// <param name="Number"></param>
        /// <returns></returns>
        public List<Word> GetRandomWordList(int Number)
        {
            List<Word> Result = new List<Word>();
            //SelectWordList();
            //var AllWordArray = AllWordList.ToList();



            //把所有没背过的单词序号都存在WordList里了
            List<Word> WordList = new List<Word>();
            foreach (var Word in AllWordList)
            {
                if (Word.status == 0) //单词是否背过
                {
                    WordList.Add(Word);
                }
            }

            if (WordList.Count() == 0)
                return Result;
            else if (WordList.Count() < Number)
                Number = WordList.Count();

            Random Rd = new Random();
            for (int i = 0; i < Number; i++)
            {
                int Index = Rd.Next(WordList.Count);//下标
                Result.Add(WordList[Index]);
                WordList.RemoveAt(Index);
            }
            return Result;
        }

        /// <summary>
        /// 获取俩随机单词，作为错误答案
        /// </summary>
        public List<Word> GetRandomWords(int Number)
        {
            List<Word> Result = new List<Word>();
            //SelectWordList();
            var AllWordArray = AllWordList.ToList();

            Random Rd = new Random();
            for (int i = 0; i < Number; i++)
            {
                int Index = Rd.Next(AllWordArray.Count);//下标
                Result.Add(AllWordArray[Index]);
                AllWordArray.RemoveAt(Index);
            }
            return Result;
        }
        #endregion

        #region 日语部分
        /// <summary>
        /// 查找某本书的所有单词
        /// </summary>
        public void SelectJpWordList()
        {
            JpWord Temp = new JpWord();
            AllJpWordList = DataBase.Query<JpWord>("select * from " + TABLE_NAME, Temp);
        }

        /// <summary>
        /// 从词库里随机选择Number个单词
        /// </summary>
        /// <typeparam name="List<Word>"></typeparam>
        /// <param name="Number"></param>
        /// <returns></returns>
        public List<JpWord> GetRandomJpWordList(int Number)
        {
            List<JpWord> Result = new List<JpWord>();
            SelectJpWordList();
            var AllWordArray = AllJpWordList.ToList();

            //把所有没背过的单词序号都存在WordList里了
            List<int> WordList = new List<int>();
            foreach (var JpWord in AllJpWordList)
            {
                if (JpWord.status == 0) //单词是否背过
                {
                    WordList.Add(JpWord.wordRank);
                }
            }

            if (WordList.Count() == 0)
                return Result;
            else if (WordList.Count() < Number)
                Number = WordList.Count();

            Random Rd = new Random();
            for (int i = 0; i < Number; i++)
            {
                int Index = Rd.Next(WordList.Count);//下标
                Result.Add(AllWordArray[Index]);
                AllWordArray.RemoveAt(Index);
            }
            return Result;
        }

        /// <summary>
        /// 获取俩随机单词，作为错误答案
        /// </summary>
        public List<JpWord> GetRandomJpWords(int Number)
        {
            List<JpWord> Result = new List<JpWord>();
            SelectJpWordList();
            var AllWordArray = AllJpWordList.ToList();

            Random Rd = new Random();
            for (int i = 0; i < Number; i++)
            {
                int Index = Rd.Next(AllWordArray.Count);//下标
                Result.Add(AllWordArray[Index]);
                AllWordArray.RemoveAt(Index);
            }
            return Result;
        }
        #endregion

        #region 五十音部分
        public List<GoinWord> GetGainWordList()
        {
            GoinWord Temp = new GoinWord();
            IEnumerable<GoinWord> AllGoinWordList = DataBase.Query<GoinWord>("select * from " + TABLE_NAME, Temp);
            return AllGoinWordList.ToList();
        }

        public int GetGoinProgress()
        {
            BookCount Temp = new BookCount();
            CountList = DataBase.Query<BookCount>("select * from Count where bookName = 'Goin'", Temp);
            var CountArray = CountList.ToList();
            return CountArray[0].current;
        }

        public List<GoinWord> GetTwoGoinRandomWords(GoinWord CurrentWord)
        {
            List<GoinWord> Result = new List<GoinWord>();
            List<GoinWord> WordList = GetGainWordList();

            Random Rd = new Random();
            for (int i = 0; i < 2; i++)
            {
                int Index = Rd.Next(WordList.Count);//下标
                if (CurrentWord.wordRank == Index + 1)
                {
                    i--;
                    continue;
                }
                Result.Add(WordList[Index]);
                WordList.RemoveAt(Index);
            }
            return Result;
        }
        #endregion

        #region HTML报告
        public string GenerateHtmlReport()
        {
            SelectWordList();
            var wordList = AllWordList;
            
            StringBuilder html = new StringBuilder();
            html.AppendLine("<!DOCTYPE html>");
            html.AppendLine("<html>");
            html.AppendLine("<head>");
            html.AppendLine("    <meta charset=\"UTF-8\">");
            html.AppendLine("    <title>单词记忆进度 - ToastFish</title>");
            html.AppendLine("    <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">");
            html.AppendLine("    <style>");
            html.AppendLine("        * { margin: 0; padding: 0; box-sizing: border-box; }");
            html.AppendLine("        body {");
            html.AppendLine("            font-family: 'Microsoft YaHei', 'Segoe UI', sans-serif;");
            html.AppendLine("            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);");
            html.AppendLine("            min-height: 100vh;");
            html.AppendLine("            padding: 20px;");
            html.AppendLine("        }");
            html.AppendLine("        .container {");
            html.AppendLine("            max-width: 1400px;");
            html.AppendLine("            margin: 0 auto;");
            html.AppendLine("        }");
            html.AppendLine("        .header {");
            html.AppendLine("            text-align: center;");
            html.AppendLine("            color: white;");
            html.AppendLine("            margin-bottom: 30px;");
            html.AppendLine("        }");
            html.AppendLine("        .header h1 {");
            html.AppendLine("            font-size: 2.5em;");
            html.AppendLine("            margin-bottom: 10px;");
            html.AppendLine("            text-shadow: 2px 2px 4px rgba(0,0,0,0.2);");
            html.AppendLine("        }");
            html.AppendLine("        .header p {");
            html.AppendLine("            font-size: 1.1em;");
            html.AppendLine("            opacity: 0.9;");
            html.AppendLine("        }");
            html.AppendLine("        .stats {");
            html.AppendLine("            display: grid;");
            html.AppendLine("            grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));");
            html.AppendLine("            gap: 20px;");
            html.AppendLine("            margin-bottom: 30px;");
            html.AppendLine("        }");
            html.AppendLine("        .stat-card {");
            html.AppendLine("            background: white;");
            html.AppendLine("            border-radius: 15px;");
            html.AppendLine("            padding: 20px;");
            html.AppendLine("            text-align: center;");
            html.AppendLine("            box-shadow: 0 4px 15px rgba(0,0,0,0.1);");
            html.AppendLine("        }");
            html.AppendLine("        .stat-card .number {");
            html.AppendLine("            font-size: 2.5em;");
            html.AppendLine("            font-weight: bold;");
            html.AppendLine("            color: #667eea;");
            html.AppendLine("        }");
            html.AppendLine("        .stat-card .label {");
            html.AppendLine("            color: #666;");
            html.AppendLine("            margin-top: 5px;");
            html.AppendLine("        }");
            html.AppendLine("        .filters {");
            html.AppendLine("            background: white;");
            html.AppendLine("            border-radius: 15px;");
            html.AppendLine("            padding: 20px;");
            html.AppendLine("            margin-bottom: 20px;");
            html.AppendLine("            box-shadow: 0 4px 15px rgba(0,0,0,0.1);");
            html.AppendLine("        }");
            html.AppendLine("        .filters input {");
            html.AppendLine("            width: 100%;");
            html.AppendLine("            padding: 12px 20px;");
            html.AppendLine("            border: 2px solid #e0e0e0;");
            html.AppendLine("            border-radius: 8px;");
            html.AppendLine("            font-size: 1em;");
            html.AppendLine("            transition: border-color 0.3s;");
            html.AppendLine("        }");
            html.AppendLine("        .filters input:focus {");
            html.AppendLine("            outline: none;");
            html.AppendLine("            border-color: #667eea;");
            html.AppendLine("        }");
            html.AppendLine("        .word-table {");
            html.AppendLine("            background: white;");
            html.AppendLine("            border-radius: 15px;");
            html.AppendLine("            overflow: hidden;");
            html.AppendLine("            box-shadow: 0 4px 15px rgba(0,0,0,0.1);");
            html.AppendLine("        }");
            html.AppendLine("        table {");
            html.AppendLine("            width: 100%;");
            html.AppendLine("            border-collapse: collapse;");
            html.AppendLine("        }");
            html.AppendLine("        th {");
            html.AppendLine("            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);");
            html.AppendLine("            color: white;");
            html.AppendLine("            padding: 15px;");
            html.AppendLine("            text-align: left;");
            html.AppendLine("            font-weight: 600;");
            html.AppendLine("        }");
            html.AppendLine("        td {");
            html.AppendLine("            padding: 12px 15px;");
            html.AppendLine("            border-bottom: 1px solid #f0f0f0;");
            html.AppendLine("        }");
            html.AppendLine("        tr:hover {");
            html.AppendLine("            background: #f8f9ff;");
            html.AppendLine("        }");
            html.AppendLine("        .word-cell {");
            html.AppendLine("            font-weight: bold;");
            html.AppendLine("            font-size: 1.1em;");
            html.AppendLine("            color: #333;");
            html.AppendLine("        }");
            html.AppendLine("        .phonetic {");
            html.AppendLine("            color: #888;");
            html.AppendLine("            font-size: 0.9em;");
            html.AppendLine("        }");
            html.AppendLine("        .tran-cell {");
            html.AppendLine("            color: #555;");
            html.AppendLine("            max-width: 300px;");
            html.AppendLine("        }");
            html.AppendLine("        .familiarity-bar {");
            html.AppendLine("            width: 100px;");
            html.AppendLine("            height: 20px;");
            html.AppendLine("            background: #e0e0e0;");
            html.AppendLine("            border-radius: 10px;");
            html.AppendLine("            overflow: hidden;");
            html.AppendLine("            position: relative;");
            html.AppendLine("        }");
            html.AppendLine("        .familiarity-fill {");
            html.AppendLine("            height: 100%;");
            html.AppendLine("            border-radius: 10px;");
            html.AppendLine("            transition: width 0.3s;");
            html.AppendLine("        }");
            html.AppendLine("        .familiarity-text {");
            html.AppendLine("            position: absolute;");
            html.AppendLine("            top: 50%;");
            html.AppendLine("            left: 50%;");
            html.AppendLine("            transform: translate(-50%, -50%);");
            html.AppendLine("            font-size: 0.85em;");
            html.AppendLine("            font-weight: bold;");
            html.AppendLine("            color: #333;");
            html.AppendLine("        }");
            html.AppendLine("        .status-badge {");
            html.AppendLine("            display: inline-block;");
            html.AppendLine("            padding: 4px 12px;");
            html.AppendLine("            border-radius: 20px;");
            html.AppendLine("            font-size: 0.85em;");
            html.AppendLine("            font-weight: 500;");
            html.AppendLine("        }");
            html.AppendLine("        .status-new { background: #e3f2fd; color: #1976d2; }");
            html.AppendLine("        .status-learning { background: #fff3e0; color: #f57c00; }");
            html.AppendLine("        .status-reviewed { background: #e8f5e9; color: #388e3c; }");
            html.AppendLine("        .status-relearn { background: #fce4ec; color: #c2185b; }");
            html.AppendLine("        .next-review {");
            html.AppendLine("            color: #666;");
            html.AppendLine("            font-size: 0.9em;");
            html.AppendLine("        }");
            html.AppendLine("        .next-review.overdue {");
            html.AppendLine("            color: #d32f2f;");
            html.AppendLine("            font-weight: bold;");
            html.AppendLine("        }");
            html.AppendLine("        .pagination {");
            html.AppendLine("            display: flex;");
            html.AppendLine("            justify-content: center;");
            html.AppendLine("            gap: 10px;");
            html.AppendLine("            margin-top: 20px;");
            html.AppendLine("            flex-wrap: wrap;");
            html.AppendLine("        }");
            html.AppendLine("        .pagination button {");
            html.AppendLine("            padding: 10px 15px;");
            html.AppendLine("            border: none;");
            html.AppendLine("            border-radius: 8px;");
            html.AppendLine("            background: white;");
            html.AppendLine("            color: #667eea;");
            html.AppendLine("            cursor: pointer;");
            html.AppendLine("            font-weight: 500;");
            html.AppendLine("            transition: all 0.3s;");
            html.AppendLine("        }");
            html.AppendLine("        .pagination button:hover {");
            html.AppendLine("            background: #667eea;");
            html.AppendLine("            color: white;");
            html.AppendLine("        }");
            html.AppendLine("        .pagination button.active {");
            html.AppendLine("            background: #667eea;");
            html.AppendLine("            color: white;");
            html.AppendLine("        }");
            html.AppendLine("        .pagination button:disabled {");
            html.AppendLine("            opacity: 0.5;");
            html.AppendLine("            cursor: not-allowed;");
            html.AppendLine("        }");
            html.AppendLine("        @media (max-width: 768px) {");
            html.AppendLine("            .header h1 { font-size: 1.8em; }");
            html.AppendLine("            .stats { grid-template-columns: 1fr 1fr; }");
            html.AppendLine("            table { font-size: 0.85em; }");
            html.AppendLine("            th, td { padding: 8px 10px; }");
            html.AppendLine("        }");
            html.AppendLine("    </style>");
            html.AppendLine("</head>");
            html.AppendLine("<body>");
            html.AppendLine("    <div class=\"container\">");
            html.AppendLine("        <div class=\"header\">");
            html.AppendLine("            <h1>🐟 ToastFish 单词记忆进度</h1>");
            html.AppendLine("            <p>基于 SM-2 间隔重复算法的智能记忆系统</p>");
            html.AppendLine("            <p style=\"margin-top:10px;font-size:0.9em;\">当前词库: " + TABLE_NAME + " | 生成时间: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "</p>");
            html.AppendLine("        </div>");
            
            int totalWords = 0;
            int newWords = 0;
            int learningWords = 0;
            int reviewedWords = 0;
            int overdueWords = 0;
            
            List<Word> wordDataList = new List<Word>();
            if (wordList != null)
            {
                foreach (var word in wordList)
                {
                    wordDataList.Add(word);
                    totalWords++;
                    
                    Card cardi = new Card(word);
                    if (cardi.status == Cardstatus.New)
                        newWords++;
                    else if (cardi.status == Cardstatus.Step1 || cardi.status == Cardstatus.Step2)
                        learningWords++;
                    else if (cardi.status == Cardstatus.Reviewed)
                    {
                        reviewedWords++;
                        if (cardi.isDue())
                            overdueWords++;
                    }
                    else
                        learningWords++;
                }
            }
            
            html.AppendLine("        <div class=\"stats\">");
            html.AppendLine("            <div class=\"stat-card\">");
            html.AppendLine("                <div class=\"number\">" + totalWords + "</div>");
            html.AppendLine("                <div class=\"label\">总单词数</div>");
            html.AppendLine("            </div>");
            html.AppendLine("            <div class=\"stat-card\">");
            html.AppendLine("                <div class=\"number\">" + newWords + "</div>");
            html.AppendLine("                <div class=\"label\">新单词</div>");
            html.AppendLine("            </div>");
            html.AppendLine("            <div class=\"stat-card\">");
            html.AppendLine("                <div class=\"number\">" + learningWords + "</div>");
            html.AppendLine("                <div class=\"label\">学习中</div>");
            html.AppendLine("            </div>");
            html.AppendLine("            <div class=\"stat-card\">");
            html.AppendLine("                <div class=\"number\">" + reviewedWords + "</div>");
            html.AppendLine("                <div class=\"label\">已掌握</div>");
            html.AppendLine("            </div>");
            html.AppendLine("            <div class=\"stat-card\">");
            html.AppendLine("                <div class=\"number\">" + overdueWords + "</div>");
            html.AppendLine("                <div class=\"label\">待复习</div>");
            html.AppendLine("            </div>");
            html.AppendLine("        </div>");
            
            html.AppendLine("        <div class=\"filters\">");
            html.AppendLine("            <input type=\"text\" id=\"searchInput\" placeholder=\"搜索单词或翻译...\" onkeyup=\"filterWords()\">");
            html.AppendLine("        </div>");
            
            html.AppendLine("        <div class=\"word-table\">");
            html.AppendLine("            <table id=\"wordTable\">");
            html.AppendLine("                <thead>");
            html.AppendLine("                    <tr>");
            html.AppendLine("                        <th>#</th>");
            html.AppendLine("                        <th>单词</th>");
            html.AppendLine("                        <th>翻译</th>");
            html.AppendLine("                        <th>熟悉度</th>");
            html.AppendLine("                        <th>状态</th>");
            html.AppendLine("                        <th>下次复习</th>");
            html.AppendLine("                        <th>最后复习</th>");
            html.AppendLine("                    </tr>");
            html.AppendLine("                </thead>");
            html.AppendLine("                <tbody id=\"wordBody\">");
            
            int rank = 1;
            foreach (var word in wordDataList)
            {
                Card cardi = new Card(word);
                double familiarityPercent = (1 - cardi.difficulty) * 100;
                
                string statusClass = "status-new";
                string statusText = "新单词";
                if (cardi.status == Cardstatus.Reviewed)
                {
                    statusClass = "status-reviewed";
                    statusText = "已掌握";
                }
                else if (cardi.status == Cardstatus.Step1 || cardi.status == Cardstatus.Step2)
                {
                    statusClass = "status-learning";
                    statusText = "学习中";
                }
                else
                {
                    statusClass = "status-relearn";
                    statusText = "重学中";
                }
                
                string familiarityColor = "#f44336";
                if (familiarityPercent >= 70) familiarityColor = "#4caf50";
                else if (familiarityPercent >= 40) familiarityColor = "#ff9800";
                
                string nextReviewText = "-";
                bool isOverdue = false;
                if (cardi.dateLearingDue != default(DateTime))
                {
                    if (cardi.status == Cardstatus.Reviewed)
                        nextReviewText = cardi.dateLearingDue.ToString("yyyy-MM-dd HH:mm");
                    else
                        nextReviewText = cardi.dateLearingDue.ToString("HH:mm");
                    
                    if (cardi.isDue() && cardi.status == Cardstatus.Reviewed)
                    {
                        isOverdue = true;
                        nextReviewText += " (已逾期)";
                    }
                }
                
                string lastReviewText = "-";
                if (!string.IsNullOrEmpty(word.dateLastReviewed))
                {
                    if (DateTime.TryParse(word.dateLastReviewed, out DateTime lastReview))
                    {
                        lastReviewText = lastReview.ToString("yyyy-MM-dd HH:mm");
                    }
                }
                
                string phonetic = "";
                if (!string.IsNullOrEmpty(word.ukPhone))
                    phonetic = "[" + word.ukPhone + "]";
                else if (!string.IsNullOrEmpty(word.usPhone))
                    phonetic = "[" + word.usPhone + "]";
                
                html.AppendLine("                    <tr class=\"word-row\" data-word=\"" + (word.headWord ?? "").ToLower() + "\" data-tran=\"" + (word.tranCN ?? "").ToLower() + "\">");
                html.AppendLine("                        <td>" + rank + "</td>");
                html.AppendLine("                        <td>");
                html.AppendLine("                            <div class=\"word-cell\">" + (word.headWord ?? "-") + "</div>");
                html.AppendLine("                            <div class=\"phonetic\">" + phonetic + "</div>");
                html.AppendLine("                        </td>");
                html.AppendLine("                        <td class=\"tran-cell\">" + (word.tranCN ?? "-") + "</td>");
                html.AppendLine("                        <td>");
                html.AppendLine("                            <div class=\"familiarity-bar\">");
                html.AppendLine("                                <div class=\"familiarity-fill\" style=\"width: " + familiarityPercent.ToString("F0") + "%; background: " + familiarityColor + ";\"></div>");
                html.AppendLine("                                <span class=\"familiarity-text\">" + familiarityPercent.ToString("F0") + "%</span>");
                html.AppendLine("                            </div>");
                html.AppendLine("                        </td>");
                html.AppendLine("                        <td><span class=\"status-badge " + statusClass + "\">" + statusText + "</span></td>");
                html.AppendLine("                        <td class=\"next-review " + (isOverdue ? "overdue" : "") + "\">" + nextReviewText + "</td>");
                html.AppendLine("                        <td class=\"next-review\">" + lastReviewText + "</td>");
                html.AppendLine("                    </tr>");
                
                rank++;
            }
            
            html.AppendLine("                </tbody>");
            html.AppendLine("            </table>");
            html.AppendLine("        </div>");
            
            html.AppendLine("        <div class=\"pagination\" id=\"pagination\"></div>");
            html.AppendLine("    </div>");
            
            html.AppendLine("    <script>");
            html.AppendLine("        const rowsPerPage = 50;");
            html.AppendLine("        let currentPage = 1;");
            html.AppendLine("        let allRows = [];");
            html.AppendLine("        let filteredRows = [];");
            html.AppendLine("        ");
            html.AppendLine("        function initPagination() {");
            html.AppendLine("            allRows = Array.from(document.querySelectorAll('.word-row'));");
            html.AppendLine("            filteredRows = [...allRows];");
            html.AppendLine("            renderPagination();");
            html.AppendLine("            showPage(1);");
            html.AppendLine("        }");
            html.AppendLine("        ");
            html.AppendLine("        function renderPagination() {");
            html.AppendLine("            const totalPages = Math.ceil(filteredRows.length / rowsPerPage);");
            html.AppendLine("            const pagination = document.getElementById('pagination');");
            html.AppendLine("            pagination.innerHTML = '';");
            html.AppendLine("            ");
            html.AppendLine("            if (totalPages <= 1) return;");
            html.AppendLine("            ");
            html.AppendLine("            const prevBtn = document.createElement('button');");
            html.AppendLine("            prevBtn.textContent = '上一页';");
            html.AppendLine("            prevBtn.onclick = () => showPage(currentPage - 1);");
            html.AppendLine("            prevBtn.disabled = currentPage === 1;");
            html.AppendLine("            pagination.appendChild(prevBtn);");
            html.AppendLine("            ");
            html.AppendLine("            const maxVisiblePages = 5;");
            html.AppendLine("            let startPage = Math.max(1, currentPage - Math.floor(maxVisiblePages / 2));");
            html.AppendLine("            let endPage = Math.min(totalPages, startPage + maxVisiblePages - 1);");
            html.AppendLine("            ");
            html.AppendLine("            if (endPage - startPage + 1 < maxVisiblePages) {");
            html.AppendLine("                startPage = Math.max(1, endPage - maxVisiblePages + 1);");
            html.AppendLine("            }");
            html.AppendLine("            ");
            html.AppendLine("            for (let i = startPage; i <= endPage; i++) {");
            html.AppendLine("                const btn = document.createElement('button');");
            html.AppendLine("                btn.textContent = i;");
            html.AppendLine("                btn.className = i === currentPage ? 'active' : '';");
            html.AppendLine("                btn.onclick = () => showPage(i);");
            html.AppendLine("                pagination.appendChild(btn);");
            html.AppendLine("            }");
            html.AppendLine("            ");
            html.AppendLine("            const nextBtn = document.createElement('button');");
            html.AppendLine("            nextBtn.textContent = '下一页';");
            html.AppendLine("            nextBtn.onclick = () => showPage(currentPage + 1);");
            html.AppendLine("            nextBtn.disabled = currentPage === totalPages;");
            html.AppendLine("            pagination.appendChild(nextBtn);");
            html.AppendLine("        }");
            html.AppendLine("        ");
            html.AppendLine("        function showPage(page) {");
            html.AppendLine("            const totalPages = Math.ceil(filteredRows.length / rowsPerPage);");
            html.AppendLine("            if (page < 1 || page > totalPages) return;");
            html.AppendLine("            ");
            html.AppendLine("            currentPage = page;");
            html.AppendLine("            const start = (page - 1) * rowsPerPage;");
            html.AppendLine("            const end = start + rowsPerPage;");
            html.AppendLine("            ");
            html.AppendLine("            allRows.forEach(row => row.style.display = 'none');");
            html.AppendLine("            filteredRows.slice(start, end).forEach(row => row.style.display = '');");
            html.AppendLine("            ");
            html.AppendLine("            renderPagination();");
            html.AppendLine("        }");
            html.AppendLine("        ");
            html.AppendLine("        function filterWords() {");
            html.AppendLine("            const searchTerm = document.getElementById('searchInput').value.toLowerCase().trim();");
            html.AppendLine("            ");
            html.AppendLine("            if (searchTerm === '') {");
            html.AppendLine("                filteredRows = [...allRows];");
            html.AppendLine("            } else {");
            html.AppendLine("                filteredRows = allRows.filter(row => {");
            html.AppendLine("                    const word = row.dataset.word || '';");
            html.AppendLine("                    const tran = row.dataset.tran || '';");
            html.AppendLine("                    return word.includes(searchTerm) || tran.includes(searchTerm);");
            html.AppendLine("                });");
            html.AppendLine("            }");
            html.AppendLine("            ");
            html.AppendLine("            showPage(1);");
            html.AppendLine("        }");
            html.AppendLine("        ");
            html.AppendLine("        initPagination();");
            html.AppendLine("    </script>");
            html.AppendLine("</body>");
            html.AppendLine("</html>");
            
            return html.ToString();
        }
        #endregion
    }

    #region 查询类
    [Serializable]
    public class Word
    {
        public int wordRank { get; set; }
        public int status { get; set; }
        public String headWord { get; set; }
        public String usPhone { get; set; }
        public String ukPhone { get; set; }
        public String usSpeech { get; set; }
        public String ukSpeech { get; set; }
        public String tranCN { get; set; }
        public String pos { get; set; }
        public String tranOther { get; set; }
        public String question { get; set; }
        public String explain { get; set; }
        public String rightIndex { get; set; }
        public String examType { get; set; }
        public String choiceIndexOne { get; set; }
        public String choiceIndexTwo { get; set; }
        public String choiceIndexThree { get; set; }
        public String choiceIndexFour { get; set; }
        public String sentence { get; set; }
        public String sentenceCN { get; set; }
        public String phrase { get; set; }
        public String phraseCN { get; set; }
        public double difficulty { get; set; }
        public double daysBetweenReviews { get; set; }
        public double lastScore { get; set; }
        public String dateLastReviewed { get; set; }
        public String dateLearingDue { get; set; }
    }

    [Serializable]
    public class BookCount
    {
        public String bookName { get; set; }
        public int number { get; set; }
        public int current { get; set; }
    }

    [Serializable]
    public class GoinWord
    {
        public int wordRank { get; set; }
        public string bookId { get; set; }
        public int status { get; set; }
        public string romaji { get; set; }
        public string hiragana { get; set; }
        public string katakana { get; set; }

    }

    [Serializable]
    public class Global
    {
        public string currentWordNumber { get; set; }
        public string currentBookName { get; set; }
        public int autoPlay { get; set; }
        public int EngType { get; set; }
        public int autoLog { get; set; }
    }

    [Serializable]
    public class JpWord
    {
        public int wordRank { get; set; }
        public string bookId { get; set; }
        public int status { get; set; }
        public String headWord { get; set; }
        public int Phone { get; set; }
        public String tranCN { get; set; }
        public String pos { get; set; }
        public String hiragana { get; set; }
    }

    [Serializable]
    public class CustomizeWord
    {
        public String firstLine { get; set; }
        public String secondLine { get; set; }
        public String thirdLine { get; set; }
        public String fourthLine { get; set; }
    }
    #endregion
}
