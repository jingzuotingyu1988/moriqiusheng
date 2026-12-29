// ============================================================
// 【域】Sim/Expedition   【锁】L1 未锁定
// 职责：车的里程与保养。真实一套：累计里程永久记，机油 5000 / 轮胎 5 万 / 发动机 20 万
//       按"有效公里"走（烂路 ×1.5、矿区土路 ×3），到期不换就更容易抛锚、更费油。
// 对外接口：IVehicleServiceSystem
// 规矩：纯 C#（不许 using UnityEngine）；周期/工时费/料全部来自 vehicle.json 和 regions.json。
// 设计（v35）：v34 那套"跑 1200 公里就废"是假的，现实里 1200 公里连磨合都没出。
//       现在车不会因为里程被拦，只会因为"该保养没保养"变得又费油又爱坏。
// 一功能一文件：车怎么造、多能装在 VehicleSystem；"跑了多远、该换什么"在这里。
// ============================================================
using System.Collections.Generic;
using Game.Core.Config;
using Game.Core.Save;
using Game.Data.Runtime;

namespace Game.Sim.Expedition
{
    /// 一个消耗件的现状（界面直接拿去显示"机油还剩 380 公里"）
    public class WearState
    {
        public string Id;
        public string Name;
        public string TierId;        // 对应哪档保养（和消耗件同名）
        public string TierName;
        public float IntervalKm;     // 多久换一次
        public float UsedKm;         // 已经磨掉多少
        public float LeftKm;         // 还剩多少
        public float PctLeft;        // 剩余比例 0–1
        public bool Due { get { return LeftKm <= 0f; } }
    }

    /// 一档保养的报价（连"修车铺够不够级/钱够不够/料缺什么"一起算好）
    public class ServiceQuote
    {
        public string WearId;
        public string WearName;
        public string TierId;
        public string TierName;
        public int Days;
        public int Money;
        public int NeedShopLevel;
        public int ShopLevel;
        public bool ShopOk;
        public bool EnoughMoney;
        public bool AlreadyRunning;
        public bool Fresh;              // 这个件还是新的，不用换
        public List<CostEntry> Cost = new List<CostEntry>();
        public List<string> Missing = new List<string>();
    }

    /// 日结结果：今天修完的车
    public class ServiceDayResult
    {
        public string FinishedVehicleId;
        public string FinishedVehicleName;
        public string FinishedWearName;
        public string FinishedTierName;
        public int DaysLeft;
        public bool Any { get { return !string.IsNullOrEmpty(FinishedVehicleId); } }
    }

    public interface IVehicleServiceSystem
    {
        /// 累计跑了多少公里（永久，不因保养清零）
        float OdometerOf(string vehicleId);
        /// 这辆车到多少公里报废（0 = 不报废）
        float ScrapKmOf(string vehicleId);
        bool IsScrapped(string vehicleId);

        List<WearState> WearsOf(string vehicleId);
        WearState WearOf(string vehicleId, string wearId);
        bool IsDue(string vehicleId, string wearId);
        /// "已跑 12,340 公里 · 机油 92% · 轮胎 96%"
        string WearText(string vehicleId);
        /// 该保养的件没保养 → 每天更容易抛锚（基础值 + 各到期件的加成）
        float BreakdownChanceOf(string vehicleId);
        /// 机油到期会更费油（×1.5）
        float FuelFactorOf(string vehicleId);

        bool IsInService(string vehicleId);
        string ServiceJobVehicleId { get; }
        string ServiceJobText { get; }

        float TripKmOf(float oneWayKm, int days);
        /// 跑完一趟：累计里程 + 各消耗件磨损（roadFactor 来自区域路况，overloaded 满装算 1.2 倍）
        void RunTrip(string vehicleId, float km, float roadFactor, bool overloaded);
        /// 碰上怪：额外磨损一截
        void OnHit(string vehicleId, float roadFactor);

        int ShopLevel(BaseState baseState);
        List<ServiceQuote> Quotes(string vehicleId, BaseState baseState, Inventory warehouse, Wallet wallet);
        bool SendToService(string vehicleId, string wearId, BaseState baseState, Inventory warehouse,
                           Wallet wallet, out string message);
        ServiceDayResult Day();

        void LoadFrom(List<VehicleStateData> states, ServiceJobData job);
        /// v0.60：车卖掉/拆了，里程与消耗件记录一起划掉
        void WriteOff(string vehicleId);
        List<VehicleStateData> ToSaveStates();
        ServiceJobData ToSaveJob();
    }

    public class VehicleServiceSystem : IVehicleServiceSystem
    {
        /// 到期件的抛锚加成（跟着物理走，不是策划数值，所以写在代码里）
        const float DueBreakdownBonusOil = 0.15f;
        const float DueBreakdownBonusTire = 0.30f;
        const float DueBreakdownBonusMajor = 0.40f;
        const float DueFuelFactor = 1.5f;

        readonly IVehicleSystem _defs;
        readonly System.Func<string, string> _itemNameOf;

        readonly Dictionary<string, float> _odo = new Dictionary<string, float>();     // 车 id → 累计公里
        readonly Dictionary<string, float> _wear = new Dictionary<string, float>();    // "车|件" → 已磨公里

        string _jobVehicleId = "";
        string _jobWearId = "";
        int _jobDaysLeft;

        public VehicleServiceSystem(IVehicleSystem defs, System.Func<string, string> itemNameOf = null)
        {
            _defs = defs;
            _itemNameOf = itemNameOf;
        }

        string ItemName(string id)
        {
            if (_itemNameOf != null)
            {
                string n = _itemNameOf(id);
                if (!string.IsNullOrEmpty(n)) return n;
            }
            return id;
        }

        static float Get(Dictionary<string, float> map, string key)
        {
            float v;
            return map.TryGetValue(key, out v) ? v : 0f;
        }

        public float OdometerOf(string vehicleId)
        {
            if (_defs == null || _defs.DefOf(vehicleId) == null) return 0f;
            return Get(_odo, vehicleId);
        }

        public float ScrapKmOf(string vehicleId)
        {
            return _defs != null ? _defs.ScrapKmOf(vehicleId) : 0f;
        }

        public bool IsScrapped(string vehicleId)
        {
            float scrap = ScrapKmOf(vehicleId);
            return scrap > 0f && OdometerOf(vehicleId) >= scrap;
        }

        public List<WearState> WearsOf(string vehicleId)
        {
            var list = new List<WearState>();
            if (_defs == null) return list;
            var defs = _defs.WearsOf(vehicleId);
            for (int i = 0; i < defs.Count; i++)
            {
                var w = defs[i];
                if (w == null) continue;
                float interval = w.IntervalKm <= 0f ? 1f : w.IntervalKm;
                float used = Get(_wear, Key(vehicleId, w.Id));
                if (used < 0f) used = 0f;
                var ws = new WearState
                {
                    Id = w.Id, Name = w.Name, IntervalKm = interval,
                    UsedKm = used, LeftKm = interval - used,
                    PctLeft = 1f - used / interval
                };
                if (ws.LeftKm < 0f) ws.LeftKm = 0f;
                if (ws.PctLeft < 0f) ws.PctLeft = 0f;
                if (ws.PctLeft > 1f) ws.PctLeft = 1f;

                var tier = TierForWear(vehicleId, w.Id);
                if (tier != null) { ws.TierId = tier.Id; ws.TierName = tier.Name; }
                list.Add(ws);
            }
            return list;
        }

        public WearState WearOf(string vehicleId, string wearId)
        {
            var list = WearsOf(vehicleId);
            for (int i = 0; i < list.Count; i++) if (list[i].Id == wearId) return list[i];
            return null;
        }

        public bool IsDue(string vehicleId, string wearId)
        {
            var w = WearOf(vehicleId, wearId);
            return w != null && w.Due;
        }

        public string WearText(string vehicleId)
        {
            if (_defs == null || _defs.DefOf(vehicleId) == null) return "步行，不磨损";
            var sb = new System.Text.StringBuilder();
            sb.Append("已跑 ").Append(OdometerOf(vehicleId).ToString("0")).Append(" 公里");
            var list = WearsOf(vehicleId);
            if (list.Count == 0) sb.Append(" · 没有消耗件");
            for (int i = 0; i < list.Count; i++)
            {
                sb.Append(" · ").Append(list[i].Name).Append(' ');
                if (list[i].Due) sb.Append("到期！");
                else
                {
                    sb.Append((list[i].PctLeft * 100f).ToString("0")).Append("%（还剩 ")
                     .Append(list[i].LeftKm.ToString("0")).Append("）");
                }
            }
            if (IsScrapped(vehicleId)) sb.Append(" · 已到报废里程");
            return sb.ToString();
        }

        public float BreakdownChanceOf(string vehicleId)
        {
            if (_defs == null || _defs.DefOf(vehicleId) == null) return 0f;   // 步行不会抛锚
            float c = _defs.BreakdownChance;
            if (IsDue(vehicleId, "oil")) c += DueBreakdownBonusOil;
            if (IsDue(vehicleId, "tire")) c += DueBreakdownBonusTire;
            if (IsDue(vehicleId, "major")) c += DueBreakdownBonusMajor;
            if (c > 0.95f) c = 0.95f;
            return c;
        }

        public float FuelFactorOf(string vehicleId)
        {
            return IsDue(vehicleId, "oil") ? DueFuelFactor : 1f;
        }

        public bool IsInService(string vehicleId)
        {
            return !string.IsNullOrEmpty(vehicleId) && _jobVehicleId == vehicleId && _jobDaysLeft > 0;
        }

        public string ServiceJobVehicleId { get { return _jobVehicleId; } }

        public string ServiceJobText
        {
            get
            {
                if (string.IsNullOrEmpty(_jobVehicleId) || _jobDaysLeft <= 0) return "";
                var w = WearOf(_jobVehicleId, _jobWearId);
                var tier = TierForWear(_jobVehicleId, _jobWearId);
                return _defs.NameOf(_jobVehicleId) + " 在修车铺" + (tier != null ? tier.Name : "保养") +
                       (w != null ? "（" + w.Name + "）" : "") + "，还剩 " + _jobDaysLeft + " 天";
            }
        }

        public float TripKmOf(float oneWayKm, int days)
        {
            float one = oneWayKm < 0f ? 0f : oneWayKm;
            int d = days < 1 ? 1 : days;
            float perDay = _defs != null ? _defs.TripKmPerDay : 3f;
            return one * 2f + perDay * d;
        }

        public void RunTrip(string vehicleId, float km, float roadFactor, bool overloaded)
        {
            if (_defs == null || _defs.DefOf(vehicleId) == null) return;   // 步行不磨损
            float real = km < 0f ? 0f : km;
            float road = roadFactor <= 0f ? 1f : roadFactor;
            float over = overloaded && _defs.OverloadFactor > 0f ? _defs.OverloadFactor : 1f;
            float effective = real * road * over;

            _odo[vehicleId] = Get(_odo, vehicleId) + real;   // 里程表记真实公里

            var wears = _defs.WearsOf(vehicleId);
            for (int i = 0; i < wears.Count; i++)
            {
                if (wears[i] == null) continue;
                string key = Key(vehicleId, wears[i].Id);
                _wear[key] = Get(_wear, key) + effective;
            }
        }

        public void OnHit(string vehicleId, float roadFactor)
        {
            if (_defs == null || _defs.DefOf(vehicleId) == null) return;
            float hit = _defs.HitDamageKmOf(vehicleId) * (roadFactor <= 0f ? 1f : roadFactor);
            if (hit <= 0f) return;
            var wears = _defs.WearsOf(vehicleId);
            for (int i = 0; i < wears.Count; i++)
            {
                if (wears[i] == null) continue;
                string key = Key(vehicleId, wears[i].Id);
                _wear[key] = Get(_wear, key) + hit;
            }
        }

        public int ShopLevel(BaseState baseState)
        {
            string sid = _defs != null ? _defs.RepairShopBuildingId : "repair_shop";
            if (baseState == null || string.IsNullOrEmpty(sid)) return 0;
            int max = 0;
            for (int i = 0; i < baseState.Buildings.Count; i++)
            {
                var bi = baseState.Buildings[i];
                if (bi == null || bi.Id != sid) continue;
                if (bi.Level > max) max = bi.Level;
            }
            return max;
        }

        ServiceTierDef TierForWear(string vehicleId, string wearId)
        {
            if (_defs == null) return null;
            var w = _defs.WearOf(vehicleId, wearId);
            string tierId = w != null ? w.Id : wearId;   // 消耗件 id 与保养档 id 同名（oil/tire/major）
            return _defs.TierOf(tierId);
        }

        public List<ServiceQuote> Quotes(string vehicleId, BaseState baseState, Inventory warehouse, Wallet wallet)
        {
            var list = new List<ServiceQuote>();
            if (_defs == null) return list;

            int shop = ShopLevel(baseState);
            var wears = WearsOf(vehicleId);
            for (int i = 0; i < wears.Count; i++)
            {
                var w = wears[i];
                var tier = TierForWear(vehicleId, w.Id);
                if (tier == null) continue;

                var q = new ServiceQuote
                {
                    WearId = w.Id, WearName = w.Name,
                    TierId = tier.Id, TierName = tier.Name,
                    Days = tier.Days < 1 ? 1 : tier.Days,
                    Money = tier.Money < 0 ? 0 : tier.Money,
                    NeedShopLevel = tier.NeedShopLevel, ShopLevel = shop,
                    ShopOk = shop >= tier.NeedShopLevel,
                    EnoughMoney = wallet != null && wallet.Cash >= tier.Money,
                    AlreadyRunning = HasJob(),
                    Fresh = w.UsedKm <= 0.01f
                };

                if (tier.Cost != null)
                    for (int c = 0; c < tier.Cost.Count; c++)
                    {
                        var cost = tier.Cost[c];
                        if (cost == null || string.IsNullOrEmpty(cost.Id) || cost.Count <= 0) continue;
                        q.Cost.Add(cost);
                        int have = warehouse != null ? warehouse.Count(cost.Id) : 0;
                        if (have < cost.Count) q.Missing.Add(ItemName(cost.Id) + "×" + (cost.Count - have) + "（还差）");
                    }
                list.Add(q);
            }
            return list;
        }

        bool HasJob() { return !string.IsNullOrEmpty(_jobVehicleId) && _jobDaysLeft > 0; }

        public bool SendToService(string vehicleId, string wearId, BaseState baseState, Inventory warehouse,
                                  Wallet wallet, out string message)
        {
            var def = _defs != null ? _defs.DefOf(vehicleId) : null;
            if (def == null) { message = "步行不用保养"; return false; }
            if (!_defs.IsOwned(vehicleId)) { message = "还没有" + def.Name; return false; }
            if (IsInService(vehicleId)) { message = def.Name + "已经在修了"; return false; }
            if (HasJob()) { message = "修车铺正忙着（一次只能修一台），等修完这台"; return false; }
            if (IsScrapped(vehicleId)) { message = def.Name + "已经到报废里程了，修不动了"; return false; }

            var w = WearOf(vehicleId, wearId);
            if (w == null) { message = def.Name + "没有这个件"; return false; }

            var tier = TierForWear(vehicleId, wearId);
            if (tier == null) { message = "没这档保养"; return false; }

            int shop = ShopLevel(baseState);
            if (shop < tier.NeedShopLevel)
            {
                message = tier.Name + "要修车铺 Lv" + tier.NeedShopLevel + "（现在" + (shop <= 0 ? "还没建" : "Lv" + shop) + "）";
                return false;
            }
            if (wallet == null || wallet.Cash < tier.Money)
            {
                message = "工时费要 " + tier.Money + " 元" + (wallet != null ? "（手上 " + wallet.Cash + " 元）" : "");
                return false;
            }

            var missing = new List<string>();
            if (tier.Cost != null)
                for (int i = 0; i < tier.Cost.Count; i++)
                {
                    var c = tier.Cost[i];
                    if (c == null || string.IsNullOrEmpty(c.Id) || c.Count <= 0) continue;
                    int have = warehouse != null ? warehouse.Count(c.Id) : 0;
                    if (have < c.Count) missing.Add(ItemName(c.Id) + "×" + (c.Count - have) + "（还差）");
                }
            if (missing.Count > 0) { message = "料不够：" + string.Join("、", missing.ToArray()); return false; }

            if (w.UsedKm <= 0.01f) { message = w.Name + "还是新的，不用换"; return false; }

            wallet.Cash -= tier.Money;
            if (tier.Cost != null)
                for (int i = 0; i < tier.Cost.Count; i++)
                {
                    var c = tier.Cost[i];
                    if (c == null || string.IsNullOrEmpty(c.Id) || c.Count <= 0) continue;
                    if (!warehouse.TryRemove(c.Id, c.Count)) { message = "扣料失败：" + ItemName(c.Id); return false; }
                }

            _jobVehicleId = vehicleId;
            _jobWearId = wearId;
            _jobDaysLeft = tier.Days < 1 ? 1 : tier.Days;
            message = "";
            return true;
        }

        public ServiceDayResult Day()
        {
            var res = new ServiceDayResult();
            if (!HasJob()) return res;

            _jobDaysLeft--;
            res.DaysLeft = _jobDaysLeft;
            if (_jobDaysLeft > 0) return res;

            var w = WearOf(_jobVehicleId, _jobWearId);
            var tier = TierForWear(_jobVehicleId, _jobWearId);
            if (w != null) _wear[Key(_jobVehicleId, _jobWearId)] = 0f;   // 换了件就归零

            res.FinishedVehicleId = _jobVehicleId;
            res.FinishedVehicleName = _defs != null ? _defs.NameOf(_jobVehicleId) : _jobVehicleId;
            res.FinishedWearName = w != null ? w.Name : "";
            res.FinishedTierName = tier != null ? tier.Name : "保养";

            _jobVehicleId = "";
            _jobWearId = "";
            _jobDaysLeft = 0;
            return res;
        }

        public void LoadFrom(List<VehicleStateData> states, ServiceJobData job)
        {
            _odo.Clear();
            _wear.Clear();

            if (states != null)
                for (int i = 0; i < states.Count; i++)
                {
                    var st = states[i];
                    if (st == null || string.IsNullOrEmpty(st.Id)) continue;
                    if (_defs == null || _defs.DefOf(st.Id) == null) continue;
                    _odo[st.Id] = st.Odometer < 0f ? 0f : st.Odometer;
                    if (st.Wears == null) continue;
                    for (int k = 0; k < st.Wears.Count; k++)
                    {
                        var wd = st.Wears[k];
                        if (wd == null || string.IsNullOrEmpty(wd.Id)) continue;
                        if (_defs.WearOf(st.Id, wd.Id) == null) continue;
                        _wear[Key(st.Id, wd.Id)] = wd.Km < 0f ? 0f : wd.Km;
                    }
                }

            _jobVehicleId = "";
            _jobWearId = "";
            _jobDaysLeft = 0;
            if (job != null && !string.IsNullOrEmpty(job.VehicleId) && job.DaysLeft > 0)
            {
                if (_defs != null && _defs.DefOf(job.VehicleId) != null && _defs.WearOf(job.VehicleId, job.WearId) != null)
                {
                    _jobVehicleId = job.VehicleId;
                    _jobWearId = job.WearId;
                    _jobDaysLeft = job.DaysLeft;
                }
            }
        }

        /// v0.60：车卖掉了 / 拆了，里程与消耗件记录一起划掉（不然读档又冒出来）
        public void WriteOff(string vehicleId)
        {
            if (string.IsNullOrEmpty(vehicleId)) return;
            _odo.Remove(vehicleId);
            var keys = new List<string>(_wear.Keys);
            for (int i = 0; i < keys.Count; i++)
                if (keys[i] != null && keys[i].StartsWith(vehicleId + "|")) _wear.Remove(keys[i]);
            if (_jobVehicleId == vehicleId)
            {
                _jobVehicleId = "";
                _jobWearId = "";
                _jobDaysLeft = 0;
            }
        }

        public List<VehicleStateData> ToSaveStates()
        {
            var list = new List<VehicleStateData>();
            if (_defs == null) return list;
            var owned = _defs.SaveOwned();
            for (int i = 0; i < owned.Count; i++)
            {
                string id = owned[i];
                var st = new VehicleStateData { Id = id, Odometer = OdometerOf(id) };
                var wears = WearsOf(id);
                for (int k = 0; k < wears.Count; k++)
                    st.Wears.Add(new VehicleWearData { Id = wears[k].Id, Km = wears[k].UsedKm });
                list.Add(st);
            }
            return list;
        }

        public ServiceJobData ToSaveJob()
        {
            if (!HasJob()) return null;
            return new ServiceJobData { VehicleId = _jobVehicleId, WearId = _jobWearId, DaysLeft = _jobDaysLeft };
        }

        static string Key(string vehicleId, string wearId) { return vehicleId + "|" + wearId; }
    }
}
