using System;
using System.Collections.Generic;

namespace Game.Sim.Plan
{
    /// v0.56：路上磕的那几下，怎么记到真车上。
    /// 只做两件纯计算：折多少公里、折到哪台车。真扣磨损仍由 VehicleService.RunTrip 干。
    public static class RoadWearBridge
    {
        /// 一"处"车损折 200 公里等价磨损（机油 5000 公里换一次，磕 25 下换一次机油）
        public const float KmPerPoint = 200f;

        public static float KmOf(int wear)
        {
            return wear <= 0 ? 0f : wear * KmPerPoint;
        }

        /// 该记到哪台车上：优先用"撤离允许的车型"里第一台（皮卡在前、卡车在后），
        /// 玩家只有板车那种就不记账（板车本来也不是撤离车）
        public static string VehicleToWear(List<string> owned, List<string> usable)
        {
            if (owned == null || usable == null || owned.Count == 0 || usable.Count == 0) return "";
            for (int i = 0; i < usable.Count; i++)
                for (int k = 0; k < owned.Count; k++)
                    if (!string.IsNullOrEmpty(usable[i]) && owned[k] == usable[i]) return usable[i];
            return "";
        }
    }
}
