// ============================================================
// 【域】Core/Save   【锁】L1 未锁定
// 职责：存档数据结构。★ 从第一天就带版本号，改结构只许升版本 + 写迁移。
// 注意：字段名一旦发出去了不要改，新增字段只能加不能删。
// ============================================================
using System;
using System.Collections.Generic;

namespace Game.Core.Save
{
    [Serializable]
    public class ItemStackData
    {
        public string Id;
        public int Count;
    }

    /// 一片区域的存档（v9 起：每片地自己的据点、居民、仓库、是否已稳）
    [Serializable]
    public class RegionSaveData
    {
        public string RegionId;
        public bool Cleared;
        public List<BuildingData> BuildingList = new List<BuildingData>();
        public List<ResidentData> Residents = new List<ResidentData>();
        public List<ItemStackData> Warehouse = new List<ItemStackData>();

        // v23：出外的采集队
        public List<ExpeditionData> Expeditions = new List<ExpeditionData>();

        // v25：死在这片地上掉下来的包
        public List<DroppedBagData> DroppedBags = new List<DroppedBagData>();

        // v1.2.3 E2：前期占楼的家（老档默认没占）
        public string HomeCandidateId = "";
        public int HomeFloor = 1;
        public int HomeRoom = -1;
        public bool HomeSet;

        // v1.2.3 E4：楼体修复（完成档位 + 款式 + 正在修的部位）
        public string HomeDoorTier = "";
        public int HomeDoorStyle;
        public string HomeWindowTier = "";
        public int HomeWindowStyle;
        public string HomeFloorTier = "";
        public int HomeFloorStyle;
        public string HomeLightTier = "";
        public int HomeLightStyle;
        public string HomeBedTier = "";
        public int HomeBedStyle;
        public string HomeRepairPart = "";
        public string HomeRepairTier = "";
        public int HomeRepairStyle;
        public float HomeRepairRemaining;

        // v1.2.3 E5：全修队列表（"部位|档位|款式序号"）
        public List<string> HomeRepairQueue = new List<string>();

        // v1.2.5 G2：后期自建家类型（空 = 还没自建）
        public string HomeTypeId = "";
    }

    /// v25：地上一个掉包
    [Serializable]
    public class DroppedBagData
    {
        public string Id;
        public float X;
        public float Z;
        public int Day;
        public List<ItemStackData> Items = new List<ItemStackData>();
    }

    [Serializable]
    public class ResidentData
    {
        public string Name;
        public string Job;
        public float Skill = -1f;   // v8 新增；-1 表示老档没这字段
        public int Tier = 1;        // v10 新增：入职考核评的岗位等级
        public int DaysWorked = -1; // v11 新增：工龄天数；-1 表示老档没这字段

        // v12：成长（-1 = 老档没这字段）
        public int Level = -1;
        public int Exp;
        public int SkillPoints;
        public string Trait;
        public List<string> Learned = new List<string>();

        // v18：人心（-1 = 老档没这字段，读进来按起点补）
        public float Morale = -1f;

        /// v1.0.4：疲劳 0~100（-1 = 老档没这字段，按 0 处理）
        public float Fatigue = -1f;

        /// v1.0.5：还剩几天假；上次加薪是哪天
        public int RestDays;
        public int LastRaiseDay = -1;

        /// v1.0.7：是不是区长
        public bool IsMayor;
    }

    [Serializable]
    public class BuildingData
    {
        public string Id;
        public float X;
        public float Z;
        public int Level = 1;     // v5 新增
        public int FarmDay = -1;  // v13 新增：农田播种日（-1 = 空）
        public string WorkRecipe; // v14 新增：车间订单配方
        public int WorkLeft;      // v14 新增：车间订单还剩几件
        public float Durability = -1f;  // v17 新增：耐久（-1 = 老档没记过，按上限补齐）
    }

    /// v23：在外面跑的采集队
    [Serializable]
    public class ExpeditionData
    {
        public string SpotId;
        public string RegionId;
        public int DaysLeft;
        public List<string> Members = new List<string>();

        // v20：采集队的车（空 = 步行）与这趟已带回的重量
        public string VehicleId = "";
        public float CarriedWeight;
        public float TripKm;     // v21：这趟要跑的公里数（只是给界面看）
        public List<ItemStackData> CarriedItems = new List<ItemStackData>();   // v0.43：已装清单（算容积）
    }

    /// v22：一个消耗件磨了多少"有效公里"
    [Serializable]
    public class VehicleWearData
    {
        public string Id;     // oil / tire / major
        public float Km;
    }

    /// v22：一辆车的里程表与各消耗件磨损（v21 那套"剩余公里"已废）
    [Serializable]
    public class VehicleStateData
    {
        public string Id;
        public float Odometer;      // 累计真实公里（永久）
        public List<VehicleWearData> Wears = new List<VehicleWearData>();
    }

    /// v22：修车铺正在修的那台车 + 修的是哪个件（一次只修一台）
    [Serializable]
    public class ServiceJobData
    {
        public string VehicleId;
        public string WearId;
        public int DaysLeft;
    }

    [Serializable]
    public class AiItemData
    {
        public string Id;
        public string Name;
        public string Category;
        public float Weight;
        public List<string> CostIds = new List<string>();
        public List<int> CostCounts = new List<int>();
    }

    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 47;

        public int Version = CurrentVersion;

        // 时间
        public int Day = 1;
        public float DayProgress = 0.3f;

        // v37：一天多少现实分钟（10/15/20/30），0 表示老档没这字段
        public int DayLengthMinutes = 30;

        // v38：新手引导（老档一律当已看完，别再打扰）
        public bool TutorialDone;
        public int TutorialStep;
        public float TutorialWalked;

        // v39：同伴血量（-1 = 老档没这字段，读档后按满血补）
        public float CompanionHp = -1f;

        // 玩家
        public float Hunger = 100f;
        public float Thirst = 100f;
        public float Warmth = 100f;
        public float Stamina = 100f;

        // v3 新增：血量
        public float Health = 100f;

        // v6 新增：手电（-1 = 老档没这字段，迁移时补满电）
        public bool FlashlightOn;
        public float FlashlightCharge = -1f;

        // 背包
        public List<ItemStackData> Inventory = new List<ItemStackData>();

        // v19：背包等级 / 手推车（老档没有这些字段，默认 Lv1、没车）
        public int BagLevel = 1;
        public bool CartBuilt;
        public bool CartOut;

        // v20：采集队的车（造过哪些）
        public List<string> VehiclesOwned = new List<string>();

        // v24：死过几次（统计 + 存档槽摘要显示）
        public int DeathCount;

        // v25：外伤 / 感染（老档没这两个字段 = 0，也就是身上没伤）
        public float Wound;
        public float Infection;

        // v34（v0.59）：骨折 / 发烧（老档 = 0，身上没这两样）
        public float Fracture;
        public float Fever;

        // v35（v0.63）：每个搜刮点还剩几次 + 累计翻空过几个点（老档当没翻过，全满）
        public List<string> LootLeftKeys = new List<string>();
        public List<int> LootLeftCounts = new List<int>();
        public int SpotsEmptied;

        // v36（v0.65）：每栋楼翻到哪一间（位图：搜过/堵/箱子开没开）
        public List<string> InteriorSpotIds = new List<string>();
        public List<string> InteriorBits = new List<string>();

        // v23：主线目标做完到第几条（0 = 一条没做完）
        public int GoalDoneIndex;

        // v28（v0.44）：撤离结算。老档都是"还没走"
        public bool Ended;
        public int EndingDay;
        public string EndingGrade = "";
        public int EndingResidents;
        public int EndingCash;
        public int EndingGoalsDone;

        // v29（v0.45）：撤离路上的进度。老档都是"没在路上"
        public bool RoadActive;
        public int RoadLeg;
        public int RoadLostMoney;
        public float RoadLostMorale;
        public int RoadDelayDays;
        public List<int> RoadPickedOptions = new List<int>();
        public List<int> RoadEvents = new List<int>();        // v30：每段抽中的事件
        public int RoadTrouble;                               // v31：路上惹的麻烦
        public int RoadWear;                                  // v31：路上攒的车损
        public bool EndgameNotified;                          // v32：撤离条件齐了提示弹过没

        // v21/v22：每辆车的里程与消耗件 + 修车铺正在修的那台
        public List<VehicleStateData> VehicleStates = new List<VehicleStateData>();
        public ServiceJobData ServiceJob;

        // v7：据点仓库（容量由储物箱决定，这里只存东西）
        public List<ItemStackData> Warehouse = new List<ItemStackData>();

        // 据点（v2：建筑带坐标）
        public List<BuildingData> BuildingList = new List<BuildingData>();

        // v23：老式单区域存档的采集队（多区域存档存在各区里）
        public List<ExpeditionData> Expeditions = new List<ExpeditionData>();

        // 据点（v1 遗留字段，只为了能读老档；迁移完就清空，新档永远为空）
        public List<string> Buildings = new List<string>();

        public List<ResidentData> Residents = new List<ResidentData>();

        // v4：AI 生成的物品（带配方）
        public List<AiItemData> AiItems = new List<AiItemData>();

        // v9：多区域。老字段（BuildingList / Residents / Warehouse）只为了读 v8 及以前的老档
        public List<RegionSaveData> Regions = new List<RegionSaveData>();
        public string CurrentRegionId;

        // v10：现金与欠薪（-1 = 老档没这字段，迁移时按 economy.json 的启动金补）
        public int Cash = -1;
        public int Debt;
        public int ArrearsDays;

        // v10：今天已经卖掉多少（价格随量往下掉，隔天清空）。key = shopId|itemId
        public List<string> MarketSoldKeys = new List<string>();
        public List<int> MarketSoldCounts = new List<int>();
        public List<string> MarketBoughtKeys = new List<string>();   // v33：今天从各店买走的量（库存接着算）
        public List<int> MarketBoughtCounts = new List<int>();

        // v1.0.6：已经交过的收购单号（"区域-出单日-0"），防止读档重复交货
        public List<string> DoneContracts = new List<string>();

        // 书本：已解锁的书 id
        public List<string> UnlockedBooks = new List<string>();
        // 书本：未完本的残页数量 bookId -> count
        public List<string> FragmentBookIds = new List<string>();
        public List<int> FragmentCounts = new List<int>();
    }
}
