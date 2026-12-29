// ============================================================
// 【域】Sim/Crafting   【锁】L1 未锁定
// 职责：合成。判断材料够不够、扣材料、给成品。
// 对外接口：ICraftingSystem
// 规矩：配方全部来自 recipes.json，代码里不许出现物品 id 字面量。
// v20：半成品链自检（不许 A 要 B、B 要 A，也不许三层以上）。
// ============================================================
using System.Collections.Generic;
using Game.Core.Appearance;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Crafting
{
    public interface ICraftingSystem
    {
        bool CanCraft(Inventory bag, string recipeId);
        bool Craft(Inventory bag, string recipeId);
        List<RecipeDef> AllRecipes { get; }
        bool AddRecipe(RecipeDef r);

        /// 半成品链自检：返回问题描述（空 = 没问题）。启动时调一次。
        List<string> CheckLoop();
        /// 这条配方产的是不是"半成品"（被别的配方/建筑当材料用）
        bool IsIntermediate(string itemId);
        /// v1.2.1 C2：这条配方是不是「缝补衣服」（走 60 秒现实倒计时）
        bool IsRepairRecipe(string recipeId);
        bool RepairInProgress { get; }
        float RepairRemaining { get; }
        /// 推进缝补倒计时；刚好完成时返回 true
        bool TickRepair(float dt);
    }

    public class CraftingSystem : ICraftingSystem
    {
        readonly List<RecipeDef> _all = new List<RecipeDef>();
        readonly Dictionary<string, RecipeDef> _index = new Dictionary<string, RecipeDef>();
        // 半成品判定：既要"有一条配方能造它"，又要"有东西要吃它"
        readonly HashSet<string> _produced = new HashSet<string>();
        readonly HashSet<string> _consumed = new HashSet<string>();
        readonly ClothRepairSystem _repair;

        public CraftingSystem(RecipeConfig cfg) : this(cfg, null) { }

        public CraftingSystem(RecipeConfig cfg, BuildingConfig buildings) : this(cfg, buildings, null) { }

        public CraftingSystem(RecipeConfig cfg, BuildingConfig buildings, ClothRepairSystem repair)
        {
            _repair = repair != null ? repair : new ClothRepairSystem();
            if (cfg != null && cfg.Recipes != null)
            {
                for (int i = 0; i < cfg.Recipes.Count; i++)
                {
                    var r = cfg.Recipes[i];
                    if (r == null || string.IsNullOrEmpty(r.Id) || _index.ContainsKey(r.Id)) continue;
                    _all.Add(r);
                    _index.Add(r.Id, r);
                    if (!string.IsNullOrEmpty(r.OutputId)) _produced.Add(r.OutputId);
                    AddConsumed(r.Cost);
                }
            }

            // 建筑成本也算"吃它"，否则只盖房用的半成品会被当成原料
            if (buildings != null && buildings.Buildings != null)
                for (int i = 0; i < buildings.Buildings.Count; i++)
                {
                    var b = buildings.Buildings[i];
                    if (b != null) AddConsumed(b.Cost);
                }
        }

        void AddConsumed(List<CostEntry> cost)
        {
            if (cost == null) return;
            for (int i = 0; i < cost.Count; i++)
                if (cost[i] != null && !string.IsNullOrEmpty(cost[i].Id)) _consumed.Add(cost[i].Id);
        }

        public List<RecipeDef> AllRecipes { get { return _all; } }

        /// 运行时加一条配方（AI 生成的、以后玩家自制的都走这里）
        public bool AddRecipe(RecipeDef r)
        {
            if (r == null || string.IsNullOrEmpty(r.Id) || _index.ContainsKey(r.Id)) return false;
            _all.Add(r);
            _index.Add(r.Id, r);
            return true;
        }

        /// 某个物品是不是被别的配方当材料用了（= 中间件 / 半成品）
        public bool IsIntermediate(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            return _produced.Contains(itemId) && _consumed.Contains(itemId);
        }

        /// 自检：只用配方表就能查，不需要物品表
        /// ① 互锁（A 要 B、B 要 A）② 三层以上（半成品的配方里还要半成品）
        public List<string> CheckLoop()
        {
            var problems = new List<string>();

            // 半成品 → 它配方里消耗的半成品
            var edge = new Dictionary<string, List<string>>();
            for (int i = 0; i < _all.Count; i++)
            {
                var r = _all[i];
                if (r == null || string.IsNullOrEmpty(r.OutputId)) continue;
                if (!IsIntermediate(r.OutputId)) continue;

                var deps = new List<string>();
                if (r.Cost != null)
                    for (int k = 0; k < r.Cost.Count; k++)
                    {
                        var c = r.Cost[k];
                        if (c == null || string.IsNullOrEmpty(c.Id)) continue;
                        if (!IsIntermediate(c.Id)) continue;
                        if (!deps.Contains(c.Id)) deps.Add(c.Id);
                        // 三层：半成品直接吃半成品
                        problems.Add("半成品叠了三层：" + r.OutputId + " 要用 " + c.Id + "（最多两层）");
                    }
                edge[r.OutputId] = deps;
            }

            // 互锁：DFS 找环
            var state = new Dictionary<string, int>();   // 0 未走 1 在栈上 2 走完
            foreach (var kv in edge)
            {
                if (FindCycle(kv.Key, edge, state, new List<string>(), problems)) break;
            }

            return problems;
        }

        static bool FindCycle(string node, Dictionary<string, List<string>> edge,
                              Dictionary<string, int> state, List<string> path, List<string> problems)
        {
            if (state.TryGetValue(node, out int st))
            {
                if (st == 1)
                {
                    problems.Add("半成品互锁：" + string.Join(" → ", path.ToArray()) + " → " + node);
                    return true;
                }
                return false;
            }

            state[node] = 1;
            path.Add(node);
            if (edge.TryGetValue(node, out var next))
                for (int i = 0; i < next.Count; i++)
                    if (FindCycle(next[i], edge, state, path, problems)) return true;
            path.RemoveAt(path.Count - 1);
            state[node] = 2;
            return false;
        }

        public bool CanCraft(Inventory bag, string recipeId)
        {
            if (bag == null || !_index.TryGetValue(recipeId, out var r)) return false;
            if (r.Cost != null)
                for (int i = 0; i < r.Cost.Count; i++)
                    if (bag.Count(r.Cost[i].Id) < r.Cost[i].Count) return false;
            if (IsRepairRecipe(recipeId))
                return _repair != null && _repair.CanStart(PlayerLook.State);
            return bag.CanAdd(r.OutputId, r.OutputCount);
        }

        public bool Craft(Inventory bag, string recipeId)
        {
            if (!CanCraft(bag, recipeId)) return false;
            var r = _index[recipeId];
            if (r.Cost != null)
                for (int i = 0; i < r.Cost.Count; i++)
                    bag.TryRemove(r.Cost[i].Id, r.Cost[i].Count);
            if (IsRepairRecipe(recipeId))
            {
                _repair.Begin();
                return true;
            }
            bag.TryAdd(r.OutputId, r.OutputCount);
            return true;
        }

        public bool IsRepairRecipe(string recipeId)
        {
            return recipeId == ClothRepairSystem.RecipeId;
        }

        public bool RepairInProgress { get { return _repair != null && _repair.InProgress; } }
        public float RepairRemaining { get { return _repair != null ? _repair.Remaining : 0f; } }

        public bool TickRepair(float dt)
        {
            return _repair != null && _repair.Tick(dt);
        }
    }
}
