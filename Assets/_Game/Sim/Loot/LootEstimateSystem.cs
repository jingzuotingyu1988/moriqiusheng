// ============================================================
// 【域】Sim/Loot   【锁】L1 未锁定
// 职责：搜刮点的"预估产出"——每搜一次平均能出多少件什么。
// 用途：外出页告诉你"这个点主要出布料"，不用靠记。
// 规矩：纯 C#（不许 using UnityEngine）；算法必须和 LootSystem.Roll 完全一致，
//       不然界面显示的和实际掉的会对不上（这是本功能的唯一红线）。
// 一功能一文件：真正的掉落仍在 Sim/Loot/LootSystem，这里只做期望值，不改任何概率。
// ============================================================
using System.Collections.Generic;
using Game.Core.Config;

namespace Game.Sim.Loot
{
    /// 一样东西在这个点"每搜一次"平均能出几件
    public class LootShare
    {
        public string Id;
        public float PerRoll;
    }

    public interface ILootEstimateSystem
    {
        /// 按期望件数从多到少
        List<LootShare> Estimate(string spotId, string regionId);
        /// 这个点每搜一次平均总共几件
        float TotalPerRoll(string spotId, string regionId);
        /// 指定物品在这个点每搜一次平均几件（没有就是 0）
        float PerRoll(string spotId, string regionId, string itemId);
    }

    public class LootEstimateSystem : ILootEstimateSystem
    {
        readonly ILootSystem _loot;

        public LootEstimateSystem(ILootSystem loot)
        {
            _loot = loot;
        }

        public List<LootShare> Estimate(string spotId, string regionId)
        {
            var list = new List<LootShare>();
            if (_loot == null) return list;

            var spot = _loot.GetSpot(spotId);
            if (spot == null || spot.Entries == null) return list;

            var acc = new Dictionary<string, float>();
            var order = new List<string>();

            for (int i = 0; i < spot.Entries.Count; i++)
            {
                var e = spot.Entries[i];
                if (e == null || string.IsNullOrEmpty(e.ItemId)) continue;

                // ① 概率：和 Roll 一样，乘区域倍率、封顶 1
                float chance = e.Chance * _loot.ChanceMul(regionId, e.ItemId);
                if (chance > 1f) chance = 1f;
                if (chance <= 0f) continue;

                // ② 数量：和 Roll 一样，上下限分别乘倍率、四舍五入、至少 1 件
                float mul = _loot.CountMulFloat(regionId, e.ItemId);
                int lo = (int)System.Math.Floor(e.Min * mul + 0.5f);
                int hi = (int)System.Math.Floor(e.Max * mul + 0.5f);
                if (lo < 1) lo = 1;
                if (hi < lo) hi = lo;
                float avg = (lo + hi) * 0.5f;

                float perRoll = chance * avg;
                if (perRoll <= 0f) continue;

                if (acc.ContainsKey(e.ItemId)) acc[e.ItemId] += perRoll;
                else { acc[e.ItemId] = perRoll; order.Add(e.ItemId); }
            }

            for (int i = 0; i < order.Count; i++)
                list.Add(new LootShare { Id = order[i], PerRoll = acc[order[i]] });

            // 期望件数降序；一样多时按 id 排，保证顺序稳定（界面不会每帧跳）
            list.Sort((a, b) =>
            {
                int c = b.PerRoll.CompareTo(a.PerRoll);
                if (c != 0) return c;
                return string.CompareOrdinal(a.Id, b.Id);
            });
            return list;
        }

        public float TotalPerRoll(string spotId, string regionId)
        {
            var list = Estimate(spotId, regionId);
            float sum = 0f;
            for (int i = 0; i < list.Count; i++) sum += list[i].PerRoll;
            return sum;
        }

        public float PerRoll(string spotId, string regionId, string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 0f;
            var list = Estimate(spotId, regionId);
            for (int i = 0; i < list.Count; i++)
                if (list[i].Id == itemId) return list[i].PerRoll;
            return 0f;
        }
    }
}
