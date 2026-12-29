// ============================================================
// 【域】Sim/Expedition   【锁】L1 未锁定
// 职责：采集队。选人 + 选搜刮点 + 选天数 → 出发；每天每人搜一次，可能碰上怪空手；
//       回来时战果已经进仓，人自动归队。
// 对外接口：ExpeditionSystem
// 规矩：纯 C#（不许 using UnityEngine）；人数/天数/风险/口粮全部来自 expedition.json；
//       掉什么完全走 LootSystem，这里不另定概率。
// 一功能一文件：搜刮概率在 Sim/Loot，本文件只管"派谁出去几天、用什么车"。
// v33：加了车。车定一趟载重（原来没有上限，等于无限搬运）、每天油耗、遇怪加成；
//       超载的东西丢在野外，报告里会说丢了几件；车没油那天动不了。
// v34/v35：车按公里磨损。出发时按"往返 + 绕路"记里程，磨损再乘路况倍数（矿区土路 ×3）；
//       该保养没保养的件会让抛锚概率上去、机油到期还更费油；到报废里程就不许派。
// ============================================================
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;
using Game.Sim.Loot;

namespace Game.Sim.Expedition
{
    /// 队伍名单的变化（谁回来了、带回了什么）
    public struct ExpeditionTickResult
    {
        public List<string> Returned;                            // 今天回队的名字
        public List<KeyValuePair<string, int>> Items;            // 今天带回来的东西
        public int RiskDays;                                     // 有几个人次碰上怪空手
        public int HungryDays;                                   // 有几个人次没饭吃（少搜一次）
        public int FuelShortDays;                                // 有几队因为没油动不了（整天没搜）
        public int BreakdownDays;                                // 有几队半路抛锚（提前归队、当天空手）
        public float KmUsed;                                     // 今天跑的公里数
        public int OverflowItems;                                // 超载丢在野外的件数
        public float CapWeight;                                  // 这趟的载重上限（公斤，取最大的一队）
        public float CapVolume;                                  // 这趟的容积上限（升，取最大的一队）
        public float GainedWeight;                               // 今天实际带回的重量
        public bool Any { get { return (Returned != null && Returned.Count > 0) || (Items != null && Items.Count > 0); } }
    }

    public class ExpeditionSystem
    {
        readonly ExpeditionConfig _cfg;
        readonly ILootSystem _loot;
        readonly IVehicleSystem _vehicles;
        readonly System.Func<string, float> _weightOf;   // 物品单重（算载重上限用）
        readonly IVehicleServiceSystem _service;         // v34：车耐久与保养
        readonly System.Func<string, float> _spotKmOf;   // v34：这个点单程多少公里
        readonly System.Func<string, float> _roadFactorOf;   // v35：这片区域路况倍数
        readonly System.Func<string, float> _volumeOf;       // v0.43：物品单件体积（升，算容积上限用）

        public ExpeditionSystem(ExpeditionConfig cfg, ILootSystem loot)
            : this(cfg, loot, null, null) { }

        public ExpeditionSystem(ExpeditionConfig cfg, ILootSystem loot,
                                IVehicleSystem vehicles, System.Func<string, float> weightOf)
            : this(cfg, loot, vehicles, weightOf, null, null) { }

        public ExpeditionSystem(ExpeditionConfig cfg, ILootSystem loot,
                                IVehicleSystem vehicles, System.Func<string, float> weightOf,
                                IVehicleServiceSystem service, System.Func<string, float> spotKmOf)
            : this(cfg, loot, vehicles, weightOf, service, spotKmOf, null) { }

        public ExpeditionSystem(ExpeditionConfig cfg, ILootSystem loot,
                                IVehicleSystem vehicles, System.Func<string, float> weightOf,
                                IVehicleServiceSystem service, System.Func<string, float> spotKmOf,
                                System.Func<string, float> roadFactorOf)
            : this(cfg, loot, vehicles, weightOf, service, spotKmOf, roadFactorOf, null) { }

        public ExpeditionSystem(ExpeditionConfig cfg, ILootSystem loot,
                                IVehicleSystem vehicles, System.Func<string, float> weightOf,
                                IVehicleServiceSystem service, System.Func<string, float> spotKmOf,
                                System.Func<string, float> roadFactorOf,
                                System.Func<string, float> volumeOf)
        {
            _cfg = cfg ?? new ExpeditionConfig();
            _loot = loot;
            _vehicles = vehicles;
            _weightOf = weightOf;
            _service = service;
            _spotKmOf = spotKmOf;
            _roadFactorOf = roadFactorOf;
            _volumeOf = volumeOf;
        }

        /// v35：这片区域的路况倍数（没配就是 1）
        public float RoadFactorOf(string regionId)
        {
            return _roadFactorOf != null ? _roadFactorOf(regionId) : 1f;
        }

        /// v34：这趟要跑多少公里（单程往返 + 每天绕路）
        public float TripKm(string spotId, int days)
        {
            float one = _spotKmOf != null ? _spotKmOf(spotId) : 0f;
            return _service != null ? _service.TripKmOf(one, days) : 0f;
        }

        public int MaxMembers { get { return _cfg.MaxMembers < 1 ? 1 : _cfg.MaxMembers; } }
        public int MaxDays { get { return _cfg.MaxDays < 1 ? 1 : _cfg.MaxDays; } }

        /// 能不能派：人够、不重复、没人在外面、地点存在
        public bool CanStart(BaseState baseState, string spotId, List<string> members, int days, out string why)
        {
            return CanStart(baseState, spotId, members, days, "", out why);
        }

        /// v33：连车一起判（车没造就不能选）
        public bool CanStart(BaseState baseState, string spotId, List<string> members, int days, string vehicleId, out string why)
        {
            why = "";
            if (baseState == null) { why = "没据点"; return false; }
            if (_loot == null || _loot.GetSpot(spotId) == null) { why = "这个地点搜不了"; return false; }
            if (members == null || members.Count == 0) { why = "得选人"; return false; }
            if (members.Count > MaxMembers) { why = "一队最多 " + MaxMembers + " 人"; return false; }
            if (days < 1 || days > MaxDays) { why = "出去 1–" + MaxDays + " 天"; return false; }
            if (_vehicles != null && !string.IsNullOrEmpty(vehicleId) && !_vehicles.IsOwned(vehicleId))
            {
                why = "还没有" + _vehicles.NameOf(vehicleId) + "，先去造一辆"; return false;
            }
            if (_service != null && !string.IsNullOrEmpty(vehicleId))
            {
                if (_service.IsInService(vehicleId)) { why = _vehicles.NameOf(vehicleId) + "还在修车铺里"; return false; }
                if (_service.IsScrapped(vehicleId))
                {
                    why = _vehicles.NameOf(vehicleId) + "已经跑到报废里程（" +
                          _service.OdometerOf(vehicleId).ToString("0") + " 公里），该换车了";
                    return false;
                }
            }

            var seen = new HashSet<string>();
            var names = new HashSet<string>();
            for (int i = 0; i < baseState.Residents.Count; i++) names.Add(baseState.Residents[i].Name);

            for (int i = 0; i < members.Count; i++)
            {
                string n = members[i];
                if (string.IsNullOrEmpty(n) || !names.Contains(n)) { why = "队里有不认识的人"; return false; }
                if (seen.Contains(n)) { why = "同一个人别选两次"; return false; }
                if (baseState.IsAway(n)) { why = n + " 已经在外面了"; return false; }
                seen.Add(n);
            }
            return true;
        }

        public bool Start(BaseState baseState, string spotId, string regionId, List<string> members, int days, out string why)
        {
            return Start(baseState, spotId, regionId, members, days, "", out why);
        }

        /// v33：带车出发
        public bool Start(BaseState baseState, string spotId, string regionId, List<string> members, int days,
                          string vehicleId, out string why)
        {
            if (!CanStart(baseState, spotId, members, days, vehicleId, out why)) return false;

            float km = TripKm(spotId, days);
            if (_service != null && !string.IsNullOrEmpty(vehicleId) && km > 0f)
                _service.RunTrip(vehicleId, km, RoadFactorOf(regionId), false);   // v35：按路况记磨损

            var e = new ExpeditionState
            {
                SpotId = spotId,
                RegionId = regionId,
                DaysLeft = days,
                VehicleId = vehicleId ?? "",
                CarriedWeight = 0f,
                TripKm = km
            };
            for (int i = 0; i < members.Count; i++) e.Members.Add(members[i]);
            baseState.Expeditions.Add(e);
            return true;
        }

        /// 召回：立刻结束，人归队，战果不要了（已经带回来的留在仓库）
        public bool Recall(BaseState baseState, int index)
        {
            if (baseState == null || index < 0 || index >= baseState.Expeditions.Count) return false;
            baseState.Expeditions.RemoveAt(index);
            return true;
        }

        /// 一天的结算：先吃饭（仓库扣），再搜刮，再减天数，到 0 就归队
        public ExpeditionTickResult Day(BaseState baseState, Inventory store, int seedBase)
        {
            var res = new ExpeditionTickResult
            {
                Returned = new List<string>(),
                Items = new List<KeyValuePair<string, int>>()
            };
            if (baseState == null || store == null || baseState.Expeditions.Count == 0) return res;

            for (int i = baseState.Expeditions.Count - 1; i >= 0; i--)
            {
                var e = baseState.Expeditions[i];
                if (e == null) continue;

                // ① 车：这趟能带多少、今天要不要烧油
                float cap = _vehicles != null ? _vehicles.CarryOf(e.VehicleId, e.Members.Count) : 0f;
                if (cap > res.CapWeight) res.CapWeight = cap;
                float carried = e.CarriedWeight;

                // v0.43：车斗还限容积（升）。装 30 块木板光重量才 30 公斤，但 51 升塞不进 40 升的板车
                float capVol = _vehicles != null ? _vehicles.VolumeOf(e.VehicleId, e.Members.Count) : 0f;
                if (capVol > res.CapVolume) res.CapVolume = capVol;
                float carriedVol = 0f;
                if (_volumeOf != null)
                {
                    for (int q = 0; q < e.CarriedItems.Count; q++)
                        carriedVol += _volumeOf(e.CarriedItems[q].Key) * e.CarriedItems[q].Value;
                }

                bool fueled = true;
                int fuelNeed = _vehicles != null ? _vehicles.FuelPerDay(e.VehicleId) : 0;
                // v35：机油到期，车更费油（×1.5 向上取整）
                if (fuelNeed > 0 && _service != null && !string.IsNullOrEmpty(e.VehicleId) && _service.FuelFactorOf(e.VehicleId) > 1.001f)
                    fuelNeed = (int)System.Math.Ceiling(fuelNeed * _service.FuelFactorOf(e.VehicleId));
                if (fuelNeed > 0)
                {
                    string fid = _vehicles.FuelItemId;
                    if (store.Count(fid) >= fuelNeed) store.TryRemove(fid, fuelNeed);
                    else { fueled = false; res.FuelShortDays++; }
                }

                // v35：该保养的件没保养 → 抛锚概率上去（当天空手、提前归队）
                if (_service != null && !string.IsNullOrEmpty(e.VehicleId))
                {
                    float brkChance = _service.BreakdownChanceOf(e.VehicleId);
                    if (brkChance > 0f)
                    {
                        var brng = new System.Random(seedBase + i * 131 + 17);
                        if (brng.NextDouble() < brkChance)
                        {
                            res.BreakdownDays++;
                            e.DaysLeft = 0;
                            for (int m = 0; m < e.Members.Count; m++) res.Returned.Add(e.Members[m]);
                            baseState.Expeditions.RemoveAt(i);
                            continue;
                        }
                    }
                }

                float riskChance = _cfg.RiskChance + (_vehicles != null ? _vehicles.RiskBonus(e.VehicleId) : 0f);
                if (riskChance < 0f) riskChance = 0f;
                if (riskChance > 0.95f) riskChance = 0.95f;

                for (int m = 0; m < e.Members.Count; m++)
                {
                    if (!fueled) continue;   // 车没油：这天整队动不了

                    // ② 吃饭：仓库没口粮就饿着，那天少搜一次（还能动，但没劲）
                    bool fed = EatFromStore(store);

                    // ③ 碰上怪：当天空手（板车跑不掉，概率更高）
                    int seed = seedBase + i * 97 + m * 31;
                    var rng = new System.Random(seed);
                    if (rng.NextDouble() < riskChance)
                    {
                        res.RiskDays++;
                        if (_service != null && !string.IsNullOrEmpty(e.VehicleId)) _service.OnHit(e.VehicleId, RoadFactorOf(e.RegionId));
                        continue;
                    }

                    // ④ 搜刮
                    int rolls = fed ? _cfg.LootRollsPerPersonPerDay : 1;
                    if (!fed) res.HungryDays++;
                    if (rolls < 1) rolls = 1;

                    for (int r = 0; r < rolls; r++)
                    {
                        var drops = _loot.Roll(e.SpotId, e.RegionId, seed + r * 7);
                        for (int d = 0; d < drops.Count; d++)
                        {
                            // v33：装不下就丢野外（不悄悄吞掉，报告里报件数）
                            float w = _weightOf != null ? _weightOf(drops[d].Id) * drops[d].Count : 0f;
                            if (cap > 0f && carried + w > cap + 0.0001f)
                            {
                                res.OverflowItems += drops[d].Count;
                                continue;
                            }
                            float vol = _volumeOf != null ? _volumeOf(drops[d].Id) * drops[d].Count : 0f;
                            if (capVol > 0f && carriedVol + vol > capVol + 0.0001f)
                            {
                                res.OverflowItems += drops[d].Count;
                                continue;
                            }
                            if (store.TryAdd(drops[d].Id, drops[d].Count))
                            {
                                carried += w;
                                carriedVol += vol;
                                int found = -1;
                                for (int q = 0; q < e.CarriedItems.Count; q++)
                                    if (e.CarriedItems[q].Key == drops[d].Id) { found = q; break; }
                                if (found >= 0)
                                    e.CarriedItems[found] = new KeyValuePair<string, int>(drops[d].Id, e.CarriedItems[found].Value + drops[d].Count);
                                else
                                    e.CarriedItems.Add(new KeyValuePair<string, int>(drops[d].Id, drops[d].Count));
                                res.GainedWeight += w;
                                Acc(res.Items, drops[d].Id, drops[d].Count);
                            }
                            else if (w > 0f)
                            {
                                // 仓库满了，装不进去也算丢，别假装带回来了
                                res.OverflowItems += drops[d].Count;
                            }
                        }
                    }
                }

                e.CarriedWeight = carried;
                e.DaysLeft--;
                if (e.DaysLeft <= 0)
                {
                    for (int m = 0; m < e.Members.Count; m++) res.Returned.Add(e.Members[m]);
                    baseState.Expeditions.RemoveAt(i);
                }
            }

            return res;
        }

        /// 从仓库扣一份口粮（按 jobs.json 的粮食清单顺序，找不到就饿着）
        bool EatFromStore(Inventory store)
        {
            int need = _cfg.FoodPerPersonPerDay < 1 ? 1 : _cfg.FoodPerPersonPerDay;
            for (int i = 0; i < _foodIds.Count; i++)
            {
                string id = _foodIds[i];
                if (store.Count(id) < need) continue;
                if (store.TryRemove(id, need)) return true;
            }
            return false;
        }

        readonly List<string> _foodIds = new List<string>();

        /// 粮食清单由总装灌进来（来自 jobs.json 的 FoodIds）
        public void SetFoodIds(List<string> ids)
        {
            _foodIds.Clear();
            if (ids == null) return;
            for (int i = 0; i < ids.Count; i++)
                if (!string.IsNullOrEmpty(ids[i])) _foodIds.Add(ids[i]);
        }

        static void Acc(List<KeyValuePair<string, int>> list, string id, int n)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i].Key == id)
                {
                    list[i] = new KeyValuePair<string, int>(id, list[i].Value + n);
                    return;
                }
            list.Add(new KeyValuePair<string, int>(id, n));
        }
    }
}
