// ============================================================
// 【域】Sim/Region   【锁】L1 未锁定
// 职责：区域规则。解锁条件、下一区域、通关判定。不碰场景、不碰存档。
// 对外接口：IRegionSystem
// 规矩：纯 C#（不许 using UnityEngine）；区域数值全部来自 regions.json。
// 一功能一文件：换场景/重建场地在 View/RegionWorld，本文件只管规则。
// ============================================================
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Region
{
    public interface IRegionSystem
    {
        List<RegionDef> All { get; }
        RegionDef DefOf(string regionId);
        RegionDef First { get; }

        /// 这片能不能进（UnlockAfter 为空，或它已经通关）
        bool IsUnlocked(RegionDef def, ICollection<string> clearedRegionIds);

        /// 通关条件（区域里填 0 的项用全局值兜底）
        int NeedResidents(RegionDef def, int global);
        int NeedBuildingTypes(RegionDef def, int global);
        float NeedFoodDays(RegionDef def, float global);

        /// 这片是否达标（居民 / 建筑种类 / 存粮，三样都要满足）
        bool IsCleared(BaseState baseState, Inventory store, RegionDef def, int globalResidents, int globalBuildings, float globalFoodDays);
    }

    public class RegionSystem : IRegionSystem
    {
        readonly List<RegionDef> _all = new List<RegionDef>();
        readonly Dictionary<string, RegionDef> _index = new Dictionary<string, RegionDef>();
        readonly Sim.Colony.IColonySystem _colony;

        public RegionSystem(RegionConfig cfg, Sim.Colony.IColonySystem colony)
        {
            _colony = colony;
            if (cfg == null || cfg.Regions == null) return;
            for (int i = 0; i < cfg.Regions.Count; i++)
            {
                var r = cfg.Regions[i];
                if (r == null || string.IsNullOrEmpty(r.Id) || _index.ContainsKey(r.Id)) continue;
                _all.Add(r);
                _index.Add(r.Id, r);
            }
        }

        public List<RegionDef> All { get { return _all; } }

        public RegionDef DefOf(string regionId)
        {
            if (string.IsNullOrEmpty(regionId)) return null;
            return _index.TryGetValue(regionId, out var def) ? def : null;
        }

        public RegionDef First { get { return _all.Count > 0 ? _all[0] : null; } }

        public bool IsUnlocked(RegionDef def, ICollection<string> clearedRegionIds)
        {
            if (def == null) return false;
            if (string.IsNullOrEmpty(def.UnlockAfter)) return true;
            if (clearedRegionIds == null) return false;
            return clearedRegionIds.Contains(def.UnlockAfter);
        }

        public int NeedResidents(RegionDef def, int global)
        {
            if (def == null || def.NeedResidents <= 0) return global;
            return def.NeedResidents;
        }

        public int NeedBuildingTypes(RegionDef def, int global)
        {
            if (def == null || def.NeedBuildingTypes <= 0) return global;
            return def.NeedBuildingTypes;
        }

        public float NeedFoodDays(RegionDef def, float global)
        {
            if (def == null || def.NeedFoodDays <= 0f) return global;
            return def.NeedFoodDays;
        }

        public bool IsCleared(BaseState baseState, Inventory store, RegionDef def,
                              int globalResidents, int globalBuildings, float globalFoodDays)
        {
            if (_colony == null || baseState == null || store == null) return false;
            return _colony.IsRegionCleared(baseState, store,
                NeedResidents(def, globalResidents),
                NeedBuildingTypes(def, globalBuildings),
                NeedFoodDays(def, globalFoodDays));
        }
    }
}
