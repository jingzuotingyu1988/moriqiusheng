// ============================================================
// 【域】Sim/People   【锁】新建区，未锁定（v1.0.5 安抚三档）
// 职责：给累坏的人三条路——放假、加餐、加薪。三件事都要花钱花粮，不能白给。
// 规矩：纯 C#（不许 using UnityEngine）；数全部来自 comfort.json；
//       只改"这个人"的疲劳/人心/放假标记，钱和粮由调用方给（这里只负责扣）。
// 一功能一文件：疲劳归 FatigueSystem，人心日结归 MoraleSystem，这里只管"主动安抚"。
// ============================================================
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.People
{
    /// 安抚一次的结果，界面直接照着念
    public struct ComfortResult
    {
        public bool Ok;
        public string Why;    // 没成的原因（Ok=false 时有值）
        public string Line;   // 成了的话给玩家看的一句话

        public static ComfortResult Fail(string why)
        {
            var r = new ComfortResult();
            r.Ok = false;
            r.Why = why;
            return r;
        }

        public static ComfortResult Done(string line)
        {
            var r = new ComfortResult();
            r.Ok = true;
            r.Line = line;
            return r;
        }
    }

    public interface IComfortSystem
    {
        ComfortConfig Cfg { get; }

        /// 放假一天：马上掉一截疲劳，第二天不涨还继续回
        ComfortResult Rest(Resident r);

        /// 加餐：扣粮，掉疲劳 + 涨人心
        ComfortResult Meal(Resident r, Inventory store);

        /// 加薪：扣钱，涨人心；同一人几天内只能加一次
        int RaiseCost(Resident r);
        ComfortResult Raise(Resident r, Wallet w, int day);
    }

    public class ComfortSystem : IComfortSystem
    {
        readonly ComfortConfig _cfg;
        readonly List<string> _foodIds = new List<string>();

        public ComfortSystem(ComfortConfig cfg, ColonyConfig colonyCfg)
        {
            _cfg = cfg != null ? cfg : new ComfortConfig();
            if (colonyCfg != null && colonyCfg.FoodIds != null)
                for (int i = 0; i < colonyCfg.FoodIds.Count; i++) _foodIds.Add(colonyCfg.FoodIds[i]);
            if (_foodIds.Count == 0) _foodIds.Add("canned_food");
        }

        public ComfortConfig Cfg { get { return _cfg; } }

        float MaxMorale { get { return 100f; } }

        // ---------------- 放假 ----------------

        public ComfortResult Rest(Resident r)
        {
            if (r == null) return ComfortResult.Fail("没这个人");
            if (r.RestDays > 0) return ComfortResult.Fail(r.Name + " 已经在放假了");
            if (IsIdle(r)) return ComfortResult.Fail(r.Name + " 本来就没上工，不用放假");

            float f = r.Fatigue < 0f ? 0f : r.Fatigue;
            if (f <= 0f) return ComfortResult.Fail(r.Name + " 一点不累，用不着放假");

            r.RestDays = 1;
            r.Fatigue = Clamp(f - _cfg.RestFatigueCut, 0f, FatigueSystem.Max);

            return ComfortResult.Done(r.Name + " 放假 1 天，疲劳掉到 " + (int)r.Fatigue);
        }

        // ---------------- 加餐 ----------------

        public ComfortResult Meal(Resident r, Inventory store)
        {
            if (r == null) return ComfortResult.Fail("没这个人");
            if (store == null) return ComfortResult.Fail("仓库不可用");
            if (FoodTotal(store) < _cfg.MealCost)
                return ComfortResult.Fail("吃的不够，加餐要 " + _cfg.MealCost + " 份");

            TakeFood(store, _cfg.MealCost);

            float f = r.Fatigue < 0f ? 0f : r.Fatigue;
            r.Fatigue = Clamp(f - _cfg.MealFatigueCut, 0f, FatigueSystem.Max);

            float m = r.Morale < 0f ? _cfg.DefaultMorale : r.Morale;
            r.Morale = Clamp(m + _cfg.MealMorale, 0f, MaxMorale);

            return ComfortResult.Done(r.Name + " 吃了顿好的：疲劳 " + (int)r.Fatigue + "，人心 " + (int)r.Morale);
        }

        // ---------------- 加薪 ----------------

        public int RaiseCost(Resident r)
        {
            if (r == null) return _cfg.RaiseBaseMoney;
            int tier = r.Tier < 1 ? 1 : r.Tier;
            return _cfg.RaiseBaseMoney + (tier - 1) * _cfg.RaisePerTier;
        }

        public ComfortResult Raise(Resident r, Wallet w, int day)
        {
            if (r == null) return ComfortResult.Fail("没这个人");
            if (w == null) return ComfortResult.Fail("钱包不可用");

            if (r.LastRaiseDay >= 0 && day - r.LastRaiseDay < _cfg.RaiseCooldownDays)
            {
                int left = _cfg.RaiseCooldownDays - (day - r.LastRaiseDay);
                return ComfortResult.Fail(r.Name + " 刚加过薪，还得等 " + left + " 天");
            }

            int cost = RaiseCost(r);
            if (w.Cash < cost) return ComfortResult.Fail("钱不够，要 " + cost + " 元（手上 " + w.Cash + "）");

            w.Cash -= cost;
            r.LastRaiseDay = day;

            float m = r.Morale < 0f ? _cfg.DefaultMorale : r.Morale;
            r.Morale = Clamp(m + _cfg.RaiseMorale, 0f, MaxMorale);

            return ComfortResult.Done("给 " + r.Name + " 加薪 " + cost + " 元，人心 " + (int)r.Morale);
        }

        // ---------------- 内部 ----------------

        int FoodTotal(Inventory store)
        {
            int total = 0;
            for (int i = 0; i < _foodIds.Count; i++) total += store.Count(_foodIds[i]);
            return total;
        }

        /// 按 FoodIds 顺序扣，扣够为止
        void TakeFood(Inventory store, int need)
        {
            int left = need;
            for (int i = 0; i < _foodIds.Count && left > 0; i++)
            {
                int have = store.Count(_foodIds[i]);
                if (have <= 0) continue;
                int take = have < left ? have : left;
                store.TryRemove(_foodIds[i], take);
                left -= take;
            }
        }

        static bool IsIdle(Resident r)
        {
            if (r == null || string.IsNullOrEmpty(r.Job)) return true;
            return r.Job == "idle" || r.Job == "none" || r.Job == "unemployed";
        }

        static float Clamp(float v, float lo, float hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }
    }
}
