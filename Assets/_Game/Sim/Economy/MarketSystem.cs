// ============================================================
// 【域】Sim/Economy   【锁】L1 未锁定
// 职责：集市。三家店按期收购背包里的东西，当天越卖越便宜，隔天回价。
//       v24：按区域分行情——同一件东西在两片区域卖价不同，跑商才有意义。
// 对外接口：IMarketSystem
// 规矩：纯 C#（不许 using UnityEngine）；价格全部来自 economy.json；
//       只管算钱和扣货，钱记在 Wallet 里，由调用方写入。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Economy
{
    public interface IMarketSystem
    {
        /// 当前区域的店铺表
        List<ShopDef> Shops { get; }
        /// 所有配了行情的区域（界面用来比较邻区价）
        List<RegionMarketDef> Regions { get; }
        /// 当前在哪片区域的行情里（没配就是空串）
        string CurrentRegionId { get; }
        string CurrentRegionName { get; }
        /// 邻区 id（只有两片区域时就是另一片；不看就不给）
        string OtherRegionId { get; }
        /// 切区域时由 GameBootstrap 调
        void SetRegion(string regionId);
        /// 区域显示名（缺 Name 就返回 id）
        string RegionName(string regionId);

        ShopDef Shop(string shopId);
        /// 今天这一件还能卖多少钱（已经掉过价）
        int PriceOf(string shopId, string itemId);
        /// 指定区域的价格（比价用，不影响任何计数）
        int PriceIn(string regionId, string shopId, string itemId);
        /// 原始价，界面用来说明"跌了多少"
        int BasePriceOf(string shopId, string itemId);
        int SoldToday(string shopId, string itemId);
        /// v0.53：这家店这件东西卖不卖给你
        bool CanBuy(string shopId, string itemId);
        /// v0.54：今天还剩几件可买（到货量 - 今天已经买走的）
        int StockLeft(string shopId, string itemId);
        /// v0.55：这件货当前缺到什么程度（0 满货 - 1 卖空）
        float ScarcityOf(string shopId, string itemId);
        /// v0.54：这家店摆不摆这件货（不看今天还剩多少）
        bool SellsItem(string shopId, string itemId);
        /// v0.54：今天的到货量（界面写"存 3/20"用）
        int StockOf(string shopId, string itemId);
        /// v0.53：买入单价（0 = 这家店不卖）
        int BuyPriceOf(string shopId, string itemId);
        /// v0.53：买货：扣钱、进背包，返回花掉的钱（0 = 没成交）
        int Buy(string shopId, Inventory bag, string itemId, int count, Wallet wallet, out string msg);
        /// v0.58：本地特产标签（"土"/"缺"/空）
        string LocalTag(string itemId);
        /// v0.58：本地特产乘子（收购 / 买入）
        float LocalSellMul(string itemId);
        float LocalBuyMul(string itemId);

        /// 卖货：从背包扣货，返回成交金额（0 = 没成交）
        int Sell(string shopId, Inventory bag, string itemId, int count, out string msg);
        /// 过一天：价格回满
        void NewDay();
        /// 存档
        void SaveTo(List<string> keys, List<int> counts);
        /// v0.54：今天买走的量（库存接着算）
        void SaveBoughtTo(List<string> keys, List<int> counts);
        void LoadBoughtFrom(List<string> keys, List<int> counts);
        void LoadFrom(List<string> keys, List<int> counts);
    }

    public class MarketSystem : IMarketSystem
    {
        readonly EconomyConfig _cfg;
        // key = regionId|shopId|itemId（v24 起带区域，各区域各算各的）
        readonly Dictionary<string, int> _sold = new Dictionary<string, int>();
        readonly Dictionary<string, int> _bought = new Dictionary<string, int>();   // v0.54：今天从每家店买走多少
        string _regionId = "";

        public MarketSystem(EconomyConfig cfg)
        {
            _cfg = cfg ?? new EconomyConfig();
        }

        // ---------------- 区域 ----------------

        public List<RegionMarketDef> Regions
        {
            get { return _cfg.Regions ?? new List<RegionMarketDef>(); }
        }

        public string CurrentRegionId { get { return _regionId; } }

        public string CurrentRegionName { get { return RegionName(_regionId); } }

        public string OtherRegionId
        {
            get
            {
                var list = Regions;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] == null) continue;
                    if (list[i].Id != _regionId) return list[i].Id;
                }
                return "";
            }
        }

        public void SetRegion(string regionId)
        {
            _regionId = regionId ?? "";
        }

        public string RegionName(string regionId)
        {
            var list = Regions;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == null) continue;
                if (list[i].Id == regionId)
                    return string.IsNullOrEmpty(list[i].Name) ? list[i].Id : list[i].Name;
            }
            return regionId;
        }

        /// 某片区域的店铺表；区域没配就退回全局表，全局也没有就退回第一片区域
        List<ShopDef> ShopsOf(string regionId)
        {
            var list = Regions;
            if (list.Count > 0)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] == null) continue;
                    if (list[i].Id == regionId) return list[i].Shops;
                }
                return list[0] != null ? list[0].Shops : null;
            }
            return _cfg.Shops;
        }

        public List<ShopDef> Shops { get { return ShopsOf(_regionId); } }

        /// v0.58：这片区域"产什么、缺什么"的配置（没配就返回 null，价格一律按 1 倍）
        RegionMarketDef RegionIn(string regionId)
        {
            var list = Regions;
            if (list == null) return null;
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && list[i].Id == regionId) return list[i];
            return null;
        }

        public float LocalSellMul(string regionId, string itemId)
        {
            var r = RegionIn(regionId);
            return r == null ? 1f : Locality.SellMul(r.Produces, r.Needs, itemId);
        }

        public float LocalBuyMul(string regionId, string itemId)
        {
            var r = RegionIn(regionId);
            return r == null ? 1f : Locality.BuyMul(r.Produces, r.Needs, itemId);
        }

        public string LocalTag(string regionId, string itemId)
        {
            var r = RegionIn(regionId);
            return r == null ? "" : Locality.TagOf(r.Produces, r.Needs, itemId);
        }

        public float LocalSellMul(string itemId) { return LocalSellMul(_regionId, itemId); }
        public float LocalBuyMul(string itemId) { return LocalBuyMul(_regionId, itemId); }
        public string LocalTag(string itemId) { return LocalTag(_regionId, itemId); }

        // ---------------- 店铺与报价 ----------------

        public ShopDef Shop(string shopId)
        {
            return ShopIn(_regionId, shopId);
        }

        ShopDef ShopIn(string regionId, string shopId)
        {
            var shops = ShopsOf(regionId);
            if (string.IsNullOrEmpty(shopId) || shops == null) return null;
            for (int i = 0; i < shops.Count; i++)
                if (shops[i] != null && shops[i].Id == shopId) return shops[i];
            return null;
        }

        ShopOfferDef OfferOf(string regionId, string shopId, string itemId)
        {
            ShopDef shop = ShopIn(regionId, shopId);
            if (shop == null || shop.Offers == null) return null;
            for (int i = 0; i < shop.Offers.Count; i++)
            {
                var o = shop.Offers[i];
                if (o != null && o.ItemId == itemId) return o;
            }
            return null;
        }

        static string Key(string regionId, string shopId, string itemId)
        {
            return (regionId ?? "") + "|" + shopId + "|" + itemId;
        }

        public int SoldToday(string shopId, string itemId)
        {
            return SoldIn(_regionId, shopId, itemId);
        }

        int SoldIn(string regionId, string shopId, string itemId)
        {
            _sold.TryGetValue(Key(regionId, shopId, itemId), out int n);
            return n;
        }

        public int BasePriceOf(string shopId, string itemId)
        {
            var o = OfferOf(_regionId, shopId, itemId);
            return o == null ? 0 : o.Price;
        }

        public int PriceOf(string shopId, string itemId)
        {
            return PriceIn(_regionId, shopId, itemId);
        }

        /// v0.55：这件货这家店缺到什么程度（0 = 满货，1 = 卖空；没有库存概念的商品一律 0）
        /// v0.55：缺货程度（0 满货 - 1 卖空），界面标"缺货 +12%"用
        public float ScarcityOf(string regionId, string shopId, string itemId)
        {
            var o = OfferOf(regionId, shopId, itemId);
            if (o == null || !o.Sells || o.Stock <= 0) return 0f;
            _bought.TryGetValue(Key(regionId, shopId, itemId), out int got);
            float left = o.Stock - got;
            if (left < 0f) left = 0f;
            return 1f - left / o.Stock;
        }

        public int PriceIn(string regionId, string shopId, string itemId)
        {
            var o = OfferOf(regionId, shopId, itemId);
            if (o == null || o.Price <= 0) return 0;

            float factor = 1f - SoldIn(regionId, shopId, itemId) * _cfg.PriceDropPerUnit;
            float floor = _cfg.PriceFloor <= 0f ? 0.35f : _cfg.PriceFloor;
            if (factor < floor) factor = floor;

            // v0.55：店里缺货，它更愿意收（满货时系数是 1，不会压原来那口价）
            float rarity = 1f + _cfg.StockSellSwing * ScarcityOf(regionId, shopId, itemId);

            // v0.58：产地压价、缺地抬价
            float local = LocalSellMul(regionId, itemId);

            int p = (int)Math.Round(o.Price * factor * rarity * local, MidpointRounding.AwayFromZero);
            return p < 1 ? 1 : p;   // 再贱也值 1 块
        }

        // v0.53：集市终于能卖给你东西了（以前只有收购）
        public bool CanBuy(string shopId, string itemId)
        {
            var o = OfferOf(_regionId, shopId, itemId);
            if (o == null || !o.Sells || o.Price <= 0) return false;
            return StockLeft(shopId, itemId) > 0;      // v0.54：今天的货卖完就买不到了
        }

        public float ScarcityOf(string shopId, string itemId)
        {
            return ScarcityOf(_regionId, shopId, itemId);
        }

        public bool SellsItem(string shopId, string itemId)
        {
            var o = OfferOf(_regionId, shopId, itemId);
            return o != null && o.Sells && o.Price > 0;
        }

        public int StockOf(string shopId, string itemId)
        {
            var o = OfferOf(_regionId, shopId, itemId);
            return o == null || !o.Sells ? 0 : (o.Stock < 0 ? 0 : o.Stock);
        }

        public int StockLeft(string shopId, string itemId)
        {
            int total = StockOf(shopId, itemId);
            if (total <= 0) return 0;
            _bought.TryGetValue(Key(_regionId, shopId, itemId), out int got);
            int left = total - got;
            return left < 0 ? 0 : left;
        }

        public int BuyPriceOf(string shopId, string itemId)
        {
            var o = OfferOf(_regionId, shopId, itemId);
            if (o == null || !o.Sells || o.Price <= 0) return 0;
            float m = _cfg.BuyMarkup <= 0f ? 1.6f : _cfg.BuyMarkup;
            float rare = 1f + _cfg.StockBuySwing * ScarcityOf(_regionId, shopId, itemId);   // v0.55：越缺越贵
            rare *= LocalBuyMul(_regionId, itemId);                                        // v0.58：本地特产便宜、本地缺货更贵
            int p = (int)Math.Ceiling(o.Price * m * rare);
            return p < 1 ? 1 : p;
        }

        public int Buy(string shopId, Inventory bag, string itemId, int count, Wallet wallet, out string msg)
        {
            msg = "";
            if (bag == null || wallet == null || count <= 0) { msg = "数量不对"; return 0; }
            if (!CanBuy(shopId, itemId)) { msg = "这家店不卖这个"; return 0; }

            int spent = 0, done = 0;
            string note = "";
            for (int i = 0; i < count; i++)
            {
                int price = BuyPriceOf(shopId, itemId);
                if (price <= 0) { note = "这家店不卖了"; break; }
                if (StockLeft(shopId, itemId) <= 0) { note = "今天的货卖完了（明天再来）"; break; }
                if (wallet.Cash < price) { note = "钱不够（还差 " + (price - Math.Max(0, wallet.Cash)) + " 元）"; break; }

                string why;
                if (!bag.CanAdd(itemId, 1, out why)) { note = "装不下：" + why; break; }

                wallet.Cash -= price;
                if (!bag.TryAdd(itemId, 1)) { wallet.Cash += price; break; }   // 万一没进，退钱
                string bk = Key(_regionId, shopId, itemId);
                _bought.TryGetValue(bk, out int got);
                _bought[bk] = got + 1;
                spent += price;
                done++;
            }

            if (done <= 0)
            {
                msg = string.IsNullOrEmpty(note) ? "没买成" : note;
                return 0;
            }
            msg = "买了 " + done + " 件，花掉 " + spent + " 元" + (string.IsNullOrEmpty(note) ? "" : "；" + note);
            return spent;
        }

        public int Sell(string shopId, Inventory bag, string itemId, int count, out string msg)
        {
            msg = "";
            if (bag == null || count <= 0) { msg = "数量不对"; return 0; }
            if (OfferOf(_regionId, shopId, itemId) == null) { msg = "这家店不收这个"; return 0; }

            int have = bag.Count(itemId);
            if (have <= 0) { msg = "背包里没有"; return 0; }
            if (count > have) count = have;

            // 一件一件算：卖得越多单价越低，所以要逐步扣
            int total = 0;
            int done = 0;
            string k = Key(_regionId, shopId, itemId);
            for (int i = 0; i < count; i++)
            {
                int price = PriceOf(shopId, itemId);
                if (!bag.TryRemove(itemId, 1)) break;
                _sold[k] = SoldIn(_regionId, shopId, itemId) + 1;
                total += price;
                done++;
            }

            if (done <= 0) { msg = "没卖出去"; return 0; }
            msg = "卖掉 " + done + " 件，进账 " + total + " 元";
            return total;
        }

        public void NewDay()
        {
            _sold.Clear();
            _bought.Clear();     // v0.54：隔天各家重新到货
        }

        // v0.54：今天买走的量进存档（读档后库存接着算，不能刷新）
        public void SaveBoughtTo(List<string> keys, List<int> counts)
        {
            if (keys == null || counts == null) return;
            keys.Clear(); counts.Clear();
            foreach (var kv in _bought) { keys.Add(kv.Key); counts.Add(kv.Value); }
        }

        public void LoadBoughtFrom(List<string> keys, List<int> counts)
        {
            _bought.Clear();
            if (keys == null || counts == null) return;
            int n = keys.Count < counts.Count ? keys.Count : counts.Count;
            for (int i = 0; i < n; i++)
            {
                if (string.IsNullOrEmpty(keys[i])) continue;
                SplitKey(keys[i], out string region, out string shop, out string item);
                if (string.IsNullOrEmpty(region)) region = _regionId;
                _bought[Key(region, shop, item)] = counts[i];
            }
        }

        // ---------------- 存档 ----------------

        public void SaveTo(List<string> keys, List<int> counts)
        {
            if (keys == null || counts == null) return;
            keys.Clear();
            counts.Clear();
            foreach (var kv in _sold)
            {
                keys.Add(kv.Key);
                counts.Add(kv.Value);
            }
        }

        public void LoadFrom(List<string> keys, List<int> counts)
        {
            _sold.Clear();
            if (keys == null || counts == null) return;

            // 老档（v15 之前）的 key 是 shop|item，没有区域，统一算到第一片区域头上
            string fallback = Regions.Count > 0 && Regions[0] != null ? Regions[0].Id : "";

            for (int i = 0; i < keys.Count && i < counts.Count; i++)
            {
                string key = keys[i];
                if (string.IsNullOrEmpty(key)) continue;
                string region, shop, item;
                SplitKey(key, out region, out shop, out item);
                if (string.IsNullOrEmpty(shop) || string.IsNullOrEmpty(item)) continue;
                if (string.IsNullOrEmpty(region)) region = fallback;
                _sold[Key(region, shop, item)] = counts[i];
            }
        }

        /// 把 region|shop|item 拆开；只有两段时当成老格式（没有区域）
        static void SplitKey(string key, out string region, out string shop, out string item)
        {
            region = ""; shop = ""; item = "";
            int last = key.LastIndexOf('|');
            if (last <= 0 || last >= key.Length - 1) return;
            item = key.Substring(last + 1);
            int prev = key.LastIndexOf('|', last - 1);
            if (prev <= 0)
            {
                shop = key.Substring(0, last);
                return;
            }
            shop = key.Substring(prev + 1, last - prev - 1);
            region = key.Substring(0, prev);
        }
    }
}
