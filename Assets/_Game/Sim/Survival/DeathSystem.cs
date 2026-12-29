// ============================================================
// 【域】Sim/Survival   【锁】L1 未锁定
// 职责：死了以后怎么处理。不掉级、不清档，掉包 + 伤势，让"死一次"疼但不至于重来。
// 对外接口：IDeathSystem
// 规矩：纯 C#（不许 using UnityEngine）；只改背包和玩家数值，不碰场景不碰位置。
// 设计（v38）：原来死了就是 Clock.Paused = true，然后"请读档"——等于每次死都回到上一次存档，
//       前面几十分钟白玩。现在给两条活路：
//         原地醒来 —— 丢一半背包，怪还在附近（风险自己担）
//         回据点醒来 —— 丢三分之二，还得多花一天（安全但更疼）
// ============================================================
using System;
using System.Collections.Generic;
using Game.Data.Runtime;

namespace Game.Sim.Survival
{
    /// 一次死亡的结算结果，界面直接拿去显示
    public class DeathResult
    {
        public bool AtBase;
        public int LostKinds;        // 丢了几种东西
        public int LostItems;        // 一共丢了几个
        public float LostWeight;     // 丢了多重
        public int Deaths;           // 累计死过几次
        public string Summary = "";

        // v39：丢下来的东西（外面拿去在地上留一个包，能回去捡）
        public readonly List<KeyValuePair<string, int>> Lost = new List<KeyValuePair<string, int>>();
        public float X;              // 掉在哪（由外面在死前填）
        public float Z;
    }

    public interface IDeathSystem
    {
        /// 原地醒来丢多少（比例）
        float LoseAtSpot { get; }
        /// 回据点醒来丢多少（比例）
        float LoseAtBase { get; }
        /// 醒来后的血量与四维
        float ReviveHealth { get; }
        float ReviveVitals { get; }

        /// 结算一次死亡：掉包 + 恢复数值。位置由外面（View）负责。
        DeathResult Apply(PlayerState player, Inventory bag, bool atBase, int deathsSoFar);
    }

    public class DeathSystem : IDeathSystem
    {
        readonly float _loseAtSpot;
        readonly float _loseAtBase;
        readonly float _reviveHealth;
        readonly float _reviveVitals;

        public DeathSystem() : this(0.5f, 0.66f, 60f, 50f) { }

        public DeathSystem(float loseAtSpot, float loseAtBase, float reviveHealth, float reviveVitals)
        {
            _loseAtSpot = Clamp01(loseAtSpot);
            _loseAtBase = Clamp01(loseAtBase);
            _reviveHealth = reviveHealth;
            _reviveVitals = reviveVitals;
        }

        public float LoseAtSpot { get { return _loseAtSpot; } }
        public float LoseAtBase { get { return _loseAtBase; } }
        public float ReviveHealth { get { return _reviveHealth; } }
        public float ReviveVitals { get { return _reviveVitals; } }

        public DeathResult Apply(PlayerState player, Inventory bag, bool atBase, int deathsSoFar)
        {
            var r = new DeathResult { AtBase = atBase, Deaths = deathsSoFar + 1 };

            float rate = atBase ? _loseAtBase : _loseAtSpot;

            // 先抄一份清单再改，边遍历边删会炸
            if (bag != null)
            {
                var snapshot = new List<KeyValuePair<string, int>>();
                foreach (var kv in bag.All) snapshot.Add(new KeyValuePair<string, int>(kv.Key, kv.Value));

                for (int i = 0; i < snapshot.Count; i++)
                {
                    string id = snapshot[i].Key;
                    int have = snapshot[i].Value;
                    if (have <= 0) continue;

                    // 四舍五入（.5 进位）：9 件 × 0.66 = 5.94 → 丢 6；10 件 × 0.5 = 丢 5
                    int lose = (int)Math.Round(have * rate, MidpointRounding.AwayFromZero);
                    if (lose <= 0) lose = 1;      // 至少丢一个，不然死一次跟没死一样
                    if (lose > have) lose = have;

                    float unit = WeightOf(bag, id);
                    if (bag.TryRemove(id, lose))
                    {
                        r.LostKinds++;
                        r.LostItems += lose;
                        r.LostWeight += unit * lose;
                        r.Lost.Add(new KeyValuePair<string, int>(id, lose));
                    }
                }
            }

            if (player != null)
            {
                // v39：外伤带过去（疼着醒），感染砍一半（躺了一阵，先压一压）
                player.Restore(_reviveVitals, _reviveVitals, _reviveVitals, _reviveVitals, _reviveHealth,
                               player.Wound, player.Infection * 0.5f);
            }

            r.Summary = atBase
                ? "在据点醒过来：丢了 " + r.LostItems + " 件（" + r.LostWeight.ToString("0.#") + " 公斤），躺了一整天"
                : "在原地醒过来：丢了 " + r.LostItems + " 件（" + r.LostWeight.ToString("0.#") + " 公斤），附近的东西还在";

            return r;
        }

        /// 背包里单件的重量：用"总重 / 件数"反推太脏，直接用背包自己的称
        static float WeightOf(Inventory bag, string id)
        {
            // Inventory 没有暴露单件重量，这里用 1 件试算差：加一次再删，代价小且准确
            int have = bag.Count(id);
            if (have <= 0) return 0f;
            float before = bag.CurrentWeight;
            if (!bag.TryRemove(id, 1)) return 0f;
            float after = bag.CurrentWeight;
            bag.TryAdd(id, 1);
            return before - after;
        }

        static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }
    }
}
