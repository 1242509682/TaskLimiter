using Newtonsoft.Json;
using Terraria.ID;
using static Plugin.ITask;
using static Plugin.Plugin;

namespace Plugin;

internal class Configuration
{
    #region 配置项成员
    [JsonProperty("插件开关", Order = 0)]
    public bool Enabled { get; set; } = true;
    [JsonProperty("提交冷却秒数", Order = 1)]
    public int PullCD { get; set; } = 1800;
    [JsonProperty("奖励指令别名", Order = 2)]
    public Dictionary<string, string> RewardAliases { get; set; } = new();
    [JsonProperty("已解锁NPC", Order = 3)]
    public List<int> BossList { get; set; } = new();
    [JsonProperty("进度限制表", Order = 4)]
    public List<NpcData> LockList { get; set; } = new();
    #endregion

    #region 预设参数方法
    public void SetDefault()
    {
        RewardAliases = new Dictionary<string, string>
        {
            ["/bank add"] = "增加EC经验值",
        };
        Dictionary<string, CondFileData> conds = SetConds();

        foreach (var kv in conds)
            SaveCondFile(kv.Key, kv.Value);

        LockList = SetTasks();
    }
    #endregion

    #region 设置默认条件方法
    private static Dictionary<string, CondFileData> SetConds()
    {
        // 创建多个条件文件
        var DefaultTasks = new Dictionary<string, CondFileData>
        {
            ["凝胶需求"] = new CondFileData
            {
                NeedItem = new Dictionary<int, int>
                {
                    { ItemID.Gel, 200 }
                },
                RewardCmd = new HashSet<string> { "/give 74 {0} 1" },
            },

            ["铜矿需求"] = new CondFileData
            {
                NeedItem = new Dictionary<int, int>
                {
                    { ItemID.CopperOre, 50 },
                },
                RewardCmd = new HashSet<string> { "/give 71 {0} 1" },
            },

            ["铂金币奖励"] = new CondFileData
            {
                NeedItem = new Dictionary<int, int>
                {
                    { ItemID.Gel, 400 },
                },
                RewardCmd = new HashSet<string> { "/give 74 {all} 5" },
            },

            ["天顶需求"] = new CondFileData
            {
                NeedItem = new Dictionary<int, int>
                {
                    { ItemID.MechanicalEye, 1 }, // 机械魔眼
                    { ItemID.MechanicalWorm, 1 }, // 机械蠕虫
                    { ItemID.MechanicalSkull, 1 }, // 机械骷髅头
                },
                RewardCmd = new HashSet<string> { "/give 5334 {all} 1" },
                Process = new List<string>() { "天顶" }
            },

            ["眼球需求"] = new CondFileData
            {
                NeedItem = new Dictionary<int, int>
                {
                    { ItemID.Lens, 30 }
                },
                RewardCmd = new HashSet<string> { "/give 74 {0} 2" },
            },

            ["先来个简单的热热身"] = new CondFileData
            {
                NeedItem = new Dictionary<int, int>
                {
                    { ItemID.StoneBlock, 500 },
                    { ItemID.Daybloom, 20 },
                    { ItemID.BlinkrootSeeds, 20 }
                },
                RewardCmd = new HashSet<string>
                {
                    "/give 188 {all} 30"
                },
            },

            ["美味又易燃"] = new CondFileData
            {
                NeedItem = new Dictionary<int, int>
                {
                    { ItemID.Gel, 300 },
                    { ItemID.Mushroom, 30 },
                    { ItemID.DemonTorch, 330 }
                },
                RewardCmd = new HashSet<string>
                {
                    "/give 560 {0} 5",
                    "/give 1309 {all} 1",
                    "/give 73 {all} 20",
                    "/give 1774 {all} 15",
                    "/give 1869 {all} 20"
                },
            },

            ["动物园"] = new CondFileData
            {
                NeedItem = new Dictionary<int, int>
                {
                    { ItemID.Bunny, 20 },
                    { ItemID.Penguin, 20 },
                    { ItemID.Grubby, 20 },
                    { ItemID.Owl, 20 },
                    { ItemID.Goldfish, 20 },
                    { ItemID.Scorpion, 20 },
                    { ItemID.KingSlimePetItem, 1 }
                },
                RewardCmd = new HashSet<string>
                {
                    "/give 2675 {all} 15",
                    "/give 2895 {0} 2",
                    "/give 2891 {0} 2",
                    "/give 4340 {0} 2",
                    "/give 2893 {all} 2",
                    "/give 4362 {0} 2",
                    "/give 4419 {all} 2"
                },
            },

            ["凝视"] = new CondFileData
            {
                NeedItem = new Dictionary<int, int>
                {
                    { ItemID.Lens, 40 },
                    { ItemID.DemonEyeBanner, 50 }
                },
                RewardCmd = new HashSet<string>
                {
                    "/give 43 {0} 1",
                    "/give 256 {all} 1",
                    "/give 257 {all} 1",
                    "/give 258 {all} 1",
                    "/give 29 {all} 2"
                },
            },


            ["钓鱼大赛"] = new CondFileData
            {
                NeedItem = new Dictionary<int, int>
                {
                    { ItemID.Bass, 300 },
                    { ItemID.AtlanticCod, 30 }
                },
                RewardCmd = new HashSet<string>
                {
                    "/give 43 {0} 1",
                    "/give 256 {all} 1",
                    "/give 257 {all} 1",
                    "/give 258 {all} 1",
                    "/give 29 {all} 2"
                },
            },

        };

        return DefaultTasks;
    }
    #endregion

    #region 设置默认任务方法
    private static List<NpcData> SetTasks()
    {
        var DefaultTasck = new List<NpcData>
        {
            new NpcData  // 史莱姆王
            {
                Type = "50",
                TaskCond = "凝胶需求,铂金币奖励",  // 两个条件，用逗号分隔
                BanItems = "256, 257, 258, 2430, 3090, 3318",
                TaskState = new CondState()
            },

            new NpcData // 克苏鲁之眼
            {
                Type = "4",
                BanItems = "3097, 3319, 3262",
                TaskCond = "眼球需求",
                TaskState = new CondState()
            },

            new NpcData // 世界吞噬怪
            {
                Type = "13,14,15",
                BanItems = "100, 101, 102, 103, 3320, 3224",
                TaskCond = "",
                TaskState = new CondState()
            },

            new NpcData // 克苏鲁之脑
            {
                Type = "266,267",
                BanItems = "116, 117, 119, 120, 121, 122, 123, 124, 125, 127, 174, 175, 197, 231, 232, 233, 2365, 3266, 3267, 3268, 3809, 3810, 3813, 3817, 4821",
                TaskCond = "",
                TaskState = new CondState()
            },

            new NpcData // 蜂王
            {
                Type = "222",
                BanItems = "",
                TaskCond = "",
                TaskState = new CondState()
            },

            new NpcData // 骷髅王
            {
                Type = "35,36",
                TaskCond = "",
                BanItems = "",
                TaskState = new CondState()
            },

            new NpcData // 鹿角怪
            {
                Type = "668",
                TaskCond = "",
                BanItems = "",
                TaskState = new CondState()
            },

            new NpcData  // 肉山
            {
                Type = "113,114,115,116,117,118,119",
                TaskCond = "",
                BanItems = "",
                TaskState = new CondState()
            },

            new NpcData // 史莱姆皇后
            {
                Type = "657",
                TaskCond = "",
                BanItems = "",
                TaskState = new CondState()
            },

            new NpcData // 毁灭者
            {
                Type = "134,135,136",
                TaskCond = "天顶需求",
                BanItems = "",
                TaskState = new CondState()
            },

            new NpcData // 双子眼
            {
                Type = "125,126",
                TaskCond = "天顶需求",
                BanItems = "",
                TaskState = new CondState()
            },

            new NpcData // 机械骷髅王
            {
                Type = "127,128,129,130,131",
                TaskCond = "天顶需求",
                BanItems = "",
                TaskState = new CondState()
            },

            new NpcData // 世纪之花
            {
                Type = "262,263,264,265",
                TaskCond = "",
                BanItems = "",
                TaskState = new CondState()
            },

            new NpcData // 猪鲨
            {
                Type = "370",
                TaskCond = "",
                BanItems = "",
                TaskState = new CondState()
            },

            new NpcData // 光女
            {
                Type = "636",
                TaskCond = "",
                BanItems = "",
                TaskState = new CondState()
            },

            new NpcData // 石巨人
            {
                Type = "245,246",
                TaskCond = "",
                BanItems = "",
                TaskState = new CondState()
            },

            new NpcData // 双足翼龙
            {
                Type = "551",
                TaskCond = "",
                BanItems = "",
                TaskState = new CondState()
            },

            new NpcData // 拜月教
            {
                Type = "439",
                TaskCond = "",
                BanItems = "",
                TaskState = new CondState()
            },

            new NpcData // 月亮领主
            {
                Type = "397,398",
                TaskCond = "",
                BanItems = "",
                TaskState = new CondState()
            },

        };
        return DefaultTasck;
    }
    #endregion

    #region 读取与创建配置文件方法
    public void Write()
    {
        string json = JsonConvert.SerializeObject(this, Formatting.Indented);
        File.WriteAllText(Paths, json);
    }
    public static Configuration Read()
    {
        if (!File.Exists(Paths))
        {
            var NewConfig = new Configuration();
            NewConfig.SetDefault();
            NewConfig.Write();
            return NewConfig;
        }
        else
        {
            string jsonContent = File.ReadAllText(Paths);
            var config = JsonConvert.DeserializeObject<Configuration>(jsonContent)!;
            return config;
        }
    }
    #endregion
}