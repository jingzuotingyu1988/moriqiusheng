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
using Game.Sim.Water;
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
        public RecipeConfig RecipeCfg { get; private set; }
        public LootConfig LootCfg { get; private set; }

        public BookConfig BookCfg { get; private set; }
        public SurvivalConfig SurvivalCfg { get; private set; }

        public BagConfig BagCfg { get; private set; }   // v31：背包升级 + 手推车
        public GoalConfig GoalCfg { get; private set; }   // v36：主线目标

        /// 上一次死在哪个坐标（掉包就掉在这儿）
        public float DeathSpotX { get; private set; }
        public float DeathSpotZ { get; private set; }

        public bool HasDeathSpot { get; private set; }
        /// 死着等玩家选：原地醒来 / 回据点

        public Inventory Bag { get; private set; }
        public Inventory Warehouse { get; private set; }   // 据点仓库（容量来自储物箱）

        public IBulletinSystem Bulletin { get; private set; }   // v30：公告板
        public IBagSystem BagGear { get; private set; }   // v31：背包等级 / 手推车

        /// v31：背包等级（1 起）、手推车有没有造出来、现在有没有推着出门
        public int BagLevel = 1;

        public ILootSystem Loot { get; private set; }
        public ILootEstimateSystem LootEstimate { get; private set; }   // v32：搜刮点预估产出

        public BookSystem Books { get; private set; }
        public IColonySystem Colony { get; private set; }

        // ---------------- 背包等级 / 手推车（v31）----------------

        /// 背包书加成（仓储管理残页）
        public float BagBookMul { get { return Books != null ? Books.Multiplier("storage") : 1f; } }


        /// 按"基础 + 背包升级 + 推车，再乘书加成"重算一次上限。装/脱推车、升级、拼书后都要调
        public void RefreshBagCapacity()
        {
            if (Bag == null) return;
            float mul = BagBookMul;
            // v0.59：骨折期间背不动东西，负重上限按伤打七折到全减
            float bone = Player != null ? InjuryRules.CarryMul(Player.Fracture) : 1f;
            Bag.MaxWeight = BagGear != null
                ? BagGear.CapacityOf(BagLevel, CartOut, mul) * bone
                : BaseMaxWeight * mul * bone;
            // v0.43：体积和格位一起重算——升背包不只多背几公斤，也多个口袋、多点容积
            Bag.MaxVolume = BagGear != null
                ? BagGear.VolumeOf(BagLevel, CartOut, mul)
                : 30f * mul;
            Bag.MaxSlots = BagGear != null ? BagGear.SlotsOf(BagLevel, CartOut) : 12;
        }

        /// 推车出门 / 放回家
        public bool ToggleCart()
        {
            if (BagGear == null) return false;
            if (!CartBuilt) { EventBus.Publish(new ToastEvent("还没造手推车，先去背包页造一个")); return false; }

            if (!CartOut)
            {
                CartOut = true;
                RefreshBagCapacity();
                EventBus.Publish(new ToastEvent("推车出门：能背 " + Bag.MaxWeight.ToString("0") + " 公斤，但禁冲刺、走路慢一截"));
                EventBus.Publish(new BaseChangedEvent());
                return true;
            }

            // 收车：先看背包里现有的货还背得动吗
            float capNoCart = BagGear.CapacityOf(BagLevel, false, BagBookMul);
            if (Bag.CurrentWeight > capNoCart + 0.0001f)
            {
                EventBus.Publish(new ToastEvent("背着 " + Bag.CurrentWeight.ToString("0.0") + " 公斤，收车就超重（不推车只能背 "
                    + capNoCart.ToString("0") + " 公斤），先卸点货"));
                return false;
            }

            CartOut = false;
            RefreshBagCapacity();
            EventBus.Publish(new ToastEvent("手推车放回家了，能背 " + Bag.MaxWeight.ToString("0") + " 公斤"));
            EventBus.Publish(new BaseChangedEvent());
            return true;
        }

        /// 背包 -> 仓库
        public int StoreItem(string itemId, int count)
        {
            if (Warehouse == null || count <= 0) return 0;
            if (WarehouseCapacity <= 0f)
            {
                EventBus.Publish(new ToastEvent("还没有储物箱，先去建造页造一个"));
                return 0;
            }
            int moved = Storage.Move(Bag, Warehouse, itemId, count);
            if (moved <= 0)
            {
                string why;
                Warehouse.CanAdd(itemId, 1, out why);
                EventBus.Publish(new ToastEvent("仓库放不下：" + (why ?? "原因不明") + "（"
                    + Warehouse.CurrentWeight.ToString("0.0") + "/" + WarehouseCapacity.ToString("0") + " 公斤）"));
            }
            return moved;
        }

        /// 仓库 -> 背包
        public int TakeItem(string itemId, int count)
        {
            if (Warehouse == null || count <= 0) return 0;
            int moved = Storage.Move(Warehouse, Bag, itemId, count);
            if (moved <= 0)
            {
                // v0.43：别只说"放不下"，说清是超重、体积满还是格子满
                string why;
                Bag.CanAdd(itemId, 1, out why);
                EventBus.Publish(new ToastEvent("背包放不下：" + (why ?? "原因不明")));
            }
            return moved;
        }

        void OnBookUnlocked(BookUnlockedEvent e)
        {
            RefreshBagCapacity();
            Debug.Log("[书] 拼齐：" + DisplayName(e.BookId) + "（" + e.Modifier + " " + e.Value + "）");
        }


        /// 原地醒来：丢一半背包，位置不动
        public void RespawnAtSpot()
        {
            DoRespawn(false);
        }

        void DoRespawn(bool atBase)
        {
            if (!DeathPending) return;

            // v0.66：死在楼里 → 楼内数据先清掉，表现层收到标记后自己收场（人回野外/营地）
            if (_interior != null)
            {
                _interior = null;
                InteriorAbortPending = true;
            }

            DeathResult r = Death.Apply(Player, Bag, atBase, DeathCount);
            DeathCount = r.Deaths;

            // v39：丢下来的东西不凭空消失，在死的地方留一个包，走回去能捡
            if (r.Lost != null && r.Lost.Count > 0)
            {
                float bx = HasDeathSpot ? DeathSpotX : PlayerXForDrop();
                float bz = HasDeathSpot ? DeathSpotZ : PlayerZForDrop();
                var dropped = new DroppedBag("bag_" + Clock.Day + "_" + (Base.DroppedBags.Count + 1), bx, bz, Clock.Day);
                for (int i = 0; i < r.Lost.Count; i++) dropped.Items.Add(r.Lost[i]);
                Base.DroppedBags.Add(dropped);
                r.Summary += "；包掉在原地（" + dropped.TotalItems + " 件，回去按 E 捡）";
            }
            HasDeathSpot = false;
            LastDeathSummary = r.Summary;
            DeathPending = false;
            Clock.Paused = false;

            if (atBase)
            {
                // 回据点要"躺一天"：走正常跨天，工资/灶台/围墙/采集队都照结算
                int daysCrossed;
                Clock.SkipTo(MorningProgress, out daysCrossed);
                if (daysCrossed <= 0) SettleEconomy(Clock.Day);
                EventBus.Publish(new PlayerRespawnEvent(BaseCenter.x, 0f, BaseCenter.z));
            }
            else
            {
                // 原地醒来：位置不动，只把 Paused 放开
                Debug.Log("[复活] 原地醒来。");
            }

            RefreshBagCapacity();
            EventBus.Publish(new BaseChangedEvent());
            EventBus.Publish(new ToastEvent(r.Summary));
            Debug.Log("[复活] " + r.Summary);
        }


        /// 读档时把这片地上的掉包搬回 Base
        void LoadDroppedBags(RegionSlot slot, RegionSaveData rs)
        {
            if (slot == null || rs == null || rs.DroppedBags == null) return;
            for (int b = 0; b < rs.DroppedBags.Count; b++)
            {
                var bd = rs.DroppedBags[b];
                if (bd == null) continue;
                var one = new DroppedBag(bd.Id, bd.X, bd.Z, bd.Day);
                if (bd.Items != null)
                    for (int k = 0; k < bd.Items.Count; k++)
                        if (bd.Items[k] != null && !string.IsNullOrEmpty(bd.Items[k].Id) && bd.Items[k].Count > 0)
                            one.Items.Add(new KeyValuePair<string, int>(bd.Items[k].Id, bd.Items[k].Count));
                if (one.Items.Count > 0) slot.Base.DroppedBags.Add(one);
            }
        }

        /// 死的那一刻记下坐标，掉包就掉在这儿
        public void NoteDeathSpot(float x, float z)
        {
            DeathSpotX = x;
            DeathSpotZ = z;
            HasDeathSpot = true;
        }

        float PlayerXForDrop() { return HasDeathSpot ? DeathSpotX : BaseCenter.x; }
        float PlayerZForDrop() { return HasDeathSpot ? DeathSpotZ : BaseCenter.z; }

        /// 地上现在有几个包、离玩家最近的在哪儿（View / 交互提示用）
        public int DroppedBagCount { get { return Base != null ? Base.DroppedBags.Count : 0; } }


        public DroppedBag NearestBag(float x, float z, float maxDist)
        {
            if (Base == null) return null;
            DroppedBag best = null;
            float bestD = maxDist;
            for (int i = 0; i < Base.DroppedBags.Count; i++)
            {
                var bag = Base.DroppedBags[i];
                if (bag == null) continue;
                float dx = bag.X - x, dz = bag.Z - z;
                float d = (float)System.Math.Sqrt(dx * dx + dz * dz);
                if (d < bestD) { bestD = d; best = bag; }
            }
            return best;
        }

        /// 把包捡回背包：一件一件装，装不下的留在包里。返回给玩家看的一句话。
        public string PickUpBag(string bagId)
        {
            if (Base == null || string.IsNullOrEmpty(bagId)) return "地上没有包";
            DroppedBag target = null;
            for (int i = 0; i < Base.DroppedBags.Count; i++)
                if (Base.DroppedBags[i] != null && Base.DroppedBags[i].Id == bagId) { target = Base.DroppedBags[i]; break; }
            if (target == null) return "包已经不在了";

            int moved = 0, stuck = 0;
            var snapshot = new List<KeyValuePair<string, int>>(target.Items);
            target.Items.Clear();

            for (int i = 0; i < snapshot.Count; i++)
            {
                string id = snapshot[i].Key;
                int left = 0;
                for (int k = 0; k < snapshot[i].Value; k++)
                {
                    if (Bag.TryAdd(id, 1)) moved++;
                    else { left++; stuck++; }
                }
                if (left > 0) target.Items.Add(new KeyValuePair<string, int>(id, left));
            }

            if (target.Items.Count == 0) Base.DroppedBags.Remove(target);

            RefreshBagCapacity();
            EventBus.Publish(new BaseChangedEvent());

            string why0;
            Bag.CanAdd("water", 1, out why0);   // 探一下当前是哪种满
            string reason = moved == 0 ? ("背包" + (why0 ?? "满了") + "，一件都装不下") : "";
            if (moved == 0) return reason;
            if (stuck > 0) return "捡回 " + moved + " 件，" + (why0 ?? "背包满了") + "，还有 " + stuck + " 件留在包里";
            return "捡回 " + moved + " 件，包空了";
        }

        /// 用一件东西（吃 / 喝 / 吃药 / 包扎），返回给玩家看的一句话
        public string UseItem(string id)
        {
            if (Consume == null) return "用不了";
            ConsumeResult r = Consume.Use(id, Bag, Player);
            if (r.Ok)
            {
                RefreshBagCapacity();
                EventBus.Publish(new BaseChangedEvent());
            }
            return r.Message;
        }

        public bool SaveGame(int saveSlot)
        {
            CurrentSaveSlot = saveSlot < 1 ? 1 : saveSlot;
            SaveData d = new SaveData();
            d.DeathCount = DeathCount;
            d.CompanionHp = Companion != null && Companion.Combat != null ? Companion.Combat.CurrentHp : -1f;   // v1.0.3
            d.Wound = Player.Wound;         // v39
            d.Fracture = Player.Fracture;   // v0.59
            d.Fever = Player.Fever;
            d.Infection = Player.Infection;
            d.Day = Clock.Day;
            d.DayProgress = Clock.DayProgress;
            d.DayLengthMinutes = DayMinutes;   // v37
            d.TutorialDone = Tutorial != null && Tutorial.Done;                 // v38
            d.TutorialStep = Tutorial != null ? (int)Tutorial.Step : 5;         // v38
            d.TutorialWalked = Tutorial != null ? Tutorial.Walked : 0f;         // v38
            d.Hunger = Player.Hunger;
            d.Thirst = Player.Thirst;
            d.Warmth = Player.Warmth;
            d.Stamina = Player.Stamina;
            d.Health = Player.Health;
            d.FlashlightOn = Player.FlashlightOn;
            d.FlashlightCharge = Player.FlashlightCharge;
            d.Inventory = Bag.ToSave();
            d.Buildings = new List<string>();
            d.BagLevel = BagLevel;   // v31
            d.GoalDoneIndex = GoalDoneIndex;   // v36
            d.Ended = Ended;                    // v0.44：撤离结算
            if (RoadState != null)              // v0.45：路上进度
            {
                d.RoadActive = RoadState.Active;
                d.RoadLeg = RoadState.Leg;
                d.RoadLostMoney = RoadState.LostMoney;
                d.RoadLostMorale = RoadState.LostMorale;
                d.RoadDelayDays = RoadState.DelayDays;
                d.RoadPickedOptions = new List<int>(RoadState.PickedOptions);
                d.RoadEvents = new List<int>(RoadState.EventIndices);
                d.RoadTrouble = RoadState.Trouble;
                d.RoadWear = RoadState.Wear;
                d.EndgameNotified = NotifiedEndgame;   // v0.48
            }
            if (Ending != null)
            {
                d.EndingDay = Ending.Day;
                d.EndingGrade = Ending.Grade ?? "";
                d.EndingResidents = Ending.Residents;
                d.EndingCash = Ending.Cash;
                d.EndingGoalsDone = Ending.GoalsDone;
            }
            d.CartBuilt = CartBuilt;
            d.CartOut = CartOut;
            d.VehiclesOwned = Vehicles != null ? Vehicles.SaveOwned() : new List<string>();   // v33
            if (VehicleService != null)   // v34：每辆车的剩余公里 + 正在修的那台
            {
                d.VehicleStates = VehicleService.ToSaveStates();
                d.ServiceJob = VehicleService.ToSaveJob();
            }

            if (Wallet != null)
            {
                d.Cash = Wallet.Cash;
                d.Debt = Wallet.Debt;
                d.ArrearsDays = Wallet.ArrearsDays;
            }
            if (Market != null) Market.SaveTo(d.MarketSoldKeys, d.MarketSoldCounts);
            if (Market != null) Market.SaveBoughtTo(d.MarketBoughtKeys, d.MarketBoughtCounts);     // v0.54
            SaveLootLeftTo(d.LootLeftKeys, d.LootLeftCounts);                                    // v0.63
            SaveInteriorTo(d.InteriorSpotIds, d.InteriorBits);                                   // v0.65
            d.SpotsEmptied = _spotsEmptied;

            // v9：每片区域各存一份据点 / 居民 / 仓库
            d.Regions = new List<RegionSaveData>();
            foreach (var kv in _slots)
            {
                var slot = kv.Value;
                var rs = new RegionSaveData { RegionId = slot.Id, Cleared = slot.Cleared };
                rs.HomeCandidateId = slot.Base.HomeCandidateId ?? "";
                rs.HomeFloor = slot.Base.HomeFloor;
                rs.HomeRoom = slot.Base.HomeRoom;
                rs.HomeSet = slot.Base.HomeSet;
                rs.HomeDoorTier = slot.Base.HomeDoorTier ?? "";
                rs.HomeDoorStyle = slot.Base.HomeDoorStyle;
                rs.HomeWindowTier = slot.Base.HomeWindowTier ?? "";
                rs.HomeWindowStyle = slot.Base.HomeWindowStyle;
                rs.HomeFloorTier = slot.Base.HomeFloorTier ?? "";
                rs.HomeFloorStyle = slot.Base.HomeFloorStyle;
                rs.HomeLightTier = slot.Base.HomeLightTier ?? "";
                rs.HomeLightStyle = slot.Base.HomeLightStyle;
                rs.HomeBedTier = slot.Base.HomeBedTier ?? "";
                rs.HomeBedStyle = slot.Base.HomeBedStyle;
                rs.HomeRepairPart = slot.Base.HomeRepairPart ?? "";
                rs.HomeRepairTier = slot.Base.HomeRepairTier ?? "";
                rs.HomeRepairStyle = slot.Base.HomeRepairStyle;
                rs.HomeRepairRemaining = slot.Base.HomeRepairRemaining;
                rs.HomeRepairQueue = new List<string>();
                if (slot.Base.HomeRepairQueue != null)
                    for (int qi = 0; qi < slot.Base.HomeRepairQueue.Count; qi++)
                        rs.HomeRepairQueue.Add(slot.Base.HomeRepairQueue[qi]);
                rs.HomeTypeId = slot.Base.HomeTypeId ?? "";

                for (int i = 0; i < slot.Base.Buildings.Count; i++)
                {
                    var bi = slot.Base.Buildings[i];
                    rs.BuildingList.Add(new BuildingData { Id = bi.Id, X = bi.X, Z = bi.Z, Level = bi.Level, FarmDay = bi.FarmDay, WorkRecipe = bi.WorkRecipe ?? "", WorkLeft = bi.WorkLeft, Durability = bi.Durability });
                }

                for (int i = 0; i < slot.Base.Expeditions.Count; i++)
                {
                    var e = slot.Base.Expeditions[i];
                    var ed = new ExpeditionData
                    {
                        SpotId = e.SpotId, RegionId = e.RegionId, DaysLeft = e.DaysLeft,
                        VehicleId = e.VehicleId ?? "", CarriedWeight = e.CarriedWeight,   // v33
                        TripKm = e.TripKm                                                 // v34
                    };
                    for (int m = 0; m < e.Members.Count; m++) ed.Members.Add(e.Members[m]);
                    for (int q = 0; q < e.CarriedItems.Count; q++)                       // v0.43：已装清单
                        ed.CarriedItems.Add(new ItemStackData { Id = e.CarriedItems[q].Key, Count = e.CarriedItems[q].Value });
                    rs.Expeditions.Add(ed);
                }

                for (int i = 0; i < slot.Base.Residents.Count; i++)
                    rs.Residents.Add(new ResidentData
                    {
                        Name = slot.Base.Residents[i].Name,
                        Job = slot.Base.Residents[i].Job,
                        Skill = slot.Base.Residents[i].Skill,
                        Tier = slot.Base.Residents[i].Tier,
                        DaysWorked = slot.Base.Residents[i].DaysWorked,
                        Level = slot.Base.Residents[i].Level,
                        Exp = slot.Base.Residents[i].Exp,
                        SkillPoints = slot.Base.Residents[i].SkillPoints,
                        Trait = slot.Base.Residents[i].Trait,
                        Learned = new List<string>(slot.Base.Residents[i].Learned),
                        Morale = slot.Base.Residents[i].Morale,
                        Fatigue = slot.Base.Residents[i].Fatigue,
                        RestDays = slot.Base.Residents[i].RestDays,
                        LastRaiseDay = slot.Base.Residents[i].LastRaiseDay,
                        IsMayor = slot.Base.Residents[i].IsMayor
                    });

                for (int i = 0; i < slot.Base.DroppedBags.Count; i++)   // v39：掉在地上的包
                {
                    var bag = slot.Base.DroppedBags[i];
                    if (bag == null) continue;
                    var bd = new DroppedBagData { Id = bag.Id, X = bag.X, Z = bag.Z, Day = bag.Day };
                    for (int k = 0; k < bag.Items.Count; k++)
                        bd.Items.Add(new ItemStackData { Id = bag.Items[k].Key, Count = bag.Items[k].Value });
                    rs.DroppedBags.Add(bd);
                }

                if (slot.Warehouse != null) rs.Warehouse = slot.Warehouse.ToSave();
                d.Regions.Add(rs);
            }
            d.CurrentRegionId = CurrentRegion != null ? CurrentRegion.Id : "";

            d.AiItems = new List<AiItemData>(_aiData);
            Books.SaveTo(d.UnlockedBooks, d.FragmentBookIds, d.FragmentCounts);
            if (d.DoneContracts == null) d.DoneContracts = new List<string>();
            else d.DoneContracts.Clear();
            foreach (var cid in _doneContracts) d.DoneContracts.Add(cid);   // v1.0.6

            return Save.Save(d, CurrentSaveSlot);
        }

        /// 这个点现在还剩几次（界面提示用）
        public int SpotLeft(string spotId)
        {
            if (string.IsNullOrEmpty(spotId)) return 0;
            int cap = SpotCapacity(spotId);
            int left;
            if (!_lootLeft.TryGetValue(KeyOfSpot(spotId), out left)) left = cap;
            return left;
        }

        public int SpotCapacity(string spotId)
        {
            float km = SpotDistanceKm(spotId);
            return Game.Sim.Loot.SpotBudget.CapacityOf(km <= 0f ? 8f : km);
        }

        string KeyOfSpot(string spotId)
        {
            string region = CurrentRegion != null ? CurrentRegion.Id : "r";
            return region + "|" + spotId;
        }

        /// 翻空过几个点（主线用）
        public int SpotsEmptied { get { return _spotsEmptied; } }


        /// 每天给每个翻过的点回一点
        void RegrowSpots()
        {
            if (_lootLeft.Count == 0) return;
            var keys = new List<string>(_lootLeft.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                string k = keys[i];
                string spot = k.Contains("|") ? k.Substring(k.LastIndexOf('|') + 1) : k;
                int cap = SpotCapacity(spot);
                _lootLeft[k] = Game.Sim.Loot.SpotBudget.AfterNewDay(_lootLeft[k], cap);
            }
        }

        /// 存档用：把每点的剩余次数摊平成两列
        public void SaveLootLeftTo(List<string> keys, List<int> counts)
        {
            keys.Clear(); counts.Clear();
            foreach (var kv in _lootLeft)
            {
                keys.Add(kv.Key);
                counts.Add(kv.Value);
            }
        }

        public void LoadLootLeftFrom(List<string> keys, List<int> counts, int emptied)
        {
            _lootLeft.Clear();
            if (keys != null && counts != null)
                for (int i = 0; i < keys.Count && i < counts.Count; i++)
                    if (!string.IsNullOrEmpty(keys[i])) _lootLeft[keys[i]] = counts[i];
            _spotsEmptied = emptied < 0 ? 0 : emptied;
        }

        public string Scavenge(string spotId)
        {
            // v0.63：先看这个点还有没有货
            int cap = SpotCapacity(spotId);
            int left = SpotLeft(spotId);
            if (left <= 0)
                return "翻空了——这地方被人翻过好几遍，明天再来（每天会回一点）";

            ApplySearchThirst();   // v1.3.0 水A3：搜刮额外扣口渴
            int seed = System.Environment.TickCount;
            string regionId = CurrentRegion != null ? CurrentRegion.Id : null;
            List<LootDrop> drops = Loot.Roll(spotId, regionId, seed);

            // 扣一次；扣到 0 就算这个点被翻空
            int after = Game.Sim.Loot.SpotBudget.AfterSearch(left);
            _lootLeft[KeyOfSpot(spotId)] = after;
            if (Game.Sim.Loot.SpotBudget.IsEmpty(after)) _spotsEmptied++;

            if (drops.Count == 0) return "翻了半天，什么也没有。" + Game.Sim.Loot.SpotBudget.StateOf(after, cap);

            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < drops.Count; i++)
            {
                LootDrop d = drops[i];

                // 书残页不进背包，直接进书域记账
                if (CategoryOf(d.Id) == "book")
                {
                    bool done = Books.AddFragment(d.Id);
                    sb.Append(done ? "《" + DisplayName(d.Id) + "》拼齐！ " : DisplayName(d.Id) + " +1 ");
                    continue;
                }

                if (Bag.TryAdd(d.Id, d.Count)) sb.Append(DisplayName(d.Id) + " x" + d.Count + " ");
                else sb.Append("（" + DisplayName(d.Id) + " 背不动，扔了） ");
            }
            string state = Game.Sim.Loot.SpotBudget.StateOf(after, cap);
            if (!string.IsNullOrEmpty(state)) sb.Append("（").Append(state).Append("）");
            return sb.ToString();
        }

        /// 身上 + 仓库一共几份燃料
        public int FuelStock()
        {
            int n = 0;
            if (Bag != null) n += Bag.Count("fuel");
            if (Warehouse != null) n += Warehouse.Count("fuel");
            return n;
        }

        /// 装油：背包先出，不够再从仓库拿
        int TakeFuel(int want)
        {
            int got = 0;
            while (got < want && Bag != null && Bag.Count("fuel") > 0) { Bag.TryRemove("fuel", 1); got++; }
            while (got < want && Warehouse != null && Warehouse.Count("fuel") > 0) { Warehouse.TryRemove("fuel", 1); got++; }
            return got;
        }

        // ---------------- 楼内搜刮（v0.63） ----------------
        // 以前搜刮点就是地上一个方块，按 E 就出货，等于没有"楼"。
        // 现在：按 E 进门 → 逐层逐间翻 → 楼道可能被杂物堵死（要清） → 顶层有口箱子。
        readonly Game.Sim.Loot.InteriorSystem _interiorSys = new Game.Sim.Loot.InteriorSystem();

        Game.Sim.Loot.InteriorMap _interior;

        public Game.Sim.Loot.InteriorMap InteriorNow { get { return _interior; } }


        /// v0.66：死亡等意外把楼内数据清了，表现层据此退出楼内场景
        public bool InteriorAbortPending { get; private set; }
        public void ClearInteriorAbort() { InteriorAbortPending = false; }

        public void SaveInteriorTo(List<string> ids, List<string> bits)
        {
            ids.Clear(); bits.Clear();
            foreach (var kv in _interiorBits) { ids.Add(kv.Key); bits.Add(kv.Value); }
        }

        public void LoadInteriorFrom(List<string> ids, List<string> bits)
        {
            _interiorBits.Clear();
            if (ids == null || bits == null) return;
            for (int i = 0; i < ids.Count && i < bits.Count; i++)
                if (!string.IsNullOrEmpty(ids[i])) _interiorBits[ids[i]] = bits[i];
        }

        public bool InInterior { get { return _interior != null; } }


        /// 进楼。楼多大由这个点多远决定，楼道堵不堵按概率抽。
        public string EnterInterior(string spotId)
        {
            if (string.IsNullOrEmpty(spotId)) return "找不到这个地方";
            if (SpotLeft(spotId) <= 0) return "这地方翻空了——明天再来";
            float km = SpotDistanceKm(spotId);
            if (km <= 0f) km = 8f;
            int seed = System.Environment.TickCount;
            var rnd = new System.Random(seed);
            _interior = _interiorSys.Build(spotId, km, () => (float)rnd.NextDouble());

            // v36 / v0.65：这栋楼以前翻到哪，读回来（不然退出重进又能重刷）
            string key = KeyOfSpot(spotId);
            string bits;
            if (_interiorBits.TryGetValue(key, out bits) && !string.IsNullOrEmpty(bits))
                _interiorSys.LoadBits(_interior, bits);
            var sb = new System.Text.StringBuilder();
            sb.Append("推门进去——").Append(Game.Sim.Loot.InteriorRules.ShapeOf(km));
            if (_interiorSys.FloorBlocked(_interior, 1)) sb.Append("，一楼门口堆着东西");
            return sb.ToString();
        }

        public string LeaveInterior()
        {
            if (_interior == null) return "";
            string id = _interior.SpotId;
            _interior = null;
            return "出来透气（" + SpotLeft(id) + " 次还能翻）";
        }

        /// 清障：要身上有根铁条/铁片当撬棍（扣 1 件 scrap），清完这一层能进
        public string ClearBlock()
        {
            if (_interior == null) return "先进楼";
            int f = _interior.FloorNow;
            if (!_interiorSys.FloorBlocked(_interior, f))
                return "这层楼道是通的，不用清";
            // 允许清"上一层入口"：人在楼下，清完才上得去
            int target = f;
            if (!_interiorSys.FloorBlocked(_interior, target) && f < _interior.Floors) target = f + 1;
            if (!_interiorSys.FloorBlocked(_interior, target))
                return "上面那层也通了";
            if (Bag.Count("scrap") < 1) return "手里没根铁条，撬不动这堆东西（要 1 份废铁）";
            Bag.TryRemove("scrap", 1);
            _interiorSys.ClearBlock(_interior, target);
            return "用铁条把 " + target + " 层的杂物撬开了（耗 1 份废铁，耽误小半天）";
        }

        /// 翻一间屋：抽出 1 件，数量按室内倍率缩水；顶层那口箱子额外给件好东西。
        public string SearchRoom()
        {
            if (_interior == null) return "先进楼";
            string spotId = _interior.SpotId;
            var room = _interiorSys.NextRoom(_interior);
            if (room == null)
            {
                if (_interior.FloorNow < _interior.Floors)
                    return "这层翻完了，上楼（" + _interior.FloorNow + "/" + _interior.Floors + " 层）";
                return "整栋翻干净了";
            }
            if (SpotLeft(spotId) <= 0)
                return "翻到这儿没剩什么了（这地方今天到头了，明天再来）";

            return DoSearchRoom(room);
        }

        /// v0.65：走到哪个柜子前就翻哪一间（人进楼以后用这个）
        public string SearchRoomAt(int floor, int index)
        {
            if (_interior == null) return "先进楼";
            var room = _interior.Room(floor, index);
            if (room == null) return "没这间";
            if (room.Searched) return "这间翻过了，抽屉是空的";
            if (SpotLeft(_interior.SpotId) <= 0) return "这地方今天翻空了，明天再来";
            return DoSearchRoom(room);
        }

        string DoSearchRoom(Game.Sim.Loot.InteriorRoom room)
        {
            ApplySearchThirst();   // v1.3.0 水A3：翻柜子 / 搜房间额外扣口渴
            string spotId = _interior.SpotId;
            int seed = System.Environment.TickCount + room.Floor * 31 + room.Index * 7;
            string regionId = CurrentRegion != null ? CurrentRegion.Id : null;
            List<LootDrop> drops = Loot.Roll(spotId, regionId, seed);

            var sb = new System.Text.StringBuilder();
            sb.Append(room.Floor).Append("-").Append(room.Index + 1).Append(" 号房：");

            bool got = false;
            if (drops != null && drops.Count > 0)
            {
                LootDrop d = drops[0];
                int n = (int)System.Math.Round(d.Count * Game.Sim.Loot.InteriorRules.RoomYieldMul);
                if (n < 1) n = 1;
                if (CategoryOf(d.Id) == "book")
                {
                    bool done = Books.AddFragment(d.Id);
                    sb.Append(done ? "《" + DisplayName(d.Id) + "》拼齐！ " : DisplayName(d.Id) + " +1 ");
                    got = true;
                }
                else if (Bag.TryAdd(d.Id, n)) { sb.Append(DisplayName(d.Id) + " x" + n + " "); got = true; }
                else sb.Append(DisplayName(d.Id) + " 背不动，扔了 ");
            }

            // 顶层那口箱子
            if (room.TopLoot && !room.Opened)
            {
                string[] good = { "part_circuit", "part_metal", "pill" };
                string pick = good[System.Math.Abs(seed) % good.Length];
                if (Bag.TryAdd(pick, 1)) sb.Append("｜箱子里翻出 " + DisplayName(pick) + " x1 ");
                got = true;
            }

            if (!got) sb.Append("空的，抽屉都被拉开了");

            _interiorSys.MarkSearched(_interior, room);

            // 翻一间算消耗这个点一次
            int cap = SpotCapacity(spotId);
            int left = SpotLeft(spotId);
            int after = Game.Sim.Loot.SpotBudget.AfterSearch(left);
            _lootLeft[KeyOfSpot(spotId)] = after;
            if (Game.Sim.Loot.SpotBudget.IsEmpty(after)) _spotsEmptied++;

            if (after <= 0) sb.Append("｜这地方彻底空了");

            // v36：这栋楼的进度落进字典，存档时一起写出去
            _interiorBits[KeyOfSpot(spotId)] = _interiorSys.ToBits(_interior);
            return sb.ToString();
        }

        void ApplySearchThirst()
        {
            if (Water != null && Player != null)
                Water.ApplyActivityThirst(Player, WaterActivity.Search, 1f);
        }

        public string InteriorHint()
        {
            return _interiorSys.Describe(_interior);
        }

        /// 区域页用：把一片区域的产出倾向写成一句话（"铁片 ×1.7　布料 ×0.6"）
        public string RegionLootHint(RegionDef def)
        {
            if (def == null || def.LootMods == null || def.LootMods.Count == 0) return "产出倾向：和别处一样";
            var tops = new List<RegionLootMod>();
            var lows = new List<RegionLootMod>();
            for (int i = 0; i < def.LootMods.Count; i++)
            {
                var m = def.LootMods[i];
                if (m == null || string.IsNullOrEmpty(m.ItemId)) continue;
                if (m.Chance >= 1.1f) tops.Add(m);
                else if (m.Chance <= 0.9f) lows.Add(m);
            }
            tops.Sort((a, c) => c.Chance.CompareTo(a.Chance));
            lows.Sort((a, c) => a.Chance.CompareTo(c.Chance));

            var sb = new System.Text.StringBuilder();
            sb.Append("产出倾向：");
            for (int i = 0; i < tops.Count && i < 3; i++)
                sb.Append(DisplayName(tops[i].ItemId) + " ×" + tops[i].Chance.ToString("0.0") + "　");
            for (int i = 0; i < lows.Count && i < 2; i++)
                sb.Append(DisplayName(lows[i].ItemId) + " ×" + lows[i].Chance.ToString("0.0") + "　");
            if (tops.Count == 0 && lows.Count == 0) sb.Append("和别处一样");
            return sb.ToString().TrimEnd('　');
        }

        /// v34：这个搜刮点单程多少公里（配置在 regions.json 的点位上）
        public float SpotDistanceKm(string spotId)
        {
            if (CurrentRegion == null || CurrentRegion.Spots == null || string.IsNullOrEmpty(spotId)) return 0f;
            for (int i = 0; i < CurrentRegion.Spots.Count; i++)
            {
                var sp = CurrentRegion.Spots[i];
                if (sp == null || sp.SpotId != spotId) continue;
                return sp.DistanceKm < 0f ? 0f : sp.DistanceKm;
            }
            return 0f;
        }

        /// 当前区域能派的搜刮点（去重，同一个 spotId 只留一个）
        public List<LootSpot> RegionSpots()
        {
            var list = new List<LootSpot>();
            if (CurrentRegion == null || Loot == null || CurrentRegion.Spots == null) return list;
            var seen = new HashSet<string>();
            for (int i = 0; i < CurrentRegion.Spots.Count; i++)
            {
                string id = CurrentRegion.Spots[i].SpotId;
                if (string.IsNullOrEmpty(id) || seen.Contains(id)) continue;
                var spot = Loot.GetSpot(id);
                if (spot == null) continue;
                seen.Add(id);
                list.Add(spot);
            }
            return list;
        }


        /// 这个点每搜一次平均出什么，按件数从多到少（用当前区域的口径）
        public List<LootShare> SpotEstimate(string spotId)
        {
            if (LootEstimate == null) return new List<LootShare>();
            return LootEstimate.Estimate(spotId, CurrentRegion != null ? CurrentRegion.Id : "");
        }

        /// 这个点每搜一次平均总共几件
        public float SpotTotal(string spotId)
        {
            if (LootEstimate == null) return 0f;
            return LootEstimate.TotalPerRoll(spotId, CurrentRegion != null ? CurrentRegion.Id : "");
        }

        /// 这个点在当前区域里，某样东西平均几件
        public float SpotItemPerRoll(string spotId, string itemId)
        {
            if (LootEstimate == null) return 0f;
            return LootEstimate.PerRoll(spotId, CurrentRegion != null ? CurrentRegion.Id : "", itemId);
        }

        /// "布料≈2.4 · 塑料≈0.6 · 绷带≈0.2"——界面上直接给玩家看的话
        public string SpotTopText(string spotId, int top)
        {
            var list = SpotEstimate(spotId);
            if (list.Count == 0) return "这个点搜不出东西（配置里没写掉落）";
            var sb = new System.Text.StringBuilder();
            int n = top < 1 ? 1 : top;
            for (int i = 0; i < list.Count && i < n; i++)
            {
                if (i > 0) sb.Append(" · ");
                sb.Append(DisplayName(list[i].Id) + "≈" + list[i].PerRoll.ToString("0.0") + " 件");
            }
            return sb.ToString();
        }

        /// 全区域所有搜刮点出现过的物品（给"我要找"筛选条用），按总期望降序
        public List<string> RegionLootItemIds()
        {
            var totals = new Dictionary<string, float>();
            var spots = RegionSpots();
            for (int i = 0; i < spots.Count; i++)
            {
                var list = SpotEstimate(spots[i].Id);
                for (int k = 0; k < list.Count; k++)
                {
                    if (totals.ContainsKey(list[k].Id)) totals[list[k].Id] += list[k].PerRoll;
                    else totals[list[k].Id] = list[k].PerRoll;
                }
            }

            var ids = new List<string>(totals.Keys);
            ids.Sort((a, c) => totals[c].CompareTo(totals[a]));
            return ids;
        }

        /// 种子总数（仓库 + 背包）
        public int SeedCount()
        {
            if (Farm == null) return 0;
            int n = Warehouse != null ? Warehouse.Count(Farm.SeedItemId) : 0;
            n += Bag != null ? Bag.Count(Farm.SeedItemId) : 0;
            return n;
        }


        public GoalContext GoalCtx()
        {
            var ctx = new GoalContext { Bag = Bag, Warehouse = Warehouse, Base = Base, Day = Clock != null ? Clock.Day : 1 };

            // v0.63：第一图的主线要看"翻空几个点 / 存粮几天 / 几份水"
            ctx.SpotsEmptied = _spotsEmptied;
            ctx.FoodDays = Colony != null ? Colony.FoodDaysLeft(Base, Warehouse) : 0f;
            ctx.WaterCount = Warehouse != null ? Warehouse.Count("water") : 0;

            // v40：主线第二阶段要判"车造了没""矿区开了没"
            ctx.VehiclesOwned = Vehicles != null ? Vehicles.SaveOwned() : new List<string>();
            ctx.RegionsUnlocked = new List<string>();
            ctx.RegionsCleared = new List<string>();

            if (Regions != null && RegionCfg != null && RegionCfg.Regions != null)
            {
                var cleared = new List<string>();
                foreach (var kv in _slots) if (kv.Value != null && kv.Value.Cleared) cleared.Add(kv.Key);

                for (int i = 0; i < RegionCfg.Regions.Count; i++)
                {
                    var def = RegionCfg.Regions[i];
                    if (def == null) continue;
                    if (Regions.IsUnlocked(def, cleared)) ctx.RegionsUnlocked.Add(def.Id);
                    if (cleared.Contains(def.Id)) ctx.RegionsCleared.Add(def.Id);
                }
            }

            return ctx;
        }

        /// 换区域：必须白天、必须已解锁，切换后由 View 重建场地
        /// 给界面报价：去这片要多少运费、几天（不扣钱、不切区）
        public TravelQuote QuoteTravel(string regionId)
        {
            if (Travel == null || Regions == null) return null;
            RegionDef def = Regions.DefOf(regionId);
            if (def == null) return null;

            string fromId = CurrentRegion != null ? CurrentRegion.Id : "";
            string fromName = CurrentRegion != null ? CurrentRegion.Name : "";
            return Travel.Quote(fromId, def.Id, fromName, def.Name, Bag);
        }

        // v0.57：背包整理 + 就地丢东西
        /// 背包按"材料 → 半成品 → 种子 → 消耗品 → 工具 → 书 → 其他"排，同类别按名字
        public List<KeyValuePair<string, int>> SortedBagItems()
        {
            var list = new List<KeyValuePair<string, int>>(Bag.All);
            list.Sort((a, b2) =>
            {
                int ca = BagTidy.CatOrder(CategoryOf(a.Key)), cb = BagTidy.CatOrder(CategoryOf(b2.Key));
                if (ca != cb) return ca.CompareTo(cb);
                return string.CompareOrdinal(DisplayName(a.Key), DisplayName(b2.Key));
            });
            return list;
        }

        /// 就地丢东西：在脚边留一个包（按 E 能捡回来），不是直接销毁
        public bool DropFromBag(string itemId, int count, out string message)
        {
            message = "";
            if (Bag == null || string.IsNullOrEmpty(itemId)) { message = "没这件"; return false; }
            int have = Bag.Count(itemId);
            count = BagTidy.DropAmount(have, count);
            if (count <= 0) { message = "背包里没有"; return false; }

            float bx = PlayerXForDrop();
            float bz = PlayerZForDrop();

            // 脚边已经有一个今天丢的包就并进去，不然一趟下来满地是包
            DroppedBag target = null;
            for (int i = 0; i < Base.DroppedBags.Count; i++)
            {
                if (BagTidy.ShouldMerge(Base.DroppedBags[i], Clock.Day, bx, bz)) { target = Base.DroppedBags[i]; break; }
            }
            if (target == null)
            {
                target = new DroppedBag("bag_" + Clock.Day + "_" + (Base.DroppedBags.Count + 1), bx, bz, Clock.Day);
                Base.DroppedBags.Add(target);
            }

            if (!Bag.TryRemove(itemId, count)) { message = "拿不出来"; return false; }
            target.Items.Add(new KeyValuePair<string, int>(itemId, count));
            EventBus.Publish(new BaseChangedEvent());
            message = "丢了 " + count + " 个" + DisplayName(itemId) + "在脚边（按 E 捡回来）";
            return true;
        }


        public void ToggleFlashlight()
        {
            string msg;
            Flashlight.Toggle(Player, Bag, out msg);
            if (!string.IsNullOrEmpty(msg)) EventBus.Publish(new ToastEvent(msg));
        }

        public void SwapBattery()
        {
            string msg;
            Flashlight.SwapBattery(Player, Bag, out msg);
            if (!string.IsNullOrEmpty(msg)) EventBus.Publish(new ToastEvent(msg));
        }


        /// 当前手上最狠的武器（背包里没有能打的就返回 null）
        public ItemDef CurrentWeapon()
        {
            return Combat.BestWeapon(Bag, ItemCfg.Items);
        }

        /// 敌人被打死：结算掉落 + 说一句
        public void OnEnemyKilled(EnemyDef def)
        {
            if (def == null) return;

            string extra = "";
            string regionId = CurrentRegion != null ? CurrentRegion.Id : null;
            float chance = def.LootChance * Loot.ChanceMul(regionId, def.LootId);
            if (chance > 1f) chance = 1f;
            int lootN = Loot.CountMul(regionId, def.LootId, def.LootCount);
            if (!string.IsNullOrEmpty(def.LootId) && def.LootCount > 0 && UnityEngine.Random.value <= chance)
            {
                if (Bag.TryAdd(def.LootId, lootN))
                    extra = "，捡到" + DisplayName(def.LootId) + " x" + lootN;
                else
                    extra = "，但背不动掉落";
            }

            EventBus.Publish(new ToastEvent("打倒一只" + def.Name + extra));
        }

        CompanionContext BuildContext()
        {
            return new CompanionContext
            {
                Day = Clock.Day,
                IsNight = Clock.IsNight,
                PlayerHunger = Player.Hunger,
                PlayerThirst = Player.Thirst,
                BagNearlyFull = Bag.CurrentWeight >= Bag.MaxWeight * 0.85f
            };
        }

    }
}
