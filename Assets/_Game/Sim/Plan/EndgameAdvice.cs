using System;

namespace Game.Sim.Plan
{
    /// v0.51：差的那一项"到底怎么补"——每一句都对应工程里真有的机制/设施/价格，
    /// 数字从配置读进来（伙夫产率、集水器产率、人心日回、集市收购价），不自己编。
    public class EndgameAdvice
    {
        public int CookPerDay = 8;            // 伙夫一天出几份口粮（jobs.json）
        public float CookWage = 120f;         // 伙夫日薪（jobs.json）
        public int WaterPerDay = 2;           // 集水器一天出几份水（buildings.json）
        public string WaterCostText = "";     // 集水器要的材料（buildings.json：2 电路板 + 1 铁件）
        public float MoralePerDay = 3f;       // 不断粮水，人心一天回几点（morale.json）
        public float MoraleNoFood = -8f;      // 断粮一天掉几点（morale.json）
        public int MetalPrice = 60;           // 铁件在集市卖多少钱一件
        public int CircuitPrice = 120;        // 电路板一件多少钱
        public int WaterMaterialValue;        // v0.52：造一台集水器要的材料按集市价折多少钱（Bootstrap 算好传进来）
        public int WaterPrice;                // 一份水在集市能卖多少
        public int FoodPrice;                 // 一份口粮在集市能卖多少

        /// 这条怎么补；已经齐了或认不出来就返回空
        public string Of(EndgameLine line, string nextGoalTitle, string nextGoalHint)
        {
            if (line == null || line.Ok) return "";
            int gap = line.NeedNum - line.HaveNum;

            switch (line.Id)
            {
                case "vehicle":
                    if (!string.IsNullOrEmpty(nextGoalHint) && line.Have == "还没造")
                        return nextGoalHint;
                    return string.IsNullOrEmpty(line.GapText) ? "" : line.GapText;

                case "fuel":
                    return "油没有生产设施，只能靠采集队翻废车场、工地车库、超市仓库（采集队页派人）";

                case "food":
                    return "派个伙夫（日薪 " + CookWage.ToString("0") + "），一天出 " + CookPerDay +
                           " 份" + (gap > 0 ? "，约 " + Days((int)Math.Ceiling(gap / (float)CookPerDay)) + " 天" : "");

                case "water":
                    return "造个集水器" + (string.IsNullOrEmpty(WaterCostText) ? "" : "（" + WaterCostText + "）") + "，一天接 " + WaterPerDay +
                           " 份" + (gap > 0 ? "，约 " + Days((int)Math.Ceiling(gap / (float)WaterPerDay)) + " 天" : "");

                case "people":
                    return "据点页点「收编一名居民」，一次加一个";

                case "morale":
                    return "别断粮断水，一天回 " + MoralePerDay.ToString("0") + " 点" +
                           (gap > 0 ? "，约 " + Days((int)Math.Ceiling(gap / MoralePerDay)) + " 天" : "") +
                           "；断一天粮掉 " + MoraleNoFood.ToString("0") + " 点";

                case "cash":
                    float perMetal = MetalPrice;
                    string byMetal = perMetal > 0
                        ? "（" + MetalPrice + " 元/件，还差 " + gap + " 元 ≈ " + (int)Math.Ceiling(gap / perMetal) + " 件）"
                        : "";
                    return "集市卖铁件" + byMetal + "；电路板更值钱（" + CircuitPrice + " 元/件）";

                case "goals":
                    if (string.IsNullOrEmpty(nextGoalTitle)) return "";
                    return "下一条主线：「" + nextGoalTitle + "」" +
                           (string.IsNullOrEmpty(nextGoalHint) ? "" : "——" + nextGoalHint);

                default:
                    return "";
            }
        }

        /// v0.52：这条路值不值——只对"算得出来"的项开口，算不出来就说算不出来
        public string WorthOf(EndgameLine line)
        {
            if (line == null || line.Ok) return "";

            if (line.Id == "water" && WaterMaterialValue > 0 && WaterPerDay > 0)
            {
                int per = WaterMaterialValue / WaterPerDay;      // 折合一份水的材料钱
                if (WaterPrice <= 0) return "造它要材料 " + WaterMaterialValue + " 元，折合一份 " + per + " 元";
                float payDays = WaterPrice > 0 ? WaterMaterialValue / (float)(WaterPrice * WaterPerDay) : 0f;
                string head = per > WaterPrice * 2 ? "亏：" : (per > WaterPrice ? "微亏：" : "划算：");
                return head + "造它要材料 " + WaterMaterialValue + " 元，一天 " + WaterPerDay + " 份、折合一份 " + per +
                       " 元，集市最高才卖 " + WaterPrice + " 元" +
                       (per > WaterPrice ? "（按卖价算要 " + F1(payDays) + " 天才回本，自己造是为了不求人，不是为了省钱）" : "");
            }

            if (line.Id == "food" && CookPerDay > 0 && CookWage > 0f)
            {
                float per = CookWage / CookPerDay;               // 一份口粮的工钱成本
                if (FoodPrice <= 0) return "一份成本 " + F1(per) + " 元（伙夫日薪 " + CookWage.ToString("0") + "）";
                if (per >= FoodPrice) return "白干：一份成本 " + F1(per) + " 元，集市最高才卖 " + FoodPrice + " 元，只值'饿急了顶一顿'";
                return "划算：一份成本 " + F1(per) + " 元，集市最高卖 " + FoodPrice + " 元，每份赚 " + F1(FoodPrice - per) + " 元";
            }

            return "";
        }

        static string F1(float v) { return v.ToString("0.#"); }

        static string Days(int n) { return n <= 0 ? "1 天" : n + " 天"; }
    }
}
