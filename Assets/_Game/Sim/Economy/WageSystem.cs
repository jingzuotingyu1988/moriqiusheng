// ============================================================
// 【域】Sim/Economy   【锁】L1 未锁定
// 职责：工资。每天按人头发钱，发不出就欠账；欠久了怠工、走人、闹事。
// 对外接口：IWageSystem
// 规矩：纯 C#（不许 using UnityEngine）；数值全部来自 economy.json + jobs.json；
//       只改 Data（Wallet / Resident）并把结果抛给调用方，不自己去拆房子。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Economy
{
    /// 一天的工资结算结果，交给总装去提示、去拆建筑
    public struct WageDayResult
    {
        public int Income;            // 上班岗位带回来的营业额
        public int Wage;              // 今天该发多少
        public int Paid;              // 实际发出去多少（含补旧账）
        public int NewDebt;           // 结算后还欠多少
        public int ArrearsDays;       // 连续欠薪天数
        public int LeftCount;         // 今天走了几个人
        public bool Riot;             // 今天闹事了
        public string LeftNames;      // 走了谁，给提示用
    }

    public interface IWageSystem
    {
        int WageOf(Resident r);
        int IncomeOf(Resident r);
        int TotalWage(BaseState baseState);
        int TotalIncome(BaseState baseState);
        /// 每天结算一次：发钱、欠账、怠工、走人、闹事
        WageDayResult Settle(BaseState baseState, Wallet wallet);
        /// 主动补欠薪（钱够才成功）
        bool PayArrears(Wallet wallet);
        float TierFactor(int tier);
        /// 工龄加成（0 = 刚来，最多到 SeniorityMaxBonus）
        float SeniorityBonus(Resident r);
    }

    public class WageSystem : IWageSystem
    {
        readonly EconomyConfig _cfg;
        readonly List<ResidentJobDef> _jobs = new List<ResidentJobDef>();

        public WageSystem(EconomyConfig cfg, ColonyConfig jobCfg)
        {
            _cfg = cfg ?? new EconomyConfig();
            if (jobCfg != null && jobCfg.Jobs != null) _jobs.AddRange(jobCfg.Jobs);
        }

        ResidentJobDef JobDef(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _jobs.Count; i++)
                if (_jobs[i].Id == id) return _jobs[i];
            return null;
        }

        public float TierFactor(int tier)
        {
            int t = tier < 1 ? 1 : tier;
            return 1f + _cfg.TierBonusStep * (t - 1);
        }

        /// 工龄加成：每干满 N 天涨一次，封顶
        public float SeniorityBonus(Resident r)
        {
            if (r == null) return 0f;
            int per = _cfg.SeniorityDaysPerRaise;
            if (per <= 0) return 0f;

            int raises = (r.DaysWorked < 0 ? 0 : r.DaysWorked) / per;
            float bonus = raises * _cfg.SeniorityRaiseRate;
            float cap = _cfg.SeniorityMaxBonus;
            if (cap > 0f && bonus > cap) bonus = cap;
            return bonus;
        }

        /// 这名居民每天要发多少钱
        public int WageOf(Resident r)
        {
            if (r == null) return 0;
            var def = JobDef(r.Job);
            int baseWage = def != null ? def.Wage : 0;

            // 待业的人只吃饭不涨工资：老员工待遇是给真干活的人的
            if (def != null && def.Id == "idle") return _cfg.IdleAllowance;

            // 怠工也照发工资——发不出来才是问题的根源，不是怠工的理由
            float wageCut = r.WageFactor <= 0f ? 1f : r.WageFactor;   // v12：天赋 / 技能要价
            float f = TierFactor(r.Tier) * (1f + SeniorityBonus(r)) * wageCut;
            int n = (int)Math.Round(baseWage * f, MidpointRounding.AwayFromZero);
            return n < 0 ? 0 : n;
        }

        /// 这名居民每天能带回多少营业额（只有上班岗位有）
        public int IncomeOf(Resident r)
        {
            if (r == null) return 0;
            var def = JobDef(r.Job);
            if (def == null || def.IncomePerDay <= 0) return 0;

            float power = r.IncomeFactor <= 0f ? 1f : r.IncomeFactor;   // v12：天赋 / 技能
            int n = (int)Math.Round(def.IncomePerDay * TierFactor(r.Tier) * power, MidpointRounding.AwayFromZero);
            return n < 0 ? 0 : n;
        }

        public int TotalWage(BaseState baseState)
        {
            if (baseState == null) return 0;
            int sum = 0;
            for (int i = 0; i < baseState.Residents.Count; i++) sum += WageOf(baseState.Residents[i]);
            return sum;
        }

        public int TotalIncome(BaseState baseState)
        {
            if (baseState == null) return 0;
            int sum = 0;
            for (int i = 0; i < baseState.Residents.Count; i++) sum += IncomeOf(baseState.Residents[i]);
            return sum;
        }

        public WageDayResult Settle(BaseState baseState, Wallet wallet)
        {
            var result = new WageDayResult();
            if (baseState == null || wallet == null) return result;

            // 先长工龄（干满这一天），再算账：工资按新的工龄发
            for (int i = 0; i < baseState.Residents.Count; i++)
            {
                var one = baseState.Residents[i];
                var jd = JobDef(one.Job);
                if (jd == null || jd.Id == "idle") continue;   // 待业不算工龄
                one.DaysWorked = one.DaysWorked + 1;
            }

            int wage = TotalWage(baseState);
            int income = TotalIncome(baseState);

            wallet.Cash += income;
            result.Income = income;
            result.Wage = wage;

            int paid = 0;
            if (wage <= 0)
            {
                // 没人就不用发，欠账照样能还
            }
            else if (wallet.Cash >= wage)
            {
                wallet.Cash -= wage;
                paid = wage;
            }
            else
            {
                paid = wallet.Cash;
                wallet.Cash = 0;
                wallet.Debt += wage - paid;
            }

            // 有钱先补旧账
            if (wallet.Debt > 0 && wallet.Cash >= wallet.Debt)
            {
                wallet.Cash -= wallet.Debt;
                paid += wallet.Debt;
                wallet.Debt = 0;
            }

            wallet.ArrearsDays = wallet.Debt > 0 ? wallet.ArrearsDays + 1 : 0;

            result.Paid = paid;
            result.NewDebt = wallet.Debt;
            result.ArrearsDays = wallet.ArrearsDays;

            // 欠太久：怠工
            float factor = wallet.ArrearsDays > _cfg.ArrearsSlackDays ? _cfg.SlackOutputFactor : 1f;
            for (int i = 0; i < baseState.Residents.Count; i++) baseState.Residents[i].Efficiency = factor;

            // 欠更久：走人（优先走待业和技能最低的）
            if (wallet.ArrearsDays > _cfg.ArrearsLeaveDays && baseState.Residents.Count > 0)
            {
                int pick = -1;
                float worst = 999f;
                for (int i = 0; i < baseState.Residents.Count; i++)
                {
                    var r = baseState.Residents[i];
                    bool idle = JobDef(r.Job) == null || r.Job == "idle";
                    float score = (idle ? 0f : 10f) + r.Skill;   // 越小越先走
                    if (score < worst) { worst = score; pick = i; }
                }
                if (pick >= 0)
                {
                    string name = baseState.Residents[pick].Name;
                    baseState.Residents.RemoveAt(pick);
                    result.LeftCount = 1;
                    result.LeftNames = name;
                }
            }

            // 再不还：闹事（由总装去拆一座建筑）
            result.Riot = wallet.ArrearsDays > _cfg.ArrearsRiotDays;
            return result;
        }

        public bool PayArrears(Wallet wallet)
        {
            if (wallet == null || wallet.Debt <= 0) return false;
            if (wallet.Cash < wallet.Debt) return false;

            wallet.Cash -= wallet.Debt;
            wallet.Debt = 0;
            wallet.ArrearsDays = 0;
            return true;
        }
    }
}
