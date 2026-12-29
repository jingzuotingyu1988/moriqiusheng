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
    public partial class GameBootstrap
    {
        // v38：生死
        public IDeathSystem Death { get; private set; }


        // v39：外伤 / 感染 + 用东西（吃、喝、吃药、包扎）
        public IInjurySystem Injury { get; private set; }
        public IConsumeSystem Consume { get; private set; }

        public bool DeathPending { get; private set; }
        public bool Ended { get; private set; }             // v0.44：已经走了

        public int DeathCount { get; private set; }
        public string LastDeathSummary { get; private set; }

        public ISurvivalSystem Survival { get; private set; }
        public IFlashlightSystem Flashlight { get; private set; }

        void OnPlayerDied(PlayerDiedEvent e)
        {
            if (DeathPending) return;
            DeathPending = true;
            Clock.Paused = true;
            EventBus.Publish(new ToastEvent("你倒下了——选原地醒来，还是回据点"));
            Debug.LogWarning("[玩家] 死亡，等玩家选复活方式。累计死亡 " + (DeathCount + 1) + " 次。");
        }

        /// 回据点醒来：丢三分之二，还得多花一天
        public void RespawnAtBase()
        {
            DoRespawn(true);
        }

        /// 玩家被咬 / 摔了：加外伤。View 层打中玩家时调这个。
        public void HurtPlayer(float wound)
        {
            if (wound <= 0f || Player == null || Player.IsDead) return;
            float before = Player.Wound;
            Injury.Hurt(Player, wound);
            if (before < 60f && Player.Wound >= 60f)
                EventBus.Publish(new ToastEvent("伤得不轻，得包一下（背包里用绷带）"));

            // v0.59：一下挨得太重，骨头可能折——越重越容易
            if (InjuryRules.MayFracture(wound) && UnityEngine.Random.value < 0.35f)
            {
                float bone = Mathf.Clamp(wound * 1.2f, 20f, 70f);
                float f0 = Player.Fracture;
                Injury.HurtBone(Player, bone);
                if (Player.Fracture > f0)
                    EventBus.Publish(new ToastEvent("骨头断了！背不动东西，也走不快（要夹板：木料×2、布×1）"));
                RefreshBagCapacity();   // 负重上限当场就掉
            }
        }

        /// v0.59：上夹板（木料 2 + 布 1）。没断骨就别浪费料
        public string SplintPlayer()
        {
            if (Player == null) return "没人";
            if (!Injury.IsBoneBroken(Player)) return "骨头没事，不用夹";
            if (Warehouse.Count("wood") < 2 || Warehouse.Count("cloth") < 1)
                return "要木料×2、布×1 才能做夹板（仓库里不够）";
            Warehouse.TryRemove("wood", 2);
            Warehouse.TryRemove("cloth", 1);
            string msg = Injury.Splint(Player);
            RefreshBagCapacity();
            EventBus.Publish(new BaseChangedEvent());
            return msg;
        }

        public bool CanUseItem(string id)
        {
            return Consume != null && Consume.CanUse(id);
        }

        public void LoadGame(int saveSlot)
        {
            CurrentSaveSlot = saveSlot < 1 ? 1 : saveSlot;
            SaveData d = Save.Load(CurrentSaveSlot);
            DeathPending = false;
            Clock.Paused = false;
            DeathCount = d.DeathCount < 0 ? 0 : d.DeathCount;
            CompanionHp = d.CompanionHp;                      // v1.0.3：<0 = 老档，按满血补
            if (Companion != null && Companion.Combat != null) Companion.Combat.ResetHp(CompanionHp);
            Clock.Restore(d.Day, d.DayProgress);
            ApplyDayMinutes(d.DayLengthMinutes <= 0 ? DayLength.Default : d.DayLengthMinutes);   // v37

            // v38：新手引导进度
            if (Tutorial == null) Tutorial = new Game.Core.Tutorial.TutorialGuide();
            if (d.TutorialDone) Tutorial.Set((int)Game.Core.Tutorial.TutorialStep.Done, 0f);
            else Tutorial.Set(d.TutorialStep, d.TutorialWalked);
            Player.Restore(d.Hunger, d.Thirst, d.Warmth, d.Stamina, d.Health, d.Wound, d.Infection,
                           d.Fracture, d.Fever);   // v39 带伤读档 / v0.59 骨折发烧
            Player.RestoreFlashlight(d.FlashlightOn, d.FlashlightCharge < 0f ? 100f : d.FlashlightCharge);
            Bag.LoadFrom(d.Inventory);
            if (Wallet != null) Wallet.Clear(d.Cash < 0 ? (EconomyCfg != null ? EconomyCfg.StartMoney : 30) : d.Cash);
            if (Wallet != null) { Wallet.Debt = d.Debt < 0 ? 0 : d.Debt; Wallet.ArrearsDays = d.ArrearsDays < 0 ? 0 : d.ArrearsDays; }
            if (Market != null && d.MarketSoldKeys != null) Market.LoadFrom(d.MarketSoldKeys, d.MarketSoldCounts);
            if (Market != null) Market.LoadBoughtFrom(d.MarketBoughtKeys, d.MarketBoughtCounts);   // v0.54
            LoadLootLeftFrom(d.LootLeftKeys, d.LootLeftCounts, d.SpotsEmptied);                  // v0.63
            LoadInteriorFrom(d.InteriorSpotIds, d.InteriorBits);                                 // v0.65
            LoadRegions(d);
            RestoreGrowth();
            Books.LoadFrom(d.UnlockedBooks, d.FragmentBookIds, d.FragmentCounts);
            _doneContracts.Clear();
            if (d.DoneContracts != null)
                for (int i = 0; i < d.DoneContracts.Count; i++)
                    if (!string.IsNullOrEmpty(d.DoneContracts[i])) _doneContracts.Add(d.DoneContracts[i]);   // v1.0.6
            RestoreAiItems(d);
            BagLevel = d.BagLevel < 1 ? 1 : d.BagLevel;   // v31
            RestoreGoalIndex(d.GoalDoneIndex);   // v36：主线目标进度
            CartBuilt = d.CartBuilt;
            CartOut = d.CartOut;
            if (Vehicles != null) Vehicles.LoadOwned(d.VehiclesOwned);   // v33：造过哪些车
            if (VehicleService != null) VehicleService.LoadFrom(d.VehicleStates, d.ServiceJob);   // v34：耐久
            RefreshBagCapacity();
            // v0.45：路上进度（读档时如果正在路上，接着走）
            if (d.RoadActive && Road != null && Road.LegCount > 0)
            {
                RoadState = new RoadState
                {
                    Active = true,
                    Leg = d.RoadLeg < 0 ? 0 : d.RoadLeg,
                    LostMoney = d.RoadLostMoney,
                    LostMorale = d.RoadLostMorale,
                    DelayDays = d.RoadDelayDays
                };
                if (d.RoadPickedOptions != null) RoadState.PickedOptions.AddRange(d.RoadPickedOptions);
                if (d.RoadEvents != null) RoadState.EventIndices.AddRange(d.RoadEvents);
                RoadState.Trouble = d.RoadTrouble < 0 ? 0 : d.RoadTrouble;
                RoadState.Wear = d.RoadWear < 0 ? 0 : d.RoadWear;
                NotifiedEndgame = d.EndgameNotified;
                _endgameReadyNotified = d.EndgameNotified;
                if (RoadState.Leg >= Road.LegCount) RoadState.Active = false;
                else RoadOpen = true;
            }

            // v0.44：已撤离的老档，把结算结果捞回来（只给界面看，不影响继续玩）
            if (d.Ended)
            {
                Ended = true;
                Ending = new EndgameResult
                {
                    Day = d.EndingDay < 1 ? 1 : d.EndingDay,
                    Residents = d.EndingResidents,
                    Cash = d.EndingCash,
                    GoalsDone = d.EndingGoalsDone,
                    GoalsTotal = GoalsTotalCount(),
                    Grade = string.IsNullOrEmpty(d.EndingGrade) ? "C" : d.EndingGrade,
                    Text = "你已经带着人离开了这片区域。"
                };
            }
            TimerResetHint();
            EventBus.Publish(new BaseChangedEvent());
            EventBus.Publish(new RegionChangedEvent(CurrentRegion != null ? CurrentRegion.Id : ""));
            Debug.Log("[流程] 读档完成。");
        }


        /// 诊所建了没有
        public bool ClinicOpen()
        {
            return FindBuilding("clinic") != null;
        }

        /// v0.64：分诊建议——小伤自己弄，别把玩家拴在去诊所的路上
        public string ClinicAdvice()
        {
            if (Player == null) return "";
            return Game.Sim.Survival.ClinicTriage.Advice(Player.Wound, Player.Infection, Player.Fracture, Player.Fever);
        }

        /// 是不是"非去不可"那种（HUD 红字催）
        public bool ClinicUrgent()
        {
            if (Player == null) return false;
            return Game.Sim.Survival.ClinicTriage.Urgent(Player.Wound, Player.Infection, Player.Fracture, Player.Fever);
        }

        /// 这项处置能不能做（要诊所、要这个伤、钱够）
        public bool CanClinicTreat(string kind)
        {
            if (!ClinicOpen() || Player == null) return false;
            if (!ClinicRules.Needed(kind, Player.Wound, Player.Infection, Player.Fracture, Player.Fever)) return false;
            return Wallet != null && Wallet.Cash >= ClinicRules.FeeOf(kind);
        }

        /// 去诊所：扣钱、减伤、报一句。成不成都说清为什么
        public string ClinicTreat(string kind)
        {
            if (Player == null) return "没人";
            if (!ClinicOpen()) return "得先把诊所建起来（" + ClinicRules.FeeOf(kind) + " 元/次起，建好才行）";
            if (!ClinicRules.Needed(kind, Player.Wound, Player.Infection, Player.Fracture, Player.Fever))
                return "这伤不用" + ClinicRules.NameOf(kind) + "（别花这钱）";

            int fee = ClinicRules.FeeOf(kind);
            if (Wallet == null || Wallet.Cash < fee) return "钱不够：要 " + fee + " 元（含挂号 50）";

            Wallet.Cash -= fee;

            float w0 = Player.Wound, i0 = Player.Infection, f0 = Player.Fracture, v0 = Player.Fever;
            switch (kind)
            {
                case ClinicRules.KindDressing:
                    Player.SetWound(Mathf.Max(0f, Player.Wound - ClinicRules.DressingHeal));
                    Player.SetInfection(Mathf.Max(0f, Player.Infection - ClinicRules.DressingInfectionHeal));
                    break;
                case ClinicRules.KindAntibiotic:
                    Player.SetInfection(Mathf.Max(0f, Player.Infection - ClinicRules.AntibioticHeal));
                    Player.SetFever(Mathf.Max(0f, Player.Fever - ClinicRules.AntibioticFeverHeal));
                    break;
                case ClinicRules.KindBoneSet:
                    Player.SetFracture(Mathf.Max(0f, Player.Fracture - ClinicRules.BoneSetHeal));
                    break;
                case ClinicRules.KindWard:
                    Player.SetWound(Mathf.Max(0f, Player.Wound - ClinicRules.WardHealPerDay));
                    Player.SetInfection(Mathf.Max(0f, Player.Infection - ClinicRules.WardHealPerDay));
                    Player.SetFracture(Mathf.Max(0f, Player.Fracture - ClinicRules.WardHealPerDay));
                    Player.SetFever(Mathf.Max(0f, Player.Fever - ClinicRules.WardHealPerDay));
                    Player.Apply(0f, 0f, 0f, 100f);   // 住一天，体力回满
                    break;
            }

            RefreshBagCapacity();   // 骨折松动了，负重上限跟着变
            EventBus.Publish(new BaseChangedEvent());

            var sb = new System.Text.StringBuilder();
            sb.Append(ClinicRules.NameOf(kind)).Append("，花 ").Append(fee).Append(" 元：");
            if (w0 - Player.Wound > 0.01f) sb.Append("外伤 -").Append((w0 - Player.Wound).ToString("0")).Append(" ");
            if (i0 - Player.Infection > 0.01f) sb.Append("感染 -").Append((i0 - Player.Infection).ToString("0")).Append(" ");
            if (f0 - Player.Fracture > 0.01f) sb.Append("骨折 -").Append((f0 - Player.Fracture).ToString("0")).Append(" ");
            if (v0 - Player.Fever > 0.01f) sb.Append("发烧 -").Append((v0 - Player.Fever).ToString("0"));
            return sb.ToString().Trim();
        }


        /// 槽位摘要：null = 空槽。只读文件头，不动运行状态。
        public string SlotSummary(int saveSlot)
        {
            SaveData d = Save.Peek(saveSlot);
            if (d == null) return "空槽";
            return "第 " + d.Day + " 天　现金 " + d.Cash + " 元" + (d.DeathCount > 0 ? "　死过 " + d.DeathCount + " 次" : "");
        }

        /// 回据点睡到第二天早上 6 点。
        /// v36：时间是真的走过去——睡过去的那几个钟头照样饿、照样口渴、照样掉体温，
        /// 跨天结算（工资/灶台/围墙/采集队/修车）由 DayStartedEvent 统一触发，不再另走一条路。
        /// v0.76：附近有没有怪。由 EnemySpawner 在运行时接上；离线/没刷怪时为 null，按"没有"算。
        public System.Func<Vector3, float, bool> EnemyNear;

        /// v0.76：现在能不能睡 —— null 表示能睡，否则是不能睡的原因（人话）
        public string SleepBlockReason()
        {
            bool enemy = EnemyNear != null && EnemyNear(PlayerPosition, SleepRules.EnemyRadius);
            return SleepRules.Block(IsPlayerInBase(), HasBuilt("bed"), enemy);
        }

        /// v0.76：能不能睡（按钮置灰用）
        public bool CanSleep()
        {
            return SleepBlockReason() == null;
        }

        /// 睡到明早。v0.76 起要先过三道条件（回据点 / 有床 / 附近没怪），过了才睡。
        public bool Sleep()
        {
            string block = SleepBlockReason();
            if (block != null)
            {
                EventBus.Publish(new ToastEvent(block));
                return false;
            }
            return DoSleep();
        }

        /// <summary>v1.2.3 E3：房内睡觉——有家就能睡，但附近有东西还是不行</summary>
        public string SleepInHomeBlockReason()
        {
            if (Base == null || !Base.HomeSet) return "还没有家，先选楼占间房";
            bool enemy = EnemyNear != null && EnemyNear(PlayerPosition, SleepRules.EnemyRadius);
            if (enemy) return "附近还有东西，清干净再睡";
            return null;
        }

        public bool CanSleepInHome()
        {
            return SleepInHomeBlockReason() == null;
        }

        public bool SleepInHome()
        {
            string block = SleepInHomeBlockReason();
            if (block != null)
            {
                EventBus.Publish(new ToastEvent(block));
                return false;
            }
            return DoSleep();
        }

        /// <summary>睡觉本体：跨天 + 生存结算 + 回点体力，老睡法和房内睡法共用</summary>
        bool DoSleep()
        {
            int daysCrossed;
            float skipped = Clock.SkipTo(MorningProgress, out daysCrossed);
            SleptCount++;   // v0.80：睡成功就算一次

            // 睡觉期间的身体变化：按跳过的真实等效时长跑一次生存结算
            Survival.Tick(skipped * Clock.DayLengthSeconds, Player, Clock.IsNight);

            // 睡着的额外好处（不是白送：饥饿口渴已经在上面扣过了）
            // v1.2.3 E4：床档位提供恢复倍率（没修床 = ×1.0）
            float bedMul = HomeRepair != null && Base != null ? HomeRepair.BedRecoveryMultiplier(Base) : 1f;
            float homeTypeMul = HomeTypes != null && Base != null ? HomeTypes.SleepMultiplierOf(Base) : 1f;   // v1.2.5 G2
            bedMul *= homeTypeMul;
            Player.Apply(0f, 0f, 20f * bedMul, 40f * bedMul);

            if (daysCrossed <= 0) SettleEconomy(Clock.Day);   // 极少数情况：凌晨睡到 6 点没跨天
            EventBus.Publish(new ToastEvent("睡到第 " + Clock.Day + " 天 " +
                                            Clock.HourOfDay.ToString("0") + " 点" +
                                            (daysCrossed > 1 ? "（跨了 " + daysCrossed + " 天）" : "")));
            Debug.Log("[流程] 睡了一觉，第 " + Clock.Day + " 天，" + skipped.ToString("0.00") + " 个一天过去了。");
            return true;
        }

        /// v0.76：原地等 N 小时（不睡，不回血，时间照样走、照样饿）。跨天由时钟自己处理。
        public void WaitHours(int hours)
        {
            if (hours <= 0)
            {
                EventBus.Publish(new ToastEvent("等 0 小时？直接看表就行"));
                return;
            }

            int daysCrossed;
            float skipped = Clock.SkipTo(Clock.DayProgress + hours / 24f, out daysCrossed);
            Survival.Tick(skipped * Clock.DayLengthSeconds, Player, Clock.IsNight);

            EventBus.Publish(new ToastEvent("等了 " + hours + " 小时（第 " + Clock.Day + " 天 " +
                                            Clock.HourOfDay.ToString("0") + " 点" +
                                            (daysCrossed > 0 ? "，跨天了" : "") + "）"));
            Debug.Log("[流程] 等了 " + hours + " 小时，" + skipped.ToString("0.000") + " 个一天过去了。");
        }

        /// 等到天黑（日落后那一段）。不睡觉，所以没有额外回血回体力，只有时间过去。
        public void WaitUntilNight()
        {
            if (Clock.IsNight)
            {
                EventBus.Publish(new ToastEvent("天已经黑了"));
                return;
            }

            int daysCrossed;
            float skipped = Clock.SkipTo(Clock.NightStart + 0.01f, out daysCrossed);
            Survival.Tick(skipped * Clock.DayLengthSeconds, Player, Clock.IsNight);

            EventBus.Publish(new ToastEvent("等到天黑（第 " + Clock.Day + " 天 " +
                                            Clock.HourOfDay.ToString("0") + " 点）"));
            Debug.Log("[流程] 等到天黑，" + skipped.ToString("0.00") + " 个一天过去了。");
        }

    }
}
