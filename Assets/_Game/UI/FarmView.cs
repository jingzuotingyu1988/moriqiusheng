// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：农田页。看每块地的状态、手动播种/收获、看种子和农民够不够。
// 规矩：状态由 FarmSystem 算，界面只显示；播种/收获走 GameBootstrap 的入口。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Data.Runtime;

namespace Game.UI
{
    public static class FarmView
    {
        const float RowH = 66f;

        public static void Draw(UiRoot root, Rect area, GameBootstrap b)
        {
            List<BuildingInstance> plots = b.FarmPlots();

            Rect head = new Rect(area.x + 14f, area.y + 10f, area.width - 28f, 20f);
            UiTheme.Label(head, "农田　共 " + plots.Count + " 块", 14, UiTheme.Accent);
            UiTheme.Label(new Rect(head.x, head.y, head.width, 20f),
                "菜种 " + b.SeedCount() + " 包　农民 " + b.FarmerCount() + " 人", 12, UiTheme.Dim, TextAnchor.MiddleRight);

            string tip;
            Color tipColor;
            if (plots.Count == 0)
            {
                tip = "还没有田。去「建造」页造一块农田（木构件 2 + 铁件 1），造好就能种。";
                tipColor = UiTheme.Dim;
            }
            else if (b.FarmerCount() == 0)
            {
                tip = "没农民：得你自己点播种/收获。想自动照看就去「人口」页把某人改成农民。";
                tipColor = UiTheme.Bad;
            }
            else
            {
                tip = "农民每块地每天照看一件：先收熟的，再给空地播种（每播一块花 1 包菜种）。";
                tipColor = UiTheme.Dim;
            }
            UiTheme.Label(new Rect(area.x + 14f, area.y + 32f, area.width - 28f, 18f), tip, 12, tipColor);

            Rect scrollArea = new Rect(area.x + 10f, area.y + 58f, area.width - 20f, area.height - 68f);
            if (plots.Count == 0) return;

            Rect viewRect = new Rect(0f, 0f, scrollArea.width - 20f, plots.Count * RowH + 8f);
            root.FarmScroll = GUI.BeginScrollView(scrollArea, root.FarmScroll, viewRect);

            for (int i = 0; i < plots.Count; i++)
            {
                Rect row = new Rect(4f, 4f + i * RowH, viewRect.width - 8f, RowH - 6f);
                DrawRow(b, row, plots[i]);
            }

            GUI.EndScrollView();
        }

        static void DrawRow(GameBootstrap b, Rect row, BuildingInstance plot)
        {
            bool empty = b.Farm.IsEmpty(plot);
            bool ripe = b.Farm.IsRipe(plot, b.Clock.Day);

            Color frame = ripe ? UiTheme.Good : (empty ? UiTheme.Line : UiTheme.Accent);
            UiTheme.Fill(row, new Color(0.12f, 0.13f, 0.15f, 1f));
            UiTheme.Frame(row, frame);

            Rect icon = new Rect(row.x + 10f, row.y + 12f, 34f, 34f);
            UiTheme.Fill(icon, empty ? new Color(0.24f, 0.22f, 0.18f) : new Color(0.24f, 0.40f, 0.26f));
            UiTheme.Label(icon, empty ? "空" : "菜", 15, Color.white, TextAnchor.MiddleCenter);

            UiTheme.Label(new Rect(row.x + 54f, row.y + 8f, 240f, 20f),
                "农田　Lv" + plot.Level + "（每季 " + b.Farm.YieldOf(plot) + " 颗）", 14, UiTheme.Text);
            UiTheme.Label(new Rect(row.x + 54f, row.y + 30f, row.width - 250f, 18f),
                b.FarmPlotText(plot), 12, ripe ? UiTheme.Good : UiTheme.Dim);

            Rect harvestBtn = new Rect(row.xMax - 104f, row.y + 16f, 90f, 30f);
            if (ripe)
            {
                if (UiTheme.Button(harvestBtn, "收获", new Color(0.20f, 0.36f, 0.24f)))
                {
                    int n = b.HarvestPlot(plot);
                    ToastLog.Push(n > 0 ? "收了 " + b.DisplayName(b.Farm.CropItemId) + " " + n + " 颗（进仓库）"
                                        : "仓库塞不下了，先腾地方");
                }
            }
            else if (empty)
            {
                if (UiTheme.Button(harvestBtn, "播种", new Color(0.22f, 0.30f, 0.34f)))
                {
                    if (b.SowPlot(plot)) ToastLog.Push("播下了，要等 " + b.Farm.GrowthDays + " 天");
                    else ToastLog.Push("没菜种了（去搜刮居民楼/超市仓库，或集市看看）");
                }
            }
            else
            {
                UiTheme.Label(harvestBtn, "等着", 12, UiTheme.Dim, TextAnchor.MiddleCenter);
            }
        }
    }
}
