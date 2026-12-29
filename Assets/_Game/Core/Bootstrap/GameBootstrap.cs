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
using Game.Sim.Time;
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
    [DefaultExecutionOrder(-200)]
    [RequireComponent(typeof(GameClock))]
    public partial class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap I { get; private set; }


        [Header("启动时自动读取上次存档")]
        public bool AutoLoad = true;

        public float NeedFoodDays = 7f;

        /// 由场景层注入：告诉我玩家现在在哪 / 朝哪
        /// <summary>v1.0.3：同伴血量中转（<0 = 老档没这字段，读档后按满血补）。</summary>
        public float CompanionHp = -1f;

        public System.Func<Vector3> PlayerPositionProvider;

        public System.Func<Vector3> PlayerForwardProvider;

        public IGoalSystem Goals { get; private set; }
        /// 已完成到第几条目标（0 = 一条没做完）

        public int GoalDoneIndex { get; private set; }


        public bool EndingOpen { get; private set; }        // 结算面板开着
        public EndgameResult Ending { get; private set; }   // 结算结果

        public EndgameTrend EndgameTrend { get; private set; } = new EndgameTrend();   // v0.50：八项每天涨了多少
        public EndgameAdvice EndgameAdvice { get; private set; } = new EndgameAdvice();  // v0.51：差的那项怎么补

        public EndgameConfig EndgameCfg { get; private set; }   // v0.44：通关（撤离）
        public EndgameSystem Endgame { get; private set; }

        // ---- 系统 ----
        public GameClock Clock { get; private set; }
        public SaveSystem Save { get; private set; }

        public ICombatSystem Combat { get; private set; }
        public IRangedSystem Ranged { get; private set; }   // v1.0.2 远程武器
        public AiCraftSystem AiCraft { get; private set; }

        public IUpkeepSystem Upkeep { get; private set; }

        // ---- v0.80：新手引导 ----
        /// <summary>新手引导的进度（纯逻辑，界面只读它）</summary>
        public Game.Core.Tutorial.TutorialGuide Tutorial { get; private set; }
        /// <summary>累计合成成功多少次（引导要判"造过没"）</summary>
        public int CraftedCount;
        /// <summary>累计睡到天亮多少次（引导要判"睡过没"）</summary>
        public int SleptCount;


        // ---- AI 工坊（BYOK：用的是玩家自己的 Key）----
        public bool AiBusy { get; private set; }
        public string AiStatus = "";

        public AiCraftResult AiLast { get; private set; }


        readonly List<AiItemData> _aiData = new List<AiItemData>();

        public CompanionAgent Companion { get; private set; }


        readonly Dictionary<string, ItemDef> _itemIndex = new Dictionary<string, ItemDef>();

        CirclePlacement _placement;

        // 每片区域在内存里的一份状态（据点 / 仓库 / 是否已稳）
        readonly Dictionary<string, RegionSlot> _slots = new Dictionary<string, RegionSlot>();

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;

            Clock = GetComponent<GameClock>();
            if (Clock == null) Clock = gameObject.AddComponent<GameClock>();

            LoadPrefs();       // v0.78：音量 / 摇杆大小
            LoadConfigs();
            BuildSystems();

            EventBus.Subscribe<TickEvent>(OnTick);
            EventBus.Subscribe<BookUnlockedEvent>(OnBookUnlocked);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Subscribe<DayGainEvent>(OnDayGain);
            EventBus.Subscribe<DayStartedEvent>(OnDayStarted);

            if (AutoLoad && Save.HasSave()) LoadGame();
            else NewGame();

            // v20：半成品链自检（互锁 / 三层），有问题当场报出来，别等到玩家卡住
            var chainProblems = Crafting.CheckLoop();
            for (int i = 0; i < chainProblems.Count; i++) Debug.LogError("[合成链] " + chainProblems[i]);

            Debug.Log("[骨架] 就绪：物品 " + ItemCfg.Items.Count + " 种 / 建筑 " + BuildingCfg.Buildings.Count
                + " 种 / 配方 " + RecipeCfg.Recipes.Count + " 条 / 搜刮点 " + LootCfg.Spots.Count + " 处 / 敌人 " + EnemyCfg.Enemies.Count + " 种");
        }

        public int GoalsDoneCount()
        {
            if (Goals == null) return 0;
            var lines = GoalLines();
            int n = 0;
            for (int i = 0; i < lines.Count; i++) if (lines[i].Done) n++;
            return n;
        }

        public int GoalsTotalCount()
        {
            return GoalLines() != null ? GoalLines().Count : 0;
        }

        /// 结算面板关掉，继续玩（自由模式：地还是那片地，只是你已经通关了）
        public void CloseEndingPanel()
        {
            EndingOpen = false;
            if (Clock != null) Clock.Paused = false;
        }


        /// 仓库容量（公斤）= 所有储物箱容量之和
        public float WarehouseCapacity { get { return Warehouse != null ? Warehouse.MaxWeight : 0f; } }


        public float WeightOf(string itemId)
        {
            if (!string.IsNullOrEmpty(itemId) && _itemIndex.TryGetValue(itemId, out var def)) return def.Weight;
            return 0.5f;   // 表里没登记的物品按 0.5 算，防止出现 0 重量导致无限背
        }

        /// v0.43：单件体积（升）。表里没登记就按重量估（1 公斤 ≈ 1 升，水/罐头这个比例最实在）
        public float VolumeOf(string itemId)
        {
            if (!string.IsNullOrEmpty(itemId) && _itemIndex.TryGetValue(itemId, out var def) && def.Volume > 0f)
                return def.Volume;
            return WeightOf(itemId);
        }

        public string DisplayName(string itemId)
        {
            return _itemIndex.TryGetValue(itemId, out var def) && !string.IsNullOrEmpty(def.Name) ? def.Name : itemId;
        }

        public string CategoryOf(string itemId)
        {
            return _itemIndex.TryGetValue(itemId, out var def) ? def.Category : "";
        }

        static int MathRound(float v) { return (int)(v + 0.5f); }


        string ItemNameOf(string itemId)
        {
            if (ItemCfg == null || ItemCfg.Items == null) return itemId;
            for (int i = 0; i < ItemCfg.Items.Count; i++)
                if (ItemCfg.Items[i] != null && ItemCfg.Items[i].Id == itemId) return ItemCfg.Items[i].Name;
            return itemId;
        }

        /// 下一条还没做的主线（给"怎么补"指个方向）
        public string NextGoalTitle()
        {
            var g = NextGoalLine();
            return g != null && g.Def != null ? g.Def.Title : "";
        }

        public string NextGoalHint()
        {
            var g = NextGoalLine();
            return g != null && g.Def != null ? g.Def.Hint : "";
        }

        GoalLine NextGoalLine()
        {
            var lines = GoalLines();
            if (lines == null) return null;
            for (int i = 0; i < lines.Count; i++)
                if (!lines[i].Done) return lines[i];
            return null;
        }


        bool _endgameReadyNotified;


        float _goalTimer;

        public float RegionNeedFoodDays { get { return Regions != null ? Regions.NeedFoodDays(CurrentRegion, NeedFoodDays) : NeedFoodDays; } }


        public void LoadGame() { LoadGame(CurrentSaveSlot); }


        /// v0.66：导出一份存档到 exports 目录，返回完整路径
        public string ExportSaveNow()
        {
            SaveGame();
            return Save.ExportSave(Clock.Day, "");
        }

        /// v0.66：把导出的档导回来（覆盖当前槽，原档先备份成 .bak）
        public string ImportSaveNow(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return "没选文件";
            if (!Save.ImportSave(fileName)) return "导入失败：" + fileName;
            return "已导入 " + fileName + "（退出重进游戏生效；旧档备份成 .bak）";
        }

        public bool SaveGame() { return SaveGame(CurrentSaveSlot); }

        // ---- v0.72：存档码（换手机/平板，粘一段文字就搬过去） ----

        /// <summary>把当前进度压成一段可复制的码。没档返回空串。</summary>
        public string ExportSaveCode()
        {
            if (!SaveGame()) return "";
            var d = Save.Peek(CurrentSaveSlot);
            return d != null ? Game.Core.Save.SaveCode.Encode(d) : "";
        }

        /// <summary>拿一段码覆盖当前槽（旧档先备份成 beforecode-*.json）。</summary>
        public string ImportSaveCode(string code)
        {
            Game.Core.Save.SaveData d;
            string err;
            if (!Game.Core.Save.SaveCode.TryDecode(code, out d, out err)) return "存档码用不了：" + err;
            if (Save.HasSave(CurrentSaveSlot)) Save.ExportSave(Clock.Day, "beforecode");
            if (!Save.Save(d, CurrentSaveSlot)) return "写档失败，磁盘满了？";
            return "已写进槽 " + CurrentSaveSlot + "（旧档留了备份，退出重进生效）";
        }


        void TimerResetHint()
        {
            // 读档/新档后把时钟解暂停
            Clock.Paused = false;
        }


        /// 搜刮一个地点，返回给人看的结果文字。
        // v0.63：每个点翻几次就空（不然站门口一直按 E 就等于无限刷）
        readonly Dictionary<string, int> _lootLeft = new Dictionary<string, int>();

        int _spotsEmptied;   // 累计翻空过几个点（主线"摸干净"数这个）


        /// 上车。油箱最多装 TankUnits 份，装不满就按现有的走。
        public string DriveUp(string vehicleId)
        {
            if (string.IsNullOrEmpty(vehicleId)) return "没选车";
            if (!Vehicles.IsOwned(vehicleId)) return "这车还不是你的";
            var d = Vehicles.DefOf(vehicleId);
            if (d == null) return "没这辆车";

            bool scrapped = VehicleService.IsScrapped(vehicleId);
            bool inService = VehicleService.IsInService(vehicleId);
            int stock = FuelStock();
            if (scrapped || inService)
                return Game.Sim.Expedition.DrivingRules.WhyNot(scrapped, inService, stock > 0 ? 1 : 0);
            if (stock <= 0) return Game.Sim.Expedition.DrivingRules.WhyNot(false, false, 0);

            int units = TakeFuel(System.Math.Min(Game.Sim.Expedition.DrivingRules.TankUnits, stock));
            _drive = _driving.Start(vehicleId, d.Name, units);
            _drive.SpeedMps = Game.Sim.Expedition.DrivingRules.SpeedMps(d.Kmh);

            var sb = new System.Text.StringBuilder();
            sb.Append("上车：").Append(d.Name).Append("，油箱 ").Append(units).Append(" 份（");
            sb.Append(Game.Sim.Expedition.DrivingRules.SpecOf(d.Kmh, d.FuelPerDay)).Append("）");
            if (VehicleService.WearsOf(vehicleId) != null && Game.Sim.Expedition.DrivingRules.BreakdownPerKm(VehicleService.BreakdownChanceOf(vehicleId)) > 0.02f)
                sb.Append("｜这车该保养了，容易抛锚");
            return sb.ToString();
        }

        // v36：每栋楼翻到哪（key = 区域|点，value = 位图）
        readonly Dictionary<string, string> _interiorBits = new Dictionary<string, string>();

        public string GoFloor(int floor)
        {
            if (_interior == null) return "先进楼";
            if (floor < 1 || floor > _interior.Floors) return "没这层";
            if (_interiorSys.FloorBlocked(_interior, floor))
                return floor + " 层楼道被杂物堵死了——先清障";
            _interior.FloorNow = floor;
            return "上到 " + floor + " 层，还剩 " + _interior.LeftOnFloor(floor) + " 间";
        }

        public string SalvageStripOut(string vehicleId)
        {
            string msg;
            SalvageStrip(vehicleId, out msg);
            return msg;
        }

        public bool SendSquad(string spotId, List<string> names, int days, string vehicleId)
        {
            if (Expedition == null || Base == null) return false;
            string why;
            if (!Expedition.Start(Base, spotId, CurrentRegion != null ? CurrentRegion.Id : "", names, days, vehicleId, out why))
            {
                EventBus.Publish(new ToastEvent(why));
                return false;
            }

            var spot = Loot.GetSpot(spotId);
            string vname = Vehicles != null ? Vehicles.NameOf(vehicleId) : "步行";
            float cap = Vehicles != null ? Vehicles.CarryOf(vehicleId, names.Count) : 0f;
            float km = SquadTripKm(spotId, days);
            float road = CurrentRegion != null ? CurrentRegion.RoadFactor : 1.5f;
            string kmText = km > 0f
                ? "，这趟跑 " + km.ToString("0") + " 公里" +
                  (string.IsNullOrEmpty(vehicleId) ? "" : "（路况 ×" + road.ToString("0.0") + "，磨损按 " +
                   (km * road).ToString("0") + " 公里算）")
                : "";
            EventBus.Publish(new ToastEvent(names.Count + " 人" + (vname == "步行" ? "步行" : "开" + vname) +
                "去" + (spot != null ? spot.Name : spotId) + "，" + days + " 天后回来，这趟最多带回 " +
                cap.ToString("0") + " 公斤" + kmText + "（这几天不干岗位活）"));
            EventBus.Publish(new BaseChangedEvent());
            return true;
        }

        public bool SlotHasData(int saveSlot)
        {
            return Save.HasSave(saveSlot);
        }

        /// 当前该做的那条（全做完了返回 null）
        public GoalLine CurrentGoal()
        {
            if (Goals == null) return null;
            return Goals.Current(GoalCtx(), GoalDoneIndex);
        }

        /// 目标清单（给清单页画）
        public List<GoalLine> GoalLines()
        {
            if (Goals == null) return new List<GoalLine>();
            return Goals.Lines(GoalCtx(), GoalDoneIndex);
        }

        /// 手动标记（读档用）
        public void RestoreGoalIndex(int index)
        {
            GoalDoneIndex = index < 0 ? 0 : index;
            if (Goals != null && GoalDoneIndex > Goals.Count) GoalDoneIndex = Goals.Count;
        }

        /// 早上 6 点（0.25）
        public const float MorningProgress = 0.25f;

        /// 界面上显示用：一天多少现实分钟
        public float DayLengthMinutes { get { return Clock.DayLengthSeconds / 60f; } }

        // ---------------- v0.78：玩家偏好（跟着设备走，不跟存档走） ----------------
        /// 主音量 0~1
        public float MasterVolume = 0.8f;

        /// 摇杆大小倍数 0.75 / 1.0 / 1.35
        public float JoyScale = 1f;

        public void SetMasterVolume(float v)
        {
            MasterVolume = v < 0f ? 0f : (v > 1f ? 1f : v);
            PlayerPrefs.SetFloat(KeyVolume, MasterVolume);
            PlayerPrefs.Save();
        }

        public void SetJoyScale(float v)
        {
            JoyScale = v < 0.6f ? 0.6f : (v > 1.6f ? 1.6f : v);
            PlayerPrefs.SetFloat(KeyJoy, JoyScale);
            PlayerPrefs.Save();
        }

        // v1.1.6：画质档位（0 低 / 1 中 / 2 高），跟设备走不进存档
        public int QualityTier = 1;

        public void SetQualityTier(int tier)
        {
            QualityTier = Game.Core.Settings.QualityTierKit.Clamp(tier);
            PlayerPrefs.SetInt(KeyQuality, QualityTier);
            PlayerPrefs.Save();
            Game.Core.Settings.QualityTierKit.Apply(QualityTier);
        }

        const string KeyQuality = "dg.quality";

        const string KeyVolume = "dg.volume";
        const string KeyJoy = "dg.joy";

        void LoadPrefs()
        {
            MasterVolume = PlayerPrefs.GetFloat(KeyVolume, 0.8f);
            JoyScale = PlayerPrefs.GetFloat(KeyJoy, 1f);
            QualityTier = Game.Core.Settings.QualityTierKit.Clamp(PlayerPrefs.GetInt(KeyQuality, 1));
            Game.Core.Settings.QualityTierKit.Apply(QualityTier);   // v1.1.6：开局按档位落一次
        }

        /// v0.76：一天多少现实分钟（白名单 10/15/20/30），玩家可调
        public int DayMinutes { get { return DayLength.MinutesOf(Clock.DayLengthSeconds); } }

        /// 只改时钟，不吭声（读档、开新档走这条）
        public void ApplyDayMinutes(int minutes)
        {
            Clock.DayLengthSeconds = DayLength.SecondsOf(minutes);
        }

        /// 玩家在界面上点的，改完明确告诉一声
        public void SetDayMinutes(int minutes)
        {
            int m = DayLength.Clamp(minutes);
            ApplyDayMinutes(m);
            EventBus.Publish(new ToastEvent("一天 = 现实 " + DayLength.Label(m) + "：" + DayLength.Explain(m)));
        }


        /// 采纳上一次生成的结果：真的进游戏
        public bool AdoptAiResult()
        {
            if (AiLast == null || !AiLast.Ok) return false;

            RegisterCustomItem(AiLast.Item, AiLast.Recipe);
            AiStatus = "已加入合成台：" + AiLast.Item.Name;
            AiLast = null;
            return true;
        }

        public void DiscardAiResult()
        {
            AiLast = null;
            AiStatus = "已丢弃";
        }

        /// 把一件自建物品注册进系统（AI 生成的、读档恢复的都走这里）
        public void RegisterCustomItem(ItemDef item, RecipeDef recipe)
        {
            if (item == null || recipe == null || string.IsNullOrEmpty(item.Id)) return;
            if (_itemIndex.ContainsKey(item.Id)) return;

            ItemCfg.Items.Add(item);
            _itemIndex[item.Id] = item;
            Crafting.AddRecipe(recipe);
            _aiData.Add(ToAiData(item, recipe));
        }

        void RestoreAiItems(SaveData d)
        {
            _aiData.Clear();
            if (d == null || d.AiItems == null) return;

            for (int i = 0; i < d.AiItems.Count; i++)
            {
                AiItemData ad = d.AiItems[i];
                if (ad == null || string.IsNullOrEmpty(ad.Id)) continue;

                var item = new ItemDef { Id = ad.Id, Name = ad.Name, Category = ad.Category, Weight = ad.Weight };
                var recipe = new RecipeDef
                {
                    Id = "r_" + ad.Id,
                    Name = ad.Name,
                    OutputId = ad.Id,
                    OutputCount = 1,
                    Cost = new List<CostEntry>()
                };

                if (ad.CostIds != null && ad.CostCounts != null)
                    for (int k = 0; k < ad.CostIds.Count && k < ad.CostCounts.Count; k++)
                        recipe.Cost.Add(new CostEntry { Id = ad.CostIds[k], Count = ad.CostCounts[k] });

                RegisterCustomItem(item, recipe);
            }
        }

        static AiItemData ToAiData(ItemDef item, RecipeDef recipe)
        {
            var d = new AiItemData
            {
                Id = item.Id,
                Name = item.Name,
                Category = item.Category,
                Weight = item.Weight
            };
            if (recipe.Cost != null)
                for (int i = 0; i < recipe.Cost.Count; i++)
                {
                    d.CostIds.Add(recipe.Cost[i].Id);
                    d.CostCounts.Add(recipe.Cost[i].Count);
                }
            return d;
        }

        /// 新游戏：只留第一片区域，其它全部清空
        void ResetRegions()
        {
            _slots.Clear();

            string firstId = Regions != null && Regions.First != null ? Regions.First.Id : "region_1";
            var slot = NewSlot(firstId);
            _slots[firstId] = slot;
            Activate(slot);
        }

        RegionSlot NewSlotOrFirst()
        {
            foreach (var kv in _slots) return kv.Value;
            return NewSlot(Regions != null && Regions.First != null ? Regions.First.Id : "region_1");
        }

        public List<string> ClearedRegionIds()
        {
            var list = new List<string>();
            foreach (var kv in _slots) if (kv.Value.Cleared) list.Add(kv.Key);
            return list;
        }

        public bool IsRegionUnlocked(string regionId)
        {
            if (Regions == null) return false;
            return Regions.IsUnlocked(Regions.DefOf(regionId), ClearedRegionIds());
        }

        public bool IsRegionClearedById(string regionId)
        {
            return _slots.ContainsKey(regionId) && _slots[regionId].Cleared;
        }

        public static string TierName(int tier)
        {
            if (tier >= 3) return "三级工";
            if (tier == 2) return "二级工";
            return "临时工";
        }

        void OnDayStarted(DayStartedEvent e)
        {
            SettleEconomy(e.Day);

            // v1.3.0 水A2：每日保底配给——早上背包和仓库都没净水时，补 1 份到背包，不叠加
            if (Water != null)
            {
                int ration = Water.TryDailyRation(Bag, Warehouse);
                if (ration > 0)
                {
                    RefreshBagCapacity();
                    EventBus.Publish(new BaseChangedEvent());
                    EventBus.Publish(new ToastEvent("今日保底配给：" + DisplayName(Water.CleanWaterId) + " +" + ration));
                }
            }

            // v0.77：每天天亮自动存一次，别让玩了一整天的人一个闪退全没了
            if (AutoSaveOn) AutoSave();
        }

        /// v0.77：自动存档开关（存档页可以关掉）
        public bool AutoSaveOn = true;

        /// 静默存进当前槽（不弹提示，不切页）
        public void AutoSave()
        {
            if (Save == null || Ended) return;
            SaveGame(CurrentSaveSlot);
        }


        Vector3 PlayerPosition
        {
            get { return PlayerPositionProvider != null ? PlayerPositionProvider() : Vector3.zero; }
        }

        void OnDestroy()
        {
            if (I != this) return;
            EventBus.Unsubscribe<TickEvent>(OnTick);
            EventBus.Unsubscribe<BookUnlockedEvent>(OnBookUnlocked);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            I = null;
        }

    }
}
