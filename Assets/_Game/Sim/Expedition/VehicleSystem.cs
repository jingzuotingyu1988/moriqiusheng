// ============================================================
// 【域】Sim/Expedition   【锁】L1 未锁定
// 职责：采集队的车。车决定"一趟最多带回多少公斤 / 每天烧多少油 / 怕不怕怪"。
// 对外接口：IVehicleSystem
// 规矩：纯 C#（不许 using UnityEngine）；载重/油耗/怪概率加成全部来自 vehicle.json，不写死。
// 设计（v33）：原来采集队没有载重上限，等于无限搬运，跟自己背包 30 公斤矛盾。
//       现在按车定趟载重，超了就丢在野外（会告诉你丢了几件）；没油的车那天动不了。
// 一功能一文件：车是"据点资产"，跟背包页的手推车不是一回事（那是玩家自己推的）。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Expedition
{
    /// 一种车：能装多少、吃多少油、遇怪加成、要什么料
    [Serializable]
    public class VehicleDef
    {
        public string Id;
        public string Name;
        public float Carry = 40f;          // 一队一趟最多带回多少公斤（0 或负 = 不限）
        public float Volume = 240f;        // 车斗容积（升，0 = 不限）——现实板车 0.24 方、皮卡 0.9 方
        public int Slots = 12;             // 车斗格位（能塞几种东西，0 = 不限）
        public int FuelPerDay;             // 每出队一天烧几份燃料（0 = 不用油）
        public float RiskBonus;            // 碰上怪的额外概率（板车跑不动，加 0.1）
        public float ScrapKm = 300000f;    // 报废里程（累计公里，真实里 20–30 万公里发动机就该大修/报废）
        public float HitDamageKm;          // 每碰上 1 次怪额外磨损多少"有效公里"（板车最脆）
        public float Kmh = 100f;           // v0.63：自己开车的最高时速（现实里皮卡 140、卡车 100、板车 15）
        public List<WearDef> Wears = new List<WearDef>();   // 这辆车有哪些消耗件、各多久换一次
        public int NeedWorkshopLevel;      // 要工作台几级才能造

        // v0.60：到报废线之后的两条出口（折价卖 / 拆件回料）
        public int SalvageCash;                              // 折价卖能拿多少钱（按残值再打折）
        public List<CostEntry> SalvageParts = new List<CostEntry>();   // 拆件能拿回什么料
        public List<CostEntry> Cost = new List<CostEntry>();
    }

    /// 一个消耗件：机油 5000 公里、轮胎 5 万、发动机 20 万（真实保养周期）
    [Serializable]
    public class WearDef
    {
        public string Id;            // oil / tire / major
        public string Name;
        public float IntervalKm = 5000f;   // 换一次跑多少"有效公里"
    }

    [Serializable]
    public class VehicleConfig
    {
        public string WalkName = "步行";
        public float WalkCarryPerPerson = 5f;   // 步行：每人 5 公斤
        public float WalkVolumePerPerson = 8f;  // 步行：每人 8 升（一个登山包的量）
        public string FuelItemId = "fuel";
        public string WorkshopBuildingId = "workshop";
        public List<VehicleDef> Vehicles = new List<VehicleDef>();

        // ---- v34：耐久里程与保养（现实模拟：要修车铺、要钱、要料、要排期）----
        public string RepairShopBuildingId = "repair_shop";
        public float TripKmPerDay = 3f;        // 在点附近每天搜刮的绕路里程
        public float BreakdownChance = 0.02f;  // 车况正常时每天抛锚的基础概率
        public float OverloadFactor = 1.2f;    // 满载/超载时磨损倍数
        public float OverloadPct = 0.9f;       // 装到载重的多少算满载
        public List<ServiceTierDef> ServiceTiers = new List<ServiceTierDef>();
    }

    /// 一次保养：几天、多少钱和料、要修车铺几级
    [Serializable]
    public class ServiceTierDef
    {
        public string Id;
        public string Name;
        public int Days = 1;
        public int Money;                // 工时费
        public int NeedShopLevel = 1;
        public List<CostEntry> Cost = new List<CostEntry>();
    }

    /// 造车报价：界面拿它显示"缺什么、要工作台几级"
    public class VehicleBuildQuote
    {
        public string Id;
        public string Name;
        public float Carry;
        public float Volume;
        public int Slots;
        public int FuelPerDay;
        public float RiskBonus;
        public int NeedWorkshopLevel;
        public int WorkshopLevel;
        public bool WorkshopOk;
        public bool Owned;
        public List<CostEntry> Cost = new List<CostEntry>();
        public List<string> Missing = new List<string>();
    }

    public interface IVehicleSystem
    {
        string WalkName { get; }
        float WalkCarryPerPerson { get; }
        string FuelItemId { get; }
        List<VehicleDef> All { get; }

        VehicleDef DefOf(string id);
        bool IsOwned(string id);
        void MarkOwned(string id);
        /// v0.60：车卖掉了 / 拆了，从名下划掉
        void UnmarkOwned(string id);
        void LoadOwned(List<string> ids);
        List<string> SaveOwned();

        /// 这队这趟最多带回多少公斤（步行按人头，车按车）
        float CarryOf(string vehicleId, int members);
        float VolumeOf(string vehicleId, int members);

        int FuelPerDay(string vehicleId);
        float RiskBonus(string vehicleId);
        string NameOf(string vehicleId);

        // ---- v34：耐久与保养参数 ----
        string RepairShopBuildingId { get; }
        float TripKmPerDay { get; }
        float BreakdownChance { get; }
        float OverloadFactor { get; }
        float OverloadPct { get; }
        List<ServiceTierDef> ServiceTiers { get; }
        float ScrapKmOf(string vehicleId);
        float HitDamageKmOf(string vehicleId);
        List<WearDef> WearsOf(string vehicleId);
        WearDef WearOf(string vehicleId, string wearId);
        ServiceTierDef TierOf(string tierId);

        int WorkshopLevel(BaseState baseState);
        VehicleBuildQuote Quote(string id, BaseState baseState, Inventory warehouse);
        bool TryBuild(string id, BaseState baseState, Inventory warehouse, out string message);
    }

    public class VehicleSystem : IVehicleSystem
    {
        readonly VehicleConfig _cfg;
        readonly Func<string, string> _nameOf;
        readonly List<string> _owned = new List<string>();

        public VehicleSystem(VehicleConfig cfg, Func<string, string> itemNameOf = null)
        {
            _cfg = cfg != null ? cfg : new VehicleConfig();
            _nameOf = itemNameOf;
        }

        string ItemName(string id)
        {
            if (_nameOf != null)
            {
                string n = _nameOf(id);
                if (!string.IsNullOrEmpty(n)) return n;
            }
            return id;
        }

        public string WalkName { get { return string.IsNullOrEmpty(_cfg.WalkName) ? "步行" : _cfg.WalkName; } }
        public float WalkCarryPerPerson { get { return _cfg.WalkCarryPerPerson <= 0f ? 5f : _cfg.WalkCarryPerPerson; } }
        public float WalkVolumePerPerson { get { return _cfg.WalkVolumePerPerson <= 0f ? 8f : _cfg.WalkVolumePerPerson; } }
        public string FuelItemId { get { return string.IsNullOrEmpty(_cfg.FuelItemId) ? "fuel" : _cfg.FuelItemId; } }
        public List<VehicleDef> All { get { return _cfg.Vehicles; } }

        public VehicleDef DefOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _cfg.Vehicles.Count; i++)
            {
                var d = _cfg.Vehicles[i];
                if (d != null && d.Id == id) return d;
            }
            return null;
        }

        public bool IsOwned(string id)
        {
            if (string.IsNullOrEmpty(id)) return true;   // 空 = 步行，永远有
            return _owned.Contains(id);
        }

        /// v0.60：车卖掉了 / 拆了，从名下划掉
        public void UnmarkOwned(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            _owned.Remove(id);
        }

        public void MarkOwned(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (!_owned.Contains(id)) _owned.Add(id);
        }

        public void LoadOwned(List<string> ids)
        {
            _owned.Clear();
            if (ids == null) return;
            for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i];
                if (string.IsNullOrEmpty(id)) continue;
                if (DefOf(id) == null) continue;   // 配置里删掉的车，老档直接丢掉
                if (!_owned.Contains(id)) _owned.Add(id);
            }
        }

        public List<string> SaveOwned() { return new List<string>(_owned); }

        public float CarryOf(string vehicleId, int members)
        {
            int n = members < 1 ? 1 : members;
            var d = DefOf(vehicleId);
            if (d == null) return WalkCarryPerPerson * n;
            if (d.Carry <= 0f) return WalkCarryPerPerson * n;
            return d.Carry;
        }

        public float VolumeOf(string vehicleId, int members)
        {
            int n = members < 1 ? 1 : members;
            var d = DefOf(vehicleId);
            if (d == null) return WalkVolumePerPerson * n;
            if (d.Volume <= 0f) return WalkVolumePerPerson * n;
            return d.Volume;
        }

        public int SlotsOf(string vehicleId)
        {
            var d = DefOf(vehicleId);
            return d == null ? 0 : d.Slots;
        }

        public int FuelPerDay(string vehicleId)
        {
            var d = DefOf(vehicleId);
            return d == null || d.FuelPerDay < 0 ? 0 : d.FuelPerDay;
        }

        public float RiskBonus(string vehicleId)
        {
            var d = DefOf(vehicleId);
            return d == null ? 0f : d.RiskBonus;
        }

        public string NameOf(string vehicleId)
        {
            var d = DefOf(vehicleId);
            return d != null ? d.Name : WalkName;
        }

        public string RepairShopBuildingId
        {
            get { return string.IsNullOrEmpty(_cfg.RepairShopBuildingId) ? "repair_shop" : _cfg.RepairShopBuildingId; }
        }

        public float TripKmPerDay { get { return _cfg.TripKmPerDay <= 0f ? 3f : _cfg.TripKmPerDay; } }
        public float BreakdownChance { get { return _cfg.BreakdownChance < 0f ? 0f : _cfg.BreakdownChance; } }
        public float OverloadFactor { get { return _cfg.OverloadFactor <= 0f ? 1f : _cfg.OverloadFactor; } }
        public float OverloadPct { get { return _cfg.OverloadPct <= 0f ? 0.9f : _cfg.OverloadPct; } }
        public List<ServiceTierDef> ServiceTiers { get { return _cfg.ServiceTiers; } }

        public float ScrapKmOf(string vehicleId)
        {
            var d = DefOf(vehicleId);
            return d == null || d.ScrapKm <= 0f ? 0f : d.ScrapKm;   // 步行 0 = 不磨损
        }

        public List<WearDef> WearsOf(string vehicleId)
        {
            var d = DefOf(vehicleId);
            if (d == null || d.Wears == null) return new List<WearDef>();
            return d.Wears;
        }

        public WearDef WearOf(string vehicleId, string wearId)
        {
            var list = WearsOf(vehicleId);
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && list[i].Id == wearId) return list[i];
            return null;
        }

        public float HitDamageKmOf(string vehicleId)
        {
            var d = DefOf(vehicleId);
            return d == null || d.HitDamageKm < 0f ? 0f : d.HitDamageKm;
        }

        public ServiceTierDef TierOf(string tierId)
        {
            if (string.IsNullOrEmpty(tierId) || _cfg.ServiceTiers == null) return null;
            for (int i = 0; i < _cfg.ServiceTiers.Count; i++)
            {
                var t = _cfg.ServiceTiers[i];
                if (t != null && t.Id == tierId) return t;
            }
            return null;
        }

        public int WorkshopLevel(BaseState baseState)
        {
            string wid = string.IsNullOrEmpty(_cfg.WorkshopBuildingId) ? "workshop" : _cfg.WorkshopBuildingId;
            if (baseState == null) return 0;
            int max = 0;
            for (int i = 0; i < baseState.Buildings.Count; i++)
            {
                var bi = baseState.Buildings[i];
                if (bi == null || bi.Id != wid) continue;
                if (bi.Level > max) max = bi.Level;
            }
            return max;
        }

        public VehicleBuildQuote Quote(string id, BaseState baseState, Inventory warehouse)
        {
            var q = new VehicleBuildQuote { Id = id, WorkshopLevel = WorkshopLevel(baseState) };
            var d = DefOf(id);
            if (d == null)
            {
                q.Name = id;
                q.WorkshopOk = true;
                return q;
            }

            q.Name = d.Name;
            q.Carry = d.Carry;
            q.Volume = d.Volume;
            q.FuelPerDay = d.FuelPerDay;
            q.RiskBonus = d.RiskBonus;
            q.NeedWorkshopLevel = d.NeedWorkshopLevel;
            q.WorkshopOk = q.WorkshopLevel >= d.NeedWorkshopLevel;
            q.Owned = IsOwned(id);

            if (d.Cost != null)
                for (int i = 0; i < d.Cost.Count; i++)
                {
                    var c = d.Cost[i];
                    if (c == null || string.IsNullOrEmpty(c.Id) || c.Count <= 0) continue;
                    q.Cost.Add(c);
                    int have = warehouse != null ? warehouse.Count(c.Id) : 0;
                    if (have < c.Count) q.Missing.Add(ItemName(c.Id) + "×" + (c.Count - have) + "（还差）");
                }
            return q;
        }

        public bool TryBuild(string id, BaseState baseState, Inventory warehouse, out string message)
        {
            var d = DefOf(id);
            if (d == null) { message = "没这种车"; return false; }
            if (IsOwned(id)) { message = d.Name + "已经有了"; return false; }

            var q = Quote(id, baseState, warehouse);
            if (!q.WorkshopOk)
            {
                message = "要先把工作台升到 Lv" + q.NeedWorkshopLevel + "（现在 Lv" + q.WorkshopLevel + "）";
                return false;
            }
            if (warehouse == null) { message = "材料得先放进据点仓库"; return false; }
            if (q.Missing.Count > 0)
            {
                message = "料不够：" + string.Join("、", q.Missing.ToArray());
                return false;
            }

            for (int i = 0; i < q.Cost.Count; i++)
            {
                var c = q.Cost[i];
                if (!warehouse.TryRemove(c.Id, c.Count)) { message = "扣料失败：" + ItemName(c.Id); return false; }
            }

            MarkOwned(id);
            message = "";
            return true;
        }
    }
}
