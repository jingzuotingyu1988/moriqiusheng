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

    /// v1.3.2 水C4：一次净水机日结的结果（界面/日报用）
    public class WaterPurifierDayResult
    {
        public int Machines;   // 参与净化的净水机数
        public int FilterUsed; // 消耗的滤芯份数
        public int DirtyUsed;  // 消耗的污水份数
        public int Purified;   // 净化出的净水份数
        public int NoFilter;   // 缺滤芯停机的台数
        public int NoDirty;    // 缺污水停机的台数
        public int Full;       // 仓库满没装下的台数

        public bool Any
        {
            get { return FilterUsed > 0 || Purified > 0 || NoFilter > 0 || NoDirty > 0 || Full > 0; }
        }
    }

    /// v1.3.2 水C5：单座水井今日状态（建造页场上建筑显示用）
    public class WaterWellStatus
    {
        public int Drawn;
        public int Clean;
        public int Dirty;
        public int Full;

        public bool Any { get { return Drawn > 0 || Full > 0; } }
    }

    /// v1.3.2 水C5：单台净水机今日状态（建造页场上建筑显示用）
    public class WaterPurifierStatus
    {
        public int Purified;
        public int FilterUsed;
        public bool NoFilter;
        public bool NoDirty;
        public bool Full;

        public bool Any { get { return Purified > 0 || NoFilter || NoDirty || Full; } }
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
        /// v1.3.2 水C4：净水机口径——建筑 id / 滤芯物品 / 每天滤芯数 / 每天最多净化污水数
        string PurifierBuildingId { get; }
        string PurifierFilterItemId { get; }
        int PurifierFilterPerDay { get; }
        int PurifierMaxDirtyPerDay { get; }
        /// v1.3.2 水C4：每天净化——每台净水机耗滤芯，把最多 N 份污水 1:1 变成净水；缺料/满仓记原因
        WaterPurifierDayResult RunPurifiers(BaseState baseState, Inventory store);
        /// v1.3.2 水C5：今日状态版本号（日结后变化，界面指纹用来刷新）
        int StatusVersion { get; }
        /// v1.3.2 水C5：某座水井今日抽水结果，未结算返回 null
        WaterWellStatus WellStatusOf(BuildingInstance inst);
        /// v1.3.2 水C5：某台净水机今日净化结果，未结算返回 null
        WaterPurifierStatus PurifierStatusOf(BuildingInstance inst);
    }

    public class WaterSystem : IWaterSystem
    {
        readonly WaterConfig _cfg;
        readonly Dictionary<string, ItemDef> _items = new Dictionary<string, ItemDef>();
        readonly Dictionary<BuildingInstance, WaterWellStatus> _wellStatus = new Dictionary<BuildingInstance, WaterWellStatus>();
        readonly Dictionary<BuildingInstance, WaterPurifierStatus> _purifierStatus = new Dictionary<BuildingInstance, WaterPurifierStatus>();
        int _statusVersion;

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

        public int StatusVersion { get { return _statusVersion; } }

        public WaterWellStatus WellStatusOf(BuildingInstance inst)
        {
            if (inst == null) return null;
            WaterWellStatus st;
            return _wellStatus.TryGetValue(inst, out st) ? st : null;
        }

        public WaterPurifierStatus PurifierStatusOf(BuildingInstance inst)
        {
            if (inst == null) return null;
            WaterPurifierStatus st;
            return _purifierStatus.TryGetValue(inst, out st) ? st : null;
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
                var ws = new WaterWellStatus();
                for (int k = 0; k < per; k++)
                {
                    string id = rng.NextDouble() < rate ? dirty : clean;
                    if (store.TryAdd(id, 1))
                    {
                        r.Drawn++;
                        ws.Drawn++;
                        if (id == dirty) { r.Dirty++; ws.Dirty++; }
                        else { r.Clean++; ws.Clean++; }
                    }
                    else { r.Full++; ws.Full++; }
                }
                _wellStatus[inst] = ws;
            }
            if (r.Wells > 0) _statusVersion++;
            return r;
        }

        public string PurifierBuildingId
        {
            get { return _cfg != null && !string.IsNullOrEmpty(_cfg.PurifierBuildingId) ? _cfg.PurifierBuildingId : "water_purifier"; }
        }

        public string PurifierFilterItemId
        {
            get { return _cfg != null && !string.IsNullOrEmpty(_cfg.PurifierFilterItemId) ? _cfg.PurifierFilterItemId : "cloth"; }
        }

        public int PurifierFilterPerDay
        {
            get { return _cfg != null && _cfg.PurifierFilterPerDay > 0 ? _cfg.PurifierFilterPerDay : 1; }
        }

        public int PurifierMaxDirtyPerDay
        {
            get { return _cfg != null && _cfg.PurifierMaxDirtyPerDay > 0 ? _cfg.PurifierMaxDirtyPerDay : 2; }
        }

        public WaterPurifierDayResult RunPurifiers(BaseState baseState, Inventory store)
        {
            var r = new WaterPurifierDayResult();
            if (baseState == null || store == null || baseState.Buildings == null) return r;

            string purifierId = PurifierBuildingId;
            string filterId = PurifierFilterItemId;
            string dirtyId = DirtyWaterId;
            string cleanId = CleanWaterId;
            int filterPer = PurifierFilterPerDay;
            int maxDirty = PurifierMaxDirtyPerDay;

            for (int i = 0; i < baseState.Buildings.Count; i++)
            {
                var inst = baseState.Buildings[i];
                if (inst == null || inst.Id != purifierId) continue;
                r.Machines++;
                var ps = new WaterPurifierStatus();

                if (store.Count(filterId) < filterPer)
                {
                    ps.NoFilter = true;
                    r.NoFilter++;
                    _purifierStatus[inst] = ps;
                    continue;
                }
                int dirtyAvail = store.Count(dirtyId);
                if (dirtyAvail <= 0)
                {
                    ps.NoDirty = true;
                    r.NoDirty++;
                    _purifierStatus[inst] = ps;
                    continue;
                }

                int take = dirtyAvail > maxDirty ? maxDirty : dirtyAvail;
                if (!store.TryRemove(filterId, filterPer))
                {
                    ps.NoFilter = true;
                    r.NoFilter++;
                    _purifierStatus[inst] = ps;
                    continue;
                }
                if (!store.TryRemove(dirtyId, take))
                {
                    store.TryAdd(filterId, filterPer);
                    ps.NoDirty = true;
                    r.NoDirty++;
                    _purifierStatus[inst] = ps;
                    continue;
                }

                if (store.TryAdd(cleanId, take))
                {
                    r.FilterUsed += filterPer;
                    r.DirtyUsed += take;
                    r.Purified += take;
                    ps.FilterUsed = filterPer;
                    ps.Purified = take;
                }
                else
                {
                    // 满仓：把滤芯和污水原样放回，停机不丢料
                    store.TryAdd(dirtyId, take);
                    store.TryAdd(filterId, filterPer);
                    r.Full++;
                    ps.Full = true;
                }
                _purifierStatus[inst] = ps;
            }
            if (r.Machines > 0) _statusVersion++;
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