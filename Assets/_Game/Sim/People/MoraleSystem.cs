// ============================================================
// 【域】Sim/People   【锁】L1 未锁定（v29 新建）
// 职责：人心。断粮断水扣人心，人心低就怠工，低到谷底有人走。
// 对外接口：IMoraleSystem
// 规矩：纯 C#（不许 using UnityEngine）；数字全部来自 morale.json；
//       只改居民的人心和人心的效率乘子，不改钱、不改库存。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.People
{
    /// 一天的人心账，给界面翻成人话
    public class MoraleDayResult
    {
        public bool NoFood;            // 今天仓库里没粮
        public bool NoWater;           // 今天仓库里没水
        public int StartCount;         // 结算前有几个人
        public float AvgBefore;        // 结算前平均人心
        public float AvgAfter;         // 结算后平均人心
        public int LowCount;           // 人心低于“明显怠工”线的人
        public int LeftCount;          // 今天走掉几个
        public string LeftNames;       // 走了谁

        public bool Any
        {
            get { return NoFood || NoWater || LowCount > 0 || LeftCount > 0; }
        }
    }

    public interface IMoraleSystem
    {
        MoraleConfig Cfg { get; }
        float Start { get; }
        /// 人心 → 产出乘子（0 人心也不会完全不动，有下限）
        float PowerOf(float morale);
        /// 新招的人：给一个起点人心
        void Init(Resident r);
        /// 一天：判断断粮断水 → 扣/回人心 → 写效率乘子 → 人心见底的人可能走
        /// v1.0.7：市长带来的每天额外人心（0 = 没市长）
        float MayorBonus { get; set; }

        MoraleDayResult Day(BaseState baseState, Inventory store, Random rng);
    }

    public class MoraleSystem : IMoraleSystem
    {
        readonly MoraleConfig _cfg;
        readonly List<string> _foodIds = new List<string>();

        public MoraleSystem(MoraleConfig cfg, ColonyConfig colonyCfg)
        {
            _cfg = cfg ?? new MoraleConfig();
            if (colonyCfg != null && colonyCfg.FoodIds != null)
                for (int i = 0; i < colonyCfg.FoodIds.Count; i++) _foodIds.Add(colonyCfg.FoodIds[i]);
            if (_foodIds.Count == 0) _foodIds.Add("canned_food");
        }

        public MoraleConfig Cfg { get { return _cfg; } }

        /// v1.0.7：市长加成，由 GameBootstrap 每天结算前写入
        public float MayorBonus { get; set; }

        public float Start
        {
            get { return _cfg.Start > 0f ? _cfg.Start : 70f; }
        }

        float Max { get { return _cfg.Max > 0f ? _cfg.Max : 100f; } }

        public float PowerOf(float morale)
        {
            float m = morale < 0f ? 0f : (morale > Max ? Max : morale);
            float floor = _cfg.MinEfficiency <= 0f ? 0.55f : _cfg.MinEfficiency;
            return floor + (1f - floor) * (m / Max);
        }

        public void Init(Resident r)
        {
            if (r == null) return;
            r.Morale = Start;
            r.MoralePower = PowerOf(r.Morale);
        }

        int FoodTotal(Inventory store)
        {
            int total = 0;
            for (int i = 0; i < _foodIds.Count; i++) total += store.Count(_foodIds[i]);
            return total;
        }

        public MoraleDayResult Day(BaseState baseState, Inventory store, Random rng)
        {
            var r = new MoraleDayResult();
            if (baseState == null || store == null || baseState.Residents.Count == 0) return r;
            if (rng == null) rng = new Random();

            r.StartCount = baseState.Residents.Count;
            r.NoFood = FoodTotal(store) <= 0;
            r.NoWater = store.Count(_cfg.WaterItemId) <= 0;

            float before = 0f;
            for (int i = 0; i < baseState.Residents.Count; i++) before += baseState.Residents[i].Morale;
            r.AvgBefore = before / baseState.Residents.Count;

            float delta = 0f;
            if (r.NoFood) delta += _cfg.NoFoodPerDay;
            if (r.NoWater) delta += _cfg.NoWaterPerDay;
            if (!r.NoFood && !r.NoWater) delta += _cfg.GoodDayPerDay;
            delta += MayorBonus;   // v1.0.7：有市长压着，人心多回一点

            for (int i = 0; i < baseState.Residents.Count; i++)
            {
                var p = baseState.Residents[i];
                if (p.Morale < 0f) p.Morale = Start;   // 老档没记过人心（-1）：按起点补上，别一上来就崩
                p.Morale += delta;
                if (p.Morale < 0f) p.Morale = 0f;
                if (p.Morale > Max) p.Morale = Max;
                p.MoralePower = PowerOf(p.Morale);
            }

            float after = 0f;
            int low = 0;
            for (int i = 0; i < baseState.Residents.Count; i++)
            {
                after += baseState.Residents[i].Morale;
                if (baseState.Residents[i].Morale < _cfg.LowThreshold) low++;
            }
            r.AvgAfter = after / baseState.Residents.Count;
            r.LowCount = low;

            // 人心见底的人，可能今天就走
            string names = "";
            for (int i = baseState.Residents.Count - 1; i >= 0; i--)
            {
                var p = baseState.Residents[i];
                if (p.Morale > _cfg.BreakThreshold) continue;
                if (rng.NextDouble() > _cfg.LeaveChance) continue;

                names = names.Length == 0 ? p.Name : names + "、" + p.Name;
                baseState.Residents.RemoveAt(i);
                r.LeftCount++;
            }
            r.LeftNames = names;
            return r;
        }
    }
}
