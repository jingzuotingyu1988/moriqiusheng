using System;
using System.Collections.Generic;

namespace Game.Sim.Plan
{
    /// v0.49：撤离还差哪一项、差多少——给页签角标和页脚那行小字用。
    /// 纯函数，能断言，不碰 UI。
    public static class EndgameGap
    {
        static int MathfCeil(float v)
        {
            int i = (int)v;
            return v > i ? i + 1 : i;
        }

        /// 第一个没齐的项（清单顺序就是优先级：车 → 油 → 粮 → 水 → 人 → 人心 → 钱 → 主线）
        public static EndgameLine FirstOpen(EndgameStatus st)
        {
            if (st == null || st.Lines == null) return null;
            for (int i = 0; i < st.Lines.Count; i++)
                if (st.Lines[i] != null && !st.Lines[i].Ok) return st.Lines[i];
            return null;
        }

        /// 还有坎没迈过去（不管是几项）
        public static bool HasGap(EndgameStatus st)
        {
            return FirstOpen(st) != null;
        }

        /// 按"还差几天能补上"排序，最难的排在最前；天数一样的按清单顺序
        public static List<EndgameLine> RankOpen(EndgameStatus st, EndgameTrend trend)
        {
            var list = new List<EndgameLine>();
            var days = new List<float>();
            if (st == null || st.Lines == null) return list;
            for (int i = 0; i < st.Lines.Count; i++)
            {
                var l = st.Lines[i];
                if (l == null || l.Ok) continue;
                list.Add(l);
                days.Add(trend != null ? trend.DaysNeeded(i, l) : 999f);
            }
            // 稳定的插入排序（8 项以内，手写最省事，也不怕 Sort 不稳定）
            for (int i = 1; i < list.Count; i++)
            {
                var lv = list[i]; float dv = days[i];
                int j = i - 1;
                while (j >= 0 && days[j] < dv) { list[j + 1] = list[j]; days[j + 1] = days[j]; j--; }
                list[j + 1] = lv; days[j + 1] = dv;
            }
            return list;
        }

        /// 最难补那一项的预计天数（给文案用；999 表示算不出来）
        public static float HardestDays(EndgameStatus st, EndgameTrend trend)
        {
            var ranked = RankOpen(st, trend);
            if (ranked.Count == 0) return 0f;
            var line = ranked[0];
            if (trend == null) return 999f;
            for (int i = 0; i < st.Lines.Count; i++)
                if (ReferenceEquals(st.Lines[i], line)) return trend.DaysNeeded(i, line);
            return 999f;
        }

        /// 页脚那行小字："撤离还差 路费还差 200 元（清单页看全部 8 项）"
        public static string FooterOf(EndgameStatus st)
        {
            return FooterOf(st, null);
        }

        public static string FooterOf(EndgameStatus st, EndgameTrend trend)
        {
            return FooterOf(st, trend, null, "", "");
        }

        /// v0.51：末尾再带一句"怎么补"
        public static string FooterOf(EndgameStatus st, EndgameTrend trend, EndgameAdvice advice, string nextGoalTitle, string nextGoalHint)
        {
            if (!ShouldShow(st)) return "";
            var line = FirstOpen(st);
            if (line == null) return "";
            int open = OpenCount(st);

            // v0.50：报"最补不上的那项"，并带上按现在速度还要几天
            var ranked = RankOpen(st, trend);
            var hardest = ranked.Count > 0 ? ranked[0] : line;
            string gap = string.IsNullOrEmpty(hardest.GapText) ? hardest.Name + "还没齐" : hardest.GapText;
            string tail = "";
            if (trend != null && trend.HasData)
            {
                float d = HardestDays(st, trend);
                if (d >= 999f) tail = "（这项按天算不出来）";
                else if (d >= 500f) tail = "（现在没在涨，得想别的办法）";
                else tail = "（按现在的速度约 " + MathfCeil(d) + " 天）";
            }
            string how = advice != null ? advice.Of(hardest, nextGoalTitle, nextGoalHint) : "";
            string all = "撤离还差 " + gap + tail + (open > 1 ? "　共 " + open + " 项没齐" : "");
            if (!string.IsNullOrEmpty(how)) all += "　｜怎么补：" + how;
            string worth = advice != null ? advice.WorthOf(hardest) : "";
            if (!string.IsNullOrEmpty(worth)) all += "　｜值不值：" + worth;
            return all;
        }

        /// 还剩几项没齐
        public static int OpenCount(EndgameStatus st)
        {
            if (st == null || st.Lines == null) return 0;
            int n = 0;
            for (int i = 0; i < st.Lines.Count; i++)
                if (st.Lines[i] != null && !st.Lines[i].Ok) n++;
            return n;
        }

        /// 只剩最后 3 项的时候才值得吵（8 项全不齐时亮角标只会烦人）
        public static bool ShouldShow(EndgameStatus st)
        {
            int open = OpenCount(st);
            return open > 0 && open <= 3;
        }

        /// 角标数字：还剩几项；不值得吵的时候返回 0（不画角标）
        public static int BadgeOf(EndgameStatus st)
        {
            return ShouldShow(st) ? OpenCount(st) : 0;
        }
    }
}
