// ============================================================
// 【域】Sim/Water   【锁】新建区，未锁定（v1.3.0 水A1）
// 职责：水系统基础口径——哪件是污水、哪件是净水、污水能不能净化、能不能直饮。
// 规矩：纯 C#（不许 using UnityEngine）；物品 id 与净化开关全部来自 water.json / items.json。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Water
{
    public enum WaterActivity { Sprint, Melee, Shoot, Search }

    /// v1.3.2 水C2：一次水井日结的结果（界面/日报用）
    public class WaterWellDayResult
    {
        public int Wells;   // 参与抽水的水井数
        public int Drawn;   // 实际装进仓库的份数（净水 + 污水）
        public int Clean;   // 抽到的净水份数
        public int Dirty;   // 抽到的污水份数
        public int Full;    // 仓库满没装下的份数

        public bool Any { get { return Drawn > 0 || Full > 0; } }
    }

    public interface IWaterSystem
    {
        string CleanWaterId { get; }
        string DirtyWaterId { get; }
        /// 这件是不是污水
        bool IsDirtyWater(string itemId);
        /// 这件能不能净化成净水（当前只有污水可以）
        bool CanPurify(string itemId);
        /// 这件能不能直接喝（污水不行，只有带口渴恢复的净水类可以）
        bool CanDrinkDirectly(string itemId);
        /// v1.3.0 水A2：每日保底配给——背包和仓库都没有净水时补 1 份到背包；已有就不补
        int TryDailyRation(Inventory bag, Inventory warehouse);
        /// v1.3.0 水A3：活动口渴——按动作类型和数量算额外口渴（跑步按秒，其余按次）
        float ActivityThirstCost(WaterActivity activity, float amount);
        /// v1.3.0 水A3：把活动口渴扣到玩家身上，返回实际扣掉的数值
        float ApplyActivityThirst(PlayerState player, WaterActivity activity, float amount);
        /// v1.3.2 水C2：水井口径——建筑 id / 每天抽水份数 / 每份出污水的概率
        string WellBuildingId { get; }
        int WellDrawPerDay { get; }
        float WellPollutionRate { get; }
        /// v1.3.2 水C2：每天抽水——每座水井逐份按污染率出污水或净水，放进仓库
        WaterWellDayResult DrawWells(BaseState baseState, Inventory store, Random rng);
    }

    public class WaterSystem : IWaterSystem
    {
        readonly WaterConfig _cfg;
        readonly Dictionary<string, ItemDef> _items = new Dictionary<string, ItemDef>();

        public WaterSystem(WaterConfig cfg, ItemConfig items)
        {
            _cfg = cfg;
            if (items != null && items.Items != null)
            {
                for (int i = 0; i < items.Items.Count; i++)
                {
                    var d = items.Items[i];
                    if (d != null && !string.IsNullOrEmpty(d.Id)) _items[d.Id] = d;
                }
            }
        }

        public string CleanWaterId
        {
            get { return _cfg != null && !string.IsNullOrEmpty(_cfg.CleanWaterId) ? _cfg.CleanWaterId : "water"; }
        }

        public string DirtyWaterId
        {
            get { return _cfg != null && !string.IsNullOrEmpty(_cfg.DirtyWaterId) ? _cfg.DirtyWaterId : "dirty_water"; }
        }

        public bool IsDirtyWater(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && itemId == DirtyWaterId;
        }

        public bool CanPurify(string itemId)
        {
            return IsDirtyWater(itemId) &&
                   (_cfg == null || _cfg.DirtyWaterPurifiable) &&
                   !string.IsNullOrEmpty(CleanWaterId);
        }

        public bool CanDrinkDirectly(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || IsDirtyWater(itemId)) return false;
            ItemDef d;
            return _items.TryGetValue(itemId, out d) && d != null && d.ThirstRestore > 0f;
        }

        public int TryDailyRation(Inventory bag, Inventory warehouse)
        {
            if (_cfg == null || _cfg.DailyRation <= 0 || bag == null) return 0;
            string id = CleanWaterId;
            if (bag.Count(id) > 0) return 0;
            if (warehouse != null && warehouse.Count(id) > 0) return 0;
            int added = 0;
            for (int i = 0; i < _cfg.DailyRation; i++)
            {
                if (!bag.TryAdd(id, 1)) break;
                added++;
            }
            return added;
        }

        public string WellBuildingId
        {
            get { return _cfg != null && !string.IsNullOrEmpty(_cfg.WellBuildingId) ? _cfg.WellBuildingId : "water_well"; }
        }

        public int WellDrawPerDay
        {
            get { return _cfg != null && _cfg.WellDrawPerDay > 0 ? _cfg.WellDrawPerDay : 2; }
        }

        public float WellPollutionRate
        {
            get
            {
                float v = _cfg != null ? _cfg.WellPollutionRate : 0.5f;
                if (float.IsNaN(v)) return 0.5f;
                if (v < 0f) return 0f;
                if (v > 1f) return 1f;
                return v;
            }
        }

        public WaterWellDayResult DrawWells(BaseState baseState, Inventory store, Random rng)
        {
            var r = new WaterWellDayResult();
            if (baseState == null || store == null || baseState.Buildings == null) return r;
            if (rng == null) rng = new Random();
            int per = WellDrawPerDay;
            if (per <= 0) return r;

            string clean = CleanWaterId;
            string dirty = DirtyWaterId;
            float rate = WellPollutionRate;
            for (int i = 0; i < baseState.Buildings.Count; i++)
            {
                var inst = baseState.Buildings[i];
                if (inst == null || inst.Id != WellBuildingId) continue;
                r.Wells++;
                for (int k = 0; k < per; k++)
                {
                    string id = rng.NextDouble() < rate ? dirty : clean;
                    if (store.TryAdd(id, 1))
                    {
                        r.Drawn++;
                        if (id == dirty) r.Dirty++;
                        else r.Clean++;
                    }
                    else r.Full++;
                }
            }
            return r;
        }

        public float ActivityThirstCost(WaterActivity activity, float amount)
        {
            if (_cfg == null || _cfg.ActivityThirst == null || amount <= 0f) return 0f;
            ActivityThirstConfig a = _cfg.ActivityThirst;
            switch (activity)
            {
                case WaterActivity.Sprint: return a.SprintPerSecond * amount;
                case WaterActivity.Melee: return a.MeleePerSwing * amount;
                case WaterActivity.Shoot: return a.ShootPerShot * amount;
                case WaterActivity.Search: return a.SearchPerAction * amount;
                default: return 0f;
            }
        }

        public float ApplyActivityThirst(PlayerState player, WaterActivity activity, float amount)
        {
            if (player == null || player.IsDead) return 0f;
            float cost = ActivityThirstCost(activity, amount);
            if (cost <= 0f) return 0f;
            player.Apply(0f, -cost, 0f, 0f);
            return cost;
        }
    }
}