// ============================================================
// 【域】UI   【锁】L1 未锁定（v30 新建）
// 职责：公告板页（第 14 页签）。上半"本区缺什么货"，下半"哪个岗位缺人 + 一键派人"。
// 规矩：只读 GameBootstrap 的公开数据，动手只调 AssignIdleToJob，不自己改数据。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Sim.Economy;

namespace Game.UI
{
    public static class BulletinView
    {
        const float DemandRowH = 30f;
        const float JobRowH = 34f;

        public static void Draw(UiRoot root, Rect area, GameBootstrap b)
        {
            var demands = b.DemandBoard(8);
            var jobs = b.JobBoard();

            float half = area.height * 0.46f;

            // ---------------- 上半：缺什么货 ----------------
            Rect topHead = new Rect(area.x + 14f, area.y + 8f, area.width - 28f, 20f);
            UiTheme.Label(topHead, "公告｜本区缺什么货（跟邻区比，谁给价高）", 14, UiTheme.Accent);
            UiTheme.Label(new Rect(topHead.x, topHead.y, topHead.width, 20f),
                "背到本区卖，差价就是这一趟的赚头", 11, UiTheme.Dim, TextAnchor.MiddleRight);

            Rect topArea = new Rect(area.x + 10f, area.y + 32f, area.width - 20f, half - 36f);
            if (demands.Count == 0)
            {
                UiTheme.Label(new Rect(topArea.x + 8f, topArea.y + 8f, topArea.width - 16f, 20f),
                    "这条街上没人收货（当前区域没配行情）", 12, UiTheme.Dim);
            }
            else
            {
                float contentH = demands.Count * DemandRowH + 6f;
                Rect viewRect = new Rect(0f, 0f, topArea.width - 20f, contentH);
                root.BulletinScroll = GUI.BeginScrollView(topArea, root.BulletinScroll, viewRect);
                for (int i = 0; i < demands.Count; i++)
                {
                    Rect row = new Rect(4f, 4f + i * DemandRowH, viewRect.width - 8f, DemandRowH - 4f);
                    DrawDemand(b, row, demands[i]);
                }
                GUI.EndScrollView();
            }

            // ---------------- 下半：谁缺人 ----------------
            float jobTop = area.y + half + 4f;
            UiTheme.Label(new Rect(area.x + 14f, jobTop, area.width - 28f, 20f),
                "公告｜哪缺人（待业的人点【派人】直接上岗）", 14, UiTheme.Accent);

            int idle = b.FirstIdleResident();
            UiTheme.Label(new Rect(area.x + 14f, jobTop, area.width - 28f, 20f),
                idle >= 0 ? "待业：" + b.Base.Residents[idle].Name + "（可直接派）" : "没有待业的人",
                11, idle >= 0 ? UiTheme.Good : UiTheme.Dim, TextAnchor.MiddleRight);

            Rect jobArea = new Rect(area.x + 10f, jobTop + 24f, area.width - 20f, area.yMax - jobTop - 30f);
            if (jobs.Count == 0)
            {
                UiTheme.Label(new Rect(jobArea.x + 8f, jobArea.y + 8f, jobArea.width - 16f, 20f),
                    "没有岗位配置（jobs.json）", 12, UiTheme.Dim);
                return;
            }

            float jobContentH = jobs.Count * JobRowH + 6f;
            Rect jobRect = new Rect(0f, 0f, jobArea.width - 20f, jobContentH);
            root.JobScroll = GUI.BeginScrollView(jobArea, root.JobScroll, jobRect);
            for (int i = 0; i < jobs.Count; i++)
            {
                Rect row = new Rect(4f, 4f + i * JobRowH, jobRect.width - 8f, JobRowH - 4f);
                DrawJob(b, row, jobs[i], idle >= 0);
            }
            GUI.EndScrollView();
        }

        static void DrawDemand(GameBootstrap b, Rect row, DemandLine d)
        {
            UiTheme.Fill(row, new Color(0.12f, 0.13f, 0.15f, 1f));
            UiTheme.Frame(row, UiTheme.Line);

            UiTheme.Label(new Rect(row.x + 10f, row.y + 5f, 160f, 20f), b.DisplayName(d.ItemId), 13, UiTheme.Text);
            UiTheme.Label(new Rect(row.x + 170f, row.y + 5f, 120f, 20f), d.ShopName, 11, UiTheme.Dim);

            UiTheme.Label(new Rect(row.x + 300f, row.y + 5f, 90f, 20f),
                d.Price + " 元/件", 13, UiTheme.Good);

            string diffText = d.OtherPrice <= 0 ? "邻区不收" :
                (d.Diff > 0 ? "比邻区贵 " + d.Diff + " 元" :
                 (d.Diff < 0 ? "比邻区便宜 " + (-d.Diff) + " 元" : "跟邻区同价"));
            UiTheme.Label(new Rect(row.x + 395f, row.y + 6f, 220f, 18f), diffText, 11,
                d.Diff > 0 ? UiTheme.Good : (d.Diff < 0 ? UiTheme.Bad : UiTheme.Dim));
        }

        static void DrawJob(GameBootstrap b, Rect row, JobPosting p, bool hasIdle)
        {
            bool hiring = p.Hiring;
            UiTheme.Fill(row, new Color(0.12f, 0.13f, 0.15f, 1f));
            UiTheme.Frame(row, hiring ? new Color(0.30f, 0.42f, 0.30f) : UiTheme.Line);

            UiTheme.Label(new Rect(row.x + 10f, row.y + 6f, 120f, 20f), p.Name, 13,
                hiring ? UiTheme.Text : UiTheme.Dim);

            string people = "在岗 " + p.Have + " / 建议 " + p.Need;
            UiTheme.Label(new Rect(row.x + 130f, row.y + 7f, 160f, 18f), people, 12,
                hiring ? UiTheme.Bad : UiTheme.Dim);

            string money = "工资 " + p.Wage + " 元/天" + (p.IncomePerDay > 0 ? "，带回 " + p.IncomePerDay + " 元" : "");
            UiTheme.Label(new Rect(row.x + 290f, row.y + 8f, 220f, 18f), money, 11, UiTheme.Dim);

            if (p.NeedQuiz)
                UiTheme.Label(new Rect(row.x + 510f, row.y + 8f, 140f, 18f), "要先考核上岗", 11, UiTheme.Dim);

            Rect btn = new Rect(row.xMax - 96f, row.y + 3f, 88f, 26f);
            if (!hiring)
            {
                UiTheme.Label(btn, "人够了", 11, UiTheme.Dim, TextAnchor.MiddleCenter);
            }
            else if (p.NeedQuiz)
            {
                UiTheme.Label(btn, "去考核", 11, UiTheme.Dim, TextAnchor.MiddleCenter);
            }
            else if (UiTheme.Button(btn, "派人", hasIdle ? new Color(0.20f, 0.30f, 0.26f) : new Color(0.20f, 0.20f, 0.22f)))
            {
                b.AssignIdleToJob(p.JobId);
            }
        }
    }
}
