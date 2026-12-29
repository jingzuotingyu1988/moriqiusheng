// ============================================================
// 【域】Sim/Time   【锁】新建区，未锁定（v0.78）
// 职责：原地等多久——只认 1/2/4 三档，把"小时"换算成时钟前进的比例。
// 规矩：纯函数，离线可测；不许让玩家填 0 或 99 小时。
// 说明：等待不睡觉：时间照走、照样饿，只是不回血。跨天交给时钟自己算。
// ============================================================
namespace Game.Sim.Time
{
    public static class WaitStep
    {
        /// <summary>可选三档（游戏内小时）。</summary>
        public static readonly int[] Hours = { 1, 2, 4 };

        public const int Default = 2;

        /// <summary>不在白名单就落回最近的档。</summary>
        public static int Clamp(int hours)
        {
            if (hours <= Hours[0]) return Hours[0];
            if (hours >= Hours[Hours.Length - 1]) return Hours[Hours.Length - 1];
            int best = Hours[0], bestGap = int.MaxValue;
            for (int i = 0; i < Hours.Length; i++)
            {
                int gap = hours - Hours[i];
                if (gap < 0) gap = -gap;
                if (gap < bestGap) { bestGap = gap; best = Hours[i]; }
            }
            return best;
        }

        /// <summary>等这么久，一天进度要走多少（一天 = 1）。</summary>
        public static float DayDelta(int hours)
        {
            return Clamp(hours) / 24f;
        }

        /// <summary>"等 2 小时"</summary>
        public static string Label(int hours)
        {
            return "等 " + Clamp(hours) + " 小时";
        }

        /// <summary>短标签，底栏小键上显示："1h" / "2h" / "4h"</summary>
        public static string Short(int hours)
        {
            return Clamp(hours) + "h";
        }
    }
}
