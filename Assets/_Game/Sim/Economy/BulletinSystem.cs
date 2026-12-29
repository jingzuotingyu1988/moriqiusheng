// ============================================================
// 【域】Sim/Economy   【锁】L1 未锁定（v30 新建）
// 职责：公告板。两件事：本区缺什么货（跟邻区比谁给价高）、哪个岗位缺人。
// 对外接口：IBulletinSystem
// 规矩：纯 C#（不许 using UnityEngine）；只读行情和岗位，不改钱不改人；
//       真正派工由 GameBootstrap 调 Colony.AssignJob。
// ============================================================
using System;
using System.Collections.Generic;
using Game.Core.Config;
using Game.Data.Runtime;
using Game.Sim.Colony;

namespace Game.Sim.Economy
{
    /// 一条收购缺口：这件东西本区比邻区给得多
    public class DemandLine
    {
        public string ItemId;
        public string ShopId;
        public string ShopName;
        public int Price;         // 本区价
        public int OtherPrice;    // 邻区价（没有 = 0）
        public int Diff;          // 差价（正数 = 本区更贵）
    }

    /// 一条招工：这个岗位缺几个人
    public class JobPosting
    {
        public string JobId;
        public string Name;
        public int Have;
        public int Need;
        public int Short;
        public int Wage;
        public int IncomePerDay;
        public bool NeedQuiz;     // 上班岗位（要先去集市页考核）

        public bool Hiring { get { return Short > 0; } }
    }

    public interface IBulletinSystem
    {
        /// 本区缺货榜：按本区收购价从高到低，最多 top 条
        List<DemandLine> Demands(IMarketSystem market, List<RegionDef> regions, string currentRegionId, int top);
        /// 招工榜：所有岗位（待业排在最后），缺人的 Short > 0
        List<JobPosting> Jobs(IColonySystem colony, BaseState baseState);
    }

    public class BulletinSystem : IBulletinSystem
    {
        public List<DemandLine> Demands(IMarketSystem market, List<RegionDef> regions, string currentRegionId, int top)
        {
            var list = new List<DemandLine>();
            if (market == null || regions == null || string.IsNullOrEmpty(currentRegionId)) return list;

            string otherId = "";
            for (int i = 0; i < regions.Count; i++)
                if (regions[i] != null && regions[i].Id != currentRegionId) { otherId = regions[i].Id; break; }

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

                    int price = market.PriceIn(currentRegionId, shop.Id, offer.ItemId);
                    if (price <= 0) continue;

                    int other = string.IsNullOrEmpty(otherId) ? 0 : market.PriceIn(otherId, shop.Id, offer.ItemId);

                    var line = new DemandLine();
                    line.ItemId = offer.ItemId;
                    line.ShopId = shop.Id;
                    line.ShopName = shop.Name;
                    line.Price = price;
                    line.OtherPrice = other;
                    line.Diff = other > 0 ? price - other : 0;
                    list.Add(line);
                }
            }

            // 只留"本区确实值钱"的：先按差价，再按价格
            list.Sort(delegate (DemandLine a, DemandLine b)
            {
                if (a.Diff != b.Diff) return b.Diff.CompareTo(a.Diff);
                return b.Price.CompareTo(a.Price);
            });

            if (top > 0 && list.Count > top) list.RemoveRange(top, list.Count - top);
            return list;
        }

        public List<JobPosting> Jobs(IColonySystem colony, BaseState baseState)
        {
            var list = new List<JobPosting>();
            if (colony == null || colony.AllJobs == null) return list;

            for (int i = 0; i < colony.AllJobs.Count; i++)
            {
                var def = colony.AllJobs[i];
                if (def == null || string.IsNullOrEmpty(def.Id)) continue;
                // 待业不是岗位，别挂在招工榜上
                if (def.Id == ColonySystem.JobIdle) continue;

                var p = new JobPosting();
                p.JobId = def.Id;
                p.Name = def.Name;
                p.Wage = def.Wage;
                p.IncomePerDay = def.IncomePerDay;
                p.NeedQuiz = !string.IsNullOrEmpty(def.TestTag);
                p.Need = def.Need < 0 ? 0 : def.Need;
                p.Have = baseState != null ? colony.CountInJob(baseState, def.Id) : 0;
                p.Short = p.Need - p.Have;
                if (p.Short < 0) p.Short = 0;
                list.Add(p);
            }

            // 缺得多的排前面；不缺的按工资从低到高（省钱）
            list.Sort(delegate (JobPosting a, JobPosting b)
            {
                if (a.Short != b.Short) return b.Short.CompareTo(a.Short);
                return a.Wage.CompareTo(b.Wage);
            });
            return list;
        }
    }
}
