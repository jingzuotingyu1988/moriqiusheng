// ============================================================
// 【域】Sim/Plan   【锁】L1 未锁定
// 职责：主线目标（新手引导用）。按 goals.json 一条条往下走，当前这条做完才推进下一条。
// 对外接口：IGoalSystem
// 规矩：纯 C#（不许 using UnityEngine）；目标内容全在配置里，代码不认识"水""灶台"这些字。
// 设计（v36）：沙盒最怕"不知道干啥"。目标只做一件事——把玩家从"活着"推到"能自给"，
//       每条都必须能从真实状态算出来（背包/仓库/建筑/居民/天数），不许靠"点过按钮"记账。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Plan
{
    /// 一条目标。Type 决定怎么判：
    ///   item      —— 背包 + 仓库里 TargetId 这件东西够 Count 个
    ///   item_any  —— TargetIds 里任意几件加起来够 Count 个（口粮这种有多种的）
    ///   building  —— 据点里 TargetId 这种建筑够 Count 座
    ///   residents —— 居民人数 >= Count
    ///   day       —— 活到第 Count 天
    ///   vehicle   —— 已经造过 TargetId 这辆车（v40：主线第二阶段要用）
    ///   region    —— TargetId 这片地已经解锁（能进去）
    ///   region_cleared —— TargetId 这片地已经稳定
    ///   spots_empty —— 累计翻空过几个搜刮点（v0.63：第一图"摸干净"用）
    ///   food_days   —— 仓库存粮够吃几天（v0.63：第一图"站住"用）
    ///   water       —— 仓库里有几份水
    [Serializable]
    public class GoalDef
    {
        public string Id;
        public string Title;
        public string Hint;
        public string Type = "item";
        public string TargetId = "";
        public string TargetIds = "";
        public int Count = 1;

        /// v40：这条做完给多少现金（0 = 不给）。主线第二阶段靠这个给"干活的理由"
        public int RewardCash;
    }

    [Serializable]
    public class GoalConfig
    {
        public List<GoalDef> Goals = new List<GoalDef>();
    }

    /// 算目标时需要的现场情况（不让目标系统自己去摸全局）
    public class GoalContext
    {
        public Inventory Bag;
        public Inventory Warehouse;
        public BaseState Base;
        public int Day = 1;

        // v40：造过哪些车 / 哪些区域已解锁 / 哪些区域已稳定（都是纯数据，不让目标系统去摸系统的系统）
        public List<string> VehiclesOwned;
        public List<string> RegionsUnlocked;
        public List<string> RegionsCleared;

        // v0.63：第一张图的主线要用——翻空过几个点、现在存粮够几天、仓库里几份水
        public int SpotsEmptied;
        public float FoodDays;
        public int WaterCount;
    }

    /// 一条目标的当前状态，界面直接拿去画
    public class GoalLine
    {
        public GoalDef Def;
        public bool Done;
        public int Have;
        public int Need;
        /// 有没有前置（前面还有没做完的）
        public bool Locked;
        public string ProgressText;
    }

    public interface IGoalSystem
    {
        int Count { get; }
        GoalLine Current(GoalContext ctx, int doneIndex);
        List<GoalLine> Lines(GoalContext ctx, int doneIndex);
        /// 往后推：当前这条做完了就前进，可能连跳好几条。返回新的 doneIndex
        int Evaluate(GoalContext ctx, int doneIndex, out List<GoalDef> justDone);
    }

    public class GoalSystem : IGoalSystem
    {
        readonly GoalConfig _cfg;

        public GoalSystem(GoalConfig cfg)
        {
            _cfg = cfg ?? new GoalConfig();
            if (_cfg.Goals == null) _cfg.Goals = new List<GoalDef>();
        }

        public int Count { get { return _cfg.Goals.Count; } }

        GoalDef DefAt(int i)
        {
            if (i < 0 || i >= _cfg.Goals.Count) return null;
            return _cfg.Goals[i];
        }

        /// 这条现在满足了吗？have/need 一并带出来
        void Measure(GoalDef d, GoalContext ctx, out int have, out int need)
        {
            have = 0;
            need = d != null && d.Count > 0 ? d.Count : 1;
            if (d == null || ctx == null) return;

            string type = string.IsNullOrEmpty(d.Type) ? "item" : d.Type;

            if (type == "item")
            {
                have = CountOf(ctx, d.TargetId);
            }
            else if (type == "item_any")
            {
                if (!string.IsNullOrEmpty(d.TargetIds))
                {
                    string[] ids = d.TargetIds.Split(',');
                    for (int i = 0; i < ids.Length; i++)
                    {
                        string id = ids[i].Trim();
                        if (id.Length > 0) have += CountOf(ctx, id);
                    }
                }
            }
            else if (type == "building")
            {
                have = ctx.Base != null ? ctx.Base.CountBuilding(d.TargetId) : 0;
            }
            else if (type == "residents")
            {
                have = ctx.Base != null ? ctx.Base.Residents.Count : 0;
            }
            else if (type == "day")
            {
                have = ctx.Day;
            }
            else if (type == "vehicle")
            {
                if (ctx.VehiclesOwned != null && !string.IsNullOrEmpty(d.TargetId))
                    for (int i = 0; i < ctx.VehiclesOwned.Count; i++)
                        if (ctx.VehiclesOwned[i] == d.TargetId) have++;
            }
            else if (type == "region")
            {
                if (ctx.RegionsUnlocked != null && !string.IsNullOrEmpty(d.TargetId)
                    && ctx.RegionsUnlocked.Contains(d.TargetId)) have = 1;
            }
            else if (type == "spots_empty")
            {
                have = ctx.SpotsEmptied;      // v0.63：翻空过几个点
            }
            else if (type == "food_days")
            {
                have = (int)Math.Floor(ctx.FoodDays > 0f ? ctx.FoodDays : 0f);   // v0.63：存粮够几天
            }
            else if (type == "water")
            {
                have = ctx.WaterCount;        // v0.63：仓库里几份水
            }
            else if (type == "region_cleared")
            {
                if (ctx.RegionsCleared != null && !string.IsNullOrEmpty(d.TargetId)
                    && ctx.RegionsCleared.Contains(d.TargetId)) have = 1;
            }
        }

        static int CountOf(GoalContext ctx, string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 0;
            int n = 0;
            if (ctx.Bag != null) n += ctx.Bag.Count(itemId);
            if (ctx.Warehouse != null) n += ctx.Warehouse.Count(itemId);
            return n;
        }

        public GoalLine Current(GoalContext ctx, int doneIndex)
        {
            var d = DefAt(doneIndex);
            if (d == null) return null;

            var line = new GoalLine { Def = d };
            int have, need;
            Measure(d, ctx, out have, out need);
            line.Have = have;
            line.Need = need;
            line.Done = have >= need;
            line.ProgressText = (need > 1 ? have + "/" + need : "");
            return line;
        }

        public List<GoalLine> Lines(GoalContext ctx, int doneIndex)
        {
            var list = new List<GoalLine>();
            for (int i = 0; i < _cfg.Goals.Count; i++)
            {
                var d = _cfg.Goals[i];
                if (d == null) continue;
                var line = new GoalLine { Def = d, Locked = i > doneIndex };
                if (i < doneIndex) { line.Done = true; line.Have = 1; line.Need = 1; }
                else if (i == doneIndex)
                {
                    int have, need;
                    Measure(d, ctx, out have, out need);
                    line.Have = have; line.Need = need; line.Done = have >= need;
                }
                list.Add(line);
            }
            return list;
        }

        public int Evaluate(GoalContext ctx, int doneIndex, out List<GoalDef> justDone)
        {
            justDone = new List<GoalDef>();
            int idx = doneIndex < 0 ? 0 : doneIndex;

            // 一次可能连跳好几条（比如一口气造了灶台又造了围墙）
            while (idx < _cfg.Goals.Count)
            {
                var d = _cfg.Goals[idx];
                if (d == null) { idx++; continue; }

                int have, need;
                Measure(d, ctx, out have, out need);
                if (have < need) break;

                justDone.Add(d);
                idx++;
            }
            return idx;
        }
    }
}
