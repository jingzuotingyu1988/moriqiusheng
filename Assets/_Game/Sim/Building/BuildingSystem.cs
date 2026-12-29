// ============================================================
// 【域】Sim/Building   【锁】L1 未锁定
// 职责：建造。校验材料、扣材料、写进据点状态。
// 对外接口：IBuildingSystem
// 注意：建造折扣来自书本（《简易工程》），通过 costMultiplier 注入，
//       本域不直接依赖 Books 域 —— 保持单向。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Building
{
    public interface IBuildingSystem
    {
        bool CanBuild(Inventory bag, string buildingId);
        bool Build(Inventory bag, BaseState baseState, string buildingId, float x, float z);
        bool CanPlaceAt(float x, float z);
        List<BuildingDef> AllBuildings { get; }

        BuildingDef DefOf(string buildingId);
        int MaxLevelOf(string buildingId);

        /// 从 currentLevel 升到 currentLevel+1 要哪些材料
        List<CostEntry> UpgradeCostOf(string buildingId, int currentLevel);
        bool CanUpgrade(Inventory bag, BaseState baseState, int index);
        bool Upgrade(Inventory bag, BaseState baseState, int index);

        /// 拆掉并返回能退回的材料（拆不了返回 null）
        List<CostEntry> Remove(BaseState baseState, int index);
    }

    public class BuildingSystem : IBuildingSystem
    {
        readonly List<BuildingDef> _all = new List<BuildingDef>();
        readonly Dictionary<string, BuildingDef> _index = new Dictionary<string, BuildingDef>();
        readonly Func<float> _costMultiplier;
        readonly IBuildPlacement _placement;

        public BuildingSystem(BuildingConfig cfg, Func<float> costMultiplier, IBuildPlacement placement = null)
        {
            _costMultiplier = costMultiplier ?? (() => 1f);
            _placement = placement ?? new AnyPlacement();
            if (cfg == null || cfg.Buildings == null) return;
            for (int i = 0; i < cfg.Buildings.Count; i++)
            {
                var b = cfg.Buildings[i];
                if (b == null || string.IsNullOrEmpty(b.Id) || _index.ContainsKey(b.Id)) continue;
                _all.Add(b);
                _index.Add(b.Id, b);
            }
        }

        public List<BuildingDef> AllBuildings { get { return _all; } }

        int NeedCount(int raw)
        {
            if (raw <= 0) return 0;
            int n = (int)Math.Ceiling(raw * _costMultiplier());
            return n < 1 ? 1 : n;
        }

        public bool CanBuild(Inventory bag, string buildingId)
        {
            if (bag == null || !_index.TryGetValue(buildingId, out var b)) return false;
            if (b.Cost == null) return true;
            for (int i = 0; i < b.Cost.Count; i++)
                if (bag.Count(b.Cost[i].Id) < NeedCount(b.Cost[i].Count)) return false;
            return true;
        }

        public bool CanPlaceAt(float x, float z)
        {
            return _placement.CanPlace(x, z);
        }

        public BuildingDef DefOf(string buildingId)
        {
            if (string.IsNullOrEmpty(buildingId)) return null;
            return _index.TryGetValue(buildingId, out var def) ? def : null;
        }

        public int MaxLevelOf(string buildingId)
        {
            var def = DefOf(buildingId);
            if (def == null) return 1;
            return def.MaxLevel < 1 ? 1 : def.MaxLevel;
        }

        public List<CostEntry> UpgradeCostOf(string buildingId, int currentLevel)
        {
            var def = DefOf(buildingId);
            var result = new List<CostEntry>();
            if (def == null || def.Cost == null) return result;

            int level = currentLevel < 1 ? 1 : currentLevel;
            float k = def.UpgradeCostMultiplier > 0f ? def.UpgradeCostMultiplier : 1f;

            for (int i = 0; i < def.Cost.Count; i++)
            {
                CostEntry c = def.Cost[i];
                if (c == null || string.IsNullOrEmpty(c.Id) || c.Count <= 0) continue;
                int need = (int)Math.Ceiling(c.Count * k * level);
                if (need < 1) need = 1;
                result.Add(new CostEntry { Id = c.Id, Count = need });
            }
            return result;
        }

        public bool CanUpgrade(Inventory bag, BaseState baseState, int index)
        {
            if (bag == null || baseState == null) return false;
            if (index < 0 || index >= baseState.Buildings.Count) return false;

            var inst = baseState.Buildings[index];
            if (inst.Level >= MaxLevelOf(inst.Id)) return false;

            var cost = UpgradeCostOf(inst.Id, inst.Level);
            for (int i = 0; i < cost.Count; i++)
                if (bag.Count(cost[i].Id) < cost[i].Count) return false;
            return true;
        }

        public bool Upgrade(Inventory bag, BaseState baseState, int index)
        {
            if (!CanUpgrade(bag, baseState, index)) return false;

            var inst = baseState.Buildings[index];
            var cost = UpgradeCostOf(inst.Id, inst.Level);

            for (int i = 0; i < cost.Count; i++)
                bag.TryRemove(cost[i].Id, cost[i].Count);

            inst.Level++;
            return true;
        }

        public List<CostEntry> Remove(BaseState baseState, int index)
        {
            if (baseState == null || index < 0 || index >= baseState.Buildings.Count) return null;

            var inst = baseState.Buildings[index];
            var def = DefOf(inst.Id);
            var refund = new List<CostEntry>();

            // 拆解退回一半材料（向下取整），升过级的按等级多退一点
            if (def != null && def.Cost != null)
            {
                int level = inst.Level < 1 ? 1 : inst.Level;
                for (int i = 0; i < def.Cost.Count; i++)
                {
                    CostEntry c = def.Cost[i];
                    if (c == null || string.IsNullOrEmpty(c.Id) || c.Count <= 0) continue;
                    int back = (c.Count * level) / 2;
                    if (back > 0) refund.Add(new CostEntry { Id = c.Id, Count = back });
                }
            }

            baseState.Buildings.RemoveAt(index);
            return refund;
        }

        public bool Build(Inventory bag, BaseState baseState, string buildingId, float x, float z)
        {
            if (baseState == null || !CanBuild(bag, buildingId)) return false;
            if (!_placement.CanPlace(x, z)) return false;
            var b = _index[buildingId];

            if (b.Cost != null)
                for (int i = 0; i < b.Cost.Count; i++)
                    bag.TryRemove(b.Cost[i].Id, NeedCount(b.Cost[i].Count));

            baseState.Buildings.Add(new BuildingInstance(buildingId, x, z));
            return true;
        }
    }
}
