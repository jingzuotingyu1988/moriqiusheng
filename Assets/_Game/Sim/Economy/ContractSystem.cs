
// ============================================================
// 【域】Sim/Economy   【锁】新建区，未锁定（v1.0.6 公告板收购单）
// 职责：有人主动出价收东西——比市价高、限期几天、过期作废。
//       给仓库里攒着卖不掉的货一个出口。
// 规矩：纯 C#（不许 using UnityEngine）；单子按"区域 + 出单日"算出来，不存盘；
//       只有"哪张已经交过了"要存（否则读档能重复交货）。
// 一功能一文件：缺货榜/招工榜还是 BulletinSystem 的事，这里只管收购单。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Data.Runtime;

namespace Game.Sim.Economy
{
    /// 一张收购单
    public class Contract
    {
        public string Id;            // 区域-出单日-0，拿来判"交过没有"
        public string ItemId;
        public int Count;
        public int UnitPrice;        // 单价（比市价高）
        public int BornDay;          // 出单那天
        public int DeadlineDay;      // 这天过后作废（含这天还能交）
        public string Requester;     // 谁要的

        public int Total { get { return Count * UnitPrice; } }

        public int DaysLeft(int day)
        {
            int d = DeadlineDay - day;
            return d < 0 ? 0 : d;
        }
    }

    public interface IContractSystem
    {
        int Slots { get; }        // 板上同时最多几张
        int DaysAlive { get; }    // 单子活几天（含出单当日）

        /// 现在能交的单（已交过的自动剔除、过期的自动剔除）
        List<Contract> Open(string regionId, int day, IMarketSystem market, ICollection<string> done);
        bool CanDeliver(Contract c, Inventory store, out string why);
        bool Deliver(Contract c, Inventory store, Wallet w, ICollection<string> done, out string line);
        /// 清掉早就过期的单号，别让存档越滚越大
        void Prune(ICollection<string> done, int day);
    }

    public class ContractSystem : IContractSystem
    {
        public const int DefaultSlots = 3;
        public const int DefaultDaysAlive = 3;

        /// 单价比市价高多少（上限，实际在 1.3~1.8 之间随机）
        public const float MarkupLow = 1.3f;
        public const float MarkupHigh = 1.8f;

        readonly int _slots;
        readonly int _daysAlive;

        static readonly string[] Requesters =
        {
            "南街饭馆", "老赵车行", "街口诊所", "守夜人", "过路商队", "楼上那户"
        };

        public ContractSystem(int slots, int daysAlive)
        {
            _slots = slots < 1 ? 1 : slots;
            _daysAlive = daysAlive < 1 ? 1 : daysAlive;
        }

        public ContractSystem() : this(DefaultSlots, DefaultDaysAlive) { }

        public int Slots { get { return _slots; } }
        public int DaysAlive { get { return _daysAlive; } }

        /// 每天出 1 张新单，板上保留最近 N 天出的（N = slots 与 daysAlive 取小）
        public List<Contract> Open(string regionId, int day, IMarketSystem market, ICollection<string> done)
        {
            var list = new List<Contract>();
            if (market == null || string.IsNullOrEmpty(regionId)) return list;

            var items = CollectItems(market);
            if (items.Count == 0) return list;

            int span = _slots < _daysAlive ? _slots : _daysAlive;
            for (int back = 0; back < span; back++)
            {
                int born = day - back;
                if (born < 0) continue;

                var c = MakeOne(regionId, born, items, market, done);
                if (c == null) continue;
                list.Add(c);
            }

            // 快到期的排前面
            list.Sort(delegate (Contract a, Contract b) { return a.DeadlineDay.CompareTo(b.DeadlineDay); });
            return list;
        }

        Contract MakeOne(string regionId, int bornDay, List<ShopOfferId> items, IMarketSystem market, ICollection<string> done)
        {
            string id = regionId + "-" + bornDay + "-0";
            if (done != null && done.Contains(id)) return null;

            var rng = new Random(SeedOf(regionId, bornDay));

            ShopOfferId pick = items[rng.Next(0, items.Count)];
            int basePrice = market.PriceOf(pick.ShopId, pick.ItemId);
            if (basePrice <= 0) return null;                  // 这家今天不收这件，跳过

            float mark = MarkupLow + (float)rng.NextDouble() * (MarkupHigh - MarkupLow);

            var c = new Contract();
            c.Id = id;
            c.ItemId = pick.ItemId;
            c.Count = 2 + rng.Next(0, 4);                     // 2~5 件
            c.UnitPrice = (int)(basePrice * mark + 0.5f);
            if (c.UnitPrice < basePrice + 1) c.UnitPrice = basePrice + 1;   // 至少比市价贵 1 块
            c.BornDay = bornDay;
            c.DeadlineDay = bornDay + _daysAlive - 1;
            c.Requester = Requesters[rng.Next(0, Requesters.Length)];
            return c;
        }

        static int SeedOf(string regionId, int day)
        {
            int h = 17;
            if (regionId != null)
                for (int i = 0; i < regionId.Length; i++) h = h * 31 + regionId[i];
            if (h < 0) h = -h;
            return (h % 100000) * 1000 + day;
        }

        struct ShopOfferId
        {
            public string ShopId;
            public string ItemId;
        }

        static List<ShopOfferId> CollectItems(IMarketSystem market)
        {
            var list = new List<ShopOfferId>();
            var shops = market.Shops;
            if (shops == null) return list;

            for (int s = 0; s < shops.Count; s++)
            {
                var shop = shops[s];
                if (shop == null || shop.Offers == null) continue;
                for (int o = 0; o < shop.Offers.Count; o++)
                {
                    var offer = shop.Offers[o];
                    if (offer == null || string.IsNullOrEmpty(offer.ItemId)) continue;

                    ShopOfferId one;
                    one.ShopId = shop.Id;
                    one.ItemId = offer.ItemId;
                    list.Add(one);
                }
            }
            return list;
        }

        public bool CanDeliver(Contract c, Inventory store, out string why)
        {
            why = "";
            if (c == null) { why = "没有这张单"; return false; }
            if (store == null) { why = "仓库不可用"; return false; }

            int have = store.Count(c.ItemId);
            if (have < c.Count) { why = "仓库只有 " + have + " 件，要 " + c.Count + " 件"; return false; }
            return true;
        }

        public bool Deliver(Contract c, Inventory store, Wallet w, ICollection<string> done, out string line)
        {
            line = "";
            string why;
            if (!CanDeliver(c, store, out why)) { line = why; return false; }
            if (w == null) { line = "钱包不可用"; return false; }

            if (!store.TryRemove(c.ItemId, c.Count)) { line = "货没扣掉（数量不对）"; return false; }
            w.Cash += c.Total;

            if (done != null && !string.IsNullOrEmpty(c.Id)) done.Add(c.Id);

            line = c.Requester + " 收走 " + c.Count + " 件，给 " + c.Total + " 元";
            return true;
        }

        public void Prune(ICollection<string> done, int day)
        {
            if (done == null || done.Count == 0) return;

            var drop = new List<string>();
            foreach (var id in done)
            {
                if (string.IsNullOrEmpty(id)) { drop.Add(id); continue; }

                // id 形如 "城区-12-0"，取中间那段当出单日
                int last = id.LastIndexOf('-');
                if (last <= 0) { drop.Add(id); continue; }
                int mid = id.LastIndexOf('-', last - 1);
                if (mid <= 0) { drop.Add(id); continue; }

                string dayStr = id.Substring(mid + 1, last - mid - 1);
                int born;
                if (!int.TryParse(dayStr, out born)) { drop.Add(id); continue; }
                if (born < day - 30) drop.Add(id);
            }
            for (int i = 0; i < drop.Count; i++) done.Remove(drop[i]);
        }
    }
}
