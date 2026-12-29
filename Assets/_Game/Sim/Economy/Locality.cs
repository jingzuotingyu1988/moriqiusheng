// ============================================================
// 【域】Sim/Economy   【锁】L1 未锁定
// 职责：地方特产——同一件东西，在产地不值钱、在缺它的地方值钱。
//       价格 = 牌价 × 卖货系数 × 缺货系数 × 本地系数（这里）。
// 规矩：纯 C#；系数只从配置读，不写死具体物品。
// ============================================================
using System.Collections.Generic;

namespace Game.Sim.Economy
{
    public static class Locality
    {
        public const float ProduceSellMul = 0.80f;   // 本地特产：收价压两成（遍地都是，它不稀罕）
        public const float NeedSellMul = 1.25f;      // 本地缺：收价抬两成半（它急着要）
        public const float ProduceBuyMul = 0.90f;    // 本地特产：卖给你也便宜一成
        public const float NeedBuyMul = 1.15f;       // 本地缺：卖给你更贵一成半

        public static bool Has(List<string> list, string itemId)
        {
            if (list == null || string.IsNullOrEmpty(itemId)) return false;
            for (int i = 0; i < list.Count; i++)
                if (list[i] == itemId) return true;
            return false;
        }

        /// 收购价系数：产 0.80、缺 1.25、其它 1（两样都占就按"缺"算，它更急）
        public static float SellMul(List<string> produces, List<string> needs, string itemId)
        {
            if (Has(needs, itemId)) return NeedSellMul;
            if (Has(produces, itemId)) return ProduceSellMul;
            return 1f;
        }

        /// 买入价系数：产 0.90、缺 1.15、其它 1
        public static float BuyMul(List<string> produces, List<string> needs, string itemId)
        {
            if (Has(needs, itemId)) return NeedBuyMul;
            if (Has(produces, itemId)) return ProduceBuyMul;
            return 1f;
        }

        /// 界面标签：本地特产「土」、本地缺货「缺」
        public static string TagOf(List<string> produces, List<string> needs, string itemId)
        {
            if (Has(needs, itemId)) return "缺";
            if (Has(produces, itemId)) return "土";
            return "";
        }
    }
}
