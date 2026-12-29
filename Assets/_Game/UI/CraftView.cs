// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：合成页。列出配方、标出材料够不够、点按钮造。
// 规矩：能不能造由 CraftingSystem 说了算，界面只做显示。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Core.Config;

namespace Game.UI
{
    public static class CraftView
    {
        const float RowH = 52f;

        public static void Draw(UiRoot root, Rect area, GameBootstrap b)
        {
            var recipes = b.Crafting.AllRecipes;
            Rect head = new Rect(area.x + 14f, area.y + 10f, area.width - 28f, 20f);
            UiTheme.Label(head, "合成台　共 " + recipes.Count + " 条配方", 14, UiTheme.Accent);
            UiTheme.Label(new Rect(head.x, head.y, head.width, 20f),
                "先加工半成品，再造成品（最多两层）", 12, UiTheme.Dim, TextAnchor.MiddleRight);

            Rect scrollArea = new Rect(area.x + 10f, area.y + 38f, area.width - 20f, area.height - 48f);
            float contentH = recipes.Count * RowH + 8f;
            Rect viewRect = new Rect(0f, 0f, scrollArea.width - 20f, contentH);

            root.ListScroll = GUI.BeginScrollView(scrollArea, root.ListScroll, viewRect);

            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDef r = recipes[i];
                Rect row = new Rect(4f, 4f + i * RowH, viewRect.width - 8f, RowH - 6f);
                DrawRow(row, b, r);
            }

            GUI.EndScrollView();
        }

        static void DrawRow(Rect row, GameBootstrap b, RecipeDef r)
        {
            bool can = b.Crafting.CanCraft(b.Bag, r.Id);

            UiTheme.Fill(row, new Color(0.12f, 0.13f, 0.15f, 1f));
            UiTheme.Frame(row, UiTheme.Line);

            Rect icon = new Rect(row.x + 10f, row.y + 8f, 30f, 30f);
            UiTheme.Fill(icon, UiTheme.CategoryColor(b.CategoryOf(r.OutputId)));
            string outName = b.DisplayName(r.OutputId);
            UiTheme.Label(icon, string.IsNullOrEmpty(outName) ? "?" : outName.Substring(0, 1), 16, Color.white, TextAnchor.MiddleCenter);

            bool isPart = b.CategoryOf(r.OutputId) == "part";
            UiTheme.Label(new Rect(row.x + 50f, row.y + 6f, 200f, 20f), r.Name + " x" + r.OutputCount, 14, UiTheme.Text);
            if (isPart)
                UiTheme.Label(new Rect(row.x + 50f, row.y + 6f, row.width - 260f, 20f), "半成品",
                    12, UiTheme.CategoryColor("part"), TextAnchor.MiddleRight);
            UiTheme.Label(new Rect(row.x + 50f, row.y + 26f, row.width - 220f, 18f), CostText(b, r), 12, can ? UiTheme.Good : UiTheme.Bad);

            Rect btn = new Rect(row.xMax - 96f, row.y + 10f, 84f, 28f);
            if (UiTheme.Button(btn, can ? "造" : "材料不足", can ? new Color(0.20f, 0.34f, 0.24f) : new Color(0.20f, 0.20f, 0.22f)))
            {
                if (b.Crafting.Craft(b.Bag, r.Id))   // v0.80：造成功就记一笔
                {
                    b.CraftedCount++;
                    ToastLog.Push("造好了：" + r.Name);
                }
                else
                    ToastLog.Push("材料不够，造不了 " + r.Name);
            }
        }

        static string CostText(GameBootstrap b, RecipeDef r)
        {
            if (r.Cost == null || r.Cost.Count == 0) return "无消耗";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < r.Cost.Count; i++)
            {
                if (i > 0) sb.Append("　");
                int have = b.Bag.Count(r.Cost[i].Id);
                sb.Append(b.DisplayName(r.Cost[i].Id) + " " + have + "/" + r.Cost[i].Count);
            }
            return sb.ToString();
        }
    }
}
