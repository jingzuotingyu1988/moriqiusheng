// ============================================================
// 【域】Sim/Plan   【锁】L1 未锁定
// 职责：撤离路上的四段。每段出一个事（检查站、路障、油、人），玩家二选一：
//       花钱花料买平安，或者硬闯赌一把。赌输了折返回据点，人和车还在，东西没了。
// 对外接口：RoadSystem / RoadState / RoadEventView
// 规矩：纯 C#（不许 using UnityEngine）；事件与代价全来自 road.json。
// 说明：没有这一段，撤离就是"点一下按钮看结算"，毫无张力。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Plan
{
    [Serializable]
    public class RoadOptionDef
    {
        public string Label;              // "给 800 过卡子"
        public int Money;                 // 要多少现金
        public string ItemId = "";        // 要什么料（空 = 不要）
        public int ItemCount;
        public float FailChance;          // 硬闯的失败率（0 = 有代价就稳过）
        public string FailText = "";      // 失败时那句话
        public string PenaltyItemId = ""; // 失败罚什么（从车上丢）
        public int PenaltyCount;
        public int PenaltyMorale;         // 失败扣多少人心（全队）
        public int PenaltyDays;           // 失败多耗几天
        public string GainItemId = "";    // 这段能捞到的补给（加油站抽油）
        public int GainCount;
        // v0.47：硬闯成功也不是白赢——惹了人、磕了车，后面越来越难
        public int HeatOnPass;            // 过了这段记多少"麻烦"（+3% 失败率/点）
        public int WearOnPass;            // 过了这段车损多少（+4% 失败率/点，攒到 4 点结算降一档）
    }

    [Serializable]
    public class RoadLegDef
    {
        public string Id = "";            // 事件 id（存档用，别改）
        public string Title;              // "出城的卡子"
        public string Text;               // 发生什么
        public float Km = 125f;

        // v0.46：出现条件。没填 = 不限；填了就得落在这个区间里才抽得到
        public int MinFuel = -1;          // 油至少几份（-1 = 不限）
        public int MaxFuel = -1;          // 油最多几份
        public float MinMorale = -1f;     // 人心至少多少
        public float MaxMorale = -1f;     // 人心最多多少

        public List<RoadOptionDef> Options = new List<RoadOptionDef>();
    }

    /// 一段路：不是固定一个事件，是抽一个（v0.46）
    [Serializable]
    public class RoadLegPool
    {
        public string Title;              // "出城"
        public float Km = 125f;
        public List<RoadLegDef> Events = new List<RoadLegDef>();
    }

    [Serializable]
    public class RoadConfig
    {
        public string StartText = "";
        public string ArriveText = "";
        public List<RoadLegPool> Legs = new List<RoadLegPool>();
    }

    /// 抽事件时的现场：油多少、人心多少（有些事只在油少/人心低时冒出来）
    public class RoadDrawContext
    {
        public int Fuel;
        public float AvgMorale = 60f;
    }

    /// 路上走到哪了（存档要存这个）
    public class RoadState
    {
        public bool Active;                 // 正在路上
        public int Leg;                     // 已完成几段
        public bool LastFailed;             // 上一段是不是输了（要折返）
        public string LastText = "";        // 上一段的结果描述
        public int LostMoney;               // 路上一共花了多少钱
        public float LostMorale;            // 路上掉了多少人心
        public int DelayDays;               // 路上多耗几天
        public List<int> PickedOptions = new List<int>();   // 每段选了哪个（0/1）
        public List<int> EventIndices = new List<int>();    // v0.46：每段抽中的事件在池里的下标
        public int Trouble;                                  // v0.47：惹出来的麻烦（硬闯过关攒的）
        public int Wear;                                     // v0.47：车况损耗（硬闯过关、撞路障）
    }

    /// 一段选完的结果，给界面用
    public class RoadStepResult
    {
        public bool Ok;            // 这段过了没有
        public bool Arrived;       // 是不是走完全程了
        public bool TurnedBack;    // 输了，折返
        public string Text = "";
        public string Title = "";
    }

    public class RoadSystem
    {
        readonly RoadConfig _cfg;

        public RoadSystem(RoadConfig cfg)
        {
            _cfg = cfg ?? new RoadConfig();
        }

        public RoadConfig Cfg { get { return _cfg; } }
        public int LegCount { get { return _cfg.Legs.Count; } }
        public string StartText { get { return _cfg.StartText; } }
        public string ArriveText { get { return _cfg.ArriveText; } }

        public RoadLegPool LegOf(int index)
        {
            if (index < 0 || index >= _cfg.Legs.Count) return null;
            return _cfg.Legs[index];
        }

        /// 这一段抽到的是哪个事件（没抽过就当 0 号，兼容老档和测试）
        public RoadLegDef EventOf(RoadState st, int leg)
        {
            var pool = LegOf(leg);
            if (pool == null || pool.Events == null || pool.Events.Count == 0) return null;
            int idx = 0;
            if (st != null && st.EventIndices != null && leg >= 0 && leg < st.EventIndices.Count)
                idx = st.EventIndices[leg];
            if (idx < 0 || idx >= pool.Events.Count) idx = 0;
            return pool.Events[idx];
        }

        bool Fits(RoadLegDef e, RoadDrawContext ctx)
        {
            if (e == null || ctx == null) return e != null;
            if (e.MinFuel >= 0 && ctx.Fuel < e.MinFuel) return false;
            if (e.MaxFuel >= 0 && ctx.Fuel > e.MaxFuel) return false;
            if (e.MinMorale >= 0f && ctx.AvgMorale < e.MinMorale) return false;
            if (e.MaxMorale >= 0f && ctx.AvgMorale > e.MaxMorale) return false;
            return true;
        }

        /// 出门时把四段的事一次抽定：条件不合的事件不参与，抽出来的存进 RoadState
        public List<int> Plan(RoadDrawContext ctx, Random rng)
        {
            var picks = new List<int>();
            for (int i = 0; i < _cfg.Legs.Count; i++)
            {
                var pool = _cfg.Legs[i];
                var candidates = new List<int>();
                if (pool != null && pool.Events != null)
                    for (int k = 0; k < pool.Events.Count; k++)
                        if (Fits(pool.Events[k], ctx)) candidates.Add(k);

                int pick = 0;
                if (candidates.Count > 0)
                    pick = candidates[rng != null ? rng.Next(candidates.Count) : 0];
                else if (pool != null && pool.Events != null && pool.Events.Count > 0)
                    pick = 0;   // 全不合条件（不该发生）就退回第一个，别让路断掉
                picks.Add(pick);
            }
            return picks;
        }

        /// 这一段现在能不能选这个选项（钱 / 料够不够）
        public bool CanAfford(RoadOptionDef opt, Wallet wallet, Inventory store)
        {
            if (opt == null) return false;
            if (opt.Money > 0 && (wallet == null || wallet.Cash < opt.Money)) return false;
            if (!string.IsNullOrEmpty(opt.ItemId) && opt.ItemCount > 0)
            {
                if (store == null || store.Count(opt.ItemId) < opt.ItemCount) return false;
            }
            return true;
        }

        /// 这段这条路现在到底多险 = 原始概率 + 之前硬闯留下的麻烦和车损
        public float EffectiveFailChance(RoadOptionDef opt, RoadState st)
        {
            if (opt == null || opt.FailChance <= 0f) return 0f;
            float extra = 0f;
            if (st != null) extra = st.Trouble * 0.03f + st.Wear * 0.04f;
            float c = opt.FailChance + extra;
            return c > 0.95f ? 0.95f : c;
        }

        /// 走一段。返回这段的结果；走完最后一段 Arrived = true。
        public RoadStepResult Step(RoadState st, int optionIndex, Wallet wallet, Inventory store,
                                   List<Resident> residents, Random rng)
        {
            var res = new RoadStepResult();
            if (st == null || !st.Active) { res.Text = "没在路上"; return res; }

            var leg = EventOf(st, st.Leg);
            if (leg == null) { res.Arrived = true; return res; }
            if (leg.Options == null || optionIndex < 0 || optionIndex >= leg.Options.Count)
            { res.Text = "没有这个选项"; return res; }

            var opt = leg.Options[optionIndex];
            res.Title = leg.Title;

            // 先付代价（钱和料都要真扣）
            int paidMoney = 0;
            if (opt.Money > 0 && wallet != null && wallet.Cash >= opt.Money)
            {
                wallet.Cash -= opt.Money;
                paidMoney = opt.Money;
            }
            int paidItems = 0;
            if (!string.IsNullOrEmpty(opt.ItemId) && opt.ItemCount > 0 && store != null && store.Count(opt.ItemId) >= opt.ItemCount)
            {
                if (store.TryRemove(opt.ItemId, opt.ItemCount)) paidItems = opt.ItemCount;
            }
            if (paidMoney > 0) st.LostMoney += paidMoney;

            // 捞到的补给（比如加油站抽油）：必须先扣成本再算收获
            int gained = 0;
            if (!string.IsNullOrEmpty(opt.GainItemId) && opt.GainCount > 0 && store != null)
                if (store.TryAdd(opt.GainItemId, opt.GainCount)) gained = opt.GainCount;

            // 掷骰：FailChance 只对"硬闯"这类有风险的选择生效
            bool failed = false;
            float chance = EffectiveFailChance(opt, st);
            if (chance > 0f)
            {
                double roll = rng != null ? rng.NextDouble() : 0.0;
                if (roll < chance) failed = true;
            }

            if (failed)
            {
                st.LastFailed = true;
                st.Active = false;       // 折返，路上中断
                st.DelayDays += opt.PenaltyDays < 0 ? 0 : opt.PenaltyDays;

                int lostItem = 0;
                if (!string.IsNullOrEmpty(opt.PenaltyItemId) && opt.PenaltyCount > 0 && store != null)
                {
                    int have = store.Count(opt.PenaltyItemId);
                    int take = have < opt.PenaltyCount ? have : opt.PenaltyCount;
                    if (take > 0 && store.TryRemove(opt.PenaltyItemId, take)) lostItem = take;
                }

                float moraleHit = opt.PenaltyMorale <= 0 ? 0f : opt.PenaltyMorale;
                if (moraleHit > 0f && residents != null)
                {
                    for (int i = 0; i < residents.Count; i++)
                    {
                        var r = residents[i];
                        if (r == null) continue;
                        r.Morale = r.Morale < 0f ? 50f - moraleHit : r.Morale - moraleHit;
                        if (r.Morale < 0f) r.Morale = 0f;
                    }
                }
                st.LostMorale += moraleHit;

                res.Ok = false;
                res.TurnedBack = true;
                res.Text = string.IsNullOrEmpty(opt.FailText)
                    ? "路上出了岔子，只能掉头。"
                    : opt.FailText;
                if (lostItem > 0) res.Text += "（车上丢了 " + lostItem + " 件货）";
                if (moraleHit > 0f) res.Text += "（人心 -" + moraleHit.ToString("0") + "）";
                if (opt.PenaltyDays > 0) res.Text += "（耽误 " + opt.PenaltyDays + " 天）";
                st.LastText = res.Text;
                return res;
            }

            // 过了这一段：硬闯留下的后患要记账（v0.47）
            st.Trouble += opt.HeatOnPass < 0 ? 0 : opt.HeatOnPass;
            st.Wear += opt.WearOnPass < 0 ? 0 : opt.WearOnPass;

            st.Leg++;
            st.PickedOptions.Add(optionIndex);
            st.LastFailed = false;
            res.Ok = true;
            res.Text = "第 " + st.Leg + " 段过了：" + leg.Title + "。";
            if (paidMoney > 0) res.Text += "花了 " + paidMoney + " 元。";
            if (paidItems > 0) res.Text += "用了 " + paidItems + " 件" + opt.ItemId + "。";
            if (gained > 0) res.Text += "船上多装了 " + gained + " 件" + opt.GainItemId + "。";
            if (opt.HeatOnPass > 0 || opt.WearOnPass > 0)
                res.Text += "（硬闯的账记着：麻烦 +" + opt.HeatOnPass + "、车损 +" + opt.WearOnPass + "）";
            st.LastText = res.Text;

            if (st.Leg >= LegCount)
            {
                st.Active = false;
                res.Arrived = true;
                res.Text = ArriveText;
            }
            return res;
        }
    }
}
