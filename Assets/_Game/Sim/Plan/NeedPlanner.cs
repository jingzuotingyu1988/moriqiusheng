// ============================================================
// 【域】Sim/Plan   【锁】L1 未锁定
// 职责：需求清单。把「所有配方 + 所有建筑」要什么、现在有多少、还差多少算出来。
// 对外接口：NeedPlanner（静态）
// 规矩：纯 C#（不许 using UnityEngine）；只给 id 和数量，中文名由界面层翻译；
//       这里不判断"能不能造"，只如实算账（判断留给 CraftingSystem / BuildingSystem）。
// ============================================================
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Plan
{
    /// 一样材料的账
    public class NeedLine
    {
        public string ItemId;
        public int Need;
        public int HaveBag;
        public int HaveStore;

        public int Have { get { return HaveBag + HaveStore; } }
        public int Gap { get { int g = Need - Have; return g < 0 ? 0 : g; } }
        public bool Enough { get { return Have >= Need; } }
    }

    /// 一个目标（一条配方 或 一种建筑）
    public class NeedEntry
    {
        public string Id;
        public string Kind;          // "craft" / "build"
        public string Title;         // 只用 id，界面自己翻译
        public List<NeedLine> Lines = new List<NeedLine>();
        public bool Enough;
        /// 现在这点料最多能造几个（按最缺的那样算）
        public int CanMake;
    }

    /// 缺口汇总的一行（"总共要捡什么"）
    public class GapLine
    {
        public string ItemId;
        public int Need;
        public int Have;
        public int Gap;
    }

    public static class NeedPlanner
    {
        /// 扫一遍所有配方和建筑，算出每一条的账
        public static List<NeedEntry> Build(RecipeConfig recipes, BuildingConfig buildings,
                                            Inventory bag, Inventory store)
        {
            var list = new List<NeedEntry>();

            if (recipes != null && recipes.Recipes != null)
                for (int i = 0; i < recipes.Recipes.Count; i++)
                {
                    var r = recipes.Recipes[i];
                    if (r == null) continue;
                    var e = FromCost("craft", r.Id, r.Id, r.Cost, bag, store);
                    if (e != null) list.Add(e);
                }

            if (buildings != null && buildings.Buildings != null)
                for (int i = 0; i < buildings.Buildings.Count; i++)
                {
                    var b = buildings.Buildings[i];
                    if (b == null) continue;
                    var e = FromCost("build", b.Id, b.Id, b.Cost, bag, store);
                    if (e != null) list.Add(e);
                }

            return list;
        }

        /// 单独算一条（升级用：成本是"基础配方 × 系数 × 当前等级"）
        public static NeedEntry FromCost(string kind, string id, string title,
                                         List<CostEntry> cost, Inventory bag, Inventory store)
        {
            if (cost == null || cost.Count == 0) return null;

            var e = new NeedEntry { Id = id, Kind = kind, Title = title, Enough = true };
            int canMake = int.MaxValue;

            for (int i = 0; i < cost.Count; i++)
            {
                var c = cost[i];
                if (c == null || string.IsNullOrEmpty(c.Id) || c.Count <= 0) continue;

                var line = new NeedLine
                {
                    ItemId = c.Id,
                    Need = c.Count,
                    HaveBag = bag != null ? bag.Count(c.Id) : 0,
                    HaveStore = store != null ? store.Count(c.Id) : 0
                };
                e.Lines.Add(line);

                if (!line.Enough) e.Enough = false;

                int can = line.Need > 0 ? line.Have / line.Need : 0;
                if (can < canMake) canMake = can;
            }

            if (e.Lines.Count == 0) return null;
            e.CanMake = e.Enough ? (canMake == int.MaxValue ? 0 : canMake) : 0;
            return e;
        }

        /// 把所有目标的材料合成一张"总共还要捡什么"的表，缺口大的排前面
        /// 口径：把每条链的用量加起来，减掉手上现有（背包 + 仓库），就是真要在外面找多少
        public static List<GapLine> AggregateGaps(List<NeedEntry> entries)
        {
            var map = new Dictionary<string, GapLine>();
            var order = new List<GapLine>();

            if (entries != null)
                for (int i = 0; i < entries.Count; i++)
                {
                    var e = entries[i];
                    if (e == null || e.Lines == null) continue;

                    for (int k = 0; k < e.Lines.Count; k++)
                    {
                        var l = e.Lines[k];
                        if (l == null || l.Need <= 0) continue;

                        GapLine g;
                        if (!map.TryGetValue(l.ItemId, out g))
                        {
                            g = new GapLine { ItemId = l.ItemId, Need = 0, Have = l.Have, Gap = 0 };
                            map[l.ItemId] = g;
                            order.Add(g);
                        }
                        g.Need += l.Need;
                    }
                }

            var result = new List<GapLine>();
            for (int i = 0; i < order.Count; i++)
            {
                var g = order[i];
                int gap = g.Need - g.Have;
                if (gap <= 0) continue;      // 够用就不列出来
                g.Gap = gap;
                result.Add(g);
            }

            // 缺口大的在前；一样大就按 id 排，保证顺序稳定（免得界面每帧跳）
            result.Sort(delegate (GapLine a, GapLine b)
            {
                if (b.Gap != a.Gap) return b.Gap - a.Gap;
                return string.Compare(a.ItemId, b.ItemId, System.StringComparison.Ordinal);
            });
            return result;
        }
    }
}
