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
        public IMarketSystem Market { get; private set; }
        public IWageSystem Wage { get; private set; }

        public IJobTestSystem JobTest { get; private set; }
        public IGrowthSystem Growth { get; private set; }

        /// 现金 / 欠薪（全据点共用一份，钱跟人走不跟区域走）
        public Wallet Wallet { get; private set; }



        /// 现在能不能走：八项全绿才 Ready
        public EndgameStatus EndgameStatusOf()
        {
            if (Endgame == null) return new EndgameStatus();
            var ctx = new EndgameContext
            {
                Bag = Bag,
                Warehouse = Warehouse,
                Base = Base,
                Day = Clock != null ? Clock.Day : 1,
                Cash = Wallet != null ? Wallet.Cash : 0,
                GoalsDone = GoalsDoneCount(),
                GoalsTotal = GoalsTotalCount(),
                VehiclesOwned = Vehicles != null ? Vehicles.SaveOwned() : new System.Collections.Generic.List<string>(),
                IsVehicleServiced = IsVehicleServiced
            };
            return Endgame.Check(ctx);
        }


        void BuildEndgameAdvice()
        {
            var adv = new EndgameAdvice();

            var cook = Colony != null ? Colony.JobDef("cook") : null;
            if (cook != null)
            {
                if (cook.ProducesPerDay > 0f) adv.CookPerDay = (int)MathRound(cook.ProducesPerDay);
                adv.CookWage = cook.Wage;
            }

            var wc = FindBuilding("water_collector");
            if (wc != null)
            {
                if (wc.ProducesPerDay > 0f) adv.WaterPerDay = (int)MathRound(wc.ProducesPerDay);
                if (wc.Cost != null && wc.Cost.Count > 0)
                {
                    var parts = new System.Collections.Generic.List<string>();
                    for (int i = 0; i < wc.Cost.Count; i++)
                    {
                        string nm = ItemCfg != null ? ItemNameOf(wc.Cost[i].Id) : wc.Cost[i].Id;
                        parts.Add(wc.Cost[i].Count + " " + nm);
                    }
                    adv.WaterCostText = string.Join(" + ", parts.ToArray());
                }
            }

            if (Morale != null && Morale.Cfg != null)
            {
                adv.MoralePerDay = Morale.Cfg.GoodDayPerDay;
                adv.MoraleNoFood = Morale.Cfg.NoFoodPerDay;
            }

            adv.MetalPrice = BestSellPriceOf("part_metal");
            adv.CircuitPrice = BestSellPriceOf("part_circuit");
            adv.WaterPrice = BestSellPriceOf("water");
            adv.FoodPrice = BestSellPriceOf("canned_food");

            // v0.52：集水器的材料按集市价折成钱（造它到底值不值，得先知道它花多少）
            if (wc != null && wc.Cost != null)
            {
                int mat = 0;
                for (int i = 0; i < wc.Cost.Count; i++)
                    mat += BestSellPriceOf(wc.Cost[i].Id) * wc.Cost[i].Count;
                adv.WaterMaterialValue = mat;
            }
            EndgameAdvice = adv;
            Debug.Log("[撤离] 怎么补：伙夫日产 " + adv.CookPerDay + "、集水器日产 " + adv.WaterPerDay +
                      "、人心日回 " + adv.MoralePerDay + "、铁件 " + adv.MetalPrice + " 元");
        }

        /// 这件东西在所有区域所有店里最高能卖多少（v0.51，给"卖几件就够"用）
        public int BestSellPriceOf(string itemId)
        {
            if (Market == null || string.IsNullOrEmpty(itemId)) return 0;
            int best = 0;
            var regions = Market.Regions;
            if (regions == null) return 0;
            for (int r = 0; r < regions.Count; r++)
            {
                if (regions[r] == null || regions[r].Shops == null) continue;
                for (int s2 = 0; s2 < regions[r].Shops.Count; s2++)
                {
                    var shop = regions[r].Shops[s2];
                    if (shop == null || shop.Offers == null) continue;
                    for (int o = 0; o < shop.Offers.Count; o++)
                    {
                        if (shop.Offers[o] == null || shop.Offers[o].ItemId != itemId) continue;
                        int p = Market.PriceIn(regions[r].Id, shop.Id, itemId);
                        if (p > best) best = p;
                    }
                }
            }
            return best;
        }


        // v1.2.4 F2 开局小包：2 天口粮、2 天净水、撬棍×1，以及木构件/铁件/布条三张基础配方的材料
        public const int StarterCannedFood = 2;
        public const int StarterWater = 2;
        public const int StarterCrowbar = 1;
        public const int StarterWood = 4;
        public const int StarterScrap = 4;
        public const int StarterCloth = 3;

        /// <summary>往背包里放开局小包（纯数据，方便断言；新档清空背包后调用）</summary>
        public static void FillStarterPack(Inventory bag)
        {
            if (bag == null) return;
            bag.TryAdd("canned_food", StarterCannedFood);
            bag.TryAdd("water", StarterWater);
            bag.TryAdd("crowbar", StarterCrowbar);
            bag.TryAdd("wood", StarterWood);
            bag.TryAdd("scrap", StarterScrap);
            bag.TryAdd("cloth", StarterCloth);
        }

        public void NewGame()
        {
            DeathPending = false;   // v38
            DeathCount = 0;
            CraftedCount = 0;                               // v0.80
            SleptCount = 0;                                 // v0.80
            if (Tutorial != null) Tutorial.Begin();          // v0.80：新档从头带
            HasDeathSpot = false;   // v39
            LastDeathSummary = null;
            Clock.Paused = false;
            Clock.Restore(1, 0.3f);
            ApplyDayMinutes(Game.Sim.Time.DayLength.Default);   // v0.76：新档回 30 分钟
            Player.Restore(100f, 100f, 100f, 100f, PlayerState.MaxHealth);
            Bag.Clear();
            FillStarterPack(Bag);   // v1.2.4 F2：开局一小包（口粮/水/撬棍 + 基础配方材料）
            if (FarmCfg != null && Farm != null && FarmCfg.StartSeeds > 0)
                Bag.TryAdd(Farm.SeedItemId, FarmCfg.StartSeeds);   // v21：开局 3 包菜种
            if (Wallet != null) Wallet.Clear(EconomyCfg != null ? EconomyCfg.StartMoney : 30);
            if (Market != null) Market.NewDay();
            BagLevel = 1;          // v31：新档从 Lv1 开始，没手推车
            CartBuilt = false;
            CartOut = false;
            RefreshBagCapacity();
            ResetRegions();
            TimerResetHint();
            EventBus.Publish(new BaseChangedEvent());
            EventBus.Publish(new RegionChangedEvent(CurrentRegion != null ? CurrentRegion.Id : ""));
            Debug.Log("[流程] 新游戏开始。");
        }


        /// 界面按钮直接要一句话（成不成都要提示，不能点了没反应）
        public string SalvageSellOut(string vehicleId)
        {
            string msg;
            SalvageSell(vehicleId, out msg);
            return msg;
        }

        /// 折价卖：钱进钱包，车从名下划掉
        public bool SalvageSell(string vehicleId, out string message)
        {
            message = "";
            if (!SalvageOpen(vehicleId)) { message = "还没到能卖的时候（跑到报废里程九成才有人收）"; return false; }
            int cash = SalvageCashOf(vehicleId);
            if (Wallet != null) Wallet.Cash += cash;
            Vehicles.UnmarkOwned(vehicleId);
            VehicleService.WriteOff(vehicleId);
            if (SquadVehicle == vehicleId) SquadVehicle = "";
            EventBus.Publish(new BaseChangedEvent());
            message = "把" + Vehicles.NameOf(vehicleId) + "卖二手，拿到 " + cash + " 元";
            return true;
        }

        /// v34：送修（要修车铺、要钱、要料、要排期，不是点一下就好）
        public bool SendVehicleToService(string vehicleId, string wearId)
        {
            if (VehicleService == null) return false;
            string why;
            if (!VehicleService.SendToService(vehicleId, wearId, Base, Warehouse, Wallet, out why))
            {
                EventBus.Publish(new ToastEvent(why));
                return false;
            }
            EventBus.Publish(new ToastEvent(VehicleService.ServiceJobText));
            EventBus.Publish(new BaseChangedEvent());
            return true;
        }

        /// 核一遍：做完了就往下走，连跳几条都行
        public int CheckGoals()
        {
            if (Goals == null) return GoalDoneIndex;

            List<GoalDef> done;
            int next = Goals.Evaluate(GoalCtx(), GoalDoneIndex, out done);
            if (next > GoalDoneIndex)
            {
                GoalDoneIndex = next;
                for (int i = 0; i < done.Count; i++)
                {
                    int reward = done[i].RewardCash;   // v40：目标带奖励
                    if (reward > 0 && Wallet != null)
                    {
                        Wallet.Cash += reward;
                        EventBus.Publish(new ToastEvent("目标达成：" + done[i].Title + "　＋" + reward + " 元"));
                    }
                    else
                    {
                        EventBus.Publish(new ToastEvent("目标达成：" + done[i].Title));
                    }

                    if (i == done.Count - 1 && GoalDoneIndex < Goals.Count)
                        EventBus.Publish(new ToastEvent("下一条：" + Goals.Current(GoalCtx(), GoalDoneIndex).Def.Title));
                }

                if (GoalDoneIndex >= Goals.Count)
                    EventBus.Publish(new ToastEvent("主线目标全部完成——这片地你站住了"));
                else
                    Debug.Log("[目标] 推进到第 " + GoalDoneIndex + " 条：" + Goals.Current(GoalCtx(), GoalDoneIndex).Def.Title);
            }
            return GoalDoneIndex;
        }

        /// 把某片区域切成"当前"，Base / Warehouse 指向它
        void Activate(RegionSlot slot)
        {
            CurrentSlot = slot;
            CurrentRegion = Regions != null ? Regions.DefOf(slot.Id) : null;
            Base = slot.Base;
            Warehouse = slot.Warehouse;
            SyncWarehouse();

            // v24：集市跟着换行情，每片区域的收购价各算各的
            if (Market != null) Market.SetRegion(slot != null ? slot.Id : "");
        }

        public bool SwitchRegion(string regionId)
        {
            if (Regions == null) return false;

            RegionDef def = Regions.DefOf(regionId);
            if (def == null) { EventBus.Publish(new ToastEvent("没有这片区域")); return false; }
            if (CurrentRegion != null && def.Id == CurrentRegion.Id) { EventBus.Publish(new ToastEvent("已经在这里了")); return false; }
            if (Clock.IsNight) { EventBus.Publish(new ToastEvent("夜里不能转移，天亮了再说")); return false; }
            if (!IsRegionUnlocked(def.Id)) { EventBus.Publish(new ToastEvent("上一片区域还没稳定，进不去")); return false; }

            // v27：跑商不是瞬移——按背的货算运费，路上烧掉一整天
            TravelQuote q = QuoteTravel(def.Id);
            if (q == null) { EventBus.Publish(new ToastEvent("算不出运费")); return false; }

            if (!Travel.CanAfford(Wallet.Cash, q))
            {
                EventBus.Publish(new ToastEvent("运费 " + q.Fee + " 元不够（现有 " + Wallet.Cash +
                                                " 元）。背 " + q.Weight.ToString("0.#") + " 公斤货过去，先卖点东西或者空手走"));
                return false;
            }

            Wallet.Cash -= q.Fee;

            // 先在出发地把这一天过掉（工资、灶台、围墙、卖货额度都按老据点算），再落地
            for (int d = 0; d < q.Days; d++)
            {
                Clock.SkipToNextDay();
                EventBus.Publish(new ToastEvent("在路上耗了一天（第 " + Clock.Day + " 天）"));
            }

            if (!_slots.ContainsKey(def.Id)) _slots[def.Id] = NewSlot(def.Id);

            Activate(_slots[def.Id]);
            EventBus.Publish(new RegionChangedEvent(def.Id));
            EventBus.Publish(new BaseChangedEvent());
            EventBus.Publish(new ToastEvent("转移到 " + def.Name + "，运费 " + q.Fee + " 元（背了 " +
                                            q.Weight.ToString("0.#") + " 公斤货）"));
            Debug.Log("[区域] 已转移：" + def.Name + "，运费 " + q.Fee);
            return true;
        }


        /// 本区缺货榜（跟邻区比谁给价高）
        public List<DemandLine> DemandBoard(int top)
        {
            if (Bulletin == null || Market == null || Regions == null) return new List<DemandLine>();
            string cur = CurrentRegion != null ? CurrentRegion.Id : Market.CurrentRegionId;
            return Bulletin.Demands(Market, Regions.All, cur, top);
        }

        // ---------------- v1.0.6：公告板收购单 ----------------

        readonly List<string> _doneContracts = new List<string>();

        /// 板上现在能交的单（按到期日排）
        public List<Contract> ContractBoard()
        {
            if (Contracts == null || Market == null) return new List<Contract>();
            string cur = CurrentRegion != null ? CurrentRegion.Id : Market.CurrentRegionId;
            int day = Clock != null ? Clock.Day : 0;
            Contracts.Prune(_doneContracts, day);
            return Contracts.Open(cur, day, Market, _doneContracts);
        }

        /// 交一张单：扣仓库货、进现金
        public bool DeliverContract(Contract c, out string line)
        {
            line = "";
            if (Contracts == null || Warehouse == null || Wallet == null) { line = "系统没起来"; return false; }
            return Contracts.Deliver(c, Warehouse, Wallet, _doneContracts, out line);
        }

        /// 招工榜（哪缺人）
        public List<JobPosting> JobBoard()
        {
            if (Bulletin == null || Colony == null) return new List<JobPosting>();
            return Bulletin.Jobs(Colony, Base);
        }


        public int Cash { get { return Wallet != null ? Wallet.Cash : 0; } }
        public int Debt { get { return Wallet != null ? Wallet.Debt : 0; } }

        public int ArrearsDays { get { return Wallet != null ? Wallet.ArrearsDays : 0; } }
        /// 今天要发多少工资

        public int DailyWage { get { return Wage != null ? Wage.TotalWage(Base) : 0; } }
        /// 今天上班的能带回多少

        public int DailyIncome { get { return Wage != null ? Wage.TotalIncome(Base) : 0; } }


        /// 卖货给某家店（只卖背包里的，仓库的要先拿出来）
        public int SellToShop(string shopId, string itemId, int count)
        {
            if (Market == null || Wallet == null) return 0;
            string msg;
            int money = Market.Sell(shopId, Bag, itemId, count, out msg);
            if (money > 0) Wallet.Cash += money;
            if (!string.IsNullOrEmpty(msg)) EventBus.Publish(new ToastEvent(msg));
            return money;
        }

        // v0.58：本地特产标签（"土" = 这地方遍地都是，"缺" = 这地方自己都不够）
        public string ShopLocalTag(string shopId, string itemId)
        {
            return Market == null ? "" : Market.LocalTag(itemId);
        }

        // v0.53：集市买货（以前只能卖，买不到东西）
        public bool ShopSells(string shopId, string itemId)
        {
            return Market != null && Market.CanBuy(shopId, itemId);
        }

        /// v0.54：这家店摆不摆这件货（有没有货另说）
        public bool ShopSellsItem(string shopId, string itemId)
        {
            return Market != null && Market.SellsItem(shopId, itemId);
        }

        public int ShopStock(string shopId, string itemId)
        {
            return Market != null ? Market.StockLeft(shopId, itemId) : 0;
        }

        public int ShopStockTotal(string shopId, string itemId)
        {
            return Market != null ? Market.StockOf(shopId, itemId) : 0;
        }

        /// v0.55：缺货让买入价抬了几个百分点（界面标"缺 +x%"）
        public int ShopScarcityPercent(string shopId, string itemId)
        {
            if (Market == null) return 0;
            float swing = EconomyCfg != null ? EconomyCfg.StockBuySwing : 0.5f;
            return (int)(Market.ScarcityOf(shopId, itemId) * swing * 100f + 0.5f);
        }

        /// v0.55：这件货缺到什么程度（0-1），界面标"缺到 +x%"
        public float ShopScarcity(string shopId, string itemId)
        {
            return Market != null ? Market.ScarcityOf(shopId, itemId) : 0f;
        }

        public int BuyPriceOf(string shopId, string itemId)
        {
            return Market != null ? Market.BuyPriceOf(shopId, itemId) : 0;
        }

        // v1.3.1 水B1：背包页快捷买净水（常驻按钮，一次 1 份，价格走 water.json）
        public int QuickWaterPrice
        {
            get { return WaterCfg != null && WaterCfg.QuickBuyPrice > 0 ? WaterCfg.QuickBuyPrice : 30; }
        }

        public string QuickBuyWater()
        {
            if (Bag == null || Wallet == null) return "系统没起来，买不了";
            string id = WaterCfg != null && !string.IsNullOrEmpty(WaterCfg.CleanWaterId)
                ? WaterCfg.CleanWaterId : "water";
            int price = QuickWaterPrice;

            if (Wallet.Cash < price)
            {
                string msg = "钱不够：快捷买净水要 " + price + " 元（现有 " + Wallet.Cash + " 元）";
                EventBus.Publish(new ToastEvent(msg));
                return msg;
            }

            string why;
            if (!Bag.CanAdd(id, 1, out why))
            {
                string msg = "背包满了，装不下净水：" + why;
                EventBus.Publish(new ToastEvent(msg));
                return msg;
            }

            Wallet.Cash -= price;
            if (!Bag.TryAdd(id, 1))
            {
                Wallet.Cash += price;
                string msg = "没买成，钱已退回";
                EventBus.Publish(new ToastEvent(msg));
                return msg;
            }

            RefreshBagCapacity();
            string ok = "快捷买净水：花 " + price + " 元，净水 +1";
            EventBus.Publish(new ToastEvent(ok));
            return ok;
        }

        public int BuyFromShop(string shopId, string itemId, int count)
        {
            if (Market == null || Wallet == null) return 0;
            string msg;
            int spent = Market.Buy(shopId, Bag, itemId, count, Wallet, out msg);
            if (!string.IsNullOrEmpty(msg)) EventBus.Publish(new ToastEvent(msg));
            return spent;
        }

        /// 主动补欠薪
        public bool PayArrearsNow()
        {
            if (Wallet == null) return false;
            if (Wallet.Debt <= 0) { EventBus.Publish(new ToastEvent("不欠钱，不用补")); return false; }

            if (!Wage.PayArrears(Wallet))
            {
                EventBus.Publish(new ToastEvent("钱不够补欠薪（还差 " + (Wallet.Debt - Wallet.Cash) + " 元）"));
                return false;
            }

            for (int i = 0; i < Base.Residents.Count; i++) Base.Residents[i].Efficiency = 1f;
            EventBus.Publish(new BaseChangedEvent());
            EventBus.Publish(new ToastEvent("欠薪补齐了，大家脸色好看了些"));
            return true;
        }

        /// 一个人的钱账（界面显示用）
        public string ResidentMoneyText(Resident r)
        {
            if (r == null || Wage == null) return "";
            int w = Wage.WageOf(r);
            int inc = Wage.IncomeOf(r);
            string text = "日薪 " + w;
            if (inc > 0) text += "　带回 " + inc + "（净 " + (inc - w) + "）";

            float sen = Wage.SeniorityBonus(r);
            if (r.DaysWorked > 0) text += "　工龄 " + r.DaysWorked + " 天";
            if (sen > 0f) text += "（工龄加 " + (sen * 100f).ToString("0") + "%）";
            return text;
        }

    }
}
