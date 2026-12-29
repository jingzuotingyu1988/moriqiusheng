using System;
using Game.Data.Runtime;

namespace Game.Sim.Plan
{
    /// v0.57：背包整理的几条纯规则（排序优先级、丢几个、脚边的包要不要合并）。
    /// 逻辑抽出来才能断言，不然全埋在 GameBootstrap 里只能靠手点。
    public static class BagTidy
    {
        /// 类别排序：材料 → 半成品 → 种子 → 消耗品 → 工具 → 书 → 其他
        public static int CatOrder(string cat)
        {
            switch (cat)
            {
                case "material": return 0;
                case "part": return 1;
                case "seed": return 2;
                case "consume": return 3;
                case "tool": return 4;
                case "book": return 5;
                default: return 6;
            }
        }

        /// 实际能丢几个：不超持有量、至少 1 个、没有就 0
        public static int DropAmount(int have, int want)
        {
            if (have <= 0) return 0;
            if (want <= 0) return 1;
            return want > have ? have : want;
        }

        /// 这个包要不要并进去：同一天、离脚边 2 米以内
        public static bool ShouldMerge(DroppedBag bag, int day, float x, float z)
        {
            if (bag == null || bag.Day != day) return false;
            float dx = bag.X - x, dz = bag.Z - z;
            return dx * dx + dz * dz <= 4f;
        }
    }
}
