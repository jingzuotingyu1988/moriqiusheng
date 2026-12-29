// ============================================================
// 【域】Sim/People   【锁】L1 未锁定
// 职责：人物成长。干活攒经验 → 升级 → 给技能点 → 学技能；收编时抽天赋。
// 对外接口：IGrowthSystem
// 规矩：纯 C#（不许 using UnityEngine）；数值全在 growth.json；
//       算好的乘数写回 Resident 自己身上（PowerFactor / IncomeFactor / WageFactor），
//       这样产出域、经济域只读数据，不用互相调用。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.People
{
    /// 一天的经验结算结果
    public struct GrowthDayResult
    {
        public int LevelUps;      // 今天有几个人升级
        public string LevelUpNames;
    }

    public interface IGrowthSystem
    {
        TraitDef TraitOf(string id);
        TraitDef SkillOf(string id);
        List<TraitDef> AllSkills { get; }
        int ExpNeed(int level);
        int MaxLevel { get; }
        int MaxLearnedSkills { get; }
        /// 收编时抽一个天赋（随机）
        string RollTrait();
        /// 学技能（要技能点、不能重复、不能超上限）
        bool Learn(Resident r, string skillId, out string msg);
        /// 重新算这名居民的三个乘数
        void Recalc(Resident r);
        /// 每天给全员加经验，返回升级情况
        GrowthDayResult DailyExp(BaseState baseState);
        /// 新建居民时统一初始化（抽天赋 + 算乘数）
        void InitNew(Resident r);
    }

    public class GrowthSystem : IGrowthSystem
    {
        readonly GrowthConfig _cfg;
        readonly Random _rng = new Random();

        public GrowthSystem(GrowthConfig cfg)
        {
            _cfg = cfg ?? new GrowthConfig();
        }

        public int MaxLevel { get { return _cfg.MaxLevel < 1 ? 1 : _cfg.MaxLevel; } }
        public int MaxLearnedSkills { get { return _cfg.MaxLearnedSkills; } }
        public List<TraitDef> AllSkills { get { return _cfg.Skills; } }

        public TraitDef TraitOf(string id)
        {
            if (string.IsNullOrEmpty(id) || _cfg.Traits == null) return null;
            for (int i = 0; i < _cfg.Traits.Count; i++)
                if (_cfg.Traits[i] != null && _cfg.Traits[i].Id == id) return _cfg.Traits[i];
            return null;
        }

        public TraitDef SkillOf(string id)
        {
            if (string.IsNullOrEmpty(id) || _cfg.Skills == null) return null;
            for (int i = 0; i < _cfg.Skills.Count; i++)
                if (_cfg.Skills[i] != null && _cfg.Skills[i].Id == id) return _cfg.Skills[i];
            return null;
        }

        /// 从 level 升到 level+1 要多少经验
        public int ExpNeed(int level)
        {
            int lv = level < 1 ? 1 : level;
            int need = _cfg.ExpBase + _cfg.ExpStep * (lv - 1);
            return need < 1 ? 1 : need;
        }

        public string RollTrait()
        {
            if (_cfg.Traits == null || _cfg.Traits.Count == 0) return "";
            return _cfg.Traits[_rng.Next(_cfg.Traits.Count)].Id;
        }

        public void InitNew(Resident r)
        {
            if (r == null) return;
            if (string.IsNullOrEmpty(r.Trait)) r.Trait = RollTrait();
            if (r.Level < 1) r.Level = 1;
            Recalc(r);
        }

        public void Recalc(Resident r)
        {
            if (r == null) return;

            float levelBonus = 1f + _cfg.LevelOutputBonus * (r.Level < 1 ? 0 : r.Level - 1);

            var traitDef = TraitOf(r.Trait);
            float tOut = traitDef != null ? traitDef.Output : 1f;
            float tInc = traitDef != null ? traitDef.Income : 1f;
            float tWage = traitDef != null ? traitDef.Wage : 1f;

            float sOut = 1f, sInc = 1f, sWage = 1f;
            for (int i = 0; i < r.Learned.Count; i++)
            {
                var sk = SkillOf(r.Learned[i]);
                if (sk == null) continue;
                sOut *= sk.Output;
                sInc *= sk.Income;
                sWage *= sk.Wage;
            }

            r.PowerFactor = levelBonus * tOut * sOut;
            r.IncomeFactor = tInc * sInc;
            r.WageFactor = tWage * sWage;
        }

        public bool Learn(Resident r, string skillId, out string msg)
        {
            msg = "";
            if (r == null) { msg = "没有人"; return false; }

            var sk = SkillOf(skillId);
            if (sk == null) { msg = "没有这个技能"; return false; }

            if (r.Learned.Contains(skillId)) { msg = r.Name + " 已经学过" + sk.Name; return false; }
            if (r.Learned.Count >= MaxLearnedSkills) { msg = r.Name + " 学满了（最多 " + MaxLearnedSkills + " 项）"; return false; }
            if (r.SkillPoints <= 0) { msg = r.Name + " 没有技能点，先干活升级"; return false; }

            r.SkillPoints--;
            r.Learned.Add(skillId);
            Recalc(r);
            msg = r.Name + " 学会「" + sk.Name + "」：" + sk.Desc;
            return true;
        }

        public GrowthDayResult DailyExp(BaseState baseState)
        {
            var result = new GrowthDayResult();
            if (baseState == null) return result;

            var names = new System.Text.StringBuilder();

            for (int i = 0; i < baseState.Residents.Count; i++)
            {
                var r = baseState.Residents[i];
                if (r == null) continue;

                bool idle = string.IsNullOrEmpty(r.Job) || r.Job == "idle";
                int gain = idle ? _cfg.IdleExp : _cfg.WorkExp;

                var traitDef = TraitOf(r.Trait);
                if (traitDef != null && traitDef.ExpBonus > 0f)
                    gain = (int)Math.Round(gain * (1f + traitDef.ExpBonus), MidpointRounding.AwayFromZero);

                for (int k = 0; k < r.Learned.Count; k++)
                {
                    var sk = SkillOf(r.Learned[k]);
                    if (sk != null && sk.ExpBonus > 0f)
                        gain = (int)Math.Round(gain * (1f + sk.ExpBonus), MidpointRounding.AwayFromZero);
                }

                if (gain < 1) gain = 1;
                r.Exp += gain;

                // 攒够就升，一级一级升（可能一天连升两级）
                while (r.Level < MaxLevel && r.Exp >= ExpNeed(r.Level))
                {
                    r.Exp -= ExpNeed(r.Level);
                    r.Level++;
                    r.SkillPoints++;
                    result.LevelUps++;
                    if (names.Length > 0) names.Append("、");
                    names.Append(r.Name + " Lv" + r.Level);
                }

                if (r.Level >= MaxLevel) r.Exp = 0;   // 满级不再攒
                Recalc(r);
            }

            result.LevelUpNames = names.ToString();
            return result;
        }
    }
}
