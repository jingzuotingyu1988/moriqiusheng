// ============================================================
// 【域】Sim/Expedition   【锁】L1 未锁定
// 职责：玩家自己开车的规则——一公里烧多少油、能开多快、多大概率抛锚。
// 口径：采集队"一天 30 公里"是现有设定，开车也按这个折算油耗（不另发明一套）；
//       抛锚率直接取修车系统给的"每天概率"÷ 30 公里；
//       报废车、没油车不给开。
// ============================================================
using System;

namespace Game.Sim.Expedition
{
    public static class DrivingRules
    {
        /// 采集队一天的里程，用来把"每天几份油"折成"每公里几份油"
        public const float TripKmPerDay = 30f;

        /// 走路速度（PlayerMover 里 Walking 档），开车时的参照
        public const float WalkSpeedMps = 3.2f;

        /// 游戏里把现实时速压一压：地图不大，按真实 90 迈跑两秒就出图了
        public const float SpeedScale = 0.42f;

        /// 皮卡这类车油箱能装几份油（上路前从仓库/背包里带）
        public const int TankUnits = 8;

        public static float FuelPerKm(int fuelPerDay)
        {
            if (fuelPerDay <= 0) return 0f;
            return fuelPerDay / TripKmPerDay;
        }

        /// 游戏内移动速度（米/秒）
        public static float SpeedMps(float kmh)
        {
            if (kmh <= 0f) return WalkSpeedMps;
            float mps = kmh / 3.6f * SpeedScale;
            return mps < 1.6f ? 1.6f : mps;
        }

        /// 每天抛锚概率 → 每公里概率
        public static float BreakdownPerKm(float chancePerDay)
        {
            if (chancePerDay <= 0f) return 0f;
            float c = chancePerDay / TripKmPerDay;
            return c > 0.2f ? 0.2f : c;
        }

        /// 能不能开：报废 / 在修 / 没油 都不行
        public static bool CanDrive(bool scrapped, bool inService, int tankLeft)
        {
            if (scrapped || inService) return false;
            return tankLeft > 0;
        }

        public static string WhyNot(bool scrapped, bool inService, int tankLeft)
        {
            if (scrapped) return "这车已经到报废线了，只能卖或拆";
            if (inService) return "车还在修车铺里";
            if (tankLeft <= 0) return "油箱是空的——上车前先从仓库拿几份燃料";
            return "";
        }

        /// 一句话：这车能跑多快、一公里多少油
        public static string SpecOf(float kmh, int fuelPerDay)
        {
            float fk = FuelPerKm(fuelPerDay);
            if (fk <= 0f) return "不用油";
            return "每公里 " + fk.ToString("0.000") + " 份燃料";
        }
    }
}
