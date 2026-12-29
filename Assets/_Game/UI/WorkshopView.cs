// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：车间页。看每座车间的订单、工位、产能；下单 / 自己动手 / 结单。
// 规矩：车间工怎么分配由 WorkshopSystem 算，界面只显示；下单走 GameBootstrap。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Core.Config;

namespace Game.UI
{
    public static class WorkshopView
    {
        const float RowH = 78f;
        const int OrderCount = 10;   // 一次下单 10 件

        public static void Draw(UiRoot root, Rect area, GameBootstrap b)
        {
            List<Game.Data.Runtime.BuildingInstance> shops = b.Workshops();

            Rect head = new Rect(area.x + 14f, area.y + 10f, area.width - 28f, 20f);
            UiTheme.Label(head, "车间　共 " + shops.Count + " 座", 14, UiTheme.Accent);
            UiTheme.Label(new Rect(head.x, head.y, head.width, 20f),
                "车间工 " + b.WorkshopWorkerCount() + " 人", 12, UiTheme.Dim, TextAnchor.MiddleRight);

            string tip;
            Color tipColor;
            if (shops.Count == 0)
            {
                tip = "还没有车间。去「建造」页造一座（木构件 3 + 铁件 2），造好才能下单。";
                tipColor = UiTheme.Dim;
            }
            else if (b.WorkshopWorkerCount() == 0)
            {
                tip = "没车间工：只能自己点【做一件】。想自动干就去「人口」页把人改成车间工（日薪 4）。";
                tipColor = UiTheme.Bad;
            }
            else
            {
                tip = "一个人一天做一件；一座车间能塞几个人看等级（Lv1 一人、Lv3 三人），料从仓库扣，成品进仓库。";
                tipColor = UiTheme.Dim;
            }
            UiTheme.Label(new Rect(area.x + 14f, area.y + 32f, area.width - 28f, 18f), tip, 12, tipColor);

            if (shops.Count == 0) return;

            Rect scrollArea = new Rect(area.x + 10f, area.y + 58f, area.width - 20f, area.height - 68f);
            Rect viewRect = new Rect(0f, 0f, scrollArea.width - 20f, shops.Count * RowH + 8f);
            root.WorkshopScroll = GUI.BeginScrollView(scrollArea, root.WorkshopScroll, viewRect);

            for (int i = 0; i < shops.Count; i++)
            {
                Rect row = new Rect(4f, 4f + i * RowH, viewRect.width - 8f, RowH - 6f);
                DrawRow(root, b, row, shops[i], i);
            }

            GUI.EndScrollView();

            if (root.WorkFor >= 0 && root.WorkFor < shops.Count) DrawOrderPanel(root, b, area, shops[root.WorkFor]);
        }

        static void DrawRow(UiRoot root, GameBootstrap b, Rect row, Game.Data.Runtime.BuildingInstance shop, int index)
        {
            bool hasOrder = !string.IsNullOrEmpty(shop.WorkRecipe) && shop.WorkLeft > 0;
            UiTheme.Fill(row, new Color(0.12f, 0.13f, 0.15f, 1f));
            UiTheme.Frame(row, hasOrder ? UiTheme.Accent : UiTheme.Line);

            Rect icon = new Rect(row.x + 10f, row.y + 14f, 34f, 34f);
            UiTheme.Fill(icon, hasOrder ? new Color(0.26f, 0.34f, 0.44f) : new Color(0.20f, 0.21f, 0.24f));
            UiTheme.Label(icon, "厂", 15, Color.white, TextAnchor.MiddleCenter);

            UiTheme.Label(new Rect(row.x + 54f, row.y + 8f, 260f, 20f),
                "车间　Lv" + shop.Level + "（工位 " + b.Workshop.Slots(shop) + "）", 14, UiTheme.Text);
            UiTheme.Label(new Rect(row.x + 54f, row.y + 30f, row.width - 400f, 18f),
                b.WorkshopText(shop), 12, hasOrder ? UiTheme.Good : UiTheme.Dim);
            UiTheme.Label(new Rect(row.x + 54f, row.y + 50f, row.width - 400f, 18f),
                "模型：料在仓库，成品也进仓库", 11, UiTheme.Dim);

            Rect pick = new Rect(row.xMax - 330f, row.y + 22f, 100f, 30f);
            if (UiTheme.Button(pick, "选订单", new Color(0.22f, 0.28f, 0.34f))) root.WorkFor = index;

            Rect make = new Rect(row.xMax - 222f, row.y + 22f, 100f, 30f);
            if (UiTheme.Button(make, "做一件", hasOrder ? new Color(0.20f, 0.34f, 0.24f) : new Color(0.20f, 0.20f, 0.22f)))
                b.WorkshopMakeNow(shop);

            Rect cancel = new Rect(row.xMax - 114f, row.y + 22f, 100f, 30f);
            if (UiTheme.Button(cancel, "结单", hasOrder ? new Color(0.32f, 0.22f, 0.22f) : new Color(0.18f, 0.18f, 0.20f)))
                b.CancelWorkOrder(shop);
        }

        /// 订单选择：把所有配方列出来，点一条就下 10 件
        static void DrawOrderPanel(UiRoot root, GameBootstrap b, Rect area, Game.Data.Runtime.BuildingInstance shop)
        {
            Rect panel = new Rect(area.x + 60f, area.y + 50f, area.width - 120f, area.height - 90f);
            UiTheme.Fill(panel, new Color(0.07f, 0.08f, 0.10f, 0.98f));
            UiTheme.Frame(panel, UiTheme.Accent);

            UiTheme.Label(new Rect(panel.x + 16f, panel.y + 10f, panel.width - 100f, 22f),
                "给车间选个订单（一次下 " + OrderCount + " 件）", 14, UiTheme.Accent);
            if (UiTheme.Button(new Rect(panel.xMax - 76f, panel.y + 8f, 60f, 26f), "关闭", new Color(0.30f, 0.20f, 0.20f)))
            {
                root.WorkFor = -1;
                return;
            }

            var recipes = b.Crafting.AllRecipes;
            Rect scroll = new Rect(panel.x + 10f, panel.y + 40f, panel.width - 20f, panel.height - 50f);
            Rect view = new Rect(0f, 0f, scroll.width - 20f, recipes.Count * 46f + 8f);
            root.WorkScroll = GUI.BeginScrollView(scroll, root.WorkScroll, view);

            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDef r = recipes[i];
                Rect row = new Rect(4f, 4f + i * 46f, view.width - 8f, 40f);
                bool can = true;
                if (r.Cost != null)
                    for (int c = 0; c < r.Cost.Count; c++)
                        if (b.Warehouse.Count(r.Cost[c].Id) < r.Cost[c].Count) can = false;

                UiTheme.Fill(row, new Color(0.11f, 0.12f, 0.14f, 1f));
                UiTheme.Frame(row, UiTheme.Line);
                UiTheme.Label(new Rect(row.x + 12f, row.y + 4f, 180f, 18f),
                    r.Name + " ×" + r.OutputCount, 13, UiTheme.Text);

                var sb = new System.Text.StringBuilder();
                if (r.Cost != null)
                    for (int c = 0; c < r.Cost.Count; c++)
                    {
                        if (c > 0) sb.Append("　");
                        sb.Append(b.DisplayName(r.Cost[c].Id) + " " + b.Warehouse.Count(r.Cost[c].Id) + "/" + r.Cost[c].Count);
                    }
                UiTheme.Label(new Rect(row.x + 12f, row.y + 21f, row.width - 130f, 16f), sb.ToString(), 11,
                    can ? UiTheme.Good : UiTheme.Bad);

                if (UiTheme.Button(new Rect(row.xMax - 104f, row.y + 6f, 92f, 28f), can ? "下单" : "料不足",
                        can ? new Color(0.20f, 0.32f, 0.26f) : new Color(0.18f, 0.18f, 0.20f)))
                {
                    b.SetWorkOrder(shop, r.Id, OrderCount);
                    root.WorkFor = -1;
                }
            }

            GUI.EndScrollView();
        }
    }
}
