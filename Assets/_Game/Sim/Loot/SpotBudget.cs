// ============================================================
// 【域】Sim/Loot   【锁】L1 未锁定
// 职责：搜刮点不是无底洞——一个楼翻三五次就空了，翻空的废墟隔天也只会回一点点。
//       现在的问题是"站在超市仓库门口一直按 E 就能无限刷罐头"，那不是求生，是挂机。
// 规矩：纯 C#；次数只跟"这个点有多远、多大"有关，别在界面里写死。
// 口径：近点（3–5 公里）小卖部，翻 3 次见底；中点（7–14）仓库/工地，翻 4 次；
//       远点（20–30）医院/码头这种大件仓库，翻 6 次。每天回 1 次（别的拾荒者也会补货）。
// ============================================================
namespace Game.Sim.Loot
{
    public static class SpotBudget
    {
        public const int NearCapacity = 3;
        public const int MidCapacity = 4;
        public const int FarCapacity = 6;
        public const int DailyRegrow = 1;

        /// 这个点一共能翻几次（按距离分层）
        public static int CapacityOf(float distanceKm)
        {
            if (distanceKm >= 20f) return FarCapacity;
            if (distanceKm >= 6f) return MidCapacity;
            return NearCapacity;
        }

        /// 每天回几次（回满为止）
        public static int AfterNewDay(int left, int capacity)
        {
            if (capacity <= 0) return 0;
            int v = left + DailyRegrow;
            return v > capacity ? capacity : v;
        }

        /// 还能不能翻
        public static bool CanSearch(int left)
        {
            return left > 0;
        }

        /// 翻一次之后剩几次
        public static int AfterSearch(int left)
        {
            return left <= 0 ? 0 : left - 1;
        }

        /// 一句话：这个点还剩多少
        public static string StateOf(int left, int capacity)
        {
            if (capacity <= 0) return "";
            if (left <= 0) return "翻空了（明天回一点）";
            if (left == 1) return "就剩最后一遍";
            return "还能翻 " + left + " 次";
        }

        /// 翻空了没有（主线"摸干净"就数这个）
        public static bool IsEmpty(int left)
        {
            return left <= 0;
        }
    }
}
