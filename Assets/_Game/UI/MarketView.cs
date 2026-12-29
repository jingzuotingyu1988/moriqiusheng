// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：集市页（第 8 页签）。三家店收什么、今天什么价；居民上岗与入职考核。
// 规矩：只读 GameBootstrap 的公开状态 + 调它的公开动作，不许直接改钱和数据。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Core.Config;

namespace Game.UI
{
    public static class MarketView
    {
        const float RowH = 26f;

        public static void Draw(UiRoot root, Rect area, GameBootstrap b)
        {
            DrawHeader(root, area, b);

            Rect body = new Rect(area.x + 10f, area.y + 52f, area.width - 20f, area.height - 62f);
            float leftW = body.width * 0.56f;
            Rect left = new Rect(body.x, body.y, leftW, body.height);
            Rect right = new Rect(body.x + leftW + 8f, body.y, body.width - leftW - 8f, body.height);

            DrawShops(root, left, b);
            DrawStaff(root, right, b);

            if (root.Quiz != null && root.Quiz.Count > 0) DrawQuiz(root, area, b);
        }

        // ---------------- 顶部：钱 ----------------

        static void DrawHeader(UiRoot root, Rect area, GameBootstrap b)
        {
            Rect bar = new Rect(area.x + 10f, area.y + 8f, area.width - 20f, 38f);
            UiTheme.Fill(bar, new Color(0.09f, 0.10f, 0.12f, 1f));
            UiTheme.Frame(bar, b.Debt > 0 ? UiTheme.Bad : UiTheme.Line);

            UiTheme.Label(new Rect(bar.x + 12f, bar.y + 9f, 130f, 20f), "现金 " + b.Cash + " 元", 15, UiTheme.Accent);

            string wageText = "今日工资 " + b.DailyWage + "　带回 " + b.DailyIncome;
            UiTheme.Label(new Rect(bar.x + 150f, bar.y + 11f, 230f, 18f), wageText, 12, UiTheme.Dim);

            if (b.Debt > 0)
            {
                UiTheme.Label(new Rect(bar.x + 370f, bar.y + 11f, 200f, 18f),
                    "欠薪 " + b.Debt + " 元（第 " + b.ArrearsDays + " 天）", 12, UiTheme.Bad);
                if (UiTheme.Button(new Rect(bar.xMax - 130f, bar.y + 5f, 118f, 28f), "补发欠薪",
                        new Color(0.30f, 0.24f, 0.16f)))
                    b.PayArrearsNow();
            }
            else
            {
                UiTheme.Label(new Rect(bar.x + 370f, bar.y + 11f, 200f, 18f), "没有欠薪", 12, UiTheme.Good);
            }
        }

        // ---------------- 左：三家店 ----------------

        static void DrawShops(UiRoot root, Rect area, GameBootstrap b)
        {
            UiTheme.Fill(area, new Color(0.09f, 0.10f, 0.12f, 1f));
            UiTheme.Frame(area, UiTheme.Line);
            UiTheme.Label(new Rect(area.x + 12f, area.y + 8f, area.width - 24f, 20f),
                "收购站 · " + (b.Market != null ? b.Market.CurrentRegionName : "") +
                "（当天越卖越便宜，隔天回价；两边价不一样，哪边高往哪边卖）", 12, UiTheme.Accent);

            var shops = b.Market != null ? b.Market.Shops : null;
            if (shops == null || shops.Count == 0)
            {
                UiTheme.Label(new Rect(area.x + 12f, area.y + 34f, area.width - 24f, 20f),
                    "没有店铺配置（economy.json）", 13, UiTheme.Bad);
                return;
            }

            Rect scroll = new Rect(area.x + 8f, area.y + 32f, area.width - 16f, area.height - 40f);
            float contentH = 0f;
            for (int i = 0; i < shops.Count; i++) contentH += 24f + shops[i].Offers.Count * RowH + 12f;

            root.MarketScroll = GUI.BeginScrollView(scroll, root.MarketScroll,
                new Rect(0f, 0f, scroll.width - 20f, contentH + 8f));

            float y = 4f;
            for (int i = 0; i < shops.Count; i++)
            {
                y = DrawShop(b, shops[i], y, scroll.width - 24f);
            }

            GUI.EndScrollView();
        }

        static float DrawShop(GameBootstrap b, ShopDef shop, float y, float w)
        {
            UiTheme.Label(new Rect(4f, y, 200f, 20f), shop.Name, 14, UiTheme.Text);
            UiTheme.Label(new Rect(120f, y + 2f, w - 130f, 18f), shop.Desc, 11, UiTheme.Dim);
            y += 24f;

            for (int k = 0; k < shop.Offers.Count; k++)
            {
                var offer = shop.Offers[k];
                int price = b.Market.PriceOf(shop.Id, offer.ItemId);
                int basePrice = b.Market.BasePriceOf(shop.Id, offer.ItemId);
                int have = b.Bag.Count(offer.ItemId);

                Rect row = new Rect(4f, y, w, RowH - 4f);
                UiTheme.Fill(row, new Color(0.12f, 0.13f, 0.15f, 1f));
                UiTheme.Frame(row, UiTheme.Line);

                UiTheme.Label(new Rect(row.x + 6f, row.y + 2f, 120f, 18f), b.DisplayName(offer.ItemId), 12, UiTheme.Text);

                bool sellsItem = b.ShopSellsItem(shop.Id, offer.ItemId);       // v0.54：摆不摆这件货
                int stockLeft = b.ShopStock(shop.Id, offer.ItemId);
                int stockTotal = b.ShopStockTotal(shop.Id, offer.ItemId);
                int buyPrice = b.BuyPriceOf(shop.Id, offer.ItemId);
                bool sells = sellsItem && stockLeft > 0;
                string priceText = sellsItem ? ("收 " + price + " / 卖 " + buyPrice) : (price + " 元");
                Color priceColor = price < basePrice ? UiTheme.Bad : UiTheme.Dim;
                UiTheme.Label(new Rect(row.x + 120f, row.y + 2f, 70f, 18f), priceText, 12, priceColor);

                // v0.58：本地特产标一下——满地都是的东西别指望卖上价
                string localTag = b.ShopLocalTag(shop.Id, offer.ItemId);
                if (!string.IsNullOrEmpty(localTag))
                    UiTheme.Label(new Rect(row.x + 152f, row.y + 2f, 16f, 18f), localTag, 11,
                        localTag == "土" ? UiTheme.Dim : UiTheme.Good);

                UiTheme.Label(new Rect(row.x + 190f, row.y + 2f, 70f, 18f),
                    "背包 " + have, 11, have > 0 ? UiTheme.Text : UiTheme.Dim);

                // v24：邻区参考价，比本区高就标绿——这就是跑商的理由
                string otherId = b.Market.OtherRegionId;
                if (!string.IsNullOrEmpty(otherId) && w > 560f)   // v0.53：窄窗口不画邻区价，免得跟"买"按钮挤在一起
                {
                    int otherPrice = b.Market.PriceIn(otherId, shop.Id, offer.ItemId);
                    if (otherPrice > 0)
                    {
                        UiTheme.Label(new Rect(row.xMax - 300f, row.y + 2f, 84f, 18f),
                            b.Market.RegionName(otherId) + " " + otherPrice + " 元", 11,
                            otherPrice > price ? UiTheme.Good : UiTheme.Dim);
                    }
                }

                // v0.53：这家店卖给你的东西，给"买 1 / 买 5"
                if (sells)
                {
                    bool afford = b.Cash >= buyPrice && stockLeft > 0;
                    bool old = GUI.enabled;
                    GUI.enabled = afford;
                    if (UiTheme.Button(new Rect(row.xMax - 210f, row.y + 2f, 44f, 18f), "买1", new Color(0.20f, 0.22f, 0.28f), 11))
                        b.BuyFromShop(shop.Id, offer.ItemId, 1);
                    if (UiTheme.Button(new Rect(row.xMax - 162f, row.y + 2f, 44f, 18f), "买5", new Color(0.20f, 0.22f, 0.28f), 11))
                        b.BuyFromShop(shop.Id, offer.ItemId, 5);
                    GUI.enabled = old;
                }

                if (have > 0)
                {
                    if (UiTheme.Button(new Rect(row.xMax - 108f, row.y + 2f, 50f, 18f), "卖 1", new Color(0.20f, 0.26f, 0.22f), 11))
                        b.SellToShop(shop.Id, offer.ItemId, 1);

                    if (UiTheme.Button(new Rect(row.xMax - 54f, row.y + 2f, 50f, 18f), "全卖", new Color(0.20f, 0.24f, 0.22f), 11))
                        b.SellToShop(shop.Id, offer.ItemId, have);
                }
                else
                {
                    UiTheme.Label(new Rect(row.xMax - 108f, row.y + 2f, 104f, 18f), "背包里没有", 11, UiTheme.Dim, TextAnchor.MiddleRight);
                }

                y += RowH;
            }

            return y + 12f;
        }

        // ---------------- 右：居民与考核 ----------------

        static void DrawStaff(UiRoot root, Rect area, GameBootstrap b)
        {
            UiTheme.Fill(area, new Color(0.09f, 0.10f, 0.12f, 1f));
            UiTheme.Frame(area, UiTheme.Line);
            UiTheme.Label(new Rect(area.x + 12f, area.y + 8f, area.width - 24f, 20f),
                "派工与入职考核（答对 " + b.JobTest.PassTier2 + " 题二级，" + b.JobTest.PassTier3 + " 题三级）", 12, UiTheme.Accent);

            if (b.Base.Residents.Count == 0)
            {
                UiTheme.Label(new Rect(area.x + 12f, area.y + 36f, area.width - 24f, 20f),
                    "还没有人（据点页可以收编）", 12, UiTheme.Dim);
                return;
            }

            Rect scroll = new Rect(area.x + 8f, area.y + 32f, area.width - 16f, area.height - 40f);
            float contentH = b.Base.Residents.Count * 66f + 8f;
            root.StaffScroll = GUI.BeginScrollView(scroll, root.StaffScroll,
                new Rect(0f, 0f, scroll.width - 20f, contentH));

            float y = 4f;
            for (int i = 0; i < b.Base.Residents.Count; i++)
            {
                var r = b.Base.Residents[i];
                var job = b.Colony.JobDef(r.Job);
                string jobName = job != null ? job.Name : r.Job;

                Rect row = new Rect(0f, y, scroll.width - 24f, 62f);
                UiTheme.Fill(row, new Color(0.12f, 0.13f, 0.15f, 1f));
                UiTheme.Frame(row, b.Debt > 0 ? new Color(0.34f, 0.24f, 0.22f) : UiTheme.Line);

                UiTheme.Label(new Rect(row.x + 6f, row.y + 3f, row.width - 12f, 18f),
                    r.Name + "　" + jobName + "　" + GameBootstrap.TierName(r.Tier) +
                    (r.Efficiency < 1f ? "　(怠工)" : ""), 12, r.Efficiency < 1f ? UiTheme.Bad : UiTheme.Text);

                UiTheme.Label(new Rect(row.x + 6f, row.y + 23f, row.width - 12f, 16f),
                    b.ResidentMoneyText(r), 11, UiTheme.Dim);

                // 三个行业的上岗按钮（点了先考核）
                float bw = (row.width - 12f) / 3f;
                float by = row.yMax - 22f;
                JobButton(root, b, i, "factory", "工厂", new Rect(row.x + 4f, by, bw - 6f, 18f));
                JobButton(root, b, i, "restaurant", "饭店", new Rect(row.x + 4f + bw, by, bw - 6f, 18f));
                JobButton(root, b, i, "clerk", "摊档", new Rect(row.x + 4f + bw * 2f, by, bw - 6f, 18f));

                y += 66f;
            }

            GUI.EndScrollView();
        }

        static void JobButton(UiRoot root, GameBootstrap b, int residentIndex, string jobId, string label, Rect r)
        {
            var def = b.Colony.JobDef(jobId);
            if (def == null) return;

            bool already = b.Base.Residents[residentIndex].Job == jobId;
            Color tint = already ? new Color(0.22f, 0.28f, 0.22f) : new Color(0.18f, 0.20f, 0.26f);

            if (UiTheme.Button(r, already ? label + "·在岗" : label + "·考核", tint, 11))
            {
                if (already)
                {
                    ToastLog.Push("已经在这个岗位上了");
                    return;
                }
                StartQuiz(root, b, residentIndex, jobId);
            }
        }

        static void StartQuiz(UiRoot root, GameBootstrap b, int residentIndex, string jobId)
        {
            var def = b.Colony.JobDef(jobId);
            if (def == null || root == null) return;

            var paper = b.JobTest.Pick(def.TestTag, System.Environment.TickCount + residentIndex);
            if (paper == null || paper.Count == 0)
            {
                ToastLog.Push("这个行业还没出题（economy.json 的 Quiz）");
                return;
            }

            root.Quiz = paper;
            root.QuizJobId = jobId;
            root.QuizResident = residentIndex;
            root.QuizIndex = 0;
            root.QuizCorrect = 0;
        }

        // ---------------- 考核弹窗 ----------------

        static void DrawQuiz(UiRoot root, Rect area, GameBootstrap b)
        {
            UiTheme.Fill(area, UiTheme.DimBg);

            float w = 520f;
            float h = 300f;
            Rect box = new Rect(area.x + (area.width - w) * 0.5f, area.y + (area.height - h) * 0.5f, w, h);
            UiTheme.Fill(box, UiTheme.Panel);
            UiTheme.Frame(box, UiTheme.Accent);

            var def = b.Colony.JobDef(root.QuizJobId);
            string jobName = def != null ? def.Name : root.QuizJobId;

            if (root.QuizIndex >= root.Quiz.Count)
            {
                DrawQuizResult(root, box, b, jobName);
                return;
            }

            QuizQuestionDef q = root.Quiz[root.QuizIndex];

            UiTheme.Label(new Rect(box.x + 20f, box.y + 14f, box.width - 40f, 22f),
                "入职考核 · " + jobName + "　第 " + (root.QuizIndex + 1) + "/" + root.Quiz.Count + " 题", 14, UiTheme.Accent);

            UiTheme.Label(new Rect(box.x + 20f, box.y + 48f, box.width - 40f, 60f), q.Q, 14, UiTheme.Text);

            string[] opts = { "A. " + q.A, "B. " + q.B, "C. " + q.C };
            for (int i = 0; i < 3; i++)
            {
                Rect r = new Rect(box.x + 20f, box.y + 112f + i * 44f, box.width - 40f, 36f);
                if (UiTheme.Button(r, opts[i], new Color(0.18f, 0.20f, 0.24f)))
                {
                    if (i == q.Answer) root.QuizCorrect++;
                    root.QuizIndex++;
                }
            }

            UiTheme.Label(new Rect(box.x + 20f, box.yMax - 28f, box.width - 40f, 18f),
                "答错不扣钱，只是等级低一点", 11, UiTheme.Dim, TextAnchor.MiddleCenter);
        }

        static void DrawQuizResult(UiRoot root, Rect box, GameBootstrap b, string jobName)
        {
            int tier = b.JobTest.TierOf(root.QuizCorrect);

            UiTheme.Label(new Rect(box.x + 20f, box.y + 20f, box.width - 40f, 26f),
                "考完了：" + root.Quiz.Count + " 题答对 " + root.QuizCorrect + " 题", 15, UiTheme.Text);

            Color tierColor = tier >= 3 ? UiTheme.Good : (tier == 2 ? UiTheme.Accent : UiTheme.Dim);
            UiTheme.Label(new Rect(box.x + 20f, box.y + 60f, box.width - 40f, 26f),
                "评定：" + GameBootstrap.TierName(tier), 16, tierColor);

            // 先算一遍，让玩家看到这个人上岗后能挣多少
            string preview = "";
            if (root.QuizResident >= 0 && root.QuizResident < b.Base.Residents.Count)
            {
                var r = b.Base.Residents[root.QuizResident];
                int oldTier = r.Tier;
                float oldEff = r.Efficiency;
                r.Tier = tier;
                preview = r.Name + " 上岗后：" + b.ResidentMoneyText(r);
                r.Tier = oldTier;
                r.Efficiency = oldEff;
            }
            UiTheme.Label(new Rect(box.x + 20f, box.y + 96f, box.width - 40f, 20f), preview, 12, UiTheme.Dim);

            bool can = root.QuizResident >= 0 && root.QuizResident < b.Base.Residents.Count;

            if (can && UiTheme.Button(new Rect(box.x + 20f, box.yMax - 70f, (box.width - 52f) * 0.6f, 40f),
                    "就这样上岗", new Color(0.20f, 0.30f, 0.22f)))
            {
                b.AssignPaidJob(root.QuizResident, root.QuizJobId, tier);
                root.Quiz.Clear();
            }

            if (UiTheme.Button(new Rect(box.x + 20f + (box.width - 52f) * 0.6f + 12f, box.yMax - 70f,
                    (box.width - 52f) * 0.4f, 40f), "再考一次", new Color(0.22f, 0.22f, 0.28f)))
            {
                root.Quiz = b.JobTest.Pick(JobTag(b, root.QuizJobId), System.Environment.TickCount);
                root.QuizIndex = 0;
                root.QuizCorrect = 0;
            }

            if (UiTheme.Button(new Rect(box.xMax - 76f, box.y + 12f, 56f, 26f), "关", new Color(0.32f, 0.18f, 0.18f), 12))
                root.Quiz.Clear();
        }

        static string JobTag(GameBootstrap b, string jobId)
        {
            var def = b.Colony.JobDef(jobId);
            return def != null ? def.TestTag : "";
        }
    }
}
