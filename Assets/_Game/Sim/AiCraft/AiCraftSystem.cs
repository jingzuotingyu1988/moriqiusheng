// ============================================================
// 【域】Sim/AiCraft   【锁】L1 未锁定
// 职责：把 AI 的草稿审成"能进游戏的物品 + 配方"。不合规就退回并说明原因。
// 对外接口：AiCraftSystem.Build
// 规矩：纯 C#；模型说的话一律不信，材料必须真实存在、数量必须在范围内、类别必须在白名单。
// 说明：这是"模型只出意图、系统做裁决"这条原则的第一个真实落地。
// ============================================================
using System.Collections.Generic;
using System.Text;
using Game.Core.Ai;
using Game.Core.Config;

namespace Game.Sim.AiCraft
{
    public class AiCraftResult
    {
        public bool Ok;
        public string Error;
        public ItemDef Item;
        public RecipeDef Recipe;
    }

    public class AiCraftSystem
    {
        public const int MaxNameLength = 12;
        public const int MaxCostKinds = 3;
        public const int MaxCostCount = 10;
        public const float MinWeight = 0.1f;
        public const float MaxWeight = 8f;

        static readonly string[] AllowedCategories = { "tool", "consume", "material" };

        readonly List<ItemDef> _items;

        public AiCraftSystem(ItemConfig cfg)
        {
            _items = cfg != null && cfg.Items != null ? cfg.Items : new List<ItemDef>();
        }

        public AiCraftResult Build(AiItemDraft draft)
        {
            var res = new AiCraftResult();

            if (draft == null) { res.Error = "草稿是空的"; return res; }

            string name = (draft.name ?? "").Trim();
            if (name.Length == 0) { res.Error = "AI 没给物品名"; return res; }
            if (name.Length > MaxNameLength) name = name.Substring(0, MaxNameLength);

            string cat = (draft.category ?? "").Trim().ToLowerInvariant();
            if (!IsAllowedCategory(cat)) { res.Error = "类别 " + cat + " 不在白名单（tool/consume/material）"; return res; }

            float weight = draft.weight;
            if (weight < MinWeight) weight = MinWeight;
            if (weight > MaxWeight) weight = MaxWeight;

            // ---- 审材料：一项都不能是 AI 自己编的 ----
            var cost = new List<CostEntry>();
            if (draft.cost != null)
            {
                for (int i = 0; i < draft.cost.Count && cost.Count < MaxCostKinds; i++)
                {
                    AiItemCost c = draft.cost[i];
                    if (c == null || string.IsNullOrEmpty(c.id)) continue;
                    if (FindItem(c.id) == null) continue;      // 表里没有的材料，直接丢

                    int count = c.count;
                    if (count < 1) count = 1;
                    if (count > MaxCostCount) count = MaxCostCount;

                    // 同一个材料出现两次就合并，避免"木头2+木头3"这种脏数据
                    bool merged = false;
                    for (int k = 0; k < cost.Count; k++)
                    {
                        if (cost[k].Id == c.id) { cost[k].Count += count; merged = true; break; }
                    }
                    if (!merged) cost.Add(new CostEntry { Id = c.id, Count = count });
                }
            }

            if (cost.Count == 0) { res.Error = "AI 给的材料表里一个都不存在，重试一次"; return res; }

            string id = "ai_" + Hash(name + "|" + CostKey(cost));

            res.Item = new ItemDef
            {
                Id = id,
                Name = name,
                Category = cat,
                Weight = weight
            };

            res.Recipe = new RecipeDef
            {
                Id = "r_" + id,
                Name = name,
                Cost = cost,
                OutputId = id,
                OutputCount = 1
            };

            res.Ok = true;
            return res;
        }

        /// 给界面看的一句话：这东西要什么材料
        public string CostText(RecipeDef r, System.Func<string, string> display)
        {
            if (r == null || r.Cost == null || r.Cost.Count == 0) return "无消耗";
            var sb = new StringBuilder();
            for (int i = 0; i < r.Cost.Count; i++)
            {
                if (i > 0) sb.Append("　");
                sb.Append(display(r.Cost[i].Id) + " x" + r.Cost[i].Count);
            }
            return sb.ToString();
        }

        ItemDef FindItem(string id)
        {
            for (int i = 0; i < _items.Count; i++)
                if (_items[i] != null && _items[i].Id == id) return _items[i];
            return null;
        }

        static bool IsAllowedCategory(string cat)
        {
            for (int i = 0; i < AllowedCategories.Length; i++)
                if (AllowedCategories[i] == cat) return true;
            return false;
        }

        static string CostKey(List<CostEntry> cost)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < cost.Count; i++) sb.Append(cost[i].Id + ":" + cost[i].Count + ";");
            return sb.ToString();
        }

        /// 简单稳定哈希（同输入同 id，方便存档去重）
        static string Hash(string s)
        {
            uint h = 2166136261u;
            for (int i = 0; i < s.Length; i++)
            {
                h ^= (uint)s[i];
                h *= 16777619u;
            }
            return h.ToString("x8");
        }
    }
}
