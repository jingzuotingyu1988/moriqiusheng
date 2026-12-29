// ============================================================
// 【域】Sim/Region   【锁】L1 未锁定（v27 新建）
// 职责：跑商的代价。跨区不是瞬移——按背的货算运费，路上一整天的开销照跑。
// 对外接口：ITravelSystem
// 规矩：纯 C#（不许 using UnityEngine）；数字全部来自 travel.json；
//       只报价、不改钱不改区域，扣钱和过天由 GameBootstrap 做。
// ============================================================
using System;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Region
{
    /// 一次跨区的价目：走几天、多少钱、背了几公斤
    public class TravelQuote
    {
        public string FromId;
        public string ToId;
        public string FromName;
        public string ToName;
        public int Days;
        public int Fee;
        public float Weight;
    }

    public interface ITravelSystem
    {
        TravelConfig Cfg { get; }
        /// 报个价：从哪到哪，背包里有多少货
        TravelQuote Quote(string fromId, string toId, string fromName, string toName, Inventory bag);
        /// 钱够不够
        bool CanAfford(int cash, TravelQuote q);
    }

    public class TravelSystem : ITravelSystem
    {
        readonly TravelConfig _cfg;

        public TravelSystem(TravelConfig cfg)
        {
            _cfg = cfg ?? new TravelConfig();
        }

        public TravelConfig Cfg { get { return _cfg; } }

        public TravelQuote Quote(string fromId, string toId, string fromName, string toName, Inventory bag)
        {
            var q = new TravelQuote();
            q.FromId = fromId;
            q.ToId = toId;
            q.FromName = fromName;
            q.ToName = toName;
            q.Weight = bag != null ? bag.CurrentWeight : 0f;
            q.Days = _cfg.DaysPerHop < 1 ? 1 : _cfg.DaysPerHop;

            float baseFee = _cfg.BaseFee < 0f ? 0f : _cfg.BaseFee;
            float perKg = _cfg.FeePerKg < 0f ? 0f : _cfg.FeePerKg;
            double raw = baseFee + perKg * q.Weight;
            int fee = (int)Math.Ceiling(raw - 0.0001f);
            if (fee < 0) fee = 0;
            q.Fee = fee;
            return q;
        }

        public bool CanAfford(int cash, TravelQuote q)
        {
            return q != null && cash >= q.Fee;
        }
    }

    /// travel.json 的形状
    [Serializable]
    public class TravelConfig
    {
        // 走一趟要几天（每多一天就多结算一轮工资和据点开销）
        public int DaysPerHop = 1;
        // 固定起步价（车、油、人情）
        public float BaseFee = 5f;
        // 每公斤货的运费
        public float FeePerKg = 0.35f;
    }
}
