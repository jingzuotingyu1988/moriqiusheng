// ============================================================
// 【域】Core/Config   【锁】L1 未锁定
// 职责：所有配置表的结构定义。★ 数字一律写在 json 里，代码里不许写死。
// 规矩：字段名 = json 里的键名，大小写必须一致（JsonUtility 要求）。
// ============================================================
using System;
using System.Collections.Generic;

namespace Game.Core.Config
{
    [Serializable]
    public class ItemDef
    {
        public string Id;
        public string Name;
        public string Category;  // material / consume / tool / book
        public float Weight;
        public float Volume;     // v0.43：单件体积（升）。0 = 没登记，按重量估
        public float Damage;     // 近战伤害，0 = 不能当武器

        // v1.0.2 远程武器：有 Damage 又有 Range 才算枪（RangedSystem.IsGun 的判定依据）
        public float Range;          // 射程（米），0 = 近战武器
        public string AmmoId;        // 吃哪种子弹，空 = 不吃子弹
        public float FireInterval;   // 两发之间几秒，0 = 按 0.5 秒

        // v39：能不能直接"用"（吃 / 喝 / 吃药 / 包扎）。全 0 = 用不了
        public float HungerRestore;
        public float ThirstRestore;
        public float HealthRestore;
        public float WoundCure;
        public float InfectionCure;
        public float FeverCure;      // v0.59：能压多少发烧（药片）
    }

    [Serializable]
    public class ItemConfig
    {
        public List<ItemDef> Items = new List<ItemDef>();
    }

    [Serializable]
    public class CostEntry
    {
        public string Id;
        public int Count;
    }

    [Serializable]
    public class BuildingDef
    {
        public string Id;
        public string Name;
        public List<CostEntry> Cost = new List<CostEntry>();
        public string ProducesId;        // 产出物品 id，可为空
        public float ProducesPerDay;     // 每天产出数量

        // 外观尺寸（米），只给表现层用，逻辑不关心
        public float SizeX = 1f;
        public float SizeY = 1f;
        public float SizeZ = 1f;

        // 仓库容量（公斤）。0 = 不是仓库
        public float StorageCapacity;
        // 仓库体积（升）与格位（种数）。0 = 这条不限
        public float StorageVolume;
        public int StorageSlots;

        // 升级：最高几级；每次升级花多少（基础配方 × 系数 × 当前等级）
        public int MaxLevel = 3;
        public float UpgradeCostMultiplier = 1.6f;
    }

    [Serializable]
    public class BuildingConfig
    {
        public List<BuildingDef> Buildings = new List<BuildingDef>();
    }

    [Serializable]
    public class RecipeDef
    {
        public string Id;
        public string Name;
        public List<CostEntry> Cost = new List<CostEntry>();
        public string OutputId;
        public int OutputCount = 1;
    }

    [Serializable]
    public class RecipeConfig
    {
        public List<RecipeDef> Recipes = new List<RecipeDef>();
    }

    [Serializable]
    public class LootEntry
    {
        public string ItemId;
        public int Min = 1;
        public int Max = 1;
        public float Chance = 1f;   // 0~1
    }

    [Serializable]
    public class LootSpot
    {
        public string Id;
        public string Name;
        public List<LootEntry> Entries = new List<LootEntry>();
    }

    [Serializable]
    public class LootConfig
    {
        public List<LootSpot> Spots = new List<LootSpot>();
    }

    [Serializable]
    public class BookDef
    {
        public string Id;
        public string Name;
        public string Modifier;     // storage / food / build
        public float Value;         // 0.5 = +50%，-0.2 = -20%
        public int FragmentNeeded = 3;
    }

    [Serializable]
    public class BookConfig
    {
        public List<BookDef> Books = new List<BookDef>();
    }

    [Serializable]
    public class SurvivalConfig
    {
        /// v36：下面这些"每分钟"的数值，是在"一天 = 这个秒数"的前提下调好的。
        /// 实际一天变长/变短时按比例折算，保证"一天掉多少"不变。
        public float ReferenceDaySeconds = 600f;

        public float HungerPerMinute = 1.2f;
        public float ThirstPerMinute = 1.6f;
        public float StaminaPerMinute = 0.8f;
        public float WarmthPerMinuteNight = 1.5f;
        public float WarmthRecoverPerMinuteDay = 2.0f;

        // 体力恢复（站着不动/慢走时回流）。之前只有消耗没有恢复，打着打着就废了。
        public float StaminaRecoverPerMinute = 60f;

        // 手电：满电 100，每 4 点/分钟 → 一节电池亮 25 分钟
        public float FlashlightMaxCharge = 100f;
        public float FlashlightDrainPerMinute = 4f;
    }

    /// v1.3.0 水A3：活动口渴配置（跑步每秒 / 挥砍每下 / 射击每发 / 搜刮每次）
    [Serializable]
    public class ActivityThirstConfig
    {
        public float SprintPerSecond = 0.1f;
        public float MeleePerSwing = 0.4f;
        public float ShootPerShot = 0.25f;
        public float SearchPerAction = 0.6f;
    }

    /// v1.3.0 水A1：水系统基础口径（后续每日配给 / 活动口渴 / 水井净水机都在这里扩展）
    [Serializable]
    public class WaterConfig
    {
        public string CleanWaterId = "water";
        public string DirtyWaterId = "dirty_water";
        public bool DirtyWaterPurifiable = true;
        public int DailyRation = 1;   // v1.3.0 水A2：每天早上背包和仓库都没净水时，补到背包的份数
        public ActivityThirstConfig ActivityThirst = new ActivityThirstConfig();   // v1.3.0 水A3
        public int QuickBuyPrice = 30;   // v1.3.1 水B1：背包页快捷买 1 份净水的价格（元）
        public string WellBuildingId = "water_well";   // v1.3.2 水C2：水井建筑 id
        public int WellDrawPerDay = 2;                  // v1.3.2 水C2：每座水井每天抽几份地下水
        public float WellPollutionRate = 0.5f;          // v1.3.2 水C2：每份地下水出污水的概率（0~1）
        public string PurifierBuildingId = "water_purifier";   // v1.3.2 水C4：净水机建筑 id
        public string PurifierFilterItemId = "cloth";          // v1.3.2 水C4：滤芯物品 id
        public int PurifierFilterPerDay = 1;                   // v1.3.2 水C4：每台净水机每天耗几个滤芯
        public int PurifierMaxDirtyPerDay = 2;                 // v1.3.2 水C4：每台净水机每天最多净化几份污水
    }

    /// 区域里的一个搜刮点（位置与颜色也外置，免得改地图要动代码）
    [Serializable]
    public class RegionSpotDef
    {
        public string SpotId;      // 必须是 loot.json 里存在的 Id
        public string Name;
        public float X;
        public float Z;
        public float R = 0.5f;
        public float G = 0.5f;
        public float B = 0.5f;

        /// v34：从据点过去的距离（公里，单程）。采集队往返 = 2 × 这个数 + 每天绕路
        public float DistanceKm = 10f;
    }

    /// 前期占楼候选：复用区域里已有的搜刮点建筑，只给玩家三选一
    [Serializable]
    public class HomeCandidateDef
    {
        public string Id;       // 候选楼 id
        public string Name;     // 给玩家看的楼名
        public string SpotId;   // 对应 regions.json 里的已有搜刮点
        public string Trait;    // 取舍标签：离物资近 / 好修 / 离水近
        public string Tag;      // 机器可读取舍：supply / repair / water
        public string Desc;     // 取舍说明
    }

    /// v1.2.5 G1：后期自选家类型（公寓 / 仓库 / 医院 / 加油站 / 地堡），差异在储物、睡觉、做饭
    [Serializable]
    public class HomeTypeDef
    {
        public string Id;
        public string Name;
        public string Trait;
        public string Desc;
        public string Sprite;
        public float StorageWeight = 25f;
        public float StorageVolume = 40f;
        public int StorageSlots = 12;
        public float SleepMultiplier = 1f;   // 与床档恢复倍率相乘
        public int CookFuelCost = 1;         // 煤气炉做一次饭要几块木板（0 = 不耗木板）
        public int CookOutput = 1;           // 煤气炉做一次饭出几份罐头
        public List<CostEntry> BuildCost = new List<CostEntry>();   // v1.2.5 G2：自建家建材
    }

    [Serializable]
    public class HomeTypeConfig
    {
        public List<HomeTypeDef> Types = new List<HomeTypeDef>();
    }

    /// v1.2.3 E4：楼体修复的一档（材料 / 耗时 / 外观 / 床的恢复倍率）
    [Serializable]
    public class RepairTierDef
    {
        public string Id;
        public string Name;
        public List<CostEntry> Cost = new List<CostEntry>();
        public float Seconds;
        public float RecoveryMultiplier = 1f;
        public List<string> Sprites = new List<string>();   // 每款外观对应 Resources/Art/Sprites 下的文件名（不带扩展名）
    }

    /// v1.2.3 E4：楼体修复的一个部位（门 / 窗 / 墙与地板 / 电灯 / 床）
    [Serializable]
    public class RepairPartDef
    {
        public string Id;
        public string Name;
        public List<RepairTierDef> Tiers = new List<RepairTierDef>();
    }

    /// v1.2.3 E4：楼体修复总配置（Resources/Configs/home_repair.json）
    [Serializable]
    public class HomeRepairConfig
    {
        public string ToolItemId = "hammer";
        public int ToolCount = 1;
        public string WholeBeforeSprite = "building_base_before";
        public string WholeAfterSprite = "building_base_after";
        public List<RepairPartDef> Parts = new List<RepairPartDef>();
    }

    /// 一张地图。通关条件填 0 = 用 GameBootstrap 里的全局值
    /// 区域对某种货的偏好：概率倍率 / 数量倍率（1 = 不变）
    [Serializable]
    public class RegionLootMod
    {
        public string ItemId;
        public float Chance = 1f;
        public float Count = 1f;
    }

    [Serializable]
    public class RegionDef
    {
        /// 这一片产什么、缺什么。没写的物品按 1 倍算
        public List<RegionLootMod> LootMods = new List<RegionLootMod>();

        public string Id;
        public string Name;
        public string Desc;

        /// v35：路况系数（好路 1.0，末世城区 1.5，矿区土路 3.0）。同样跑一公里，磨损按这个倍数算
        public float RoadFactor = 1.5f;

        public float GroundR = 0.22f;
        public float GroundG = 0.23f;
        public float GroundB = 0.20f;

        public float SpawnX;
        public float SpawnZ;

        public List<RegionSpotDef> Spots = new List<RegionSpotDef>();

        /// v1.2.3：前期占楼候选（北岸废城放 3 栋，E2 起可选）
        public List<HomeCandidateDef> HomeCandidates = new List<HomeCandidateDef>();

        public int EnemyBaseCount = 2;
        public int EnemyMaxCount = 6;

        /// 空 = 一开始就能进；否则要这一片已通关
        public string UnlockAfter;

        public int NeedResidents;
        public int NeedBuildingTypes;
        public float NeedFoodDays;
    }

    [Serializable]
    public class RegionConfig
    {
        public List<RegionDef> Regions = new List<RegionDef>();
    }

    /// 居民岗位。ProducesPerDay = 0 表示不产东西（待业 / 守卫 / 上班）
    [Serializable]
    public class ResidentJobDef
    {
        public string Id;
        public string Name;
        public string Desc;

        /// v35：路况系数（好路 1.0，末世城区 1.5，矿区土路 3.0）。同样跑一公里，磨损按这个倍数算
        public float RoadFactor = 1.5f;
        public string ProducesId;
        public float ProducesPerDay;

        // v10：经济。Wage = 每天要发的工资；IncomePerDay = 上班岗位每天带回来的营业额
        public int Wage;
        public int IncomePerDay;

        // 上岗要考哪一类题（空 = 不用考）
        public string TestTag;

        // v30：建议编制。现有人数低于这个数，公告板就挂"缺人"（0 = 不招）
        public int Need;
    }

    [Serializable]
    public class ColonyConfig
    {
        public List<ResidentJobDef> Jobs = new List<ResidentJobDef>();

        /// 居民吃的算粮食的东西（先吃前面的）。v21 新增：罐头 + 蔬菜
        public List<string> FoodIds = new List<string>();
    }

    /// 采集队参数（expedition.json）
    [Serializable]
    public class ExpeditionConfig
    {
        public int MaxMembers = 3;                    // 一队最多几个人
        public int MaxDays = 3;                       // 最多出去几天
        public float RiskChance = 0.3f;               // 每人每天碰上怪的概率（碰上当天没收获）
        public int LootRollsPerPersonPerDay = 1;      // 每人每天搜几次
        public int FoodPerPersonPerDay = 2;           // 每人每天吃几份口粮（从仓库扣）
    }

    /// 车间参数（industry.json）
    [Serializable]
    public class IndustryConfig
    {
        public string BuildingId = "workshop";
        public string WorkerJobId = "worker";
        public int PiecesPerWorkerPerDay = 1;   // 一个工人在一个车间一天做几件
        public int MaxOrder = 50;               // 一次下单最多几件
        /// v2.0.0：除了 workshop，还有哪些建筑按"车间"跑配方（冶炼炉就是）
        public List<string> ExtraBuildingIds = new List<string>();
    }

    /// 矿井参数（mine.json）——v2.0.0 图2 第一块
    [Serializable]
    public class MineConfig
    {
        public string BuildingId = "mine";        // 哪个建筑算矿井
        public int OrePerMinerPerDay = 2;         // 一个矿工一天挖几块
        public float LevelBonusStep = 0.5f;       // 矿井平均等级每高 1 级，产量 +50%
        public string OreItemId = "ore";          // 挖出来的是什么东西
    }

    /// 农田参数（farm.json）
    [Serializable]
    public class FarmConfig
    {
        public string BuildingId = "farm";     // 哪个建筑算农田
        public string FarmerJobId = "farmer";  // 哪个岗位算农民
        public string SeedItemId = "seed";     // 种子
        public string CropItemId = "veg";      // 收成
        public int GrowthDays = 2;      // 播下到能收，几天
        public int SeedsPerSow = 1;     // 播一块地要几包种子
        public int YieldPerLevel = 4;   // 每级地收多少颗菜
        public int MaxLevelCap = 3;
        public int StartSeeds = 3;      // 开新档给几包菜种
    }

    [Serializable]
    public class EnemyDef
    {
        public string Id;
        public string Name;
        public float Speed = 3.8f;          // 米/秒（玩家走 3.5，跑 6.5）
        public float Damage = 8f;           // 每次咬多少血
        public float AttackInterval = 1.5f; // 两次咬的间隔（秒）
        public float DetectRange = 14f;     // 多远开始追
        public float Weight = 1f;           // 抽取权重，越大越多
        public float Hp = 50f;              // 血量
        public string LootId;               // 打死后掉什么（可为空）
        public int LootCount = 1;
        public float LootChance = 0.6f;     // 掉落概率
    }

    [Serializable]
    public class EnemyConfig
    {
        public List<EnemyDef> Enemies = new List<EnemyDef>();
    }

    // ---------------- 人物成长（v12） ----------------

    /// 天赋 / 技能共用一套结构：都是"乘一个系数"
    [Serializable]
    public class TraitDef
    {
        public string Id;
        public string Name;
        public string Desc;

        /// v35：路况系数（好路 1.0，末世城区 1.5，矿区土路 3.0）。同样跑一公里，磨损按这个倍数算
        public float RoadFactor = 1.5f;
        public float Output = 1f;   // 产出乘数
        public float Income = 1f;   // 营业额乘数
        public float Wage = 1f;     // 工资乘数（<1 = 要价低）
        public float ExpBonus = 0f; // 经验额外加成（0.25 = +25%）
    }

    [Serializable]
    public class GrowthConfig
    {
        public int MaxLevel = 5;
        public int ExpBase = 60;         // 1 升 2 要多少经验
        public int ExpStep = 40;         // 每升一级，需求再加多少
        public int WorkExp = 25;         // 干活的人每天拿多少经验
        public int IdleExp = 5;          // 待业的人每天拿多少
        public float LevelOutputBonus = 0.08f;  // 每高一级产出 +8%
        public int MaxLearnedSkills = 2;

        public List<TraitDef> Traits = new List<TraitDef>();
        public List<TraitDef> Skills = new List<TraitDef>();
    }

    // ---------------- 经济（v10） ----------------

    /// 一家店收什么、给多少钱（基础价，实际价随当天卖出的量往下掉）
    [Serializable]
    public class ShopOfferDef
    {
        public string ItemId;
        public int Price;
        public bool Sells;      // v0.53：这家店除了收，也卖给你（买入价 = Price × BuyMarkup）
        public int Stock;       // v0.54：每天到几件（0 = 不卖给你；卖完当天就没了，隔天补）
    }

    [Serializable]
    public class ShopDef
    {
        public string Id;
        public string Name;
        public string Desc;

        /// v35：路况系数（好路 1.0，末世城区 1.5，矿区土路 3.0）。同样跑一公里，磨损按这个倍数算
        public float RoadFactor = 1.5f;
        public List<ShopOfferDef> Offers = new List<ShopOfferDef>();
    }

    /// v24：一片区域的收购行情。同一家店在不同区域给的价不一样。
    [Serializable]
    public class RegionMarketDef
    {
        public string Id;       // 对应 regions.json 的 Id
        public string Name;     // 界面显示用，缺了就用 Id
        public List<ShopDef> Shops = new List<ShopDef>();

        // v0.58：这片地方产什么、缺什么。产的东西遍地都是，收你的价压两成；
        //        缺的东西它自己也不够，收你的贵两成半、卖给你再贵一成半。
        public List<string> Produces = new List<string>();
        public List<string> Needs = new List<string>();
    }

    /// 入职考核的一道题（三选一）
    [Serializable]
    public class QuizQuestionDef
    {
        public string Tag;      // factory / restaurant / shop
        public string Q;
        public string A;
        public string B;
        public string C;
        public int Answer;      // 0=A 1=B 2=C
    }

    [Serializable]
    public class EconomyConfig
    {
        public int StartMoney = 30;

        // 考核：一共几题，答对几题算二级、几题算三级
        public int QuestionCount = 5;
        public int Tier2MinCorrect = 3;
        public int Tier3MinCorrect = 5;

        // 岗位等级加成：每高一级，工资和营业额都乘 (1 + step)
        public float TierBonusStep = 0.25f;

        // 待业的人每天也要吃饭，这里是他那份补贴（算进工资支出）
        public int IdleAllowance = 2;

        // 工龄工资：每干满 N 天涨一次，每次在基础工资上 +X%，最多涨到 +Y%
        public int SeniorityDaysPerRaise = 10;
        public float SeniorityRaiseRate = 0.1f;
        public float SeniorityMaxBonus = 0.5f;

        // 当天卖太多会掉价：每卖一件掉多少（占比），最低掉到几成
        public float BuyMarkup = 1.6f;   // v0.53：买入价 = 收购价 × 这个数（店里加价卖给你）
        public float StockSellSwing = 0.2f;  // v0.55：店里的货卖空时，它更愿意收（收购价最多 +20%）
        public float StockBuySwing = 0.5f;   // v0.55：货卖空时，它卖给你更贵（最多 +50%）

        public float PriceDropPerUnit = 0.04f;
        public float PriceFloor = 0.35f;

        // 欠薪天数门槛：超过就怠工 / 开始走人 / 开始闹事
        public int ArrearsSlackDays = 3;
        public int ArrearsLeaveDays = 6;
        public int ArrearsRiotDays = 9;

        // 怠工时的产出倍率
        public float SlackOutputFactor = 0.5f;

        public List<ShopDef> Shops = new List<ShopDef>();
        /// v24：按区域拆开的行情。填了这个就用它，Shops 只当兜底（老配置兼容）
        public List<RegionMarketDef> Regions = new List<RegionMarketDef>();
        public List<QuizQuestionDef> Quiz = new List<QuizQuestionDef>();
    }

    // ---------------- 每日消耗（v25） ----------------

    /// 灶台要烧柴、围墙会烂。数字全在 upkeep.json 里。
    [Serializable]
    public class UpkeepConfig
    {
        // 灶台：每台每天烧几份什么，烧了才出货
        public string StoveBuildingId = "stove";
        public string StoveFuelItemId = "wood";
        public int StoveFuelPerDay = 1;

        // 围墙：耐久上限、每天掉多少、拿什么修、一份修回多少
        public string WallBuildingId = "wall";
        public float WallMaxDurability = 100f;
        public float WallDecayPerDay = 2f;
        public string WallRepairItemId = "part_metal";
        public float WallRepairPerUnit = 30f;

        // v26 集水器：每天换一块滤布才出水（布不换，网眼堵死）
        public string CollectorBuildingId = "water_collector";
        public string CollectorFilterItemId = "cloth";
        public int CollectorFilterPerDay = 1;

        // v26 充电站：每天烧一份料，人在据点的那个白天把手电充满
        public string ChargerBuildingId = "charger";
        public string ChargerFuelItemId = "plastic";
        public int ChargerFuelPerDay = 1;
        public float ChargerChargePerDay = 100f;
    }

    /// v1.0.4：居民疲劳（干活涨、歇着降、过高打折）
    [Serializable]
    public class FatigueConfig
    {
        public float PerWorkDay = 12f;      // 干一天涨多少
        public float IdleRecover = 18f;     // 没上工一天恢复多少
        public float LowThreshold = 60f;    // 低于这条线不影响产出
        public float MinEfficiency = 0.55f; // 累到顶时的产出系数
        public float RestRecover = 35f;     // v1.0.5：放假那天额外恢复
    }

    /// v1.0.5：安抚三档（放假 / 加餐 / 加薪）
    [Serializable]
    public class ComfortConfig
    {
        public float RestFatigueCut = 40f;   // 放假当场掉多少疲劳
        public int MealCost = 2;             // 加餐吃几份粮
        public float MealFatigueCut = 25f;   // 加餐掉多少疲劳
        public float MealMorale = 6f;        // 加餐涨多少人心
        public int RaiseBaseMoney = 60;      // 加薪基础花费（元）
        public int RaisePerTier = 40;        // 岗位等级每高一级多花多少
        public float RaiseMorale = 12f;      // 加薪涨多少人心
        public int RaiseCooldownDays = 3;    // 加过薪几天内不能再加
        public float DefaultMorale = 70f;    // 老档人心 -1 时按这个算
    }

    /// v1.0.7：委任市长
    [Serializable]
    public class MayorConfig
    {
        public float MoraleBonus = 1f;    // 全营地人心每天多加多少
        public float FatigueMul = 1.5f;   // 市长自己疲劳涨的倍数（操心）
    }

    /// v29：人心。断粮断水扣人心，人心低就怠工，低到谷底有人走
    [Serializable]

    public class MoraleConfig
    {
        public float Start = 70f;
        public float Max = 100f;

        public float NoFoodPerDay = -8f;
        public float NoWaterPerDay = -8f;
        public float GoodDayPerDay = 3f;

        public string WaterItemId = "water";

        // 低于这条线，人口页会标红（明显怠工）
        public float LowThreshold = 30f;
        // 低于这条线，每天有概率走人
        public float BreakThreshold = 12f;
        public float LeaveChance = 0.35f;

        // 人心 0 时还剩多少产出（别让居民完全不出货）
        public float MinEfficiency = 0.55f;
    }
}
