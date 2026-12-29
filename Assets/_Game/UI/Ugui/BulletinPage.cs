// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.72 UGUI 公告板页）
// 职责：上半"本区缺什么货"，下半"哪缺人 + 一键派人"。
// 规矩：只读公开数据，动手只调 AssignIdleToJob。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Sim.Economy;
using Game.UI.Ugui;

namespace Game.UI
{
    public class BulletinPage : MobilePage
    {
        const float HeadH = 64f;
        const float RowH = 124f;
        const float JobRowH = 136f;

        protected override string Signature()
        {
            if (_b == null) return "";
            var sb = new System.Text.StringBuilder();
            var ds = _b.DemandBoard(8);
            for (int i = 0; i < ds.Count; i++) sb.Append(ds[i].ItemId).Append(ds[i].Price).Append(',');
            sb.Append('|');
            var js = _b.JobBoard();
            for (int i = 0; i < js.Count; i++) sb.Append(js[i].JobId).Append(js[i].Have).Append(js[i].Hiring ? '1' : '0').Append(',');
            sb.Append('|').Append(_b.FirstIdleResident()).Append('|').Append(_b.Base.Residents.Count);
            var ct = _b.ContractBoard();   // v1.0.6
            sb.Append('|');
            for (int i = 0; i < ct.Count; i++) sb.Append(ct[i].Id).Append(ct[i].Count).Append(ct[i].UnitPrice).Append(',');
            return sb.ToString();
        }

        protected override void Rebuild()
        {
            Clear();
            if (_b == null) return;

            var head = Txt(_body, "公告板", 28, UiTheme.Accent);
            UiKit.At(head.rectTransform, 22f, 8f, 300f, 44f);

            int idle = _b.FirstIdleResident();
            var idleT = Txt(_body,
                idle >= 0 ? "待业：" + _b.Base.Residents[idle].Name + "（可直接派）" : "没有待业的人",
                22, idle >= 0 ? UiTheme.Good : UiTheme.Dim, TextAnchor.MiddleRight);
            UiKit.At(idleT.rectTransform, W * 0.4f, 8f, W * 0.6f - 34f, 44f);

            // v1.0.6：改成三块——收购单 / 缺货榜 / 招工榜
            float all = H - HeadH - 36f;
            float h1 = all * 0.36f;
            float h2 = all * 0.28f;
            float h3 = all - h1 - h2;

            DrawContractSection(12f, HeadH, W - 24f, h1);
            DrawSection(12f, HeadH + h1 + 12f, W - 24f, h2, "本区缺什么货（跟邻区比，谁给价高）", true);
            DrawSection(12f, HeadH + h1 + h2 + 24f, W - 24f, h3, "哪缺人（待业的人点【派人】直接上岗）", false);
        }

        void DrawSection(float x, float y, float w, float h, string title, bool demand)
        {
            var frame = UiKit.Box(_body, demand ? "DemandFrame" : "JobFrame", new Color(0.08f, 0.09f, 0.10f, 1f));
            UiKit.At(frame.rectTransform, x, y, w, h);

            var t = Txt(frame.transform, title, 22, UiTheme.Accent);
            UiKit.At(t.rectTransform, 14f, 8f, w - 28f, 40f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 10f, 52f, w - 20f, h - 62f);

            if (demand)
            {
                var demands = _b.DemandBoard(8);
                if (demands.Count == 0)
                {
                    Empty(content, "这条街上没人收货（当前区域没配行情）");
                    return;
                }
                for (int i = 0; i < demands.Count; i++) DrawDemand(content, demands[i], w);
            }
            else
            {
                var jobs = _b.JobBoard();
                if (jobs.Count == 0)
                {
                    Empty(content, "没有岗位配置（jobs.json）");
                    return;
                }
                int idle = _b.FirstIdleResident();
                for (int i = 0; i < jobs.Count; i++) DrawJob(content, jobs[i], idle >= 0, w);
            }
        }

        // ---------------- v1.0.6：收购单 ----------------

        void DrawContractSection(float x, float y, float w, float h)
        {
            var frame = UiKit.Box(_body, "ContractFrame", new Color(0.09f, 0.10f, 0.08f, 1f));
            UiKit.At(frame.rectTransform, x, y, w, h);

            var t = Txt(frame.transform, "有人收东西（出价高于市价，到期就作废）", 22, UiTheme.Accent);
            UiKit.At(t.rectTransform, 14f, 8f, w - 28f, 40f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 10f, 52f, w - 20f, h - 62f);

            var list = _b.ContractBoard();
            if (list.Count == 0)
            {
                Empty(content, "今天没人贴单（明天再来，或本区没配行情）");
                return;
            }

            int day = _b.Clock != null ? _b.Clock.Day : 0;
            for (int i = 0; i < list.Count; i++) DrawContract(content, list[i], day, w);
        }

        void DrawContract(RectTransform parent, Contract c, int day, float secW)
        {
            var row = UiKit.Box(parent, "C_" + c.Id, new Color(0.13f, 0.14f, 0.12f, 1f));
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = RowH; le.preferredHeight = RowH;

            float w = secW - 40f;

            var n = Txt(row.transform, _b.DisplayName(c.ItemId) + " × " + c.Count, 26, UiTheme.Text);
            UiKit.At(n.rectTransform, 14f, 8f, 340f, 38f);

            int left = c.DaysLeft(day);
            string leftText = left <= 0 ? "今天最后一天" : "还剩 " + left + " 天";
            var dl = Txt(row.transform, leftText, 20, left <= 0 ? UiTheme.Bad : UiTheme.Dim);
            UiKit.At(dl.rectTransform, 14f, 52f, 340f, 32f);

            var who = Txt(row.transform, c.Requester, 20, UiTheme.Dim);
            UiKit.At(who.rectTransform, 14f, 86f, 340f, 32f);

            var price = Txt(row.transform, c.UnitPrice + " 元/件　共 " + c.Total + " 元", 26, UiTheme.Good);
            UiKit.At(price.rectTransform, 366f, 10f, w - 640f, 40f);

            int have = _b.Warehouse != null ? _b.Warehouse.Count(c.ItemId) : 0;
            var stock = Txt(row.transform, "仓库有 " + have + " 件", 22,
                have >= c.Count ? UiTheme.Good : UiTheme.Bad);
            UiKit.At(stock.rectTransform, 366f, 56f, w - 640f, 36f);

            var cc = c;
            var btn = Btn(row.transform, "交货", have >= c.Count ? new Color(0.24f, 0.34f, 0.24f, 1f) : new Color(0.20f, 0.20f, 0.22f, 1f),
                delegate
                {
                    string line;
                    bool ok = _b.DeliverContract(cc, out line);
                    ToastLog.Push(string.IsNullOrEmpty(line) ? (ok ? "交了" : "交不了") : line);
                    MarkDirty();
                }, 26);
            UiKit.At(btn.GetComponent<RectTransform>(), w - 250f, 12f, 234f, 100f);
        }

        void Empty(RectTransform parent, string text)
        {
            var e = Txt(parent, text, 22, UiTheme.Dim);
            var le = e.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 60f; le.preferredHeight = 60f;
        }

        void DrawDemand(RectTransform parent, DemandLine d, float secW)
        {
            var row = UiKit.Box(parent, "D_" + d.ItemId, new Color(0.12f, 0.13f, 0.15f, 1f));
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = RowH; le.preferredHeight = RowH;

            float w = secW - 40f;

            var n = Txt(row.transform, _b.DisplayName(d.ItemId), 24, UiTheme.Text);
            UiKit.At(n.rectTransform, 14f, 10f, 280f, 36f);

            var shop = Txt(row.transform, d.ShopName, 20, UiTheme.Dim);
            UiKit.At(shop.rectTransform, 14f, 52f, 280f, 40f);

            var price = Txt(row.transform, d.Price + " 元/件", 28, UiTheme.Good);
            UiKit.At(price.rectTransform, 300f, 10f, 240f, 40f);

            string diffText = d.OtherPrice <= 0 ? "邻区不收"
                : (d.Diff > 0 ? "比邻区贵 " + d.Diff + " 元"
                : (d.Diff < 0 ? "比邻区便宜 " + (-d.Diff) + " 元" : "跟邻区同价"));
            var diff = Txt(row.transform, diffText, 22, d.Diff > 0 ? UiTheme.Good : (d.Diff < 0 ? UiTheme.Bad : UiTheme.Dim));
            UiKit.At(diff.rectTransform, 300f, 56f, w - 300f, 36f);
        }

        void DrawJob(RectTransform parent, JobPosting p, bool hasIdle, float secW)
        {
            var row = UiKit.Box(parent, "J_" + p.JobId, new Color(0.12f, 0.13f, 0.15f, 1f));
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = JobRowH; le.preferredHeight = JobRowH;

            float w = secW - 40f;

            var n = Txt(row.transform, p.Name, 26, p.Hiring ? UiTheme.Text : UiTheme.Dim);
            UiKit.At(n.rectTransform, 14f, 8f, 300f, 38f);

            var people = Txt(row.transform, "在岗 " + p.Have + " / 建议 " + p.Need, 22, p.Hiring ? UiTheme.Bad : UiTheme.Dim);
            UiKit.At(people.rectTransform, 14f, 50f, 300f, 36f);

            string money = "工资 " + p.Wage + " 元/天" + (p.IncomePerDay > 0 ? "，带回 " + p.IncomePerDay + " 元" : "")
                         + (p.NeedQuiz ? "　（要先考核）" : "");
            var m = Txt(row.transform, money, 22, UiTheme.Dim);
            UiKit.At(m.rectTransform, 14f, 88f, w - 280f, 34f);

            if (!p.Hiring)
            {
                var lab = Txt(row.transform, "人够了", 24, UiTheme.Dim, TextAnchor.MiddleCenter);
                UiKit.At(lab.rectTransform, w - 264f, 12f, 248f, 112f);
                return;
            }
            if (p.NeedQuiz)
            {
                var lab = Txt(row.transform, "去集市考核", 22, UiTheme.Dim, TextAnchor.MiddleCenter);
                UiKit.At(lab.rectTransform, w - 264f, 12f, 248f, 112f);
                return;
            }

            string jobId = p.JobId;
            var btn = Btn(row.transform, "派人", hasIdle ? new Color(0.22f, 0.34f, 0.28f, 1f) : new Color(0.20f, 0.20f, 0.22f, 1f),
                delegate
                {
                    if (_b.FirstIdleResident() < 0) { ToastLog.Push("没有待业的人"); return; }
                    _b.AssignIdleToJob(jobId);
                    MarkDirty();
                }, 28);
            UiKit.At(btn.GetComponent<RectTransform>(), w - 264f, 12f, 248f, 112f);
        }
    }
}
