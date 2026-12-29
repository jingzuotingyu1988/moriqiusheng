// ============================================================
// 【域】Sim/Loot   【锁】L1 未锁定
// 职责：搜刮掉落判定。★ 概率是这套游戏的核心手感，全部来自 loot.json。
// 对外接口：ILootSystem
// 规矩：随机必须带种子，便于复现 bug（同一个种子结果必须一样）。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;

namespace Game.Sim.Loot
{
    public struct LootDrop
    {
        public string Id;
        public int Count;
        public LootDrop(string id, int count) { Id = id; Count = count; }
    }

    public interface ILootSystem
    {
        /// 不带区域（= 按基础表原样）
        List<LootDrop> Roll(string spotId, int seed);

        /// 带区域：按 regions.json 里的 LootMods 改概率和数量
        List<LootDrop> Roll(string spotId, string regionId, int seed);

        LootSpot GetSpot(string spotId);
        List<LootSpot> AllSpots { get; }

        /// 给敌人掉落用：返回按区域调整后的概率
        float ChanceMul(string regionId, string itemId);

        /// 给敌人掉落用：返回按区域调整后的数量（至少 1 件，0 倍算不放）
        int CountMul(string regionId, string itemId, int baseCount);

        /// 数量倍率的原值（不取整），v32 界面算期望产出用
        float CountMulFloat(string regionId, string itemId);
    }

    public class LootSystem : ILootSystem
    {
        readonly List<LootSpot> _all = new List<LootSpot>();
        readonly Dictionary<string, LootSpot> _index = new Dictionary<string, LootSpot>();
        readonly Dictionary<string, Dictionary<string, RegionLootMod>> _mods =
            new Dictionary<string, Dictionary<string, RegionLootMod>>();

        public LootSystem(LootConfig cfg) : this(cfg, null) { }

        public LootSystem(LootConfig cfg, RegionConfig regions)
        {
            if (cfg != null && cfg.Spots != null)
            {
                for (int i = 0; i < cfg.Spots.Count; i++)
                {
                    var s = cfg.Spots[i];
                    if (s == null || string.IsNullOrEmpty(s.Id) || _index.ContainsKey(s.Id)) continue;
                    _all.Add(s);
                    _index.Add(s.Id, s);
                }
            }

            if (regions != null && regions.Regions != null)
            {
                for (int i = 0; i < regions.Regions.Count; i++)
                {
                    var r = regions.Regions[i];
                    if (r == null || string.IsNullOrEmpty(r.Id) || _mods.ContainsKey(r.Id)) continue;
                    var map = new Dictionary<string, RegionLootMod>();
                    if (r.LootMods != null)
                    {
                        for (int k = 0; k < r.LootMods.Count; k++)
                        {
                            var m = r.LootMods[k];
                            if (m == null || string.IsNullOrEmpty(m.ItemId) || map.ContainsKey(m.ItemId)) continue;
                            map.Add(m.ItemId, m);
                        }
                    }
                    _mods.Add(r.Id, map);
                }
            }
        }

        public float ChanceMul(string regionId, string itemId)
        {
            if (string.IsNullOrEmpty(regionId) || string.IsNullOrEmpty(itemId)) return 1f;
            if (!_mods.TryGetValue(regionId, out var map)) return 1f;
            return map.TryGetValue(itemId, out var m) && m.Chance > 0f ? m.Chance : 1f;
        }

        public int CountMul(string regionId, string itemId, int baseCount)
        {
            if (baseCount <= 0) return 0;
            float f = 1f;
            if (!string.IsNullOrEmpty(regionId) && !string.IsNullOrEmpty(itemId) &&
                _mods.TryGetValue(regionId, out var map) && map.TryGetValue(itemId, out var m) && m.Count > 0f)
                f = m.Count;

            int n = (int)System.Math.Floor(baseCount * f + 0.5f);   // 四舍五入
            if (n < 1) n = 1;                                      // 再少也留 1 件，别把掉落乘成 0
            return n;
        }

        public List<LootSpot> AllSpots { get { return _all; } }

        public LootSpot GetSpot(string spotId)
        {
            return _index.TryGetValue(spotId, out var s) ? s : null;
        }

        public List<LootDrop> Roll(string spotId, int seed)
        {
            return Roll(spotId, null, seed);
        }

        public List<LootDrop> Roll(string spotId, string regionId, int seed)
        {
            var result = new List<LootDrop>();
            if (!_index.TryGetValue(spotId, out var spot) || spot.Entries == null) return result;

            var rng = new System.Random(seed);
            for (int i = 0; i < spot.Entries.Count; i++)
            {
                var e = spot.Entries[i];
                if (e == null || string.IsNullOrEmpty(e.ItemId)) continue;

                float chance = e.Chance * ChanceMul(regionId, e.ItemId);
                if (chance > 1f) chance = 1f;
                if (rng.NextDouble() > chance) continue;

                // 数量：整段区间一起乘，矿区一次能扒出更多铁片
                int lo = (int)System.Math.Floor(e.Min * CountMulFloat(regionId, e.ItemId) + 0.5f);
                int hi = (int)System.Math.Floor(e.Max * CountMulFloat(regionId, e.ItemId) + 0.5f);
                if (lo < 1) lo = 1;
                if (hi < lo) hi = lo;
                int span = hi - lo + 1;
                int count = lo + rng.Next(0, span);
                if (count > 0) result.Add(new LootDrop(e.ItemId, count));
            }
            return result;
        }

        /// 数量倍率原值（不取整），统计和界面显示用
        public float CountMulFloat(string regionId, string itemId)
        {
            if (string.IsNullOrEmpty(regionId) || string.IsNullOrEmpty(itemId)) return 1f;
            if (!_mods.TryGetValue(regionId, out var map)) return 1f;
            if (!map.TryGetValue(itemId, out var m)) return 1f;
            return m.Count > 0f ? m.Count : 1f;
        }
    }
}
