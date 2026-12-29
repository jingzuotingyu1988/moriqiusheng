// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.70 UGUI 集市页）
// 职责：手机版集市——左栏三家店收什么什么价（买/卖按钮够大），右栏居民派工与入职考核。
// 规矩：只读状态 + 调 b 的公开动作；钱和库存一律走 b，不许自己加减。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.UI.Ugui;

namespace Game.UI
{
    public class MarketPage : MobilePage
    {
        const float HeadH = 96f;

        RectTransform _overlay;   // 考核弹窗

        protected override string Signature()
        {
            if (_b == null) return "";
            var sb = new System.Text.StringBuilder();
            sb.Append(_b.Cash).Append('|').Append(_b.Debt).Append('|').Append(_b.DailyWage).Append('|')
              .Append(_b.DailyIncome).Append('|').Append(_root != null ? _root.QuizIndex * 100 + _root.QuizCorrect : 0).Append('|')
              .Append(_root != null ? _root.Quiz.Count : 0).Append('|');

            var shops = _b.Market != null ? _b.Market.Shops : null;
            if (shops != null)
                for (int i = 0; i < shops.Count; i++)
                    for (int k = 0; k < shops[i].Offers.Count; k++)
                        sb.Append(_b.Market.PriceOf(shops[i].Id, shops[i].Offers[k].ItemId)).Append(',')
                          .Append(_b.Bag.Count(shops[i].Offers[k].ItemId)).Append(';');

            for (int i = 0; i < _b.Base.Residents.Count; i++)
                sb.Append(_b.Base.Residents[i].Job).Append(_b.Base.Residents[i].Tier).Append(',');
            return sb.ToString();
        }

        protected override void Rebuild()
        {
            Clear();
            _overlay = null;
            if (_b == null) return;

            DrawHead();

            float top = HeadH;
            float bodyH = H - top - 10f;
            float leftW = W * 0.60f;

            DrawShops(12f, top, leftW, bodyH);
            DrawStaff(leftW + 20f, top, W - leftW - 32f, bodyH);

            if (_root != null && _root.Quiz != null && _root.Quiz.Count > 0) DrawQuiz();
        }

        // ---------------- 顶部：现金 ----------------

        void DrawHead()
        {
            var bar = UiKit.Box(_body, "Head", new Color(0.09f, 0.10f, 0.12f, 1f));
            UiKit.At(bar.rectTransform, 12f, 8f, W - 24f, HeadH - 16f);

            var cash = Txt(bar.transform, "现金 " + _b.Cash + " 元", 28, UiTheme.Accent);
            UiKit.At(cash.rectTransform, 18f, 10f, 300f, 40f);

            var wage = Txt(bar.transform, "今日工资 " + _b.DailyWage + "　带回 " + _b.DailyIncome, 22, UiTheme.Dim);
            UiKit.At(wage.rectTransform, 330f, 14f, 460f, 32f);

            if (_b.Debt > 0)
            {
                var d = Txt(bar.transform, "欠薪 " + _b.Debt + " 元（第 " + _b.ArrearsDays + " 天）", 22, UiTheme.Bad);
                UiKit.At(d.rectTransform, 800f, 14f, 420f, 32f);

                var pay = Btn(bar.transform, "补发欠薪", new Color(0.34f, 0.26f, 0.16f, 1f), delegate
                {
                    _b.PayArrearsNow();
                    MarkDirty();
                }, 24);
                UiKit.At(pay.GetComponent<RectTransform>(), W - 300f, 8f, 280f, HeadH - 32f);
            }
            else
            {
                var ok = Txt(bar.transform, "没有欠薪", 22, UiTheme.Good);
                UiKit.At(ok.rectTransform, 800f, 14f, 300f, 32f);
            }
        }

        // ---------------- 左栏：店铺 ----------------

        void DrawShops(float x, float y, float w, float h)
        {
            var frame = UiKit.Box(_body, "ShopFrame", new Color(0.08f, 0.09f, 0.10f, 1f));
            UiKit.At(frame.rectTransform, x, y, w, h);

            var title = Txt(frame.transform, "收购站 · " + (_b.Market != null ? _b.Market.CurrentRegionName : ""), 24, UiTheme.Accent);
            UiKit.At(title.rectTransform, 14f, 8f, w - 28f, 32f);

            var sub = Txt(frame.transform, "当天越卖越便宜，隔天回价；两边价不一样，哪边高往哪边卖", 18, UiTheme.Dim);
            UiKit.At(sub.rectTransform, 14f, 40f, w - 28f, 26f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 10f, 72f, w - 20f, h - 82f);

            var shops = _b.Market != null ? _b.Market.Shops : null;
            if (shops == null || shops.Count == 0)
            {
                var t = Txt(content, "没有店铺配置（economy.json）", 22, UiTheme.Bad);
                var le0 = t.gameObject.AddComponent<LayoutElement>();
                le0.minHeight = 40f; le0.preferredHeight = 40f;
                return;
            }

            for (int i = 0; i < shops.Count; i++) DrawShop(content, shops[i]);
        }

        void DrawShop(RectTransform parent, ShopDef shop)
        {
            var head = UiKit.Node("ShopHead", parent);
            var hle = head.gameObject.AddComponent<LayoutElement>();
            hle.minHeight = 40f; hle.preferredHeight = 40f;

            var n = Txt(head, shop.Name + "　" + shop.Desc, 24, UiTheme.Text);
            UiKit.At(n.rectTransform, 4f, 6f, W - 120f, 30f);

            for (int k = 0; k < shop.Offers.Count; k++) DrawOffer(parent, shop, shop.Offers[k]);
        }

        void DrawOffer(RectTransform parent, ShopDef shop, ShopOfferDef offer)
        {
            const float rowH = 128f;
            string itemId = offer.ItemId;
            int price = _b.Market.PriceOf(shop.Id, itemId);
            int basePrice = _b.Market.BasePriceOf(shop.Id, itemId);
            int have = _b.Bag.Count(itemId);

            bool sellsItem = _b.ShopSellsItem(shop.Id, itemId);
            int stockLeft = _b.ShopStock(shop.Id, itemId);
            int buyPrice = _b.BuyPriceOf(shop.Id, itemId);
            bool sells = sellsItem && stockLeft > 0;

            var row = UiKit.Box(parent, "Offer_" + itemId, new Color(0.12f, 0.13f, 0.15f, 1f));
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = rowH; le.preferredHeight = rowH;

            float w = W * 0.60f - 40f;

            var name = Txt(row.transform, _b.DisplayName(itemId), 24, UiTheme.Text);
            UiKit.At(name.rectTransform, 12f, 8f, 280f, 34f);

            string priceText = sellsItem ? ("收 " + price + " / 卖 " + buyPrice) : (price + " 元");
            var pt = Txt(row.transform, priceText, 22, price < basePrice ? UiTheme.Bad : UiTheme.Dim);
            UiKit.At(pt.rectTransform, 12f, 50f, 280f, 32f);

            var tag = Txt(row.transform, _b.ShopLocalTag(shop.Id, itemId) ?? "", 20, UiTheme.Dim);
            UiKit.At(tag.rectTransform, 300f, 10f, 60f, 28f);

            var inv = Txt(row.transform, "背包 " + have, 20, have > 0 ? UiTheme.Text : UiTheme.Dim);
            UiKit.At(inv.rectTransform, 300f, 52f, 200f, 30f);

            if (sells)
            {
                var stock = Txt(row.transform, "库存 " + stockLeft, 18, UiTheme.Dim);
                UiKit.At(stock.rectTransform, 300f, 76f, 200f, 22f);
            }

            // 四个按钮贴右：买1 / 买5 / 卖1 / 全卖，每个 92×72
            float bw = 152f, bh = 120f, by = (rowH - bh) * 0.5f;
            float bx = w - 12f - bw;

            if (have > 0)
            {
                var sellAll = Btn(row.transform, "全卖", new Color(0.22f, 0.30f, 0.24f, 1f), delegate
                {
                    _b.SellToShop(shop.Id, itemId, _b.Bag.Count(itemId));
                    MarkDirty();
                }, 22);
                UiKit.At(sellAll.GetComponent<RectTransform>(), bx, by, bw, bh);
                bx -= bw + 8f;

                var sell1 = Btn(row.transform, "卖1", new Color(0.22f, 0.28f, 0.24f, 1f), delegate
                {
                    _b.SellToShop(shop.Id, itemId, 1);
                    MarkDirty();
                }, 22);
                UiKit.At(sell1.GetComponent<RectTransform>(), bx, by, bw, bh);
                bx -= bw + 8f;
            }

            if (sells)
            {
                bool afford5 = _b.Cash >= buyPrice;
                var buy5 = Btn(row.transform, "买5", new Color(0.20f, 0.22f, 0.30f, 1f), delegate
                {
                    _b.BuyFromShop(shop.Id, itemId, 5);
                    MarkDirty();
                }, 22);
                UiKit.At(buy5.GetComponent<RectTransform>(), bx, by, bw, bh);
                bx -= bw + 8f;

                var buy1 = Btn(row.transform, "买1", new Color(0.20f, 0.24f, 0.32f, 1f), delegate
                {
                    _b.BuyFromShop(shop.Id, itemId, 1);
                    MarkDirty();
                }, 22);
                UiKit.At(buy1.GetComponent<RectTransform>(), bx, by, bw, bh);
            }
        }

        // ---------------- 右栏：派工 ----------------

        void DrawStaff(float x, float y, float w, float h)
        {
            var frame = UiKit.Box(_body, "StaffFrame", new Color(0.08f, 0.09f, 0.10f, 1f));
            UiKit.At(frame.rectTransform, x, y, w, h);

            var title = Txt(frame.transform, "派工（答对 " + _b.JobTest.PassTier2 + " 题二级，" + _b.JobTest.PassTier3 + " 题三级）",
                22, UiTheme.Accent);
            UiKit.At(title.rectTransform, 14f, 8f, w - 28f, 30f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 10f, 44f, w - 20f, h - 52f);

            if (_b.Base.Residents.Count == 0)
            {
                var t = Txt(content, "还没有人（据点页可以收编）", 22, UiTheme.Dim);
                var le0 = t.gameObject.AddComponent<LayoutElement>();
                le0.minHeight = 44f; le0.preferredHeight = 44f;
                return;
            }

            for (int i = 0; i < _b.Base.Residents.Count; i++) DrawResident(content, i);
        }

        void DrawResident(RectTransform parent, int index)
        {
            const float rowH = 204f;
            var res = _b.Base.Residents[index];
            var job = _b.Colony.JobDef(res.Job);
            string jobName = job != null ? job.Name : res.Job;

            var row = UiKit.Box(parent, "Res" + index, new Color(0.12f, 0.13f, 0.15f, 1f));
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = rowH; le.preferredHeight = rowH;

            float w = W * 0.40f - 40f;

            var head = Txt(row.transform, res.Name + "　" + jobName + "　" + GameBootstrap.TierName(res.Tier)
                + (res.Efficiency < 1f ? "　(怠工)" : ""), 24, res.Efficiency < 1f ? UiTheme.Bad : UiTheme.Text);
            UiKit.At(head.rectTransform, 12f, 8f, w - 24f, 32f);

            var money = Txt(row.transform, _b.ResidentMoneyText(res), 20, UiTheme.Dim);
            UiKit.At(money.rectTransform, 12f, 44f, w - 24f, 28f);

            string[] jobs = { "factory", "restaurant", "clerk" };
            string[] names = { "工厂", "饭店", "摊档" };
            float bw = (w - 24f - 16f) / 3f;
            for (int k = 0; k < jobs.Length; k++)
            {
                string jobId = jobs[k];
                int ri = index;
                bool already = res.Job == jobId;
                var btn = Btn(row.transform, already ? names[k] + "·在岗" : names[k] + "·考核",
                    already ? new Color(0.22f, 0.30f, 0.22f, 1f) : new Color(0.18f, 0.20f, 0.28f, 1f),
                    delegate
                    {
                        if (_b.Base.Residents[ri].Job == jobId) { ToastLog.Push("已经在这个岗位上了"); return; }
                        StartQuiz(ri, jobId);
                    }, 22);
                UiKit.At(btn.GetComponent<RectTransform>(), 12f + k * (bw + 8f), rowH - 128f, bw, 112f);
            }
        }

        // ---------------- 入职考核 ----------------

        void StartQuiz(int residentIndex, string jobId)
        {
            var def = _b.Colony.JobDef(jobId);
            if (def == null || _root == null) return;

            var paper = _b.JobTest.Pick(def.TestTag, System.Environment.TickCount + residentIndex);
            if (paper == null || paper.Count == 0)
            {
                ToastLog.Push("这个行业还没出题（economy.json 的 Quiz）");
                return;
            }

            _root.Quiz = paper;
            _root.QuizJobId = jobId;
            _root.QuizResident = residentIndex;
            _root.QuizIndex = 0;
            _root.QuizCorrect = 0;
            MarkDirty();
        }

        void DrawQuiz()
        {
            _overlay = UiKit.Node("QuizOverlay", _body);
            UiKit.Stretch(_overlay);
            var dim = UiKit.Box(_overlay, "Dim", new Color(0f, 0f, 0f, 0.78f));
            UiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = true;   // 挡住下面的点击

            float bw = Mathf.Min(W * 0.78f, 940f);
            float bh = Mathf.Min(H - 40f, 660f);
            var box = UiKit.Box(_overlay, "Box", UiTheme.Panel);
            UiKit.At(box.rectTransform, (W - bw) * 0.5f, (H - bh) * 0.5f, bw, bh);

            var def = _b.Colony.JobDef(_root.QuizJobId);
            string jobName = def != null ? def.Name : _root.QuizJobId;

            if (_root.QuizIndex >= _root.Quiz.Count) { DrawQuizResult(box.transform, bw, bh, jobName); return; }

            QuizQuestionDef q = _root.Quiz[_root.QuizIndex];

            var title = Txt(box.transform, "入职考核 · " + jobName + "　第 " + (_root.QuizIndex + 1) + "/" + _root.Quiz.Count + " 题",
                24, UiTheme.Accent);
            UiKit.At(title.rectTransform, 24f, 16f, bw - 48f, 32f);

            var stem = Txt(box.transform, q.Q, 24, UiTheme.Text);
            UiKit.At(stem.rectTransform, 24f, 60f, bw - 48f, 112f);

            string[] opts = { "A. " + q.A, "B. " + q.B, "C. " + q.C };
            for (int i = 0; i < 3; i++)
            {
                int pick = i;
                var btn = Btn(box.transform, opts[i], new Color(0.18f, 0.20f, 0.26f, 1f), delegate
                {
                    if (pick == q.Answer) _root.QuizCorrect++;
                    _root.QuizIndex++;
                    MarkDirty();
                }, 22);
                UiKit.At(btn.GetComponent<RectTransform>(), 24f, 170f + i * 124f, bw - 48f, 112f);
            }

            var tip = Txt(box.transform, "答错不扣钱，只是等级低一点", 18, UiTheme.Dim, TextAnchor.MiddleCenter);
            UiKit.At(tip.rectTransform, 24f, bh - 36f, bw - 48f, 26f);
        }

        void DrawQuizResult(Transform box, float bw, float bh, string jobName)
        {
            int tier = _b.JobTest.TierOf(_root.QuizCorrect);

            var t1 = Txt(box, "考完了：" + _root.Quiz.Count + " 题答对 " + _root.QuizCorrect + " 题", 26, UiTheme.Text);
            UiKit.At(t1.rectTransform, 24f, 30f, bw - 48f, 36f);

            Color tierColor = tier >= 3 ? UiTheme.Good : (tier == 2 ? UiTheme.Accent : UiTheme.Dim);
            var t2 = Txt(box, "评定：" + GameBootstrap.TierName(tier), 28, tierColor);
            UiKit.At(t2.rectTransform, 24f, 76f, bw - 48f, 40f);

            string preview = "";
            if (_root.QuizResident >= 0 && _root.QuizResident < _b.Base.Residents.Count)
            {
                var r = _b.Base.Residents[_root.QuizResident];
                int oldTier = r.Tier;
                r.Tier = tier;
                preview = r.Name + " 上岗后：" + _b.ResidentMoneyText(r);
                r.Tier = oldTier;
            }
            var t3 = Txt(box, preview, 22, UiTheme.Dim);
            UiKit.At(t3.rectTransform, 24f, 124f, bw - 48f, 34f);

            bool can = _root.QuizResident >= 0 && _root.QuizResident < _b.Base.Residents.Count;

            var hire = Btn(box, can ? "就这样上岗" : "没人可上岗", new Color(0.22f, 0.32f, 0.24f, 1f), delegate
            {
                if (!can) { ToastLog.Push("这个人找不到了"); return; }
                _b.AssignPaidJob(_root.QuizResident, _root.QuizJobId, tier);
                _root.Quiz.Clear();
                MarkDirty();
            }, 26);
            UiKit.At(hire.GetComponent<RectTransform>(), 24f, bh - 150f, (bw - 72f) * 0.55f, 112f);

            var again = Btn(box, "再考一次", new Color(0.24f, 0.24f, 0.30f, 1f), delegate
            {
                var def = _b.Colony.JobDef(_root.QuizJobId);
                _root.Quiz = _b.JobTest.Pick(def != null ? def.TestTag : "", System.Environment.TickCount);
                _root.QuizIndex = 0;
                _root.QuizCorrect = 0;
                MarkDirty();
            }, 26);
            UiKit.At(again.GetComponent<RectTransform>(), 36f + (bw - 72f) * 0.55f, bh - 150f, (bw - 72f) * 0.45f, 112f);

            var close = Btn(box, "关", new Color(0.34f, 0.20f, 0.20f, 1f), delegate
            {
                _root.Quiz.Clear();
                MarkDirty();
            }, 24);
            UiKit.At(close.GetComponent<RectTransform>(), bw - 152f, 12f, 128f, 112f);
        }
    }
}
