using System.Text;
using Newtonsoft.Json;
using Terraria;
using TerrariaApi.Server;
using TShockAPI;
using static Plugin.Plugin;
using static Plugin.Utils;

namespace Plugin;

internal class ITask
{
    // 条件文件存储目录
    public static readonly string CondDir = Path.Combine(MainPath, "任务条件");

    // 条件文件数据结构
    public class CondFileData
    {
        [JsonProperty("需要物品", Order = 1)]
        public Dictionary<int, int> NeedItem { get; set; } = new();
        [JsonProperty("奖励指令", Order = 2)]
        public HashSet<string> RewardCmd { get; set; } = new();
        [JsonProperty("描述", Order = 3)]
        public string Desc { get; set; } = "";
        [JsonProperty("进度限制", Order = 4)]
        public List<string> Process { get; set; } = new();
        [JsonProperty("进度参考", Order = 5)]
        public List<string>? Reference =
        [
            "0 无 | 1 克眼 | 2 史王 | 3 世吞 | 4克脑 | 5世吞或克脑 | 6 巨鹿 | 7 蜂王 | 8 骷髅王前 | 9 骷髅王后",
            "10 肉前 | 11 肉后 | 12 毁灭者 | 13 双子魔眼 | 14 机械骷髅王 | 15 世花 | 16 石巨人 | 17 史后 | 18 光女 | 19 猪鲨",
            "20 拜月 | 21 月总 | 22 哀木 | 23 南瓜王 | 24 尖叫怪 | 25 冰雪女王 | 26 圣诞坦克 | 27 火星飞碟 | 28 小丑",
            "29 日耀柱 | 30 星旋柱 | 31 星云柱 | 32 星尘柱 | 33 一王后 | 34 三王后 | 35 一柱后 | 36 四柱后",
            "37 哥布林 | 38 海盗 | 39 霜月 | 40 血月 | 41 雨天 | 42 白天 | 43 夜晚 | 44 大风天 | 45 万圣节 | 46 圣诞节 | 47 派对",
            "48 旧日一 | 49 旧日二 | 50 旧日三 | 51 醉酒种子 | 52 十周年 | 53 ftw种子 | 54 蜜蜂种子 | 55 饥荒种子",
            "56 颠倒种子 | 57 陷阱种子 | 58 天顶种子",
            "59 森林 | 60 丛林 | 61 沙漠 | 62 雪原 | 63 洞穴 | 64 海洋 | 65 地表 | 66 太空 | 67 地狱 | 68 神圣 | 69 蘑菇",
            "70 腐化 | 71 猩红 | 72 邪恶 | 73 地牢 | 74 墓地 | 75 蜂巢 | 76 神庙 | 77 沙尘暴 | 78 天空 | 79 微光",
            "80 满月 | 81 亏凸月 | 82 下弦月 | 83 残月 | 84 新月 | 85 娥眉月 | 86 上弦月 | 87 盈凸月"
        ];
    }

    // 任务完成状态（整个任务共享）
    public class CondState
    {
        [JsonProperty("完成状态")]
        public bool IsCompleted => PullTime.HasValue && PullCount > 0;
        [JsonProperty("上次提交玩家")]
        public string LastPullName { get; set; } = string.Empty;
        [JsonProperty("上次提交时间")]
        public DateTime? PullTime { get; set; } = null;
        [JsonProperty("完成次数")]
        public int PullCount { get; set; } = 0;
    }

    public class NpcData
    {
        [JsonProperty("怪物名", Order = 0)]
        public string Name { get; set; } = "";
        [JsonProperty("怪物ID", Order = 1)]
        public string Type { get; set; } = "";
        [JsonProperty("条件名", Order = 2)]
        public string TaskCond { get; set; } = "";  // 逗号分隔的条件文件名
        [JsonProperty("任务状态", Order = 3)]
        public CondState TaskState { get; set; } = new(); // 整个任务的完成状态
        [JsonProperty("封禁物品", Order = 4)]  // 新增字段：逗号分隔的物品ID
        public string BanItems { get; set; } = "";

        // 辅助方法：获取怪物名称列表
        public List<string> GetNameList()
        {
            if (string.IsNullOrWhiteSpace(Name))
                return new List<string>();
            return Name.Split(',')
                       .Select(s => s.Trim())
                       .Where(s => !string.IsNullOrEmpty(s))
                       .ToList();
        }

        // 辅助方法：获取怪物ID列表
        public List<int> GetTypeList()
        {
            if (string.IsNullOrWhiteSpace(Type))
                return new List<int>();
            return Type.Split(',')
                       .Select(s => s.Trim())
                       .Where(s => !string.IsNullOrEmpty(s))
                       .Select(s => int.TryParse(s, out int id) ? id : 0)
                       .Where(id => id > 0)
                       .ToList();
        }

        // 自动补全名称（基于Type生成）
        public void AutoFillName()
        {
            var ids = GetTypeList().Distinct().ToList(); // 先去重
            if (ids.Count > 0)
            {
                Name = string.Join(",", ids.Select(id => Lang.GetNPCNameValue(id)));
            }
        }

        // 获取条件文件名列表
        public List<string> GetTaskCondList()
        {
            if (string.IsNullOrWhiteSpace(TaskCond))
                return new List<string>();
            return TaskCond.Split(',')
                           .Select(s => s.Trim())
                           .Where(s => !string.IsNullOrEmpty(s))
                           .ToList();
        }

        // 设置条件文件名列表（无需同步状态）
        public void SetTaskCondList(List<string> list)
        {
            TaskCond = string.Join(",", list);
        }

        // 获取封禁物品ID列表
        public List<int> GetBanList()
        {
            if (string.IsNullOrWhiteSpace(BanItems))
                return new List<int>();
            return BanItems.Split(',')
                           .Select(s => s.Trim())
                           .Where(s => !string.IsNullOrEmpty(s))
                           .Select(s => int.TryParse(s, out int id) ? id : 0)
                           .Where(id => id > 0)
                           .ToList();
        }
    }

    #region 条件文件操作
    public static CondFileData LoadCondFile(string fileName)
    {
        if (!Directory.Exists(CondDir))
            Directory.CreateDirectory(CondDir);

        var path = Path.Combine(CondDir, fileName + ".json");
        if (!File.Exists(path))
            return new CondFileData();
        var json = File.ReadAllText(path);
        return JsonConvert.DeserializeObject<CondFileData>(json) ?? new CondFileData();
    }

    public static void SaveCondFile(string fileName, CondFileData data)
    {
        if (!Directory.Exists(CondDir))
            Directory.CreateDirectory(CondDir);

        var path = Path.Combine(CondDir, fileName + ".json");
        bool isNew = !File.Exists(path);
        if (!isNew)
        {
            // 不是新建文件，清除 Reference 避免重复写入
            data.Reference = null;
        }
        var json = JsonConvert.SerializeObject(data, Formatting.Indented);
        File.WriteAllText(path, json, Encoding.UTF8);
    }
    #endregion

    #region 主指令方法
    public static readonly string itk = "itk";
    public static readonly string Prem = "itask.ues";
    public static bool isAdmin(TSPlayer plr) => plr.HasPermission("itask.admin");
    public static bool InGame(TSPlayer plr)
    {
        if (!plr.RealPlayer)
        {
            plr.SendMessage($"请进入游戏后再使用{itk}指令", color);
            return false;
        }
        return true;
    }

    internal static void ITaskCmd(CommandArgs args)
    {
        var plr = args.Player;

        if (args.Parameters.Count == 0)
        {
            Help(plr);
            return;
        }

        if (args.Parameters.Count >= 1)
        {
            switch (args.Parameters[0].ToLower())
            {
                case "pr" when InGame(plr):
                    PullTask(plr);
                    break;

                case "if":
                    ShowInfo(plr);
                    break;

                case "ls":
                    int page = 1;
                    if (args.Parameters.Count > 1)
                    {
                        if (!int.TryParse(args.Parameters[1], out page) || page < 1)
                            page = 1; // 无效输入默认为第一页
                    }
                    ShowList(plr, page);
                    break;

                case "on" when isAdmin(plr):
                    ToggleTask(args, plr);
                    break;

                case "i" when isAdmin(plr):
                    EditItem(args, plr);
                    break;

                case "cd" when isAdmin(plr):
                    EditCond(args, plr);
                    break;

                case "rs" when isAdmin(plr):
                    ResetData(plr);
                    break;

                default:
                    Help(plr);
                    break;
            }
        }
    }
    #endregion

    #region 菜单指令
    private static void Help(TSPlayer plr)
    {
        var mess = new StringBuilder();
        if (plr.RealPlayer)
        {
            plr.SendMessage("\n[i:3455][c/AD89D5:任][c/D68ACA:务][c/DF909A:进][c/E5A894:度][i:3454] " +
                "[i:3456][C/F2F2C7:开发] [C/BFDFEA:by] [c/00FFFF:羽学] [i:3459]", color);
            mess.AppendLine($"/{itk} pr ——提交当前任务");
        }
        else
            plr.SendMessage("\n《任务进度锁》", color);

        mess.AppendLine($"/{itk} if ——查看当前任务");
        mess.AppendLine($"/{itk} ls ——任务列表(带索引)");

        if (isAdmin(plr))
        {
            mess.AppendLine($"/{itk} on 任务 ——切换任务完成状态");
            mess.AppendLine($"/{itk} i  条件 ——用手上物品改物品需求");
            mess.AppendLine($"/{itk} cd 任务 条件 ——添加/移除条件");
            mess.AppendLine($"/{itk} rs ——重置数据");
            mess.AppendLine("注：空值输入 on|i|cd 可列出索引表");
        }

        SendMess(plr, mess.ToString());
    }
    #endregion

    #region 提交任务
    private static void PullTask(TSPlayer plr)
    {
        // 获取全局最近一次提交时间（所有任务中最大的 PullTime）
        DateTime? LastTime = null;
        foreach (var tkTime in Config.LockList)
        {
            if (!tkTime.TaskState.PullTime.HasValue) continue;

            if (tkTime.TaskState.PullTime.Value > LastTime)
                LastTime = tkTime.TaskState.PullTime.Value;
        }

        // 全局冷却检查
        if (Config.PullCD > 0 && LastTime.HasValue)
        {
            var elapsed = (DateTime.Now - LastTime).Value.TotalSeconds;
            if (elapsed < Config.PullCD)
            {
                var remain = Config.PullCD - (int)elapsed;
                SendMess(plr, $"请等待 {GetTimeString(remain)} 后再提交任务");
                return;
            }
        }

        var taskData = Config.LockList
            .Select((task, idx) => new { task, taskIdx = idx + 1 })
            .FirstOrDefault(x => !x.task.TaskState.IsCompleted);

        if (taskData == null)
        {
            SendMess(plr, "当前没有可提交的任务");
            return;
        }

        var task = taskData.task;
        int taskIdx = taskData.taskIdx;
        var condList = task.GetTaskCondList();

        if (condList.Count == 0)
        {
            SendMess(plr, "当前任务没有设置任何条件");
            return;
        }

        var needMap = new Dictionary<int, int>();
        var cmdSet = new HashSet<string>();
        var descList = new List<string>();

        foreach (var condFile in condList)
        {
            var condData = LoadCondFile(condFile);
            // 进度限制检查：不满足进度则跳过该条件（视为未生效）
            if (condData.Process != null && condData.Process.Count > 0)
            {
                if (!CheckConds(condData.Process, plr.TPlayer))
                    continue; // 跳过不满足进度的条件
            }

            if (condData.NeedItem != null)
            {
                foreach (var need in condData.NeedItem)
                {
                    if (needMap.ContainsKey(need.Key))
                        needMap[need.Key] += need.Value;
                    else
                        needMap[need.Key] = need.Value;
                }
            }
            if (condData.RewardCmd != null)
            {
                foreach (var cmd in condData.RewardCmd)
                    cmdSet.Add(cmd);
            }
            if (!string.IsNullOrEmpty(condData.Desc))
                descList.Add(condData.Desc);
        }

        // 显示任务描述（如果有）
        if (descList.Count > 0)
            SendMess(plr, $"任务描述: {string.Join(" | ", descList)}");

        // 检查物品需求（若 needMap 为空则跳过物品扣除）
        if (needMap.Count > 0)
        {
            foreach (var need in needMap)
            {
                int count = 0;
                foreach (var item in plr.TPlayer.inventory)
                    if (!item.IsAir && item.type == need.Key && item.stack > 0)
                        count += item.stack;

                if (count < need.Value)
                {
                    SendMess(plr, $"缺少物品 {ItemIcon(need.Key, need.Value)}");
                    return;
                }
            }

            // 扣除物品
            foreach (var need in needMap)
            {
                int remaining = need.Value;
                for (int i = 0; i < plr.TPlayer.inventory.Length && remaining > 0; i++)
                {
                    var item = plr.TPlayer.inventory[i];
                    if (item != null && item.type == need.Key && item.stack > 0)
                    {
                        int take = Math.Min(item.stack, remaining);
                        item.stack -= take;
                        remaining -= take;
                        if (item.stack == 0)
                            item.TurnToAir();
                        plr.SendData(PacketTypes.PlayerSlot, "", plr.Index, i);
                    }
                }
            }
        }

        // 执行奖励指令（若 cmdSet 为空则跳过）
        if (cmdSet.Count > 0)
            DoCommand(plr, cmdSet);

        // 更新任务状态
        task.TaskState.PullTime = DateTime.Now;
        task.TaskState.PullCount++;
        task.TaskState.LastPullName = plr.Name;

        List<string> NpcNames = new();
        foreach (int npcType in task.GetTypeList())
        {
            if (Config.BossList.Contains(npcType)) continue;
            Config.BossList.Add(npcType);
            NpcNames.Add(Lang.GetNPCNameValue(npcType));
        }
        if (NpcNames.Count > 0)
            TSPlayer.All.SendMessage(TextGradient($"玩家 {plr.Name} 提交了任务 {taskIdx}，已解锁: {string.Join(", ", NpcNames)}"), color);

        Config.Write();
        SendMess(plr, $"任务 {taskIdx} 提交成功");
    }
    #endregion

    #region 列出任务(每页1个)
    private static void ShowList(TSPlayer plr, int page = 1)
    {
        if (Config.LockList.Count == 0)
        {
            SendMess(plr, "当前没有任何任务");
            return;
        }

        int total = Config.LockList.Count; // 每页一个任务，页数等于任务数
        if (page < 1 || page > total)
        {
            SendMess(plr, $"页码超出范围，有效页码 1 ~ {total}");
            return;
        }

        var task = Config.LockList[page - 1];
        if (string.IsNullOrEmpty(task.Name))
            task.AutoFillName();

        var sb = new StringBuilder();
        string displayName = string.Join(", ", task.GetNameList());
        string status = task.TaskState.IsCompleted ? "已完成" : "未完成";
        sb.AppendLine($"\n任务 {page}: 怪物 {displayName} | 状态: {status}");

        var condList = task.GetTaskCondList();
        if (condList.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("条件:");
            foreach (var condFile in condList)
            {
                var condData = LoadCondFile(condFile);
                string desc = string.IsNullOrEmpty(condData.Desc) ? "无描述" : condData.Desc;
                sb.AppendLine($"[{condFile}] 描述: {desc}");
            }
        }
        else
        {
            sb.AppendLine("无条件");
        }

        var banList = task.GetBanList();
        if (banList.Count > 0)
        {
            sb.AppendLine($"封禁物品:");
            sb.Append(FormatBanItems(banList, " "));
        }

        sb.AppendLine($"\n当前页 {page}/{total}，使用 /{itk} ls <页码> 翻页");
        SendMess(plr, sb.ToString());
    }
    #endregion

    #region 显示当前任务
    private static void ShowInfo(TSPlayer plr)
    {
        var taskData = Config.LockList
            .Select((task, idx) => new { task, taskIdx = idx + 1 })
            .FirstOrDefault(x => !x.task.TaskState.IsCompleted);

        if (taskData == null)
        {
            SendMess(plr, "当前没有进行中的任务");
            return;
        }

        var task = taskData.task;
        int taskIdx = taskData.taskIdx;
        var condList = task.GetTaskCondList();

        var sb = new StringBuilder();
        string monsterNames = string.Join(", ", task.GetNameList());
        sb.AppendLine($"怪物: {monsterNames}");
        sb.AppendLine($"当前任务 [{taskIdx}]");

        if (condList.Count == 0)
        {
            sb.AppendLine("该任务未设置任何条件文件");
        }
        else
        {
            bool anyActive = false;
            sb.AppendLine("包含以下条件：");
            foreach (var condFile in condList)
            {
                var condData = LoadCondFile(condFile);
                // 检查进度
                bool progressOk = (condData.Process == null || condData.Process.Count == 0 || CheckConds(condData.Process, plr.TPlayer));
                if (!progressOk) continue;

                anyActive = true;
                sb.AppendLine($"\n[{condFile}]");
                if (!string.IsNullOrEmpty(condData.Desc))
                    sb.AppendLine($"描述: {condData.Desc}");
            }
            if (!anyActive)
            {
                sb.AppendLine("\n当前无可用条件");
            }
        }

        // 显示封禁物品
        var banList = task.GetBanList();
        if (banList.Count > 0)
        {
            sb.AppendLine($"\n封禁物品:");
            sb.Append(FormatBanItems(banList, " "));
        }

        sb.AppendLine($"\n状态: 未完成");
        SendMess(plr, sb.ToString());
    }
    #endregion

    #region 格式化奖励指令（解析为物品图标或文字）
    public static string FormatRewardCmd(string cmd)
    {
        // 优先匹配配置中的前缀
        foreach (var alias in Config.RewardAliases)
        {
            if (cmd.StartsWith(alias.Key, StringComparison.OrdinalIgnoreCase))
                return alias.Value.Replace("{0}", "自己").Replace("{all}", "所有人");
        }

        string[] parts = cmd.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return cmd.Replace("{0}", "自己").Replace("{all}", "所有人");

        string first = parts[0].ToLower();
        int itemId = 0;
        int stack = 1;

        // 处理 /i 或 /item 或 i 或 item (无斜杠的情况)
        if (first == "/i" || first == "i" || first == "/item" || first == "item")
        {
            if (parts.Length >= 2 && int.TryParse(parts[1], out itemId))
            {
                if (parts.Length >= 3 && int.TryParse(parts[2], out stack))
                    stack = Math.Max(1, stack);
                return ItemIcon(itemId, stack);
            }
        }
        // 处理 /give 或 /g 或 give 或 g
        else if (first == "/give" || first == "give" || first == "/g" || first == "g")
        {
            if (parts.Length >= 3 && int.TryParse(parts[1], out itemId))
            {
                if (parts.Length >= 4 && int.TryParse(parts[3], out stack))
                    stack = Math.Max(1, stack);
                return ItemIcon(itemId, stack);
            }
        }
        return cmd.Replace("{0}", "自己").Replace("{all}", "所有人");
    }
    #endregion

    #region 格式化封禁物品行列
    private static string FormatBanItems(List<int> banList, string indent = "")
    {
        if (banList.Count == 0) return "";
        var sb = new StringBuilder();
        for (int i = 0; i < banList.Count; i++)
        {
            sb.Append($"{indent}{i + 1}.{ItemIcon(banList[i])} ");
            if ((i + 1) % 10 == 0)
                sb.AppendLine();
        }
        return sb.ToString();
    }
    #endregion

    #region 条件自动描述
    public static void AutoGenerateDesc(CondFileData condData)
    {
        if (condData == null) return;
        var sb = new StringBuilder();
        if (condData.NeedItem.Any())
        {
            sb.Append("需");
            sb.Append(string.Join(",", condData.NeedItem.Select(kv =>
                $"{kv.Value}个{Lang.GetItemNameValue(kv.Key)}({ItemIcon(kv.Key, kv.Value)})")));
        }
        if (condData.RewardCmd.Any())
        {
            if (sb.Length > 0) sb.Append(" | ");
            sb.Append("奖励");
            sb.Append(string.Join(" ", condData.RewardCmd.Select(FormatRewardCmd)));
        }
        if (condData.Process != null && condData.Process.Count > 0)
        {
            if (sb.Length > 0) sb.Append(" | ");
            sb.Append("进度:");
            sb.Append(string.Join(",", condData.Process));
        }
        condData.Desc = sb.ToString();
    }
    #endregion

    #region 切换任务状态
    private static void ToggleTask(CommandArgs args, TSPlayer plr)
    {
        if (args.Parameters.Count < 2)
        {
            ListTasks(plr);
            SendMess(plr, "用法: /itk on 任务索引");
            SendMess(plr, "解锁则锁定,锁定则解锁");
            return;
        }

        if (!int.TryParse(args.Parameters[1], out int tidx) || tidx < 1)
        {
            SendMess(plr, "任务索引必须是正整数");
            return;
        }

        var list = Config.LockList;
        if (tidx > list.Count)
        {
            SendMess(plr, $"任务索引超出范围，当前共有 {list.Count} 个任务");
            return;
        }

        var data = list[tidx - 1];
        var state = data.TaskState;

        if (state.IsCompleted)
        {
            state.PullTime = null;
            state.PullCount = 0;
            state.LastPullName = "";
            SendMess(plr, $"任务 {tidx} 已重置为未完成");
        }
        else
        {
            state.PullTime = DateTime.Now;
            state.PullCount++;
            state.LastPullName = plr.Name;
            SendMess(plr, $"任务 {tidx} 已强制设为完成");
        }

        // 更新BossList（基于所有任务的完成状态）
        bool allDone = data.TaskState.IsCompleted;
        List<string> names = new();
        if (allDone)
        {
            foreach (int npcType in data.GetTypeList())
            {
                if (!Config.BossList.Contains(npcType))
                {
                    Config.BossList.Add(npcType);
                    names.Add(Lang.GetNPCNameValue(npcType));
                }
            }
            if (names.Count > 0)
                SendMess(plr, $"任务 {tidx} 已完成，已解锁: {string.Join(", ", names)}");
        }
        else
        {
            foreach (int npcType in data.GetTypeList())
            {
                // 检查其他任务是否已完成该怪物
                bool stillUnlocked = Config.LockList.Any(t => t != data && t.GetTypeList().Contains(npcType) && t.TaskState.IsCompleted);
                if (!stillUnlocked && Config.BossList.Contains(npcType))
                {
                    Config.BossList.Remove(npcType);
                    names.Add(Lang.GetNPCNameValue(npcType));
                }
            }
            if (names.Count > 0)
                SendMess(plr, $"任务 {tidx} 未完成，已重新锁定: {string.Join(", ", names)}");
        }

        Config.Write();
    }
    #endregion

    #region 修改条件需求物品（修改条件文件）
    private static void EditItem(CommandArgs args, TSPlayer plr)
    {
        if (args.Parameters.Count < 2)
        {
            ListCondFiles(plr);
            SendMess(plr, "手持物品输入: /itk i 文件索引");
            SendMess(plr, "根据手持物品,存在则移除,不在则添加");
            return;
        }

        if (!int.TryParse(args.Parameters[1], out int fidx) || fidx < 1)
        {
            SendMess(plr, "文件索引必须是正整数");
            return;
        }

        var files = Directory.GetFiles(CondDir, "*.json")
                             .Select(Path.GetFileNameWithoutExtension)
                             .ToList();

        if (fidx > files.Count)
        {
            SendMess(plr, $"文件索引超出范围，可用文件数: {files.Count}");
            ListCondFiles(plr);
            return;
        }

        string? condFile = files[fidx - 1];
        if (condFile == null)
        {
            SendMess(plr, "未找到目标条件文件");
            return;
        }
        var condData = LoadCondFile(condFile);

        var held = plr.SelectedItem;
        if (held == null || held.type <= 0 || held.stack <= 0)
        {
            SendMess(plr, "请手持有效物品");
            return;
        }

        int itemType = held.type;
        if (condData.NeedItem.ContainsKey(itemType))
        {
            condData.NeedItem.Remove(itemType);
            SendMess(plr, $"已从条件文件 {condFile} 中移除物品 {ItemIcon(itemType)}");
        }
        else
        {
            condData.NeedItem[itemType] = held.stack;
            SendMess(plr, $"已向条件文件 {condFile} 添加物品 {ItemIcon(itemType, held.stack)}");
        }

        // 自动更新描述
        AutoGenerateDesc(condData);

        SaveCondFile(condFile, condData);
    }
    #endregion

    #region 修改条件文件
    private static void EditCond(CommandArgs args, TSPlayer plr)
    {
        if (args.Parameters.Count < 3)
        {
            ListTasks(plr);
            ListCondFiles(plr);
            SendMess(plr, "用法: /itk cd 任务索引 条件索引");
            SendMess(plr, "条件存在则移除,不在则添加");
            return;
        }

        if (!int.TryParse(args.Parameters[1], out int tidx) || tidx < 1 ||
            !int.TryParse(args.Parameters[2], out int fidx) || fidx < 1)
        {
            SendMess(plr, "任务索引和文件索引必须为正整数");
            return;
        }

        var files = Directory.GetFiles(CondDir, "*.json")
                             .Select(Path.GetFileNameWithoutExtension)
                             .ToList();

        if (fidx > files.Count)
        {
            SendMess(plr, $"文件索引超出范围，可用文件数: {files.Count}");
            ListCondFiles(plr);
            return;
        }

        string? target = files[fidx - 1];
        if (target == null)
        {
            SendMess(plr, "未找到目标条件文件");
            return;
        }

        if (tidx > Config.LockList.Count)
        {
            SendMess(plr, $"任务索引超出范围，当前共有 {Config.LockList.Count} 个任务");
            return;
        }

        var data = Config.LockList[tidx - 1];
        var condList = data.GetTaskCondList();

        if (condList.Contains(target))
        {
            condList.Remove(target);
            data.SetTaskCondList(condList);
            SendMess(plr, $"已从任务 {tidx} 中移除条件文件 {target}");
        }
        else
        {
            condList.Add(target);
            data.SetTaskCondList(condList);
            SendMess(plr, $"已向任务 {tidx} 添加条件文件 {target}");
        }

        Config.Write();
    }
    #endregion

    #region 列出任务列表
    private static void ListTasks(TSPlayer plr)
    {
        if (Config.LockList.Count == 0)
        {
            SendMess(plr, "当前没有任何任务");
            return;
        }
        var sb = new StringBuilder("任务列表：\n");
        for (int i = 0; i < Config.LockList.Count; i++)
        {
            var task = Config.LockList[i];
            string names = task.GetNameList().Any()
                ? string.Join(", ", task.GetNameList())
                : string.Join(", ", task.GetTypeList().Select(t => Lang.GetNPCNameValue(t)));
            string status = task.TaskState.IsCompleted ? "[已完成]" : "[未完成]";
            sb.AppendLine($"{i + 1}. {names} {status}");
        }
        SendMess(plr, sb.ToString());
    }
    #endregion

    #region 列出条件文件
    private static void ListCondFiles(TSPlayer plr)
    {
        if (!Directory.Exists(CondDir))
            Directory.CreateDirectory(CondDir);

        var files = Directory.GetFiles(CondDir, "*.json")
                             .Select(Path.GetFileNameWithoutExtension)
                             .ToList();

        if (files.Count == 0)
        {
            SendMess(plr, "条件文件目录为空");
            return;
        }

        var sb = new StringBuilder("可用条件文件：\n");
        for (int i = 0; i < files.Count; i++)
            sb.AppendLine($"{i + 1}. {files[i]}");

        SendMess(plr, sb.ToString());
    }
    #endregion

    #region 重置数据
    private static void ResetData(TSPlayer plr)
    {
        foreach (var data in Config.LockList)
        {
            data.TaskState.PullTime = null;
            data.TaskState.PullCount = 0;
            data.TaskState.LastPullName = "";
        }

        Config.BossList.Clear();
        Config.Write();
        SendMess(plr, "所有任务条件已重置");
    }
    #endregion

    #region 处理NPC生成方法
    public static void OnNpcAIUpdate(NpcAiUpdateEventArgs args)
    {
        var npc = args.Npc;
        var Handled = false;
        NpcHandled(npc, ref Handled);
        args.Handled = Handled;
    }

    public static void OnNpcStrike(NpcStrikeEventArgs args)
    {
        var npc = args.Npc;
        var Handled = false;
        NpcHandled(npc, ref Handled);
        args.Handled = Handled;
    }

    private static void NpcHandled(NPC? npc, ref bool Handled)
    {
        if (npc is null || !npc.active || npc.life <= 0 ||
            npc.townNPC || npc.SpawnedFromStatue || npc.netID == 488) return;

        if (Config.LockList is null || Config.LockList.Count == 0 ||
            Config.BossList.Contains(npc.type)) return;

        var data = Config.LockList.FirstOrDefault(d => d.GetTypeList().Contains(npc.type));
        if (data == null) return;

        if (string.IsNullOrEmpty(data.Name))
            data.AutoFillName();

        // 检查任务是否有生效的条件（无玩家，仅世界条件）
        if (!TaskHasActiveCondition(data, Main.player[npc.target]))
            return; // 无生效条件 → 允许生成

        npc.active = false;
        npc.type = 0;
        npc.netUpdate = true;
        TSPlayer.All.SendData(PacketTypes.NpcUpdate, "", npc.whoAmI);
        TSPlayer.All.SendMessage(TextGradient($"{npc.FullName} 因未完成任务禁止生成"), color);
        Handled = true;
    }
    #endregion

    #region 执行指令方法
    public static void DoCommand(TSPlayer plr, HashSet<string> cmds)
    {
        if (cmds is null || !cmds.Any()) return;

        if (!InGame(plr)) return;

        Group group = plr.Group;
        try
        {
            plr.Group = new SuperAdminGroup();
            foreach (var cmd in cmds)
            {
                string baseCmd = cmd.Replace("{0}", plr.Name);
                if (baseCmd.Contains("{all}"))
                {
                    var players = TShock.Players.Where(p => p != null && p.Active).ToList();
                    if (players.Count == 0) continue;

                    foreach (var target in players)
                    {
                        string finalCmd = baseCmd.Replace("{all}", target.Name);
                        Commands.HandleCommand(plr, finalCmd);
                    }
                }
                else
                {
                    Commands.HandleCommand(plr, baseCmd);
                }
            }
        }
        finally
        {
            plr.Group = group;
        }
    }
    #endregion

    #region 封禁物品方法
    internal static void OnPlayerSlot(object? sender, GetDataHandlers.PlayerSlotEventArgs e)
    {
        var plr = e.Player;
        if (plr is null || !plr.Active ||
            !plr.IsLoggedIn || isAdmin(plr)) return;

        // 获取所有未完成任务的封禁物品列表
        var banned = GetBanItems(plr);
        if (banned.Contains(e.Type))
        {
            TSPlayer.All.SendMessage(TextGradient($"{plr.Name} 持有 {ItemIcon(e.Type, e.Stack)},因任务进度限制已被清除"), color);
            e.Stack = 0;
            plr.SelectedItem.TurnToAir();
            plr.SendData(PacketTypes.PlayerSlot, "", plr.Index, e.Slot);
        }
    }

    internal static void OnItemDrop(object? sender, GetDataHandlers.ItemDropEventArgs e)
    {
        var plr = e.Player;
        if (plr is null || !plr.Active ||
            !plr.IsLoggedIn || isAdmin(plr)) return;

        // 获取所有未完成任务的封禁物品列表
        var banned = GetBanItems(plr);
        if (banned.Contains(e.Type))
        {
            TSPlayer.All.SendMessage(TextGradient($"{plr.Name} 试图扔出 {ItemIcon(e.Type, e.Stacks)},因任务进度限制已被阻止"), color);
            e.Handled = true;
            return;
        }
    }

    internal static void OnChestItemChange(object? sender, GetDataHandlers.ChestItemEventArgs e)
    {
        var plr = e.Player;
        if (plr is null || !plr.Active ||
            !plr.IsLoggedIn || isAdmin(plr)) return;

        // 获取所有未完成任务的封禁物品列表
        var banned = GetBanItems(plr);
        if (banned.Contains(e.Type))
        {
            TSPlayer.All.SendMessage(TextGradient($"{plr.Name} 试图将 {ItemIcon(e.Type, e.Stacks)} 放入箱子,因任务进度限制已被阻止"), color);
            e.Handled = true;
            return;
        }
    }

    private static HashSet<int> GetBanItems(TSPlayer plr)
    {
        var result = new HashSet<int>();
        foreach (var task in Config.LockList)
        {
            if (task.TaskState.IsCompleted) continue;

            // 仅当任务存在生效的条件时，才封禁物品
            if (TaskHasActiveCondition(task, plr.TPlayer))
            {
                foreach (var id in task.GetBanList())
                    result.Add(id);
            }
        }
        return result;
    }
    #endregion

    #region 检查任务是否有至少一个生效的条件（满足进度限制）
    private static bool TaskHasActiveCondition(NpcData task, Player? player = null)
    {
        var condList = task.GetTaskCondList();
        if (condList.Count == 0)
            return false; // 无条件文件，视为无生效条件

        foreach (var condFile in condList)
        {
            var condData = LoadCondFile(condFile);
            // 如果条件文件没有进度限制，视为始终生效
            if (condData.Process == null || condData.Process.Count == 0)
                return true;

            // 检查进度限制是否满足
            if (CheckConds(condData.Process, player))
                return true;
        }
        return false;
    } 
    #endregion
}