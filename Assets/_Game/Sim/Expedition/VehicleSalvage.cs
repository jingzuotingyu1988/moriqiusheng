// ============================================================
// 【域】Sim/Expedition   【锁】L1 未锁定
// 职责：车跑到报废里程之后怎么办——不能只做"到 30 万公里不许派"，那是死路。
//       两条出口：① 折价卖成二手（卖给车行/废料厂，按残值给钱）
//               ② 拆件回料（把车拆成铁件电路板，拿去修别的车 / 造东西）
// 规矩：纯 C#，一条规则一个静态方法，界面和断言都调这里，不在 UI 里算数。
// 口径（真实）：私家车 30 万公里发动机到寿命，二手残值约新车价 1–3 成；
//       拆车卖件（四个轮子、钢材、电路）能拿回一部分，比整车报废划算。
// ============================================================
namespace Game.Sim.Expedition
{
    public static class VehicleSalvage
    {
        /// 跑到报废里程的这个比例，就能卖了（不用等彻底趴窝——趴窝的车没人要）
        public const float SellableAt = 0.90f;
        /// 残值下限：再破也是台车，卖废铁也有底价（新车残值的这个比例起）
        public const float MinResaleRate = 0.50f;
        /// 残值上限：刚过线就卖，能拿新车残值的这个比例
        public const float MaxResaleRate = 1.00f;

        /// 跑了多少（0 = 新车，1 = 到报废里程）
        public static float RunFraction(float km, float scrapKm)
        {
            if (scrapKm <= 0f) return 0f;
            float f = km / scrapKm;
            if (f < 0f) return 0f;
            return f > 1.5f ? 1.5f : f;
        }

        /// 能不能卖 / 拆
        public static bool CanSalvage(float km, float scrapKm)
        {
            if (scrapKm <= 0f) return false;          // 步行 / 没报废里程的车不参与
            return RunFraction(km, scrapKm) >= SellableAt;
        }

        /// 折价卖：越接近报废线越亏，但有个底
        public static int ResaleCash(int baseCash, float km, float scrapKm)
        {
            if (baseCash <= 0) return 0;
            float run = RunFraction(km, scrapKm);
            if (run < SellableAt) return 0;
            // 过了 9 成线：残值从 Max 掉到 Min，1.5 倍里程之内触底
            float t = (run - SellableAt) / (1.5f - SellableAt);
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            float rate = MaxResaleRate - (MaxResaleRate - MinResaleRate) * t;
            int cash = (int)System.Math.Round(baseCash * rate, System.MidpointRounding.AwayFromZero);
            return cash < 1 ? 1 : cash;
        }

        /// 拆件的数量：按配置给，跑了越久越少一档（好东西都磨没了）
        public static int PartCount(int baseCount, float km, float scrapKm)
        {
            if (baseCount <= 0) return 0;
            float run = RunFraction(km, scrapKm);
            if (run < SellableAt) return 0;
            if (run < 1.0f) return baseCount;             // 还没彻底趴窝，件都在
            return baseCount > 1 ? baseCount - 1 : 1;     // 到报废线，少一件
        }

        /// 一句话：这车现在能换什么
        public static string HintOf(int cash, int parts, string partName)
        {
            if (cash <= 0 && parts <= 0) return "还没到能处理的时候";
            string s = "卖二手 " + cash + " 元";
            if (parts > 0) s += " / 拆件 " + partName + "×" + parts;
            return s;
        }
    }
}
