// ============================================================
// 【域】Core/Bootstrap   【锁】L1 未锁定
// 职责：总装。读配置 -> 造系统 -> 连事件 -> 读档/新档。全项目只有这里 new 系统。
// 规矩：任何系统都不许自己去 new 别的系统；要新系统，在这里加一行。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Config;
using Game.Core.Events;
using Game.Core.Save;
using Game.Core.Clock;
using Game.Data.Runtime;
using Game.Sim.Survival;
using Game.Sim.Crafting;
using Game.Sim.Building;
using Game.Sim.Loot;
using Game.Sim.Books;
using Game.Sim.Colony;
using Game.Sim.Combat;
using Game.Sim.Farm;
using Game.Sim.Industry;
using Game.Sim.Expedition;
using Game.Sim.Upkeep;
using Game.Sim.Gear;
using Game.Sim.Storage;
using Game.Sim.Region;
using Game.Sim.Economy;
using Game.Sim.People;
using Game.Sim.Plan;
using Game.Sim.AiCraft;
using Game.Core.Ai;
using Game.Companion;

namespace Game.Core.Bootstrap
{
    public partial class GameBootstrap
    {
        public IndustryConfig IndustryCfg { get; private set; }
        public ExpeditionConfig ExpeditionCfg { get; private set; }

        public ExpeditionSystem Expedition { get; private set; }
        public WorkshopSystem Workshop { get; private set; }

        public RoadState RoadState { get; private set; }    // v0.45：路上走到第几段
        public RoadStepResult RoadResult { get; private set; }   // 上一段的结果（折返要显示）

        public bool RoadOpen { get; private set; }          // 路上面板开着
        public bool NotifiedEndgame { get; private set; }   // v0.48：撤离条件齐了那次提示已经弹过

        /// 当前存档槽（1–3）
        public int CurrentSaveSlot { get; set; }
        public VehicleConfig VehicleCfg { get; private set; }   // v33：采集队的车

        public RoadConfig RoadCfg { get; private set; }        // v0.45：撤离路上的四段
        public RoadSystem Road { get; private set; }

        public IVehicleSystem Vehicles { get; private set; }   // v33：采集队的车
        public IVehicleServiceSystem VehicleService { get; private set; }   // v34：车耐久与修车铺

        public bool CartBuilt;

        public bool CartOut;

        /// v33：派采集队用哪辆车（空 = 步行）
        public string SquadVehicle = "";

        /// 这辆车的消耗件是不是都不欠保养（欠了开到半路就抛锚）
        bool IsVehicleServiced(string vehicleId)
        {
            if (VehicleService == null || string.IsNullOrEmpty(vehicleId)) return false;
            var wears = VehicleService.WearsOf(vehicleId);
            if (wears == null || wears.Count == 0) return true;
            for (int i = 0; i < wears.Count; i++)
                if (wears[i] != null && wears[i].Due) return false;
            return true;
        }

        /// 出发：条件齐了就把人带走，结算并停表
        public bool TryLeave(out string message)
        {
            var st = EndgameStatusOf();
            if (!st.Ready)
            {
                string first = "";
                for (int i = 0; i < st.Lines.Count; i++)
                    if (!st.Lines[i].Ok) { first = st.Lines[i].Name + "：" + st.Lines[i].Have + "（要 " + st.Lines[i].Need + "）"; break; }
                message = "还走不了——" + first;
                return false;
            }

            // v0.45：不再直接结算——先上路，四段一段一段过
            // v0.46：四段各抽一个事（油少、人心低会撞上不同的事）
            RoadState = new RoadState { Active = true, Leg = 0 };
            RoadState.EventIndices = Road.Plan(RoadDrawNow(), new System.Random(Clock != null ? Clock.Day * 131 + 7 : 7));
            RoadResult = null;
            RoadOpen = true;
            if (Clock != null) Clock.Paused = true;
            message = "上路了";
            EventBus.Publish(new ToastEvent("车队出门了，往西 500 公里"));
            Debug.Log("[撤离] 上路，" + Road.LegCount + " 段");
            return true;
        }

        /// 抽事件用的现场：现在有多少油、人心多少
        RoadDrawContext RoadDrawNow()
        {
            int fuel = 0;
            if (Warehouse != null) fuel += Warehouse.Count(Road != null && Road.Cfg != null ? "fuel" : "fuel");
            if (Bag != null) fuel += Bag.Count("fuel");
            return new RoadDrawContext
            {
                Fuel = fuel,
                AvgMorale = Endgame != null && Base != null ? Endgame.AvgMoraleOf(Base) : 60f
            };
        }

        /// 这一段是什么事（界面用）
        public RoadLegDef RoadCurrentEvent()
        {
            if (Road == null || RoadState == null) return null;
            return Road.EventOf(RoadState, RoadState.Leg);
        }

        /// 这一段的池名（"出城""废城""半路""最后一段"）
        public string RoadLegName()
        {
            if (Road == null || RoadState == null) return "";
            var pool = Road.LegOf(RoadState.Leg);
            return pool != null ? pool.Title : "";
        }

        /// v0.56：路上磕的每一下折成 200 公里等价磨损，记到真车头上（回来必须去修车铺）
        void ApplyRoadWearToVehicle(out string note)
        {
            note = "";
            if (RoadState == null || RoadState.Wear <= 0 || VehicleService == null) return;

            var owned = Vehicles != null ? Vehicles.SaveOwned() : null;
            if (owned == null || owned.Count == 0) return;

            string vid = RoadWearBridge.VehicleToWear(owned,
                EndgameCfg != null && EndgameCfg.Endgame != null ? EndgameCfg.Endgame.VehicleIds : null);
            if (string.IsNullOrEmpty(vid)) return;

            int hits = RoadState.Wear;
            float km = RoadWearBridge.KmOf(hits);
            VehicleService.RunTrip(vid, km, 1.5f, false);   // 1.5 = 城外烂路
            RoadState.Wear = 0;                              // 折成里程了，别再算第二遍
            note = "路上磕了 " + hits + " 下，车多磨了 " + km.ToString("0") + " 公里（得去修车铺看）";
            Debug.Log("[撤离] 车损折算：" + vid + " +" + km + "km");
        }

        /// 路上面板关掉（折返后确认用）
        public void CloseRoadPanel()
        {
            RoadOpen = false;
            RoadResult = null;                       // 折返面板别一直挂着
            if (RoadState != null) RoadState.Active = false;
            if (Clock != null) Clock.Paused = false;
        }

        /// 八项从"不齐"变"齐"的那一秒，主动弹一次提示（只弹一次，存档也记着）
        public void CheckEndgameReady()
        {
            if (Ended || EndingOpen || RoadOpen) return;     // 已经在路上或已经走完，不用再喊
            var st = EndgameStatusOf();
            EndgameTrend.Observe(Clock != null ? Clock.Day : 1, st);   // v0.50：每天拍一次快照算速度
            if (!EndgameReminder.ShouldNotify(st, _endgameReadyNotified, Ended, EndingOpen, RoadOpen))
            {
                // 条件掉回去了（路上丢货、修车又欠保养）就重新武装，下次凑齐再喊
                _endgameReadyNotified = EndgameReminder.KeepArmed(st, _endgameReadyNotified);
                return;
            }
            _endgameReadyNotified = true;
            NotifiedEndgame = true;
            EventBus.Publish(new ToastEvent(EndgameReminder.ToastOf(st)));
            Debug.Log("[撤离] 八项凑齐，已弹出提示");
        }

        // ---------------- 玩家自己开车（v0.63） ----------------
        // 以前"开车出去"只能派采集队（按天算）。现在玩家按 V 上车自己开：
        // 速度按车的最高时速、每公里扣油、里程与消耗件磨损直接记在这辆车上。
        readonly Game.Sim.Expedition.DrivingSystem _driving = new Game.Sim.Expedition.DrivingSystem();

        Game.Sim.Expedition.DriveSession _drive;

        public Game.Sim.Expedition.DriveSession DriveNow { get { return _drive; } }
        public bool Driving { get { return _drive != null; } }

        public bool DriveStuck { get { return _drive != null && _drive.Stuck; } }
        public float DriveSpeedMps { get { return _drive != null ? _drive.SpeedMps : 0f; } }

        /// 下车（抛锚了也能下，人会留在原地）
        public string DriveDown()
        {
            if (_drive == null) return "";
            string name = _drive.VehicleName;
            float km = _drive.Km;
            int left = _drive.TankLeft;
            string extra = _drive.Stuck ? "（" + _drive.StuckReason + "）" : "";
            _drive = null;
            if (left > 0 && Warehouse != null) Warehouse.TryAdd("fuel", left);   // 剩的油倒回仓库
            return "下车：" + name + " 这趟跑了 " + km.ToString("0.#") + " 公里" + extra +
                   (left > 0 ? "，剩 " + left + " 份油倒回仓库" : "");
        }

        /// 开一段（View 每跑 0.5 公里调一次）。抛锚/没油会返回提示。
        public string DriveRun(float km, float rnd01)
        {
            if (_drive == null || km <= 0f) return "";
            var d = Vehicles.DefOf(_drive.VehicleId);
            if (d == null) return "";

            // 里程与消耗件磨损记在这辆车上（路况按当前区域）
            float road = CurrentRegion != null ? CurrentRegion.RoadFactor : 1f;
            bool overloaded = Bag != null && d.Carry > 0f && Bag.CurrentWeight > d.Carry;
            VehicleService.RunTrip(_drive.VehicleId, km, road, overloaded);

            float fuelPerKm = Game.Sim.Expedition.DrivingRules.FuelPerKm(d.FuelPerDay) * VehicleService.FuelFactorOf(_drive.VehicleId);
            float bd = Game.Sim.Expedition.DrivingRules.BreakdownPerKm(VehicleService.BreakdownChanceOf(_drive.VehicleId));
            return _driving.Run(_drive, km, fuelPerKm, bd, () => rnd01);
        }

        /// 界面提示用
        public string DriveHint()
        {
            if (_drive == null) return "";
            return _drive.VehicleName + "　" + _drive.Km.ToString("0.#") + " 公里　油 " + _drive.TankLeft + " 份" +
                   (_drive.Stuck ? "　" + _drive.StuckReason : "");
        }

        /// v35：这片区域的路况倍数（矿区土路 ×3）
        public float RoadFactorOf(string regionId)
        {
            var r = Regions != null ? Regions.DefOf(regionId) : null;
            return r != null && r.RoadFactor > 0f ? r.RoadFactor : 1f;
        }

        /// v34：这趟要跑多少公里
        public float SquadTripKm(string spotId, int days)
        {
            return Expedition != null ? Expedition.TripKm(spotId, days) : 0f;
        }

        /// 一辆车现在的车况文案："已跑 12,340 公里 · 机油 92%（还剩 4600）· 轮胎 96%"
        public string VehicleKmText(string vehicleId)
        {
            if (VehicleService == null) return "";
            return VehicleService.WearText(vehicleId);
        }

        /// 这车现在能不能卖 / 拆，能换多少钱多少料（界面直接显示）
        public bool SalvageOpen(string vehicleId)
        {
            if (VehicleService == null || string.IsNullOrEmpty(vehicleId)) return false;
            return VehicleSalvage.CanSalvage(VehicleService.OdometerOf(vehicleId), VehicleService.ScrapKmOf(vehicleId));
        }

        public int SalvageCashOf(string vehicleId)
        {
            var def = Vehicles != null ? Vehicles.DefOf(vehicleId) : null;
            if (def == null || VehicleService == null) return 0;
            return VehicleSalvage.ResaleCash(def.SalvageCash,
                VehicleService.OdometerOf(vehicleId), VehicleService.ScrapKmOf(vehicleId));
        }

        public List<CostEntry> SalvagePartsOf(string vehicleId)
        {
            var def = Vehicles != null ? Vehicles.DefOf(vehicleId) : null;
            var list = new List<CostEntry>();
            if (def == null || VehicleService == null || def.SalvageParts == null) return list;
            for (int i = 0; i < def.SalvageParts.Count; i++)
            {
                var c = def.SalvageParts[i];
                if (c == null) continue;
                int n = VehicleSalvage.PartCount(c.Count,
                    VehicleService.OdometerOf(vehicleId), VehicleService.ScrapKmOf(vehicleId));
                if (n > 0) list.Add(new CostEntry { Id = c.Id, Count = n });
            }
            return list;
        }

        public string SalvageText(string vehicleId)
        {
            if (!SalvageOpen(vehicleId)) return "";
            var parts = SalvagePartsOf(vehicleId);
            string pn = parts.Count > 0 ? DisplayName(parts[0].Id) : "";
            int cnt = parts.Count > 0 ? parts[0].Count : 0;
            return VehicleSalvage.HintOf(SalvageCashOf(vehicleId), cnt, pn);
        }

        /// 拆件：料进仓库，车从名下划掉（拿个铁件电路板，比卖废铁划算）
        public bool SalvageStrip(string vehicleId, out string message)
        {
            message = "";
            if (!SalvageOpen(vehicleId)) { message = "还没到能拆的时候"; return false; }
            var parts = SalvagePartsOf(vehicleId);
            if (parts.Count == 0) { message = "这车拆不出什么料"; return false; }

            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < parts.Count; i++)
            {
                Warehouse.TryAdd(parts[i].Id, parts[i].Count);
                if (i > 0) sb.Append("、");
                sb.Append(DisplayName(parts[i].Id)).Append("×").Append(parts[i].Count);
            }

            Vehicles.UnmarkOwned(vehicleId);
            VehicleService.WriteOff(vehicleId);
            if (SquadVehicle == vehicleId) SquadVehicle = "";
            EventBus.Publish(new BaseChangedEvent());
            message = "把" + Vehicles.NameOf(vehicleId) + "拆了，拿回 " + sb.ToString() + "（进仓库）";
            return true;
        }


        public List<ExpeditionState> Squads { get { return Base != null ? Base.Expeditions : new List<ExpeditionState>(); } }


        /// 派队出发（v33：可指定车）
        public bool SendSquad(string spotId, List<string> names, int days)
        {
            return SendSquad(spotId, names, days, SquadVehicle);
        }

        public void RecallSquad(int index)
        {
            if (Expedition == null || Base == null) return;
            if (Expedition.Recall(Base, index))
            {
                EventBus.Publish(new ToastEvent("把人叫回来了，路上没找到的东西就没了"));
                EventBus.Publish(new BaseChangedEvent());
            }
        }

        /// 队伍状态文案
        public string SquadText(ExpeditionState e)
        {
            if (e == null || Loot == null) return "";
            var spot = Loot.GetSpot(e.SpotId);
            string where = spot != null ? spot.Name : e.SpotId;
            string vname = Vehicles != null ? Vehicles.NameOf(e.VehicleId) : "";
            float cap = Vehicles != null ? Vehicles.CarryOf(e.VehicleId, e.Members.Count) : 0f;
            string loaded = e.CarriedWeight.ToString("0") + "/" + cap.ToString("0") + " 公斤";
            string odo = !string.IsNullOrEmpty(e.VehicleId) && VehicleService != null
                ? "　里程 " + VehicleService.OdometerOf(e.VehicleId).ToString("0") + " 公里" : "";
            return where + "　" + e.Members.Count + " 人　" + (string.IsNullOrEmpty(vname) ? "步行" : vname) +
                   "　带回 " + loaded + odo + "　还剩 " + e.DaysLeft + " 天";
        }

        /// v33：外出页要用的一排车（步行 + 配置里所有车，带"造没造/缺什么"）
        public List<VehicleBuildQuote> VehicleQuotes()
        {
            var list = new List<VehicleBuildQuote>();
            if (Vehicles == null) return list;

            var walk = new VehicleBuildQuote
            {
                Id = "", Name = Vehicles.WalkName, Owned = true, WorkshopOk = true,
                Carry = Vehicles.WalkCarryPerPerson, FuelPerDay = 0, RiskBonus = 0f
            };
            list.Add(walk);

            var all = Vehicles.All;
            if (all == null) return list;
            for (int i = 0; i < all.Count; i++)
            {
                var d = all[i];
                if (d == null) continue;
                list.Add(Vehicles.Quote(d.Id, Base, Warehouse));
            }
            return list;
        }

        /// v33：造车（材料从据点仓库扣）
        public bool BuildVehicle(string id)
        {
            if (Vehicles == null) return false;
            string why;
            if (!Vehicles.TryBuild(id, Base, Warehouse, out why))
            {
                EventBus.Publish(new ToastEvent(why));
                return false;
            }
            var d = Vehicles.DefOf(id);
            EventBus.Publish(new ToastEvent((d != null ? d.Name : id) + "造好了：一趟能带回 " +
                (d != null ? d.Carry.ToString("0") : "?") + " 公斤" +
                (d != null && d.FuelPerDay > 0 ? "，每天烧 " + d.FuelPerDay + " 份" + DisplayName(Vehicles.FuelItemId) : "")));
            EventBus.Publish(new BaseChangedEvent());
            return true;
        }

    }
}
