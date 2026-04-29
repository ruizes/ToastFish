using System;
using System.Collections.Generic;
using ToastFish.Model.SqliteControl;

namespace ToastFish.Model.ContextDetection
{
    public class ContextWordMapper
    {
        private Dictionary<ScenarioType, ScenarioWordConfig> _scenarioConfigs;
        private Random _random;

        public ContextWordMapper()
        {
            _random = new Random();
            InitializeScenarioConfigs();
        }

        private void InitializeScenarioConfigs()
        {
            _scenarioConfigs = new Dictionary<ScenarioType, ScenarioWordConfig>
            {
                {
                    ScenarioType.Programming,
                    new ScenarioWordConfig
                    {
                        Scenario = ScenarioType.Programming,
                        Name = "编程开发",
                        Keywords = new List<string>
                        {
                            "function", "variable", "class", "object", "method", "parameter",
                            "return", "loop", "condition", "array", "list", "dictionary",
                            "interface", "inheritance", "polymorphism", "encapsulation",
                            "algorithm", "data structure", "database", "query", "sql",
                            "api", "framework", "library", "module", "package",
                            "debug", "compile", "deploy", "build", "test",
                            "git", "repository", "branch", "merge", "commit",
                            "async", "await", "thread", "process", "concurrency",
                            "cache", "buffer", "stream", "file", "directory",
                            "network", "protocol", "http", "https", "request",
                            "response", "client", "server", "database", "connection",
                            "exception", "error", "warning", "try", "catch",
                            "interface", "abstract", "static", "final", "const",
                            "public", "private", "protected", "internal", "namespace",
                            "import", "export", "require", "include", "using",
                            "boolean", "integer", "float", "double", "string",
                            "null", "undefined", "true", "false", "void",
                            "递归", "迭代", "排序", "搜索", "遍历",
                            "栈", "队列", "链表", "树", "图",
                            "开发", "编程", "代码", "算法", "数据结构",
                            "数据库", "网络", "服务器", "客户端", "接口",
                            "调试", "编译", "部署", "测试", "构建"
                        },
                        RelatedTables = new List<string> { "CET4_1", "CET6_1", "GRE_2", "TOEFL_2" },
                        Description = "检测到您正在使用编程软件，为您推送编程相关词汇"
                    }
                },
                {
                    ScenarioType.Office,
                    new ScenarioWordConfig
                    {
                        Scenario = ScenarioType.Office,
                        Name = "办公学习",
                        Keywords = new List<string>
                        {
                            "document", "spreadsheet", "presentation", "meeting", "email",
                            "report", "project", "deadline", "schedule", "calendar",
                            "memo", "note", "file", "folder", "print",
                            "copy", "paste", "save", "open", "close",
                            "edit", "format", "style", "font", "color",
                            "table", "chart", "graph", "image", "shape",
                            "slide", "page", "layout", "margin", "header",
                            "footer", "hyperlink", "bookmark", "comment", "review",
                            "track", "change", "protect", "share", "export",
                            "import", "pdf", "word", "excel", "powerpoint",
                            "会议", "报告", "项目", "计划", "安排",
                            "文档", "表格", "演示", "邮件", "备忘录",
                            "文件", "文件夹", "打印", "复制", "粘贴",
                            "保存", "打开", "编辑", "格式", "样式",
                            "字体", "颜色", "图表", "图形", "幻灯片"
                        },
                        RelatedTables = new List<string> { "CET4_1", "CET6_1", "TOEFL_2", "IELTS_3" },
                        Description = "检测到您正在使用办公软件，为您推送办公相关词汇"
                    }
                },
                {
                    ScenarioType.Entertainment,
                    new ScenarioWordConfig
                    {
                        Scenario = ScenarioType.Entertainment,
                        Name = "娱乐休闲",
                        Keywords = new List<string>
                        {
                            "game", "player", "level", "score", "win", "lose",
                            "play", "pause", "stop", "start", "continue",
                            "music", "song", "playlist", "album", "artist",
                            "video", "movie", "film", "episode", "season",
                            "stream", "download", "upload", "share", "like",
                            "comment", "subscribe", "follow", "channel", "content",
                            "娱乐", "游戏", "玩家", "关卡", "分数",
                            "音乐", "歌曲", "播放列表", "专辑", "艺术家",
                            "视频", "电影", "影片", "剧集", "季",
                            "播放", "暂停", "停止", "开始", "继续",
                            "流媒体", "下载", "上传", "分享", "点赞"
                        },
                        RelatedTables = new List<string> { "CET4_1", "CET4_3", "TOEFL_2" },
                        Description = "检测到您正在使用娱乐软件，为您推送娱乐相关词汇"
                    }
                },
                {
                    ScenarioType.Social,
                    new ScenarioWordConfig
                    {
                        Scenario = ScenarioType.Social,
                        Name = "社交互动",
                        Keywords = new List<string>
                        {
                            "social", "friend", "follow", "like", "comment", "share",
                            "post", "status", "message", "chat", "conversation",
                            "notification", "feed", "timeline", "profile", "account",
                            "login", "logout", "register", "sign", "password",
                            "username", "email", "phone", "contact", "network",
                            "community", "group", "team", "member", "online",
                            "社交", "朋友", "关注", "点赞", "评论", "分享",
                            "帖子", "状态", "消息", "聊天", "对话",
                            "通知", "动态", "时间线", "资料", "账户",
                            "登录", "登出", "注册", "密码", "用户名",
                            "社区", "群组", "团队", "成员", "在线"
                        },
                        RelatedTables = new List<string> { "CET4_1", "CET6_1", "IELTS_3" },
                        Description = "检测到您正在使用社交软件，为您推送社交相关词汇"
                    }
                },
                {
                    ScenarioType.Shopping,
                    new ScenarioWordConfig
                    {
                        Scenario = ScenarioType.Shopping,
                        Name = "购物消费",
                        Keywords = new List<string>
                        {
                            "shop", "store", "market", "product", "item", "price",
                            "discount", "sale", "offer", "deal", "coupon", "voucher",
                            "cart", "basket", "order", "checkout", "payment", "buy",
                            "sell", "return", "exchange", "refund", "delivery", "shipping",
                            "address", "billing", "invoice", "receipt", "warranty", "guarantee",
                            "brand", "quality", "review", "rating", "search", "filter",
                            "购物", "商店", "市场", "产品", "商品", "价格",
                            "折扣", "促销", "优惠", "交易", "优惠券", "代金券",
                            "购物车", "订单", "结账", "支付", "购买", "出售",
                            "退货", "换货", "退款", "配送", "发货", "地址",
                            "账单", "发票", "收据", "保修", "品牌", "质量",
                            "评论", "评分", "搜索", "筛选"
                        },
                        RelatedTables = new List<string> { "CET4_1", "CET4_3", "TOEFL_2", "IELTS_3" },
                        Description = "检测到您正在购物网站，为您推送购物相关词汇"
                    }
                },
                {
                    ScenarioType.Morning,
                    new ScenarioWordConfig
                    {
                        Scenario = ScenarioType.Morning,
                        Name = "清晨时光",
                        Keywords = new List<string>
                        {
                            "morning", "wake", "up", "alarm", "clock", "rise",
                            "shine", "sun", "sunrise", "dawn", "breakfast", "coffee",
                            "tea", "milk", "bread", "egg", "toast", "cereal",
                            "fresh", "air", "walk", "exercise", "stretch", "yoga",
                            "routine", "schedule", "plan", "day", "new", "begin",
                            "清晨", "早晨", "醒来", "起床", "闹钟", "日出",
                            "黎明", "早餐", "咖啡", "茶", "牛奶", "面包",
                            "鸡蛋", "吐司", "麦片", "新鲜", "空气", "散步",
                            "锻炼", "伸展", "瑜伽", "例行公事", "计划", "新的",
                            "开始", "一天"
                        },
                        RelatedTables = new List<string> { "CET4_1", "CET4_3" },
                        Description = "早上好！为您推送清晨相关词汇"
                    }
                },
                {
                    ScenarioType.Lunch,
                    new ScenarioWordConfig
                    {
                        Scenario = ScenarioType.Lunch,
                        Name = "午餐时间",
                        Keywords = new List<string>
                        {
                            "lunch", "noon", "midday", "meal", "food", "eat",
                            "restaurant", "cafe", "dining", "menu", "order", "serve",
                            "rice", "noodle", "soup", "salad", "meat", "fish",
                            "chicken", "beef", "pork", "vegetable", "fruit", "drink",
                            "water", "juice", "soda", "taste", "delicious", "hungry",
                            "full", "satisfied", "break", "rest", "relax", "chat",
                            "午餐", "中午", "正午", "正餐", "食物", "吃",
                            "餐厅", "咖啡馆", "用餐", "菜单", "点菜", "上菜",
                            "米饭", "面条", "汤", "沙拉", "肉", "鱼",
                            "鸡肉", "牛肉", "猪肉", "蔬菜", "水果", "饮料",
                            "水", "果汁", "苏打", "味道", "美味", "饥饿",
                            "饱", "满意", "休息", "放松", "聊天"
                        },
                        RelatedTables = new List<string> { "CET4_1", "CET4_3" },
                        Description = "午餐时间到了！为您推送餐饮相关词汇"
                    }
                },
                {
                    ScenarioType.Evening,
                    new ScenarioWordConfig
                    {
                        Scenario = ScenarioType.Evening,
                        Name = "傍晚时分",
                        Keywords = new List<string>
                        {
                            "evening", "sunset", "dusk", "twilight", "nightfall",
                            "dinner", "supper", "meal", "family", "friend", "gather",
                            "relax", "rest", "unwind", "recreation", "entertainment",
                            "walk", "stroll", "park", "street", "view", "scene",
                            "light", "lamp", "candle", "star", "moon", "sky",
                            "傍晚", "日落", "黄昏", "暮色", "夜幕降临",
                            "晚餐", "正餐", "家庭", "朋友", "聚会",
                            "放松", "休息", "消遣", "娱乐", "散步",
                            "漫步", "公园", "街道", "景色", "风景",
                            "灯光", "灯", "蜡烛", "星星", "月亮", "天空"
                        },
                        RelatedTables = new List<string> { "CET4_1", "CET4_3" },
                        Description = "傍晚时分，为您推送晚间相关词汇"
                    }
                },
                {
                    ScenarioType.Night,
                    new ScenarioWordConfig
                    {
                        Scenario = ScenarioType.Night,
                        Name = "夜晚休息",
                        Keywords = new List<string>
                        {
                            "night", "dark", "sleep", "bed", "dream", "rest",
                            "relax", "tired", "exhausted", "bedtime", "midnight",
                            "insomnia", "nap", "snooze", "yawn", "stretch",
                            "blanket", "pillow", "sheet", "mattress", "room",
                            "quiet", "silence", "peaceful", "calm", "still",
                            "夜晚", "黑暗", "睡觉", "床", "梦", "休息",
                            "放松", "疲倦", "疲惫", "就寝时间", "午夜",
                            "失眠", "小睡", "打盹", "打哈欠", "伸展",
                            "毯子", "枕头", "床单", "床垫", "房间",
                            "安静", "寂静", "宁静", "平静", "静止"
                        },
                        RelatedTables = new List<string> { "CET4_1", "CET4_3" },
                        Description = "夜深了，为您推送休息相关词汇"
                    }
                },
                {
                    ScenarioType.Weekend,
                    new ScenarioWordConfig
                    {
                        Scenario = ScenarioType.Weekend,
                        Name = "周末休闲",
                        Keywords = new List<string>
                        {
                            "weekend", "saturday", "sunday", "holiday", "vacation",
                            "free", "time", "leisure", "relax", "enjoy", "fun",
                            "trip", "travel", "tour", "visit", "sightseeing",
                            "party", "gathering", "meeting", "friend", "family",
                            "hobby", "interest", "game", "sport", "activity",
                            "周末", "星期六", "星期日", "假期", "度假",
                            "空闲", "时间", "休闲", "放松", "享受", "乐趣",
                            "旅行", "旅游", "观光", "聚会", "朋友", "家庭",
                            "爱好", "兴趣", "游戏", "运动", "活动"
                        },
                        RelatedTables = new List<string> { "CET4_1", "CET6_1", "TOEFL_2" },
                        Description = "周末愉快！为您推送休闲相关词汇"
                    }
                },
                {
                    ScenarioType.Working,
                    new ScenarioWordConfig
                    {
                        Scenario = ScenarioType.Working,
                        Name = "工作时间",
                        Keywords = new List<string>
                        {
                            "work", "job", "career", "profession", "occupation",
                            "office", "workplace", "colleague", "boss", "manager",
                            "meeting", "conference", "presentation", "report", "document",
                            "email", "task", "project", "deadline", "schedule",
                            "busy", "busy", "productive", "efficient", "effective",
                            "working", "hours", "shift", "overtime", "break",
                            "工作", "职业", "事业", "专业", "行业",
                            "办公室", "工作场所", "同事", "老板", "经理",
                            "会议", "研讨会", "演示", "报告", "文档",
                            "电子邮件", "任务", "项目", "截止日期", "计划",
                            "忙碌", "高效", "有效", "工作时间", "加班", "休息"
                        },
                        RelatedTables = new List<string> { "CET4_1", "CET6_1", "TOEFL_2", "IELTS_3" },
                        Description = "工作时间，为您推送工作相关词汇"
                    }
                },
                {
                    ScenarioType.General,
                    new ScenarioWordConfig
                    {
                        Scenario = ScenarioType.General,
                        Name = "通用词汇",
                        Keywords = new List<string>(),
                        RelatedTables = new List<string> { "CET4_1", "CET6_1", "GRE_2", "TOEFL_2", "IELTS_3" },
                        Description = "为您推送精选词汇"
                    }
                }
            };
        }

        public ScenarioWordConfig GetScenarioConfig(ScenarioType scenario)
        {
            if (_scenarioConfigs.TryGetValue(scenario, out var config))
            {
                return config;
            }
            return _scenarioConfigs[ScenarioType.General];
        }

        public List<Word> FilterWordsByScenario(List<Word> words, ScenarioType scenario, int count = 10)
        {
            var config = GetScenarioConfig(scenario);
            
            if (scenario == ScenarioType.General || config.Keywords.Count == 0)
            {
                return GetRandomWords(words, count);
            }

            var matchingWords = new List<Word>();
            var keywordLower = new List<string>();
            foreach (var kw in config.Keywords)
            {
                keywordLower.Add(kw.ToLower());
            }

            foreach (var word in words)
            {
                if (IsWordMatchingKeywords(word, keywordLower))
                {
                    matchingWords.Add(word);
                }
            }

            if (matchingWords.Count >= count)
            {
                return GetRandomWords(matchingWords, count);
            }

            var result = new List<Word>(matchingWords);
            var remaining = count - matchingWords.Count;
            
            var remainingWords = new List<Word>();
            foreach (var word in words)
            {
                if (!matchingWords.Contains(word))
                {
                    remainingWords.Add(word);
                }
            }

            result.AddRange(GetRandomWords(remainingWords, remaining));
            return result;
        }

        private bool IsWordMatchingKeywords(Word word, List<string> keywords)
        {
            string headWordLower = word.headWord?.ToLower() ?? "";
            string tranCNLower = word.tranCN?.ToLower() ?? "";
            string posLower = word.pos?.ToLower() ?? "";
            string sentenceLower = word.sentence?.ToLower() ?? "";
            string phraseLower = word.phrase?.ToLower() ?? "";

            foreach (var keyword in keywords)
            {
                if (headWordLower.Contains(keyword) ||
                    tranCNLower.Contains(keyword) ||
                    posLower.Contains(keyword) ||
                    sentenceLower.Contains(keyword) ||
                    phraseLower.Contains(keyword))
                {
                    return true;
                }
            }

            return false;
        }

        private List<Word> GetRandomWords(List<Word> words, int count)
        {
            if (words.Count <= count)
            {
                return new List<Word>(words);
            }

            var result = new List<Word>();
            var indices = new HashSet<int>();
            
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
    }

    public class ScenarioWordConfig
    {
        public ScenarioType Scenario { get; set; }
        public string Name { get; set; }
        public List<string> Keywords { get; set; }
        public List<string> RelatedTables { get; set; }
        public string Description { get; set; }
    }
}
