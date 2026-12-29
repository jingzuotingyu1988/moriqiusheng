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
using Game.Sim.Home;
using Game.Sim.Water;

namespace Game.Core.Bootstrap
{
    public partial class GameBootstrap
    {
        [Header("背包基础负重（公斤）")]
        public float BaseMaxWeight = 30f;

        [Header("区域通关条件")]
        public int NeedResidents = 3;

        public int NeedBuildingTypes = 5;

        [Header("拆建交互距离（米）")]
        public float BuildingInteractionRange = 5f;

        [Header("据点范围（圆心在 x/z，半径米）")]
        public Vector3 BaseCenter = new Vector3(0f, 0f, 6f);

        public float BaseRadius = 8f;

        // ---- 配置 ----
        public ItemConfig ItemCfg { get; private set; }
        public BuildingConfig BuildingCfg { get; private set; }

        public EnemyConfig EnemyCfg { get; private set; }
        public ColonyConfig ColonyCfg { get; private set; }
        public MineConfig MineCfg { get; private set; }   // v2.0.0：矿井

        public RegionConfig RegionCfg { get; private set; }
        public FarmConfig FarmCfg { get; private set; }

        public FarmSystem Farm { get; private set; }
        public MineSystem Mine { get; private set; }   // v2.0.0：矿井开采
        public EconomyConfig EconomyCfg { get; private set; }

        public GrowthConfig GrowthCfg { get; private set; }
        public UpkeepConfig UpkeepCfg { get; private set; }

        public TravelConfig TravelCfg { get; private set; }
        public MoraleConfig MoraleCfg { get; private set; }
        public FatigueConfig FatigueCfg { get; private set; }   // v1.0.4：疲劳
        public ComfortConfig ComfortCfg { get; private set; }   // v1.0.5：安抚
        public MayorConfig MayorCfg { get; private set; }   // v1.0.7：市长

        public PlayerState Player { get; private set; }
        public BaseState Base { get; private set; }

        public IStorageSystem Storage { get; private set; }
        public IRegionSystem Regions { get; private set; }

        public ITravelSystem Travel { get; private set; }   // v27：跑商运费
        public IMoraleSystem Morale { get; private set; }   // v29：人心
        public IFatigueSystem Fatigue { get; private set; }   // v1.0.4：干活会累
        public IComfortSystem Comfort { get; private set; }   // v1.0.5：放假/加餐/加薪
        public IContractSystem Contracts { get; private set; }   // v1.0.6：公告板收购单
        public IMayorSystem MayorSys { get; private set; }   // v1.0.7：区长

        /// 当前所在区域（它的据点/仓库就是 Base / Warehouse）
        public RegionDef CurrentRegion { get; private set; }
        public RegionSlot CurrentSlot { get; private set; }

        public ICraftingSystem Crafting { get; private set; }
        public ClothRepairSystem ClothRepair { get; private set; }   // v1.2.1 C2：缝补衣服 60 秒倒计时
        public IBuildingSystem Building { get; private set; }
        public HomeSystem Home { get; private set; }   // v1.2.3 E2：前期占楼
        public HomeRepairConfig HomeRepairCfg { get; private set; }   // v1.2.3 E4：楼体修复配置
        public BuildingRepairSystem HomeRepair { get; private set; }  // v1.2.3 E4：楼体修复
        public HomeTypeConfig HomeTypeCfg { get; private set; }       // v1.2.5 G2：后期自选家类型配置
        public HomeTypeSystem HomeTypes { get; private set; }         // v1.2.5 G2：后期自建家
        public WaterConfig WaterCfg { get; private set; }              // v1.3.0 水A1：水系统基础配置
        public IWaterSystem Water { get; private set; }                // v1.3.0 水A1：污水 / 净化口径

        /// <summary>选楼 → 占一楼 1 号房 → 设为据点；成不成回一句话</summary>
        public string PickHome(string candidateId)
        {
            if (Home == null) return "占楼系统没准备好";
            string msg;
            if (!Home.Occupy(CurrentRegion, Base, candidateId, out msg)) return msg;
            SyncWarehouse();   // v1.2.3 E3：房内自带储物，占楼后立刻计入仓库容量
            EventBus.Publish(new BaseChangedEvent());
            return msg;
        }

        public string HomeSummary()
        {
            return Home != null ? Home.Describe(CurrentRegion, Base) : "";
        }

        public string HomeRoomSummary()
        {
            if (Home == null || Base == null) return "";
            string bedLabel = HomeRepair != null ? HomeRepair.BedLabel(Base) : null;
            return Home.DescribeRoom(Base, bedLabel);
        }

        public string HomeRepairSummary()
        {
            return HomeRepair != null ? HomeRepair.Describe(Base) : "";
        }

        /// <summary>v1.2.3 E4：开始修楼体一个部位；成不成回一句话</summary>
        public string RepairHomePart(string partId, string tierId, int styleIndex)
        {
            if (HomeRepair == null || Base == null || Bag == null || Warehouse == null) return "楼体修复没准备好";
            string msg;
            if (!HomeRepair.Start(Base, Bag, Warehouse, partId, tierId, styleIndex, out msg)) return msg;
            EventBus.Publish(new BaseChangedEvent());
            return msg;
        }

        /// <summary>v1.2.3 E5：点「全修」——按给定顺序把还没修的结构部位排队，自动逐块修</summary>
        public string RepairHomeAll(List<RepairRequest> plans)
        {
            if (HomeRepair == null || Base == null || Bag == null || Warehouse == null) return "楼体修复没准备好";
            string msg;
            if (!HomeRepair.StartAll(Base, Bag, Warehouse, plans, out msg)) return msg;
            EventBus.Publish(new BaseChangedEvent());
            return msg;
        }

        public string HomeRepairQueueSummary()
        {
            return HomeRepair != null ? HomeRepair.QueueSummary(Base) : "";
        }

        /// <summary>v1.2.5 G2：后期选家类型 → 扣建材建成；成不成回一句话</summary>
        public string BuildHome(string typeId)
        {
            if (HomeTypes == null || Base == null || Bag == null || Warehouse == null) return "自建家系统没准备好";
            string msg;
            if (!HomeTypes.Build(Base, Bag, Warehouse, typeId, DisplayName, out msg)) return msg;
            SyncWarehouse();
            EventBus.Publish(new BaseChangedEvent());
            return msg;
        }

        /// <summary>v1.2.5 G2：我的家卡片上的一句话（没自建返回空串）</summary>
        public string HomeBuiltSummary()
        {
            if (HomeTypes == null || Base == null) return "";
            var t = HomeTypes.BuiltType(Base);
            if (t == null) return "";
            string trait = string.IsNullOrEmpty(t.Trait) ? "" : " · " + t.Trait;
            return "自建家：" + t.Name + trait;
        }

        /// <summary>v1.2.3 E3：房内煤气炉做一份罐头（木板×1，先扣仓库再扣背包）</summary>
        public string CookInHome()
        {
            if (Home == null || Base == null || Bag == null || Warehouse == null) return "房内系统没准备好";
            string fuelId = UpkeepCfg != null && !string.IsNullOrEmpty(UpkeepCfg.StoveFuelItemId)
                ? UpkeepCfg.StoveFuelItemId : "wood";
            int fuelCost = UpkeepCfg != null && UpkeepCfg.StoveFuelPerDay > 0 ? UpkeepCfg.StoveFuelPerDay : 1;
            string foodId = "canned_food";
            var stoveDef = FindBuilding("stove");
            if (stoveDef != null && !string.IsNullOrEmpty(stoveDef.ProducesId)) foodId = stoveDef.ProducesId;

            // v1.2.5 G2：有自建家时按自建家厨房规则（加油站不耗木板 / 地堡出 2 份）
            if (HomeTypes != null && HomeTypes.HasBuilt(Base))
            {
                string builtMsg;
                if (!HomeTypes.TryCookBuilt(Base, Bag, Warehouse, fuelId, foodId, out builtMsg)) return builtMsg;
                EventBus.Publish(new BaseChangedEvent());
                return builtMsg;
            }

            string msg;
            if (!Home.TryCook(Base, Bag, Warehouse, fuelId, fuelCost, foodId, 1, out msg)) return msg;
            EventBus.Publish(new BaseChangedEvent());
            return msg;
        }

        void LoadConfigs()
        {
            ItemCfg = ConfigLoader.Load<ItemConfig>("items");
            BuildingCfg = ConfigLoader.Load<BuildingConfig>("buildings");
            RecipeCfg = ConfigLoader.Load<RecipeConfig>("recipes");
            LootCfg = ConfigLoader.Load<LootConfig>("loot");
            BookCfg = ConfigLoader.Load<BookConfig>("books");
            SurvivalCfg = ConfigLoader.Load<SurvivalConfig>("survival");
            EnemyCfg = ConfigLoader.Load<EnemyConfig>("enemies");
            ColonyCfg = ConfigLoader.Load<ColonyConfig>("jobs");
            RegionCfg = ConfigLoader.Load<RegionConfig>("regions");
            EconomyCfg = ConfigLoader.Load<EconomyConfig>("economy");
            GrowthCfg = ConfigLoader.Load<GrowthConfig>("growth");
            FarmCfg = ConfigLoader.Load<FarmConfig>("farm");
            IndustryCfg = ConfigLoader.Load<IndustryConfig>("industry");
            ExpeditionCfg = ConfigLoader.Load<ExpeditionConfig>("expedition");
            UpkeepCfg = ConfigLoader.Load<UpkeepConfig>("upkeep");
            TravelCfg = ConfigLoader.Load<TravelConfig>("travel");
            MoraleCfg = ConfigLoader.Load<MoraleConfig>("morale");
            FatigueCfg = ConfigLoader.Load<FatigueConfig>("fatigue");   // v1.0.4
            ComfortCfg = ConfigLoader.Load<ComfortConfig>("comfort");   // v1.0.5
            MayorCfg = ConfigLoader.Load<MayorConfig>("mayor");   // v1.0.7
            MineCfg = ConfigLoader.Load<MineConfig>("mine");   // v2.0.0：矿井
            BagCfg = ConfigLoader.Load<BagConfig>("bag");
            GoalCfg = ConfigLoader.Load<GoalConfig>("goals");
            VehicleCfg = ConfigLoader.Load<VehicleConfig>("vehicle");
            EndgameCfg = ConfigLoader.Load<EndgameConfig>("endgame");
            RoadCfg = ConfigLoader.Load<RoadConfig>("road");
            HomeRepairCfg = ConfigLoader.Load<HomeRepairConfig>("home_repair");   // v1.2.3 E4
            HomeTypeCfg = ConfigLoader.Load<HomeTypeConfig>("home_types");         // v1.2.5 G2
            WaterCfg = ConfigLoader.Load<WaterConfig>("water");                    // v1.3.0 水A1

            _itemIndex.Clear();
            for (int i = 0; i < ItemCfg.Items.Count; i++)
            {
                var it = ItemCfg.Items[i];
                if (it != null && !string.IsNullOrEmpty(it.Id)) _itemIndex[it.Id] = it;
            }
        }

        void BuildSystems()
        {
            Save = new SaveSystem();
            Tutorial = new Game.Core.Tutorial.TutorialGuide();   // v0.80
            Books = new BookSystem(BookCfg);
            Survival = new SurvivalSystem(SurvivalCfg, Clock.DayLengthSeconds);
            Flashlight = new FlashlightSystem(SurvivalCfg, Clock.DayLengthSeconds);
            ClothRepair = new ClothRepairSystem();   // v1.2.1 C2
            Home = new HomeSystem();                 // v1.2.3 E2
            HomeRepair = new BuildingRepairSystem(HomeRepairCfg, DisplayName);   // v1.2.3 E4
            HomeTypes = new HomeTypeSystem(HomeTypeCfg);   // v1.2.5 G2
            Crafting = new CraftingSystem(RecipeCfg, BuildingCfg, ClothRepair);
            _placement = new CirclePlacement(BaseCenter.x, BaseCenter.z, BaseRadius);
            Building = new BuildingSystem(BuildingCfg, () => Books.Multiplier("build"), _placement);
            Loot = new LootSystem(LootCfg, RegionCfg);   // v19：带上片区偏好
            Colony = new ColonySystem(BuildingCfg, ColonyCfg) { DayLengthSeconds = Clock.DayLengthSeconds };
            Regions = new RegionSystem(RegionCfg, Colony);
            Travel = new TravelSystem(TravelCfg);   // v27：跨区要运费要时间
            Morale = new MoraleSystem(MoraleCfg, ColonyCfg);   // v29：断粮断水扣人心
            Fatigue = new FatigueSystem(FatigueCfg);   // v1.0.4：干活会累
            Comfort = new ComfortSystem(ComfortCfg, ColonyCfg);   // v1.0.5：安抚三档
            Contracts = new ContractSystem();   // v1.0.6：每天 1 张新单，板上 3 张，活 3 天
            MayorSys = new MayorSystem(MayorCfg);   // v1.0.7：区长

            // v1.0.4：把"这个岗位的人平均还剩多少劲"交给车间和农田，它们自己打折
            //         lambda 里现取 Base，避免初始化时 Base 还没建好
            if (Workshop != null)
                Workshop.SetEfficiency(delegate
                {
                    if (Fatigue == null || Base == null) return 1f;
                    return Fatigue.AverageEff(Base.Residents, Workshop.WorkerJobId);
                });
            if (Fatigue != null && MayorCfg != null)
            {
                var fs0 = Fatigue as FatigueSystem;
                if (fs0 != null) fs0.SetMayorFatigueMul(MayorCfg.FatigueMul);
            }

            if (Farm != null && FarmCfg != null)
                Farm.SetEfficiency(delegate
                {
                    if (Fatigue == null || Base == null) return 1f;
                    return Fatigue.AverageEff(Base.Residents, FarmCfg.FarmerJobId);
                });
            Bulletin = new BulletinSystem();   // v30：缺货榜 + 招工榜
            BagGear = new BagSystem(BagCfg, DisplayName);   // v31：背包等级 / 手推车
            Goals = new GoalSystem(GoalCfg);   // v36：主线目标
            Endgame = new EndgameSystem(EndgameCfg != null ? EndgameCfg.Endgame : null);   // v0.44：撤离与结算
            Road = new RoadSystem(RoadCfg);   // v0.45：路上四段
            Death = new DeathSystem();   // v38：死亡结算
            Injury = new InjurySystem(Clock.DayLengthSeconds, SurvivalCfg != null && SurvivalCfg.ReferenceDaySeconds > 1f
                                      ? SurvivalCfg.ReferenceDaySeconds : 600f);   // v39：外伤 / 感染
            Consume = new ConsumeSystem(ItemCfg, Injury);   // v39：吃 / 喝 / 吃药 / 包扎
            Water = new WaterSystem(WaterCfg, ItemCfg);     // v1.3.0 水A1：污水不可直饮、可净化
            Vehicles = new VehicleSystem(VehicleCfg, DisplayName);   // v33：采集队的车
            VehicleService = new VehicleServiceSystem(Vehicles, DisplayName);   // v34：耐久与保养
            LootEstimate = new LootEstimateSystem(Loot);   // v32：搜刮点预估产出
            Combat = new CombatSystem();
            Ranged = new RangedSystem();   // v1.0.2 远程武器
            AiCraft = new AiCraftSystem(ItemCfg);

            // v10：经济
            Market = new MarketSystem(EconomyCfg);
            Wage = new WageSystem(EconomyCfg, ColonyCfg);
            JobTest = new JobTestSystem(EconomyCfg);
            Growth = new GrowthSystem(GrowthCfg);
            Farm = new FarmSystem(FarmCfg);
            Mine = new MineSystem(MineCfg);   // v2.0.0
            Wallet = new Wallet(EconomyCfg != null ? EconomyCfg.StartMoney : 30);

            Storage = new StorageSystem(BuildingCfg, HomeTypes);
            Bag = new Inventory(WeightOf, BaseMaxWeight, VolumeOf, 30f, 12);
            Warehouse = new Inventory(WeightOf, 0f, VolumeOf, 0f, 0);
            Workshop = new WorkshopSystem(IndustryCfg, RecipeCfg, Warehouse);   // v22：车间吃仓库的料
            Expedition = new ExpeditionSystem(ExpeditionCfg, Loot, Vehicles, WeightOf,
                VehicleService, SpotDistanceKm, RoadFactorOf, VolumeOf);   // v33 载重 / v34 里程 / v35 路况 / v0.43 容积
            if (Expedition != null && ColonyCfg != null && ColonyCfg.FoodIds != null)
                Expedition.SetFoodIds(ColonyCfg.FoodIds);   // 采集队也吃这几样
            Upkeep = new UpkeepSystem(UpkeepCfg, BuildingCfg);   // v25：灶台烧柴、围墙折旧

            BuildEndgameAdvice();   // v0.51：把真实产率/工资/收购价喂给"怎么补"
            if (Colony != null && UpkeepCfg != null)
            {
                // 灶台、集水器的产出都归 Upkeep（要烧料/换布），Colony 别再白送一份
                Colony.NoAutoProduceBuildingIds = new System.Collections.Generic.List<string>();
                if (!string.IsNullOrEmpty(UpkeepCfg.StoveBuildingId)) Colony.NoAutoProduceBuildingIds.Add(UpkeepCfg.StoveBuildingId);
                if (!string.IsNullOrEmpty(UpkeepCfg.CollectorBuildingId)) Colony.NoAutoProduceBuildingIds.Add(UpkeepCfg.CollectorBuildingId);
                if (WaterCfg != null && !string.IsNullOrEmpty(WaterCfg.WellBuildingId))
                {
                    // v1.3.2 水C2：水井按污染率逐份抽水，产出归 WaterSystem，Colony 别重复自动产
                    Colony.NoAutoProduceBuildingIds.Add(WaterCfg.WellBuildingId);
                }
                if (WaterCfg != null && !string.IsNullOrEmpty(WaterCfg.PurifierBuildingId))
                {
                    // v1.3.2 水C4：净水机每日净化归 WaterSystem，Colony 别重复自动产
                    Colony.NoAutoProduceBuildingIds.Add(WaterCfg.PurifierBuildingId);
                }
            }
            RefreshBagCapacity();

            Player = new PlayerState();
            Base = new BaseState();
            Companion = GetComponent<CompanionAgent>();
            if (Companion == null) Companion = gameObject.AddComponent<CompanionAgent>();
            // v1.0.3：同伴会打会挨打
            if (Companion.Combat == null) Companion.Combat = Companion.gameObject.AddComponent<Companion.CompanionCombat>();
            if (Companion.Combat != null) Companion.Combat.ResetHp(CompanionHp);
            Companion.ContextProvider = BuildContext;
        }

        /// 升级报价（界面显示"缺什么、差几级工作台"用）
        public BagUpgradeQuote BagQuote()
        {
            return BagGear != null ? BagGear.Quote(BagLevel, Base, Warehouse) : null;
        }

        /// 升一级背包。材料从据点仓库扣
        public bool UpgradeBag()
        {
            if (BagGear == null) return false;
            int newLevel;
            string why;
            bool ok = BagGear.TryUpgrade(BagLevel, Base, Warehouse, out newLevel, out why);
            if (!ok) { EventBus.Publish(new ToastEvent(why)); return false; }

            BagLevel = newLevel;
            RefreshBagCapacity();
            EventBus.Publish(new ToastEvent("背包升到 Lv" + BagLevel + "，现在能背 " + Bag.MaxWeight.ToString("0") + " 公斤 / "
                + Bag.MaxVolume.ToString("0") + " 升 / " + Bag.MaxSlots + " 格"));
            EventBus.Publish(new BaseChangedEvent());
            return true;
        }

        /// 造手推车（一次，造了就一直在）
        public bool BuildCart()
        {
            if (BagGear == null) return false;
            if (CartBuilt) { EventBus.Publish(new ToastEvent("手推车已经造好了")); return false; }

            string why;
            if (!BagGear.TryBuildCart(Base, Warehouse, out why)) { EventBus.Publish(new ToastEvent(why)); return false; }

            CartBuilt = true;
            EventBus.Publish(new ToastEvent("手推车造好了：推着出门多背 " + BagGear.CartBonus.ToString("0") + " 公斤 / "
                + BagGear.CartVolume.ToString("0") + " 升，但跑不动"));
            EventBus.Publish(new BaseChangedEvent());
            return true;
        }

        /// 路上：选一个选项过这一段（四段都过就结算）
        public bool RoadChoose(int optionIndex, out string message)
        {
            message = "";
            if (RoadState == null || !RoadState.Active) { message = "没在路上"; return false; }

            var leg = Road.EventOf(RoadState, RoadState.Leg);
            if (leg == null || leg.Options == null || optionIndex < 0 || optionIndex >= leg.Options.Count)
            { message = "没有这个选项"; return false; }

            var opt = leg.Options[optionIndex];
            if (!Road.CanAfford(opt, Wallet, Warehouse))
            {
                message = "拿不出这个代价（钱或料不够），只能选另一条";
                return false;
            }

            var rng = new System.Random(Clock != null ? Clock.Day * 977 + RoadState.Leg * 37 + optionIndex : 1);
            var r = Road.Step(RoadState, optionIndex, Wallet, Warehouse, Base.Residents, rng);
            RoadResult = r;
            message = r.Text;

            if (r.Arrived)
            {
                var ctx = new EndgameContext
                {
                    Bag = Bag, Warehouse = Warehouse, Base = Base,
                    Day = Clock != null ? Clock.Day : 1,
                    Cash = Wallet != null ? Wallet.Cash : 0,
                    GoalsDone = GoalsDoneCount(), GoalsTotal = GoalsTotalCount(),
                    VehiclesOwned = Vehicles != null ? Vehicles.SaveOwned() : new System.Collections.Generic.List<string>()
                };
                string wearNote;
                int roadWear = RoadState != null ? RoadState.Wear : 0;
                ApplyRoadWearToVehicle(out wearNote);                                       // v0.56：磕碰折成真磨损
                if (wearNote.Length > 0) EventBus.Publish(new ToastEvent(wearNote));
                Ending = Endgame.Settle(ctx, roadWear);   // v0.47：路上硬闯太多降一档
                Ended = true;
                RoadOpen = false;
                EndingOpen = true;
                EventBus.Publish(new ToastEvent("到了山口（评级 " + Ending.Grade + "）"));
                Debug.Log("[撤离] 抵达。第 " + Ending.Day + " 天，评级 " + Ending.Grade);
                EventBus.Publish(new BaseChangedEvent());
                return true;
            }

            if (r.TurnedBack)
            {
                // 折返：人和车都在，东西没了，还得耽误几天
                if (RoadState.DelayDays > 0 && Clock != null)
                    for (int i = 0; i < RoadState.DelayDays; i++) Clock.SkipToNextDay();
                string backWearNote;
                ApplyRoadWearToVehicle(out backWearNote);                                   // v0.56：折返也算磕过
                if (backWearNote.Length > 0) EventBus.Publish(new ToastEvent(backWearNote));
                RoadOpen = false;
                if (Clock != null) Clock.Paused = false;
                EventBus.Publish(new ToastEvent("折返回据点（耽误了几天）"));
                EventBus.Publish(new BaseChangedEvent());
                return true;
            }

            EventBus.Publish(new BaseChangedEvent());
            return true;
        }

        /// 建 / 拆 / 升级储物箱后同步容量
        void SyncWarehouse()
        {
            if (Storage == null || Warehouse == null) return;
            Storage.SyncCapacity(Base, Warehouse);

            // 容量被拆小了（理论上拆除前会拦住），这里兜底提示，绝不丢东西
            if (Warehouse.CurrentWeight > Warehouse.MaxWeight + 0.0001f)
                Debug.LogWarning("[仓库] 已用容量超过上限，先把货搬出来：" +
                                 Warehouse.CurrentWeight.ToString("0.0") + "/" + Warehouse.MaxWeight.ToString("0.0"));
        }

        /// v0.76：据点里有没有某个建筑（找"有没有床"用）
        public bool HasBuilt(string id)
        {
            if (Base == null || Base.Buildings == null) return false;
            for (int i = 0; i < Base.Buildings.Count; i++)
            {
                BuildingInstance b = Base.Buildings[i];
                if (b != null && b.Id == id) return true;
            }
            return false;
        }

        BuildingDef FindBuilding(string id)
        {
            if (BuildingCfg == null || BuildingCfg.Buildings == null) return null;
            for (int i = 0; i < BuildingCfg.Buildings.Count; i++)
                if (BuildingCfg.Buildings[i] != null && BuildingCfg.Buildings[i].Id == id) return BuildingCfg.Buildings[i];
            return null;
        }

        void OnTick(TickEvent e)
        {
            Survival.Tick(e.DeltaTime, Player, e.IsNight);

            // v1.2.1 C2：缝补衣服走现实 60 秒倒计时，到点切「完好干净」
            if (ClothRepair != null && ClothRepair.Tick(e.DeltaTime))
            {
                EventBus.Publish(new BaseChangedEvent());
                EventBus.Publish(new ToastEvent("衣服缝补好了（完好干净）"));
            }

            // v1.2.3 E4：楼体修复走现实倒计时，到点记进家状态；E5：全修队列修完一块自动接下一块
            if (HomeRepair != null && Base != null)
            {
                string donePart, doneTier;
                if (HomeRepair.Tick(e.DeltaTime, Base, out donePart, out doneTier))
                {
                    EventBus.Publish(new BaseChangedEvent());
                    EventBus.Publish(new ToastEvent("楼体修好了一块：" + HomeRepair.TierName(donePart, doneTier)));
                    string nextMsg = HomeRepair.ContinueQueue(Base, Bag, Warehouse);
                    if (!string.IsNullOrEmpty(nextMsg))
                    {
                        EventBus.Publish(new ToastEvent(nextMsg));
                        EventBus.Publish(new BaseChangedEvent());
                    }
                }
            }

            // v39：外伤流血 / 感染恶化（死不了，但一直拖着你）
            InjuryTickResult inj = Injury.Tick(e.DeltaTime, Player);
            if (inj.JustInfected)
                EventBus.Publish(new ToastEvent("伤口没包，开始感染了（用绷带）"));

            // v36：主线目标每秒核一次（够快，又不至于每个心跳都翻背包）
            _goalTimer += e.DeltaTime;
            if (_goalTimer >= 1f)
            {
                _goalTimer = 0f;
                CheckGoals();
                CheckEndgameReady();   // v0.48：八项凑齐了要主动喊一声
            }

            if (Flashlight.Tick(Player, e.DeltaTime))
                EventBus.Publish(new ToastEvent("手电没电了，按 R 换电池"));
            Colony.Tick(e.DeltaTime, Base, Bag);

            if (CurrentSlot != null && !CurrentSlot.Cleared && IsRegionCleared())
            {
                CurrentSlot.Cleared = true;
                EventBus.Publish(new RegionClearedEvent());
                EventBus.Publish(new ToastEvent(CurrentRegion.Name + " 已稳定，下一片区域解锁（区域页可进入）"));
                Debug.Log("[区域] " + CurrentRegion.Name + " 达成：居民 " + Base.Residents.Count + " 人，建筑 " +
                          Base.DistinctBuildingTypes + " 类，口粮 " + Colony.FoodDaysLeft(Base, Bag).ToString("0.0") + " 天");
            }
        }

        /// 区域是否达标（居民数 / 建筑种类 / 存粮天数，三个都要满足）
        public bool IsRegionCleared()
        {
            if (Regions == null || CurrentRegion == null) return false;
            return Regions.IsCleared(Base, Bag, CurrentRegion, NeedResidents, NeedBuildingTypes, NeedFoodDays);
        }

        /// 这片区域自己的通关条件（给界面显示，区域里没填就用全局默认）
        public int RegionNeedResidents { get { return Regions != null ? Regions.NeedResidents(CurrentRegion, NeedResidents) : NeedResidents; } }
        public int RegionNeedBuildingTypes { get { return Regions != null ? Regions.NeedBuildingTypes(CurrentRegion, NeedBuildingTypes) : NeedBuildingTypes; } }

        /// 读档后把成长算一遍：老档没天赋的按收编规则补抽，乘数重新算
        void RestoreGrowth()
        {
            if (Growth == null || _slots == null) return;
            foreach (var kv in _slots)
            {
                var residents = kv.Value.Base.Residents;
                for (int i = 0; i < residents.Count; i++) Growth.InitNew(residents[i]);
            }
        }

        /// v34：这辆车的三档保养报价
        public List<ServiceQuote> ServiceQuotes(string vehicleId)
        {
            if (VehicleService == null) return new List<ServiceQuote>();
            return VehicleService.Quotes(vehicleId, Base, Warehouse, Wallet);
        }

        public bool IsAway(string name) { return Base != null && Base.IsAway(name); }



        public List<BuildingInstance> Workshops()
        {
            var list = new List<BuildingInstance>();
            if (Base == null || Workshop == null) return list;
            for (int i = 0; i < Base.Buildings.Count; i++)
                if (Workshop.IsWorkshop(Base.Buildings[i])) list.Add(Base.Buildings[i]);
            return list;
        }

        public int WorkshopWorkerCount() { return Workshop != null ? Workshop.WorkerCount(Base) : 0; }


        /// 下单：配方 + 件数
        public bool SetWorkOrder(BuildingInstance b, string recipeId, int count)
        {
            if (Workshop == null || !Workshop.SetOrder(b, recipeId, count)) return false;
            var r = Workshop.RecipeOf(recipeId);
            EventBus.Publish(new ToastEvent("车间下单：" + (r != null ? r.Name : recipeId) + " ×" + b.WorkLeft));
            EventBus.Publish(new BaseChangedEvent());
            return true;
        }

        public void CancelWorkOrder(BuildingInstance b)
        {
            if (Workshop == null) return;
            Workshop.CancelOrder(b);
            EventBus.Publish(new BaseChangedEvent());
        }

        /// 自己动手做一件（不占工人）
        public bool WorkshopMakeNow(BuildingInstance b)
        {
            if (Workshop == null) return false;
            string made = "";
            int madeN = 0;
            string why = "";
            var r = b != null ? Workshop.RecipeOf(b.WorkRecipe) : null;
            if (r == null) why = "先选个订单";
            else if (!Workshop.MakeOne(b, out made, out madeN)) why = "料不够或仓库满了";

            if (why.Length == 0)
            {
                EventBus.Publish(new ToastEvent("自己动手：" + DisplayName(r.OutputId) + " ×" + madeN));
                EventBus.Publish(new BaseChangedEvent());
                return true;
            }
            EventBus.Publish(new ToastEvent(why));
            return false;
        }

        /// 车间行状态文案
        public string WorkshopText(BuildingInstance b)
        {
            if (b == null || Workshop == null) return "";
            if (string.IsNullOrEmpty(b.WorkRecipe) || b.WorkLeft <= 0) return "没订单";
            var r = Workshop.RecipeOf(b.WorkRecipe);
            return (r != null ? r.Name : b.WorkRecipe) + "　还剩 " + b.WorkLeft + " 件";
        }


        /// 当前据点里的农田（按建造顺序）
        public List<BuildingInstance> FarmPlots()
        {
            var list = new List<BuildingInstance>();
            if (Base == null || Farm == null) return list;
            for (int i = 0; i < Base.Buildings.Count; i++)
                if (Farm.IsFarm(Base.Buildings[i])) list.Add(Base.Buildings[i]);
            return list;
        }

        /// 手动播种：种子先找仓库，再找背包
        public bool SowPlot(BuildingInstance b)
        {
            if (b == null || Farm == null) return false;
            int today = Clock.Day;
            if (Farm.Sow(b, Warehouse, today)) { EventBus.Publish(new BaseChangedEvent()); return true; }
            if (Farm.Sow(b, Bag, today)) { EventBus.Publish(new BaseChangedEvent()); return true; }
            return false;
        }

        /// 手动收获：进仓库
        public int HarvestPlot(BuildingInstance b)
        {
            if (b == null || Farm == null) return 0;
            int n = Farm.Harvest(b, Warehouse, Clock.Day);
            if (n > 0) EventBus.Publish(new BaseChangedEvent());
            return n;
        }

        /// 一块田的状态，界面直接显示
        public string FarmPlotText(BuildingInstance b)
        {
            if (b == null || Farm == null) return "";
            if (Farm.IsEmpty(b)) return "空着，没播";
            if (Farm.IsRipe(b, Clock.Day)) return "熟了，可收 " + Farm.YieldOf(b) + " 颗";
            return "长着呢，还要 " + Farm.DaysLeft(b, Clock.Day) + " 天";
        }

        public int FarmerCount()
        {
            return Farm != null ? Farm.FarmerCount(Base) : 0;
        }


        /// 把可用材料拼成一段给模型看的清单
        public string MaterialList()
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < ItemCfg.Items.Count; i++)
            {
                ItemDef it = ItemCfg.Items[i];
                if (it == null || string.IsNullOrEmpty(it.Id)) continue;
                if (it.Category != "material") continue;
                sb.Append(it.Id + "=" + it.Name + "；");
            }
            return sb.ToString();
        }

        /// 生成一个玩家自定物品（异步）。调用后轮询 AiBusy / AiStatus。
        public async void GenerateCustomItemAsync(string idea)
        {
            if (AiBusy) return;

            string prompt = (idea ?? "").Trim();
            if (prompt.Length == 0) { AiStatus = "先写一句你想要什么"; return; }

            AiBusy = true;
            AiLast = null;
            AiStatus = "正在生成…";

            try
            {
                AiSettingsData cfg = AiSettings.Load();

                AiCallResult call = await AiClient.ChatAsync(cfg, AiPrompt.System(), AiPrompt.User(prompt, MaterialList()));
                if (!call.Ok) { AiStatus = call.Error; return; }

                string err;
                AiItemDraft draft = AiJsonParser.ParseDraft(call.Text, out err);
                if (draft == null) { AiStatus = err; return; }

                AiCraftResult r = AiCraft.Build(draft);
                if (!r.Ok) { AiStatus = "AI 的答案不合规：" + r.Error; return; }

                AiLast = r;
                AiStatus = "生成好了：" + r.Item.Name + "（点「采纳」加入合成台）";
            }
            catch (System.Exception e)
            {
                AiStatus = "出错了：" + e.Message;
            }
            finally
            {
                AiBusy = false;
            }
        }


        RegionSlot NewSlot(string id)
        {
            var slot = new RegionSlot(id, new BaseState(), new Inventory(WeightOf, 0f, VolumeOf, 0f, 0));
            if (Storage != null) Storage.SyncCapacity(slot.Base, slot.Warehouse);
            return slot;
        }

        /// 读档：按存档里的每片区域重建状态
        void LoadRegions(SaveData d)
        {
            _slots.Clear();

            string firstId = Regions != null && Regions.First != null ? Regions.First.Id : "region_1";

            if (d.Regions != null)
                for (int i = 0; i < d.Regions.Count; i++)
                {
                    var rs = d.Regions[i];
                    if (rs == null) continue;

                    string id = string.IsNullOrEmpty(rs.RegionId) ? firstId : rs.RegionId;
                    if (_slots.ContainsKey(id)) continue;
                    if (Regions != null && Regions.DefOf(id) == null)
                    {
                        Debug.LogWarning("[区域] 存档里的区域 " + id + " 在 regions.json 里已经没有了，跳过。");
                        continue;
                    }

                    var slot = NewSlot(id);
                    slot.Base.LoadFrom(rs.BuildingList, rs.Residents, rs.Expeditions);
                    slot.Base.HomeCandidateId = rs.HomeCandidateId ?? "";
                    slot.Base.HomeFloor = rs.HomeFloor < 1 ? 1 : rs.HomeFloor;
                    slot.Base.HomeRoom = rs.HomeRoom;
                    slot.Base.HomeSet = rs.HomeSet && !string.IsNullOrEmpty(slot.Base.HomeCandidateId);
                    slot.Base.HomeTypeId = rs.HomeTypeId ?? "";
                    slot.Base.HomeDoorTier = rs.HomeDoorTier ?? "";
                    slot.Base.HomeDoorStyle = rs.HomeDoorStyle;
                    slot.Base.HomeWindowTier = rs.HomeWindowTier ?? "";
                    slot.Base.HomeWindowStyle = rs.HomeWindowStyle;
                    slot.Base.HomeFloorTier = rs.HomeFloorTier ?? "";
                    slot.Base.HomeFloorStyle = rs.HomeFloorStyle;
                    slot.Base.HomeLightTier = rs.HomeLightTier ?? "";
                    slot.Base.HomeLightStyle = rs.HomeLightStyle;
                    slot.Base.HomeBedTier = rs.HomeBedTier ?? "";
                    slot.Base.HomeBedStyle = rs.HomeBedStyle;
                    slot.Base.HomeRepairPart = rs.HomeRepairPart ?? "";
                    slot.Base.HomeRepairTier = rs.HomeRepairTier ?? "";
                    slot.Base.HomeRepairStyle = rs.HomeRepairStyle;
                    slot.Base.HomeRepairRemaining = rs.HomeRepairRemaining;
                    slot.Base.HomeRepairQueue.Clear();
                    if (rs.HomeRepairQueue != null)
                        for (int qi = 0; qi < rs.HomeRepairQueue.Count; qi++)
                            if (!string.IsNullOrEmpty(rs.HomeRepairQueue[qi])) slot.Base.HomeRepairQueue.Add(rs.HomeRepairQueue[qi]);
                    slot.Cleared = rs.Cleared;
                    LoadDroppedBags(slot, rs);   // v39
                    if (Storage != null) Storage.SyncCapacity(slot.Base, slot.Warehouse);
                    if (rs.Warehouse != null) slot.Warehouse.LoadFrom(rs.Warehouse);
                    _slots[id] = slot;
                }

            if (_slots.Count == 0) { ResetRegions(); return; }

            string cur = string.IsNullOrEmpty(d.CurrentRegionId) ? firstId : d.CurrentRegionId;
            Activate(_slots.ContainsKey(cur) ? _slots[cur] : NewSlotOrFirst());
        }

        /// 第一个待业居民的下标（没有 = -1）
        public int FirstIdleResident()
        {
            if (Base == null) return -1;
            for (int i = 0; i < Base.Residents.Count; i++)
                if (Base.Residents[i].Job == ColonySystem.JobIdle) return i;
            return -1;
        }

        /// 公告板派工：把一个待业的人派到缺人的岗位（上班岗位要先考核，这里不许绕）
        public bool AssignIdleToJob(string jobId)
        {
            if (Base == null || Colony == null) return false;

            var def = Colony.JobDef(jobId);
            if (def == null) { EventBus.Publish(new ToastEvent("没这个岗位")); return false; }
            if (!string.IsNullOrEmpty(def.TestTag))
            {
                EventBus.Publish(new ToastEvent(def.Name + "要先去集市页考核通过才能上岗"));
                return false;
            }

            int index = FirstIdleResident();
            if (index < 0)
            {
                EventBus.Publish(new ToastEvent("没有待业的人，先把现有的岗位调一调"));
                return false;
            }

            string who = Base.Residents[index].Name;
            if (!Colony.AssignJob(Base, index, jobId)) { EventBus.Publish(new ToastEvent("派工失败")); return false; }

            EventBus.Publish(new ToastEvent(who + "去" + def.Name + "上班了（每天 " + def.Wage + " 元工资）"));
            EventBus.Publish(new BaseChangedEvent());
            return true;
        }


        /// 收编一名居民（技能随机，默认岗位：采集）
        public string RecruitResident()
        {
            string name = "居民" + (Base.Residents.Count + 1);
            if (!Colony.Recruit(Base, name, "gather")) return null;

            var r = Base.Residents[Base.Residents.Count - 1];
            if (Growth != null) Growth.InitNew(r);
            if (Morale != null) Morale.Init(r);

            var traitDef = Growth != null ? Growth.TraitOf(r.Trait) : null;
            string jobName = Colony.JobDef(r.Job) != null ? Colony.JobDef(r.Job).Name : r.Job;
            EventBus.Publish(new ToastEvent(name + " 加入据点，天赋「" + (traitDef != null ? traitDef.Name : "无") +
                "」，技能 " + (r.Skill * 100f).ToString("0") + "%，岗位：" + jobName));
            return name;
        }

        /// 给第 index 名居民换岗（循环切换）
        public void CycleResidentJob(int index)
        {
            if (Base == null || index < 0 || index >= Base.Residents.Count) return;

            var r = Base.Residents[index];
            r.Job = Colony.NextJob(r.Job);

            var def = Colony.JobDef(r.Job);
            EventBus.Publish(new ToastEvent(r.Name + " 改去" + (def != null ? def.Name : r.Job) +
                (def != null && !string.IsNullOrEmpty(def.Desc) ? "（" + def.Desc + "）" : "")));
        }

        /// 这名居民每天能产什么，给界面显示
        public string ResidentOutputText(Resident r)
        {
            string itemId;
            int n = Colony.OutputOf(r, out itemId);
            if (n <= 0 || string.IsNullOrEmpty(itemId)) return "不产出";
            return DisplayName(itemId) + " +" + n + "/天";
        }

        void OnDayGain(DayGainEvent e)
        {
            string text = "今日产出：";
            if (e.Items == null || e.Items.Count == 0) text += "无";
            else
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < e.Items.Count; i++)
                {
                    if (i > 0) sb.Append("　");
                    sb.Append(DisplayName(e.Items[i].Key) + " +" + e.Items[i].Value);
                }
                text += sb.ToString();
            }

            if (e.IdleCount > 0) text += "　（" + e.IdleCount + " 人待业）";
            EventBus.Publish(new ToastEvent(text));
        }

        /// 考核完把人派上岗
        public bool AssignPaidJob(int index, string jobId, int tier)
        {
            if (Base == null || index < 0 || index >= Base.Residents.Count) return false;
            var def = Colony.JobDef(jobId);
            if (def == null) { EventBus.Publish(new ToastEvent("没有这个岗位")); return false; }

            var r = Base.Residents[index];
            r.Job = jobId;
            r.Tier = tier < 1 ? 1 : (tier > 3 ? 3 : tier);
            r.Efficiency = 1f;

            EventBus.Publish(new BaseChangedEvent());
            EventBus.Publish(new ToastEvent(r.Name + " 上岗：" + def.Name + "（" + TierName(r.Tier) +
                "，日薪 " + Wage.WageOf(r) + " 元，带回 " + Wage.IncomeOf(r) + " 元）"));
            return true;
        }

        /// 学技能（技能点来自升级）
        public bool LearnSkill(int index, string skillId)
        {
            if (Base == null || index < 0 || index >= Base.Residents.Count) return false;
            if (Growth == null) return false;

            string msg;
            bool ok = Growth.Learn(Base.Residents[index], skillId, out msg);
            if (!string.IsNullOrEmpty(msg)) EventBus.Publish(new ToastEvent(msg));
            if (ok) EventBus.Publish(new BaseChangedEvent());
            return ok;
        }

        /// 一个人离下一级还差多少经验（界面显示用）
        public float ExpProgress(Resident r)
        {
            if (r == null || Growth == null) return 0f;
            if (r.Level >= Growth.MaxLevel) return 1f;
            int need = Growth.ExpNeed(r.Level);
            return need <= 0 ? 1f : (float)r.Exp / need;
        }

        public string TraitName(Resident r)
        {
            if (r == null || Growth == null) return "";
            var t = Growth.TraitOf(r.Trait);
            return t != null ? t.Name : "无天赋";
        }

        /// 一个人身上的技能名，用逗号连起来
        public string LearnedText(Resident r)
        {
            if (r == null || Growth == null || r.Learned.Count == 0) return "没学技能";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < r.Learned.Count; i++)
            {
                var sk = Growth.SkillOf(r.Learned[i]);
                if (i > 0) sb.Append("、");
                sb.Append(sk != null ? sk.Name : r.Learned[i]);
            }
            return sb.ToString();
        }

        /// 一天的工资结算（自然过天和睡觉都走这里，别开两条路）
        public void SettleEconomy(int day)
        {
            if (Wallet == null || Base == null || Wage == null) return;

            // 先长经验（可能升级、拿技能点），再算这一天的工资
            if (Growth != null)
            {
                GrowthDayResult g = Growth.DailyExp(Base);
                if (g.LevelUps > 0)
                    EventBus.Publish(new ToastEvent("升级：" + g.LevelUpNames + "（各得 1 技能点，人口页可学技能）"));
            }

            // v1.0.7：有区长就给人心的日结算加一档
            if (Morale != null)
                Morale.MayorBonus = (MayorSys != null && MayorSys.HasMayor(Base) && MayorCfg != null)
                    ? MayorCfg.MoraleBonus : 0f;

            // v1.0.4：先结疲劳（在岗的涨、待业的降），后面农民车间用的是刚算出来的劲
            if (Fatigue != null)
                Fatigue.Day(Base.Residents, null);

            // v21：农民先下地（收熟的、播空的），再算工资
            if (Farm != null)
            {
                var fd = Farm.FarmerDay(Base, Warehouse, day);
                if (fd.Any)
                {
                    var sb = new System.Text.StringBuilder("农民干活：");
                    if (fd.Harvested > 0) sb.Append("收" + DisplayName(Farm.CropItemId) + " " + fd.Harvested + " 颗　");
                    if (fd.Sowed > 0) sb.Append("播 " + fd.Sowed + " 块地　");
                    if (fd.RipeNotTaken > 0) sb.Append(fd.RipeNotTaken + " 块熟了仓库塞不下　");
                    if (fd.NoSeed > 0) sb.Append("缺菜种，有空地没播　");
                    EventBus.Publish(new ToastEvent(sb.ToString().TrimEnd('　')));
                }
            }

            // v2.0.0：矿井开采（矿工挖矿，进仓库）
            if (Mine != null)
            {
                int miners = 0;
                if (Base.Residents != null)
                    for (int i = 0; i < Base.Residents.Count; i++)
                    {
                        var rs = Base.Residents[i];
                        if (rs != null && rs.Job == "miner") miners++;
                    }
                var md = Mine.Day(Base, miners, Warehouse);
                if (md.Ore > 0)
                    EventBus.Publish(new ToastEvent("矿井出" + DisplayName(Mine.Cfg.OreItemId) + " " + md.Ore + " 块"));
                else if (md.Full)
                    EventBus.Publish(new ToastEvent("矿石挖出来了，仓库塞不下"));
                else if (md.NoMine)
                    EventBus.Publish(new ToastEvent("有矿工没矿井，白拿工钱"));
                else if (md.NoMiner)
                    EventBus.Publish(new ToastEvent("矿井闲着，没人下井"));
            }

            // v22：车间按订单开工（工人按车间顺序进厂）
            if (Workshop != null)
            {
                var wd = Workshop.Day(Base);
                if (wd.Any)
                {
                    var sb = new System.Text.StringBuilder("车间开工：");
                    if (wd.Items != null && wd.Items.Count > 0)
                        for (int i = 0; i < wd.Items.Count; i++)
                            sb.Append(DisplayName(wd.Items[i].Key) + " +" + wd.Items[i].Value + "　");
                    if (wd.NoMaterial > 0) sb.Append("料不够停了　");
                    if (wd.IdleWorkers > 0) sb.Append(wd.IdleWorkers + " 个工人没订单闲着　");
                    EventBus.Publish(new ToastEvent(sb.ToString().TrimEnd('　')));
                }
            }

            // v23：采集队每天搜一次，到点自动归队
            if (Expedition != null)
            {
                var ex = Expedition.Day(Base, Warehouse, day * 13);
                if (ex.Any)
                {
                    var sb = new System.Text.StringBuilder("采集队：");
                    if (ex.Items != null && ex.Items.Count > 0)
                        for (int i = 0; i < ex.Items.Count; i++)
                            sb.Append(DisplayName(ex.Items[i].Key) + " +" + ex.Items[i].Value + "　");
                    if (ex.RiskDays > 0) sb.Append("遇上怪空手 " + ex.RiskDays + " 次　");
                    if (ex.HungryDays > 0) sb.Append("没饭吃少搜几次　");
                    if (ex.FuelShortDays > 0) sb.Append(ex.FuelShortDays + " 队没" + DisplayName(Vehicles.FuelItemId) + "，车动不了　");
                    if (ex.OverflowItems > 0) sb.Append("装不下丢野外 " + ex.OverflowItems + " 件（载重上限 " + ex.CapWeight.ToString("0") + " 公斤）　");
                    if (ex.BreakdownDays > 0) sb.Append(ex.BreakdownDays + " 队车坏在半路，空手提前回来了　");
                    if (ex.FuelShortDays > 0 && VehicleService != null) sb.Append("（机油到期的车更费油）　");
                    if (ex.Returned != null && ex.Returned.Count > 0)
                        sb.Append("回来了：" + string.Join("、", ex.Returned.ToArray()) + "　");
                    EventBus.Publish(new ToastEvent(sb.ToString().TrimEnd('　')));
                }
            }

            // v34：修车铺推进（到日子才修好，不是点一下就完）
            if (VehicleService != null)
            {
                var sv = VehicleService.Day();
                if (sv.Any)
                {
                    EventBus.Publish(new ToastEvent("修车铺：" + sv.FinishedVehicleName + sv.FinishedTierName +
                        "做完了（" + sv.FinishedWearName + " 换新），现在 " +
                        (sv.FinishedVehicleId != null ? VehicleKmText(sv.FinishedVehicleId) : "") ));
                    EventBus.Publish(new BaseChangedEvent());
                }
            }

            // v25：每日开销——灶台烧柴做饭、集水器换布蓄水、充电站充电，最后算围墙折旧
            if (Upkeep != null && Warehouse != null)
            {
                UpkeepDayResult up = Upkeep.Day(Base, Warehouse, Player, IsPlayerInBase());
                if (up.Any)
                {
                    var sb = new System.Text.StringBuilder("据点开销：");
                    if (up.StoveProduced > 0)
                        sb.Append("灶台烧 " + up.StoveFuelUsed + " 份" + DisplayName(up.FuelName) +
                                  "，做了 " + up.StoveProduced + " 份" + DisplayName(up.ProductName) + "　");
                    if (up.StoveNoFuel > 0)
                        sb.Append(up.StoveNoFuel + " 台灶台没柴熄火，今天没做饭　");
                    if (up.CollectorProduced > 0)
                        sb.Append("集水器换 " + up.CollectorFilterUsed + " 块" + DisplayName(up.FilterName) +
                                  "，蓄了 " + up.CollectorProduced + " 份" + DisplayName(up.CollectorProductName) + "　");
                    if (up.CollectorNoFilter > 0)
                        sb.Append(up.CollectorNoFilter + " 台集水器没滤布，一点水没出　");
                    if (up.ChargerCharged > 0f)
                        sb.Append("充电站烧 " + up.ChargerFuelUsed + " 份" + DisplayName(up.ChargerFuelName) +
                                  "，手电充了 " + up.ChargerCharged.ToString("0") + "%　");
                    if (up.ChargerNoFuel > 0)
                        sb.Append("充电站没" + DisplayName(up.ChargerFuelName) + "，手电没充上　");
                    if (up.ChargerAway > 0)
                        sb.Append("你人在外面，充电站没给手电充　");
                    if (up.WarehouseFull > 0) sb.Append("仓库塞满了，做好的没地方放　");
                    if (up.WallsDecayed > 0) sb.Append(up.WallsDecayed + " 段围墙掉耐久　");
                    if (up.WallsCollapsed > 0) sb.Append(up.WallsCollapsed + " 段围墙塌了（要重造）　");
                    EventBus.Publish(new ToastEvent(sb.ToString().TrimEnd('　')));
                    if (up.WallsCollapsed > 0) EventBus.Publish(new BaseChangedEvent());
                }
            }

            // v1.3.2 水C2：水井每天抽 2 份地下水，逐份按污染率出污水/净水，装进仓库
            if (Water != null && Warehouse != null)
            {
                WaterWellDayResult wr = Water.DrawWells(Base, Warehouse, new System.Random(day * 104729 + 17));
                if (wr.Any)
                {
                    var sb = new System.Text.StringBuilder("水井抽水：");
                    if (wr.Drawn > 0)
                        sb.Append("共 " + wr.Drawn + " 份（" + DisplayName(Water.CleanWaterId) + " " + wr.Clean +
                                  "、" + DisplayName(Water.DirtyWaterId) + " " + wr.Dirty + "）　");
                    if (wr.Full > 0) sb.Append("仓库满了 " + wr.Full + " 份没装下　");
                    EventBus.Publish(new ToastEvent(sb.ToString().TrimEnd('　')));
                    if (wr.Drawn > 0) EventBus.Publish(new BaseChangedEvent());
                }
            }

            // v1.3.2 水C4：净水机每天耗 1 块布做滤芯，最多把 2 份污水 1:1 净化为净水
            if (Water != null && Warehouse != null)
            {
                WaterPurifierDayResult pr = Water.RunPurifiers(Base, Warehouse);
                if (pr.Any)
                {
                    var sb = new System.Text.StringBuilder("净水机：");
                    if (pr.Purified > 0)
                        sb.Append("耗 " + pr.FilterUsed + " 块" + DisplayName(Water.PurifierFilterItemId) +
                                  "，把 " + pr.Purified + " 份" + DisplayName(Water.DirtyWaterId) +
                                  " 净化为 " + pr.Purified + " 份" + DisplayName(Water.CleanWaterId) + "　");
                    if (pr.NoFilter > 0) sb.Append(pr.NoFilter + " 台缺" + DisplayName(Water.PurifierFilterItemId) + "，停机　");
                    if (pr.NoDirty > 0) sb.Append(pr.NoDirty + " 台没" + DisplayName(Water.DirtyWaterId) + "，停机　");
                    if (pr.Full > 0) sb.Append("仓库满了，" + pr.Full + " 台没装下　");
                    EventBus.Publish(new ToastEvent(sb.ToString().TrimEnd('　')));
                    if (pr.Purified > 0) EventBus.Publish(new BaseChangedEvent());
                }
            }

            // v29：人心——断粮断水就掉，掉到底有人走（先走人，再发工资）
            if (Morale != null && Warehouse != null)
            {
                MoraleDayResult md = Morale.Day(Base, Warehouse, new System.Random(day * 7919 + 13));
                if (md.Any)
                {
                    var sb = new System.Text.StringBuilder("人心：");
                    if (md.NoFood && md.NoWater) sb.Append("仓库又没粮又没水，");
                    else if (md.NoFood) sb.Append("仓库断粮，");
                    else if (md.NoWater) sb.Append("仓库断水，");
                    else if (md.AvgAfter > md.AvgBefore) sb.Append("吃得饱喝得够，");

                    int diff = (int)System.Math.Round(md.AvgAfter - md.AvgBefore);
                    if (diff != 0) sb.Append("平均人心 " + (diff > 0 ? "+" : "") + diff + "（" + md.AvgAfter.ToString("0") + "）　");

                    if (md.LowCount > 0) sb.Append(md.LowCount + " 人人心过低、干活明显变慢　");
                    if (md.LeftCount > 0) sb.Append(md.LeftNames + " 心凉了，收拾东西走了　");
                    EventBus.Publish(new ToastEvent(sb.ToString().TrimEnd('　')));
                    if (md.LeftCount > 0) EventBus.Publish(new BaseChangedEvent());
                }
            }

            WageDayResult r = Wage.Settle(Base, Wallet);
            if (Market != null) Market.NewDay();

            // v0.63：翻空的点每天回一点（别的拾荒者也会补货，但补不满）
            RegrowSpots();

            string text = "第 " + day + " 天结算：进账 " + r.Income + "　工资 " + r.Wage +
                          "（实发 " + r.Paid + "）　现金 " + Wallet.Cash;
            if (r.NewDebt > 0) text += "　欠薪 " + r.NewDebt + " 元（第 " + r.ArrearsDays + " 天）";
            EventBus.Publish(new ToastEvent(text));

            if (r.LeftCount > 0)
                EventBus.Publish(new ToastEvent(r.LeftNames + " 嫌工钱一直拖着，走了"));

            int slack = EconomyCfg != null ? EconomyCfg.ArrearsSlackDays : 3;
            if (r.NewDebt > 0 && r.ArrearsDays > slack)
                EventBus.Publish(new ToastEvent("有人开始磨洋工：产出减半，赶紧补工资"));

            if (r.Riot) DoRiot();

            EventBus.Publish(new BaseChangedEvent());
        }

        /// 闹事：砸掉一座建筑（不退材料）。只剩储物箱就只砸箱子，不动仓库容量
        void DoRiot()
        {
            if (Base == null || Base.Buildings.Count == 0) return;

            int pick = -1;
            for (int i = 0; i < Base.Buildings.Count; i++)
                if (Base.Buildings[i].Id != "storage") { pick = i; break; }

            if (pick < 0)
            {
                EventBus.Publish(new ToastEvent("没人敢砸箱子，只在门口骂了几句（这次没损失）"));
                return;
            }

            BuildingInstance ins = Base.Buildings[pick];
            Base.Buildings.RemoveAt(pick);
            SyncWarehouse();
            EventBus.Publish(new BaseChangedEvent());
            EventBus.Publish(new ToastEvent("有人闹起来了，" + DisplayName(ins.Id) + " 被砸了（材料没退）"));
            Debug.LogWarning("[经济] 欠薪闹事，砸掉 " + ins.Id);
        }

        /// 玩家离这座建筑够不够近
        public bool IsNearBuilding(BuildingInstance inst)
        {
            if (inst == null) return false;
            Vector3 p = PlayerPosition;
            float dx = inst.X - p.x;
            float dz = inst.Z - p.z;
            return dx * dx + dz * dz <= BuildingInteractionRange * BuildingInteractionRange;
        }

        /// v25：修第 index 座围墙（用背包里的材料，要走近）
        public bool RepairWall(int index)
        {
            if (Upkeep == null || Base == null || index < 0 || index >= Base.Buildings.Count) return false;

            BuildingInstance inst = Base.Buildings[index];
            if (!IsNearBuilding(inst)) { EventBus.Publish(new ToastEvent("走过去再修（要离得近）")); return false; }

            string msg;
            bool ok = Upkeep.Repair(Base, index, Bag, out msg);
            if (!string.IsNullOrEmpty(msg)) EventBus.Publish(new ToastEvent(msg));
            if (ok) EventBus.Publish(new BaseChangedEvent());
            return ok;
        }

        /// 升级第 index 座建筑
        public bool TryUpgrade(int index)
        {
            if (Base == null || index < 0 || index >= Base.Buildings.Count) return false;

            BuildingInstance inst = Base.Buildings[index];
            if (!IsNearBuilding(inst)) { EventBus.Publish(new ToastEvent("走过去再升级（要离得近）")); return false; }

            int maxLevel = Building.MaxLevelOf(inst.Id);
            if (inst.Level >= maxLevel) { EventBus.Publish(new ToastEvent("已经满级了")); return false; }

            if (!Building.CanUpgrade(Bag, Base, index))
            {
                EventBus.Publish(new ToastEvent("材料不够升级"));
                return false;
            }

            if (!Building.Upgrade(Bag, Base, index)) return false;

            SyncWarehouse();
            EventBus.Publish(new BaseChangedEvent());
            EventBus.Publish(new ToastEvent(DisplayName(inst.Id) + " 升到 Lv" + inst.Level));
            return true;
        }

        /// 拆掉第 index 座建筑，材料退一半
        public bool TryDemolish(int index)
        {
            if (Base == null || index < 0 || index >= Base.Buildings.Count) return false;

            BuildingInstance inst = Base.Buildings[index];
            if (!IsNearBuilding(inst)) { EventBus.Publish(new ToastEvent("走过去再拆（要离得近）")); return false; }

            // 拆储物箱会让容量变小：装不下就先别拆，否则仓库里的东西会超容
            float capAfter = Storage.CapacityOf(Base) - ((StorageSystem)Storage).CapacityOfInstance(inst);
            if (Warehouse != null && Warehouse.CurrentWeight > capAfter + 0.0001f)
            {
                EventBus.Publish(new ToastEvent("仓库里的东西超过剩余容量，先把货搬出来再拆"));
                return false;
            }

            var refund = Building.Remove(Base, index);
            if (refund == null) return false;

            // 背包放不下就先别拆，免得材料凭空消失
            for (int i = 0; i < refund.Count; i++)
                if (!Bag.CanAdd(refund[i].Id, refund[i].Count))
                {
                    Base.Buildings.Insert(index, inst);   // 撤回
                    EventBus.Publish(new ToastEvent("背包放不下返还的材料，先清理一下"));
                    return false;
                }

            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < refund.Count; i++)
            {
                Bag.TryAdd(refund[i].Id, refund[i].Count);
                if (i > 0) sb.Append("　");
                sb.Append(DisplayName(refund[i].Id) + " x" + refund[i].Count);
            }

            SyncWarehouse();
            EventBus.Publish(new BaseChangedEvent());
            EventBus.Publish(new ToastEvent("拆掉了 " + DisplayName(inst.Id) + "，退回 " + (sb.Length > 0 ? sb.ToString() : "无")));
            return true;
        }

        public bool IsPlayerInBase()
        {
            Vector3 p = PlayerPosition;
            return IsPointInBase(p.x, p.z);
        }

        public bool IsPointInBase(float x, float z)
        {
            SyncPlacement();
            return _placement.CanPlace(x, z);
        }

        /// 建造入口：界面只调这一个，位置判定在这里统一做
        public bool TryBuild(string buildingId)
        {
            Vector3 forward = PlayerForwardProvider != null ? PlayerForwardProvider() : Vector3.forward;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;

            // 放在玩家前方一点，别让房子把自己埋了
            Vector3 p = PlayerPosition + forward.normalized * 1.6f;

            bool ok = Building.Build(Bag, Base, buildingId, p.x, p.z);
            if (ok)
            {
                SyncWarehouse();
                EventBus.Publish(new BaseChangedEvent());
            }
            return ok;
        }

        public bool CanBuildHere()
        {
            return IsPlayerInBase();
        }

        void SyncPlacement()
        {
            // Inspector 里改了圆心/半径，这里立刻生效，不用重启
            if (_placement == null) _placement = new CirclePlacement(BaseCenter.x, BaseCenter.z, BaseRadius);
            _placement.CenterX = BaseCenter.x;
            _placement.CenterZ = BaseCenter.z;
            _placement.Radius = BaseRadius;
        }

    }
}
