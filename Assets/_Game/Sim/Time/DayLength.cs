// ============================================================
// 【域】Sim/Time   【锁】新建区，未锁定（v0.76）
// 职责：一天多长——只做"分钟 ↔ 秒 ↔ 人话"的换算和白名单，不碰时钟实例。
// 规矩：纯函数，离线可测；改时间只认白名单里的四档，别让玩家填 0 或 999。
// 说明：一天拉长，生存消耗按"一天总量守恒"折算，所以改时长不会让人饿得更快。
// ============================================================
namespace Game.Sim.Time
{
    public static class DayLength
    {
        /// <summary>可选的四档（现实分钟）。默认 30。</summary>
        public static readonly int[] Options = { 10, 15, 20, 30 };

        public const int Default = 30;

        /// <summary>不在白名单里就落回最近的合法档（10~30），防止 0 / 999 把钟搞坏。</summary>
        public static int Clamp(int minutes)
        {
            if (minutes < Options[0]) return Options[0];
            if (minutes > Options[Options.Length - 1]) return Options[Options.Length - 1];
            int best = Options[0];
            int bestGap = int.MaxValue;
            for (int i = 0; i < Options.Length; i++)
            {
                int gap = minutes - Options[i];
                if (gap < 0) gap = -gap;
                if (gap < bestGap) { bestGap = gap; best = Options[i]; }
            }
            return best;
        }

        /// <summary>分钟 → 时钟用的秒。</summary>
        public static float SecondsOf(int minutes)
        {
            return Clamp(minutes) * 60f;
        }

        /// <summary>秒 → 分钟（非法值落回默认）。</summary>
        public static int MinutesOf(float seconds)
        {
            if (seconds <= 0f) return Default;
            return Clamp((int)System.Math.Round(seconds / 60f));
        }

        /// <summary>"30 分钟" / "10 分钟"</summary>
        public static string Label(int minutes)
        {
            return Clamp(minutes) + " 分钟";
        }

        /// <summary>一天拉得越长，同样一段真实时间在游戏里走得越慢——界面提示用。</summary>
        public static string Explain(int minutes)
        {
            int m = Clamp(minutes);
            if (m >= 30) return "慢慢玩：吃一顿能撑很久，适合挂机经营";
            if (m >= 20) return "折中：经营和探索都不赶";
            if (m >= 15) return "偏快：一天事多，饿得也快";
            return "最快：10 分钟一天，压力大，适合试玩法";
        }
    }
}
